/// Builders for synthetic Inlinepositions files and positions
module XferHelper.Tests.TestData

open System
open System.IO
open XferHelper

/// One row of a normal-format file: print RR RC R C, stamp SR SC, errors in mm
let normalLine num x y (rr, rc, r, c) (sr, sc) xe ye yld aln ae =
    String.Join(
        "\t",
        [| "1"; string num; string x; string y
           string rr; string rc; string r; string c
           string sr; string sc
           string xe; string ye; yld; aln; string ae |]
    )

/// One row of a single-format file: no target columns
let singleLine num x y (sr, sc) xe ye yld aln ae =
    String.Join(
        "\t",
        [| "1"; string num; string x; string y
           string sr; string sc
           string xe; string ye; yld; aln; string ae |]
    )

/// Writes lines to a new temp file and returns its path
let tempFile (lines: string seq) =
    let path = Path.Combine(Path.GetTempPath(), sprintf "xferhelper-tests-%s.txt" (Guid.NewGuid().ToString("N")))
    File.WriteAllLines(path, lines)
    path

/// Runs f on a temp file holding lines, then deletes it
let withFile (lines: string seq) f =
    let path = tempFile lines

    try
        f path
    finally
        File.Delete path

/// A position in print (1,1,1,1) with the given location (mm) and errors (mm)
let position x y xe ye : Metro.Position =
    { Num = 1
      X = x
      Y = y
      RR = 1
      RC = 1
      R = 1
      C = 1
      SR = 1
      SC = 1
      XE = xe
      YE = ye
      Yld = "PASS"
      Aln = "PASS"
      AE = 0.0
      TargetScore = nan
      TargetContrast = nan
      SourceScore = nan
      SourceContrast = nan }
