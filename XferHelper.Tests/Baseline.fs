/// <summary>
/// Synthetic Inlinepositions files for the baseline tests, and what the Inline Positions window
/// computes from them. The files are built with integers only, so they are the same on every
/// machine and runtime. Never change a generator: the baseline values were computed from its
/// output. Add a new generator for a new case.
/// </summary>
module XferHelper.Tests.Baseline

open System
open System.Globalization
open XferHelper

let private inv = CultureInfo.InvariantCulture

/// A fixed pseudo-random sequence: a 32-bit linear congruential generator
type Lcg(seed: uint32) =
    let mutable state = seed

    member _.Next() =
        state <- state * 1664525u + 1013904223u
        state

    /// Uniform in (0, 1)
    member this.Uniform() = (float (this.Next()) + 0.5) / 4294967296.0

    /// Approximately standard normal: the sum of 12 uniforms less 6. Only exact arithmetic,
    /// unlike Box-Muller, whose Log and Cos can differ in the last bit between runtimes.
    member this.Normal() =
        let mutable sum = 0.0

        for _ in 1..12 do
            sum <- sum + this.Uniform()

        sum - 6.0

    /// An integer from 0 to n - 1
    member this.Below(n: int) = int (this.Next() % uint32 n)

/// A number of units of 10^-places, written as XferPrint writes it, without going through a double
let decimalText (places: int) (units: int64) =
    let scale = pown 10L places
    let sign = if units < 0L then "-" else ""
    let a = abs units
    sign + string (a / scale) + "." + (a % scale).ToString("D" + string places, inv)

/// What the missing rows hold in every number column, in units of 10^-5
let missingError = 99_900_000L

/// A row of a file with the CSVschemaAPR2021 header. Positions are in µm, errors in units of
/// 10 nm, angle error in units of 10^-4 and quality is the last four columns as written.
let fullLine num (xUm: int64) (yUm: int64) (rr: int, rc: int, r: int, c: int) (sr: int, sc: int) (xe: int64) (ye: int64) yld aln (ae: int64) (quality: string) =
    String.Join(
        "\t",
        [| "Inline_Trial"
           string num
           decimalText 3 xUm
           decimalText 3 yUm
           string rr
           string rc
           string r
           string c
           string sr
           string sc
           decimalText 5 xe
           decimalText 5 ye
           yld
           aln
           decimalText 4 ae
           quality |]
    )

/// A row of a file with the CSVschemaSingle header, which has no print or quality columns
let singleFormatLine num (xUm: int64) (yUm: int64) (sr: int, sc: int) (xe: int64) (ye: int64) yld aln (ae: int64) =
    String.Join(
        "\t",
        [| "Inline_Trial"
           string num
           decimalText 3 xUm
           decimalText 3 yUm
           string sr
           string sc
           decimalText 5 xe
           decimalText 5 ye
           yld
           aln
           decimalText 4 ae |]
    )

let private missingQuality = "999.0000\t999.0000\t999.0000\t999.0000"

let private quality (rng: Lcg) =
    String.Join(
        "\t",
        [| decimalText 4 (9_000L + int64 (rng.Below 1_000))
           decimalText 4 (150_000L + int64 (rng.Below 50_000))
           decimalText 4 (8_500L + int64 (rng.Below 1_000))
           decimalText 4 (140_000L + int64 (rng.Below 40_000)) |]
    )

/// How the errors of one print are made, in units of 10 nm, µrad and ppm
type PrintSpec =
    { Region: int * int * int * int
      ShiftX: float
      ShiftY: float
      SigmaX: float
      SigmaY: float
      RotationUrad: float
      ScalePpm: float }

/// What happens at one stamp site of a print instead of a normal measurement
type Site =
    | Normal
    | Missing
    /// Measured, and failed by the tool's own alignment test
    | ToolFail
    /// Fixed errors, in units of 10 nm
    | Fixed of int64 * int64
    /// Measured twice: the second row comes after the print's other rows
    | Twice

/// The rows of one print of 10 by 10 stamp sites, from image number first, and the next free number
let printRows (rng: Lcg) (first: int) (spec: PrintSpec) (site: int * int -> Site) =
    let rr, rc, _, _ = spec.Region
    let x0 = 300_000L + 20_000L * int64 rc
    let y0 = 300_000L + 20_000L * int64 rr
    let mutable num = first
    let rows = ResizeArray<string>()
    let again = ResizeArray<int * int>()

    let measured (sr: int) (sc: int) =
        // Position relative to the print's center, in mm
        let px = (float sc - 5.5) * 0.36
        let py = -(float sr - 5.5) * 0.36
        // mm of error, times 1e5, gives units of 10 nm
        let rot = spec.RotationUrad * 1e-6 * 1e5
        let scale = spec.ScalePpm * 1e-6 * 1e5

        let xe = spec.ShiftX + spec.SigmaX * rng.Normal() - rot * py + scale * px
        let ye = spec.ShiftY + spec.SigmaY * rng.Normal() + rot * px + scale * py
        int64 (Math.Round xe), int64 (Math.Round ye)

    let add (sr: int) (sc: int) (kind: Site) =
        let x = x0 + int64 (sc - 1) * 360L
        let y = y0 - int64 (sr - 1) * 360L
        let ae = int64 (rng.Below 3_000) - 1_500L

        let line =
            match kind with
            | Missing ->
                fullLine num x y spec.Region (sr, sc) missingError missingError " FAIL " " NA " 9_990_000L missingQuality
            | ToolFail ->
                let xe, ye = measured sr sc
                fullLine num x y spec.Region (sr, sc) xe ye " PASS " " FAIL " ae (quality rng)
            | Fixed (xe, ye) -> fullLine num x y spec.Region (sr, sc) xe ye " PASS " " PASS " ae (quality rng)
            | Normal
            | Twice ->
                let xe, ye = measured sr sc
                fullLine num x y spec.Region (sr, sc) xe ye " PASS " " PASS " ae (quality rng)

        rows.Add line
        num <- num + 1

    for sr in 1..10 do
        for sc in 1..10 do
            let kind = site (sr, sc)
            add sr sc kind

            if kind = Twice then
                again.Add((sr, sc))

    for (sr, sc) in again do
        add sr sc Normal

    List.ofSeq rows, num

/// <summary>
/// The main baseline file: four prints of 100 sites like a real wafer, with missing sites, a
/// position the tool failed, a site measured twice, large errors, errors exactly at 1.5, 0.7
/// and 10 µm, and a last row cut short, as if the tool was still writing it
/// </summary>
let mainFile () =
    let rng = Lcg 20261217u

    let specs =
        [ { Region = (1, 1, 1, 1); ShiftX = 30.0; ShiftY = -120.0; SigmaX = 15.0; SigmaY = 15.0; RotationUrad = 0.0; ScalePpm = 0.0 },
          (function
          | 10, 10
          | 9, 10 -> Missing
          | _ -> Normal)
          { Region = (1, 2, 1, 1); ShiftX = 25.0; ShiftY = -110.0; SigmaX = 35.0; SigmaY = 30.0; RotationUrad = 300.0; ScalePpm = 0.0 },
          (function
          | 5, 5 -> ToolFail
          | 1, 1 -> Fixed(1_500L, -110L)
          | 3, 3 -> Twice
          | _ -> Normal)
          { Region = (2, 1, 1, 1); ShiftX = 40.0; ShiftY = -130.0; SigmaX = 60.0; SigmaY = 55.0; RotationUrad = -100.0; ScalePpm = 50.0 },
          (function
          | 2, 2 -> Fixed(150L, 0L)
          | 2, 3 -> Fixed(0L, -70L)
          | 2, 4 -> Fixed(1_000L, 0L)
          | 2, 5 -> Fixed(-1_001L, 0L)
          | _ -> Normal)
          { Region = (2, 2, 1, 1); ShiftX = 20.0; ShiftY = -125.0; SigmaX = 20.0; SigmaY = 25.0; RotationUrad = 0.0; ScalePpm = 200.0 },
          (function
          | 7, 1 -> Fixed(10L, 3_000L)
          | 10, 1 -> Missing
          | _ -> Normal) ]

    let mutable num = 1
    let rows = ResizeArray<string>()

    for spec, site in specs do
        let printLines, next = printRows rng num spec site
        rows.AddRange printLines
        num <- next

    Metro.CSVschemaAPR2021 :: List.ofSeq rows @ [ sprintf "Inline_Trial\t%d\t300" num ]

/// A second file to merge with the main one: print 2,2,1,1 measured again, and a new print 3,1,1,1
let secondFile () =
    let rng = Lcg 1729u

    let specs =
        [ { Region = (2, 2, 1, 1); ShiftX = 22.0; ShiftY = -124.0; SigmaX = 22.0; SigmaY = 24.0; RotationUrad = 0.0; ScalePpm = 200.0 },
          (fun _ -> Normal)
          { Region = (3, 1, 1, 1); ShiftX = -50.0; ShiftY = 80.0; SigmaX = 45.0; SigmaY = 45.0; RotationUrad = 150.0; ScalePpm = -100.0 },
          (function
          | 4, 4 -> Missing
          | _ -> Normal) ]

    let mutable num = 1
    let rows = ResizeArray<string>()

    for spec, site in specs do
        let printLines, next = printRows rng num spec site
        rows.AddRange printLines
        num <- next

    Metro.CSVschemaAPR2021 :: List.ofSeq rows

/// A single-format file: 50 sites with no print columns, one missing and one failed by the tool
let singleFormatFile () =
    let rng = Lcg 42u

    let rows =
        [ for sr in 1..5 do
              for sc in 1..10 do
                  let num = (sr - 1) * 10 + sc
                  let x = 100_000L + int64 (sc - 1) * 360L
                  let y = 100_000L - int64 (sr - 1) * 360L

                  if (sr, sc) = (3, 7) then
                      singleFormatLine num x y (sr, sc) missingError missingError " FAIL " " NA " 9_990_000L
                  else
                      let xe = int64 (Math.Round(-15.0 + 25.0 * rng.Normal()))
                      let ye = int64 (Math.Round(60.0 + 25.0 * rng.Normal()))
                      let aln = if (sr, sc) = (1, 2) then " FAIL " else " PASS "
                      singleFormatLine num x y (sr, sc) xe ye " PASS " aln 0L ]

    Metro.CSVschemaSingle :: rows

/// <summary>
/// Rows with tokens and values XferPrint doesn't write: FAIL with FAIL, lowercase fail and na
/// with the missing value, and a NaN error, among five ordinary rows
/// </summary>
let oddTokensFile () =
    let ok num xe ye =
        fullLine num (int64 num * 1_000L) 0L (1, 1, 1, 1) (1, num) xe ye " PASS " " PASS " 0L "0.9000\t15.0000\t0.9000\t15.0000"

    [ Metro.CSVschemaAPR2021
      ok 1 10L -20L
      ok 2 15L -25L
      ok 3 5L -10L
      ok 4 20L -30L
      ok 5 12L -22L
      fullLine 6 6_000L 0L (1, 1, 1, 1) (1, 6) 50_000L 0L " FAIL " " FAIL " 0L "0.9000\t15.0000\t0.9000\t15.0000"
      fullLine 7 7_000L 0L (1, 1, 1, 1) (1, 7) missingError missingError " fail " " na " 9_990_000L missingQuality
      "Inline_Trial\t8\t8.000\t0.000\t1\t1\t1\t1\t1\t8\tNaN\t0.00010\t PASS \t PASS \t0.0000\t0.9000\t15.0000\t0.9000\t15.0000" ]

/// The numbers of one print in the Inline Positions window
type PrintNumbers =
    { Print: string
      Rows: int
      Pass: int
      /// The yield plot's value, in percent
      YieldPct: float
      /// The sigma plots' values, in µm, or NaN when the print has no passing position
      X3Sigma: float
      Y3Sigma: float }

/// The numbers the Inline Positions window shows on its Data tab
type WindowNumbers =
    { Raw: int
      Skipped: int
      Pass: int
      Fail: int
      Missing: int
      /// The scatter plot's title
      ScatterTitle: string
      /// The error scatter plot's title, with yields formatted in the invariant culture
      YieldTitle: string
      /// The histograms' titles, in µm
      XMedian: float
      X3Sigma: float
      YMedian: float
      Y3Sigma: float
      Prints: PrintNumbers [] }

/// <summary>
/// What MetroGraphs computes, by the same XferHelper calls in the same order: the constructor
/// and Apply Data Filters, then InitializeData, MakePlots, MakeScatterPlot,
/// MakeErrorScatterPlot, MakeHistograms, MakeSigmaScatter and MakeYieldPlot. Thresholds are
/// float32, as in the form, so 0.7 µm is not quite 0.7.
/// </summary>
let windowNumbers (thresholdX: float32) (thresholdY: float32) (filters: string [] []) (paths: string []) =
    let result = Metro.readAll paths
    let raw = Metro.filterData filters result.Positions
    let missing, data = Metro.missingData raw
    let prints = Metro.prints raw |> Array.distinct
    let rawByPrint = Metro.groupByPrint raw
    Metro.rescore data (float thresholdX) (float thresholdY) 0.0 0.0
    let fail, pass = Metro.failData data
    let passByPrint = Metro.groupByPrint pass

    let yieldTitle =
        if raw.Length = 0 then
            "No data"
        else
            let fYld = float32 pass.Length / float32 raw.Length
            let pYld = float32 (pass.Length + fail.Length) / float32 raw.Length
            String.Format(inv, "Func. Yield: {0}   Print Yield: {1}", fYld.ToString("p", inv), pYld.ToString("p", inv))

    let sigma (values: float []) =
        if values.Length = 0 then nan else Stats.threeSig values

    { Raw = raw.Length
      Skipped = result.Skipped
      Pass = pass.Length
      Fail = fail.Length
      Missing = missing.Length
      ScatterTitle = sprintf "%d Pass   %d Fail   %d Missing" pass.Length fail.Length missing.Length
      YieldTitle = yieldTitle
      XMedian = Stats.median (Metro.xError pass)
      X3Sigma = Stats.threeSig (Metro.xError pass)
      YMedian = Stats.median (Metro.yError pass)
      Y3Sigma = Stats.threeSig (Metro.yError pass)
      Prints =
        prints
        |> Array.map (fun print ->
            let printPass = Metro.printFrom passByPrint print
            let printRaw = Metro.printFrom rawByPrint print

            { Print = print
              Rows = printRaw.Length
              Pass = printPass.Length
              YieldPct = float (float32 printPass.Length / float32 printRaw.Length * 100.0f)
              X3Sigma = sigma (Metro.xError printPass)
              Y3Sigma = sigma (Metro.yError printPass) }) }

/// <summary>
/// The per-print stats that Copy Stats copies, by MakePrintPlot's calls, after the Data tab's
/// MakePlots has rescored the positions at the default thresholds
/// </summary>
let copyStats (printThresholdX: float32) (printThresholdY: float32) (removeMedianError: bool) (removeFittedTransform: bool) (paths: string []) =
    let raw = (Metro.readAll paths).Positions
    let _, data = Metro.missingData raw
    let prints = Metro.prints raw |> Array.distinct
    Metro.rescore data 10.0 10.0 0.0 0.0
    let tx, ty = float printThresholdX, float printThresholdY

    if removeFittedTransform then
        let byPrint = Metro.groupByPrint data

        prints
        |> Array.map (fun p -> Placement.removePrintFit tx ty (Metro.printFrom byPrint p) |> fst)
    else
        let xMedian, yMedian =
            if removeMedianError && data.Length > 0 then
                Metro.xErrorMedian data, Metro.yErrorMedian data
            else
                0.0, 0.0

        let passingByPrint =
            Metro.within tx ty xMedian yMedian data
            |> Metro.groupByPrint

        prints
        |> Array.map (fun p -> Placement.summarize (Metro.printFrom passingByPrint p))

/// <summary>
/// Each print's entropy for a plot type, which Copy Stats copies when Print Color By Entropy is
/// on, by MakePrintPlot's and PrintEntropy's calls at the default print thresholds
/// </summary>
let entropy (plotType: string) (removeFittedTransform: bool) (paths: string []) =
    let raw = (Metro.readAll paths).Positions
    let _, data = Metro.missingData raw
    let prints = Metro.prints raw |> Array.distinct

    let passing, xMedian, yMedian =
        if removeFittedTransform then
            let byPrint = Metro.groupByPrint data

            prints
            |> Array.collect (fun p -> Placement.removePrintFit 1.5 1.5 (Metro.printFrom byPrint p) |> snd),
            0.0,
            0.0
        else
            let xMedian, yMedian = Metro.xErrorMedian data, Metro.yErrorMedian data
            Metro.within 1.5 1.5 xMedian yMedian data, xMedian, yMedian

    let isQuality = plotType <> "Vectors" && plotType <> "Angle"
    let source = if isQuality then fst (Metro.withQuality plotType data) else passing
    let byPrint = Metro.groupByPrint source
    let printData = prints |> Array.map (Metro.printFrom byPrint)

    match plotType with
    | "Vectors" ->
        Stats.sharedEntropy2D
            8
            (printData
             |> Array.map (fun d -> d |> Array.map (fun p -> p.XE - xMedian), d |> Array.map (fun p -> p.YE - yMedian)))
    | "Angle" -> Stats.sharedEntropy 16 (printData |> Array.map (Array.map (fun p -> p.AE)))
    | _ -> Stats.sharedEntropy 16 (printData |> Array.map (Array.map (Metro.quality plotType)))
