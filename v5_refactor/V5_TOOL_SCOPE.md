# What tools should remain in v5.0

This file holds the findings for **XYZ Plotter**, **SEYR**, and **Advanced Tools**. They are set aside until we decide whether each tool stays in v5.0. The rest of the review is in [`MAINTENANCE_REVIEW.md`](MAINTENANCE_REVIEW.md).

Dropping a tool is a breaking change for whoever uses it, so v5.0 (a major version) is the right release for it. One option for a dropped tool is "frozen": it stays available in the v4.11 installer and gets no further fixes.

## Decision table

| Tool | Entry point | Size (hand-written lines) | Dependencies it brings | Open findings | Decision (Keep / Drop / Frozen) |
|---|---|---|---|---|---|
| **XYZ Plotter** (HeightSensorLog) | Main menu | ~900 | ScottPlot, ObjectListView, `XferHelper.Zed` | slow load, inverted Z on export, plane-fit typo, plus 5 smaller | |
| **SEYR** (SEYRUP parser, region browser, Pass/Fail, inspection) | Main menu | ~3,200 | **Excel interop** (needs Excel installed), **Accord.Statistics/Math**, ScottPlot, ObjectListView, `PaletteHost` | wrong cycle-file coordinates, shared state between windows, plus ~18 smaller | |
| Advanced → **GridMaker** | Select Tool | NuGet package | `GridMaker` package | none found (not reviewed, external) | |
| Advanced → **Data Filtering** | Select Tool | ~665 | none | 6 command bugs | |
| Advanced → **Stamp SEYR Parser** | Select Tool | ~170 | ScottPlot | data carries over between files | |
| Advanced → **Map Flip** | Select Tool | ~230 | none | stale clipboard write | |
| Advanced → **10Zone Cal Generator** | Select Tool | ~180 | `XferHelper.Zed` (vector + line fit) | crash on short paste, cal header comment | |
| Advanced → **uTP Log Parser** | Select Tool | ~120 | none | regional-format parsing only | |
| Advanced → **Swap AB Grid** | Select Tool | ~140 | shares SEYR's temp files | shared temp files, swallowed errors | |

**What dropping a tool removes:**
- **SEYR:** removes the Excel interop and Accord.Statistics/Math dependencies. Accord.Video stays for the Camera. It also removes the **only settings XferSuite saves today** (the 16 `SEYR_*` values), which affects the migration work in `V5_SETTINGS_PLAN.md`.
- **SEYR + XYZ Plotter + Stamp SEYR:** also removes ScottPlot and ObjectListView. Inline Positions uses only OxyPlot.
- **XYZ Plotter alone:** most of the `XferHelper.Zed` module becomes dead code. The 10Zone Cal Generator still uses `Zed.Vec3` and `Zed.linearFit`.

Questions to answer for each tool: Who still uses it, and how often? Is there a replacement, such as XferPrint itself or Excel? Is it worth fixing the open High findings?

---

## Findings (parked)

### XYZ Plotter (`Apps/XYZplotter/*`, `XferHelper/Functions.fs` `Zed` module)

**Quadratic load time** (High, performance)
- Where: `Plotter.cs:242-243`.
- Problem: `BackupData()` copies the whole scan after every data line, which is O(n²) per scan.
- Fix: Back up once per scan after parsing.

**Export flips the Z sign** (High)
- Where: `Scan.cs:42` vs. `Functions.fs:308`.
- Problem: Z is negated on read but written as-is, so an export/re-import round trip inverts Z.
- Fix: Write `{-p.Z}`. NaN heights are also exported as `0`.
- **Verify:** check that no downstream tool compensates for the inverted Z.

**Plane-fit weighting typo** (Medium)
- Where: `Functions.fs:524`.
- Problem: The third candidate is weighted by `detX ** 2.` where it should be `detZ ** 2.` (per the referenced ilikebigbits algorithm).
- Impact: **Remove Angle** is less accurate.
- Compat: Heights shift slightly toward correct. Validate on a known-flat scan.

**`getAxisSingle` axis 6 flips only the height term** (Low)
- Where: `Functions.fs:351`.
- Impact: Erase-region with Flip on a Z-Height axis removes different points than the ones drawn.

**Static `Configuration`/`GroupBounds` shared across windows; checkboxes toggle instead of reading `Checked`** (Medium)
- Where: `Configuration.cs`, `GroupBounds.cs`, `Plotter.cs:536-573`.
- Impact: **Reload File** leaves the checkboxes showing the inverse of the applied state.

**Tick labels drop decimals on negative values** (Medium)
- Where: `Plotter.cs:512-518`.

**Colorbar formatter throws for |x| ≥ 100000** (Low)
- Where: `Plotter.cs:522`.

**Flat data shows "Insufficient Data"** (Low)
- Where: `Plotter.cs:423`.

**Other notes:**
- `Application.DoEvents()` runs per parsed line (`Plotter.cs:212`).
- The histogram uses a fixed bin size of 0.25 regardless of units (`Plotter.cs:350`).
- Color bucketing uses `List.IndexOf` per point (`Plotter.cs:424`); use a `Dictionary`.
- Plot-export bitmaps are not disposed.

### SEYR (`Apps/SEYR/*`)

**Cycle-file coordinates use the wrong grid** (High, **Verify** with real stamp data)
- Where: `DataSheet.cs:252-253` vs. `:37-38`.
- Problem: `CreateCycleRC` multiplies SR/SC by `StampGrid`, while `Insert` uses `ImageGrid`.
- Impact: Repair cycle files and the Data Rows `CycleR/CycleC` columns are wrong when SR/SC > 1.

**Multiple SEYR windows share state** (High)
- Where: `ParseSEYR.cs:355-362`, `DataEntry.cs:26`, `Feature.cs:83`, `DataSheet.cs:103,228`, `SwapABGrid.cs:17-20`.
- Problem: `Project` and `FileName` are static, and the temp files have fixed names that Swap AB Grid also uses.
- Fix: Use a per-window temp folder and an instance `Project`. The `.seyrup` format is unchanged.

**Saved Pass/Fail thresholds overwritten on load** (Medium, **Verify intent**)
- Where: `ParseSEYR.cs:569-576`.
- Problem: When a feature has more than 5 non-zero scores, the 3σ auto-fit always replaces the saved `PassThreshold`/`Limit`.

**Excel export leaves `EXCEL.EXE` running** (Medium)
- Where: `RegionBrowser.cs:500-545`.
- Problem: COM objects are never released, and there is no `try/finally`.

**A corrupt `SEYRcriteria.txt` resets the whole project and then crashes** (Medium)
- Where: `ParseSEYR.cs:479-484` → `:546`.

**A report feature missing from the project crashes the load** (Medium)
- Where: `ParseSEYR.cs:546`, `DataEntry.cs:26`.
- Problem: `.First()` throws when there is no match.

**Missing zip entries silently use stale `%TEMP%` files** (Medium)
- Where: `ParseSEYR.cs:380-385`, `:443-449`.

**Background-worker errors swallowed** (Medium)
- Where: `ParseSEYR.cs:529,857,1027`, `SwapABGrid.cs:122-129`.
- Impact: Swap AB Grid can offer "Ready to Save" for a partial file.

**CSV copy maps pixel colors back to criteria** (Medium)
- Where: `DataSheet.cs:190`.
- Problem: Palettes wrap, so different criteria can share a color, and `Color ==` also compares named-color state.
- Fix: Build the CSV from `Data[,]`, the way `GetData()` does.

**Criteria IDs can collide** (Medium, **Compat-sensitive**)
- Where: `Criteria.cs:50,63-72`.
- Problem: `(i+1)²` restarts for each redundancy group, and sums of squares can collide.
- Fix: Disambiguate in `TryAppend` only when a collision actually happens, so existing IDs stay the same.

**Region SEYRUP export packs a stale `project.seyr` and leaves temp reports behind** (Medium)
- Where: `RegionBrowser.cs:582-606`.

**Pass/Fail drag rounds thresholds to integers** (Medium)
- Where: `PassFailUtility.cs:195-196`.
- Impact: Breaks features whose score range is under 2.

**Inspection Routine crashes on a region with no fails** (Medium)
- Where: `InspectionRoutine.cs:214`, `:199-202`.

**Inspection Routine can show the previous fail's image** (Medium)
- Where: `InspectionRoutine.cs:165-183`.

**Export filenames use the last-clicked location string** (Low)
- Where: `RegionBrowser.cs:281,490,643`.

**Data Rows legend flags use substring matching** (Low)
- Where: `DataSheet.cs:219`, `RegionBrowser.cs:732`.

**Large-file split overwrites output when regions are non-contiguous** (Low, **Verify**)
- Where: `ParseSEYR.cs:503-513`.

**`FlipAX`/`FlipAY` flip region coordinates by the B-grid size** (Low, **Verify**)
- Where: `ParseSEYR.cs:902-920`.

**ImageScroller ignores feature changes while paused** (Low)
- Where: `ImageScroller.cs:88`.

**Other notes:**
- **GDI leaks:**
  - `TogglePF` and *Ignore region* drop the `TableLayoutPanel` without disposing it (`RegionBrowser.cs:214,370`).
  - `HighightPoint` creates a new bitmap per click (`:379`).
  - Composite tiles are never disposed (`DataSheet.cs:116,142`).
  - `ImageScroller` creates a new `Pen` per tick (`ImageScroller.cs:78`).
- **Cross-thread UI access:** `CriteriaOLV.Objects` is read from `PlotWorker` (`ParseSEYR.cs:823,838`).
- **Re-entrancy:** `ToggleInfo` calls `Application.DoEvents()` (`ParseSEYR.cs:436`).
- **Fragile 0% formatting:** `(int)Math.Log10(0)` is undefined behavior, and a 0% yield formats correctly only through integer wraparound (`DataSheet.cs:94`, `RegionBrowser.cs:137`).
- **Performance:**
  - The `DataEntry.Feature` lookup does a linear scan on every access (`DataEntry.cs:26`).
  - `SetPixel`/`GetPixel` loops are slow (`DataEntry.cs:47`, `DataSheet.cs:64,180-190`).
  - `Data.Where` runs once per sheet (`ParseSEYR.cs:827`).
- **Looks wrong but works:** `OrderBy(RR).OrderBy(RC)` (`ParseSEYR.cs:938`) is correct because the sort is stable. The `Tag ==` reference compare in `GetActivePictureBox` (`RegionBrowser.cs:408`) also works.

### Advanced Tools (`AdvancedTools/*`)

**Data Filter command bugs** (Medium)
- `DataFilter.cs:152`: `REPLACEEX` passes `== Commands.COUNTEX`, so an exact replace never happens.
- `:490`: `EVAL` adds rows with non-numeric cells twice (missing `continue`).
- `:167-191`: `EVAL`/`OPER` with missing args or a bad column crashes the form.
- `:311-312`: `IF … DELETE x` drops every row outside the `IF` subset.
- `:91`: `row`, `col`, `(` and `)` are stripped from search terms everywhere.
- `:300`: The delete count is wrong when a subset is active.

**10Zone Cal Generator crashes with fewer than 3 valid positions or a non-numeric paste** (Medium)
- Where: `CalGenerator.cs:133-141,90,177`.

**10Zone Cal header's third banner line lacks the `;` comment prefix** (Low, **Verify** with the controller)
- Where: `CalGenerator.cs:168`.

**Stamp SEYR Parser appends to previous data when a second file is opened; an empty file crashes** (Medium)
- Where: `StampSEYR.cs:52-69`.

**Map Flip can write the previous matrix back to the clipboard** (Low)
- Where: `MapFlip.cs:62-73`.

**Other notes:**
- Map Flip builds strings with `+=` in nested loops.
- `StampSEYR.cs:82` `OrderBy(X).OrderBy(Y)` works because the sort is stable.
- Swap AB Grid shares SEYR's temp files and calls UI from a worker thread (see the SEYR findings on shared state and swallowed errors).

### Culture-sensitive parsing (affects all three areas)

These parse and format numbers and dates with the current Windows culture:
- `double.Parse`, `float.Parse`, `DateTime.Parse`, `ToString()`, and `$"{x}"`.
- Files involved: `DataEntry.cs:63-77,121`, `Plotter.cs:222-235`, `Scan.cs:40-42`, `Functions.fs:299` (`DateTime.Parse`), `CalGenerator.cs`, `StampSEYR.cs`, `DataFilter.cs`, `PrintLogParser.cs`, and `InspectionRoutine.cs:167-168` (which splits on `,`).

On comma-decimal locales, these fail or don't round-trip. Inline Positions is not affected: it parses through F#, which uses the invariant culture.

**Question:** Are all deployment PCs en-US? If yes, this is latent. If not, switch file I/O to `CultureInfo.InvariantCulture`.

### Open questions for these tools

1. **Saved thresholds:** Is the 3σ auto-fit meant to override saved thresholds on every open?
2. **XYZ export Z sign:** Does anything downstream expect the current inverted Z in XYZ exports?
3. **Criteria IDs:** Do any scripts key off SEYR criteria ID numbers?
4. **Locale:** Are all deployment PCs en-US?
