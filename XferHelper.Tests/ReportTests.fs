module XferHelper.Tests.ReportTests

open System
open System.IO
open Xunit
open XferHelper
open XferHelper.Tests.TestData
open XferHelper.Tests.Baseline

let private at = DateTimeOffset(2026, 12, 17, 9, 4, 5, TimeSpan.FromHours -6.0)

let private get (path: string list) (v: Json.Value) =
    path
    |> List.fold
        (fun v (step: string) ->
            match Int32.TryParse step with
            | true, i -> v |> Json.asArray |> Option.get |> List.item i
            | _ -> v |> Json.field step |> Option.get)
        v

let private text path v = Json.write (get path v)

[<Fact>]
let ``result of the baseline file has the window's numbers`` () =
    withFile (mainFile ()) (fun path ->
        let r = Report.result (Report.run [| path |] Report.defaults) "5.0" at
        Assert.Equal("\"xfersuite.inline.result\"", text [ "schema" ] r)
        Assert.Equal("\"1.0\"", text [ "schemaVersion" ] r)
        Assert.Equal("1", text [ "analysisDefinition" ] r)
        Assert.Equal("\"2026-12-17T15:04:05Z\"", text [ "generatedAt" ] r)
        Assert.Equal("\"5.0\"", text [ "app"; "version" ] r)
        Assert.Equal("401", text [ "inputs"; "0"; "rows" ] r)
        Assert.Equal("1", text [ "inputs"; "0"; "skipped" ] r)
        Assert.Equal("395", text [ "totals"; "pass" ] r)
        Assert.Equal("3", text [ "totals"; "fail" ] r)
        Assert.Equal("3", text [ "totals"; "missing" ] r)
        Assert.Equal("98.503741", text [ "totals"; "functionalYieldPct" ] r)
        Assert.Equal("0.3", text [ "totals"; "x"; "medianUm" ] r)
        Assert.Equal("1.907", text [ "totals"; "x"; "threeSigmaUm" ] r)
        Assert.Equal("1.168", text [ "totals"; "y"; "threeSigmaUm" ] r)
        Assert.Equal("1", text [ "toolVerdict"; "failedButPassed" ] r)
        Assert.Equal("3", text [ "toolVerdict"; "passedButFailed" ] r)
        Assert.Equal("[1, 2, 1, 1]", text [ "prints"; "1"; "region" ] r)
        Assert.Equal("101", text [ "prints"; "1"; "rows" ] r)
        Assert.Equal("3.397", text [ "prints"; "2"; "x"; "threeSigmaUm" ] r)
        Assert.Equal("-7.46433", text [ "prints"; "0"; "placement"; "rotationUrad" ] r)
        Assert.Equal("null", text [ "prints"; "0"; "placement"; "residualRotationUrad" ] r)

        let codes =
            get [ "warnings" ] r
            |> Json.asArray
            |> Option.get
            |> List.map (fun w -> text [ "code" ] w)

        Assert.Equal<string list>(
            [ "\"SKIPPED_ROWS\""; "\"DUPLICATE_SITES\""; "\"ODD_PRINT_ROWS\""; "\"TOOL_VERDICT_DIFFERS\"" ],
            codes
        ))

[<Fact>]
let ``the same run writes the same text, and it reads back unchanged`` () =
    withFile (mainFile ()) (fun path ->
        let p = { Report.defaults with Filters = [| [| "SR"; "<="; "5" |] |]; RemoveFittedTransform = true }
        let first = Report.resultText (Report.run [| path |] p) "5.0" at
        let second = Report.resultText (Report.run [| path |] p) "5.0" at
        Assert.Equal(first, second)
        Assert.Empty(Json.differences (Json.parse first) (Report.result (Report.run [| path |] p) "5.0" at)))

[<Fact>]
let ``parameters read back as they were written, from a result too`` () =
    let p =
        { Report.defaults with
            ThresholdX = 0.7f
            TargetYield = 99.5f
            Filters = [| [| "XE"; "<"; "0.001" |]; [| "TScore"; "!="; "5" |] |]
            RemoveMedianError = false }

    Assert.Equal(Ok p, Report.parametersOf Report.defaults (Report.parametersJson p))

    withFile (singleFormatFile ()) (fun path ->
        let result = Report.result (Report.run [| path |] p) "5.0" at
        Assert.Equal(Ok p, Report.parametersOf Report.defaults result))

[<Fact>]
let ``parameters with more than 6 decimals are written so they read back exactly`` () =
    let p =
        { Report.defaults with
            ThresholdX = 1.2345678f
            ThresholdY = 0.0000001f
            TargetSigma = 0.1234567f
            TargetYield = 99.5f
            PrintThresholdX = 0.00012345678f
            PrintThresholdY = 0.1f }

    // Pinned text, as net472 and net10.0 must write the same
    Assert.Equal(
        "{\"thresholdXUm\":1.2345678,\"thresholdYUm\":1E-07,\"targetSigmaUm\":0.1234567,\"targetYieldPct\":99.5,"
        + "\"filters\":[],\"printThresholdXUm\":0.00012345678,\"printThresholdYUm\":0.1,"
        + "\"removeMedianError\":true,\"removeFittedTransform\":false}",
        Json.compact (Report.parametersJson p)
    )

    withFile (mainFile ()) (fun path ->
        let text = Report.resultText (Report.run [| path |] p) "5.0" at
        let stored = Json.parse text
        Assert.Equal(Ok p, Report.parametersOf Report.defaults stored)

        let read =
            match Report.parametersOf Report.defaults stored with
            | Ok read -> read
            | Error message -> failwith message

        Assert.Empty(Report.differences stored (Report.result (Report.run [| path |] read) "5.0" at)))

[<Fact>]
let ``parameters that aren't given keep the starting values, and wrong ones are reported`` () =
    let partial = Json.parse "{\"thresholdXUm\": 1.5, \"somethingNew\": 1}"
    Assert.Equal(Ok { Report.defaults with ThresholdX = 1.5f }, Report.parametersOf Report.defaults partial)

    let wrong =
        Json.parse "{\"thresholdXUm\": \"1.5\", \"removeMedianError\": 1, \"filters\": [{\"field\": \"Q\", \"comparison\": \"<\", \"value\": \"1\"}]}"

    match Report.parametersOf Report.defaults wrong with
    | Ok _ -> failwith "Expected an error"
    | Error message ->
        Assert.Contains("thresholdXUm must be a number", message)
        Assert.Contains("removeMedianError must be true or false", message)
        Assert.Contains("Unknown filter field Q", message)

    Assert.Equal(Error "The parameters must be a JSON object", Report.parametersOf Report.defaults (Json.Array []))

[<Fact>]
let ``filterProblem accepts what the app's filter table can hold`` () =
    Assert.Equal(None, Report.filterProblem [| "SR"; "<="; "20" |])
    Assert.Equal(None, Report.filterProblem [| "XE"; "!="; "-0.001" |])
    Assert.True((Report.filterProblem [| "SR"; "=<"; "20" |]).IsSome)
    Assert.True((Report.filterProblem [| "SR"; "<="; "twenty" |]).IsSome)
    Assert.True((Report.filterProblem [| "SR"; "<=" |]).IsSome)

/// A file small enough to pin the whole result text, so the schema's layout can't change unseen
let private tiny =
    [ Metro.CSVschema
      normalLine 1 10.0 20.0 (1, 1, 1, 1) (1, 1) 0.001 -0.002 " PASS " " PASS " 0.5
      normalLine 2 10.5 20.0 (1, 1, 1, 1) (1, 2) 0.0015 -0.001 " PASS " " FAIL " 0.6
      normalLine 3 11.0 20.0 (1, 1, 1, 1) (1, 3) 999.0 999.0 " FAIL " " NA " 999.0 ]

[<Fact>]
let ``the whole result of a small file`` () =
    let path = tempFile tiny
    File.SetLastWriteTimeUtc(path, DateTime(2026, 12, 4, 14, 21, 0, DateTimeKind.Utc))

    try
        let r = Report.run [| path |] Report.defaults
        let sha = r.Files.[0].Sha256

        let expected =
            String.Join(
                "\n",
                [ "{"
                  "  \"schema\": \"xfersuite.inline.result\","
                  "  \"schemaVersion\": \"1.0\","
                  "  \"analysisDefinition\": 1,"
                  "  \"generatedAt\": \"2026-12-17T15:04:05Z\","
                  "  \"app\": {"
                  "    \"name\": \"XferSuite\","
                  "    \"version\": \"5.0\""
                  "  },"
                  "  \"inputs\": ["
                  "    {"
                  sprintf "      \"name\": \"%s\"," (Path.GetFileName path)
                  sprintf "      \"sha256\": \"%s\"," sha
                  "      \"lastModified\": \"2026-12-04T14:21:00Z\","
                  "      \"rows\": 3,"
                  "      \"skipped\": 0,"
                  "      \"decimalCommaRows\": 0"
                  "    }"
                  "  ],"
                  "  \"parameters\": {"
                  "    \"thresholdXUm\": 10,"
                  "    \"thresholdYUm\": 10,"
                  "    \"targetSigmaUm\": 1.5,"
                  "    \"targetYieldPct\": 98,"
                  "    \"filters\": [],"
                  "    \"printThresholdXUm\": 1.5,"
                  "    \"printThresholdYUm\": 1.5,"
                  "    \"removeMedianError\": true,"
                  "    \"removeFittedTransform\": false"
                  "  },"
                  "  \"totals\": {"
                  "    \"rows\": 3,"
                  "    \"pass\": 2,"
                  "    \"fail\": 0,"
                  "    \"missing\": 1,"
                  "    \"functionalYieldPct\": 66.666667,"
                  "    \"printYieldPct\": 66.666667,"
                  "    \"x\": {"
                  "      \"medianUm\": 1.25,"
                  "      \"threeSigmaUm\": 1.061"
                  "    },"
                  "    \"y\": {"
                  "      \"medianUm\": -1.5,"
                  "      \"threeSigmaUm\": 2.121"
                  "    }"
                  "  },"
                  "  \"toolVerdict\": {"
                  "    \"pass\": 1,"
                  "    \"fail\": 1,"
                  "    \"failedButPassed\": 1,"
                  "    \"passedButFailed\": 0"
                  "  },"
                  "  \"checks\": {"
                  "    \"duplicateRows\": 0,"
                  "    \"duplicateSites\": 0,"
                  "    \"usualPrintRows\": 3,"
                  "    \"unknownTokenRows\": 0"
                  "  },"
                  "  \"prints\": ["
                  "    {"
                  "      \"index\": 1,"
                  "      \"region\": [1, 1, 1, 1],"
                  "      \"rows\": 3,"
                  "      \"pass\": 2,"
                  "      \"functionalYieldPct\": 66.666667,"
                  "      \"x\": {"
                  "        \"summaryUm\": [1, 1, 1.25, 1.5, 1.5],"
                  "        \"threeSigmaUm\": 1.061"
                  "      },"
                  "      \"y\": {"
                  "        \"summaryUm\": [-2, -2, -1.5, -1, -1],"
                  "        \"threeSigmaUm\": 2.121"
                  "      },"
                  "      \"placement\": {"
                  "        \"rotationUrad\": 2000,"
                  "        \"scalePpm\": 1000,"
                  "        \"majorAxisDeg\": 63.434949,"
                  "        \"residualX3SigmaUm\": 0,"
                  "        \"residualY3SigmaUm\": 0,"
                  "        \"residualRotationUrad\": null"
                  "      }"
                  "    }"
                  "  ],"
                  "  \"warnings\": ["
                  "    {"
                  "      \"code\": \"TOOL_VERDICT_DIFFERS\","
                  "      \"message\": \"The tool's own verdict differs at 1 position: it failed 1 that XferSuite passes, and passed 0 that XferSuite fails.\""
                  "    }"
                  "  ]"
                  "}"
                  "" ]
            )

        Assert.Equal(expected, Report.resultText r "5.0" at)
    finally
        File.Delete path

[<Fact>]
let ``validation and errors have their schemas`` () =
    withFile (mainFile ()) (fun path ->
        let input = Provenance.readAll [| path |]
        let v = Report.validation input.Files (Provenance.check input.Data.Positions)
        Assert.Equal("\"xfersuite.inline.validation\"", text [ "schema" ] v)
        Assert.Equal("[1, 2, 1, 1]", text [ "checks"; "oddPrints"; "0"; "region" ] v)
        Assert.Equal("101", text [ "checks"; "oddPrints"; "0"; "rows" ] v))

    let e = Report.error "USAGE" "Bad" null None
    Assert.Equal("\"xfersuite.error\"", text [ "schema" ] e)
    Assert.Equal(None, Json.field "file" e)
    Assert.Equal(None, Json.field "line" e)
    let m = Report.error "INPUT_MISSING_COLUMNS" "Missing" "a.txt" (Some 1)
    Assert.Equal("\"a.txt\"", text [ "file" ] m)
    Assert.Equal("1", text [ "line" ] m)

let private set (path: string list) (value: Json.Value) (v: Json.Value) =
    let rec go path v =
        match path, v with
        | [], _ -> value
        | step :: rest, Json.Object fields ->
            if fields |> List.exists (fun (n, _) -> n = step) then
                Json.Object(fields |> List.map (fun (n, x) -> if n = step then n, go rest x else n, x))
            else
                Json.Object(fields @ [ step, go rest Json.Null ])
        | step :: rest, Json.Array items -> Json.Array(items |> List.mapi (fun i x -> if string i = step then go rest x else x))
        | _ -> failwith "Bad path"

    go path v

[<Fact>]
let ``differences leave out when and by what a result was made, and fields from newer versions`` () =
    withFile (mainFile ()) (fun path ->
        let run = Report.run [| path |] Report.defaults
        let recomputed = Report.result run "5.0" at

        let stored =
            Report.result run "5.1" (at.AddDays 3.0)
            |> set [ "inputs"; "0"; "lastModified" ] (Json.String "2020-01-01T00:00:00Z")
            |> set [ "future" ] (Json.int 1)
            |> set [ "prints"; "2"; "future" ] (Json.String "x")

        Assert.Empty(Report.differences stored recomputed))

[<Fact>]
let ``differences finds changed, missing and extra values`` () =
    withFile (mainFile ()) (fun path ->
        let recomputed = Report.result (Report.run [| path |] Report.defaults) "5.0" at

        let stored =
            recomputed
            |> set [ "totals"; "pass" ] (Json.int 396)
            |> set [ "inputs"; "0"; "sha256" ] (Json.String "0")

        let withoutWarnings =
            match stored with
            | Json.Object fields -> Json.Object(fields |> List.filter (fun (n, _) -> n <> "warnings"))
            | v -> v

        let found = Report.differences withoutWarnings recomputed |> List.map (fun (p, _, _) -> p)
        Assert.Equal<string list>([ "inputs[0].sha256"; "totals.pass"; "warnings" ], found)

        let fewerPrints = recomputed |> set [ "prints" ] (Json.Array [])
        Assert.Contains("prints[0]", Report.differences fewerPrints recomputed |> List.map (fun (p, _, _) -> p)))
