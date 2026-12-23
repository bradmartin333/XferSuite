module XferHelper.Tests.AnalysisTests

open Xunit
open XferHelper
open XferHelper.Tests.TestData

let private read (lines: string list) = withFile lines (fun path -> (Metro.read path).Positions)

let private rows =
    [ Metro.CSVschema
      // Print 1: passed by the tool, failed by the tool but within 10 µm, outside 10 µm, missing
      normalLine 1 1.0 1.0 (1, 1, 1, 1) (1, 1) 0.001 -0.001 " PASS " " PASS " 0.0
      normalLine 2 1.0 1.0 (1, 1, 1, 1) (1, 2) 0.002 0.0 " PASS " " FAIL " 0.0
      normalLine 3 1.0 1.0 (1, 1, 1, 1) (1, 3) 0.02 0.0 " PASS " " PASS " 0.0
      normalLine 4 1.0 1.0 (1, 1, 1, 1) (1, 4) 999.0 999.0 " FAIL " " NA " 999.0
      // Print 2: a row whose tokens XferPrint doesn't write, with an error far outside
      normalLine 5 1.0 1.0 (2, 1, 1, 1) (1, 1) 0.5 0.0 " FAIL " " FAIL " 0.0 ]

[<Fact>]
let ``analyze leaves the positions as they were read`` () =
    let raw = read rows
    let before = raw |> Array.map (fun p -> p.Aln)
    Analysis.analyze 10.0 10.0 raw |> ignore
    Assert.Equal<string []>(before, raw |> Array.map (fun p -> p.Aln))

[<Fact>]
let ``analyze replaces the tool's verdict with the thresholds, as definition 1 does`` () =
    let r = Analysis.analyze 10.0 10.0 (read rows)
    Assert.Equal<int []>([| 1; 2; 5 |], r.Pass |> Array.map (fun p -> p.Num))
    Assert.Equal<int []>([| 3 |], r.Fail |> Array.map (fun p -> p.Num))
    Assert.Equal<int []>([| 4 |], r.Missing |> Array.map (fun p -> p.Num))
    Assert.Equal(4, r.Data.Length)
    Assert.Equal(3.0f / 5.0f, r.FunctionalYield)
    Assert.Equal(4.0f / 5.0f, r.PrintYield)

[<Fact>]
let ``analyze numbers the prints in the order they first appear, with each print's numbers`` () =
    let r = Analysis.analyze 10.0 10.0 (read rows)

    Assert.Equal<(int * string * int * int) []>(
        [| 1, "(1, 1, 1, 1)", 4, 2; 2, "(2, 1, 1, 1)", 1, 1 |],
        r.Prints |> Array.map (fun p -> p.Number, p.Name, p.Rows, p.PassCount)
    )

    Assert.Equal(50.0, r.Prints.[0].YieldPct)
    Assert.Equal(5, r.Prints.[0].XSummary.Length)
    // One passing position has no spread
    Assert.True(System.Double.IsNaN r.Prints.[1].X3Sigma)

[<Fact>]
let ``a print with no passing position has no summary and no 3 sigma`` () =
    let r = Analysis.analyze 0.1 0.1 (read rows)
    let first = r.Prints.[0]
    Assert.Equal(0, first.PassCount)
    Assert.Equal(0.0, first.YieldPct)
    Assert.Empty(first.XSummary)
    Assert.True(System.Double.IsNaN first.X3Sigma)

[<Fact>]
let ``analyze of no positions has no prints and no yield`` () =
    let r = Analysis.analyze 10.0 10.0 [||]
    Assert.Empty(r.Prints)
    Assert.True(System.Single.IsNaN r.FunctionalYield)
    Assert.True(System.Double.IsNaN r.XMedian)

[<Fact>]
let ``printStats removes the median error only when asked, and has no residual rotation without a fit`` () =
    let _, data = Metro.missingData (read rows)
    let prints = [| "(1, 1, 1, 1)"; "(2, 1, 1, 1)" |]

    let median = Analysis.printStats 1.5 1.5 true false data prints
    Assert.Equal(Metro.xErrorMedian data, median.XErrorMedian)
    Assert.Null(median.ResidualRotation)
    Assert.Equal(2, median.Summaries.Length)

    let plain = Analysis.printStats 1.5 1.5 false false data prints
    Assert.Equal((0.0, 0.0), (plain.XErrorMedian, plain.YErrorMedian))

    let fitted = Analysis.printStats 1.5 1.5 true true data prints
    Assert.Equal((0.0, 0.0), (fitted.XErrorMedian, fitted.YErrorMedian))
    Assert.Equal(2, fitted.ResidualRotation.Length)

[<Fact>]
let ``plotData shows passing positions for vectors and every placed position with a value for a quality column`` () =
    let raw = read rows
    let _, data = Metro.missingData raw
    let prints = [| "(1, 1, 1, 1)"; "(2, 1, 1, 1)" |]
    let stats = Analysis.printStats 10.0 10.0 false false data prints
    let nums (d: Metro.Position [] []) = d |> Array.map (Array.map (fun p -> p.Num))
    Assert.Equal<int [] []>([| [| 1; 2 |]; [||] |], nums (Analysis.plotData Analysis.VectorsPlot stats data prints))
    // The rows have no quality columns
    Assert.Equal<int [] []>([| [||]; [||] |], nums (Analysis.plotData "Target_Score" stats data prints))
