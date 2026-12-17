module XferHelper.Tests.ProvenanceTests

open System
open System.IO
open Xunit
open XferHelper
open XferHelper.Tests.TestData
open XferHelper.Tests.Baseline

let private utc y mo d h mi s = DateTimeOffset(y, mo, d, h, mi, s, TimeSpan.Zero)

[<Fact>]
let ``readFile hashes the file's bytes and keeps its name and modified time`` () =
    let path = tempFile []
    File.WriteAllBytes(path, Text.Encoding.ASCII.GetBytes "abc")
    File.SetLastWriteTimeUtc(path, DateTime(2026, 12, 4, 14, 21, 0, DateTimeKind.Utc))

    try
        let _, facts = Provenance.readFile path
        Assert.Equal(Path.GetFileName path, facts.Name)
        Assert.Equal("ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad", facts.Sha256)
        Assert.Equal(utc 2026 12 4 14 21 0, facts.LastModified)
    finally
        File.Delete path

[<Fact>]
let ``readFile reads the same positions as Metro.read`` () =
    withFile (mainFile ()) (fun path ->
        let data, facts = Provenance.readFile path
        let expected = Metro.read path
        Assert.Equal<Metro.Position []>(expected.Positions, data.Positions)
        Assert.Equal(expected.Skipped, data.Skipped)
        Assert.Equal<string []>(expected.Quality, data.Quality)
        Assert.Equal((401, 1, 0), (facts.Rows, facts.Skipped, facts.CommaRows)))

[<Fact>]
let ``readFile counts rows skipped for decimal commas apart from other skipped rows`` () =
    withFile
        [ Metro.CSVschema
          normalLine 1 10.0 20.0 (1, 1, 1, 1) (1, 1) 0.001 -0.002 " PASS " " PASS " 0.5
          "1\t2\t10,5\t20,5\t1\t1\t1\t1\t1\t2\t0,00100\t-0,00200\t PASS \t PASS \t0,5"
          "1\t3\t10.5" ]
        (fun path ->
            let _, facts = Provenance.readFile path
            Assert.Equal((1, 2, 1), (facts.Rows, facts.Skipped, facts.CommaRows)))

[<Fact>]
let ``readAll keeps the facts of every file in order, and merges the data as Metro.readAll does`` () =
    withFile (mainFile ()) (fun main ->
        withFile (singleFormatFile ()) (fun single ->
            let input = Provenance.readAll [| main; single |]
            let expected = Metro.readAll [| main; single |]
            Assert.Equal<Metro.Position []>(expected.Positions, input.Data.Positions)
            Assert.Equal(expected.Skipped, input.Data.Skipped)
            Assert.Equal<string []>(expected.Quality, input.Data.Quality)
            Assert.Equal<string []>([| Path.GetFileName main; Path.GetFileName single |], input.Files |> Array.map (fun f -> f.Name))
            Assert.Equal<int []>([| 401; 50 |], input.Files |> Array.map (fun f -> f.Rows))))

let private checkOf (lines: string list) = withFile lines (fun path -> Provenance.check (Metro.read path).Positions)

[<Fact>]
let ``check finds sites measured twice and prints with an unusual number of rows`` () =
    let c = checkOf (mainFile ())
    Assert.Equal(401, c.Rows)
    Assert.Equal((1, 1), (c.DuplicateRows, c.DuplicateSites))
    Assert.Equal(100, c.UsualPrintRows)
    Assert.Equal<(string * int) []>([| "(1, 2, 1, 1)", 101 |], c.OddPrints)

[<Fact>]
let ``check finds every row duplicated when a file is merged with itself`` () =
    withFile (mainFile ()) (fun path ->
        let c = Provenance.check (Metro.readAll [| path; path |]).Positions
        Assert.Equal((402, 400), (c.DuplicateRows, c.DuplicateSites))
        Assert.Equal<(string * int) []>([| "(1, 2, 1, 1)", 202 |], c.OddPrints))

[<Fact>]
let ``check counts the tool's verdicts and the tokens XferPrint doesn't write`` () =
    let c = checkOf (mainFile ())
    Assert.Equal((397, 1), (c.ToolPass, c.ToolFail))
    Assert.Equal(0, c.UnknownTokenRows)

    let odd = checkOf (oddTokensFile ())
    Assert.Equal(2, odd.UnknownTokenRows)
    Assert.Equal<(string * int) []>([| "FAIL/FAIL", 1; "fail/na", 1 |], odd.UnknownTokens)
    Assert.Equal((6, 0), (odd.ToolPass, odd.ToolFail))

[<Fact>]
let ``check of no positions finds nothing`` () =
    let c = Provenance.check [||]
    Assert.Equal((0, 0, 0, 0), (c.Rows, c.DuplicateRows, c.UsualPrintRows, c.OddPrints.Length))

[<Fact>]
let ``a print count tie picks the larger count as usual`` () =
    let c =
        checkOf
            [ Metro.CSVschema
              normalLine 1 1.0 1.0 (1, 1, 1, 1) (1, 1) 0.0 0.0 " PASS " " PASS " 0.0
              normalLine 2 1.0 1.0 (2, 1, 1, 1) (1, 1) 0.0 0.0 " PASS " " PASS " 0.0
              normalLine 3 1.0 1.0 (2, 1, 1, 1) (1, 2) 0.0 0.0 " PASS " " PASS " 0.0 ]

    Assert.Equal(2, c.UsualPrintRows)
    Assert.Equal<(string * int) []>([| "(1, 1, 1, 1)", 1 |], c.OddPrints)

[<Fact>]
let ``disagreements compare the tool's verdict with XferSuite's at the thresholds`` () =
    let c = checkOf (mainFile ())
    // The tool failed one position that is within 10 µm, and passed three that aren't
    Assert.Equal((1, 3), Provenance.disagreements 10.0 10.0 c)
    // An error of exactly the threshold is within it, as in rescore
    let tie =
        checkOf
            [ Metro.CSVschema
              normalLine 1 1.0 1.0 (1, 1, 1, 1) (1, 1) 0.0015 0.0 " PASS " " FAIL " 0.0
              normalLine 2 1.0 1.0 (1, 1, 1, 1) (1, 2) nan 0.0 " PASS " " PASS " 0.0 ]

    Assert.Equal((1, 1), Provenance.disagreements 1.5 1.5 tie)
    Assert.Equal((0, 1), Provenance.disagreements 1.4 1.5 tie)

let private file name rows skipped commas : Provenance.FileFacts =
    { Name = name
      Sha256 = String('a', 64)
      LastModified = utc 2026 12 4 14 21 0
      Rows = rows
      Skipped = skipped
      CommaRows = commas }

[<Fact>]
let ``openWarnings is empty for clean data`` () =
    let c = checkOf (singleFormatFile ())
    Assert.Empty(Provenance.openWarnings [| file "a.txt" 50 0 0 |] c)

[<Fact>]
let ``openWarnings name the cause of skipped rows and each problem with the data`` () =
    let c = checkOf (mainFile ())

    Assert.Equal<string []>(
        [| "Skipped 1 row that could not be read. The file may still be being written, or have damaged rows."
           "1 site was measured more than once, adding 1 row. Every row is counted."
           "Print (1, 2, 1, 1) has 101 rows. Most prints have 100." |],
        Provenance.openWarnings [| file "a.txt" 401 1 0 |] c
    )

    let odd = checkOf (oddTokensFile ())

    Assert.Equal<string []>(
        [| "Skipped 3 rows that use decimal commas, such as 0,00037. XferSuite reads only decimal points."
           "Skipped 1 row that could not be read. A file may still be being written, or have damaged rows."
           "2 rows have Yield_Measure/Alignment_Measure values that XferPrint doesn't write: FAIL/FAIL (1), fail/na (1). They may be counted as passing." |],
        Provenance.openWarnings [| file "a.txt" 8 2 1; file "b.txt" 0 2 2 |] odd
    )

[<Fact>]
let ``disagreementWarning says how the verdicts differ, or nothing when they agree`` () =
    Assert.Null(Provenance.disagreementWarning (0, 0))

    Assert.Equal(
        "The tool's own verdict differs at 4 positions: it failed 1 that XferSuite passes, and passed 3 that XferSuite fails.",
        Provenance.disagreementWarning (1, 3)
    )

[<Fact>]
let ``footer records the files, rows, parameters, tool verdict, warnings and version`` () =
    let c = checkOf (mainFile ())
    let local = TimeSpan.FromHours -6.0

    let lines =
        Provenance.footer
            [| file "Inlinepositions.txt" 401 1 0 |]
            c
            [| "Threshold X 10 µm"; "Threshold Y 10 µm" |]
            [| [| "SR"; "<="; "5" |]; [| "XE"; "<"; "0.001" |] |]
            (1, 3)
            "4.13"
            (DateTimeOffset(2026, 12, 17, 9, 4, 5, local))

    Assert.Equal<string []>(
        [| "Inlinepositions.txt  SHA-256 aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa  modified 2026-12-04 08:21:00 -06:00  401 rows read, 1 skipped"
           "Parameters: Threshold X 10 µm, Threshold Y 10 µm. Filters (positions and errors in mm): SR <= 5, XE < 0.001"
           "Tool verdict in the files: 397 pass, 1 fail"
           "Warning: Skipped 1 row that could not be read. The file may still be being written, or have damaged rows."
           "Warning: 1 site was measured more than once, adding 1 row. Every row is counted."
           "Warning: Print (1, 2, 1, 1) has 101 rows. Most prints have 100."
           "Warning: The tool's own verdict differs at 4 positions: it failed 1 that XferSuite passes, and passed 3 that XferSuite fails."
           "XferSuite 4.13, analysis definition 1, exported 2026-12-17 09:04:05 -06:00" |],
        lines
    )

[<Fact>]
let ``footer says when there are no filters`` () =
    let c = Provenance.check [||]

    let lines =
        Provenance.footer [||] c [| "Threshold X 10 µm" |] [||] (0, 0) "4.13" (utc 2026 12 17 15 4 5)

    Assert.Equal<string []>(
        [| "Parameters: Threshold X 10 µm. Filters: none"
           "Tool verdict in the files: 0 pass, 0 fail"
           "XferSuite 4.13, analysis definition 1, exported 2026-12-17 15:04:05 +00:00" |],
        lines
    )

[<Fact>]
let ``openWarnings names up to five prints with an unusual number of rows in one warning`` () =
    let none = Provenance.check [||]
    let odd n = Array.init n (fun i -> sprintf "(%d, 1, 1, 1)" (i + 1), 90 + i)

    Assert.Equal<string []>(
        [| "2 prints don't have the usual 100 rows: (1, 1, 1, 1) 90, (2, 1, 1, 1) 91." |],
        Provenance.openWarnings [||] { none with UsualPrintRows = 100; OddPrints = odd 2 }
    )

    Assert.Equal<string []>(
        [| "7 prints don't have the usual 100 rows: (1, 1, 1, 1) 90, (2, 1, 1, 1) 91, (3, 1, 1, 1) 92, (4, 1, 1, 1) 93, (5, 1, 1, 1) 94 and 2 more." |],
        Provenance.openWarnings [||] { none with UsualPrintRows = 100; OddPrints = odd 7 }
    )
