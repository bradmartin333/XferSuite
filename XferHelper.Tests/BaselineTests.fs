/// <summary>
/// Pins what v4.12's Inline Positions window computes: analysis definition 1. The expected values
/// are what v4.12 computed from the files in Baseline, written in once on 17 December 2026. They
/// show that later versions compute what v4.12 computes, not that v4.12 is right. A failure here
/// means a reported number moved. Never change an expected value to make a test pass.
/// </summary>
module XferHelper.Tests.BaselineTests

open Xunit
open XferHelper
open XferHelper.Tests.TestData
open XferHelper.Tests.Baseline

/// Decimal places compared. Stats rounds to 3, so this is exact for them, and it is far finer
/// than anything shown for the rest.
let private places = 6

let private near (expected: float) (actual: float) = Assert.Equal(expected, actual, places)

let private assertWindow
    (raw, skipped, pass, fail, missing)
    (scatterTitle: string, yieldTitle: string)
    (xMedian, x3Sigma, yMedian, y3Sigma)
    (prints: (string * int * int * float * float * float) list)
    (n: WindowNumbers)
    =
    Assert.Equal((raw, skipped, pass, fail, missing), (n.Raw, n.Skipped, n.Pass, n.Fail, n.Missing))
    Assert.Equal(scatterTitle, n.ScatterTitle)
    Assert.Equal(yieldTitle, n.YieldTitle)
    near xMedian n.XMedian
    near x3Sigma n.X3Sigma
    near yMedian n.YMedian
    near y3Sigma n.Y3Sigma
    Assert.Equal(prints.Length, n.Prints.Length)

    for (print, rows, printPass, yieldPct, x3, y3), actual in Seq.zip prints n.Prints do
        Assert.Equal((print, rows, printPass), (actual.Print, actual.Rows, actual.Pass))
        near yieldPct actual.YieldPct
        near x3 actual.X3Sigma
        near y3 actual.Y3Sigma

let private assertStats (expected: (float * float * float * float * float) list) (actual: Placement.Summary []) =
    Assert.Equal(expected.Length, actual.Length)

    for (rotation, scale, majorAxis, residualX, residualY), s in Seq.zip expected actual do
        near rotation s.Rotation
        near scale s.Scale
        near majorAxis s.MajorAxisAngle
        near residualX s.ResidualX3Sigma
        near residualY s.ResidualY3Sigma

let private onMain f = withFile (mainFile ()) (fun path -> f [| path |])

let private defaults = windowNumbers 10.0f 10.0f [||]

[<Fact>]
let ``Baseline: main file at the default thresholds`` () =
    onMain (fun paths ->
        defaults paths
        |> assertWindow
            (401, 1, 395, 3, 3)
            ("395 Pass   3 Fail   3 Missing", "Func. Yield: 98.50 %   Print Yield: 99.25 %")
            (0.3, 1.907, -1.22, 1.168)
            [ "(1, 1, 1, 1)", 100, 98, 98.0, 0.413, 0.452
              "(1, 2, 1, 1)", 101, 100, 99.009902954101563, 1.379, 1.318
              "(2, 1, 1, 1)", 100, 99, 99.0, 3.397, 1.635
              "(2, 2, 1, 1)", 100, 98, 98.0, 0.811, 0.845 ])

[<Fact>]
let ``Baseline: main file at 1.5 µm, where errors of exactly 1.5 µm pass`` () =
    onMain (fun paths ->
        windowNumbers 1.5f 1.5f [||] paths
        |> assertWindow
            (401, 1, 315, 83, 3)
            ("315 Pass   83 Fail   3 Missing", "Func. Yield: 78.55 %   Print Yield: 99.25 %")
            (0.28, 1.108, -1.15, 0.839)
            [ "(1, 1, 1, 1)", 100, 93, 93.0, 0.409, 0.388
              "(1, 2, 1, 1)", 101, 81, 80.1980209350586, 1.377, 0.948
              "(2, 1, 1, 1)", 100, 60, 60.000003814697266, 1.629, 1.184
              "(2, 2, 1, 1)", 100, 81, 81.0, 0.835, 0.616 ])

[<Fact>]
let ``Baseline: main file at 0.7 µm, where errors of exactly 0.7 µm fail`` () =
    onMain (fun paths ->
        windowNumbers 0.7f 0.7f [||] paths
        |> assertWindow
            (401, 1, 26, 372, 3)
            ("26 Pass   372 Fail   3 Missing", "Func. Yield: 6.48 %   Print Yield: 99.25 %")
            (-0.065, 1.044, -0.5, 0.462)
            [ "(1, 1, 1, 1)", 100, 0, 0.0, nan, nan
              "(1, 2, 1, 1)", 101, 14, 13.8613862991333, 1.089, 0.528
              "(2, 1, 1, 1)", 100, 11, 11.0, 1.037, 0.385
              "(2, 2, 1, 1)", 100, 1, 1.0, nan, nan ])

[<Fact>]
let ``Baseline: main file merged with a second file`` () =
    withFile (mainFile ()) (fun main ->
        withFile (secondFile ()) (fun second ->
            defaults [| main; second |]
            |> assertWindow
                (601, 1, 594, 3, 4)
                ("594 Pass   3 Fail   4 Missing", "Func. Yield: 98.84 %   Print Yield: 99.33 %")
                (0.215, 1.916, -1.15, 2.462)
                [ "(1, 1, 1, 1)", 100, 98, 98.0, 0.413, 0.452
                  "(1, 2, 1, 1)", 101, 100, 99.009902954101563, 1.379, 1.318
                  "(2, 1, 1, 1)", 100, 99, 99.0, 3.397, 1.635
                  "(2, 2, 1, 1)", 200, 198, 99.0, 0.818, 0.867
                  "(3, 1, 1, 1)", 100, 99, 99.0, 1.473, 1.575 ]))

[<Fact>]
let ``Baseline: main file merged with itself counts every row twice`` () =
    onMain (fun paths ->
        defaults (Array.append paths paths)
        |> assertWindow
            (802, 2, 790, 6, 6)
            ("790 Pass   6 Fail   6 Missing", "Func. Yield: 98.50 %   Print Yield: 99.25 %")
            (0.3, 1.906, -1.22, 1.167)
            [ "(1, 1, 1, 1)", 200, 196, 98.0, 0.412, 0.45
              "(1, 2, 1, 1)", 202, 200, 99.009902954101563, 1.376, 1.315
              "(2, 1, 1, 1)", 200, 198, 99.0, 3.388, 1.631
              "(2, 2, 1, 1)", 200, 196, 98.0, 0.809, 0.843 ])

[<Fact>]
let ``Baseline: main file filtered to stamp rows 1 to 5`` () =
    onMain (fun paths ->
        windowNumbers 10.0f 10.0f [| [| "SR"; "<="; "5" |] |] paths
        |> assertWindow
            (201, 1, 199, 2, 0)
            ("199 Pass   2 Fail   0 Missing", "Func. Yield: 99.00 %   Print Yield: 100.00 %")
            (0.23, 2.396, -1.16, 1.13)
            [ "(1, 1, 1, 1)", 50, 50, 100.0, 0.402, 0.415
              "(1, 2, 1, 1)", 51, 50, 98.039215087890625, 0.99, 1.303
              "(2, 1, 1, 1)", 50, 49, 98.0, 4.459, 1.674
              "(2, 2, 1, 1)", 50, 50, 100.0, 0.782, 0.657 ])

[<Fact>]
let ``Baseline: main file filtered by X error in mm and by region row`` () =
    onMain (fun paths ->
        windowNumbers 10.0f 10.0f [| [| "XE"; "<"; "0.001" |]; [| "RR"; "=="; "2" |] |] paths
        |> assertWindow
            (187, 1, 185, 2, 0)
            ("185 Pass   2 Fail   0 Missing", "Func. Yield: 98.93 %   Print Yield: 100.00 %")
            (0.27, 1.179, -1.28, 1.227)
            [ "(2, 1, 1, 1)", 88, 87, 98.863639831542969, 1.492, 1.544
              "(2, 2, 1, 1)", 99, 98, 98.989898681640625, 0.811, 0.845 ])

[<Fact>]
let ``Baseline: single-format file`` () =
    withFile (singleFormatFile ()) (fun path ->
        defaults [| path |]
        |> assertWindow
            (50, 0, 49, 0, 1)
            ("49 Pass   0 Fail   1 Missing", "Func. Yield: 98.00 %   Print Yield: 98.00 %")
            (-0.13, 0.647, 0.66, 0.604)
            [ "(1, 1, 1, 1)", 50, 49, 98.0, 0.647, 0.604 ])

[<Fact>]
let ``Baseline: tokens XferPrint doesn't write are counted as passing`` () =
    withFile (oddTokensFile ()) (fun path ->
        defaults [| path |]
        |> assertWindow
            (8, 0, 7, 1, 0)
            ("7 Pass   1 Fail   0 Missing", "Func. Yield: 87.50 %   Print Yield: 100.00 %")
            (0.15, 1132665.055, -0.2, 1132759.728)
            [ "(1, 1, 1, 1)", 8, 7, 87.5, 1132665.055, 1132759.728 ])

[<Fact>]
let ``Baseline: Copy Stats at the default print settings`` () =
    onMain (fun paths ->
        copyStats 1.5f 1.5f true false paths
        |> assertStats
            [ -7.4643298942364309, -1.4944851393448735, -67.71837931088649, 0.4103359966565181, 0.45303188885022894
              317.53518463713931, 10.512232415902115, -22.562638474298005, 0.91479664212524137, 0.93476711878489327
              -12.673870372423846, 75.124463544191116, -22.187892799318391, 1.6407012686537819, 1.5235930641339848
              -11.103139314826036, 166.77766409924851, -51.423229908718149, 0.53911324851561593, 0.73989149106295737 ])

[<Fact>]
let ``Baseline: Copy Stats without removing the median error`` () =
    onMain (fun paths ->
        copyStats 1.5f 1.5f false false paths
        |> assertStats
            [ -0.29908723607681104, -2.9687553263500375, -28.505807753844604, 0.40880698805110716, 0.38775113916205178
              266.99164107813067, 12.543784828840861, -0.50313730493281661, 0.96321069638388468, 0.78091835597991355
              31.430429230611953, 48.661543162002253, -5.354903181913869, 1.6138175347207535, 1.1782093136311125
              -15.030203202424753, 137.42088257424911, -23.658642425226926, 0.57977841167739608, 0.61515799591648823 ])

[<Fact>]
let ``Baseline: Copy Stats with each print's fitted transform removed`` () =
    onMain (fun paths ->
        copyStats 1.5f 1.5f true true paths
        |> assertStats
            [ -7.4643298942364309, -1.4944851393448735, -67.71837931088649, 0.4103359966565181, 0.45303188885022894
              317.53518463713931, 10.512232415902115, -22.562638474298005, 0.91479664212524137, 0.93476711878489327
              -0.25253490538561318, 80.2330116742974, -14.790473049566318, 1.6493625966529533, 1.5851523858332883
              -11.103139314826036, 166.77766409924851, -51.423229908718149, 0.53911324851561593, 0.73989149106295737 ])

let private assertEntropy (expected: float list) (actual: float []) =
    Assert.Equal(expected.Length, actual.Length)

    for e, a in Seq.zip expected actual do
        near e a

[<Fact>]
let ``Baseline: entropy of the vectors, with the median error and with each print's fit removed`` () =
    onMain (fun paths ->
        entropy "Vectors" false paths
        |> assertEntropy [ 0.47184953734868168; 0.85280399095539072; 0.87024747756883714; 0.67627233414759624 ]

        entropy "Vectors" true paths
        |> assertEntropy [ 0.44799988493440679; 0.72298162043039715; 0.8983390021578358; 0.61500104792103394 ])

[<Fact>]
let ``Baseline: entropy of the angle error`` () =
    onMain (fun paths ->
        entropy "Angle" false paths
        |> assertEntropy [ 0.96998026659995085; 0.981378100871502; 0.97686105290762881; 0.95715285096058322 ]

        entropy "Angle" true paths
        |> assertEntropy [ 0.96998026659995085; 0.981378100871502; 0.97744756548855594; 0.95715285096058322 ])

[<Fact>]
let ``Baseline: entropy of quality columns`` () =
    onMain (fun paths ->
        entropy "Target_Score" false paths
        |> assertEntropy [ 0.96779871659189276; 0.97820406399767379; 0.98360932173720206; 0.96316484023496951 ]

        entropy "Source_Contrast" false paths
        |> assertEntropy [ 0.93129213986231429; 0.98187039937565757; 0.97023224965302524; 0.9625700878085387 ])
