module XferHelper.Tests.StatsTests

open System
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
let ``sharedEntropy is 0 for one bin and 1 for every bin filled evenly`` () =
    // Shared range 0..3 with 4 bins: the first group is all in one bin, the second fills each once
    let result = Stats.sharedEntropy 4 [| [| 0.0; 0.0; 0.0; 0.0 |]; [| 0.0; 1.0; 2.0; 3.0 |] |]
    Assert.Equal(0.0, result.[0], 9)
    Assert.Equal(1.0, result.[1], 9)

[<Fact>]
let ``sharedEntropy of half and half is half of four bins`` () =
    let result = Stats.sharedEntropy 4 [| [| 0.0; 0.0; 3.0; 3.0 |] |]
    Assert.Equal(0.5, result.[0], 9)

[<Fact>]
let ``sharedEntropy uses the same bins for every group`` () =
    // On its own the narrow group would fill bins; next to the wide group it's in one
    let narrow = [| 0.0; 0.01; 0.02; 0.03 |]
    let alone = Stats.sharedEntropy 4 [| narrow |]
    let together = Stats.sharedEntropy 4 [| narrow; [| 0.0; 10.0; 20.0; 30.0 |] |]
    Assert.True(alone.[0] > 0.5)
    Assert.Equal(0.0, together.[0], 9)

[<Fact>]
let ``sharedEntropy leaves out NaN and is NaN for fewer than 2 values`` () =
    let result = Stats.sharedEntropy 4 [| [| nan; 1.0; 1.0 |]; [||]; [| nan |]; [| 2.0 |] |]
    Assert.Equal(0.0, result.[0], 9)
    Assert.True(isNaN result.[1])
    Assert.True(isNaN result.[2])
    Assert.True(isNaN result.[3])

[<Fact>]
let ``sharedEntropy holds a group with fewer values than bins to what those values can fill`` () =
    // 2 values in different bins are as spread as 2 values can be, next to 4 that fill every bin
    let result = Stats.sharedEntropy 4 [| [| 0.0; 3.0 |]; [| 0.0; 1.0; 2.0; 3.0 |] |]
    Assert.Equal(1.0, result.[0], 9)
    Assert.Equal(1.0, result.[1], 9)

[<Fact>]
let ``sharedEntropy counts outliers in the end bins`` () =
    // 1 outlier in 200 is past the 99th percentile, so it can't stretch the bins
    let values = Array.append (Array.init 199 (fun i -> float (i % 4))) [| 1e6 |]
    let result = Stats.sharedEntropy 4 [| values |]
    Assert.True(result.[0] > 0.95)

[<Fact>]
let ``sharedEntropy needs at least 2 bins`` () =
    Assert.Throws<ArgumentException>(fun () -> Stats.sharedEntropy 1 [| [| 1.0 |] |] |> ignore) |> ignore

[<Fact>]
let ``sharedEntropy2D bins pairs on a grid`` () =
    let xs = [| 0.0; 0.0; 1.0; 1.0 |]
    let ys = [| 0.0; 1.0; 0.0; 1.0 |]
    // Four corners of a 2 by 2 grid fill every cell once
    let spread = Stats.sharedEntropy2D 2 [| xs, ys; [| 0.0; 0.0 |], [| 0.0; 0.0 |] |]
    Assert.Equal(1.0, spread.[0], 9)
    Assert.Equal(0.0, spread.[1], 9)
    // Along one line, the pairs fill 2 of 4 cells
    let line = Stats.sharedEntropy2D 2 [| xs, [| 0.0; 0.0; 0.0; 1.0 |] |]
    Assert.True(line.[0] > 0.0 && line.[0] < 1.0)
    let withNaN = Stats.sharedEntropy2D 2 [| [| nan; 0.0; 0.0 |], [| 0.0; 0.0; 0.0 |] |]
    Assert.Equal(0.0, withNaN.[0], 9)
