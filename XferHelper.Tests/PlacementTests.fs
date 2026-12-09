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
    // Counter-clockwise rotation of 25 µrad about the grid centre, plus an offset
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
