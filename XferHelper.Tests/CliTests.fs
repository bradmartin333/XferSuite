module XferHelper.Tests.CliTests

open System
open System.IO
open Xunit
open XferHelper
open XferHelper.Tests.Baseline
open XferSuite.Cli

let private at = DateTimeOffset(2026, 12, 17, 9, 4, 5, TimeSpan.Zero)

/// Runs a command, returning its exit code, standard output and standard error
let private xfersuite (args: string list) =
    use out = new StringWriter()
    use err = new StringWriter()
    let code = Cli.run (Array.ofList args) out err at
    code, out.ToString(), err.ToString()

/// A folder of files, deleted afterwards
let private inFolder (files: (string * string list) list) (test: string -> unit) =
    let folder = Path.Combine(Path.GetTempPath(), "xfersuite-" + Guid.NewGuid().ToString("N"))
    Directory.CreateDirectory folder |> ignore

    try
        for name, lines in files do
            File.WriteAllLines(Path.Combine(folder, name), lines)

        test folder
    finally
        Directory.Delete(folder, true)

/// The one-line errors written to standard error
let private errors (err: string) =
    err.Split('\n')
    |> Array.filter (fun line -> line.StartsWith "{")
    |> Array.map (fun line -> Json.parse line)

let private code (error: Json.Value) =
    Json.field "code" error |> Option.bind Json.asString |> Option.get

[<Fact>]
let ``the result is the one XferHelper makes for the app`` () =
    inFolder [ "a.txt", mainFile (); "b.txt", secondFile () ] (fun folder ->
        let a, b, out = Path.Combine(folder, "a.txt"), Path.Combine(folder, "b.txt"), Path.Combine(folder, "r.json")
        let status, stdout, stderr = xfersuite [ "inline"; "analyze"; a; b; "--out"; out ]
        Assert.Equal(Cli.Exit.Success, status)
        Assert.Equal("", stdout)
        Assert.Contains("Read a.txt: 401 rows, 1 skipped", stderr)
        Assert.Contains("Warning DUPLICATE_SITES", stderr)

        let expected = Report.resultText (Report.run [| a; b |] Report.defaults) Cli.version at
        Assert.Equal(expected, File.ReadAllText out)

        // Without --out, to standard output
        let _, stdout, _ = xfersuite [ "inline"; "analyze"; a; b ]
        Assert.Equal(expected, stdout))

[<Fact>]
let ``thresholds, filters and parameters files change the parameters`` () =
    inFolder [ "a.txt", mainFile () ] (fun folder ->
        let a = Path.Combine(folder, "a.txt")
        let paramsPath = Path.Combine(folder, "p.json")

        File.WriteAllText(
            paramsPath,
            Json.write (Report.parametersJson { Report.defaults with TargetYield = 99.0f; Filters = [| [| "RR"; "=="; "2" |] |] })
        )

        let _, stdout, _ =
            xfersuite [ "inline"; "analyze"; a; "--params"; paramsPath; "--threshold-x-um=1.5"; "--threshold-y-um"; "1.5"; "--filter"; "XE < 0.001" ]

        let expected =
            { Report.defaults with
                ThresholdX = 1.5f
                ThresholdY = 1.5f
                TargetYield = 99.0f
                Filters = [| [| "RR"; "=="; "2" |]; [| "XE"; "<"; "0.001" |] |] }

        let result = Json.parse stdout
        Assert.Equal(Ok expected, Report.parametersOf Report.defaults result)
        Assert.Empty(Json.differences (Report.result (Report.run [| a |] expected) Cli.version at) result)

        // A whole result works as a parameters file
        File.WriteAllText(paramsPath, stdout)
        let _, again, _ = xfersuite [ "inline"; "analyze"; a; "--params"; paramsPath ]
        Assert.Equal(stdout, again))

[<Fact>]
let ``strict exits with 1 when there are warnings, and still writes the result`` () =
    let clean =
        [ Metro.CSVschema
          TestData.normalLine 1 10.0 20.0 (1, 1, 1, 1) (1, 1) 0.001 -0.002 " PASS " " PASS " 0.5
          TestData.normalLine 2 10.5 20.0 (1, 1, 1, 1) (1, 2) 0.0015 -0.001 " PASS " " PASS " 0.6 ]

    inFolder [ "a.txt", mainFile (); "clean.txt", clean ] (fun folder ->
        let status, stdout, _ = xfersuite [ "inline"; "analyze"; Path.Combine(folder, "a.txt"); "--strict" ]
        Assert.Equal(Cli.Exit.Warnings, status)
        Assert.NotEmpty(stdout)

        let status, _, _ = xfersuite [ "inline"; "analyze"; Path.Combine(folder, "clean.txt"); "--strict" ]
        Assert.Equal(Cli.Exit.Success, status))

[<Fact>]
let ``files that can't be analyzed are each reported, with exit code 2`` () =
    inFolder [ "cols.txt", [ "Num\tX\tY"; "1\t2\t3" ]; "empty.txt", [] ] (fun folder ->
        let missing = Path.Combine(folder, "nope.txt")
        let cols = Path.Combine(folder, "cols.txt")
        let empty = Path.Combine(folder, "empty.txt")
        let status, stdout, stderr = xfersuite [ "inline"; "analyze"; missing; cols; empty ]
        Assert.Equal(Cli.Exit.InvalidInput, status)
        Assert.Equal("", stdout)
        let found = errors stderr
        Assert.Equal<string []>([| "INPUT_NOT_FOUND"; "INPUT_MISSING_COLUMNS"; "INPUT_NO_DATA" |], found |> Array.map code)
        Assert.Equal(Some(Json.String cols), Json.field "file" found.[1])
        Assert.Equal(Some(Json.Number 1.0), Json.field "line" found.[1])
        Assert.Contains("Yield_Measure", Json.field "message" found.[1] |> Option.bind Json.asString |> Option.get)
        Assert.Equal(Some(Json.String "xfersuite.error"), Json.field "schema" found.[0]))

[<Theory>]
[<InlineData("inline analyze")>]
[<InlineData("inline analyze a.txt --threshold-x-um ten")>]
[<InlineData("inline analyze a.txt --threshold-x-um -1")>]
[<InlineData("inline analyze a.txt --threshold-x-um 1 --threshold-x-um 2")>]
[<InlineData("inline analyze a.txt --filter SR=<20")>]
[<InlineData("inline analyze a.txt --filter Q<20")>]
[<InlineData("inline analyze a.txt --png s.png")>]
[<InlineData("inline analyze a.txt --out")>]
[<InlineData("inline analyze a.txt --colour")>]
[<InlineData("inline")>]
[<InlineData("inline plot a.txt")>]
[<InlineData("plot")>]
[<InlineData("schema")>]
[<InlineData("schema inline-results")>]
[<InlineData("version 2")>]
[<InlineData("inline verify")>]
let ``usage errors exit with 3, before any file is read`` (args: string) =
    let status, stdout, stderr = xfersuite (List.ofArray (args.Split ' '))
    Assert.Equal(Cli.Exit.Usage, status)
    Assert.Equal("", stdout)
    Assert.Equal<string []>([| "USAGE" |], errors stderr |> Array.map code)

[<Fact>]
let ``help and version`` () =
    let status, _, stderr = xfersuite []
    Assert.Equal(Cli.Exit.Usage, status)
    Assert.Contains("xfersuite inline analyze", stderr)

    let status, stdout, _ = xfersuite [ "inline"; "analyze"; "--help" ]
    Assert.Equal(Cli.Exit.Success, status)
    Assert.Contains("Exit codes", stdout)

    let _, stdout, _ = xfersuite [ "version" ]
    Assert.Equal(sprintf "XferSuite %s, analysis definition 1\n" Cli.version, stdout)

    let v = Json.parse (let _, stdout, _ = xfersuite [ "version"; "--json" ] in stdout)
    Assert.Equal(Some(Json.String Cli.version), Json.field "version" v)
    Assert.Equal(Some(Json.Number 1.0), Json.field "analysisDefinition" v)
    Assert.Equal(Some(Json.String "1.0"), v |> Json.field "schemas" |> Option.bind (Json.field "xfersuite.inline.result"))

/// The repository's folder
let private repo =
    let rec root (dir: DirectoryInfo) =
        if File.Exists(Path.Combine(dir.FullName, "XferSuite.sln")) then dir.FullName else root dir.Parent

    root (DirectoryInfo AppContext.BaseDirectory)

[<Fact>]
let ``the version is the app's`` () =
    // MainMenu.cs is where the app's version is written; Set-Version.ps1 keeps them alike
    let menu = File.ReadAllText(Path.Combine(repo, "XferSuite", "MainMenu.cs"))
    let number (pattern: string) = Text.RegularExpressions.Regex.Match(menu, pattern).Groups.[1].Value
    Assert.Equal(number @"MajorVersion = (\d+);" + "." + number @"MinorVerson = (\d+);", Cli.version)

[<Fact>]
let ``validate checks files without analyzing them`` () =
    inFolder [ "a.txt", mainFile () ] (fun folder ->
        let status, stdout, stderr = xfersuite [ "inline"; "validate"; Path.Combine(folder, "a.txt") ]
        Assert.Equal(Cli.Exit.Success, status)
        Assert.Contains("Warning ODD_PRINT_ROWS", stderr)
        let v = Json.parse stdout
        Assert.Equal(Some(Json.String "xfersuite.inline.validation"), Json.field "schema" v)

        let status, _, _ = xfersuite [ "inline"; "validate"; Path.Combine(folder, "a.txt"); "--strict" ]
        Assert.Equal(Cli.Exit.Warnings, status)

        let status, _, stderr = xfersuite [ "inline"; "validate"; Path.Combine(folder, "b.txt") ]
        Assert.Equal(Cli.Exit.InvalidInput, status)
        Assert.Equal<string []>([| "INPUT_NOT_FOUND" |], errors stderr |> Array.map code))

let private verification (stdout: string) =
    let v = Json.parse stdout
    Json.field "result" v |> Option.bind Json.asString |> Option.get, v

[<Fact>]
let ``verify finds the files beside the result, or as given, and matches`` () =
    inFolder [ "a.txt", mainFile (); "b.txt", secondFile () ] (fun folder ->
        let a, b, r = Path.Combine(folder, "a.txt"), Path.Combine(folder, "b.txt"), Path.Combine(folder, "r.json")
        xfersuite [ "inline"; "analyze"; a; b; "--filter"; "SR<=5"; "--threshold-x-um"; "0.7"; "--out"; r ] |> ignore

        let status, stdout, stderr = xfersuite [ "inline"; "verify"; r ]
        Assert.Equal(Cli.Exit.Success, status)
        Assert.Contains("The result matches", stderr)
        let result, v = verification stdout
        Assert.Equal("match", result)
        Assert.Equal(Some(Json.Array []), Json.field "differences" v)

        // Moved away from its files, which are then given
        let elsewhere = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N") + ".json")
        File.Copy(r, elsewhere)

        try
            let status, _, _ = xfersuite [ "inline"; "verify"; elsewhere; b; a ]
            Assert.Equal(Cli.Exit.Success, status)

            let status, _, stderr = xfersuite [ "inline"; "verify"; elsewhere ]
            Assert.Equal(Cli.Exit.InvalidInput, status)
            Assert.Equal<string []>([| "INPUT_NOT_FOUND"; "INPUT_NOT_FOUND" |], errors stderr |> Array.map code)

            let status, _, _ = xfersuite [ "inline"; "verify"; elsewhere; Path.Combine(folder, "c.txt") ]
            Assert.Equal(Cli.Exit.Usage, status)
        finally
            File.Delete elsewhere)

[<Fact>]
let ``verify matches a file whose name differs only in case`` () =
    inFolder [ "Inlinepositions.txt", mainFile () ] (fun folder ->
        let original, r = Path.Combine(folder, "Inlinepositions.txt"), Path.Combine(folder, "r.json")
        xfersuite [ "inline"; "analyze"; original; "--out"; r ] |> ignore
        let upper = Path.Combine(folder, "copy", "INLINEPOSITIONS.TXT")
        Directory.CreateDirectory(Path.GetDirectoryName upper) |> ignore
        File.Copy(original, upper)

        let status, stdout, _ = xfersuite [ "inline"; "verify"; r; upper ]
        let result, v = verification stdout
        Assert.Equal(Some(Json.Array []), Json.field "differences" v)
        Assert.Equal("match", result)
        Assert.Equal(Cli.Exit.Success, status)

        // Found beside the result, where the file system ignores case
        File.Delete original
        File.Copy(upper, Path.Combine(folder, "INLINEPOSITIONS.TXT"))

        if File.Exists original then
            let status, _, _ = xfersuite [ "inline"; "verify"; r ]
            Assert.Equal(Cli.Exit.Success, status))

[<Fact>]
let ``verify takes files with the same name in the order they were merged`` () =
    // XferPrint names every file Inlinepositions.txt, so merged runs come from different folders
    inFolder [] (fun folder ->
        let run1, run2 = Path.Combine(folder, "run1"), Path.Combine(folder, "run2")
        Directory.CreateDirectory run1 |> ignore
        Directory.CreateDirectory run2 |> ignore
        let a, b = Path.Combine(run1, "Inlinepositions.txt"), Path.Combine(run2, "Inlinepositions.txt")
        File.WriteAllLines(a, mainFile ())
        File.WriteAllLines(b, secondFile ())
        let r = Path.Combine(folder, "r.json")
        xfersuite [ "inline"; "analyze"; a; b; "--out"; r ] |> ignore

        let status, _, _ = xfersuite [ "inline"; "verify"; r; a; b ]
        Assert.Equal(Cli.Exit.Success, status)

        // In the other order, each is in the other's place
        let status, _, _ = xfersuite [ "inline"; "verify"; r; b; a ]
        Assert.Equal(Cli.Exit.Mismatch, status)

        // The result's folder can't hold both
        let status, _, stderr = xfersuite [ "inline"; "verify"; r ]
        Assert.Equal(Cli.Exit.Usage, status)
        Assert.Contains("in the order they were merged", stderr)

        // One file too many
        let status, _, _ = xfersuite [ "inline"; "verify"; r; a; b; a ]
        Assert.Equal(Cli.Exit.Usage, status))

[<Fact>]
let ``verify reports a changed file or a changed number, with exit code 4`` () =
    inFolder [ "a.txt", mainFile () ] (fun folder ->
        let a, r = Path.Combine(folder, "a.txt"), Path.Combine(folder, "r.json")
        xfersuite [ "inline"; "analyze"; a; "--out"; r ] |> ignore
        let stored = File.ReadAllText r

        File.WriteAllText(r, stored.Replace("\"pass\": 395", "\"pass\": 396"))
        let status, stdout, stderr = xfersuite [ "inline"; "verify"; r ]
        Assert.Equal(Cli.Exit.Mismatch, status)
        Assert.Contains("Differs at totals.pass: 396 in the result, 395 now", stderr)
        let result, v = verification stdout
        Assert.Equal("mismatch", result)

        Assert.Equal(
            Some(Json.Array [ Json.Object [ "path", Json.String "totals.pass"; "stored", Json.String "396"; "recomputed", Json.String "395" ] ]),
            Json.field "differences" v
        )

        File.WriteAllText(r, stored)
        File.AppendAllLines(a, [ (mainFile ()).[1] ])
        let status, stdout, stderr = xfersuite [ "inline"; "verify"; r ]
        Assert.Equal(Cli.Exit.Mismatch, status)
        Assert.Contains("Changed since the result was made", stderr)
        let _, v = verification stdout
        Assert.Equal(Some(Json.Bool false), v |> Json.field "inputs" |> Option.bind Json.asArray |> Option.map List.head |> Option.bind (Json.field "unchanged")))

[<Theory>]
[<InlineData("not json", "RESULT_INVALID")>]
[<InlineData("{\"schema\": \"xfersuite.inline.validation\"}", "RESULT_INVALID")>]
[<InlineData("{\"schema\": \"xfersuite.inline.result\", \"schemaVersion\": \"2.0\"}", "RESULT_UNSUPPORTED")>]
[<InlineData("{\"schema\": \"xfersuite.inline.result\", \"schemaVersion\": \"1.3\", \"analysisDefinition\": 2}", "RESULT_UNSUPPORTED")>]
[<InlineData("{\"schema\": \"xfersuite.inline.result\", \"schemaVersion\": \"1.0\", \"analysisDefinition\": 1, \"parameters\": {}, \"inputs\": [{\"name\": \"../a.txt\"}]}", "RESULT_INVALID")>]
let ``verify refuses what isn't a result it can recompute`` (text: string, expected: string) =
    inFolder [ "r.json", [ text ] ] (fun folder ->
        let status, _, stderr = xfersuite [ "inline"; "verify"; Path.Combine(folder, "r.json") ]
        Assert.Equal(Cli.Exit.InvalidInput, status)
        Assert.Equal<string []>([| expected |], errors stderr |> Array.map code))

/// <summary>
/// The problems with a value against a JSON Schema, for the keywords the result's schema uses.
/// Fields the schema doesn't describe are problems too, so the schema can't fall behind.
/// </summary>
let rec private problems (root: Json.Value) (schema: Json.Value) (path: string) (v: Json.Value) : string list =
    let get name = Json.field name schema

    match get "$ref" |> Option.bind Json.asString with
    | Some reference ->
        let target = reference.TrimStart('#', '/').Split('/') |> Array.fold (fun s name -> Json.field name s |> Option.get) root
        problems root target path v
    | None ->
        let isType (t: string) =
            match t, v with
            | "object", Json.Object _
            | "array", Json.Array _
            | "string", Json.String _
            | "boolean", Json.Bool _
            | "null", Json.Null
            | "number", Json.Number _ -> true
            | "integer", Json.Number x -> x = Math.Floor x
            | _ -> false

        [ match get "type" with
          | Some (Json.String t) -> if not (isType t) then sprintf "%s is not %s" path t
          | Some (Json.Array ts) ->
              if not (ts |> List.exists (Json.asString >> Option.get >> isType)) then sprintf "%s is not %A" path ts
          | _ -> ()

          match get "const" with
          | Some c when c <> v -> sprintf "%s is not %s" path (Json.write c)
          | _ -> ()

          match get "enum" with
          | Some (Json.Array values) when not (List.contains v values) -> sprintf "%s is not one of the values" path
          | _ -> ()

          match get "oneOf" with
          | Some (Json.Array options) ->
              if options |> List.filter (fun o -> (problems root o path v).IsEmpty) |> List.length <> 1 then
                  sprintf "%s matches not one option" path
          | _ -> ()

          match v with
          | Json.Object fields ->
              let properties = get "properties"

              for name in get "required" |> Option.bind Json.asArray |> Option.defaultValue [] do
                  let name = Json.asString name |> Option.get
                  if Json.field name v = None then sprintf "%s.%s is missing" path name

              for name, item in fields do
                  match properties |> Option.bind (Json.field name) with
                  | Some s -> yield! problems root s (path + "." + name) item
                  | None -> sprintf "%s.%s isn't in the schema" path name
          | Json.Array items ->
              let count = float items.Length

              match get "minItems" |> Option.bind Json.asNumber with
              | Some n when count < n -> sprintf "%s has too few items" path
              | _ -> ()

              match get "maxItems" |> Option.bind Json.asNumber with
              | Some n when count > n -> sprintf "%s has too many items" path
              | _ -> ()

              match get "items" with
              | Some s ->
                  for i, item in List.indexed items do
                      yield! problems root s (sprintf "%s[%d]" path i) item
              | None -> ()
          | _ -> () ]

[<Fact>]
let ``results match the schema, which describes every field`` () =
    let status, text, _ = xfersuite [ "schema"; "inline-result" ]
    Assert.Equal(Cli.Exit.Success, status)
    let schema = Json.parse text
    Assert.Equal(Some(Json.String Report.ResultSchema), schema |> Json.field "properties" |> Option.bind (Json.field "schema") |> Option.bind (Json.field "const"))

    let tiny =
        [ Metro.CSVschema
          TestData.normalLine 1 10.0 20.0 (1, 1, 1, 1) (1, 1) 999.0 999.0 " FAIL " " NA " 999.0 ]

    // A placed row whose Yield_Measure isn't PASS passes, even with no error
    let noError =
        [ Metro.CSVschema
          TestData.normalLine 1 10.0 20.0 (1, 1, 1, 1) (1, 1) nan 0.001 " FAIL " " FAIL " 0.5 ]

    inFolder [ "a.txt", mainFile (); "b.txt", secondFile (); "odd.txt", oddTokensFile (); "tiny.txt", tiny; "nan.txt", noError ] (fun folder ->
        let path name = Path.Combine(folder, name)

        for files, p in
            [ [| "a.txt"; "b.txt" |], Report.defaults
              [| "odd.txt" |], { Report.defaults with RemoveFittedTransform = true; Filters = [| [| "SR"; "<="; "5" |] |] }
              [| "tiny.txt" |], Report.defaults
              [| "nan.txt" |], Report.defaults
              [| "nan.txt" |], { Report.defaults with RemoveFittedTransform = true }
              [| "a.txt" |], { Report.defaults with Filters = [| [| "SR"; ">"; "1000" |] |] } ] do
            let result = Report.result (Report.run (Array.map path files) p) Cli.version at
            Assert.Equal<string list>([], problems schema schema "" result))

[<Fact>]
let ``the schema checker finds problems`` () =
    let schema = Json.parse (let _, text, _ = xfersuite [ "schema"; "inline-result" ] in text)

    inFolder [ "a.txt", mainFile () ] (fun folder ->
        let result = Report.result (Report.run [| Path.Combine(folder, "a.txt") |] Report.defaults) Cli.version at

        let changed =
            match result with
            | Json.Object fields ->
                Json.Object(
                    (fields |> List.filter (fun (n, _) -> n <> "checks"))
                    @ [ "extra", Json.Null; "analysisDefinition", Json.Number 1.5 ]
                )
            | v -> v

        Assert.Equal<string list>(
            [ ".checks is missing"; ".extra isn't in the schema"; ".analysisDefinition is not integer" ],
            problems schema schema "" changed
            |> List.filter (fun p -> p.Contains "checks" || p.Contains "extra" || p.StartsWith ".analysisDefinition is")
        ))

[<Fact>]
let ``the sample file is the baseline's main file`` () =
    // CI analyzes it on Windows and verifies the result on Windows and Linux
    let sample = Path.Combine(repo, "samples", "inlinepositions-synthetic.txt")
    Assert.Equal<string list>(mainFile (), File.ReadAllLines sample |> List.ofArray)
