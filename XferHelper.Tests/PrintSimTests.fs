module XferHelper.Tests.PrintSimTests

open System
open System.Globalization
open System.Threading
open System.Xml.Linq
open Xunit
open XferHelper
open XferHelper.PrintSim

/// Recipe values that tests can override by element name
let recipeValues =
    [ "Name", "Test"
      "RecipeAutoCleanEnable", "1"
      "SourceWaferSize", null
      "TargetWaferSize", null
      "SourceR1C1XPosGlobal", "100"
      "SourceR1C1YPosGlobal", "200"
      "SourceAlpha", "0"
      "SourceXRegions", "2"
      "SourceYRegions", "2"
      "SourceXRegionsPitch", "20"
      "SourceYRegionsPitch", "30"
      "SourceXClusters", "3"
      "SourceYClusters", "3"
      "SourceXClusterPitch", "5"
      "SourceYClusterPitch", "6"
      "SourceXChipletPitch", "0.1"
      "SourceYChipletPitch", "0.05"
      "TargetR1C1XPosGlobal", "300"
      "TargetR1C1YPosGlobal", "250"
      "TargetAlpha", "0"
      "TargetXClusters", "4"
      "TargetYClusters", "4"
      "TargetXClusterPitch", "30"
      "TargetYClusterPitch", "30"
      "TargetXPrints", "2"
      "TargetYPrints", "2"
      "TargetXPrintPitch", "10"
      "TargetYPrintPitch", "10"
      "StampXPosts", "10"
      "StampYPosts", "5"
      "StampXPostPitch", "0.2"
      "StampYPostPitch", "0.1"
      "CleanXOrigin", "280"
      "CleanYOrigin", "80"
      "CleanXClusterPitch", "4"
      "CleanYClusterPitch", "3"
      "CleanXChipletPitch", "0.05"
      "CleanYChipletPitch", "0.05"
      "AutoCleanFreq", "1"
      "CustomClean", "false"
      "StartRecipeClean", "false" ]

let private sections =
    [ "Recipe", [ "Name"; "RecipeAutoCleanEnable"; "SourceWaferSize"; "TargetWaferSize" ]
      "Source",
      [ "SourceR1C1XPosGlobal"; "SourceR1C1YPosGlobal"; "SourceAlpha"
        "SourceXRegions"; "SourceYRegions"; "SourceXRegionsPitch"; "SourceYRegionsPitch"
        "SourceXClusters"; "SourceYClusters"; "SourceXClusterPitch"; "SourceYClusterPitch"
        "SourceXChipletPitch"; "SourceYChipletPitch" ]
      "Target",
      [ "TargetR1C1XPosGlobal"; "TargetR1C1YPosGlobal"; "TargetAlpha"
        "TargetXClusters"; "TargetYClusters"; "TargetXClusterPitch"; "TargetYClusterPitch"
        "TargetXPrints"; "TargetYPrints"; "TargetXPrintPitch"; "TargetYPrintPitch" ]
      "Stamp", [ "StampXPosts"; "StampYPosts"; "StampXPostPitch"; "StampYPostPitch" ]
      "Clean",
      [ "CleanXOrigin"; "CleanYOrigin"; "CleanXClusterPitch"; "CleanYClusterPitch"
        "CleanXChipletPitch"; "CleanYChipletPitch"; "AutoCleanFreq"; "CustomClean"; "StartRecipeClean" ] ]

/// An .xrec document with the default values, overridden by name. A value of null leaves the element out.
let recipeDoc (overrides: (string * string) list) =
    let values = Map.ofList (recipeValues @ overrides)

    XDocument(
        XElement(
            XName.Get "ProcessParameters",
            sections
            |> List.map (fun (section, names) ->
                XElement(
                    XName.Get section,
                    names
                    |> List.filter (fun n -> not (isNull values.[n]))
                    |> List.map (fun n -> XElement(XName.Get n, values.[n]))
                )
            )
        )
    )

let recipeWith overrides = parseRecipe (recipeDoc overrides)
let recipe = recipeWith []

let tool: Tool =
    { Name = "Test tool"
      SourceWafer = Some(vec 140.0 300.0)
      TargetWafer = Some(vec 360.0 300.0)
      SourceDiameter = 150.0
      TargetDiameter = 150.0
      StageRange = Some(vec 500.0 500.0)
      Tape = Some { Origin = vec 280.0 80.0; Size = vec 6.0 1.0 }
      Problems = [] }

let tape = tool.Tape.Value

let pick rr rc r c i : Pick =
    { RegionRow = rr
      RegionCol = rc
      Row = r
      Col = c
      Index = i }

let place rr rc r c : Place =
    { RegionRow = rr
      RegionCol = rc
      Row = r
      Col = c
      StampRow = 1
      StampCol = 1 }

let transfer id clean : Transfer =
    { Id = id
      Pick = pick 1 1 1 1 1
      Place = place 1 1 1 1
      Clean = clean }

let mapOf transfers loops = { Transfers = transfers; LoopCount = loops }

let cleanWarnings (s: Step) =
    s.Warnings |> List.filter (fun w -> w.StartsWith "Clean")

let assertVec (expected: Vec) (actual: Vec) =
    Assert.Equal(expected.X, actual.X, 9)
    Assert.Equal(expected.Y, actual.Y, 9)

[<Fact>]
let ``reads recipe numbers the same whatever the regional settings`` () =
    let culture = Thread.CurrentThread.CurrentCulture

    try
        Thread.CurrentThread.CurrentCulture <- CultureInfo("de-DE")
        let r = recipeWith [ "SourceXChipletPitch", "0.125" ]
        Assert.Equal(0.125, r.Source.ChipletPitch.X)
    finally
        Thread.CurrentThread.CurrentCulture <- culture

[<Fact>]
let ``reads True and 1 as on`` () =
    let r = recipeWith [ "RecipeAutoCleanEnable", "True"; "CustomClean", "1" ]
    Assert.True r.AutoClean
    Assert.True r.Clean.Custom
    Assert.False (recipeWith [ "RecipeAutoCleanEnable", "0" ]).AutoClean

[<Fact>]
let ``a missing recipe value is named in the error`` () =
    let ex =
        Assert.ThrowsAny<exn>(fun () -> recipeWith [ "StampXPosts", null ] |> ignore)

    Assert.Contains("StampXPosts", ex.Message)

[<Fact>]
let ``old recipes without clean settings still load`` () =
    let r =
        recipeWith [ "AutoCleanFreq", null
                     "CleanXChipletPitch", null
                     "StartRecipeClean", null ]

    Assert.Equal(1, r.Clean.Frequency)
    Assert.Equal(r.Source.ChipletPitch, r.Clean.ChipletPitch)
    Assert.False r.Clean.StartWithClean

[<Fact>]
let ``other XML files are not recipes`` () =
    let ex =
        Assert.ThrowsAny<exn>(fun () -> parseRecipe (XDocument.Parse "<config />") |> ignore)

    Assert.Equal("Not an XferPrint recipe", ex.Message)

[<Fact>]
let ``reads the tool layout from the config file`` () =
    let doc =
        XDocument.Parse
            "<config><Printer>P1</Printer><SourceWaferOriginX>1</SourceWaferOriginX><SourceWaferOriginY>2</SourceWaferOriginY>\
             <TargetWaferOriginX>3</TargetWaferOriginX><TargetWaferOriginY>4</TargetWaferOriginY>\
             <SourceWaferSize>100</SourceWaferSize><TargetWaferSize>150</TargetWaferSize>\
             <MaxStageRangeX>500</MaxStageRangeX><MaxStageRangeY>450</MaxStageRangeY>\
             <CleanTapeOriginX>300</CleanTapeOriginX><CleanTapeOriginY>85</CleanTapeOriginY>\
             <CleanTapeZoneLength>70</CleanTapeZoneLength><CleanTapeZoneWidth>60</CleanTapeZoneWidth></config>"

    let t = parseTool doc
    Assert.Equal("P1", t.Name)
    assertVec (vec 3.0 4.0) t.TargetWafer.Value
    assertVec (vec 500.0 450.0) t.StageRange.Value
    assertVec (vec 70.0 60.0) t.Tape.Value.Size
    Assert.Empty t.Problems

[<Fact>]
let ``a config missing parts still opens and says what's missing`` () =
    let t =
        parseTool (
            XDocument.Parse
                "<config><SourceWaferOriginX>1</SourceWaferOriginX><SourceWaferOriginY>2</SourceWaferOriginY>\
                 <MaxStageRangeX>500</MaxStageRangeX><MaxStageRangeY>lots</MaxStageRangeY>\
                 <CleanTapeOriginX>300</CleanTapeOriginX><CleanTapeOriginY>85</CleanTapeOriginY>\
                 <CleanTapeZoneLength>70</CleanTapeZoneLength></config>"
        )

    assertVec (vec 1.0 2.0) t.SourceWafer.Value
    Assert.Equal(None, t.TargetWafer)
    Assert.Equal(None, t.StageRange)
    Assert.Equal(None, t.Tape)

    Assert.Equal<string list>(
        [ "The tool config has no TargetWaferOriginX and no TargetWaferOriginY, so the target wafer isn't drawn"
          "The tool config has MaxStageRangeY \"lots\", which isn't a number, so positions aren't checked against the stage range"
          "The tool config has no CleanTapeZoneWidth, so auto cleans can't be placed and cleans aren't checked against the tape" ],
        t.Problems
    )

    let _, warnings = simulate recipe (Some t) (mapOf [| transfer 1 None |] 1)
    Assert.Equal<string list>(t.Problems, warnings)

[<Fact>]
let ``a config without wafer sizes uses the chuck leveling wafer`` () =
    let config (extra: string) =
        XDocument.Parse(
            "<config><SourceWaferOriginX>1</SourceWaferOriginX><SourceWaferOriginY>2</SourceWaferOriginY>\
             <TargetWaferOriginX>3</TargetWaferOriginX><TargetWaferOriginY>4</TargetWaferOriginY>\
             <MaxStageRangeX>500</MaxStageRangeX><MaxStageRangeY>450</MaxStageRangeY>\
             <CleanTapeOriginX>300</CleanTapeOriginX><CleanTapeOriginY>85</CleanTapeOriginY>\
             <CleanTapeZoneLength>70</CleanTapeZoneLength><CleanTapeZoneWidth>60</CleanTapeZoneWidth>"
            + extra
            + "</config>"
        )

    let t = parseTool (config "<ChuckLevelWaferDiameter>200</ChuckLevelWaferDiameter>")
    Assert.Equal(200.0, t.SourceDiameter)
    Assert.Equal(200.0, t.TargetDiameter)
    Assert.Equal(150.0, (parseTool (config "")).SourceDiameter)

[<Fact>]
let ``a wafer size that isn't a number falls back and is listed in the problems`` () =
    let t =
        parseTool (
            XDocument.Parse
                "<config><SourceWaferOriginX>1</SourceWaferOriginX><SourceWaferOriginY>2</SourceWaferOriginY>\
                 <TargetWaferOriginX>3</TargetWaferOriginX><TargetWaferOriginY>4</TargetWaferOriginY>\
                 <MaxStageRangeX>500</MaxStageRangeX><MaxStageRangeY>450</MaxStageRangeY>\
                 <CleanTapeOriginX>300</CleanTapeOriginX><CleanTapeOriginY>85</CleanTapeOriginY>\
                 <CleanTapeZoneLength>70</CleanTapeZoneLength><CleanTapeZoneWidth>60</CleanTapeZoneWidth>\
                 <ChuckLevelWaferDiameter>200</ChuckLevelWaferDiameter>\
                 <SourceWaferSize></SourceWaferSize><TargetWaferSize>100</TargetWaferSize></config>"
        )

    Assert.Equal(200.0, t.SourceDiameter)
    Assert.Equal(100.0, t.TargetDiameter)
    assertVec (vec 70.0 60.0) t.Tape.Value.Size

    Assert.Equal<string list>(
        [ "The tool config has SourceWaferSize \"\", which isn't a number, so the source wafer is drawn 200 mm across" ],
        t.Problems
    )

[<Fact>]
let ``reads the wafer sizes from the recipe`` () =
    let r = recipeWith [ "SourceWaferSize", "200"; "TargetWaferSize", "100" ]
    Assert.Equal(Some 200.0, r.SourceWaferSize)
    Assert.Equal(Some 100.0, r.TargetWaferSize)

[<Fact>]
let ``a recipe without wafer sizes, or with a zero, has none`` () =
    Assert.Equal(None, recipe.SourceWaferSize)
    Assert.Equal(None, (recipeWith [ "TargetWaferSize", "0" ]).TargetWaferSize)

[<Fact>]
let ``R1C1 index 1 is the recipe's R1C1 position`` () =
    assertVec (vec 100.0 200.0) (pickPosition recipe (pick 1 1 1 1 1))
    assertVec (vec 300.0 250.0) (printPosition recipe (place 1 1 1 1))

[<Fact>]
let ``regions and clusters move the stage back by their pitch`` () =
    // Region pitch 20 x 30, cluster pitch 5 x 6
    assertVec (vec (100.0 - 20.0 - 10.0) (200.0 - 30.0 - 12.0)) (pickPosition recipe (pick 2 2 3 3 1))

[<Fact>]
let ``pick indices fill a post pitch along X then Y`` () =
    // A 0.2 x 0.1 post pitch holds 2 x 2 chiplets of 0.1 x 0.05
    assertVec (vec 99.9 200.0) (pickPosition recipe (pick 1 1 1 1 2))
    assertVec (vec 100.0 199.95) (pickPosition recipe (pick 1 1 1 1 3))
    assertVec (vec 99.9 199.95) (pickPosition recipe (pick 1 1 1 1 4))

[<Fact>]
let ``the recipe's alpha doesn't turn the sites`` () =
    let r = recipeWith [ "SourceAlpha", "90" ]
    assertVec (vec 95.0 200.0) (pickPosition r (pick 1 1 1 2 1))

[<Fact>]
let ``posts are centered on the stage position`` () =
    // 10 x 5 posts of 0.2 x 0.1 make a 2 x 0.5 mm stamp
    let posts = postCenters recipe (vec 100.0 200.0)
    Assert.Equal(50, posts.Length)
    assertVec (vec 100.9 200.2) posts.[0]
    assertVec (vec 100.7 200.2) posts.[1]
    assertVec (vec 100.9 200.1) posts.[10]
    assertVec (vec 99.1 199.8) posts.[49]

[<Fact>]
let ``each chiplet of a cluster is under a post at the index that picks it`` () =
    let chiplets = clusterChiplets recipe 1 1 1 1
    // 50 posts with 4 chiplets each
    Assert.Equal(200, chiplets.Length)
    let first = postCenters recipe (pickPosition recipe (pick 1 1 1 1 1))

    for index in 1..4 do
        let picked = postCenters recipe (pickPosition recipe (pick 1 1 1 1 index))

        let under =
            chiplets
            |> Array.filter (fun (_, i) -> i = index)
            |> Array.map fst

        Assert.Equal(first.Length, under.Length)
        Array.iter2 assertVec picked under

[<Fact>]
let ``a source cluster is centered on its chiplets`` () =
    let chiplets = clusterChiplets recipe 2 1 3 2 |> Array.map fst
    let middle values = (Array.min values + Array.max values) / 2.0

    let expected =
        vec (chiplets |> Array.map (fun c -> c.X) |> middle) (chiplets |> Array.map (fun c -> c.Y) |> middle)

    assertVec expected (clusterCenter recipe 2 1 3 2)
    // 2 by 2 chiplets per post, so half a chiplet past the first pick
    assertVec (vec 94.95 157.975) (clusterCenter recipe 2 1 3 2)

[<Fact>]
let ``only the corner indices pick along two sides of their cluster`` () =
    // 3 by 3 chiplets under each post
    let r =
        recipeWith [ "SourceXChipletPitch", "0.2"
                     "SourceYChipletPitch", "0.2"
                     "StampYPostPitch", "0.6"
                     "StampXPostPitch", "0.6" ]

    let center = clusterCenter r 1 1 1 1
    let cluster = stampSize r
    let picked = pickedSize r
    let close a b = abs (a - b) < 1e-9

    let sides index =
        let p = pickPosition r (pick 1 1 1 1 index)

        [ close (p.X - picked.X / 2.0) (center.X - cluster.X / 2.0)
          close (p.X + picked.X / 2.0) (center.X + cluster.X / 2.0)
          close (p.Y - picked.Y / 2.0) (center.Y - cluster.Y / 2.0)
          close (p.Y + picked.Y / 2.0) (center.Y + cluster.Y / 2.0) ]
        |> List.filter id
        |> List.length

    Assert.Equal<int list>([ 2; 1; 2; 1; 0; 1; 2; 1; 2 ], [ for i in 1..9 -> sides i ])

[<Fact>]
let ``prints step by cluster, print and stamp post`` () =
    let p = { place 2 1 1 2 with StampRow = 2; StampCol = 3 }
    // Cluster pitch 30, print pitch 10, post pitch 0.2 x 0.1
    assertVec (vec (300.0 - 10.0 - 0.4) (250.0 - 30.0 - 0.1)) (printPosition recipe p)

[<Fact>]
let ``clean sites are a stamp apart unless the recipe uses custom clean`` () =
    let site: CleanSite = { Row = 2; Col = 2; Index = 1 }
    // A 10 x 5 stamp of 0.2 x 0.1 posts is 2 x 0.5 mm, and the stamp is centered in its site
    assertVec (vec (280.0 - 2.0 - 1.0) (80.0 - 0.5 - 0.25)) (cleanPosition recipe site)
    // Custom clean uses the 4 x 3 clean cluster pitch
    assertVec (vec (280.0 - 4.0 - 2.0) (80.0 - 3.0 - 1.5)) (cleanPosition (recipeWith [ "CustomClean", "true" ]) site)

[<Fact>]
let ``the tape layout counts sites as XferPrint does`` () =
    // XferPrint divides the 6 x 1 mm zone by a stamp with one more post each way (2.2 x 0.6 mm)
    // and rounds, so 3 x 2 sites, with 4 chiplets under each post
    match tapeLayout recipe tape with
    | Ok l ->
        Assert.Equal({ Cols = 3; Rows = 2 }, l.Sites)
        Assert.Equal(4, l.Indices)
        Assert.Equal(24, tapeCapacity l)
    | Error e -> failwith e

[<Fact>]
let ``the tape layout doesn't depend on the clean origin, so cleans that don't fit are flagged`` () =
    // Starting 1 mm into the tape, the third column of sites runs off its far end
    let r = recipeWith [ "CleanXOrigin", "279" ]

    match tapeLayout r tape with
    | Ok l -> Assert.Equal({ Cols = 3; Rows = 2 }, l.Sites)
    | Error e -> failwith e

    // The 17th auto clean is the first on site 1,3, which fits from the tape origin
    let map = mapOf (Array.init 17 (fun i -> transfer (i + 1) None)) 1
    let steps, warnings = simulate r (Some tool) map
    let fromTapeOrigin, _ = simulate recipe (Some tool) map

    Assert.Empty warnings
    Assert.Equal(Some { Row = 1; Col = 3; Index = 1 }, steps.[16].Clean |> Option.map fst)
    Assert.Empty(cleanWarnings fromTapeOrigin.[16])
    Assert.Equal<string list>([ "Clean 1,3:1 puts stamp posts off the cleaning tape" ], cleanWarnings steps.[16])

[<Fact>]
let ``a tape zone too small for a clean site is explained`` () =
    // The 3 mm custom clean cluster pitch rounds to no rows on the 1 mm wide zone
    match tapeLayout (recipeWith [ "CustomClean", "true" ]) tape with
    | Ok _ -> failwith "Expected no rows"
    | Error e -> Assert.Contains("too narrow", e)

[<Fact>]
let ``a clean on a site already used since the last tape index is flagged`` () =
    let site = Some { Row = 1; Col = 1; Index = 1 }

    let steps, _ =
        simulate recipe (Some tool) (mapOf [| transfer 1 site; transfer 2 None; transfer 3 site |] 1)

    Assert.Empty(cleanWarnings steps.[1])
    Assert.Equal<string list>(
        [ "Clean 1,1:1 was already used by print 1, and the tape hasn't been indexed since" ],
        cleanWarnings steps.[2]
    )

[<Fact>]
let ``a clean site from the map that the tape or post doesn't have is flagged`` () =
    // The test tape has 3 x 2 sites, with 2 x 2 chiplets under each post
    let map = mapOf [| transfer 1 (Some { Row = 3; Col = 4; Index = 5 }) |] 1
    let outsides (s: Step) = s.Warnings |> List.filter (fun w -> w.Contains "outside")

    let steps, _ = simulate recipe (Some tool) map

    Assert.Equal<string list>(
        [ "Clean row 3 is outside 1 to 2"
          "Clean column 4 is outside 1 to 3"
          "Clean index 5 is outside 1 to 4" ],
        outsides steps.[0]
    )

    let withoutTool, _ = simulate recipe None map
    Assert.Equal<string list>([ "Clean index 5 is outside 1 to 4" ], outsides withoutTool.[0])

    // A site the recipe doesn't clean on isn't used, so it isn't checked
    let notCleaned, _ = simulate (recipeWith [ "RecipeAutoCleanEnable", "0" ]) (Some tool) map
    Assert.Empty(outsides notCleaned.[0])

[<Fact>]
let ``reused clean sites are not flagged when the tape layout is unknown`` () =
    let site = Some { Row = 1; Col = 1; Index = 1 }
    let map = mapOf [| transfer 1 site; transfer 2 site |] 2
    let noTape = { tool with Tape = None }

    for t in [ None; Some noTape ] do
        let steps, _ = simulate recipe t map
        Assert.DoesNotContain(steps |> Seq.collect cleanWarnings, fun w -> w.Contains "already used")

[<Fact>]
let ``auto cleans that start over after a tape index are not flagged`` () =
    let steps, _ =
        simulate recipe (Some tool) (mapOf (Array.init 50 (fun i -> transfer (i + 1) None)) 1)

    Assert.DoesNotContain(steps |> Seq.collect cleanWarnings, fun w -> w.Contains "already used")

[<Fact>]
let ``auto cleans that start over without a tape index are flagged`` () =
    // Cleaning every other print, the tool never indexes the test tape, so the 25th clean
    // (after print 49) goes back to the first site
    let r = recipeWith [ "AutoCleanFreq", "2" ]

    let steps, _ =
        simulate r (Some tool) (mapOf (Array.init 60 (fun i -> transfer (i + 1) None)) 1)

    Assert.Equal<string list>(
        [ "Clean 1,1:1 was already used by print 1, and the tape hasn't been indexed since" ],
        cleanWarnings steps.[48]
    )

[<Fact>]
let ``cleans with stamp posts off the tape are flagged`` () =
    // The index offset moves the last index of the last site past the tape's far edge
    let clean (row, col, index) = Some { Row = row; Col = col; Index = index }

    let last =
        { transfer 2 (clean (2, 3, 4)) with
            Pick = pick 1 1 1 1 2
            Place = place 1 1 1 2 }

    let steps, _ = simulate recipe (Some tool) (mapOf [| transfer 1 (clean (1, 1, 1)); last |] 1)

    Assert.Equal<string list>([], steps.[0].Warnings)
    Assert.Equal<string list>([ "Clean 2,3:4 puts stamp posts off the cleaning tape" ], steps.[1].Warnings)

[<Fact>]
let ``a stamp post the stamp doesn't have is flagged`` () =
    let t = { transfer 1 None with Place = { place 1 1 1 1 with StampRow = 6; StampCol = 11 } }
    let steps, _ = simulate recipe None (mapOf [| t |] 1)

    Assert.Equal<string list>(
        [ "Print stamp row 6 is outside 1 to 5"; "Print stamp column 11 is outside 1 to 10" ],
        steps.[0].Warnings
    )

[<Fact>]
let ``a repair print fills only the site's device at its stamp post`` () =
    let site, all = printedDevices recipe (place 1 1 1 1)
    assertVec (printPosition recipe (place 1 1 1 1)) site
    Assert.Equal(50, all.Length)

    let repair = { place 1 1 1 1 with StampRow = 2; StampCol = 3 }
    let repairSite, devices = printedDevices recipe repair
    assertVec site repairSite
    // The device is the site's post 2,3, under the first post of the moved stamp
    assertVec all.[1 * 10 + 2] (Array.exactlyOne devices)
    assertVec (postCenters recipe (printPosition recipe repair)).[0] devices.[0]

    let _, none = printedDevices recipe { repair with StampRow = 6 }
    Assert.Empty none

[<Fact>]
let ``auto cleans use each index, then each row, then each column, then start over`` () =
    let layout =
        { Sites = { Cols = 2; Rows = 2 }
          Indices = 2 }

    let sites =
        [ 0..8 ]
        |> List.map (autoCleanSite layout)
        |> List.map (fun c -> c.Row, c.Col, c.Index)

    Assert.Equal<(int * int * int) list>(
        [ 1, 1, 1; 1, 1, 2; 2, 1, 1; 2, 1, 2; 1, 2, 1; 1, 2, 2; 2, 2, 1; 2, 2, 2; 1, 1, 1 ],
        sites
    )

let xmap =
    """<TransferMap>
  <Transfers>
    <Transfer UniqueID="7">
      <Pick WaferID="S1" RegionRow="1" RegionColumn="2" Row="3" Column="1" Index="4" />
      <Print WaferID="T1" RegionRow="2" RegionColumn="1" Row="1" Column="2" />
    </Transfer>
    <Transfer UniqueID="8">
      <Pick WaferID="S1" RegionRow="1" RegionColumn="2" Row="3" Column="1" Index="5" />
      <Print WaferID="T1" RegionRow="2" RegionColumn="1" Row="2" Column="2" StampRow="3" StampColumn="4" />
      <Clean Row="1" Column="2" Index="3" />
    </Transfer>
  </Transfers>
  <TransferMapCleanType>Auto</TransferMapCleanType>
  <LoopCount>3</LoopCount>
</TransferMap>"""

[<Fact>]
let ``reads transfers from an xmap by attribute name`` () =
    let m = parseMapXml (XDocument.Parse xmap)
    Assert.Equal(3, m.LoopCount)
    Assert.Equal(2, m.Transfers.Length)
    let t = m.Transfers.[0]
    Assert.Equal(7, t.Id)
    Assert.Equal(pick 1 2 3 1 4, t.Pick)
    Assert.Equal(place 2 1 1 2, t.Place)
    Assert.Equal(None, t.Clean)
    let t2 = m.Transfers.[1]
    Assert.Equal((3, 4), (t2.Place.StampRow, t2.Place.StampCol))
    Assert.Equal(Some { Row = 1; Col = 2; Index = 3 }, t2.Clean)

[<Fact>]
let ``an xmap without a loop count runs once`` () =
    let m =
        parseMapXml (XDocument.Parse "<TransferMap><Transfers /></TransferMap>")

    Assert.Equal(1, m.LoopCount)

[<Fact>]
let ``reads a cycle file with the current header`` () =
    let m =
        parseMapCsv [| "UniqueID, Pick.WaferID, Pick.RegionRow, Pick.RegionColumn, Pick.Row, Pick.Column, Pick.Index, Place.WaferID, Place.RegionRow, Place.RegionColumn, Place.Row, Place.Column"
                       "1,,1,1,1,1,1,,1,1,1,1"
                       ""
                       "2, S1, 1, 2, 3, 1, 4, T1, 2, 1, 1, 2" |]

    Assert.Equal(2, m.Transfers.Length)
    Assert.Equal(pick 1 2 3 1 4, m.Transfers.[1].Pick)
    Assert.Equal(place 2 1 1 2, m.Transfers.[1].Place)
    Assert.Equal(None, m.Transfers.[1].Clean)

[<Fact>]
let ``reads clean sites and stamp posts from a cycle file`` () =
    let m =
        parseMapCsv [| "UniqueID, Pick.WaferID, Pick.RegionRow, Pick.RegionColumn, Pick.Row, Pick.Column, Pick.Index, Place.WaferID, Place.RegionRow, Place.RegionColumn, Place.Row, Place.Column, Stamp.Row, Stamp.Column, Clean.Row, Clean.Column, Clean.Index"
                       "5, S1, 1, 1, 1, 1, 2, T1, 1, 1, 2, 1, 3, 4, 1, 2, 3" |]

    let t = m.Transfers.[0]
    Assert.Equal(5, t.Id)
    Assert.Equal((3, 4), (t.Place.StampRow, t.Place.StampCol))
    Assert.Equal(Some { Row = 1; Col = 2; Index = 3 }, t.Clean)

[<Fact>]
let ``reads a legacy cycle file and numbers its transfers`` () =
    let m =
        parseMapCsv [| "srr,src,sr,sc,si,trr,trc,tr,tc,cr,cc,ci"
                       "1,2,3,1,4,2,1,1,2,1,2,3" |]

    let t = m.Transfers.[0]
    Assert.Equal(1, t.Id)
    Assert.Equal(pick 1 2 3 1 4, t.Pick)
    Assert.Equal(place 2 1 1 2, t.Place)
    Assert.Equal(Some { Row = 1; Col = 2; Index = 3 }, t.Clean)

[<Fact>]
let ``a cycle file row can leave its clean site blank`` () =
    let m =
        parseMapCsv [| "srr,src,sr,sc,si,trr,trc,tr,tc,cr,cc,ci"
                       "1,2,3,1,4,2,1,1,2,1,2,3"
                       "1,2,3,2,4,2,1,1,3,,,"
                       "1,2,3,3,4,2,1,1,4" |]

    Assert.Equal(Some { Row = 1; Col = 2; Index = 3 }, m.Transfers.[0].Clean)
    Assert.Equal(None, m.Transfers.[1].Clean)
    Assert.Equal(None, m.Transfers.[2].Clean)

[<Fact>]
let ``a metrology cycle file is not a transfer map`` () =
    let ex =
        Assert.ThrowsAny<exn>(fun () -> parseMapCsv [| "trr,trc,tr,tc"; "1,1,1,1" |] |> ignore)

    Assert.StartsWith("Not a transfer map", ex.Message)

[<Fact>]
let ``a bad cycle file value is reported with its line`` () =
    let ex =
        Assert.ThrowsAny<exn>(fun () ->
            parseMapCsv [| "srr,src,sr,sc,si,trr,trc,tr,tc"
                           "1,1,1,1,1,1,1,1,1"
                           "1,1,x,1,1,1,1,1,1" |]
            |> ignore)

    Assert.Contains("Line 3", ex.Message)

[<Fact>]
let ``a run repeats the map for each loop`` () =
    let steps, _ =
        simulate recipe (Some tool) (mapOf [| transfer 1 None; transfer 2 None |] 3)

    Assert.Equal(6, steps.Length)
    Assert.Equal<int list>([ 1; 2; 1; 2; 1; 2 ], steps |> Array.map (fun s -> s.Transfer.Id) |> Array.toList)
    Assert.Equal<int list>([ 1..6 ], steps |> Array.map (fun s -> s.Number) |> Array.toList)

[<Fact>]
let ``a clean site in the map is used as is`` () =
    let site = { Row = 2; Col = 1; Index = 1 }
    let steps, warnings = simulate recipe None (mapOf [| transfer 1 (Some site) |] 1)
    Assert.Empty warnings
    Assert.Equal(Some(site, cleanPosition recipe site), steps.[0].Clean)

let cleanIndices (steps: Step []) =
    steps
    |> Array.map (fun s -> s.Clean |> Option.map (fun (c, _) -> c.Index))
    |> Array.toList

let indexedPrints (steps: Step []) =
    steps
    |> Array.filter (fun s -> s.TapeIndexed)
    |> Array.map (fun s -> s.Number)
    |> Array.toList

[<Fact>]
let ``the tool cleans after the first print and every AutoCleanFreq prints after it`` () =
    let r = recipeWith [ "AutoCleanFreq", "2" ]

    let steps, _ =
        simulate r (Some tool) (mapOf (Array.init 5 (fun i -> transfer (i + 1) None)) 1)

    Assert.Equal<int option list>([ Some 1; None; Some 2; None; Some 3 ], cleanIndices steps)

[<Fact>]
let ``with AutoCleanFreq above 1, only auto-cleaned prints move the auto clean site on`` () =
    // XferPrint's run program moves to the next site after an auto-cleaned print whose number
    // is a multiple of the frequency, so a clean site from the map there keeps the same site
    let r = recipeWith [ "AutoCleanFreq", "2" ]
    let site = { Row = 2; Col = 1; Index = 4 }

    let map =
        mapOf [| transfer 1 None; transfer 2 (Some site); transfer 3 None; transfer 4 None; transfer 5 None |] 1

    let steps, _ = simulate r (Some tool) map
    Assert.Equal<int option list>([ Some 1; None; Some 1; None; Some 2 ], cleanIndices steps)

[<Fact>]
let ``clean sites in the map are not used when the recipe turns cleaning off`` () =
    let r = recipeWith [ "RecipeAutoCleanEnable", "0" ]
    let site = { Row = 2; Col = 1; Index = 1 }
    let steps, _ = simulate r (Some tool) (mapOf [| transfer 1 (Some site) |] 1)
    Assert.Equal(None, steps.[0].Clean)

[<Fact>]
let ``the tape is indexed by print number, even when the map gives the clean sites`` () =
    let site = { Row = 1; Col = 1; Index = 1 }

    let steps, _ =
        simulate recipe (Some tool) (mapOf (Array.init 30 (fun i -> transfer (i + 1) (Some site))) 1)

    Assert.Equal<int list>([ 25 ], indexedPrints steps)

[<Fact>]
let ``with AutoCleanFreq above 1, the tape is only indexed after a clean on a print number that fills it`` () =
    // The tool flags an index after a clean when the print number, not the clean site, reaches
    // the end of the tape (24 cleans on the test tape). Cleans after every other print skip
    // that number unless the recipe also cleans at the start.
    let prints = mapOf (Array.init 60 (fun i -> transfer (i + 1) None)) 1
    let everyOther, _ = simulate (recipeWith [ "AutoCleanFreq", "2" ]) (Some tool) prints
    Assert.Empty(indexedPrints everyOther)

    let withStart, _ =
        simulate (recipeWith [ "AutoCleanFreq", "2"; "StartRecipeClean", "true" ]) (Some tool) prints

    Assert.Equal<int list>([ 24; 48 ], indexedPrints withStart)

[<Fact>]
let ``a clean at the start of the recipe uses the first site`` () =
    let r = recipeWith [ "StartRecipeClean", "true" ]
    let steps, _ = simulate r (Some tool) (mapOf [| transfer 1 None |] 1)
    Assert.Equal(2, (fst steps.[0].Clean.Value).Index)

[<Fact>]
let ``the tape is indexed when every clean site has been used`` () =
    // The test tape holds 24 cleans
    let steps, _ =
        simulate recipe (Some tool) (mapOf (Array.init 50 (fun i -> transfer (i + 1) None)) 1)

    Assert.Equal<int list>([ 25; 49 ], indexedPrints steps)
    Assert.Equal(Some { Row = 1; Col = 1; Index = 1 }, steps.[24].Clean |> Option.map fst)

[<Fact>]
let ``no auto cleans when the recipe turns them off`` () =
    let r = recipeWith [ "RecipeAutoCleanEnable", "0" ]
    let steps, warnings = simulate r (Some tool) (mapOf [| transfer 1 None |] 1)
    Assert.Empty warnings
    Assert.Equal(None, steps.[0].Clean)

[<Fact>]
let ``auto cleans need the tool config`` () =
    let steps, warnings = simulate recipe None (mapOf [| transfer 1 None |] 1)
    Assert.Equal(None, steps.[0].Clean)
    Assert.Single warnings |> ignore

[<Fact>]
let ``map coordinates the recipe doesn't have are flagged`` () =
    let t =
        { transfer 1 None with
            Pick = pick 3 1 1 1 5
            Place = place 1 1 1 3 }

    let steps, _ = simulate recipe None (mapOf [| t |] 1)

    Assert.Equal<string list>(
        [ "Pick region row 3 is outside 1 to 2"
          "Pick index 5 is outside 1 to 4"
          "Print column 3 is outside 1 to 2" ],
        steps.[0].Warnings
    )

[<Fact>]
let ``picking a chiplet that's already gone is flagged in each loop`` () =
    let other = { transfer 2 None with Pick = pick 1 1 1 1 2; Place = place 1 1 1 2 }
    let again = { transfer 3 None with Place = place 1 1 2 1 }
    let steps, _ = simulate recipe None (mapOf [| transfer 1 None; other; again |] 2)

    Assert.Equal<string list>([], steps.[0].Warnings)
    Assert.Equal<string list>([], steps.[1].Warnings)
    Assert.Equal<string list>([ "Pick 1,1,1,1:1 was already picked by print 1" ], steps.[2].Warnings)
    // Each loop starts with a full source
    Assert.Equal<string list>([], steps.[3].Warnings)
    Assert.Equal<string list>([ "Pick 1,1,1,1:1 was already picked by print 4" ], steps.[5].Warnings)

[<Fact>]
let ``printing on a site that's already printed is flagged in each loop`` () =
    let other = { transfer 2 None with Pick = pick 1 1 1 1 2; Place = place 1 1 1 2 }
    let again = { transfer 3 None with Pick = pick 1 1 1 1 3 }
    let steps, _ = simulate recipe None (mapOf [| transfer 1 None; other; again |] 2)

    Assert.Equal<string list>([], steps.[1].Warnings)
    Assert.Equal<string list>([ "Print 1,1,1,1 was already printed by print 1" ], steps.[2].Warnings)
    Assert.Equal<string list>([], steps.[3].Warnings)
    Assert.Equal<string list>([ "Print 1,1,1,1 was already printed by print 4" ], steps.[5].Warnings)

[<Fact>]
let ``positions off the stage are flagged`` () =
    let r = recipeWith [ "TargetR1C1XPosGlobal", "600" ]
    let steps, _ = simulate r (Some tool) (mapOf [| transfer 1 None |] 1)
    Assert.Contains(steps.[0].Warnings, fun w -> w.StartsWith "Print position 600.000")

[<Fact>]
let ``regions and clusters with the same pitch list each source location once`` () =
    let same =
        recipeWith
            [ "SourceXRegions", "2"; "SourceYRegions", "2"; "SourceXClusters", "1"; "SourceYClusters", "1"
              "SourceXRegionsPitch", "19.05"; "SourceYRegionsPitch", "14.4"
              "SourceXClusterPitch", "19.05"; "SourceYClusterPitch", "14.4" ]

    Assert.Equal(4, (sourceClusters same).Length)

    let both = recipeWith [ "SourceXClusters", "2"; "SourceYClusters", "2"; "SourceXClusterPitch", "19.05"; "SourceYClusterPitch", "14.4"
                            "SourceXRegions", "2"; "SourceYRegions", "2"; "SourceXRegionsPitch", "19.05"; "SourceYRegionsPitch", "14.4" ]

    // Offsets of 0, 1 and 2 pitches along each axis
    Assert.Equal(9, (sourceClusters both).Length)

[<Fact>]
let ``source clusters at different pitches are all listed`` () =
    let r = recipeWith [ "SourceXRegions", "2"; "SourceYRegions", "2"; "SourceXClusters", "3"; "SourceYClusters", "2" ]
    Assert.Equal(2 * 2 * 3 * 2, (sourceClusters r).Length)
