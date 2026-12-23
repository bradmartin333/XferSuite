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

    /// The bytes of a file, read without locking it, like readLines
    let readBytes (path: string) =
        use stream =
            new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite ||| FileShare.Delete)

        use memory = new MemoryStream()
        stream.CopyTo memory
        memory.ToArray()

    /// The lines of text in a file's bytes, decoded as readLines decodes the file
    let linesOf (bytes: byte []) =
        use reader = new StreamReader(new MemoryStream(bytes))

        [| let mutable line = reader.ReadLine()

           while not (isNull line) do
               yield line
               line <- reader.ReadLine() |]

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

    /// <returns>
    /// Each data row of a file's lines, with its position or None if it can't be read, and
    /// the quality columns the header has. Blank rows are left out.
    /// </returns>
    let parseRows (lines: string []) =
        let rows =
            lines
            |> Array.skip (min 1 lines.Length)
            |> Array.filter (fun x -> x <> "")

        // Find the columns from this file's own header so earlier files can't affect parsing.
        // A file whose header is missing columns has no row that can be read.
        match (if lines.Length > 0 then readHeader lines.[0] else Error [||]) with
        | Ok layout -> rows |> Array.map (fun row -> row, tryToPosition layout row), presentQuality layout
        | Error _ -> rows |> Array.map (fun row -> row, None), [||]

    /// The ReadResult of rows from parseRows
    let ofRows (rows: (string * Position option) [], quality: string []) =
        { Positions = rows |> Array.choose snd
          Skipped = rows |> Array.filter (snd >> Option.isNone) |> Array.length
          Quality = quality }

    /// <summary>
    /// Reads every data row of a file. Rows that can't be read, like a last line that
    /// the printer is still writing, are skipped and counted instead of failing the read.
    /// </summary>
    let read (path: string) =
        Files.readLines path
        |> Seq.toArray
        |> parseRows
        |> ofRows

    /// <summary>
    /// Several files' results as one. The positions are in the order of the files, the
    /// skipped rows are added up and the quality columns are those any file has.
    /// </summary>
    let combine (results: ReadResult []) =
        { Positions = results |> Array.collect (fun r -> r.Positions)
          Skipped = results |> Array.sumBy (fun r -> r.Skipped)
          Quality =
            qualityColumns
            |> Array.filter (fun column -> results |> Array.exists (fun r -> Array.contains column r.Quality)) }

    /// Reads several files as one, like read, and combines them
    let readAll (paths: string []) = paths |> Array.map read |> combine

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

    /// <summary>
    /// Whether errors (mm) are within the thresholds (µm) around the offset (mm). An error of
    /// exactly the threshold is within it, and a NaN error isn't. Every pass test uses this.
    /// </summary>
    let errorWithin (thresholdX: float) (thresholdY: float) (offsetX: float) (offsetY: float) (xe: float) (ye: float) =
        Math.Abs(xe - offsetX) <= thresholdX / 1e3
        && Math.Abs(ye - offsetY) <= thresholdY / 1e3

    /// <summary>Update PASS or FAIL state of position array based on new threshold.
    /// A position with a missing (NaN) error fails.</summary>
    let rescore (data: Position []) (thresholdX: float) (thresholdY: float) (offsetX : float) (offsetY : float) =
        for x in data do
            if errorWithin thresholdX thresholdY offsetX offsetY x.XE x.YE then
                x.Aln <- "PASS"
            else
                x.Aln <- "FAIL"

    /// <returns>
    /// The positions whose error is within the thresholds (µm) around the offset (mm),
    /// like rescore's PASS, without changing the positions
    /// </returns>
    let within (thresholdX: float) (thresholdY: float) (offsetX: float) (offsetY: float) (data: Position []) =
        data
        |> Array.filter (fun x -> errorWithin thresholdX thresholdY offsetX offsetY x.XE x.YE)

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

/// <summary>
/// A small JSON writer and reader, so XferHelper needs no JSON package in the app. What it
/// writes is the same on .NET Framework and current .NET, so the app and the command line
/// write the same text for the same result.
/// </summary>
module Json =
    open System.Text

    type Value =
        | Null
        | Bool of bool
        | Number of float
        | String of string
        | Array of Value list
        | Object of (string * Value) list

    let private invariant = Globalization.CultureInfo.InvariantCulture

    /// <summary>
    /// A number rounded to 6 decimal places, or null for NaN and infinities, which JSON can't
    /// hold. Rounding first makes the text the same on every runtime.
    /// </summary>
    let number (x: float) =
        if Double.IsNaN x || Double.IsInfinity x then
            Null
        else
            Number(Math.Round(x, 6))

    let int (n: int) = Number(float n)

    let private numberText (x: float) =
        if x = Math.Floor x && abs x < 1e15 then
            (int64 x).ToString(invariant)
        else
            // 15 digits read back as the same rounded value, and print alike on every runtime
            x.ToString("G15", invariant)

    let private quote (s: string) =
        let sb = StringBuilder("\"")

        for c in s do
            match c with
            | '"' -> sb.Append("\\\"") |> ignore
            | '\\' -> sb.Append("\\\\") |> ignore
            | '\n' -> sb.Append("\\n") |> ignore
            | '\r' -> sb.Append("\\r") |> ignore
            | '\t' -> sb.Append("\\t") |> ignore
            | c when c < ' ' -> sb.AppendFormat(invariant, "\\u{0:x4}", Operators.int c) |> ignore
            | c -> sb.Append(c) |> ignore

        sb.Append('"').ToString()

    let rec private scalarText (v: Value) =
        match v with
        | Null -> "null"
        | Bool b -> if b then "true" else "false"
        | Number x -> numberText x
        | String s -> quote s
        | Array items -> "[" + (items |> List.map scalarText |> String.concat ", ") + "]"
        | Object [] -> "{}"
        | Object _ -> invalidOp "Objects aren't written on one line"

    let private isScalar (v: Value) =
        match v with
        | Array _
        | Object (_ :: _) -> false
        | _ -> true

    /// <summary>
    /// Writes a value with two-space indents and \n line ends. Arrays of plain values are
    /// written on one line.
    /// </summary>
    let write (value: Value) =
        let sb = StringBuilder()

        let rec go (indent: string) (v: Value) =
            match v with
            | Array items when items |> List.forall isScalar -> sb.Append(scalarText v) |> ignore
            | Array items ->
                sb.Append("[\n") |> ignore

                items
                |> List.iteri (fun i item ->
                    if i > 0 then sb.Append(",\n") |> ignore
                    sb.Append(indent + "  ") |> ignore
                    go (indent + "  ") item)

                sb.Append("\n" + indent + "]") |> ignore
            | Object (_ :: _ as fields) ->
                sb.Append("{\n") |> ignore

                fields
                |> List.iteri (fun i (name, item) ->
                    if i > 0 then sb.Append(",\n") |> ignore
                    sb.Append(indent + "  " + quote name + ": ") |> ignore
                    go (indent + "  ") item)

                sb.Append("\n" + indent + "}") |> ignore
            | _ -> sb.Append(scalarText v) |> ignore

        go "" value
        sb.ToString()

    /// Writes a value on one line, without spaces
    let rec compact (value: Value) =
        match value with
        | Array items -> "[" + (items |> List.map compact |> String.concat ",") + "]"
        | Object fields ->
            "{" + (fields |> List.map (fun (name, item) -> quote name + ":" + compact item) |> String.concat ",") + "}"
        | _ -> scalarText value

    /// <summary>Reads JSON text</summary>
    /// <exception cref="System.FormatException">The text isn't JSON</exception>
    let parse (text: string) =
        let mutable i = 0
        let fail (what: string) = raise (FormatException(sprintf "%s at character %d" what (i + 1)))

        let skip () =
            while i < text.Length && Char.IsWhiteSpace text.[i] do
                i <- i + 1

        let expect (c: char) =
            skip ()
            if i >= text.Length || text.[i] <> c then fail (sprintf "Expected '%c'" c)
            i <- i + 1

        let literal (word: string) (v: Value) =
            if String.CompareOrdinal(text, i, word, 0, word.Length) = 0 then
                i <- i + word.Length
                v
            else
                fail "Unexpected text"

        let str () =
            expect '"'
            let sb = StringBuilder()
            let mutable closed = false

            while not closed do
                if i >= text.Length then fail "Unclosed string"
                let c = text.[i]
                i <- i + 1

                match c with
                | '"' -> closed <- true
                | '\\' ->
                    if i >= text.Length then fail "Unclosed string"
                    let e = text.[i]
                    i <- i + 1

                    match e with
                    | '"' -> sb.Append('"') |> ignore
                    | '\\' -> sb.Append('\\') |> ignore
                    | '/' -> sb.Append('/') |> ignore
                    | 'b' -> sb.Append('\b') |> ignore
                    | 'f' -> sb.Append('\f') |> ignore
                    | 'n' -> sb.Append('\n') |> ignore
                    | 'r' -> sb.Append('\r') |> ignore
                    | 't' -> sb.Append('\t') |> ignore
                    | 'u' when i + 4 <= text.Length ->
                        match Int32.TryParse(text.Substring(i, 4), Globalization.NumberStyles.HexNumber, invariant) with
                        | true, code ->
                            sb.Append(char code) |> ignore
                            i <- i + 4
                        | _ -> fail "Bad \\u escape"
                    | _ -> fail "Bad escape"
                | c -> sb.Append(c) |> ignore

            sb.ToString()

        let num () =
            let start = i

            while i < text.Length && "+-0123456789.eE".IndexOf text.[i] >= 0 do
                i <- i + 1

            match Double.TryParse(text.Substring(start, i - start), Globalization.NumberStyles.Float, invariant) with
            | true, x when i > start -> Number x
            | _ ->
                i <- start
                fail "Bad number"

        let rec value () =
            skip ()
            if i >= text.Length then fail "Expected a value"

            match text.[i] with
            | '{' ->
                i <- i + 1
                skip ()

                if i < text.Length && text.[i] = '}' then
                    i <- i + 1
                    Object []
                else
                    let fields = ResizeArray()
                    let mutable more = true

                    while more do
                        let name = str ()
                        expect ':'
                        fields.Add((name, value ()))
                        skip ()

                        if i < text.Length && text.[i] = ',' then
                            i <- i + 1
                            skip ()
                        else
                            expect '}'
                            more <- false

                    Object(List.ofSeq fields)
            | '[' ->
                i <- i + 1
                skip ()

                if i < text.Length && text.[i] = ']' then
                    i <- i + 1
                    Array []
                else
                    let items = ResizeArray()
                    let mutable more = true

                    while more do
                        items.Add(value ())
                        skip ()

                        if i < text.Length && text.[i] = ',' then
                            i <- i + 1
                        else
                            expect ']'
                            more <- false

                    Array(List.ofSeq items)
            | '"' -> String(str ())
            | 't' -> literal "true" (Bool true)
            | 'f' -> literal "false" (Bool false)
            | 'n' -> literal "null" Null
            | c when c = '-' || Char.IsDigit c -> num ()
            | _ -> fail "Unexpected character"

        let v = value ()
        skip ()
        if i < text.Length then fail "Unexpected text after the value"
        v

    /// The value of a field of an object, or None if it isn't an object or has no such field
    let field (name: string) (v: Value) =
        match v with
        | Object fields -> fields |> List.tryFind (fun (n, _) -> n = name) |> Option.map snd
        | _ -> None

    let asString (v: Value) =
        match v with
        | String s -> Some s
        | _ -> None

    let asNumber (v: Value) =
        match v with
        | Number x -> Some x
        | _ -> None

    let asBool (v: Value) =
        match v with
        | Bool b -> Some b
        | _ -> None

    let asArray (v: Value) =
        match v with
        | Array items -> Some items
        | _ -> None

    let private text (v: Value) =
        match v with
        | Array _
        | Object _ -> write v
        | _ -> scalarText v

    /// <summary>
    /// Where two values differ: each path, with the text of the first and second value, or
    /// "(none)" for a field or item one of them lacks. Numbers that write alike, like 1 and 1.0,
    /// are the same. A path is like a.b[2].c.
    /// </summary>
    let differences (a: Value) (b: Value) =
        let rec go (path: string) (a: Value option) (b: Value option) : (string * string * string) list =
            let join (name: string) = if path = "" then name else path + "." + name

            match a, b with
            | Some (Object fa), Some (Object fb) ->
                let names =
                    (fa |> List.map fst) @ (fb |> List.map fst |> List.filter (fun n -> not (List.exists (fun (m, _) -> m = n) fa)))

                names |> List.collect (fun n -> go (join n) (field n (Object fa)) (field n (Object fb)))
            | Some (Array ia), Some (Array ib) ->
                [ 0 .. max ia.Length ib.Length - 1 ]
                |> List.collect (fun k -> go (sprintf "%s[%d]" path k) (List.tryItem k ia) (List.tryItem k ib))
            | _ ->
                let show = Option.map text >> Option.defaultValue "(none)"
                let sa, sb = show a, show b
                if sa = sb then [] else [ path, sa, sb ]

        go "" (Some a) (Some b)

/// <summary>
/// What an Inline Positions export records about where its numbers came from, and warnings
/// about the data. Built only from what XferSuite can see: an Inlinepositions file names no
/// tool, recipe, time or tolerance.
/// </summary>
module Provenance =
    open System.Security.Cryptography
    open System.Text.RegularExpressions

    /// <summary>
    /// The version of the math behind the reported numbers. v4.12's Inline Positions is 1. A
    /// change to any reported number takes a new number, and a number is never reused.
    /// </summary>
    [<Literal>]
    let AnalysisDefinition = 1

    let private invariant = Globalization.CultureInfo.InvariantCulture

    /// <summary>
    /// What XferSuite can see of one file it read: its name, the SHA-256 of the bytes it parsed
    /// (lowercase hex), its last-modified time (UTC), the rows read and skipped, and how many of
    /// the skipped rows hold numbers with decimal commas
    /// </summary>
    type FileFacts =
        { Name: string
          Sha256: string
          LastModified: DateTimeOffset
          Rows: int
          Skipped: int
          CommaRows: int }

    /// Files read as one, like Metro.readAll, and the facts of each
    type Input =
        { Data: Metro.ReadResult
          Files: FileFacts [] }

    let private commaNumber = Regex(@"^\s*-?\d+,\d+\s*$")

    let private usesDecimalCommas (row: string) =
        row.Split('\t') |> Array.exists commaNumber.IsMatch

    /// <summary>
    /// Reads a file like Metro.read, from the same bytes that are hashed, so the hash is of
    /// exactly the data read even while the tool is still writing the file
    /// </summary>
    let readFile (path: string) =
        let modified = DateTimeOffset(File.GetLastWriteTimeUtc path)
        let bytes = Files.readBytes path

        let hash =
            use sha = SHA256.Create()
            sha.ComputeHash bytes

        let rows, quality = Metro.parseRows (Files.linesOf bytes)
        let data = Metro.ofRows (rows, quality)

        let commaRows =
            rows
            |> Array.filter (fun (row, position) -> position.IsNone && usesDecimalCommas row)
            |> Array.length

        data,
        { Name = Path.GetFileName path
          Sha256 = hash |> Array.map (fun b -> b.ToString("x2")) |> String.concat ""
          LastModified = modified
          Rows = data.Positions.Length
          Skipped = data.Skipped
          CommaRows = commaRows }

    /// Reads several files as one, like Metro.readAll, with the facts of each
    let readAll (paths: string []) =
        let results = paths |> Array.map readFile

        { Data = results |> Array.map fst |> Metro.combine
          Files = results |> Array.map snd }

    /// A row the tool judged: its errors (mm) and whether the tool passed it
    type ToolRow = { XE: float; YE: float; Passed: bool }

    /// <summary>
    /// Problems with a set of positions that don't change any number but can make them
    /// misleading. Prints are named as in Metro.prints. UnknownTokens are the
    /// Yield_Measure/Alignment_Measure pairs that XferPrint doesn't write, with their counts.
    /// The tool passed ToolPass positions (PASS/PASS) and failed ToolFail (PASS/FAIL).
    /// </summary>
    type Checks =
        { Rows: int
          /// Rows with the print and stamp site of an earlier row
          DuplicateRows: int
          /// Sites with more than one row
          DuplicateSites: int
          /// The most common number of rows in a print, the larger on a tie, or 0 with no rows
          UsualPrintRows: int
          /// The prints with another number of rows, with their rows
          OddPrints: (string * int) []
          UnknownTokenRows: int
          UnknownTokens: (string * int) []
          ToolPass: int
          ToolFail: int
          ToolRows: ToolRow [] }

    /// The pairs XferPrint writes: placed and passed, placed and failed, and missing
    let private knownTokens =
        set [ "PASS", "PASS"
              "PASS", "FAIL"
              "FAIL", "NA" ]

    /// <summary>
    /// Checks positions as read. Call it before Metro.rescore, which overwrites the tool's
    /// verdict in Alignment_Measure.
    /// </summary>
    let check (data: Metro.Position []) =
        let sites =
            data
            |> Array.countBy (fun p -> p.RR, p.RC, p.R, p.C, p.SR, p.SC)

        let prints =
            data
            |> Array.countBy (fun p -> string (p.RR, p.RC, p.R, p.C))

        let usual =
            if prints.Length = 0 then
                0
            else
                prints
                |> Array.countBy snd
                |> Array.maxBy (fun (rows, printCount) -> printCount, rows)
                |> fst

        let unknown =
            data
            |> Array.map (fun p -> p.Yld, p.Aln)
            |> Array.filter (knownTokens.Contains >> not)
            |> Array.countBy (fun (yld, aln) -> yld + "/" + aln)

        let toolRows =
            data
            |> Array.choose (fun p ->
                match p.Yld, p.Aln with
                | "PASS", "PASS" -> Some { XE = p.XE; YE = p.YE; Passed = true }
                | "PASS", "FAIL" -> Some { XE = p.XE; YE = p.YE; Passed = false }
                | _ -> None)

        { Rows = data.Length
          DuplicateRows = data.Length - sites.Length
          DuplicateSites = sites |> Array.filter (fun (_, n) -> n > 1) |> Array.length
          UsualPrintRows = usual
          OddPrints = prints |> Array.filter (fun (_, n) -> n <> usual)
          UnknownTokenRows = unknown |> Array.sumBy snd
          UnknownTokens = unknown
          ToolPass = toolRows |> Array.filter (fun r -> r.Passed) |> Array.length
          ToolFail = toolRows |> Array.filter (fun r -> not r.Passed) |> Array.length
          ToolRows = toolRows }

    /// <returns>
    /// The positions the tool failed that XferSuite passes at the thresholds (µm), and the
    /// positions the tool passed that XferSuite fails
    /// </returns>
    let disagreements (thresholdX: float) (thresholdY: float) (checks: Checks) =
        // The same test as Metro.rescore with no offset, so NaN errors fail
        let within (r: ToolRow) =
            Metro.errorWithin thresholdX thresholdY 0.0 0.0 r.XE r.YE

        checks.ToolRows
        |> Array.filter (fun r -> not r.Passed && within r)
        |> Array.length,
        checks.ToolRows
        |> Array.filter (fun r -> r.Passed && not (within r))
        |> Array.length

    let private count (n: int) (one: string) (many: string) =
        sprintf "%d %s" n (if n = 1 then one else many)

    /// Odd prints named in one warning, before the rest are only counted
    let private oddPrintsNamed = 5

    /// <summary>
    /// The warnings that don't depend on the parameters, each with a code that never changes
    /// meaning: DECIMAL_COMMA_ROWS, SKIPPED_ROWS, DUPLICATE_SITES, ODD_PRINT_ROWS and
    /// UNKNOWN_TOKENS
    /// </summary>
    let warnings (files: FileFacts []) (checks: Checks) =
        let skipped = files |> Array.sumBy (fun f -> f.Skipped)
        let commas = files |> Array.sumBy (fun f -> f.CommaRows)

        [| if commas > 0 then
               "DECIMAL_COMMA_ROWS",
               sprintf "Skipped %s that use decimal commas, such as 0,00037. XferSuite reads only decimal points." (count commas "row" "rows")
           if skipped > commas then
               "SKIPPED_ROWS",
               sprintf
                   "Skipped %s that could not be read. %s may still be being written, or have damaged rows."
                   (count (skipped - commas) "row" "rows")
                   (if files.Length = 1 then "The file" else "A file")
           if checks.DuplicateSites > 0 then
               "DUPLICATE_SITES",
               sprintf
                   "%s measured more than once, adding %s. Every row is counted."
                   (count checks.DuplicateSites "site was" "sites were")
                   (count checks.DuplicateRows "row" "rows")
           match checks.OddPrints with
           | [||] -> ()
           | [| print, rows |] ->
               "ODD_PRINT_ROWS", sprintf "Print %s has %s. Most prints have %d." print (count rows "row" "rows") checks.UsualPrintRows
           | odd ->
               let named =
                   odd
                   |> Array.truncate oddPrintsNamed
                   |> Array.map (fun (print, rows) -> sprintf "%s %d" print rows)
                   |> String.concat ", "

               let more =
                   if odd.Length > oddPrintsNamed then
                       sprintf " and %d more" (odd.Length - oddPrintsNamed)
                   else
                       ""

               "ODD_PRINT_ROWS", sprintf "%d prints don't have the usual %d rows: %s%s." odd.Length checks.UsualPrintRows named more
           if checks.UnknownTokenRows > 0 then
               "UNKNOWN_TOKENS",
               sprintf
                   "%s Yield_Measure/Alignment_Measure values that XferPrint doesn't write: %s. They may be counted as passing."
                   (count checks.UnknownTokenRows "row has" "rows have")
                   (checks.UnknownTokens
                    |> Array.map (fun (tokens, n) -> sprintf "%s (%d)" tokens n)
                    |> String.concat ", ") |]

    /// The warnings that don't depend on the parameters, for when the data is read
    let openWarnings (files: FileFacts []) (checks: Checks) = warnings files checks |> Array.map snd

    /// The code of disagreementWarning
    [<Literal>]
    let ToolVerdictDiffers = "TOOL_VERDICT_DIFFERS"

    /// <returns>A warning that the tool's verdict differs from XferSuite's, from disagreements, or null if it doesn't</returns>
    let disagreementWarning (toolFailedPassed: int, toolPassedFailed: int) =
        if toolFailedPassed + toolPassedFailed = 0 then
            null
        else
            sprintf
                "The tool's own verdict differs at %s: it failed %d that XferSuite passes, and passed %d that XferSuite fails."
                (count (toolFailedPassed + toolPassedFailed) "position" "positions")
                toolFailedPassed
                toolPassedFailed

    /// <summary>
    /// The lines that say where an export's numbers came from: each file, the parameters and
    /// filters, the tool's own verdict, every warning, and the version and time of the export.
    /// Times are shown in the export time's offset.
    /// </summary>
    /// <param name="parameters">The parameters the export's numbers depend on, each with its value and unit</param>
    /// <param name="filters">The data filters, each a field, comparison and value</param>
    /// <param name="disagree">The tool's disagreements with XferSuite at the export's thresholds</param>
    let footer
        (files: FileFacts [])
        (checks: Checks)
        (parameters: string [])
        (filters: string [] [])
        (disagree: int * int)
        (appVersion: string)
        (exportedAt: DateTimeOffset)
        =
        let time (t: DateTimeOffset) =
            t.ToOffset(exportedAt.Offset).ToString("yyyy-MM-dd HH:mm:ss zzz", invariant)

        let filterText =
            if filters.Length = 0 then
                "Filters: none"
            else
                "Filters (positions and errors in mm): "
                + (filters |> Array.map (String.concat " ") |> String.concat ", ")

        [| for f in files do
               sprintf "%s  SHA-256 %s  modified %s  %d rows read, %d skipped" f.Name f.Sha256 (time f.LastModified) f.Rows f.Skipped
           sprintf "Parameters: %s. %s" (String.concat ", " parameters) filterText
           sprintf "Tool verdict in the files: %d pass, %d fail" checks.ToolPass checks.ToolFail
           for warning in openWarnings files checks do
               "Warning: " + warning
           match disagreementWarning disagree with
           | null -> ()
           | warning -> "Warning: " + warning
           sprintf "XferSuite %s, analysis definition %d, exported %s" appVersion AnalysisDefinition (time exportedAt) |]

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

/// <summary>
/// Every number the Inline Positions window reports, computed in one place so the window only
/// draws them. This is analysis definition 1, what v4.12 computed, pinned by the baseline tests.
/// A change to any number here takes a new Provenance.AnalysisDefinition.
/// </summary>
module Analysis =
    /// The print plot type that draws each position's error as a vector
    [<Literal>]
    let VectorsPlot = "Vectors"

    /// The print plot type that draws each position's angle error
    [<Literal>]
    let AnglePlot = "Angle"

    /// Bins for the entropy of one value, such as angle error or a score
    let private entropyBins = 16

    /// Bins along each of X and Y error for the entropy of the vectors
    let private vectorEntropyBins = 8

    /// <summary>
    /// One print's numbers on the Data tab. Errors are in µm. XSummary and YSummary are the
    /// five-number summaries of the passing positions' errors (minimum, lower quartile, median,
    /// upper quartile, maximum), empty when none passed, and the 3σ values are NaN then.
    /// </summary>
    type Print =
        { /// From 1, in the order the prints first appear
          Number: int
          /// RR, RC, R and C, as in Metro.prints
          Name: string
          Rows: int
          PassCount: int
          /// The functional yield in percent, computed in float32 as v4.12 did
          YieldPct: float
          XSummary: float []
          YSummary: float []
          X3Sigma: float
          Y3Sigma: float }

    /// <summary>
    /// The Data tab's numbers. Raw splits into Missing and Data, and Data into Pass and Fail.
    /// The yields are fractions of Raw, in float32 as v4.12 computed and formatted them, and NaN
    /// with no rows. XError and YError are the passing positions' errors in µm, and the medians
    /// and 3σ are of them.
    /// </summary>
    type Result =
        { Raw: Metro.Position []
          Missing: Metro.Position []
          Data: Metro.Position []
          Pass: Metro.Position []
          Fail: Metro.Position []
          FunctionalYield: float32
          PrintYield: float32
          XError: float []
          YError: float []
          XMedian: float
          X3Sigma: float
          YMedian: float
          Y3Sigma: float
          Prints: Print [] }

    /// <summary>
    /// Classifies and summarizes positions at the thresholds (µm), without changing them.
    /// Definition 1: a row is missing when its Yield_Measure is FAIL and its Alignment_Measure is
    /// NA. A placed row fails when its Yield_Measure is PASS and its error is outside a threshold.
    /// Every other placed row passes, whatever the tool's Alignment_Measure says.
    /// </summary>
    let analyze (thresholdX: float) (thresholdY: float) (raw: Metro.Position []) =
        let missing, data = Metro.missingData raw

        let fail, pass =
            data
            |> Array.partition (fun p ->
                p.Yld = "PASS"
                && not (Metro.errorWithin thresholdX thresholdY 0.0 0.0 p.XE p.YE))

        let rawByPrint = Metro.groupByPrint raw
        let passByPrint = Metro.groupByPrint pass
        let xError = Metro.xError pass
        let yError = Metro.yError pass

        let summary (values: float []) =
            if values.Length = 0 then [||] else Stats.summary values

        let sigma (values: float []) =
            if values.Length = 0 then nan else Stats.threeSig values

        { Raw = raw
          Missing = missing
          Data = data
          Pass = pass
          Fail = fail
          FunctionalYield = float32 pass.Length / float32 raw.Length
          PrintYield = float32 (pass.Length + fail.Length) / float32 raw.Length
          XError = xError
          YError = yError
          XMedian = Stats.median xError
          X3Sigma = Stats.threeSig xError
          YMedian = Stats.median yError
          Y3Sigma = Stats.threeSig yError
          Prints =
            Metro.prints raw
            |> Array.distinct
            |> Array.mapi (fun i name ->
                let printPass = Metro.printFrom passByPrint name
                let rows = (Metro.printFrom rawByPrint name).Length
                let printX = Metro.xError printPass
                let printY = Metro.yError printPass

                { Number = i + 1
                  Name = name
                  Rows = rows
                  PassCount = printPass.Length
                  YieldPct = float (float32 printPass.Length / float32 rows * 100.0f)
                  XSummary = summary printX
                  YSummary = summary printY
                  X3Sigma = sigma printX
                  Y3Sigma = sigma printY }) }

    /// <summary>
    /// The Quality tab's per-print numbers. XErrorMedian and YErrorMedian (mm) are removed from
    /// the vectors and center the print thresholds, and are 0 when not removed or when each
    /// print's fit is. Passing is the positions within the print thresholds, with each print's
    /// fit removed when it is. Summaries are each print's stats, for the print list and Copy
    /// Stats, and ResidualRotation is the rotation each print has left after its fit is removed,
    /// or null when it isn't.
    /// </summary>
    type PrintStats =
        { XErrorMedian: float
          YErrorMedian: float
          Passing: Metro.Position []
          Summaries: Placement.Summary []
          ResidualRotation: float [] }

    /// <summary>
    /// Each print's stats at the print thresholds (µm), for the placed positions (data) and the
    /// prints in their order. With the fitted transform removed, each print's fit is removed
    /// around its own median error, and the median error setting has no effect.
    /// </summary>
    let printStats
        (thresholdX: float)
        (thresholdY: float)
        (removeMedianError: bool)
        (removeFittedTransform: bool)
        (data: Metro.Position [])
        (prints: string [])
        =
        if removeFittedTransform then
            let byPrint = Metro.groupByPrint data

            let removed =
                prints
                |> Array.map (fun p -> Placement.removePrintFit thresholdX thresholdY (Metro.printFrom byPrint p))

            { XErrorMedian = 0.0
              YErrorMedian = 0.0
              Passing = removed |> Array.collect snd
              Summaries = removed |> Array.map fst
              ResidualRotation = removed |> Array.map (fun (_, passing) -> (Placement.summarize passing).Rotation) }
        else
            let xMedian, yMedian =
                if removeMedianError && data.Length > 0 then
                    Metro.xErrorMedian data, Metro.yErrorMedian data
                else
                    0.0, 0.0

            // Fitted to the passing positions, so failed positions don't skew the stats
            let passing = Metro.within thresholdX thresholdY xMedian yMedian data
            let byPrint = Metro.groupByPrint passing

            { XErrorMedian = xMedian
              YErrorMedian = yMedian
              Passing = passing
              Summaries = prints |> Array.map (fun p -> Placement.summarize (Metro.printFrom byPrint p))
              ResidualRotation = null }

    /// <returns>
    /// The positions each print shows in a print plot, in the order of prints: the passing
    /// positions for vectors and angle error, and every placed position with a value for a
    /// quality column, since the files give missing positions 999 in every column
    /// </returns>
    let plotData (plotType: string) (stats: PrintStats) (data: Metro.Position []) (prints: string []) =
        let source =
            match plotType with
            | VectorsPlot
            | AnglePlot -> stats.Passing
            | _ -> fst (Metro.withQuality plotType data)

        let byPrint = Metro.groupByPrint source
        prints |> Array.map (Metro.printFrom byPrint)

    /// <summary>
    /// How spread out each print's values are for the plot type, from 0 (all alike) to 1 (spread
    /// evenly). Every print shares the same bins, so prints can be compared. Vectors use the X
    /// and Y errors together, less the median error that was removed.
    /// </summary>
    let entropy (plotType: string) (stats: PrintStats) (printData: Metro.Position [] []) =
        match plotType with
        | VectorsPlot ->
            printData
            |> Array.map (fun d ->
                d |> Array.map (fun p -> p.XE - stats.XErrorMedian),
                d |> Array.map (fun p -> p.YE - stats.YErrorMedian))
            |> Stats.sharedEntropy2D vectorEntropyBins
        | AnglePlot ->
            printData
            |> Array.map (Array.map (fun p -> p.AE))
            |> Stats.sharedEntropy entropyBins
        | _ ->
            printData
            |> Array.map (Array.map (Metro.quality plotType))
            |> Stats.sharedEntropy entropyBins

/// <summary>
/// The Inline Positions result as JSON, schema xfersuite.inline.result 1.0, which the app writes
/// beside each exported image and the command line writes for scripts. Both build it here from
/// the same run, so they write the same text. A minor schema version only adds fields, and
/// readers ignore fields they don't know. A major version changes meaning.
/// </summary>
module Report =
    [<Literal>]
    let ResultSchema = "xfersuite.inline.result"

    [<Literal>]
    let ValidationSchema = "xfersuite.inline.validation"

    [<Literal>]
    let VerificationSchema = "xfersuite.inline.verification"

    [<Literal>]
    let ErrorSchema = "xfersuite.error"

    [<Literal>]
    let SchemaVersion = "1.0"

    let private invariant = Globalization.CultureInfo.InvariantCulture

    /// <summary>
    /// Everything a result depends on. Thresholds and targets are float32, as in the app, so
    /// the command line computes what the app computes. Thresholds are in µm. Each filter is a
    /// field, comparison and value, as in the app's data filter table, with positions and
    /// errors in mm.
    /// </summary>
    type Parameters =
        { ThresholdX: float32
          ThresholdY: float32
          TargetSigma: float32
          TargetYield: float32
          Filters: string [] []
          PrintThresholdX: float32
          PrintThresholdY: float32
          RemoveMedianError: bool
          RemoveFittedTransform: bool }

    /// The app's defaults
    let defaults =
        { ThresholdX = 10.0f
          ThresholdY = 10.0f
          TargetSigma = 1.5f
          TargetYield = 98.0f
          Filters = [||]
          PrintThresholdX = 1.5f
          PrintThresholdY = 1.5f
          RemoveMedianError = true
          RemoveFittedTransform = false }

    /// The fields a filter can compare, as in the app's data filter table
    let filterFields =
        [| "Num"; "X"; "Y"; "RR"; "RC"; "R"; "C"; "SR"; "SC"; "XE"; "YE"; "AE"
           "TScore"; "TContrast"; "SScore"; "SContrast" |]

    /// The comparisons a filter can make
    let filterComparisons = [| "<"; ">"; "<="; ">="; "=="; "!=" |]

    /// <returns>Why a filter can't be applied, or None if it can</returns>
    let filterProblem (filter: string []) =
        if filter.Length <> 3 then
            Some "A filter needs a field, a comparison and a value"
        elif not (Array.contains filter.[0] filterFields) then
            Some(sprintf "Unknown filter field %s. Use one of %s" filter.[0] (String.concat ", " filterFields))
        elif not (Array.contains filter.[1] filterComparisons) then
            Some(sprintf "Unknown comparison %s. Use one of %s" filter.[1] (String.concat " " filterComparisons))
        else
            // Read as Metro.applyFilter reads it
            try
                float filter.[2] |> ignore
                None
            with
            | _ -> Some(sprintf "The filter value %s is not a number" filter.[2])

    /// Everything a result is made from: the files' facts, the checks and both tabs' numbers
    type Run =
        { Files: Provenance.FileFacts []
          Checks: Provenance.Checks
          Result: Analysis.Result
          PrintStats: Analysis.PrintStats
          Parameters: Parameters }

    /// Filters and analyzes files already read, as the app does
    let ofInput (input: Provenance.Input) (p: Parameters) =
        let raw = Metro.filterData p.Filters input.Data.Positions
        let result = Analysis.analyze (float p.ThresholdX) (float p.ThresholdY) raw
        let prints = result.Prints |> Array.map (fun x -> x.Name)

        { Files = input.Files
          Checks = Provenance.check raw
          Result = result
          PrintStats =
            Analysis.printStats
                (float p.PrintThresholdX)
                (float p.PrintThresholdY)
                p.RemoveMedianError
                p.RemoveFittedTransform
                result.Data
                prints
          Parameters = p }

    /// Reads, filters and analyzes files as the app does
    let run (paths: string []) (p: Parameters) = ofInput (Provenance.readAll paths) p

    let private time (t: DateTimeOffset) =
        Json.String(t.UtcDateTime.ToString("yyyy-MM-ddTHH:mm:ssZ", invariant))

    /// A float32 parameter that reads back as the same float32, so verify computes with the
    /// value the result was made with. It has Json.number's 6 decimals if those are enough, and
    /// otherwise the fewest digits that are. The digits are a double's, because .NET Framework
    /// and current .NET format a float32 differently.
    let private single (x: float32) =
        let wide = float x

        match Json.number wide with
        | Json.Number rounded when float32 rounded <> x ->
            // 9 significant digits always tell float32 values apart
            seq { 1 .. 9 }
            |> Seq.map (fun digits -> Double.Parse(wide.ToString("G" + string digits, invariant), invariant))
            |> Seq.find (fun short -> float32 short = x)
            |> Json.Number
        | value -> value

    let private percent (n: int) (d: int) =
        if d = 0 then Json.Null else Json.number (100.0 * float n / float d)

    let private warningJson (code: string, message: string) =
        Json.Object [ "code", Json.String code
                      "message", Json.String message ]

    let parametersJson (p: Parameters) =
        Json.Object [ "thresholdXUm", single p.ThresholdX
                      "thresholdYUm", single p.ThresholdY
                      "targetSigmaUm", single p.TargetSigma
                      "targetYieldPct", single p.TargetYield
                      "filters",
                      Json.Array [ for f in p.Filters ->
                                       Json.Object [ "field", Json.String f.[0]
                                                     "comparison", Json.String f.[1]
                                                     "value", Json.String f.[2] ] ]
                      "printThresholdXUm", single p.PrintThresholdX
                      "printThresholdYUm", single p.PrintThresholdY
                      "removeMedianError", Json.Bool p.RemoveMedianError
                      "removeFittedTransform", Json.Bool p.RemoveFittedTransform ]

    /// <summary>
    /// Reads parameters as parametersJson writes them, from a parameters object or from a whole
    /// result, so a result's parameters can be used again. A field that isn't there keeps the
    /// value in start, and fields this version doesn't know are ignored.
    /// </summary>
    let parametersOf (start: Parameters) (v: Json.Value) : Result<Parameters, string> =
        let p = Json.field "parameters" v |> Option.defaultValue v

        match p with
        | Json.Object _ ->
            let problems = ResizeArray<string>()

            let single (name: string) (fallback: float32) =
                match Json.field name p with
                | None -> fallback
                | Some (Json.Number x) -> float32 x
                | Some _ ->
                    problems.Add(sprintf "%s must be a number" name)
                    fallback

            let flag (name: string) (fallback: bool) =
                match Json.field name p with
                | None -> fallback
                | Some (Json.Bool b) -> b
                | Some _ ->
                    problems.Add(sprintf "%s must be true or false" name)
                    fallback

            let filters =
                match Json.field "filters" p with
                | None -> start.Filters
                | Some (Json.Array items) ->
                    [| for item in items do
                           let text name = Json.field name item |> Option.bind Json.asString |> Option.defaultValue ""
                           let filter = [| text "field"; text "comparison"; text "value" |]

                           match filterProblem filter with
                           | Some problem -> problems.Add problem
                           | None -> filter |]
                | Some _ ->
                    problems.Add "filters must be a list"
                    start.Filters

            let parsed =
                { ThresholdX = single "thresholdXUm" start.ThresholdX
                  ThresholdY = single "thresholdYUm" start.ThresholdY
                  TargetSigma = single "targetSigmaUm" start.TargetSigma
                  TargetYield = single "targetYieldPct" start.TargetYield
                  Filters = filters
                  PrintThresholdX = single "printThresholdXUm" start.PrintThresholdX
                  PrintThresholdY = single "printThresholdYUm" start.PrintThresholdY
                  RemoveMedianError = flag "removeMedianError" start.RemoveMedianError
                  RemoveFittedTransform = flag "removeFittedTransform" start.RemoveFittedTransform }

            if problems.Count = 0 then Ok parsed else Error(String.concat ". " problems)
        | _ -> Error "The parameters must be a JSON object"

    let private inputJson (f: Provenance.FileFacts) =
        Json.Object [ "name", Json.String f.Name
                      "sha256", Json.String f.Sha256
                      "lastModified", time f.LastModified
                      "rows", Json.int f.Rows
                      "skipped", Json.int f.Skipped
                      "decimalCommaRows", Json.int f.CommaRows ]

    /// RR, RC, R and C from a print's name, like (1, 2, 1, 1)
    let private region (name: string) =
        name.Trim('(', ')').Split(',')
        |> Array.map (fun s -> Json.int (Int32.Parse(s.Trim(), invariant)))
        |> List.ofArray

    let private axis (summary: float []) (threeSigma: float) =
        Json.Object [ "summaryUm",
                      (if summary.Length = 0 then
                           Json.Null
                       else
                           Json.Array(summary |> Array.map Json.number |> List.ofArray))
                      "threeSigmaUm", Json.number threeSigma ]

    /// The warnings of a run: those of Provenance.warnings, then the tool's disagreement
    let warnings (r: Run) =
        let disagree =
            Provenance.disagreements (float r.Parameters.ThresholdX) (float r.Parameters.ThresholdY) r.Checks

        [| yield! Provenance.warnings r.Files r.Checks
           match Provenance.disagreementWarning disagree with
           | null -> ()
           | message -> Provenance.ToolVerdictDiffers, message |]

    /// <summary>
    /// The result of a run. Errors are in µm, yields in percent of the rows read, rotation in
    /// µrad, scale in ppm and angles in degrees. Every number is rounded to 6 decimals, and a
    /// number that can't be computed is null. summaryUm is the minimum, lower quartile, median,
    /// upper quartile and maximum of the passing errors. The placement numbers are the Quality
    /// tab's, at the print parameters.
    /// </summary>
    let result (r: Run) (appVersion: string) (generatedAt: DateTimeOffset) =
        let res = r.Result
        let toolFailedPassed, toolPassedFailed =
            Provenance.disagreements (float r.Parameters.ThresholdX) (float r.Parameters.ThresholdY) r.Checks

        Json.Object [ "schema", Json.String ResultSchema
                      "schemaVersion", Json.String SchemaVersion
                      "analysisDefinition", Json.int Provenance.AnalysisDefinition
                      "generatedAt", time generatedAt
                      "app", Json.Object [ "name", Json.String "XferSuite"; "version", Json.String appVersion ]
                      "inputs", Json.Array(r.Files |> Array.map inputJson |> List.ofArray)
                      "parameters", parametersJson r.Parameters
                      "totals",
                      Json.Object [ "rows", Json.int res.Raw.Length
                                    "pass", Json.int res.Pass.Length
                                    "fail", Json.int res.Fail.Length
                                    "missing", Json.int res.Missing.Length
                                    "functionalYieldPct", percent res.Pass.Length res.Raw.Length
                                    "printYieldPct", percent (res.Pass.Length + res.Fail.Length) res.Raw.Length
                                    "x", Json.Object [ "medianUm", Json.number res.XMedian; "threeSigmaUm", Json.number res.X3Sigma ]
                                    "y", Json.Object [ "medianUm", Json.number res.YMedian; "threeSigmaUm", Json.number res.Y3Sigma ] ]
                      "toolVerdict",
                      Json.Object [ "pass", Json.int r.Checks.ToolPass
                                    "fail", Json.int r.Checks.ToolFail
                                    "failedButPassed", Json.int toolFailedPassed
                                    "passedButFailed", Json.int toolPassedFailed ]
                      "checks",
                      Json.Object [ "duplicateRows", Json.int r.Checks.DuplicateRows
                                    "duplicateSites", Json.int r.Checks.DuplicateSites
                                    "usualPrintRows", Json.int r.Checks.UsualPrintRows
                                    "unknownTokenRows", Json.int r.Checks.UnknownTokenRows ]
                      "prints",
                      Json.Array [ for i, p in Array.indexed res.Prints ->
                                       let s = r.PrintStats.Summaries.[i]

                                       Json.Object [ "index", Json.int p.Number
                                                     "region", Json.Array(region p.Name)
                                                     "rows", Json.int p.Rows
                                                     "pass", Json.int p.PassCount
                                                     "functionalYieldPct", percent p.PassCount p.Rows
                                                     "x", axis p.XSummary p.X3Sigma
                                                     "y", axis p.YSummary p.Y3Sigma
                                                     "placement",
                                                     Json.Object [ "rotationUrad", Json.number s.Rotation
                                                                   "scalePpm", Json.number s.Scale
                                                                   "majorAxisDeg", Json.number s.MajorAxisAngle
                                                                   "residualX3SigmaUm", Json.number s.ResidualX3Sigma
                                                                   "residualY3SigmaUm", Json.number s.ResidualY3Sigma
                                                                   "residualRotationUrad",
                                                                   (match r.PrintStats.ResidualRotation with
                                                                    | null -> Json.Null
                                                                    | rotations -> Json.number rotations.[i]) ] ] ]
                      "warnings", Json.Array(warnings r |> Array.map warningJson |> List.ofArray) ]

    /// The result of a run as JSON text, with a line end after it
    let resultText (r: Run) (appVersion: string) (generatedAt: DateTimeOffset) =
        Json.write (result r appVersion generatedAt) + "\n"

    /// <summary>
    /// Where a stored result differs from the same result computed again, as Json.differences
    /// lists them. What only says when or by what it was made is left out: generatedAt, app and
    /// each input's lastModified, which copying or checking out a file changes. So are fields
    /// the stored result has that this version doesn't write, from a newer minor version.
    /// </summary>
    let differences (stored: Json.Value) (recomputed: Json.Value) =
        let withoutTimes (v: Json.Value) =
            match v with
            | Json.Object fields ->
                Json.Object [ for name, item in fields do
                                  match name, item with
                                  | ("generatedAt" | "app"), _ -> ()
                                  | "inputs", Json.Array inputs ->
                                      name,
                                      Json.Array [ for input in inputs ->
                                                       match input with
                                                       | Json.Object f -> Json.Object(f |> List.filter (fun (n, _) -> n <> "lastModified"))
                                                       | _ -> input ]
                                  | _ -> name, item ]
            | _ -> v

        // The stored value, without the object fields the recomputed one doesn't have
        let rec known (shape: Json.Value) (v: Json.Value) =
            match shape, v with
            | Json.Object _, Json.Object fields ->
                Json.Object [ for name, item in fields do
                                  match Json.field name shape with
                                  | Some s -> name, known s item
                                  | None -> () ]
            | Json.Array shapes, Json.Array items ->
                Json.Array(items |> List.mapi (fun i item -> List.tryItem i shapes |> Option.fold (fun x s -> known s x) item))
            | _ -> v

        let r = withoutTimes recomputed
        Json.differences (known r (withoutTimes stored)) r

    /// <summary>
    /// The checks of files, without analysis: the facts of each, the checks, the tool's verdict
    /// and the warnings that don't depend on parameters
    /// </summary>
    let validation (files: Provenance.FileFacts []) (checks: Provenance.Checks) =
        Json.Object [ "schema", Json.String ValidationSchema
                      "schemaVersion", Json.String SchemaVersion
                      "inputs", Json.Array(files |> Array.map inputJson |> List.ofArray)
                      "checks",
                      Json.Object [ "rows", Json.int checks.Rows
                                    "duplicateRows", Json.int checks.DuplicateRows
                                    "duplicateSites", Json.int checks.DuplicateSites
                                    "usualPrintRows", Json.int checks.UsualPrintRows
                                    "oddPrints",
                                    Json.Array [ for name, rows in checks.OddPrints ->
                                                     Json.Object [ "region", Json.Array(region name); "rows", Json.int rows ] ]
                                    "unknownTokenRows", Json.int checks.UnknownTokenRows ]
                      "toolVerdict", Json.Object [ "pass", Json.int checks.ToolPass; "fail", Json.int checks.ToolFail ]
                      "warnings", Json.Array(Provenance.warnings files checks |> Array.map warningJson |> List.ofArray) ]

    /// <summary>
    /// An error in the shape every command line error has. The code is a stable string, and
    /// file and line are left out when there are none.
    /// </summary>
    let error (code: string) (message: string) (file: string) (line: int option) =
        Json.Object [ "schema", Json.String ErrorSchema
                      "schemaVersion", Json.String SchemaVersion
                      "code", Json.String code
                      "message", Json.String message
                      if not (isNull file) then "file", Json.String file
                      match line with
                      | Some n -> "line", Json.int n
                      | None -> () ]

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

    type Source =
        { R1C1: Vec
          Regions: Grid
          RegionPitch: Vec
          Clusters: Grid
          ClusterPitch: Vec
          ChipletPitch: Vec }

    type Target =
        { R1C1: Vec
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
          /// Wafer diameters in mm, when the recipe gives them
          SourceWaferSize: float option
          TargetWaferSize: float option
          Source: Source
          Target: Target
          Stamp: Stamp
          Clean: Clean }

    /// The cleaning tape zone
    type Tape =
        { /// Corner with the largest X and Y
          Origin: Vec
          /// Length along X and width along Y
          Size: Vec }

    /// The parts of XferPrintConfig.xml the simulation draws. A part the config doesn't have,
    /// or can't be read, is None and explained in Problems.
    type Tool =
        { Name: string
          SourceWafer: Vec option
          TargetWafer: Vec option
          SourceDiameter: float
          TargetDiameter: float
          StageRange: Vec option
          Tape: Tape option
          Problems: string list }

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
          /// For repair maps, the device in the print site to print, counted in stamp posts;
          /// 1, 1 otherwise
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
              Regions = gridOf source "SourceXRegions" "SourceYRegions"
              RegionPitch = vecOf source "SourceXRegionsPitch" "SourceYRegionsPitch"
              Clusters = gridOf source "SourceXClusters" "SourceYClusters"
              ClusterPitch = vecOf source "SourceXClusterPitch" "SourceYClusterPitch"
              ChipletPitch = vecOf source "SourceXChipletPitch" "SourceYChipletPitch" }

        // Older recipes don't have the wafer sizes, and a zero means none was chosen
        let waferSize name =
            optionalElement recipe name
            |> Option.bind (fun v ->
                match Double.TryParse(v.Trim(), NumberStyles.Float, invariant) with
                | true, d when d > 0.0 -> Some d
                | _ -> None)

        let cleanVec xName yName (fallback: Vec) =
            vec (numOr fallback.X clean xName) (numOr fallback.Y clean yName)

        { Name = (element recipe "Name").Value
          AutoClean = flag recipe "RecipeAutoCleanEnable"
          SourceWaferSize = waferSize "SourceWaferSize"
          TargetWaferSize = waferSize "TargetWaferSize"
          Source = sourceData
          Target =
            { R1C1 = vecOf target "TargetR1C1XPosGlobal" "TargetR1C1YPosGlobal"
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

        let read name =
            match optionalElement c name with
            | None -> Error(sprintf "no %s" name)
            | Some v ->
                try
                    Ok(parseFloat name v)
                with _ ->
                    Error(sprintf "%s \"%s\", which isn't a number" name (v.Trim()))

        let errors results =
            results
            |> List.choose (function
                | Error e -> Some e
                | Ok _ -> None)
            |> String.concat " and "

        let pair xName yName =
            match read xName, read yName with
            | Ok x, Ok y -> Ok(vec x y)
            | x, y -> Error(errors [ x; y ])

        let problems = ResizeArray<string>()

        let part consequence result =
            match result with
            | Ok v -> Some v
            | Error e ->
                problems.Add(sprintf "The tool config has %s, so %s" e consequence)
                None

        // A missing size falls back without a problem: some configs don't give each wafer's
        // size, only the chuck leveling wafer's
        let size name fallback what =
            match optionalElement c name with
            | None -> fallback
            | Some _ ->
                read name
                |> part (sprintf "%s is drawn %g mm across" what fallback)
                |> Option.defaultValue fallback

        let waferSize = size "ChuckLevelWaferDiameter" 150.0 "a wafer without its own size"

        let tape =
            match pair "CleanTapeOriginX" "CleanTapeOriginY", pair "CleanTapeZoneLength" "CleanTapeZoneWidth" with
            | Ok origin, Ok size -> Ok { Origin = origin; Size = size }
            | origin, size -> Error(errors [ origin; size ])

        { Name = optionalElement c "Printer" |> Option.defaultValue ""
          SourceWafer = pair "SourceWaferOriginX" "SourceWaferOriginY" |> part "the source wafer isn't drawn"
          TargetWafer = pair "TargetWaferOriginX" "TargetWaferOriginY" |> part "the target wafer isn't drawn"
          SourceDiameter = size "SourceWaferSize" waferSize "the source wafer"
          TargetDiameter = size "TargetWaferSize" waferSize "the target wafer"
          StageRange = pair "MaxStageRangeX" "MaxStageRangeY" |> part "positions aren't checked against the stage range"
          Tape = tape |> part "auto cleans can't be placed and cleans aren't checked against the tape"
          Problems = List.ofSeq problems }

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
                        // A row may leave the clean site blank to use the recipe's auto clean
                        match get "cr", get "cc", get "ci" with
                        | Some r, Some c, Some i -> Some { Row = r; Col = c; Index = i }
                        | _ -> None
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
    let private toStage (r1c1: Vec) (offset: Vec) = vec (r1c1.X - offset.X) (r1c1.Y - offset.Y)

    let private cellOffset (pitch: Vec) row col =
        vec (float (col - 1) * pitch.X) (float (row - 1) * pitch.Y)

    let private add (a: Vec) (b: Vec) = vec (a.X + b.X) (a.Y + b.Y)

    /// Stage position of a pick: the stamp's center when it picks
    let pickPosition (r: Recipe) (p: Pick) =
        let s = r.Source

        add (cellOffset s.RegionPitch p.RegionRow p.RegionCol) (cellOffset s.ClusterPitch p.Row p.Col)
        |> add (indexOffset (indexGrid r.Stamp.PostPitch s.ChipletPitch) s.ChipletPitch p.Index)
        |> toStage s.R1C1

    /// Stage position of a print: the stamp's center when it prints
    let printPosition (r: Recipe) (p: Place) =
        let t = r.Target

        add (cellOffset t.ClusterPitch p.RegionRow p.RegionCol) (cellOffset t.PrintPitch p.Row p.Col)
        |> add (cellOffset r.Stamp.PostPitch p.StampRow p.StampCol)
        |> toStage t.R1C1

    /// Size of one clean site, and the pitch its index steps by
    let cleanCell (r: Recipe) =
        if r.Clean.Custom then
            r.Clean.ClusterPitch, r.Clean.ChipletPitch
        else
            stampSize r, r.Source.ChipletPitch

    /// Stage position of a clean: the middle of its site on the tape, which starts at the
    /// recipe's clean origin
    let cleanPosition (r: Recipe) (c: CleanSite) =
        let cell, chipletPitch = cleanCell r

        add (cellOffset cell c.Row c.Col) (indexOffset (indexGrid r.Stamp.PostPitch chipletPitch) chipletPitch c.Index)
        |> add (vec (cell.X / 2.0) (cell.Y / 2.0))
        |> toStage r.Clean.Origin

    /// Centers of the stamp's posts with the stage at a position. Later post columns and rows
    /// are at lower stage positions, like the features they pick and print.
    let postCenters (r: Recipe) (p: Vec) =
        let size = stampSize r
        let pitch = r.Stamp.PostPitch
        let first = vec (p.X + size.X / 2.0 - pitch.X / 2.0) (p.Y + size.Y / 2.0 - pitch.Y / 2.0)

        [| for row in 0 .. r.Stamp.Posts.Rows - 1 do
               for col in 0 .. r.Stamp.Posts.Cols - 1 do
                   yield vec (first.X - float col * pitch.X) (first.Y - float row * pitch.Y) |]

    /// Where a print puts devices: its print site's stage position and the centers of the
    /// devices it fills. A normal print fills a device under every post. A repair print moves
    /// the stamp by whole post pitches, so that its first post lands on the site's device at the
    /// map's stamp row and column, and fills only that device.
    let printedDevices (r: Recipe) (p: Place) =
        let site = printPosition r { p with StampRow = 1; StampCol = 1 }
        let devices = postCenters r site

        if p.StampRow = 1 && p.StampCol = 1 then
            site, devices
        elif p.StampRow >= 1 && p.StampRow <= r.Stamp.Posts.Rows
             && p.StampCol >= 1 && p.StampCol <= r.Stamp.Posts.Cols then
            site, [| devices.[(p.StampRow - 1) * r.Stamp.Posts.Cols + p.StampCol - 1] |]
        else
            site, [||]

    /// Every chiplet the stamp can pick from a source cluster, with the index that picks it
    let clusterChiplets (r: Recipe) (regionRow: int) (regionCol: int) (row: int) (col: int) =
        let pitch = r.Source.ChipletPitch
        let g = indexGrid r.Stamp.PostPitch pitch

        let first =
            pickPosition
                r
                { RegionRow = regionRow
                  RegionCol = regionCol
                  Row = row
                  Col = col
                  Index = 1 }

        [| for post in postCenters r first do
               for index in 1 .. g.Cols * g.Rows do
                   let o = indexOffset g pitch index
                   yield vec (post.X - o.X) (post.Y - o.Y), index |]

    /// Width and height of the chiplets one pick takes, one under each post. They are
    /// centered on the pick position.
    let pickedSize (r: Recipe) =
        let pitch = r.Stamp.PostPitch
        let chiplet = r.Source.ChipletPitch

        vec
            (float (r.Stamp.Posts.Cols - 1) * pitch.X + chiplet.X)
            (float (r.Stamp.Posts.Rows - 1) * pitch.Y + chiplet.Y)

    /// Center of a source cluster's chiplets. Later indices pick at lower stage positions, so
    /// it is past the index 1 pick position by half the chiplets each post steps over.
    let clusterCenter (r: Recipe) (regionRow: int) (regionCol: int) (row: int) (col: int) =
        let pitch = r.Source.ChipletPitch
        let g = indexGrid r.Stamp.PostPitch pitch

        let first =
            pickPosition
                r
                { RegionRow = regionRow
                  RegionCol = regionCol
                  Row = row
                  Col = col
                  Index = 1 }

        vec (first.X - float (g.Cols - 1) * pitch.X / 2.0) (first.Y - float (g.Rows - 1) * pitch.Y / 2.0)

    /// The source clusters a recipe can pick from, each location once. A recipe can set up its
    /// regions and clusters with the same pitch so either can name a location, which would
    /// otherwise stack their outlines on top of each other.
    let sourceClusters (r: Recipe) : Pick list =
        let s = r.Source
        let seen = Collections.Generic.HashSet<int64 * int64>()
        let key (v: Vec) = int64 (Math.Round(v.X * 1e4)), int64 (Math.Round(v.Y * 1e4))

        [ for rr in 1 .. s.Regions.Rows do
              for rc in 1 .. s.Regions.Cols do
                  for row in 1 .. s.Clusters.Rows do
                      for col in 1 .. s.Clusters.Cols do
                          let p =
                              { RegionRow = rr
                                RegionCol = rc
                                Row = row
                                Col = col
                                Index = 1 }

                          if seen.Add(key (pickPosition r p)) then
                              yield p ]

    /// Clean sites that fit on the tape past the recipe's clean origin, and cleans per site
    type TapeLayout = { Sites: Grid; Indices: int }

    /// Counts the clean sites on the tape as XferPrint's cleaning tape does, or explains why it
    /// can't. XferPrint divides the whole tape zone by the clean cluster pitch, or by a stamp
    /// with one more post each way, and rounds to the nearest whole site. It doesn't check that
    /// the sites fit past the recipe's clean origin: cleans that don't fit are flagged by print.
    let tapeLayout (r: Recipe) (tape: Tape) : Result<TapeLayout, string> =
        let chipletPitch = snd (cleanCell r)
        let pitch = r.Stamp.PostPitch

        let site =
            if r.Clean.Custom then
                r.Clean.ClusterPitch
            else
                vec (float (r.Stamp.Posts.Cols + 1) * pitch.X) (float (r.Stamp.Posts.Rows + 1) * pitch.Y)

        let count (space: float) (size: float) =
            if size > 0.0 then int (Math.Round(space / size)) else 0

        let indices =
            if chipletPitch.X > 0.0 && chipletPitch.Y > 0.0 then
                int (Math.Round(pitch.X / chipletPitch.X * (pitch.Y / chipletPitch.Y)))
            else
                0

        let cols = count tape.Size.X site.X
        let rows = count tape.Size.Y site.Y

        if cols < 1 then
            Error "The cleaning tape zone is too short for XferPrint to place a clean site along it"
        elif rows < 1 then
            Error "The cleaning tape zone is too narrow for XferPrint to place a clean site across it"
        elif indices < 1 then
            Error "The recipe's clean chiplet pitch leaves no clean index under a stamp post"
        else
            Ok
                { Sites = { Cols = cols; Rows = rows }
                  Indices = indices }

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
        match tool |> Option.bind (fun t -> t.StageRange) with
        | Some range when p.X < 0.0 || p.Y < 0.0 || p.X > range.X || p.Y > range.Y ->
            Some(sprintf "%s position %.3f, %.3f is outside the stage range" what p.X p.Y)
        | _ -> None

    /// A clean with any of the stamp's posts off the cleaning tape. Each post takes up its
    /// pitch, so together they cover the stamp's footprint.
    let private offTape (r: Recipe) (tool: Tool option) (site: CleanSite, p: Vec) =
        match tool |> Option.bind (fun t -> t.Tape) with
        | Some tape ->
            let size = stampSize r
            let half = vec (size.X / 2.0) (size.Y / 2.0)

            if p.X - half.X < tape.Origin.X - tape.Size.X - 1e-9
               || p.Y - half.Y < tape.Origin.Y - tape.Size.Y - 1e-9
               || p.X + half.X > tape.Origin.X + 1e-9
               || p.Y + half.Y > tape.Origin.Y + 1e-9 then
                Some(sprintf "Clean %d,%d:%d puts stamp posts off the cleaning tape" site.Row site.Col site.Index)
            else
                None
        | None -> None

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
          outside "Print column" t.Place.Col r.Target.Prints.Cols
          outside "Print stamp row" t.Place.StampRow r.Stamp.Posts.Rows
          outside "Print stamp column" t.Place.StampCol r.Stamp.Posts.Cols ]
        |> List.choose id

    /// Every print of a map in run order, loops included. Returns the steps and any
    /// warnings about the whole run.
    let simulate (r: Recipe) (tool: Tool option) (map: TransferMap) : Step [] * string list =
        let n = map.Transfers.Length

        let transfers =
            Array.init (n * max 1 map.LoopCount) (fun i -> map.Transfers.[i % n])

        // As in XferPrint's TRANSFER programs: with cleaning on, the stamp is cleaned after the
        // first print and then after every AutoCleanFreq prints, whether the map gives the site
        let freq = r.Clean.Frequency
        let cleans i = r.AutoClean && i % freq = 0

        let needsAuto =
            transfers
            |> Array.indexed
            |> Array.exists (fun (i, t) -> cleans i && t.Clean.IsNone)

        // The tape is indexed by print number, so it needs the layout even when the map gives every site
        let layout, runWarnings =
            match r.AutoClean, needsAuto, tool with
            | false, _, _ -> None, []
            | true, _, Some { Tape = Some tape } ->
                match tapeLayout r tape with
                | Ok l -> Some l, []
                | Error e -> None, (if needsAuto then [ e ] else [])
            | true, false, _ -> None, []
            | true, true, None -> None, [ "Open the tool's config file to place auto cleans" ]
            // The tool's problems already say when it has no tape
            | true, true, Some _ -> None, []

        let first = if r.Clean.StartWithClean then 1 else 0

        // The auto clean number for each print, as XferPrint's run program numbers them. Each
        // print counts with one clean per print. Otherwise the number moves on after an
        // auto-cleaned print whose number is a multiple of the frequency.
        let autoNumber =
            if freq = 1 then
                Array.init transfers.Length (fun i -> i + first)
            else
                transfers
                |> Array.mapi (fun j t -> if t.Clean.IsNone && (j + 1) % freq = 0 then 1 else 0)
                |> Array.scan (+) first

        // XferPrint flags an index after a clean whose print number lands on the tape's last
        // site, and indexes before the next print
        let indexedBefore i =
            match layout with
            | Some l when i > 0 && cleans (i - 1) ->
                let capacity = tapeCapacity l
                (i - 1 + first) % capacity = capacity - 1
            | _ -> false

        // Warns when an earlier print in the same pass through the map used the same chiplet or
        // print site. A loop runs the map again on a full source and an empty target, so a site
        // is only used for the rest of its own loop.
        let usedBefore (key: Transfer -> 'K) (describe: 'K -> string) (verb: string) =
            let first =
                map.Transfers
                |> Array.mapi (fun j t -> key t, j)
                |> Array.distinctBy fst
                |> dict

            fun i (t: Transfer) ->
                let j = first.[key t]

                if j < i % n then
                    Some(sprintf "%s was already %s by print %d" (describe (key t)) verb (i - i % n + j + 1))
                else
                    None

        let pickedBefore =
            usedBefore (fun t -> t.Pick) (fun p ->
                sprintf "Pick %d,%d,%d,%d:%d" p.RegionRow p.RegionCol p.Row p.Col p.Index) "picked"

        let printedBefore =
            usedBefore (fun t -> t.Place) (fun p ->
                sprintf "Print %d,%d,%d,%d%s" p.RegionRow p.RegionCol p.Row p.Col
                    (if p.StampRow = 1 && p.StampCol = 1 then "" else sprintf " post %d,%d" p.StampRow p.StampCol)) "printed"

        let sites =
            transfers
            |> Array.mapi (fun i t ->
                match cleans i, t.Clean, layout with
                | false, _, _ -> None
                | true, Some c, _ -> Some c
                | true, None, Some l -> Some(autoCleanSite l autoNumber.[i])
                | true, None, None -> None)

        // Flags a clean site from the map that isn't under a post or on the tape's sites
        let mapCleanWarnings i (t: Transfer) =
            match cleans i, t.Clean with
            | true, Some c ->
                let g = indexGrid r.Stamp.PostPitch (snd (cleanCell r))

                let sites =
                    match layout with
                    | Some l -> [ outside "Clean row" c.Row l.Sites.Rows; outside "Clean column" c.Col l.Sites.Cols ]
                    | None -> []

                sites @ [ outside "Clean index" c.Index (g.Cols * g.Rows) ] |> List.choose id
            | _ -> []

        // Flags a clean on a site that an earlier clean used since the tape was last indexed.
        // Without the tape layout, when the tape is indexed isn't known, so reuse isn't checked.
        let cleanedBefore =
            let lastUse = Collections.Generic.Dictionary<CleanSite, int>()

            sites
            |> Array.mapi (fun i site ->
                if indexedBefore i then lastUse.Clear()

                match site with
                | Some c when layout.IsSome ->
                    let warning =
                        match lastUse.TryGetValue c with
                        | true, j ->
                            Some(
                                sprintf "Clean %d,%d:%d was already used by print %d, and the tape hasn't been indexed since"
                                    c.Row c.Col c.Index (j + 1)
                            )
                        | _ -> None

                    lastUse.[c] <- i
                    warning
                | _ -> None)

        let steps =
            transfers
            |> Array.mapi (fun i t ->
                let site = sites.[i]
                let pick = pickPosition r t.Pick
                let print = printPosition r t.Place
                let clean = site |> Option.map (fun c -> c, cleanPosition r c)

                { Number = i + 1
                  Transfer = t
                  Pick = pick
                  Print = print
                  Clean = clean
                  TapeIndexed = indexedBefore i
                  Warnings =
                    transferWarnings r t
                    @ mapCleanWarnings i t
                    @ ([ pickedBefore i t
                         printedBefore i t
                         outOfStage tool "Pick" pick
                         outOfStage tool "Print" print
                         clean |> Option.bind (snd >> outOfStage tool "Clean")
                         clean |> Option.bind (offTape r tool)
                         cleanedBefore.[i] ]
                       |> List.choose id) })

        let toolProblems =
            tool |> Option.map (fun t -> t.Problems) |> Option.defaultValue []

        steps, toolProblems @ runWarnings
