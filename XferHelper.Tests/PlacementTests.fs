module XferHelper.Tests.PlacementTests

open System
open Xunit
open XferHelper
open XferHelper.Tests.TestData

/// A 5x5 grid of positions (mm) around (100, 50)
let grid =
    [| for i in -2 .. 2 do
           for j in -2 .. 2 do
               yield 100.0 + float i * 10.0, 50.0 + float j * 10.0 |]

[<Fact>]
let ``fewer than two positions give NaN`` () =
    let s = Placement.summarize [| position 0.0 0.0 0.001 0.001 |]
    Assert.True(Double.IsNaN s.Rotation)
    Assert.True(Double.IsNaN s.MajorAxisAngle)

[<Fact>]
let ``recovers a pure rotation in µrad`` () =
    // Counter-clockwise rotation of 25 µrad about the grid center, plus an offset
    let theta = 25e-6

    let data =
        grid
        |> Array.map (fun (x, y) ->
            let dx, dy = x - 100.0, y - 50.0
            position x y (-theta * dy + 0.002) (theta * dx - 0.001))

    let s = Placement.summarize data
    Assert.Equal(25.0, s.Rotation, 6)

[<Fact>]
let ``a pure translation has no rotation`` () =
    let data = grid |> Array.map (fun (x, y) -> position x y 0.002 -0.001)
    Assert.Equal(0.0, (Placement.summarize data).Rotation, 9)

[<Fact>]
let ``major axis follows the direction of the error spread`` () =
    // Errors spread along a 30 degree line
    let angle = 30.0 * Math.PI / 180.0

    let data =
        grid
        |> Array.mapi (fun i (x, y) ->
            let t = float (i - 12) * 1e-4
            position x y (t * cos angle) (t * sin angle))

    Assert.Equal(30.0, (Placement.summarize data).MajorAxisAngle, 6)

[<Fact>]
let ``recovers a rotation from positions on one line`` () =
    // A single row of positions along X still shows rotation as a Y error gradient
    let theta = 25e-6

    let data =
        [| for i in -2 .. 2 ->
               let dx = float i * 10.0
               position (100.0 + dx) 50.0 0.002 (theta * dx - 0.001) |]

    Assert.Equal(25.0, (Placement.summarize data).Rotation, 6)

    // The same along a diagonal line
    let diagonal =
        [| for i in -2 .. 2 ->
               let d = float i * 10.0
               position (100.0 + d) (50.0 + d) (-theta * d) (theta * d) |]

    Assert.Equal(25.0, (Placement.summarize diagonal).Rotation, 6)

[<Fact>]
let ``positions at one point have no rotation but keep a major axis`` () =
    let data =
        [| position 5.0 5.0 0.001 0.001
           position 5.0 5.0 -0.001 -0.001
           position 5.0 5.0 0.002 0.002 |]

    let s = Placement.summarize data
    Assert.True(Double.IsNaN s.Rotation)
    Assert.Equal(45.0, s.MajorAxisAngle, 6)

[<Fact>]
let ``no major axis when every error is the same`` () =
    let data = grid |> Array.map (fun (x, y) -> position x y 0.002 -0.001)
    Assert.True(Double.IsNaN (Placement.summarize data).MajorAxisAngle)

[<Fact>]
let ``no major axis when the spread is the same in every direction`` () =
    let data =
        [| position 0.0 0.0 0.001 0.0
           position 1.0 0.0 -0.001 0.0
           position 0.0 1.0 0.0 0.001
           position 1.0 1.0 0.0 -0.001 |]

    Assert.True(Double.IsNaN (Placement.summarize data).MajorAxisAngle)

/// Errors of a similarity transform about the grid center: shift (mm), scale and rotation (ratios)
let similarity shiftX shiftY scale theta =
    grid
    |> Array.map (fun (x, y) ->
        let dx, dy = x - 100.0, y - 50.0
        position x y (shiftX + scale * dx - theta * dy) (shiftY + scale * dy + theta * dx))

[<Fact>]
let ``recovers scale in ppm alongside rotation`` () =
    let s = Placement.summarize (similarity 0.002 -0.001 40e-6 25e-6)
    Assert.Equal(40.0, s.Scale, 6)
    Assert.Equal(25.0, s.Rotation, 6)

[<Fact>]
let ``removing the fit of a pure transform leaves no error`` () =
    let data = similarity 0.002 -0.001 40e-6 25e-6
    let s = Placement.summarize data

    for p in Placement.removeFit s.Fit data do
        Assert.Equal(0.0, p.XE, 12)
        Assert.Equal(0.0, p.YE, 12)

    Assert.Equal(0.0, s.ResidualX3Sigma, 9)
    Assert.Equal(0.0, s.ResidualY3Sigma, 9)

[<Fact>]
let ``residual 3 sigma is the error the transform can't explain`` () =
    // Alternating ±1 µm in X on top of a transform
    let data =
        similarity 0.002 -0.001 40e-6 25e-6
        |> Array.mapi (fun i p -> { p with XE = p.XE + (if i % 2 = 0 then 0.001 else -0.001) })

    let s = Placement.summarize data
    // About 3 µm, less the little of the noise that the fit absorbs
    Assert.InRange(s.ResidualX3Sigma, 2.5, 3.1)
    Assert.Equal(0.0, s.ResidualY3Sigma, 9)

[<Fact>]
let ``removing the fit is relative to the positions, wherever they are`` () =
    // Fitted on the grid, applied to a position outside it
    let f = Placement.fit (similarity 0.0 0.0 0.0 25e-6)
    let outside = position 130.0 50.0 0.0 (25e-6 * 30.0)
    let r = Placement.removeFit f [| outside |]
    Assert.Equal(0.0, r.[0].XE, 12)
    Assert.Equal(0.0, r.[0].YE, 12)

[<Fact>]
let ``one position is fitted by a shift only`` () =
    let f = Placement.fit [| position 5.0 5.0 0.003 -0.002 |]
    Assert.Equal(1, f.Count)
    Assert.Equal(0.003, f.ShiftX, 12)
    Assert.Equal(-0.002, f.ShiftY, 12)
    Assert.Equal(0.0, f.Scale)
    Assert.Equal(0.0, f.Rotation)
    let s = Placement.summarize [| position 5.0 5.0 0.003 -0.002 |]
    Assert.True(Double.IsNaN s.Scale)
    Assert.True(Double.IsNaN s.ResidualX3Sigma)

[<Fact>]
let ``no positions give an empty fit that a translation can stand in for`` () =
    Assert.Equal(0, (Placement.fit [||]).Count)
    let r = Placement.removeFit (Placement.translation 0.001 0.002) [| position 1.0 2.0 0.004 0.002 |]
    Assert.Equal(0.003, r.[0].XE, 12)
    Assert.Equal(0.0, r.[0].YE, 12)

[<Fact>]
let ``removing a print's fit keeps a print whose shift is past the thresholds`` () =
    // Shifted 3 µm, past a 1.5 µm threshold around zero, plus one position 50 µm off
    let outlier = position 100.0 50.0 0.053 0.003
    let data = Array.append (similarity 0.003 0.003 0.0 25e-6) [| outlier |]
    Assert.Empty(Metro.within 1.5 1.5 0.0 0.0 data)
    let s, passing = Placement.removePrintFit 1.5 1.5 data
    // The outlier is left out of the fit and still fails on the error the fit leaves
    Assert.Equal(25, s.Fit.Count)
    Assert.Equal(25.0, s.Rotation, 6)
    Assert.Equal(25, passing.Length)
    Assert.DoesNotContain(passing, fun p -> p.XE > 0.01)
    // The residual 3σ is of the passing positions
    Assert.Equal(0.0, s.ResidualX3Sigma, 9)
    Assert.Equal(0.0, s.ResidualY3Sigma, 9)

[<Fact>]
let ``removing a print's fit with nothing to fit removes its median error`` () =
    // Two positions 4 µm apart, so neither is within 1 µm of their median
    let data = [| position 0.0 0.0 0.002 0.0; position 1.0 0.0 0.006 0.0 |]
    let s, passing = Placement.removePrintFit 1.0 1.0 data
    Assert.Equal(0, s.Fit.Count)
    Assert.Equal(0.004, s.Fit.ShiftX, 12)
    Assert.Empty(passing)
