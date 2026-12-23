/// <summary>
/// The xfersuite command line: Inline Positions results as JSON, for scripts and other systems.
/// Results go to standard output or --out, and messages to standard error. An error is one
/// line of JSON on standard error, with a code that never changes meaning.
/// </summary>
module XferSuite.Cli.Cli

open System
open System.IO
open System.Reflection
open System.Runtime.InteropServices
open System.Text.RegularExpressions
open XferHelper

/// Exit codes, which never change meaning
module Exit =
    [<Literal>]
    let Success = 0

    /// Only with --strict
    [<Literal>]
    let Warnings = 1

    [<Literal>]
    let InvalidInput = 2

    [<Literal>]
    let Usage = 3

    /// Only from verify
    [<Literal>]
    let Mismatch = 4

    [<Literal>]
    let Internal = 70

/// A failure to report as an error: its code, message, file, line and exit code
exception CliError of string * string * string * int option * int

/// Failures already written to standard error, with the exit code
exception Reported of int

let private usage message =
    raise (CliError("USAGE", message, null, None, Exit.Usage))

let private invalid code message file =
    raise (CliError(code, message, file, None, Exit.InvalidInput))

let private invariant = Globalization.CultureInfo.InvariantCulture

/// The version, which is the app's
let version =
    let assembly = Assembly.GetExecutingAssembly()

    match assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>() with
    | null -> assembly.GetName().Version.ToString(2)
    | v -> v.InformationalVersion.Split('+').[0]

let help =
    String.Join(
        "\n",
        [ sprintf "XferSuite %s command line, analysis definition %d" version Provenance.AnalysisDefinition
          ""
          "Usage:"
          "  xfersuite inline analyze <file>... [options]"
          "      Analyze Inlinepositions files, merged as the app merges them, and write the result JSON"
          "  xfersuite inline validate <file>... [--out <file>] [--strict]"
          "      Check files without analyzing them"
          "  xfersuite inline verify <result.json> [<file>...] [--out <file>]"
          "      Analyze a result's files again and compare. Files are found by name beside the"
          "      result unless they are given, in the order they were merged."
          "  xfersuite schema inline-result [--out <file>]"
          "      Write the JSON Schema of the result"
          "  xfersuite version [--json]"
          ""
          "Options for analyze:"
          "  --params <file>         Parameters as JSON: a result's parameters object, or a whole"
          "                          result to use its parameters again"
          "  --threshold-x-um <n>    X error threshold in µm (default 10)"
          "  --threshold-y-um <n>    Y error threshold in µm (default 10)"
          "  --filter <filter>       Keep only the rows that match, like \"SR<=20\", with positions"
          "                          and errors in mm. Can be given more than once, and adds to the"
          "                          filters in --params."
          "  --out <file>            Write the JSON to this file instead of standard output"
          "  --strict                Exit with 1 if there are warnings"
          ""
          "Exit codes: 0 success, 1 warnings with --strict, 2 invalid input, 3 usage error,"
          "4 verify found differences, 70 internal error."
          "" ]
    )

type private Parsed =
    { Positional: string list
      Options: (string * string) list
      Flags: Set<string> }

/// Reads options like --name value or --name=value, and flags like --name
let private parse (valued: string list) (flags: string list) (args: string list) =
    let rec go (acc: Parsed) (args: string list) =
        match args with
        | [] -> acc
        | "--" :: rest -> { acc with Positional = acc.Positional @ rest }
        | arg :: rest when arg.StartsWith("--", StringComparison.Ordinal) ->
            let name, attached =
                match arg.IndexOf '=' with
                | -1 -> arg, None
                | i -> arg.Substring(0, i), Some(arg.Substring(i + 1))

            if List.contains name valued then
                match attached, rest with
                | Some value, _ -> go { acc with Options = acc.Options @ [ name, value ] } rest
                | None, value :: rest -> go { acc with Options = acc.Options @ [ name, value ] } rest
                | None, [] -> usage (sprintf "%s needs a value" name)
            elif List.contains name flags && attached.IsNone then
                go { acc with Flags = acc.Flags.Add name } rest
            else
                usage (sprintf "Unknown option %s. See xfersuite --help" arg)
        | arg :: rest -> go { acc with Positional = acc.Positional @ [ arg ] } rest

    go { Positional = []; Options = []; Flags = Set.empty } args

let private single (name: string) (p: Parsed) =
    match p.Options |> List.filter (fun (n, _) -> n = name) with
    | [] -> None
    | [ _, value ] -> Some value
    | _ -> usage (sprintf "%s can be given only once" name)

let private all (name: string) (p: Parsed) =
    p.Options |> List.filter (fun (n, _) -> n = name) |> List.map snd

let private threshold (name: string) (text: string) =
    match Double.TryParse(text, Globalization.NumberStyles.Float, invariant) with
    | true, x when x > 0.0 && not (Double.IsInfinity x) -> float32 x
    | _ -> usage (sprintf "%s must be a number of µm above 0, not %s" name text)

let private filterPattern =
    Regex(@"^\s*([A-Za-z]+)\s*(<=|>=|==|!=|<|>)\s*(\S+)\s*$")

let private filterOf (text: string) =
    let m = filterPattern.Match text

    if not m.Success then
        usage (sprintf "Can't read the filter %s. Write it like SR<=20" text)

    let filter = [| for g in 1..3 -> m.Groups.[g].Value |]

    match Report.filterProblem filter with
    | Some problem -> usage problem
    | None -> filter

/// The error for a file that can't be analyzed, or None
let private inputProblem (path: string) =
    try
        if not (File.Exists path) then
            Some(Report.error "INPUT_NOT_FOUND" "There is no such file" path None)
        else
            match Metro.verify path with
            | 1
            | 2 -> None
            | 0 -> Some(Report.error "INPUT_NO_DATA" "The file has no data rows" path None)
            | _ ->
                match Metro.missingColumns path with
                | [||] -> Some(Report.error "INPUT_NOT_INLINEPOSITIONS" "The file isn't an Inlinepositions file" path (Some 1))
                | missing ->
                    Some(Report.error "INPUT_MISSING_COLUMNS" ("The file is missing columns: " + String.Join(", ", missing)) path (Some 1))
    with
    | (:? IOException
    | :? UnauthorizedAccessException) as e -> Some(Report.error "INPUT_UNREADABLE" e.Message path None)

/// Writes an error for each file that can't be analyzed, and stops if there are any
let private checkInputs (err: TextWriter) (paths: string list) =
    let problems = paths |> List.choose inputProblem

    if not problems.IsEmpty then
        for problem in problems do
            err.WriteLine(Json.compact problem)

        raise (Reported Exit.InvalidInput)

let private write (out: TextWriter) (target: string option) (text: string) =
    match target with
    | Some path ->
        try
            File.WriteAllText(path, text, Text.UTF8Encoding(false))
        with
        | (:? IOException
        | :? UnauthorizedAccessException) as e -> invalid "OUTPUT_UNWRITABLE" e.Message path
    | None -> out.Write(text)

let private readJson (code: string) (path: string) =
    if not (File.Exists path) then
        invalid "INPUT_NOT_FOUND" "There is no such file" path

    try
        Json.parse (File.ReadAllText path)
    with
    | :? FormatException as e -> invalid code ("The file isn't JSON: " + e.Message) path
    | (:? IOException
    | :? UnauthorizedAccessException) as e -> invalid "INPUT_UNREADABLE" e.Message path

let private logFiles (err: TextWriter) (files: Provenance.FileFacts []) =
    for f in files do
        err.WriteLine(sprintf "Read %s: %d rows, %d skipped" f.Name f.Rows f.Skipped)

let private logWarnings (err: TextWriter) (warnings: (string * string) []) =
    for code, message in warnings do
        err.WriteLine(sprintf "Warning %s: %s" code message)

let private analyze (args: string list) (out: TextWriter) (err: TextWriter) (now: DateTimeOffset) =
    let a =
        parse [ "--params"; "--threshold-x-um"; "--threshold-y-um"; "--filter"; "--out"; "--png" ] [ "--strict" ] args

    if (single "--png" a).IsSome then
        usage "--png isn't available yet. Save Plot in the app saves the image, with the same result JSON beside it"

    if a.Positional.IsEmpty then
        usage "Name at least one Inlinepositions file"

    let thresholdX = single "--threshold-x-um" a |> Option.map (threshold "--threshold-x-um")
    let thresholdY = single "--threshold-y-um" a |> Option.map (threshold "--threshold-y-um")
    let filters = all "--filter" a |> List.map filterOf |> Array.ofList

    let start =
        match single "--params" a with
        | None -> Report.defaults
        | Some path ->
            match Report.parametersOf Report.defaults (readJson "PARAMS_INVALID" path) with
            | Ok p -> p
            | Error message -> invalid "PARAMS_INVALID" message path

    let p =
        { start with
            ThresholdX = defaultArg thresholdX start.ThresholdX
            ThresholdY = defaultArg thresholdY start.ThresholdY
            Filters = Array.append start.Filters filters }

    checkInputs err a.Positional
    let run = Report.run (Array.ofList a.Positional) p
    let warnings = Report.warnings run
    logFiles err run.Files
    err.WriteLine(sprintf "%d pass, %d fail, %d missing" run.Result.Pass.Length run.Result.Fail.Length run.Result.Missing.Length)
    logWarnings err warnings
    write out (single "--out" a) (Report.resultText run version now)

    if a.Flags.Contains "--strict" && warnings.Length > 0 then
        Exit.Warnings
    else
        Exit.Success

let private validate (args: string list) (out: TextWriter) (err: TextWriter) =
    let a = parse [ "--out" ] [ "--strict" ] args

    if a.Positional.IsEmpty then
        usage "Name at least one Inlinepositions file"

    checkInputs err a.Positional
    let input = Provenance.readAll (Array.ofList a.Positional)
    let checks = Provenance.check input.Data.Positions
    let warnings = Provenance.warnings input.Files checks
    logFiles err input.Files
    logWarnings err warnings
    write out (single "--out" a) (Json.write (Report.validation input.Files checks) + "\n")

    if a.Flags.Contains "--strict" && warnings.Length > 0 then
        Exit.Warnings
    else
        Exit.Success

let private major (schemaVersion: string) = schemaVersion.Split('.').[0]

let private verify (args: string list) (out: TextWriter) (err: TextWriter) (now: DateTimeOffset) =
    let a = parse [ "--out" ] [] args

    let resultPath, given =
        match a.Positional with
        | [] -> usage "Name the result JSON to verify"
        | result :: files -> result, files

    let stored = readJson "RESULT_INVALID" resultPath
    let text name = Json.field name stored |> Option.bind Json.asString

    if text "schema" <> Some Report.ResultSchema then
        invalid "RESULT_INVALID" (sprintf "The file isn't an Inline Positions result: its schema isn't %s" Report.ResultSchema) resultPath

    match text "schemaVersion" with
    | Some v when major v = major Report.SchemaVersion -> ()
    | v ->
        invalid
            "RESULT_UNSUPPORTED"
            (sprintf "The result has schema version %s, and XferSuite %s reads version %s.x" (defaultArg v "(none)") version (major Report.SchemaVersion))
            resultPath

    match Json.field "analysisDefinition" stored |> Option.bind Json.asNumber with
    | Some d when d = float Provenance.AnalysisDefinition -> ()
    | d ->
        invalid
            "RESULT_UNSUPPORTED"
            (sprintf
                "The result uses analysis definition %s, and XferSuite %s computes definition %d"
                (d |> Option.map string |> Option.defaultValue "(none)")
                version
                Provenance.AnalysisDefinition)
            resultPath

    let p =
        match Json.field "parameters" stored |> Option.map (Report.parametersOf Report.defaults) with
        | Some (Ok p) -> p
        | Some (Error message) -> invalid "RESULT_INVALID" message resultPath
        | None -> invalid "RESULT_INVALID" "The result has no parameters" resultPath

    let inputs =
        match Json.field "inputs" stored |> Option.bind Json.asArray with
        | Some (_ :: _ as inputs) -> inputs
        | _ -> invalid "RESULT_INVALID" "The result names no input files" resultPath

    let names =
        inputs
        |> List.map (fun input ->
            match Json.field "name" input |> Option.bind Json.asString with
            | Some name when name <> "" && Path.GetFileName name = name -> name
            | _ -> invalid "RESULT_INVALID" "Each input must have the name of a file" resultPath)

    for g in given do
        if not (names |> List.exists (fun n -> String.Equals(n, Path.GetFileName g, StringComparison.OrdinalIgnoreCase))) then
            usage (sprintf "%s isn't one of the result's inputs: %s" g (String.Join(", ", names)))

    let folder = Path.GetDirectoryName(Path.GetFullPath resultPath)

    // XferPrint names every file Inlinepositions.txt, so inputs often share a name. Each given
    // file is used once, in order, for the next input with its name.
    let mutable unused = given

    let locate (name: string) =
        let byName comparison =
            unused |> List.tryFindIndex (fun g -> String.Equals(Path.GetFileName g, name, comparison))

        match byName StringComparison.Ordinal |> Option.orElse (byName StringComparison.OrdinalIgnoreCase) with
        | Some i ->
            let path = List.item i unused
            unused <- List.removeAt i unused
            path
        | None when names |> List.filter (fun n -> n = name) |> List.length > 1 ->
            usage (
                sprintf
                    "The result has %d inputs named %s. Give the files after the result, in the order they were merged"
                    (names |> List.filter (fun n -> n = name) |> List.length)
                    name
            )
        | None -> Path.Combine(folder, name)

    let paths = names |> List.map locate

    match unused with
    | [] -> ()
    | extra :: _ -> usage (sprintf "%s is one file more than the result's inputs named %s" extra (Path.GetFileName extra))
    checkInputs err paths
    let run = Report.run (Array.ofList paths) p

    // A given file is matched to its input ignoring case, so compare it under the stored name
    let named =
        { run with
            Files = Array.map2 (fun name (facts: Provenance.FileFacts) -> { facts with Name = name }) (Array.ofList names) run.Files }

    let differences = Report.differences stored (Report.result named version now)

    let inputJson =
        List.zip3 inputs paths (List.ofArray run.Files)
        |> List.map (fun (input, path, facts) ->
            let unchanged = (Json.field "sha256" input |> Option.bind Json.asString) = Some facts.Sha256
            if not unchanged then err.WriteLine(sprintf "Changed since the result was made: %s" path)

            Json.Object [ "name", Json.String facts.Name
                          "path", Json.String path
                          "sha256", Json.String facts.Sha256
                          "unchanged", Json.Bool unchanged ])

    let shown = 20

    for path, s, r in List.truncate shown differences do
        err.WriteLine(sprintf "Differs at %s: %s in the result, %s now" path s r)

    if differences.Length > shown then
        err.WriteLine(sprintf "and %d more differences" (differences.Length - shown))

    err.WriteLine(if differences.IsEmpty then "The result matches" else "The result doesn't match")

    let verification =
        Json.Object [ "schema", Json.String Report.VerificationSchema
                      "schemaVersion", Json.String Report.SchemaVersion
                      "result", Json.String(if differences.IsEmpty then "match" else "mismatch")
                      "analysisDefinition", Json.int Provenance.AnalysisDefinition
                      "app", Json.Object [ "name", Json.String "XferSuite"; "version", Json.String version ]
                      "inputs", Json.Array inputJson
                      "differences",
                      Json.Array [ for path, s, r in differences ->
                                       Json.Object [ "path", Json.String path
                                                     "stored", Json.String s
                                                     "recomputed", Json.String r ] ] ]

    write out (single "--out" a) (Json.write verification + "\n")
    if differences.IsEmpty then Exit.Success else Exit.Mismatch

/// The JSON Schema of a result
let resultSchema () =
    use stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("inline-result.schema.json")
    use reader = new StreamReader(stream)
    // The same text on every system, whatever line ends the checkout gave the file
    reader.ReadToEnd().Replace("\r\n", "\n")

let private schema (args: string list) (out: TextWriter) =
    let a = parse [ "--out" ] [] args

    match a.Positional with
    | [ "inline-result" ] ->
        write out (single "--out" a) (resultSchema ())
        Exit.Success
    | [] -> usage "Name a schema: inline-result"
    | name :: _ -> usage (sprintf "Unknown schema %s. The schemas are: inline-result" name)

let private versionCommand (args: string list) (out: TextWriter) =
    let a = parse [] [ "--json" ] args

    if not a.Positional.IsEmpty then
        usage "version takes no arguments but --json"

    if a.Flags.Contains "--json" then
        Json.Object [ "schema", Json.String "xfersuite.version"
                      "schemaVersion", Json.String Report.SchemaVersion
                      "name", Json.String "XferSuite"
                      "version", Json.String version
                      "analysisDefinition", Json.int Provenance.AnalysisDefinition
                      "schemas",
                      Json.Object [ for s in [ Report.ResultSchema; Report.ValidationSchema; Report.VerificationSchema; Report.ErrorSchema ] ->
                                        s, Json.String Report.SchemaVersion ]
                      "runtime", Json.String RuntimeInformation.FrameworkDescription
                      "os", Json.String(RuntimeInformation.OSDescription.Trim()) ]
        |> Json.write
        |> fun text -> out.Write(text + "\n")
    else
        out.Write(sprintf "XferSuite %s, analysis definition %d\n" version Provenance.AnalysisDefinition)

    Exit.Success

/// <summary>Runs a command</summary>
/// <param name="now">When the command runs, written as generatedAt</param>
/// <returns>The exit code</returns>
let run (argv: string []) (out: TextWriter) (err: TextWriter) (now: DateTimeOffset) =
    try
        try
            match List.ofArray argv with
            | [] ->
                err.Write(help)
                Exit.Usage
            | args when args |> List.exists (fun a -> a = "--help" || a = "-h") ->
                out.Write(help)
                Exit.Success
            | [ "help" ] ->
                out.Write(help)
                Exit.Success
            | [ "--version" ] -> versionCommand [] out
            | "version" :: rest -> versionCommand rest out
            | "schema" :: rest -> schema rest out
            | "inline" :: "analyze" :: rest -> analyze rest out err now
            | "inline" :: "validate" :: rest -> validate rest out err
            | "inline" :: "verify" :: rest -> verify rest out err now
            | [ "inline" ] -> usage "Name an inline command: analyze, validate or verify"
            | "inline" :: command :: _ ->
                usage (sprintf "Unknown inline command %s. The commands are analyze, validate and verify" command)
            | command :: _ -> usage (sprintf "Unknown command %s. See xfersuite --help" command)
        with
        | Reported status -> status
        | CliError (code, message, file, line, status) ->
            err.WriteLine(Json.compact (Report.error code message file line))
            status
        | e ->
            err.WriteLine(e.ToString())
            err.WriteLine(Json.compact (Report.error "INTERNAL" e.Message null None))
            Exit.Internal
    finally
        out.Flush()
        err.Flush()
