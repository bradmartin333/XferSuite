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
let ``verify accepts a header with trailing whitespace`` () =
    // Column names are trimmed, and a trailing tab is an extra empty column
    let row = normalRows.[0]
    withFile [ Metro.CSVschema + " "; row ] (fun p -> Assert.Equal(1, Metro.verify p))
    withFile [ Metro.CSVschema + "\t"; row ] (fun p -> Assert.Equal(1, Metro.verify p))
    withFile [ Metro.CSVschemaSingle + " "; singleRows.[0] ] (fun p -> Assert.Equal(2, Metro.verify p))

/// Rearranges the tab-separated fields of a header or row
let reshape (f: string [] -> string []) (line: string) = String.Join("\t", f (line.Split('\t')))

/// Asserts that every position matches the normal rows' values
let assertNormal (data: Metro.Position []) =
    Assert.Equal<int []>([| 1; 2; 3 |], data |> Array.map (fun p -> p.Num))
    let p = data.[1]
    Assert.Equal((11.0, 21.0), (p.X, p.Y))
    Assert.Equal((2, 3, 4, 6), (p.RR, p.RC, p.R, p.C))
    Assert.Equal((6, 7), (p.SR, p.SC))
    Assert.Equal((0.003, 0.004), (p.XE, p.YE))
    Assert.Equal(("PASS", "FAIL"), (p.Yld, p.Aln))
    Assert.Equal(0.6, p.AE)

[<Fact>]
let ``read finds columns by name in any order`` () =
    withFile (List.map (reshape Array.rev) (Metro.CSVschema :: normalRows)) (fun path ->
        Assert.Equal(1, Metro.verify path)
        let result = Metro.read path
        Assert.Equal(0, result.Skipped)
        assertNormal result.Positions)

[<Fact>]
let ``read ignores an extra column`` () =
    let insert value (fields: string []) = Array.insertAt 4 value fields
    let header = reshape (insert "New_Column") Metro.CSVschema
    let rows = normalRows |> List.map (reshape (insert "abc"))

    withFile (header :: rows) (fun path ->
        Assert.Equal(1, Metro.verify path)
        let result = Metro.read path
        Assert.Equal(0, result.Skipped)
        assertNormal result.Positions)

[<Fact>]
let ``read accepts rows with the score and contrast columns`` () =
    let scores = "\t0.9\t120\t0.8\t110"

    withFile (Metro.CSVschemaAPR2021 :: (normalRows |> List.map (fun r -> r + scores))) (fun path ->
        let result = Metro.read path
        Assert.Equal(0, result.Skipped)
        assertNormal result.Positions)

    withFile (Metro.CSVschemaSingleAPR2021 :: (singleRows |> List.map (fun r -> r + scores))) (fun path ->
        let result = Metro.read path
        Assert.Equal(0, result.Skipped)
        Assert.Equal((8, 9), (result.Positions.[1].SR, result.Positions.[1].SC)))

[<Fact>]
let ``read keeps the score and contrast columns`` () =
    let scores = "\t0.9\t120\t0.8\t110"

    withFile (Metro.CSVschemaAPR2021 :: (normalRows |> List.map (fun r -> r + scores))) (fun path ->
        let result = Metro.read path
        Assert.Equal<string []>(Metro.qualityColumns, result.Quality)
        let p = result.Positions.[0]
        Assert.Equal((0.9, 120.0, 0.8, 110.0), (p.TargetScore, p.TargetContrast, p.SourceScore, p.SourceContrast)))

[<Fact>]
let ``read leaves the quality fields NaN in a file without them`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let result = Metro.read path
        Assert.Empty(result.Quality)

        for p in result.Positions do
            for column in Metro.qualityColumns do
                Assert.True(Double.IsNaN(Metro.quality column p)))

[<Fact>]
let ``read keeps any quality columns a file has, in any order`` () =
    let header = Metro.CSVschema + "\tSource_Contrast\tTarget_Score"

    withFile [ header; normalRows.[0] + "\t15.5\t0.75" ] (fun path ->
        let result = Metro.read path
        Assert.Equal<string []>([| "Target_Score"; "Source_Contrast" |], result.Quality)
        let p = result.Positions.[0]
        Assert.Equal(0.75, p.TargetScore)
        Assert.Equal(15.5, p.SourceContrast)
        Assert.True(Double.IsNaN p.TargetContrast)
        Assert.True(Double.IsNaN p.SourceScore))

[<Fact>]
let ``readAll joins the positions of every file in order`` () =
    let other = normalLine 4 13.0 23.0 (9, 9, 9, 9) (6, 7) 0.0 0.0 " PASS " " PASS " 0.0

    withFile (Metro.CSVschema :: normalRows) (fun first ->
        withFile [ Metro.CSVschemaSingle; singleRows.[0] ] (fun second ->
            withFile [ Metro.CSVschema; other ] (fun third ->
                let result = Metro.readAll [| first; second; third |]
                Assert.Equal(0, result.Skipped)
                Assert.Equal<int []>([| 1; 2; 3; 1; 4 |], result.Positions |> Array.map (fun p -> p.Num))
                Assert.Equal((1, 1, 1, 1), (result.Positions.[3].RR, result.Positions.[3].RC, result.Positions.[3].R, result.Positions.[3].C))
                Assert.Equal((9, 9, 9, 9), (result.Positions.[4].RR, result.Positions.[4].RC, result.Positions.[4].R, result.Positions.[4].C)))))

[<Fact>]
let ``readAll of one file is the same as read`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let one = Metro.read path
        let all = Metro.readAll [| path |]
        Assert.Equal(one.Skipped, all.Skipped)
        Assert.Equal<string []>(one.Quality, all.Quality)
        assertNormal all.Positions)

[<Fact>]
let ``readAll adds up the skipped rows of every file`` () =
    let cut (row: string) = row.Substring(0, row.LastIndexOf('\t'))

    withFile [ Metro.CSVschema; normalRows.[0]; cut normalRows.[1] ] (fun first ->
        withFile [ Metro.CSVschema; cut normalRows.[0]; cut normalRows.[1]; normalRows.[2] ] (fun second ->
            let result = Metro.readAll [| first; second |]
            Assert.Equal(3, result.Skipped)
            Assert.Equal<int []>([| 1; 3 |], result.Positions |> Array.map (fun p -> p.Num))))

[<Fact>]
let ``readAll has the quality columns of any file, in the usual order`` () =
    withFile [ Metro.CSVschema + "\tSource_Contrast"; normalRows.[0] + "\t15.5" ] (fun first ->
        withFile [ Metro.CSVschema; normalRows.[1] ] (fun second ->
            withFile [ Metro.CSVschema + "\tTarget_Score"; normalRows.[2] + "\t0.75" ] (fun third ->
                let result = Metro.readAll [| first; second; third |]
                Assert.Equal<string []>([| "Target_Score"; "Source_Contrast" |], result.Quality)
                Assert.Equal(15.5, result.Positions.[0].SourceContrast)
                Assert.True(Double.IsNaN result.Positions.[1].SourceContrast)
                Assert.True(Double.IsNaN result.Positions.[1].TargetScore)
                Assert.Equal(0.75, result.Positions.[2].TargetScore))))

[<Fact>]
let ``a bad or missing quality value is NaN and keeps the row`` () =
    withFile
        [ Metro.CSVschemaAPR2021
          normalRows.[0] + "\tNA\t 120 \t\t110"
          // Cut short after the target score
          normalRows.[1] + "\t0.5" ]
        (fun path ->
            let result = Metro.read path
            Assert.Equal(0, result.Skipped)
            let a, b = result.Positions.[0], result.Positions.[1]
            Assert.True(Double.IsNaN a.TargetScore)
            Assert.Equal(120.0, a.TargetContrast)
            Assert.True(Double.IsNaN a.SourceScore)
            Assert.Equal(110.0, a.SourceContrast)
            Assert.Equal(0.5, b.TargetScore)
            Assert.True(Double.IsNaN b.TargetContrast))

[<Fact>]
let ``withQuality keeps only the positions with a value`` () =
    let data =
        [| { (position 0.0 0.0 0.0 0.0) with Num = 1; SourceScore = 0.4 }
           { (position 0.0 0.0 0.0 0.0) with Num = 2 }
           { (position 0.0 0.0 0.0 0.0) with Num = 3; SourceScore = 0.9 } |]

    let kept, values = Metro.withQuality "Source_Score" data
    Assert.Equal<int []>([| 1; 3 |], kept |> Array.map (fun p -> p.Num))
    Assert.Equal<float []>([| 0.4; 0.9 |], values)
    Assert.Empty(fst (Metro.withQuality "Target_Score" data))

[<Fact>]
let ``quality rejects a column that isn't one`` () =
    Assert.Throws<ArgumentException>(fun () -> Metro.quality "X_error" (position 0.0 0.0 0.0 0.0) |> ignore)
    |> ignore

[<Fact>]
let ``verify rejects a file with only some of the print columns`` () =
    // Without Target_R, the row would be read in the wrong print
    let drop (fields: string []) = Array.removeAt 6 fields
    let header = reshape drop Metro.CSVschema

    withFile (header :: (normalRows |> List.map (reshape drop))) (fun path ->
        Assert.Equal(3, Metro.verify path)
        Assert.Equal<string []>([| "Target_R" |], Metro.missingColumns path)
        let result = Metro.read path
        Assert.Empty(result.Positions)
        Assert.Equal(3, result.Skipped))

[<Fact>]
let ``missingColumns lists every required column the header lacks`` () =
    let header =
        reshape (Array.filter (fun name -> name <> "X_error" && name <> "Angle_error")) Metro.CSVschemaSingle

    withFile [ header; singleRows.[0] ] (fun path ->
        Assert.Equal(3, Metro.verify path)
        Assert.Equal<string []>([| "X_error"; "Angle_error" |], Metro.missingColumns path))

    withFile [ "not\ta\theader"; "1\t2\t3" ] (fun path ->
        Assert.Equal<string []>(Metro.requiredColumns, Metro.missingColumns path))

[<Fact>]
let ``missingColumns is empty for a valid or empty file`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path -> Assert.Empty(Metro.missingColumns path))
    withFile (Metro.CSVschemaSingle :: singleRows) (fun path -> Assert.Empty(Metro.missingColumns path))
    withFile [] (fun path -> Assert.Empty(Metro.missingColumns path))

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
let ``rescore fails positions with a missing error, like within`` () =
    let data =
        [| position 0.0 0.0 nan 0.0
           position 0.0 0.0 0.0 nan
           position 0.0 0.0 0.0 0.0 |]

    Metro.rescore data 2.0 2.0 0.0 0.0
    Assert.Equal<string []>([| "FAIL"; "FAIL"; "PASS" |], data |> Array.map (fun p -> p.Aln))
    Assert.Equal(1, (Metro.within 2.0 2.0 0.0 0.0 data).Length)

[<Fact>]
let ``within keeps the positions rescore passes, without changing them`` () =
    let data =
        [| { (position 0.0 0.0 0.0015 0.0) with Num = 1 }
           { (position 0.0 0.0 0.0025 0.0) with Num = 2 }
           { (position 0.0 0.0 0.0 -0.0025) with Num = 3 } |]

    let nums thresholdX offsetX =
        Metro.within thresholdX 2.0 offsetX 0.0 data
        |> Array.map (fun p -> p.Num)

    Assert.Equal<int []>([| 1 |], nums 2.0 0.0)
    Assert.Equal<int []>([| 1; 2 |], nums 2.0 0.001)
    Assert.Equal<int []>([| 1; 2 |], nums 3.0 0.0)
    Assert.True(data |> Array.forall (fun p -> p.Aln = "PASS"))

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
               AE = v
               TargetScore = v
               TargetContrast = v
               SourceScore = v
               SourceContrast = v } |]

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
[<InlineData("TScore")>]
[<InlineData("TContrast")>]
[<InlineData("SScore")>]
[<InlineData("SContrast")>]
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
let ``a quality filter drops positions without a value`` () =
    let data =
        [| { (position 0.0 0.0 0.0 0.0) with Num = 1; TargetScore = 0.9 }
           { (position 0.0 0.0 0.0 0.0) with Num = 2 } |]

    let nums filter =
        Metro.applyFilter filter data
        |> Array.map (fun p -> p.Num)

    Assert.Equal<int []>([| 1 |], nums [| "TScore"; ">="; "0.5" |])
    Assert.Equal<int []>([| 1 |], nums [| "TScore"; "<="; "1" |])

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

[<Fact>]
let ``error medians skip NaN errors, and are 0 when there are none`` () =
    let data =
        [| position 0.0 0.0 0.001 0.004
           position 0.0 0.0 nan nan
           position 0.0 0.0 0.003 0.002 |]
    Assert.Equal(0.002, Metro.xErrorMedian data, 9)
    Assert.Equal(0.003, Metro.yErrorMedian data, 9)
    Assert.Equal(0.0, Metro.xErrorMedian [| position 0.0 0.0 nan nan |])
    Assert.Equal(0.0, Metro.yErrorMedian [||])
