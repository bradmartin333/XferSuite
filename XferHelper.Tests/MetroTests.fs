module XferHelper.Tests.MetroTests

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
        Assert.Equal(" PASS ", p.Yld)
        Assert.Equal(" PASS ", p.Aln)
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
        Assert.Equal(" FAIL ", p.Aln)
        Assert.Equal(0.6, p.AE))

[<Fact>]
let ``reader skips blank lines`` () =
    withFile ([ Metro.CSVschema ] @ normalRows @ [ ""; "" ]) (fun path ->
        Assert.Equal(3, (Metro.reader path).Length))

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
    Assert.Equal<string []>([| " PASS "; " FAIL "; " FAIL " |], data |> Array.map (fun p -> p.Aln))

    // Moving the offset brings the second position inside and pushes the third further out
    Metro.rescore data 2.0 2.0 0.001 0.0
    Assert.Equal<string []>([| " PASS "; " PASS "; " FAIL " |], data |> Array.map (fun p -> p.Aln))

[<Fact>]
let ``copyData keeps the values but not the instances`` () =
    let data =
        [| position 0.0 0.0 0.0015 0.0
           position 0.0 0.0 0.0025 0.0 |]

    let copy = Metro.copyData data
    Assert.Equal<Metro.Position []>(data, copy)

    // Changes to the copy, as Fingerprint and Angleprint make, leave the original alone
    copy.[0].PrintNum <- 42
    Metro.rescore copy 1.0 1.0 0.0 0.0
    Assert.Equal(0, data.[0].PrintNum)
    Assert.Equal<string []>([| " PASS "; " PASS " |], data |> Array.map (fun p -> p.Aln))
    Assert.Equal<string []>([| " FAIL "; " FAIL " |], copy |> Array.map (fun p -> p.Aln))

[<Fact>]
let ``filterData applies every filter in turn`` () =
    withFile (Metro.CSVschema :: normalRows) (fun path ->
        let data = Metro.reader path
        let filters = [| [| "X"; ">="; "11" |]; [| "C"; "=="; "6" |]; [| "YE"; "<"; "0.001" |] |]
        let result = Metro.filterData filters data
        Assert.Equal<int []>([| 3 |], result |> Array.map (fun p -> p.Num)))
