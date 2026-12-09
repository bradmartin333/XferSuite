module XferHelper.Tests.MetroTests

open System
open Xunit
open XferHelper
open XferHelper.Tests.TestData

let normalRows =
    [ normalLine 1 10.0 20.0 (2, 3, 4, 5) (6, 7) 0.001 -0.002 " PASS " " PASS " 0.5
      normalLine 2 11.0 21.0 (2, 3, 4, 6) (6, 7) 0.003 0.004 " PASS " " FAIL " 0.6
      normalLine 3 12.0 22.0 (2, 3, 4, 6) (6, 7) 0.0 0.0 " FAIL " " NA " 0.0 ]

let singleRows =
    [ singleLine 1 10.0 20.0 (6, 7) 0.001 -0.002 " PASS " " PASS " 0.5
      singleLine 2 11.0 21.0 (8, 9) 0.003 0.004 " PASS " " FAIL " 0.6 ]

[<Fact>]
let ``verify recognises every header`` () =
    let row = List.head normalRows
    withFile [ Metro.CSVschema; row ] (fun p -> Assert.Equal(1, Metro.verify p))
    withFile [ Metro.CSVschemaAPR2021; row ] (fun p -> Assert.Equal(1, Metro.verify p))
    withFile [ Metro.CSVschemaSingle; row ] (fun p -> Assert.Equal(2, Metro.verify p))
    withFile [ Metro.CSVschemaSingleAPR2021; row ] (fun p -> Assert.Equal(2, Metro.verify p))

[<Fact>]
let ``verify rejects empty, header-only and unknown files`` () =
    withFile [] (fun p -> Assert.Equal(0, Metro.verify p))
    withFile [ Metro.CSVschema ] (fun p -> Assert.Equal(0, Metro.verify p))
    withFile [ "not\ta\theader"; "1\t2\t3" ] (fun p -> Assert.Equal(3, Metro.verify p))

[<Fact>]
let ``reader maps normal-format columns`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let data = Metro.reader path
        Assert.Equal(3, data.Length)
        let p = data.[0]
        Assert.Equal(1, p.Num)
        Assert.Equal(10.0, p.X)
        Assert.Equal(20.0, p.Y)
        Assert.Equal((2, 3, 4, 5), (p.RR, p.RC, p.R, p.C))
        Assert.Equal((6, 7), (p.SR, p.SC))
        Assert.Equal(0.001, p.XE)
        Assert.Equal(-0.002, p.YE)
        Assert.Equal("PASS", p.Yld)
        Assert.Equal("PASS", p.Aln)
        Assert.Equal(0.5, p.AE))

[<Fact>]
let ``reader maps single-format columns, with every position in print 1,1,1,1`` () =
    withFile (Metro.CSVschemaSingle :: singleRows) (fun path ->
        let data = Metro.reader path
        Assert.Equal(2, data.Length)
        let p = data.[1]
        Assert.Equal((1, 1, 1, 1), (p.RR, p.RC, p.R, p.C))
        Assert.Equal((8, 9), (p.SR, p.SC))
        Assert.Equal(0.003, p.XE)
        Assert.Equal(0.004, p.YE)
        Assert.Equal("FAIL", p.Aln)
        Assert.Equal(0.6, p.AE))

[<Fact>]
let ``reader skips blank lines`` () =
    withFile ([ Metro.CSVschema ] @ normalRows @ [ ""; "" ]) (fun path ->
        Assert.Equal(3, (Metro.reader path).Length))

[<Fact>]
let ``read skips and counts rows that can't be parsed`` () =
    let good = normalRows.[0]
    let cut = good.Substring(0, good.LastIndexOf('\t')) // last column not written yet
    let text = good.Replace("10\t20", "ten\t20") // a number that isn't one
    let nan = good.Replace("\t0.5", "\tNaN")

    withFile ([ Metro.CSVschema; cut; good; text; nan ] @ normalRows @ [ "" ]) (fun path ->
        let result = Metro.read path
        Assert.Equal(2, result.Skipped)
        Assert.Equal<int []>([| 1; 1; 1; 2; 3 |], result.Positions |> Array.map (fun p -> p.Num))
        // NaN always parsed, so its row is kept as before
        Assert.True(System.Double.IsNaN result.Positions.[1].AE)
        Assert.Equal(5, (Metro.reader path).Length))

[<Fact>]
let ``read skips rows with too few columns in either format`` () =
    let normal = normalRows.[0]
    let single = singleRows.[0]

    withFile [ Metro.CSVschema; "1\t2\t3"; normal; "1" ] (fun path ->
        let result = Metro.read path
        Assert.Equal(2, result.Skipped)
        Assert.Equal(1, result.Positions.Length))

    // A normal row in a single-format file has enough columns, but a single row
    // missing its last column doesn't
    withFile [ Metro.CSVschemaSingle; single; single.Substring(0, single.LastIndexOf('\t')) ] (fun path ->
        let result = Metro.read path
        Assert.Equal(1, result.Skipped)
        Assert.Equal(1, result.Positions.Length))

[<Fact>]
let ``read keeps every row before a truncated last row`` () =
    // The printer is still writing the last line, so it stops mid-value
    let last = normalRows.[2]
    let cut = last.Substring(0, last.Length - 4)

    withFile ([ Metro.CSVschema ] @ normalRows.[0..1] @ [ cut ]) (fun path ->
        let result = Metro.read path
        Assert.Equal(1, result.Skipped)
        Assert.Equal<int []>([| 1; 2 |], result.Positions |> Array.map (fun p -> p.Num)))

[<Fact>]
let ``read skips rows with a non-numeric value in any number column`` () =
    // Columns 0 (trial) and 12-13 (yield, alignment) aren't parsed as numbers
    let good = normalRows.[0].Split('\t')

    for i in [ 1 .. 11 ] @ [ 14 ] do
        let row = Array.copy good
        row.[i] <- "x"

        withFile [ Metro.CSVschema; String.Join("\t", row) ] (fun path ->
            let result = Metro.read path
            Assert.True((1 = result.Skipped), sprintf "column %d" i))

[<Fact>]
let ``verify and read accept a header after a byte order mark`` () =
    let path = tempFile []

    try
        IO.File.WriteAllLines(path, Metro.CSVschemaSingle :: singleRows, Text.UTF8Encoding(true))
        Assert.Equal(2, Metro.verify path)
        let result = Metro.read path
        Assert.Equal(0, result.Skipped)
        Assert.Equal((8, 9), (result.Positions.[1].SR, result.Positions.[1].SC))
    finally
        IO.File.Delete path

[<Fact>]
let ``verify and read accept LF and CRLF line endings`` () =
    for newline in [ "\n"; "\r\n" ] do
        let path = tempFile []

        try
            IO.File.WriteAllText(path, String.Join(newline, Metro.CSVschema :: normalRows) + newline)
            Assert.Equal(1, Metro.verify path)
            Assert.Equal(3, (Metro.read path).Positions.Length)
        finally
            IO.File.Delete path

[<Fact>]
let ``verify rejects a header with trailing whitespace`` () =
    // Headers are compared exactly, so the file isn't opened
    let row = normalRows.[0]
    withFile [ Metro.CSVschema + " "; row ] (fun p -> Assert.Equal(3, Metro.verify p))
    withFile [ Metro.CSVschema + "\t"; row ] (fun p -> Assert.Equal(3, Metro.verify p))
    withFile [ Metro.CSVschemaSingle + " "; row ] (fun p -> Assert.Equal(3, Metro.verify p))

[<Fact>]
let ``read counts nothing as skipped in a clean or header-only file`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path -> Assert.Equal(0, (Metro.read path).Skipped))
    withFile [ Metro.CSVschema ] (fun path ->
        let result = Metro.read path
        Assert.Empty(result.Positions)
        Assert.Equal(0, result.Skipped))

[<Fact>]
let ``verify and read work while another program has the file open for writing`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        use writer = new System.IO.FileStream(path, System.IO.FileMode.Open, System.IO.FileAccess.ReadWrite, System.IO.FileShare.Read)
        Assert.Equal(1, Metro.verify path)
        Assert.Equal(3, (Metro.read path).Positions.Length))

// Regression: opening a single-format file used to set a shared flag, so later
// normal files were parsed with the single-format columns.
[<Fact>]
let ``a normal file read after a single-format file keeps its own columns`` () =
    withFile (Metro.CSVschemaSingle :: singleRows) (fun singlePath ->
        withFile (Metro.CSVschema :: normalRows) (fun normalPath ->
            Assert.Equal(2, Metro.verify singlePath)
            Metro.reader singlePath |> ignore

            Assert.Equal(1, Metro.verify normalPath)
            let p = (Metro.data normalPath).[0]
            Assert.Equal((2, 3, 4, 5), (p.RR, p.RC, p.R, p.C))
            Assert.Equal((6, 7), (p.SR, p.SC))
            Assert.Equal(0.001, p.XE)
            Assert.Equal(-0.002, p.YE)))

[<Fact>]
let ``missingData and failData split on yield and alignment`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let data = Metro.reader path
        let missing, _ = Metro.missingData data
        let failed, _ = Metro.failData data
        Assert.Equal<int []>([| 3 |], missing |> Array.map (fun p -> p.Num))
        Assert.Equal<int []>([| 2 |], failed |> Array.map (fun p -> p.Num)))

[<Fact>]
let ``yield and alignment are read without their padding`` () =
    // The same rows with no padding and with extra spaces split the same way
    let rows pad =
        [ normalLine 1 0.0 0.0 (1, 1, 1, 1) (1, 1) 0.0 0.0 (pad "PASS") (pad "PASS") 0.0
          normalLine 2 0.0 0.0 (1, 1, 1, 1) (1, 1) 0.0 0.0 (pad "PASS") (pad "FAIL") 0.0
          normalLine 3 0.0 0.0 (1, 1, 1, 1) (1, 1) 0.0 0.0 (pad "FAIL") (pad "NA") 0.0 ]

    for pad in [ id; (fun s -> " " + s + " "); (fun s -> "  " + s + "   ") ] do
        withFile (Metro.CSVschema :: rows pad) (fun path ->
            let data = Metro.reader path
            Assert.Equal<string []>([| "PASS"; "PASS"; "FAIL" |], data |> Array.map (fun p -> p.Yld))
            let missing, _ = Metro.missingData data
            let failed, _ = Metro.failData data
            Assert.Equal<int []>([| 3 |], missing |> Array.map (fun p -> p.Num))
            Assert.Equal<int []>([| 2 |], failed |> Array.map (fun p -> p.Num)))

[<Fact>]
let ``prints, getPrint, groupByPrint and printFrom agree`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let data = Metro.reader path
        let keys = Metro.prints data |> Array.distinct
        Assert.Equal<string []>([| "(2, 3, 4, 5)"; "(2, 3, 4, 6)" |], keys)

        let groups = Metro.groupByPrint data

        for key in keys do
            let viaFilter = Metro.getPrint key data |> Array.map (fun p -> p.Num)
            let viaGroup = Metro.printFrom groups key |> Array.map (fun p -> p.Num)
            Assert.Equal<int []>(viaFilter, viaGroup)

        Assert.Empty(Metro.printFrom groups "(9, 9, 9, 9)"))

[<Fact>]
let ``errors are converted from mm to µm`` () =
    let data = [| position 0.0 0.0 0.001 -0.002 |]
    Assert.Equal(1.0, (Metro.xError data).[0], 9)
    Assert.Equal(-2.0, (Metro.yError data).[0], 9)

[<Fact>]
let ``rescore fails positions outside the threshold around the offset`` () =
    // Thresholds in µm, errors and offsets in mm
    let data =
        [| position 0.0 0.0 0.0015 0.0
           position 0.0 0.0 0.0025 0.0
           position 0.0 0.0 0.0 -0.0025 |]

    Metro.rescore data 2.0 2.0 0.0 0.0
    Assert.Equal<string []>([| "PASS"; "FAIL"; "FAIL" |], data |> Array.map (fun p -> p.Aln))

    // Moving the offset brings the second position inside and pushes the third further out
    Metro.rescore data 2.0 2.0 0.001 0.0
    Assert.Equal<string []>([| "PASS"; "PASS"; "FAIL" |], data |> Array.map (fun p -> p.Aln))

[<Fact>]
let ``copyData keeps the values but not the instances`` () =
    let data =
        [| position 0.0 0.0 0.0015 0.0
           position 0.0 0.0 0.0025 0.0 |]

    let copy = Metro.copyData data
    Assert.Equal<Metro.Position []>(data, copy)

    // Rescoring the copy, as Fingerprint and Angleprint do, leaves the original alone
    Metro.rescore copy 1.0 1.0 0.0 0.0
    Assert.Equal<string []>([| "PASS"; "PASS" |], data |> Array.map (fun p -> p.Aln))
    Assert.Equal<string []>([| "FAIL"; "FAIL" |], copy |> Array.map (fun p -> p.Aln))

[<Fact>]
let ``filterData applies every filter in turn`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let data = Metro.reader path
        let filters = [| [| "X"; ">="; "11" |]; [| "C"; "=="; "6" |]; [| "YE"; "<"; "0.001" |] |]
        let result = Metro.filterData filters data
        Assert.Equal<int []>([| 3 |], result |> Array.map (fun p -> p.Num)))

/// Positions 1, 2 and 3 with every filterable field set to their own number
let filterable =
    [| for n in 1 .. 3 ->
           let v = float n

           { (position v v v v) with
               Num = n
               RR = n
               RC = n
               R = n
               C = n
               SR = n
               SC = n
               AE = v } |]

[<Theory>]
[<InlineData("Num")>]
[<InlineData("X")>]
[<InlineData("Y")>]
[<InlineData("RR")>]
[<InlineData("RC")>]
[<InlineData("R")>]
[<InlineData("C")>]
[<InlineData("SR")>]
[<InlineData("SC")>]
[<InlineData("XE")>]
[<InlineData("YE")>]
[<InlineData("AE")>]
let ``applyFilter compares each field with every operator`` (field: string) =
    let nums op =
        Metro.applyFilter [| field; op; "2" |] filterable
        |> Array.map (fun p -> p.Num)

    Assert.Equal<int []>([| 1 |], nums "<")
    Assert.Equal<int []>([| 3 |], nums ">")
    Assert.Equal<int []>([| 1; 2 |], nums "<=")
    Assert.Equal<int []>([| 2; 3 |], nums ">=")
    Assert.Equal<int []>([| 2 |], nums "==")
    Assert.Equal<int []>([| 1; 3 |], nums "!=")

[<Fact>]
let ``applyFilter reads decimal and negative numbers`` () =
    let data =
        [| { (position 0.0 0.0 -0.0015 0.0) with Num = 1 }
           { (position 0.0 0.0 0.0005 0.0) with Num = 2 } |]

    let nums filter =
        Metro.applyFilter filter data
        |> Array.map (fun p -> p.Num)

    Assert.Equal<int []>([| 1 |], nums [| "XE"; "<"; "-0.001" |])
    Assert.Equal<int []>([| 2 |], nums [| "XE"; ">="; "5e-4" |])

[<Fact>]
let ``applyFilter throws on a number that isn't one`` () =
    // MetroGraphs catches this to tell the user the filter is invalid
    Assert.Throws<FormatException>(fun () -> Metro.applyFilter [| "X"; "<"; "abc" |] filterable |> ignore)
    |> ignore

    Assert.Throws<FormatException>(fun () -> Metro.applyFilter [| "X"; "<"; "" |] filterable |> ignore)
    |> ignore

[<Fact>]
let ``applyFilter with no data never reads the number`` () =
    Assert.Empty(Metro.applyFilter [| "X"; "<"; "abc" |] [||])
