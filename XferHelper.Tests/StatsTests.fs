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
