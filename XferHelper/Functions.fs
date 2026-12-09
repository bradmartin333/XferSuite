namespace XferHelper

open MathNet.Numerics.Statistics
open MathNet.Numerics.Distributions
open System.IO
open System

module Stats =
    let mean (data: float []) = Math.Round(Statistics.Mean(data), 3)

    let median (data: float []) = Math.Round(Statistics.Median(data), 3)

    let stdDev (data: float []) = Statistics.StandardDeviation(data)

    let threeSig (data: float []) = Math.Round(stdDev (data) * 3.0, 3)

    /// <returns>Probability density at x = i for the distribution data</returns>
    let normVal (data: float []) (i: float) : float =
        let norm = Normal.WithMeanStdDev(mean (data), stdDev (data))
        norm.Density(i)

    /// <returns>Probability densities at each of the points for the distribution data</returns>
    let normDensities (data: float []) (points: float []) : float [] =
        let norm = Normal.WithMeanStdDev(mean (data), stdDev (data))
        points |> Array.map norm.Density

    let summary (data: float []) = Statistics.FiveNumberSummary(data)

    let range (data: float []) = data.Maximum() - data.Minimum()

module Metro =
    [<Literal>]
    let CSVschema =
        "Inline_Trial\tImage_Number\tX_Position\tY_Position\tTarget_RR\tTarget_RC\tTarget_R\tTarget_C\tStamp_R\tStamp_C\tX_error\tY_error\tYield_Measure\tAlignment_Measure\tAngle_error"

    [<Literal>]
    let CSVschemaAPR2021 =
        "Inline_Trial\tImage_Number\tX_Position\tY_Position\tTarget_RR\tTarget_RC\tTarget_R\tTarget_C\tStamp_R\tStamp_C\tX_error\tY_error\tYield_Measure\tAlignment_Measure\tAngle_error\tTarget_Score\tTarget_Contrast\tSource_Score\tSource_Contrast"

    [<Literal>]
    let CSVschemaSingle =
        "Inline_Trial\tImage_Number\tX_Position\tY_Position\tStamp_R\tStamp_C\tX_error\tY_error\tYield_Measure\tAlignment_Measure\tAngle_error"

    [<Literal>]
    let CSVschemaSingleAPR2021 =
        "Inline_Trial\tImage_Number\tX_Position\tY_Position\tStamp_R\tStamp_C\tX_error\tY_error\tYield_Measure\tAlignment_Measure\tAngle_error\tTarget_Score\tTarget_Contrast\tSource_Score\tSource_Contrast"

    /// <summary>True if the header line is one of the single-format schemas</summary>
    let isSingle (header: string) =
        header = CSVschemaSingle
        || header = CSVschemaSingleAPR2021

    let verify (path: string) =
        // Only the header and the first data line are needed
        let data = File.ReadLines path |> Seq.truncate 2 |> Seq.toArray

        if data.Length < 2 then
            0 //Insufficient Data/Empty File
        else if data.[0] = CSVschema
                || data.[0] = CSVschemaAPR2021 then
            1
        elif isSingle data.[0] then
            2
        else
            3 //Fail

    type Position =
        { mutable PrintNum: int
          Num: int
          X: float
          Y: float
          RR: int
          RC: int
          R: int
          C: int
          SR: int
          SC: int
          XE: float
          YE: float
          Yld: string
          mutable Aln: string
          AE: float }

    let toPosition (single: bool) (csvData: string) =
        let columns = csvData.Split('\t')
        let Num = int columns.[1]
        let X = float columns.[2]
        let Y = float columns.[3]
        let RR = if single then 1 else int columns.[4]
        let RC = if single then 1 else int columns.[5]
        let R = if single then 1 else int columns.[6]
        let C = if single then 1 else int columns.[7]

        let SR =
            if single then
                int columns.[4]
            else
                int columns.[8]

        let SC =
            if single then
                int columns.[5]
            else
                int columns.[9]

        let XE =
            if single then
                float columns.[6]
            else
                float columns.[10]

        let YE =
            if single then
                float columns.[7]
            else
                float columns.[11]

        let Yld =
            if single then
                string columns.[8]
            else
                string columns.[12]

        let Aln =
            if single then
                string columns.[9]
            else
                string columns.[13]

        let AE =
            if single then
                float columns.[10]
            else
                float columns.[14]

        { PrintNum = 0
          Num = Num
          X = X
          Y = Y
          RR = RR
          RC = RC
          R = R
          C = C
          SR = SR
          SC = SC
          XE = XE
          YE = YE
          Yld = Yld
          Aln = Aln
          AE = AE }

    let reader (path: string) =
        let data = File.ReadAllLines path
        // Detect the format from this file's own header so earlier files can't affect parsing
        let single = data.Length > 0 && isSingle data.[0]

        data.[1..]
        |> Array.filter (fun x -> x <> "")
        |> Array.map (toPosition single)

    let data (path: string) = reader path

    /// <summary>Copy each position, so a form can change PrintNum or Aln without changing the caller's data</summary>
    let copyData (data: Position []) =
        data |> Array.map (fun x -> { x with PrintNum = x.PrintNum })

    let missingData (data: Position []) =
        data
        |> Array.partition (fun x -> x.Yld = " FAIL " && x.Aln = " NA ")

    let failData (data: Position []) =
        data
        |> Array.partition (fun x -> x.Yld = " PASS " && x.Aln = " FAIL ")

    /// <returns>Array of print RR RC R C strings</returns>
    let prints (data: Position []) =
        data
        |> Array.map (fun x -> x.RR, x.RC, x.R, x.C)
        |> Array.map (fun x -> string x)
    
    /// <returns>Position array from specified RR RC R C string</returns>
    let getPrint (index: string) (data: Position []) =
        let info = index.[1 .. index.Length - 2].Split(',')
        let RR = int info.[0]
        let RC = int info.[1]
        let R = int info.[2]
        let C = int info.[3]
        data
        |> Array.filter (fun x -> x.RR = RR && x.RC = RC && x.R = R && x.C = C)

    /// <returns>Positions grouped by print, keyed by the same RR RC R C strings as prints</returns>
    let groupByPrint (data: Position []) : System.Collections.Generic.IDictionary<string, Position []> =
        data
        |> Array.groupBy (fun x -> string (x.RR, x.RC, x.R, x.C))
        |> dict

    /// <returns>Positions for one print from groupByPrint, or an empty array if it has none</returns>
    let printFrom (groups: System.Collections.Generic.IDictionary<string, Position []>) (index: string) =
        match groups.TryGetValue index with
        | true, positions -> positions
        | _ -> [||]

    let xPos (data: Position []) = data |> Array.map (fun x -> x.X)

    let yPos (data: Position []) = data |> Array.map (fun x -> x.Y)

    let xError (data: Position []) = data |> Array.map (fun x -> x.XE * 1e3)

    let yError (data: Position []) = data |> Array.map (fun x -> x.YE * 1e3)

    let xErrorMedian (data: Position []) =
        data
        |> Array.map (fun x -> x.XE)
        |> Statistics.Median

    let yErrorMedian (data: Position []) =
        data
        |> Array.map (fun x -> x.YE)
        |> Statistics.Median

    let x3Sig (data: Position []) =
        data
        |> Array.map (fun x -> x.XE * 1e3)
        |> Statistics.StandardDeviation
        |> fun x -> x * 3.0

    let y3Sig (data: Position []) =
        data
        |> Array.map (fun x -> x.YE * 1e3)
        |> Statistics.StandardDeviation
        |> fun x -> x * 3.0

    /// <summary>Update PASS or FAIL state of position array based on new threshold</summary>
    let rescore (data: Position []) (thresholdX: float) (thresholdY: float) (offsetX : float) (offsetY : float) =
        for x in data do
            if (Math.Abs(x.XE - offsetX) > thresholdX / 1e3
                || Math.Abs(x.YE - offsetY) > thresholdY / 1e3) then
                x.Aln <- " FAIL "
            else
                x.Aln <- " PASS "

    let normErrorRange (data: Position []) (offsetX : float) (offsetY : float) =
        data
        |> Array.map (fun x -> ((x.XE - offsetX) ** 2. + (x.YE - offsetY) ** 2.) ** 0.5)

    ///<returns>Contrived entropy value from position array</returns>
    let nextMagnitudeEntropy (data: Position [])  (offsetX : float) (offsetY : float) =
        data
        |> fun d -> normErrorRange d offsetX offsetY
        |> Statistics.Entropy
        |> fun x -> x ** 10.

    let applyFilter (filter: string []) (data: Position []) =
        data
        |> Array.filter (fun x ->
            let a =
                match filter.[0] with
                | "X" -> x.X
                | "Y" -> x.Y
                | "RR" -> float x.RR
                | "RC" -> float x.RC
                | "R" -> float x.R
                | "C" -> float x.C
                | "SR" -> float x.SR
                | "SC" -> float x.SC
                | "XE" -> x.XE
                | "YE" -> x.YE
                | "AE" -> x.AE
                | _ -> float x.Num

            let b = float filter.[2]

            match filter.[1] with
            | "<" -> a < b
            | ">" -> a > b
            | "<=" -> a <= b
            | ">=" -> a >= b
            | "==" -> a = b
            | _ -> a <> b)

    let filterData (filters: string [] []) (data: Position []) =
        let mutable output = data

        for filter in filters do
            output <- applyFilter filter output

        output

/// Summary metrics for placement error, for comparing tools against a baseline
module Placement =
    /// <summary>
    /// Placement error summary: best-fit rotation in µrad (counter-clockwise positive in stage
    /// coordinates) and the direction of the error spread's major axis in degrees. Values that
    /// can't be computed (too few positions) are NaN.
    /// </summary>
    type Summary =
        { Rotation: float
          MajorAxisAngle: float }

    /// <summary>
    /// Fits translation and rotation to the placement errors by least squares,
    /// and finds the direction of the error spread's major axis
    /// </summary>
    let summarize (data: Metro.Position []) : Summary =
        let n = data.Length

        if n < 2 then
            { Rotation = nan
              MajorAxisAngle = nan }
        else
            // Errors in µm, positions in mm
            let ex = data |> Array.map (fun p -> p.XE * 1e3)
            let ey = data |> Array.map (fun p -> p.YE * 1e3)
            let meanX = Array.average ex
            let meanY = Array.average ey
            let dx = ex |> Array.map (fun e -> e - meanX)
            let dy = ey |> Array.map (fun e -> e - meanY)

            // Positions relative to their centroid, so rotation doesn't mix with translation
            let cx = data |> Array.averageBy (fun p -> p.X)
            let cy = data |> Array.averageBy (fun p -> p.Y)
            let px = data |> Array.map (fun p -> p.X - cx)
            let py = data |> Array.map (fun p -> p.Y - cy)
            let spread = Array.fold2 (fun acc x y -> acc + x * x + y * y) 0.0 px py

            // Linearised rotation fit: d = theta * (-py, px), in µm/mm
            let theta =
                if spread > 1e-12 then
                    let mutable tNum = 0.0

                    for i in 0 .. n - 1 do
                        tNum <- tNum + dy.[i] * px.[i] - dx.[i] * py.[i]

                    tNum / spread
                else
                    nan

            // Major axis of the error spread, from the 2x2 covariance matrix
            let a = Statistics.Variance ex
            let c = Statistics.Variance ey
            let b = Statistics.Covariance(ex, ey)

            // No major axis when the spread is the same in every direction, or there is none
            let majorAxis =
                if abs (a - c) + abs b <= 1e-9 * (a + c) then
                    nan
                else
                    0.5 * Math.Atan2(2.0 * b, a - c) * 180.0 / Math.PI

            // µm/mm is 1e-3, so x1000 gives µrad
            { Rotation = theta * 1e3
              MajorAxisAngle = majorAxis }
