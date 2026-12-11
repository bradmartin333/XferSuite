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

    /// The 1st and 99th percentiles of the values, or 0, 0 when there are none
    let private binRange (values: float []) =
        if values.Length = 0 then
            0.0, 0.0
        else
            Statistics.Quantile(values, 0.01), Statistics.Quantile(values, 0.99)

    /// The bin of bins equal bins from lo to hi that a value is in, with values outside in the end bins
    let private binOf (lo: float) (hi: float) (bins: int) (x: float) =
        if hi <= lo then
            0
        else
            int (Math.Floor((x - lo) / (hi - lo) * float bins))
            |> max 0
            |> min (bins - 1)

    /// <summary>
    /// Shannon entropy of the counts, as a fraction of the most that the values can reach: n values
    /// fill at most n of the maxBins bins, so a group with few values isn't held to a lower ceiling.
    /// NaN with fewer than 2 values, which can't be spread.
    /// </summary>
    let private normalizedEntropy (maxBins: int) (bins: int []) =
        if bins.Length < 2 then
            nan
        else
            let n = float bins.Length

            let h =
                bins
                |> Array.countBy id
                |> Array.sumBy (fun (_, count) ->
                    let p = float count / n
                    -p * Math.Log p)

            h / Math.Log(float (min bins.Length maxBins))

    /// <summary>
    /// How spread out each group's values are, as the Shannon entropy of its histogram:
    /// 0 when every value is in one bin, up to 1 when they fill every bin evenly. Every
    /// group uses the same bins: equal widths from the 1st to the 99th percentile of all
    /// the values, so the groups can be compared, and one far outlier doesn't squash the
    /// rest into one bin. Values outside the range count in the end bins, and NaN values
    /// are left out. A group with fewer values than bins reaches 1 by filling as many bins
    /// as it has values, so small groups compare fairly with large ones. A group with fewer
    /// than 2 values is NaN.
    /// </summary>
    /// <param name="bins">The number of bins, at least 2</param>
    let sharedEntropy (bins: int) (groups: float [] []) =
        if bins < 2 then
            invalidArg "bins" "There must be at least 2 bins"

        let groups =
            groups
            |> Array.map (Array.filter (Double.IsNaN >> not))

        let lo, hi = binRange (Array.concat groups)

        groups
        |> Array.map (Array.map (binOf lo hi bins) >> normalizedEntropy bins)

    /// <summary>
    /// sharedEntropy for pairs of values, such as X and Y errors, with a grid of bins by bins
    /// cells. A pair with a NaN in it is left out.
    /// </summary>
    let sharedEntropy2D (bins: int) (groups: (float [] * float []) []) =
        if bins < 2 then
            invalidArg "bins" "There must be at least 2 bins"

        let groups =
            groups
            |> Array.map (fun (xs, ys) ->
                Array.zip xs ys
                |> Array.filter (fun (x, y) -> not (Double.IsNaN x || Double.IsNaN y)))

        let all = Array.concat groups
        let xLo, xHi = binRange (Array.map fst all)
        let yLo, yHi = binRange (Array.map snd all)

        groups
        |> Array.map (
            Array.map (fun (x, y) -> binOf xLo xHi bins x * bins + binOf yLo yHi bins y)
            >> normalizedEntropy (bins * bins)
        )

module Files =
    /// <summary>
    /// Lines of a text file, read without locking it, so a file that another program
    /// still has open for writing can be read
    /// </summary>
    let readLines (path: string) =
        seq {
            use stream =
                new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite ||| FileShare.Delete)

            use reader = new StreamReader(stream)
            let mutable line = reader.ReadLine()

            while not (isNull line) do
                yield line
                line <- reader.ReadLine()
        }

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

    /// Columns every file needs. Others, like Inline_Trial, are allowed but not read.
    let requiredColumns =
        [| "Image_Number"
           "X_Position"
           "Y_Position"
           "Stamp_R"
           "Stamp_C"
           "X_error"
           "Y_error"
           "Yield_Measure"
           "Alignment_Measure"
           "Angle_error" |]

    /// Columns that give a position's print. A single-format file has none of them,
    /// and every position in it is in print 1,1,1,1. A file needs all of them or none.
    let printColumns =
        [| "Target_RR"
           "Target_RC"
           "Target_R"
           "Target_C" |]

    /// Columns some files have, with how well each target and source image was found.
    /// Each is read when the header has it, and is NaN in a position when it doesn't.
    let qualityColumns =
        [| "Target_Score"
           "Target_Contrast"
           "Source_Score"
           "Source_Contrast" |]

    /// Where each field is in a row, read from the file's header
    type Layout =
        { Num: int
          X: int
          Y: int
          /// RR, RC, R and C, or None in a single-format file
          Print: (int * int * int * int) option
          SR: int
          SC: int
          XE: int
          YE: int
          Yld: int
          Aln: int
          AE: int
          /// Target score, target contrast, source score and source contrast, each None
          /// when the file doesn't have it
          Quality: int option []
          /// The number of columns a row needs to hold every required field
          Width: int }

    /// <returns>The quality columns a layout has, in the order of qualityColumns</returns>
    let presentQuality (layout: Layout) =
        Array.zip qualityColumns layout.Quality
        |> Array.choose (fun (name, i) -> i |> Option.map (fun _ -> name))

    /// <summary>Finds the columns in a header line, in any order and among any others</summary>
    /// <returns>The layout, or the names of the columns the header is missing</returns>
    let readHeader (header: string) : Result<Layout, string []> =
        // Names are trimmed, and the first of a repeated name is used
        let index =
            header.Split('\t')
            |> Array.mapi (fun i name -> name.Trim(), i)
            |> Array.rev
            |> Map.ofArray

        let absent names =
            names
            |> Array.filter (fun name -> not (index.ContainsKey name))

        let absentPrint = absent printColumns

        let missing =
            if absentPrint.Length = printColumns.Length then
                absent requiredColumns
            else
                Array.append (absent requiredColumns) absentPrint

        if missing.Length > 0 then
            Error missing
        else
            let at name = index.[name]

            let print =
                if absentPrint.Length = 0 then
                    Some(at "Target_RR", at "Target_RC", at "Target_R", at "Target_C")
                else
                    None

            let used =
                requiredColumns
                |> Array.append (if print.IsSome then printColumns else [||])
                |> Array.map at

            Ok
                { Num = at "Image_Number"
                  X = at "X_Position"
                  Y = at "Y_Position"
                  Print = print
                  SR = at "Stamp_R"
                  SC = at "Stamp_C"
                  XE = at "X_error"
                  YE = at "Y_error"
                  Yld = at "Yield_Measure"
                  Aln = at "Alignment_Measure"
                  AE = at "Angle_error"
                  Quality = qualityColumns |> Array.map index.TryFind
                  Width = Array.max used + 1 }

    /// <returns>
    /// 0 if the file has no data rows, 1 for a file with print columns,
    /// 2 for a single-format file and 3 if a column is missing
    /// </returns>
    let verify (path: string) =
        // Only the header and the first data line are needed
        let data = Files.readLines path |> Seq.truncate 2 |> Seq.toArray

        if data.Length < 2 then
            0 //Insufficient Data/Empty File
        else
            match readHeader data.[0] with
            | Ok layout when layout.Print.IsSome -> 1
            | Ok _ -> 2
            | Error _ -> 3 //Fail

    /// <returns>The columns the file's header is missing, or none if it has them all or is empty</returns>
    let missingColumns (path: string) =
        match Files.readLines path |> Seq.tryHead with
        | Some header ->
            match readHeader header with
            | Error missing -> missing
            | Ok _ -> [||]
        | None -> [||]

    type Position =
        { Num: int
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
          AE: float
          /// NaN in this and the other quality fields when the file doesn't have the column
          /// or the row's value can't be read
          TargetScore: float
          TargetContrast: float
          SourceScore: float
          SourceContrast: float }

    /// <summary>
    /// Reads an optional number. A missing column or a bad value only loses that value,
    /// not the row, so it's NaN instead of an error.
    /// </summary>
    let private optionalFloat (columns: string []) (index: int option) =
        match index with
        | Some i when i < columns.Length ->
            match Double.TryParse(columns.[i].Trim(), Globalization.NumberStyles.Float, Globalization.CultureInfo.InvariantCulture) with
            | true, value -> value
            | _ -> nan
        | _ -> nan

    let toPosition (layout: Layout) (csvData: string) =
        let columns = csvData.Split('\t')

        let RR, RC, R, C =
            match layout.Print with
            | Some (rr, rc, r, c) -> int columns.[rr], int columns.[rc], int columns.[r], int columns.[c]
            | None -> 1, 1, 1, 1

        let quality i = optionalFloat columns layout.Quality.[i]

        { Num = int columns.[layout.Num]
          X = float columns.[layout.X]
          Y = float columns.[layout.Y]
          RR = RR
          RC = RC
          R = R
          C = C
          SR = int columns.[layout.SR]
          SC = int columns.[layout.SC]
          XE = float columns.[layout.XE]
          YE = float columns.[layout.YE]
          // The files pad PASS, FAIL and NA with spaces
          Yld = columns.[layout.Yld].Trim()
          Aln = columns.[layout.Aln].Trim()
          AE = float columns.[layout.AE]
          TargetScore = quality 0
          TargetContrast = quality 1
          SourceScore = quality 2
          SourceContrast = quality 3 }

    /// <returns>
    /// The position in a data row, or None if the row is cut short or has a value
    /// that isn't a number. NaN is a number here, so rows with NaN are kept.
    /// </returns>
    let tryToPosition (layout: Layout) (csvData: string) =
        if csvData.Split('\t').Length < layout.Width then
            None
        else
            try
                Some(toPosition layout csvData)
            with
            | :? FormatException
            | :? OverflowException -> None

    /// Positions read from a file, the number of rows that couldn't be read, and the
    /// quality columns the file has
    type ReadResult =
        { Positions: Position []
          Skipped: int
          Quality: string [] }

    /// <summary>
    /// Reads every data row of a file. Rows that can't be read, like a last line that
    /// the printer is still writing, are skipped and counted instead of failing the read.
    /// </summary>
    let read (path: string) =
        let data = Files.readLines path |> Seq.toArray

        let rows =
            data
            |> Array.skip (min 1 data.Length)
            |> Array.filter (fun x -> x <> "")

        // Find the columns from this file's own header so earlier files can't affect parsing.
        // A file whose header is missing columns has no row that can be read.
        let parsed, quality =
            match (if data.Length > 0 then readHeader data.[0] else Error [||]) with
            | Ok layout -> rows |> Array.map (tryToPosition layout), presentQuality layout
            | Error _ -> rows |> Array.map (fun _ -> None), [||]

        { Positions = parsed |> Array.choose id
          Skipped = parsed |> Array.filter Option.isNone |> Array.length
          Quality = quality }

    let reader (path: string) = (read path).Positions

    let data (path: string) = reader path

    let missingData (data: Position []) =
        data
        |> Array.partition (fun x -> x.Yld = "FAIL" && x.Aln = "NA")

    let failData (data: Position []) =
        data
        |> Array.partition (fun x -> x.Yld = "PASS" && x.Aln = "FAIL")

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

    /// <returns>A position's value in one of qualityColumns</returns>
    let quality (column: string) (p: Position) =
        match column with
        | "Target_Score" -> p.TargetScore
        | "Target_Contrast" -> p.TargetContrast
        | "Source_Score" -> p.SourceScore
        | "Source_Contrast" -> p.SourceContrast
        | _ -> invalidArg "column" (sprintf "%s is not a quality column" column)

    /// <returns>The positions that have a value in a quality column, and those values</returns>
    let withQuality (column: string) (data: Position []) =
        let kept =
            data
            |> Array.filter (fun p -> not (Double.IsNaN(quality column p)))

        kept, kept |> Array.map (quality column)

    let xPos (data: Position []) = data |> Array.map (fun x -> x.X)

    let yPos (data: Position []) = data |> Array.map (fun x -> x.Y)

    let xError (data: Position []) = data |> Array.map (fun x -> x.XE * 1e3)

    let yError (data: Position []) = data |> Array.map (fun x -> x.YE * 1e3)

    /// <returns>The median of the values that aren't NaN, or 0 if there are none</returns>
    let private medianIgnoringNaN (values: float []) =
        let kept = values |> Array.filter (Double.IsNaN >> not)
        if kept.Length = 0 then 0.0 else Statistics.Median kept

    let xErrorMedian (data: Position []) =
        data
        |> Array.map (fun x -> x.XE)
        |> medianIgnoringNaN

    let yErrorMedian (data: Position []) =
        data
        |> Array.map (fun x -> x.YE)
        |> medianIgnoringNaN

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
                x.Aln <- "FAIL"
            else
                x.Aln <- "PASS"

    /// <returns>
    /// The positions whose error is within the thresholds (µm) around the offset (mm),
    /// like rescore's PASS, without changing the positions
    /// </returns>
    let within (thresholdX: float) (thresholdY: float) (offsetX: float) (offsetY: float) (data: Position []) =
        data
        |> Array.filter (fun x ->
            Math.Abs(x.XE - offsetX) <= thresholdX / 1e3
            && Math.Abs(x.YE - offsetY) <= thresholdY / 1e3)

    let normErrorRange (data: Position []) (offsetX : float) (offsetY : float) =
        data
        |> Array.map (fun x -> ((x.XE - offsetX) ** 2. + (x.YE - offsetY) ** 2.) ** 0.5)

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
                // NaN, when the file has no value, fails every comparison but !=
                | "TScore" -> x.TargetScore
                | "TContrast" -> x.TargetContrast
                | "SScore" -> x.SourceScore
                | "SContrast" -> x.SourceContrast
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
    /// A print's best-fit transform of its placement errors: error = shift + scale * p + rotation * (-py, px),
    /// where p is a position relative to the center of the fitted positions. The center and shift are in mm,
    /// like the positions and errors, and scale and rotation are ratios (mm of error per mm of position).
    /// Count is the number of positions fitted.
    /// </summary>
    type Fit =
        { Count: int
          CenterX: float
          CenterY: float
          ShiftX: float
          ShiftY: float
          Scale: float
          Rotation: float }

    /// <summary>A fit of only a shift, such as the median error, for a print with no positions to fit</summary>
    let translation (shiftX: float) (shiftY: float) : Fit =
        { Count = 0
          CenterX = 0.0
          CenterY = 0.0
          ShiftX = shiftX
          ShiftY = shiftY
          Scale = 0.0
          Rotation = 0.0 }

    /// <summary>
    /// Placement error summary: best-fit rotation in µrad (counter-clockwise positive in stage
    /// coordinates), best-fit scale in ppm, the direction of the error spread's major axis in
    /// degrees, and the 3σ of the X and Y errors left after removing the fit, in µm. Values that
    /// can't be computed (too few positions) are NaN. Fit is the fitted transform itself.
    /// </summary>
    type Summary =
        { Rotation: float
          Scale: float
          MajorAxisAngle: float
          ResidualX3Sigma: float
          ResidualY3Sigma: float
          Fit: Fit }

    /// <summary>
    /// Fits translation, rotation and isotropic scale to the placement errors by least squares.
    /// With fewer than two positions, or every position at one point, only the translation is fitted.
    /// </summary>
    let fit (data: Metro.Position []) : Fit =
        let n = data.Length

        if n = 0 then
            translation 0.0 0.0
        else
            let meanX = data |> Array.averageBy (fun p -> p.XE)
            let meanY = data |> Array.averageBy (fun p -> p.YE)

            // Positions relative to their centroid, so rotation and scale don't mix with translation
            let cx = data |> Array.averageBy (fun p -> p.X)
            let cy = data |> Array.averageBy (fun p -> p.Y)
            let mutable spread = 0.0
            let mutable sNum = 0.0
            let mutable tNum = 0.0

            for p in data do
                let px, py = p.X - cx, p.Y - cy
                let dx, dy = p.XE - meanX, p.YE - meanY
                spread <- spread + px * px + py * py
                sNum <- sNum + dx * px + dy * py
                tNum <- tNum + dy * px - dx * py

            // Linearised similarity fit. The scale and rotation terms are independent of each other.
            let s, theta = if spread > 1e-12 then sNum / spread, tNum / spread else 0.0, 0.0

            { Count = n
              CenterX = cx
              CenterY = cy
              ShiftX = meanX
              ShiftY = meanY
              Scale = s
              Rotation = theta }

    /// <summary>The positions with the fitted transform subtracted from their errors</summary>
    let removeFit (f: Fit) (data: Metro.Position []) : Metro.Position [] =
        data
        |> Array.map (fun p ->
            let px, py = p.X - f.CenterX, p.Y - f.CenterY

            { p with
                XE = p.XE - (f.ShiftX + f.Scale * px - f.Rotation * py)
                YE = p.YE - (f.ShiftY + f.Scale * py + f.Rotation * px) })

    let private threeSigma (values: float []) =
        if values.Length < 2 then nan else 3.0 * Statistics.StandardDeviation values

    /// <summary>
    /// Fits translation, rotation and scale to the placement errors by least squares, finds the
    /// direction of the error spread's major axis, and the spread of the errors the fit leaves
    /// </summary>
    let summarize (data: Metro.Position []) : Summary =
        let n = data.Length
        let f = fit data

        if n < 2 then
            { Rotation = nan
              Scale = nan
              MajorAxisAngle = nan
              ResidualX3Sigma = nan
              ResidualY3Sigma = nan
              Fit = f }
        else
            // Errors in µm
            let ex = data |> Array.map (fun p -> p.XE * 1e3)
            let ey = data |> Array.map (fun p -> p.YE * 1e3)

            // No rotation or scale when every position is at one point
            let spread = data |> Array.sumBy (fun p -> (p.X - f.CenterX) ** 2.0 + (p.Y - f.CenterY) ** 2.0)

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

            let residuals = removeFit f data

            // Ratios x1e6 give µrad and ppm
            { Rotation = if spread > 1e-12 then f.Rotation * 1e6 else nan
              Scale = if spread > 1e-12 then f.Scale * 1e6 else nan
              MajorAxisAngle = majorAxis
              ResidualX3Sigma = residuals |> Array.map (fun p -> p.XE * 1e3) |> threeSigma
              ResidualY3Sigma = residuals |> Array.map (fun p -> p.YE * 1e3) |> threeSigma
              Fit = f }

    /// <summary>
    /// Removes one print's fitted transform, for the print plots. The transform is fitted to the
    /// positions within the thresholds (µm) of the print's own median error, so a print's
    /// systematic shift can't keep its positions out of the fit, and positions far from the rest
    /// can't skew it. With nothing to fit, the median error is removed instead.
    /// </summary>
    /// <returns>
    /// The summary of the fitted positions, with its fit the transform that was removed and its
    /// residual 3σ taken from the returned positions, and the positions whose error left by the
    /// transform is within the thresholds of zero
    /// </returns>
    let removePrintFit (thresholdX: float) (thresholdY: float) (data: Metro.Position []) : Summary * Metro.Position [] =
        let medianX = Metro.xErrorMedian data
        let medianY = Metro.yErrorMedian data
        let s = Metro.within thresholdX thresholdY medianX medianY data |> summarize
        let f = if s.Fit.Count = 0 then translation medianX medianY else s.Fit

        let passing =
            removeFit f data
            |> Metro.within thresholdX thresholdY 0.0 0.0

        { s with
            Fit = f
            ResidualX3Sigma = passing |> Array.map (fun p -> p.XE * 1e3) |> threeSigma
            ResidualY3Sigma = passing |> Array.map (fun p -> p.YE * 1e3) |> threeSigma },
        passing

/// Simulates a print cycle: where the stage goes to pick, print and clean for each
/// transfer of a transfer map, from an XferPrint recipe (.xrec) and tool config
module PrintSim =
    open System.Globalization
    open System.Xml.Linq

    /// A stage position or offset in mm
    type Vec = { X: float; Y: float }

    let vec x y : Vec = { X = x; Y = y }

    /// A count of columns (X) and rows (Y)
    type Grid = { Cols: int; Rows: int }

    /// Rotates an offset counter-clockwise by an angle in degrees
    let rotate (degrees: float) (v: Vec) =
        let r = degrees * Math.PI / 180.0
        vec (v.X * cos r - v.Y * sin r) (v.X * sin r + v.Y * cos r)

    type Source =
        { R1C1: Vec
          Alpha: float
          Regions: Grid
          RegionPitch: Vec
          Clusters: Grid
          ClusterPitch: Vec
          ChipletPitch: Vec }

    type Target =
        { R1C1: Vec
          Alpha: float
          Clusters: Grid
          ClusterPitch: Vec
          Prints: Grid
          PrintPitch: Vec }

    type Stamp = { Posts: Grid; PostPitch: Vec }

    type Clean =
        { Origin: Vec
          /// The tape is laid out by the Clean section's cluster and chiplet pitches
          /// instead of by the stamp size and the source chiplet pitch
          Custom: bool
          ClusterPitch: Vec
          ChipletPitch: Vec
          /// Prints per clean site when the map doesn't give clean sites
          Frequency: int
          /// The recipe cleans before its first print, so auto cleaning starts one site later
          StartWithClean: bool }

    type Recipe =
        { Name: string
          AutoClean: bool
          Source: Source
          Target: Target
          Stamp: Stamp
          Clean: Clean }

    /// The parts of XferPrintConfig.xml the simulation draws
    type Tool =
        { Name: string
          SourceWafer: Vec
          TargetWafer: Vec
          SourceDiameter: float
          TargetDiameter: float
          StageRange: Vec
          /// Corner of the cleaning tape zone with the largest X and Y
          TapeOrigin: Vec
          TapeSize: Vec }

    type Pick =
        { RegionRow: int
          RegionCol: int
          Row: int
          Col: int
          Index: int }

    type Place =
        { RegionRow: int
          RegionCol: int
          Row: int
          Col: int
          /// Stamp post that prints, for repair maps; 1, 1 otherwise
          StampRow: int
          StampCol: int }

    type CleanSite = { Row: int; Col: int; Index: int }

    type Transfer =
        { Id: int
          Pick: Pick
          Place: Place
          Clean: CleanSite option }

    type TransferMap =
        { Transfers: Transfer []
          /// Times the transfers are run in a row
          LoopCount: int }

    let private invariant = CultureInfo.InvariantCulture

    let private parseFloat (what: string) (s: string) =
        match Double.TryParse(s.Trim(), NumberStyles.Float, invariant) with
        | true, v -> v
        | _ -> failwithf "%s is not a number: \"%s\"" what s

    let private parseInt (what: string) (s: string) =
        match Int32.TryParse(s.Trim(), NumberStyles.Integer, invariant) with
        | true, v -> v
        | _ -> failwithf "%s is not a whole number: \"%s\"" what s

    let private element (parent: XElement) (name: string) =
        match parent.Element(XName.Get name) with
        | null -> failwithf "%s is missing %s" parent.Name.LocalName name
        | e -> e

    let private optionalElement (parent: XElement) (name: string) =
        match parent with
        | null -> None
        | p ->
            match p.Element(XName.Get name) with
            | null -> None
            | e -> Some e.Value

    let private num (parent: XElement) name =
        parseFloat name (element parent name).Value

    let private numOr fallback (parent: XElement) name =
        optionalElement parent name
        |> Option.map (parseFloat name)
        |> Option.defaultValue fallback

    let private count (parent: XElement) name = int (Math.Round(num parent name))

    let private vecOf parent xName yName = vec (num parent xName) (num parent yName)

    let private gridOf parent xName yName =
        { Cols = count parent xName
          Rows = count parent yName }

    let private flag (parent: XElement) name =
        match optionalElement parent name with
        | Some v ->
            match v.Trim().ToLowerInvariant() with
            | "1"
            | "true" -> true
            | _ -> false
        | None -> false

    let private root (doc: XDocument) (name: string) (what: string) =
        if isNull doc.Root || doc.Root.Name.LocalName <> name then
            failwithf "Not %s" what

        doc.Root

    /// Reads a recipe from the XML of an .xrec file
    let parseRecipe (doc: XDocument) : Recipe =
        let r = root doc "ProcessParameters" "an XferPrint recipe"
        let recipe = element r "Recipe"
        let source = element r "Source"
        let target = element r "Target"
        let stamp = element r "Stamp"
        // Older recipes may not have a Clean section
        let clean = r.Element(XName.Get "Clean")

        let sourceData: Source =
            { R1C1 = vecOf source "SourceR1C1XPosGlobal" "SourceR1C1YPosGlobal"
              Alpha = numOr 0.0 source "SourceAlpha"
              Regions = gridOf source "SourceXRegions" "SourceYRegions"
              RegionPitch = vecOf source "SourceXRegionsPitch" "SourceYRegionsPitch"
              Clusters = gridOf source "SourceXClusters" "SourceYClusters"
              ClusterPitch = vecOf source "SourceXClusterPitch" "SourceYClusterPitch"
              ChipletPitch = vecOf source "SourceXChipletPitch" "SourceYChipletPitch" }

        let cleanVec xName yName (fallback: Vec) =
            vec (numOr fallback.X clean xName) (numOr fallback.Y clean yName)

        { Name = (element recipe "Name").Value
          AutoClean = flag recipe "RecipeAutoCleanEnable"
          Source = sourceData
          Target =
            { R1C1 = vecOf target "TargetR1C1XPosGlobal" "TargetR1C1YPosGlobal"
              Alpha = numOr 0.0 target "TargetAlpha"
              Clusters = gridOf target "TargetXClusters" "TargetYClusters"
              ClusterPitch = vecOf target "TargetXClusterPitch" "TargetYClusterPitch"
              Prints = gridOf target "TargetXPrints" "TargetYPrints"
              PrintPitch = vecOf target "TargetXPrintPitch" "TargetYPrintPitch" }
          Stamp =
            { Posts = gridOf stamp "StampXPosts" "StampYPosts"
              PostPitch = vecOf stamp "StampXPostPitch" "StampYPostPitch" }
          Clean =
            { Origin = cleanVec "CleanXOrigin" "CleanYOrigin" (vec 0.0 0.0)
              Custom = flag clean "CustomClean"
              ClusterPitch = cleanVec "CleanXClusterPitch" "CleanYClusterPitch" (vec 0.0 0.0)
              ChipletPitch = cleanVec "CleanXChipletPitch" "CleanYChipletPitch" sourceData.ChipletPitch
              Frequency = max 1 (int (numOr 1.0 clean "AutoCleanFreq"))
              StartWithClean = flag clean "StartRecipeClean" } }

    let loadRecipe (path: string) = parseRecipe (XDocument.Load path)

    /// Reads the tool layout from the XML of XferPrintConfig.xml
    let parseTool (doc: XDocument) : Tool =
        let c = root doc "config" "an XferPrint config file"
        // Some configs don't give each wafer's size, only the chuck leveling wafer's
        let waferSize = numOr 150.0 c "ChuckLevelWaferDiameter"

        { Name = optionalElement c "Printer" |> Option.defaultValue ""
          SourceWafer = vecOf c "SourceWaferOriginX" "SourceWaferOriginY"
          TargetWafer = vecOf c "TargetWaferOriginX" "TargetWaferOriginY"
          SourceDiameter = numOr waferSize c "SourceWaferSize"
          TargetDiameter = numOr waferSize c "TargetWaferSize"
          StageRange = vecOf c "MaxStageRangeX" "MaxStageRangeY"
          TapeOrigin = vecOf c "CleanTapeOriginX" "CleanTapeOriginY"
          TapeSize = vecOf c "CleanTapeZoneLength" "CleanTapeZoneWidth" }

    let loadTool (path: string) = parseTool (XDocument.Load path)

    let private attr (e: XElement) (name: string) =
        match e.Attribute(XName.Get name) with
        | null -> failwithf "%s is missing %s" e.Name.LocalName name
        | a -> parseInt name a.Value

    let private attrOr fallback (e: XElement) (name: string) =
        match e.Attribute(XName.Get name) with
        | null -> fallback
        | a -> parseInt name a.Value

    /// Reads a transfer map from the XML of an .xmap file
    let parseMapXml (doc: XDocument) : TransferMap =
        let m = root doc "TransferMap" "a transfer map"

        let transfers =
            (element m "Transfers").Elements(XName.Get "Transfer")
            |> Seq.mapi (fun i t ->
                let pick = element t "Pick"
                let print = element t "Print"

                { Id = attrOr (i + 1) t "UniqueID"
                  Pick =
                    { RegionRow = attr pick "RegionRow"
                      RegionCol = attr pick "RegionColumn"
                      Row = attr pick "Row"
                      Col = attr pick "Column"
                      Index = attr pick "Index" }
                  Place =
                    { RegionRow = attr print "RegionRow"
                      RegionCol = attr print "RegionColumn"
                      Row = attr print "Row"
                      Col = attr print "Column"
                      StampRow = attrOr 1 print "StampRow"
                      StampCol = attrOr 1 print "StampColumn" }
                  Clean =
                    match t.Element(XName.Get "Clean") with
                    | null -> None
                    | c ->
                        Some
                            { Row = attr c "Row"
                              Col = attr c "Column"
                              Index = attr c "Index" } })
            |> Seq.toArray

        { Transfers = transfers
          LoopCount =
            optionalElement m "LoopCount"
            |> Option.map (parseInt "LoopCount" >> max 1)
            |> Option.defaultValue 1 }

    /// The header names each value of a CSV transfer map can have: current, then legacy
    let private csvColumns =
        [ "id", [ "UniqueID" ]
          "srr", [ "Pick.RegionRow"; "srr" ]
          "src", [ "Pick.RegionColumn"; "src" ]
          "sr", [ "Pick.Row"; "sr" ]
          "sc", [ "Pick.Column"; "sc" ]
          "si", [ "Pick.Index"; "si" ]
          "trr", [ "Place.RegionRow"; "Print.RegionRow"; "trr" ]
          "trc", [ "Place.RegionColumn"; "Print.RegionColumn"; "trc" ]
          "tr", [ "Place.Row"; "Print.Row"; "tr" ]
          "tc", [ "Place.Column"; "Print.Column"; "tc" ]
          "str", [ "Stamp.Row" ]
          "stc", [ "Stamp.Column" ]
          "cr", [ "Clean.Row"; "cr" ]
          "cc", [ "Clean.Column"; "cc" ]
          "ci", [ "Clean.Index"; "ci" ] ]

    /// Reads a transfer map from the lines of a CSV cycle file (.csv or .txt)
    let parseMapCsv (lines: string []) : TransferMap =
        let rows =
            lines
            |> Array.mapi (fun i l -> i + 1, l)
            |> Array.filter (fun (_, l) -> l.Trim() <> "")

        if rows.Length = 0 then
            failwith "The cycle file is empty"

        let header =
            (snd rows.[0]).Split(',')
            |> Array.map (fun h -> h.Trim())

        let columnOf key =
            let names = csvColumns |> List.find (fst >> (=) key) |> snd

            header
            |> Array.tryFindIndex (fun h ->
                names
                |> List.exists (fun n -> String.Equals(h, n, StringComparison.OrdinalIgnoreCase)))

        let cols =
            csvColumns
            |> List.map (fun (key, _) -> key, columnOf key)
            |> Map.ofList

        let required =
            [ "srr"; "src"; "sr"; "sc"; "si"; "trr"; "trc"; "tr"; "tc" ]

        if required |> List.exists (fun k -> cols.[k].IsNone) then
            failwith "Not a transfer map: the header needs pick and place columns"

        let hasClean =
            [ "cr"; "cc"; "ci" ]
            |> List.forall (fun k -> cols.[k].IsSome)

        let transfers =
            rows
            |> Array.skip 1
            |> Array.mapi (fun i (lineNum, line) ->
                let values = line.Split(',')

                let get key =
                    match cols.[key] with
                    | Some c when c < values.Length && values.[c].Trim() <> "" ->
                        Some(parseInt (sprintf "Line %d, %s" lineNum header.[c]) values.[c])
                    | _ -> None

                let req key =
                    match get key with
                    | Some v -> v
                    | None -> failwithf "Line %d is missing %s" lineNum header.[cols.[key].Value]

                { Id = get "id" |> Option.defaultValue (i + 1)
                  Pick =
                    { RegionRow = req "srr"
                      RegionCol = req "src"
                      Row = req "sr"
                      Col = req "sc"
                      Index = req "si" }
                  Place =
                    { RegionRow = req "trr"
                      RegionCol = req "trc"
                      Row = req "tr"
                      Col = req "tc"
                      StampRow = get "str" |> Option.defaultValue 1
                      StampCol = get "stc" |> Option.defaultValue 1 }
                  Clean =
                    if hasClean then
                        Some
                            { Row = req "cr"
                              Col = req "cc"
                              Index = req "ci" }
                    else
                        None })

        { Transfers = transfers; LoopCount = 1 }

    /// Reads a transfer map the way XferPrint does: .csv and .txt files are cycle files,
    /// anything else is XML
    let loadMap (path: string) =
        match IO.Path.GetExtension(path).ToLowerInvariant() with
        | ".csv"
        | ".txt" -> parseMapCsv (File.ReadAllLines path)
        | _ -> parseMapXml (XDocument.Load path)

    /// Width and height of the stamp's posts
    let stampSize (r: Recipe) =
        vec (float r.Stamp.Posts.Cols * r.Stamp.PostPitch.X) (float r.Stamp.Posts.Rows * r.Stamp.PostPitch.Y)

    /// Chiplets under one stamp post pitch, which a pick or clean index steps through
    let indexGrid (postPitch: Vec) (chipletPitch: Vec) =
        let fit post chiplet =
            if chiplet > 0.0 then
                max 1 (int (Math.Round(post / chiplet)))
            else
                1

        { Cols = fit postPitch.X chipletPitch.X
          Rows = fit postPitch.Y chipletPitch.Y }

    /// Offset of a 1-based index, filled along X first
    let indexOffset (g: Grid) (chipletPitch: Vec) (index: int) =
        let i = max 0 (index - 1)
        vec (float (i % g.Cols) * chipletPitch.X) (float (i / g.Cols) * chipletPitch.Y)

    /// The stage moves the opposite way to the features, so each offset from R1C1 is subtracted
    let private toStage (r1c1: Vec) (alpha: float) (offset: Vec) =
        let o = rotate alpha offset
        vec (r1c1.X - o.X) (r1c1.Y - o.Y)

    let private cellOffset (pitch: Vec) row col =
        vec (float (col - 1) * pitch.X) (float (row - 1) * pitch.Y)

    let private add (a: Vec) (b: Vec) = vec (a.X + b.X) (a.Y + b.Y)

    /// Stage position of a pick
    let pickPosition (r: Recipe) (p: Pick) =
        let s = r.Source

        add (cellOffset s.RegionPitch p.RegionRow p.RegionCol) (cellOffset s.ClusterPitch p.Row p.Col)
        |> add (indexOffset (indexGrid r.Stamp.PostPitch s.ChipletPitch) s.ChipletPitch p.Index)
        |> toStage s.R1C1 s.Alpha

    /// Stage position of a print
    let printPosition (r: Recipe) (p: Place) =
        let t = r.Target

        add (cellOffset t.ClusterPitch p.RegionRow p.RegionCol) (cellOffset t.PrintPitch p.Row p.Col)
        |> add (cellOffset r.Stamp.PostPitch p.StampRow p.StampCol)
        |> toStage t.R1C1 t.Alpha

    /// Size of one clean site, and the pitch its index steps by
    let cleanCell (r: Recipe) =
        if r.Clean.Custom then
            r.Clean.ClusterPitch, r.Clean.ChipletPitch
        else
            stampSize r, r.Source.ChipletPitch

    /// Stage position of a clean
    let cleanPosition (r: Recipe) (c: CleanSite) =
        let cell, chipletPitch = cleanCell r

        add (cellOffset cell c.Row c.Col) (indexOffset (indexGrid r.Stamp.PostPitch chipletPitch) chipletPitch c.Index)
        |> toStage r.Clean.Origin r.Source.Alpha

    /// Clean sites that fit on the tape past the recipe's clean origin, and cleans per site
    type TapeLayout = { Sites: Grid; Indices: int }

    /// Lays clean sites out on the part of the tape zone past the recipe's clean origin,
    /// or explains why none fit
    let tapeLayout (r: Recipe) (tool: Tool) : Result<TapeLayout, string> =
        let cell, chipletPitch = cleanCell r

        let room =
            vec
                (tool.TapeSize.X - abs (tool.TapeOrigin.X - r.Clean.Origin.X))
                (tool.TapeSize.Y - abs (tool.TapeOrigin.Y - r.Clean.Origin.Y))

        let fit (space: float) (size: float) = int (Math.Floor(space / size + 1e-9))

        if cell.X <= 0.0 || cell.Y <= 0.0 then
            Error "The recipe's clean site size is zero"
        elif fit room.X cell.X < 1 then
            Error "The stamp is longer than the cleaning tape zone past the recipe's CleanXOrigin"
        elif fit room.Y cell.Y < 1 then
            Error "The stamp is wider than the cleaning tape zone past the recipe's CleanYOrigin"
        else
            let g = indexGrid r.Stamp.PostPitch chipletPitch

            Ok
                { Sites =
                    { Cols = fit room.X cell.X
                      Rows = fit room.Y cell.Y }
                  Indices = g.Cols * g.Rows }

    /// Cleans the tape holds before it has to be indexed
    let tapeCapacity (layout: TapeLayout) =
        max 1 (layout.Sites.Rows * layout.Sites.Cols * layout.Indices)

    /// The clean site for the n-th auto clean (0-based): through the indices of a site,
    /// then down the rows, then across the columns. Starts over when the tape is used up.
    let autoCleanSite (layout: TapeLayout) (n: int) : CleanSite =
        let perSite = max 1 layout.Indices
        let rows = max 1 layout.Sites.Rows
        let site = (n / perSite) % (max 1 (rows * layout.Sites.Cols))

        { Row = site % rows + 1
          Col = site / rows + 1
          Index = n % perSite + 1 }

    /// One print of the simulated cycle
    type Step =
        { Number: int
          Transfer: Transfer
          Pick: Vec
          Print: Vec
          Clean: (CleanSite * Vec) option
          /// The tape is indexed to fresh tape before this step's clean
          TapeIndexed: bool
          Warnings: string list }

    let private outside (what: string) (value: int) (limit: int) =
        if value < 1 || value > limit then
            Some(sprintf "%s %d is outside 1 to %d" what value limit)
        else
            None

    let private outOfStage (tool: Tool option) (what: string) (p: Vec) =
        match tool with
        | Some t when p.X < 0.0 || p.Y < 0.0 || p.X > t.StageRange.X || p.Y > t.StageRange.Y ->
            Some(sprintf "%s position %.3f, %.3f is outside the stage range" what p.X p.Y)
        | _ -> None

    /// Warnings for map coordinates that the recipe doesn't have
    let transferWarnings (r: Recipe) (t: Transfer) =
        let g = indexGrid r.Stamp.PostPitch r.Source.ChipletPitch

        [ outside "Pick region row" t.Pick.RegionRow r.Source.Regions.Rows
          outside "Pick region column" t.Pick.RegionCol r.Source.Regions.Cols
          outside "Pick row" t.Pick.Row r.Source.Clusters.Rows
          outside "Pick column" t.Pick.Col r.Source.Clusters.Cols
          outside "Pick index" t.Pick.Index (g.Cols * g.Rows)
          outside "Print region row" t.Place.RegionRow r.Target.Clusters.Rows
          outside "Print region column" t.Place.RegionCol r.Target.Clusters.Cols
          outside "Print row" t.Place.Row r.Target.Prints.Rows
          outside "Print column" t.Place.Col r.Target.Prints.Cols ]
        |> List.choose id

    /// Every print of a map in run order, loops included. Returns the steps and any
    /// warnings about the whole run.
    let simulate (r: Recipe) (tool: Tool option) (map: TransferMap) : Step [] * string list =
        let n = map.Transfers.Length

        let transfers =
            Array.init (n * max 1 map.LoopCount) (fun i -> map.Transfers.[i % n])

        let needsAuto =
            r.AutoClean
            && transfers |> Array.exists (fun t -> t.Clean.IsNone)

        let layout, runWarnings =
            match needsAuto, tool with
            | false, _ -> None, []
            | true, None -> None, [ "Open the tool's config file to place auto cleans" ]
            | true, Some t ->
                match tapeLayout r t with
                | Ok l -> Some l, []
                | Error e -> None, [ e ]

        let first = if r.Clean.StartWithClean then 1 else 0

        let steps =
            transfers
            |> Array.mapi (fun i t ->
                let site, indexed =
                    match t.Clean, layout with
                    | Some c, _ -> Some c, false
                    | None, Some l ->
                        let cleanNum = i / r.Clean.Frequency + first
                        let newSite = i % r.Clean.Frequency = 0

                        Some(autoCleanSite l cleanNum),
                        newSite
                        && cleanNum > 0
                        && cleanNum % tapeCapacity l = 0
                    | None, None -> None, false

                let pick = pickPosition r t.Pick
                let print = printPosition r t.Place
                let clean = site |> Option.map (fun c -> c, cleanPosition r c)

                { Number = i + 1
                  Transfer = t
                  Pick = pick
                  Print = print
                  Clean = clean
                  TapeIndexed = indexed
                  Warnings =
                    transferWarnings r t
                    @ ([ outOfStage tool "Pick" pick
                         outOfStage tool "Print" print
                         clean |> Option.bind (snd >> outOfStage tool "Clean") ]
                       |> List.choose id) })

        steps, runWarnings

module Zed =
    type Axes =
        | None = 0
        | X = 1
        | Y = 2
        | Z = 3
        | H = 4
        | I = 5
        | ZH = 6

    let verify (path: string) =
        let data = File.ReadAllLines path

        if data.Length < 2 then
            0 //Insufficient Data/Empty File
        else
            let firstLineCols = data.[0].Split('\t')

            if firstLineCols.Length < 2 then
                3 // Not enough cols
            else if firstLineCols.[1] = "NEWSCAN" then
                1
            else
                3

    type Position =
        { Time: System.DateTime
          X: float
          Y: float
          Z: float
          H: float
          I: float }

    let toPosition (csvData: string) =
        let columns = csvData.Split('\t')
        let Time = System.DateTime.Parse(columns.[0])
        let X = float columns.[1]
        let Y = float columns.[2]
        let mutable H = float columns.[3] * 1e3
        if columns.[3] = "NaN" then H <- 0.0
        let mutable Z = 0.0
        let mutable I = 0.0

        if columns.Length > 4 then
            Z <- -1.0 * float columns.[4]

        if columns.Length > 5 then
            I <- float columns.[5]

        { Time = Time
          X = X
          Y = Y
          Z = Z
          H = H
          I = I }

    let getAxisMinMax (data: double []) = (data.Minimum(), data.Maximum())

    let getAxis (data: Position []) (axis: int) (flip: bool) =
        let orientation =
            match flip with
            | true -> -1.0
            | false -> 1.0

        match axis with
        | 1 -> data |> Array.map (fun x -> x.X * orientation)
        | 2 -> data |> Array.map (fun x -> x.Y * orientation)
        | 3 -> data |> Array.map (fun x -> x.Z * orientation)
        | 4 -> data |> Array.map (fun x -> x.H * orientation)
        | 5 -> data |> Array.map (fun x -> x.I * orientation)
        | 6 ->
            data
            |> Array.map (fun x -> (x.Z + (x.H / 1e3)) * orientation)
        | _ -> [| 0.0 |]

    let getAxisSingle (p: Position) (axis: int) (flip: bool) =
        let orientation =
            match flip with
            | true -> -1.0
            | false -> 1.0

        match axis with
        | 1 -> p.X * orientation
        | 2 -> p.Y * orientation
        | 3 -> p.Z * orientation
        | 4 -> p.H * orientation
        | 5 -> p.I * orientation
        | 6 -> p.Z + ((p.H / 1e3)) * orientation
        | _ -> 0.0

    let filterData (data: Position []) (axis: int) (min: float) (max: float) =
        if axis > 0 && (min <> 0.0 || max <> 0.0) then
            match axis with
            | 1 ->
                data
                |> Array.filter (fun x -> x.X >= min && max >= x.X)
            | 2 ->
                data
                |> Array.filter (fun x -> x.Y >= min && max >= x.Y)
            | 3 ->
                data
                |> Array.filter (fun x -> x.Z >= min && max >= x.Z)
            | 5 ->
                data
                |> Array.filter (fun x -> x.I >= min && max >= x.I)
            | _ -> data
        else
            data

    let scatterPolynomial (xData: double []) (yData: double []) =
        MathNet.Numerics.Fit.Polynomial(xData, yData, 3)

    let rSquared (model: double []) (observed: double []) =
        System.Math.Round(MathNet.Numerics.GoodnessOfFit.RSquared(model, observed), 3)

    let linearFit (xData: double []) (yData: double []) =
        MathNet.Numerics.Fit.Line(xData, yData)

    // Everything below here pertains to creating a best fit plane
    // from a point cloud
    // This work is largely based on Emil Ernerfeldt's blog post here:
    // http://www.ilikebigbits.com/2017_09_25_plane_from_points_2.html

    type Vec2 = { X: float; Y: float }

    let toVec2 (x: float) (y: float) = { X = x; Y = y }

    type Vec3 = { X: float; Y: float; Z: float }

    let posToVec3 (p: Position) = { X = p.X; Y = p.Y; Z = p.H }

    let nVec3 (a: float) = { X = a; Y = a; Z = a }

    let zeroVec3 = { X = 0.; Y = 0.; Z = 0. }

    let oneVec3 = { X = 1.; Y = 1.; Z = 1. }

    let xVec3 = { X = 1.; Y = 0.; Z = 0. }

    let yVec3 = { X = 0.; Y = 1.; Z = 0. }

    let dotVec3 (a: Vec3) (b: Vec3) = a.X * b.X + a.Y * b.Y + a.Z * b.Z

    let dotOneVec3 (v: Vec3) = v.X * 1. + v.Y * 1. + v.Z * 1.

    let addVec3 (a: Vec3) (b: Vec3) =
        { X = a.X + b.X
          Y = a.Y + b.Y
          Z = a.Z + b.Z }

    let subtractVec3 (a: Vec3) (b: Vec3) =
        { X = a.X - b.X
          Y = a.Y - b.Y
          Z = a.Z - b.Z }

    let divideVec3 (a: Vec3) (b: Vec3) =
        { X = a.X / b.X
          Y = a.Y / b.Y
          Z = a.Z / b.Z }

    let multiplyVec3 (a: Vec3) (b: Vec3) =
        { X = a.X * b.X
          Y = a.Y * b.Y
          Z = a.Z * b.Z }

    let normalizeVec3 (v: Vec3) =
        divideVec3 v (nVec3 (Math.Sqrt(v.X ** 2. + v.Y ** 2. + v.Z ** 2.)))

    type Plane = { Centroid: Vec3; Normal: Vec3 }

    let defaultPlane =
        { Centroid = zeroVec3
          Normal = zeroVec3 }

    let distPlane (p: Plane) =
        dotOneVec3 (multiplyVec3 p.Centroid p.Normal)

    let projectPlane (p: Plane) (v: Vec3) =
        let num = dotVec3 p.Normal v

        let vec = multiplyVec3 p.Normal (nVec3 (num + (distPlane p)))

        subtractVec3 v vec

    let thetaRadians (p: Plane) : Vec2 =
        let projStart = projectPlane p zeroVec3
        let projX = projectPlane p xVec3
        let projY = projectPlane p yVec3

        toVec2
            (Math.Atan((projX.Z - projStart.Z) / (projX.X - projStart.X)))
            (Math.Atan((projY.Z - projStart.Z) / (projY.Y - projStart.Y)))

    let thetaDegrees (p: Plane) : Vec2 =
        let radians = thetaRadians p
        toVec2 (radians.X * (180. / Math.PI)) (radians.Y * (180. / Math.PI))

    type Covariance =
        { XX: float
          XY: float
          XZ: float
          YY: float
          YZ: float
          ZZ: float }

    let defaultCovariance =
        { XX = 0.
          XY = 0.
          XZ = 0.
          YY = 0.
          YZ = 0.
          ZZ = 0. }

    let addCovariance (c: Covariance) (v: Vec3) =
        { XX = c.XX + (v.X * v.X)
          XY = c.XY + (v.X * v.Y)
          XZ = c.XZ + (v.X * v.Z)
          YY = c.YY + (v.Y * v.Y)
          YZ = c.YZ + (v.Y * v.Z)
          ZZ = c.ZZ + (v.Z * v.Z) }

    let averageCovariance (c: Covariance) (n: float) =
        { XX = c.XX / n
          XY = c.XY / n
          XZ = c.XZ / n
          YY = c.YY / n
          YZ = c.YZ / n
          ZZ = c.ZZ / n }

    let detX (c: Covariance) = c.YY * c.ZZ - c.YZ * c.YZ

    let detY (c: Covariance) = c.XX * c.ZZ - c.XZ * c.XZ

    let detZ (c: Covariance) = c.XX * c.YY - c.XY * c.XY

    let weightedDir (c: Covariance) =
        let mutable out = zeroVec3
        let detX = detX c
        let axis_dir: Vec3 =
            { X = detX
              Y = c.XZ * c.YZ - c.XY * c.ZZ
              Z = c.XY * c.YZ - c.XZ * c.YY }
        let mutable weight = detX ** 2.
        if dotVec3 out axis_dir < 0.0 then
            weight <- -weight
        out <- addVec3 out (multiplyVec3 axis_dir (nVec3 weight))
        let detY = detY c
        let axis_dir: Vec3 =
            { X = c.XZ * c.YZ - c.XY * c.ZZ
              Y = detY
              Z = c.XY * c.XZ - c.YZ * c.XX }
        let mutable weight = detY ** 2.
        if dotVec3 out axis_dir < 0.0 then
            weight <- -weight
        out <- addVec3 out (multiplyVec3 axis_dir (nVec3 weight))
        let detZ = detZ c
        let axis_dir: Vec3 =
            { X = c.XY * c.YZ - c.XZ * c.YY
              Y = c.XY * c.XZ - c.YZ * c.XX
              Z = detZ }
        let mutable weight = detX ** 2.
        if dotVec3 out axis_dir < 0. then
            weight <- -weight
        out <- addVec3 out (multiplyVec3 axis_dir (nVec3 weight))
        out

    let getPlaneVec (vecs: Vec3[]) =
        let n = float vecs.Length
        if n < 3. then
            let p: Plane =
                { Centroid = zeroVec3
                  Normal = normalizeVec3 (weightedDir defaultCovariance) }
            p
        else
            let mutable sum = zeroVec3
            for v in vecs do
                sum <- addVec3 sum v
            let centroid = multiplyVec3 sum (nVec3 (1. / n))
            let mutable covar = defaultCovariance
            for v in vecs do
                let r = subtractVec3 v centroid
                covar <- addCovariance covar r
            covar <- averageCovariance covar n
            let p: Plane =
                { Centroid = centroid
                  Normal = normalizeVec3 (weightedDir covar) }
            p

    ///<returns>Best fit plane for 3D point cloud position array</returns>
    let getPlane (data: Position []) =
        getPlaneVec (data |> Array.map (fun x -> posToVec3 x))

    let dataPlaneFit (p: Plane) =
        let theta = thetaDegrees p
        (theta.X, theta.Y)
