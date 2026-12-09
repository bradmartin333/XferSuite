module XferHelper.Tests.StatsTests

open Xunit
open XferHelper

let data = [| 1.0; 2.0; 3.0; 4.0; 10.0 |]

[<Fact>]
let ``mean and median are rounded to three places`` () =
    Assert.Equal(4.0, Stats.mean data)
    Assert.Equal(3.0, Stats.median data)
    Assert.Equal(0.333, Stats.mean [| 0.0; 0.0; 1.0 |])

[<Fact>]
let ``threeSig is three sample standard deviations, rounded`` () =
    // Sample standard deviation of 1..5 is sqrt 2.5
    let expected = System.Math.Round(3.0 * sqrt 2.5, 3)
    Assert.Equal(expected, Stats.threeSig [| 1.0; 2.0; 3.0; 4.0; 5.0 |])

[<Fact>]
let ``range is max minus min`` () =
    Assert.Equal(9.0, Stats.range data)

[<Fact>]
let ``normDensities matches normVal at each point`` () =
    let points = [| -1.0; 0.0; 2.5; 4.0; 12.0 |]
    let densities = Stats.normDensities data points

    for i in 0 .. points.Length - 1 do
        Assert.Equal(Stats.normVal data points.[i], densities.[i], 12)

[<Fact>]
let ``normal density peaks at the mean`` () =
    let atMean = Stats.normVal data (Stats.mean data)
    Assert.True(atMean > Stats.normVal data 0.0)
    Assert.True(atMean > Stats.normVal data 8.0)

[<Fact>]
let ``summary gives min, quartiles, median and max`` () =
    let s = Stats.summary data
    Assert.Equal(5, s.Length)
    Assert.Equal(1.0, s.[0])
    Assert.Equal(3.0, s.[2])
    Assert.Equal(10.0, s.[4])

let isNaN (x: float) = System.Double.IsNaN x

// The plots show these values in titles and use them for the 3 sigma bars, and
// catch the exception when the normal distribution can't be drawn

[<Fact>]
let ``empty data gives NaN`` () =
    let empty: float [] = [||]
    Assert.True(isNaN (Stats.mean empty))
    Assert.True(isNaN (Stats.median empty))
    Assert.True(isNaN (Stats.stdDev empty))
    Assert.True(isNaN (Stats.threeSig empty))
    Assert.True(isNaN (Stats.range empty))
    Assert.True(Stats.summary empty |> Array.forall isNaN)

[<Fact>]
let ``a single value has a mean and median but no spread`` () =
    let one = [| 2.5 |]
    Assert.Equal(2.5, Stats.mean one)
    Assert.Equal(2.5, Stats.median one)
    Assert.Equal(0.0, Stats.range one)
    Assert.True(isNaN (Stats.stdDev one))
    Assert.True(isNaN (Stats.threeSig one))

[<Fact>]
let ``normal density throws without a spread`` () =
    Assert.ThrowsAny<exn>(fun () -> Stats.normVal [| 2.5 |] 2.5 |> ignore) |> ignore
    Assert.ThrowsAny<exn>(fun () -> Stats.normDensities [||] [| 0.0 |] |> ignore) |> ignore

[<Fact>]
let ``box whiskers stop at the last value inside 1.5 IQR, and the rest are outliers`` () =
    let b = Stats.box [| -50.0; 1.0; 2.0; 3.0; 4.0; 5.0; 6.0; 7.0; 8.0; 100.0 |]
    Assert.Equal(1.0, b.LowerWhisker)
    Assert.Equal(8.0, b.UpperWhisker)
    Assert.Equal(4.5, b.Median)
    Assert.Equal<float []>([| -50.0; 100.0 |], b.Outliers)
    Assert.True(b.Q1 >= b.LowerWhisker && b.Q1 <= b.Median && b.Q3 >= b.Median && b.Q3 <= b.UpperWhisker)

[<Fact>]
let ``box of one value has no outliers`` () =
    let b = Stats.box [| 2.5 |]
    Assert.Equal((2.5, 2.5, 2.5), (b.LowerWhisker, b.Median, b.UpperWhisker))
    Assert.Empty(b.Outliers)
