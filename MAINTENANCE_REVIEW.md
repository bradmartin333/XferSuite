# XferSuite Maintenance Review

A pass over the whole codebase (v4.11, `develop` @ `c7bf269`) for things worth fixing and low-risk improvements.

**Ground rules for everything in this list:**

- **No UI/UX changes.** Nothing here moves a control, renames a menu, or changes a workflow. Where a fix would change something a user can *see* (a number on a plot, an exported value), it is called out under **Compat**.
- **No breaking changes.** File formats (`.seyrup`, `project.seyr`, `SEYRcriteria.txt`, exported `.txt`/CSV/xlsx, cycle files), user settings, and the auto-update path must keep working for people on old versions.

Method: every hand-written `.cs`/`.fs` file was read; designer files were skipped. Nothing here has been compiled or run, so each item is a code-reading finding. Items marked **Verify** depend on intent or data I couldn't confirm.

Legend: **High** = wrong results, data loss, or crash in a normal workflow · **Medium** = wrong in a less common but realistic path · **Low** = edge case, cosmetic, or hygiene.

---

## Top priorities

| # | Severity | Area | One-liner |
|---|---|---|---|
| B1 | High | Inline Positions | Global `Metro.single` flag is never reset, so a "single" file poisons the parsing of every later file in the session |
| B2 | High | SEYR | `CreateCycleRC` uses `StampGrid` where `Insert` uses `ImageGrid`, so repair cycle-file coordinates are wrong when SR/SC > 1 |
| B3 | High | SEYR | Two open SEYRUP windows (or SEYR + Swap AB Grid) share one static `Project` and the same temp file names |
| B4 | High | XYZ Plotter | `BackupData()` runs after **every** parsed line, which is O(n²) on load |
| B5 | High | XYZ Plotter | Exporting scans writes Z with the wrong sign, so each export/re-import round trip flips Z |
| B6 | High | Camera | Each video frame allocates a new Bitmap that is never disposed, so native memory grows while the viewer is open |
| B7 | Medium | XYZ Plotter | Plane fit (`Remove Angle`) uses `detX²` instead of `detZ²` as the third weight |
| B8 | Medium | Data Filter | `REPLACEEX` behaves like `REPLACE`; `EVAL` duplicates rows on non-numeric cells |
| B9 | Medium | SEYR | Saved Pass/Fail thresholds may be overwritten by the auto-fit on every reopen (**Verify**) |
| B10 | Medium | SEYR | Excel export leaves `EXCEL.EXE` processes running (COM objects never released) |

---

## 1. Bugs

### 1.1 Inline Positions (`XferHelper/Functions.fs`, `Apps/InlinePositions/*`)

**B1. `Metro.single` is a sticky global** (High)
- Where: `XferHelper/Functions.fs:43`, `:45-58`.
- Problem: `verify` sets `single <- true` for single-format files but never sets it back to `false` for normal files. `toPosition` reads it on every row.
- Impact: Open a single-format Inlinepositions file, then a normal one, and the normal one is parsed with the wrong column map. You get garbage numbers or a parse exception. It also bites later: the **Fingerprint** and **Angleprint** buttons call `Metro.data(_Path)` again (`MetroGraphs.cs:727,734`), so an older window can re-read its file with whatever the flag was last set to.
- Fix: Set `single <- false` in the other branches of `verify`. Better: have `reader` detect the format from the file's own header so nothing global is involved.
- Compat: None. Correct files parse the same way.

**B11. Applying data filters breaks print grouping** (Medium)
- Where: `MetroGraphs.cs:140-158`, `:753`.
- Problem: `InitializeData()` adds to `_Prints` without clearing it. After **Apply Data Filters**, prints already in the list are skipped and `printIdx` never advances.
- Impact: The print list keeps prints that may no longer exist after filtering, so box/sigma/yield plots show stale print slots. (`PrintNum` is written but never read anywhere, so that part is dead code.)
- Fix: `_Prints.Clear()` at the top of `InitializeData()`.

**B12. Prints with 0% functional yield are left off the yield plot** (Medium)
- Where: `MetroGraphs.cs:590-594`.
- Problem: `if (FYld == 0) continue;` skips the print.
- Impact: The worst prints disappear from the plot whose job is to flag bad prints.
- Fix: Plot them as a red point at 0%. The axis minimum then drops to about -0.25, which is the existing formula.
- Compat: Visible change (an extra red point). It's a correction, but tell users.

**B13. All-missing data crashes the plot windows** (Low)
- Where: `MetroGraphs.cs:234`, `Fingerprinting.cs:258`, `Angleprinting.cs:165`.
- Problem: `.Min()`/`.Max()` on an empty array throws `InvalidOperationException` when every position is "missing" or got filtered out.
- Fix: Guard and fall back to a default axis range.

**B14. `Zed.getAxisSingle` axis 6 (Z - Height) ignores flip precedence** (Low)
- Where: `Functions.fs:351` vs. `:334-336`.
- Problem: `p.Z + ((p.H / 1e3)) * orientation` flips only the height term. `getAxis` flips the whole sum.
- Impact: With **Flip** on and a Z-Height axis, *Erase region* removes a different set of points than the ones drawn.
- Fix: `(p.Z + p.H / 1e3) * orientation`.

### 1.2 XYZ Plotter (`Apps/XYZplotter/*`)

**B4. Quadratic load time** (High, performance)
- Where: `Plotter.cs:242-243`.
- Problem: `Scans[scanIdx].BackupData()` copies the whole scan after every data line.
- Impact: Large HeightSensorLogs load very slowly. The cost grows with the square of the points per scan.
- Fix: Call `BackupData()` once per scan after parsing finishes (loop over `Scans` at the end of `FindScans`).
- Compat: None.

**B5. Export flips the Z sign** (High)
- Where: `Scan.cs:42` (`ToString`) vs. `Functions.fs:308` (`toPosition`).
- Problem: On read, `Z <- -1.0 * float columns.[4]`. On write, `{p.Z}` is emitted as-is.
- Impact: An exported scan, when reopened, has its Z inverted. Exporting again flips it back. Anyone feeding exported files to other tools gets the wrong sign.
- Fix: Write `{-p.Z}`. Related: a NaN height is read as 0 and exported as `0`.
- Compat: Exports will now match the original log format. **Verify** nobody downstream compensates for the current behavior.

**B7. Plane-fit weighting typo** (Medium)
- Where: `Functions.fs:524`.
- Problem: The third (Z) candidate is weighted by `detX ** 2.`. The referenced algorithm (ilikebigbits, 2017) uses `det_z * det_z`.
- Impact: For nearly horizontal surfaces, which is the usual case here, the best-conditioned candidate is under-weighted, so **Remove Angle** tilt correction is less accurate than it should be.
- Fix: `let mutable weight = detZ ** 2.`
- Compat: Heights with Remove Angle on will change slightly, toward correct. Validate on a known-flat scan before release and mention it in the CHANGELOG.

**B15. Static `Configuration` / `GroupBounds` shared across windows** (Medium)
- Where: `Configuration.cs`, `GroupBounds.cs`, toggles at `Plotter.cs:536-573`.
- Problem: Flip/RemoveAngle/Equalize/BestFit are static. The checkbox handlers *toggle* the static (`RemoveAngle = !RemoveAngle`) instead of reading `Checked`.
- Impact:
  - Two Plotter windows interfere with each other.
  - **Reload File** (`Plotter.cs:655`) builds a new form with default checkbox states but keeps the old static values, so the checkboxes then show the opposite of what is applied.
- Fix: Make these instance fields. In the handlers, assign from the control (`RemoveAngle = checkBoxRemoveAngle.Checked`).
- Compat: None. Defaults stay the same.

**B16. Tick labels drop decimals on negative values** (Medium)
- Where: `Plotter.cs:512-518`.
- Problem: `(position - (int)position) > 1e-3` is negative for negative non-integers, so `-0.25` renders as `0`.
- Fix: `Math.Abs(position - Math.Round(position)) > 1e-3`.

**B17. Colorbar formatter can throw** (Low)
- Where: `Plotter.cs:522`.
- Problem: `Math.Round(x, 5 - digits)` gets a negative digit count for |x| ≥ 100000.
- Fix: Clamp to `Math.Max(0, …)`.

**B18. Flat data shows "Insufficient Data"** (Low)
- Where: `Plotter.cs:423`.
- Problem: If `ZMax == ZMin`, the color fraction is NaN and the exception path draws "Insufficient Data".
- Fix: Treat a zero range as fraction 0.

### 1.3 SEYR (`Apps/SEYR/*`)

**B2. Cycle-file coordinates use the wrong grid** (High, **Verify** with real stamp data)
- Where: `DataSheet.cs:252-253` vs. `DataSheet.cs:37-38`.
- Problem: `Insert` places a tile at `(R-1)*Stamp.W*Image.W + (SR-1)*Image.W + TR`. `CreateCycleRC`, which feeds both the **repair cycle file** and the **Data Rows** `CycleR/CycleC` columns, uses `(SR-1)*StampGrid.Width`.
- Impact: The two agree only when SR/SC = 1 or the stamp and image grids happen to be the same size. Otherwise repair coordinates point at the wrong device.
- Fix: Use `ImageGrid.Width`/`ImageGrid.Height` for the SR/SC terms, matching `Insert`.
- Compat: Output changes only in the cases where it is currently wrong.

**B3. Multiple SEYR windows share state** (High)
- Where: `ParseSEYR.cs:355-362` (static `FileName`, static `Project`, fixed temp names), `DataEntry.cs:26`, `Feature.cs:83`, `DataSheet.cs:103,228`, `SwapABGrid.cs:17-20`.
- Problem:
  - `ParseSEYR.Project` and `FileName` are static.
  - `DataEntry.Feature` looks features up in that static project.
  - `%TEMP%\project.seyr`, `SEYRreport.txt`, and `SEYRcriteria.txt` are shared by every SEYR window and by **Swap AB Grid**.
- Impact: Open SEYRUP A, then B, and A's feature lookups, composite export, and cycle-file wafer name now use B's project. Closing any of them (or Swap AB Grid) deletes temp files the others still need. Region SEYRUP export (`RegionBrowser.cs:603`) then fails or packs the wrong project.
- Fix:
  1. Give each window its own temp folder (`Path.Combine(Path.GetTempPath(), "XferSuite", Guid.NewGuid().ToString())`), keeping the same *entry names* inside the zip.
  2. Make `Project`/`FileName` instance members, passed to `DataEntry`/`DataSheet`/`RegionBrowser`.
- Compat: The `.seyrup` format is unchanged, since only the temp locations move.

**B9. Saved thresholds overwritten on load** (Medium, **Verify intent**)
- Where: `ParseSEYR.cs:569-576`.
- Problem: When a feature has more than 5 non-zero scores, `Limit` and `PassThreshold` are always recomputed from a normal fit. The `else` branch keeps saved values, but only for tiny features.
- Impact: Thresholds a user set in the Pass/Fail utility and saved into the SEYRUP (`Feature.PassThreshold`/`Limit` are explicitly "Added by XferSuite" for persistence) are replaced on the next open.
- Fix (if unintended): Only auto-fit when the saved value is the sentinel `-10`, as the `else` branch already does.

**B19. `LoadCriteria` failure throws away the project** (Medium)
- Where: `ParseSEYR.cs:479-484`.
- Problem: Copy-paste from `LoadProject`. A corrupt `SEYRcriteria.txt` sets `Project = new Project()`, which has no features.
- Impact: The load continues and then crashes at `ParseSEYR.cs:546` (`.First()` on no match).
- Fix: On criteria failure, just skip the saved criteria and keep the project.

**B20. Any report feature missing from the project crashes the load** (Medium)
- Where: `ParseSEYR.cs:546`, `DataEntry.cs:26`.
- Problem: `.First()` throws if `SEYRreport.txt` names a feature not in `project.seyr`. This includes the "Corrupt project, loading default" path at `:462`.
- Fix: `FirstOrDefault` plus a clear message.

**B21. Missing zip entries silently use stale temp files** (Medium)
- Where: `ParseSEYR.cs:380-385`, `:443-449`.
- Problem: If a SEYRUP lacks `project.seyr` or `SEYRreport.txt`, `ExtractFile` returns false and the code then reads whatever is left in `%TEMP%` from a previous session or crash.
- Fix: Check the return values and show "Invalid SEYRUP" when a required entry is missing. B3's per-window temp folder also fixes this.

**B22. Background-worker errors are swallowed** (Medium)
- Where: `ParseSEYR.cs:529`, `:857`, `:1027`; `SwapABGrid.cs:129`.
- Problem: No `RunWorkerCompleted` checks `e.Error`.
- Impact: A load error turns into the misleading "Data does not meet XferSuite requirements". A failed save still zips and reports success. In Swap AB Grid, the `catch` calls `MessageBox`/`Close()` from the worker thread, which itself throws. The form then says **Ready to Save** with a partial swapped file.
- Fix: Check `e.Error` in each completed handler and report it on the UI thread.

**B23. CSV copy derives IDs from pixel colors** (Medium)
- Where: `DataSheet.cs:190`.
- Problem: In non-P/F mode, `GetCSV` maps each rendered pixel back to a criterion by color using `Color ==`.
  - Palettes have a fixed number of colors and wrap (`PaletteHost.GetColor(…, criteria.Count + 1)`), so different criteria can share a color, and the first match wins.
  - `Color ==` also compares "named" state, so a criterion whose color round-tripped as a named color (`ColorTranslator.FromHtml("Red")`) never matches a pixel.
- Fix: Build the CSV from the `Data[,]` array, as `GetData()` already does for Excel. Same layout, same flips.

**B24. Criteria IDs can collide** (Medium, **Compat-sensitive**)
- Where: `Criteria.cs:50`, `:63-72`.
- Problem: `ID += (i+1)²` restarts at `i=0` for each redundancy group, so `A_x` and `B_x` both get ID 1. Sums of squares also collide (9+16 = 25). `TryAppend` merges by ID, so a distinct legend entry can be dropped from the list and take another criterion's color, and exported IDs are ambiguous.
- Fix without changing existing IDs: In `TryAppend`, match on `ID` **and** `LegendEntry`. On a true collision, assign the next unused ID. Non-colliding projects keep identical IDs.

**B25. Region SEYRUP export packs a stale project** (Medium)
- Where: `RegionBrowser.cs:582-606`.
- Problem: It zips `PS.ProjectPath` from disk, which is only refreshed by **Save As** (`SaveProject`). Threshold or criteria-string edits made in this session aren't included, and the per-region temp reports (`SEYRreport(1, 1).txt`) are never deleted.
- Fix: Call `SaveProject()` before exporting and delete the temp reports afterward.

**B26. Pass/Fail drag rounds thresholds to integers** (Medium)
- Where: `PassFailUtility.cs:195-196`.
- Problem: `Math.Round(...)` with no digits. For features whose score range is under 2 (the histogram already switches to `range/100` bins at `:82`), every threshold snaps to 0 or 1.
- Fix: Round to a precision based on the bin size.

**B27. Inspection Routine crashes on a region with no fails** (Medium)
- Where: `InspectionRoutine.cs:214`, `:199-202`.
- Problem: `DataIndex` stays `-1`, so typing in the reason box (`TextChanged`) or pressing 1-9 writes `FailReasons[-1]`.
- Fix: Return early when `DataRows.Length == 0`, or show a message and close.

**B28. Inspection Routine can show the wrong image** (Medium)
- Where: `InspectionRoutine.cs:165-183`.
- Problem: If a fail doesn't resolve to exactly one image, `ShowData` updates nothing, so the previous fail's image and counter stay on screen and the reason is recorded against the wrong picture.
- Fix: Clear the picture and update the counter in that case.

**B29. Export filenames use the last-clicked location** (Low)
- Where: `RegionBrowser.cs:281` sets `Text = all[0].Location()`. `:490` (Excel temp path) and `:643` (composite PNG names) then use `Text`.
- Impact: After clicking a cell, composites are saved as `RR 1, RC 1, R 3, …_(1, 1).png`.
- Fix: Use `ParseSEYR.FileName` (or an instance copy) for filenames.

**B30. `Data Rows` legend flags use substring matching** (Low)
- Where: `DataSheet.cs:219`.
- Problem: `legend.Contains(name)`, so `A` matches `AB`. Also, `SetUpDataRows` (`RegionBrowser.cs:732`) takes column names from the highest-ID legend, which isn't guaranteed to list every group.
- Fix: Split the legend on spaces and compare whole tokens.

**B31. Large-file split overwrites files when regions aren't contiguous** (Low, **Verify**)
- Where: `ParseSEYR.cs:503-513`, `:1032-1047`.
- Problem: A new file starts whenever `(RC, RR)` changes from the previous line. If a region's rows are interleaved, the same `{Text}_{ID}.seyrup` is written twice and the second overwrites the first.
- Fix: Group by region, or append when the file already exists.

**B32. `FlipAX`/`FlipAY` flip region coordinates by the B-grid size** (Low, **Verify**)
- Where: `ParseSEYR.cs:902-920`.
- Problem: `aGrid` is built from `GridDims[0..1]` (max **R/C**), but these lines flip **RR/RC**. `FlipAX` also uses `Width` (the R max) to flip a column.
- Impact: These are documented as experimental, but the math looks wrong unless the A and B grids are the same size.

**B33. ImageScroller ignores feature changes while paused** (Low)
- Where: `ImageScroller.cs:88`.
- Problem: `if (!Timer.Enabled) return;`
- Fix: Load the new feature and keep the timer state.

### 1.4 Advanced Tools (`AdvancedTools/*`)

**B8. Data Filter command bugs** (Medium)
- `DataFilter.cs:152`: `REPLACEEX` passes `cp.Command == Commands.COUNTEX`, which is always false, so exact replace never happens. Should be `== Commands.REPLACEEX`.
- `DataFilter.cs:490`: In `EVAL`, a non-numeric cell is added to the remainder and then still falls through the `switch` with `val = 0`, so the row is added a second time. Add `continue;`.
- `DataFilter.cs:167-191`: `EVAL`/`OPER` index `cp.Args[0..2]` and `NumberColumn[col]` without bounds checks. A short or bad command crashes the form, because `ExecuteCommand` has no try/catch. Check `cp.Args.Count >= 3` and the column range.
- `DataFilter.cs:311-312`: `IF … DELETE x` replaces `Data` with only the filtered subset, dropping every row that didn't match the `IF`. The non-subset path merges `DataRemainder` back in, and this path should too.
- `DataFilter.cs:91`: The input is stripped of `row`, `col`, `(` and `)` *everywhere*, so search terms like `arrow` or `color` are silently changed. Strip only whole tokens.
- `DataFilter.cs:300`: The delete count message is wrong when a subset is active.

**B34. 10Zone Cal Generator crashes with fewer than 3 valid positions** (Medium)
- Where: `CalGenerator.cs:133-141`, `:90`, `:177`.
- Problem:
  - If a paste yields only 1-2 valid lines, `rawPositions` contains `null`s (`Zed.Vec3` is an F# record, so a reference type) and `.Average()` throws.
  - `ValidatePosition` uses `double.Parse` on clipboard text outside any try/catch, so pasting non-numeric text crashes.
- Fix: Require 3 parsed positions before computing, and use `TryParse`.

**B35. 10Zone Cal header comment** (Low, **Verify** against the controller's parser)
- Where: `CalGenerator.cs:168`.
- Problem: The third banner line is `****…` with no leading `;`, unlike the first two.
- Impact: If the motion controller treats `;` as the only comment marker, that line is a syntax error in the generated cal file.

**B36. Stamp SEYR Parser accumulates data across files** (Medium)
- Where: `StampSEYR.cs:52-69`.
- Problem: `Counts` and `MaxPostCount` are reset, but `Data` isn't, so opening a second file appends to the first. An empty file also crashes on `lines[0]`.
- Fix: `Data.Clear()` and a length check.

**B37. Map Flip can push the old matrix back to the clipboard** (Low)
- Where: `MapFlip.cs:62-73`.
- Problem: With an empty or non-text clipboard, `arrBuilder[0]` throws before `_Input` and the label are updated. The label still says "contains a m x n matrix", and pressing a flip writes the *previous* matrix to the clipboard.
- Fix: Clear `_Input` and set the "not valid" label before returning.

### 1.5 Camera (`Apps/Camera/CameraViewer.cs`)

**B6. Frame bitmaps are never disposed** (High for long sessions)
- Where: `CameraViewer.cs:85-98`, `:122-136`.
- Problem: Every frame clones a full bitmap into `BackgroundImage` without disposing the previous one. GDI+ memory is native and the GC doesn't see it, so memory balloons and the app can throw `OutOfMemory` or show the red-X control.
  - The assignment also happens on the capture thread instead of the UI thread.
  - `DrawCrosshair` leaks a `Pen`, a `Graphics`, and the previous overlay bitmap.
- Fix: Marshal to the UI thread with `BeginInvoke`, swap the image, and dispose the old one. Wrap the `Pen`/`Graphics` in `using`.
- Compat: None.

**B38. Session-memory file is written on every pixel of a window drag** (Low)
- Where: `CameraViewer.cs:41`, `:202`.
- Problem: `LocationChanged` triggers serialization continuously while dragging. `File.OpenWrite` also doesn't truncate the file.
- Fix: Save on `ResizeEnd`/close only, and use `File.Create`.

### 1.6 App shell / update

**B39. Startup update check blocks the UI** (Medium)
- Where: `MainMenu.cs:183`, `Settings.cs:52-56`.
- Problem: `WebClient.DownloadString` runs synchronously in `MainMenu_Load`.
- Impact: On tool PCs with flaky DNS or a captive network, the main menu can freeze until the request times out (default 100 s).
- Fix: Run the check on a background task and update the button with `BeginInvoke`. It looks identical to the user.

**B40. "Click to update" keeps running after `Application.Exit()`** (Low)
- Where: `Settings.cs:36-44`.
- Problem: There is no `return` after `Application.Exit()`, so the code goes on to re-check the network while the app is closing.

---

## 2. Robustness & resource hygiene (no visible change)

These are leaks and fragile spots that pile up in an app left open all day.

- **GDI objects not disposed:**
  - `TogglePF` and *Ignore region* remove the whole `TableLayoutPanel` without disposing it, so every PictureBox and bitmap leaks (`RegionBrowser.cs:214,370`).
  - `HighightPoint` allocates a bitmap per click (`:379`).
  - Composite export calls `entry.Image` per tile and never disposes it (`DataSheet.cs:116,142`).
  - `ImageScroller` creates a `Pen` every timer tick (`ImageScroller.cs:78`).
  - Plot export helpers in MetroGraphs, Fingerprinting, Angleprinting, Plotter, and StampSEYR don't dispose their bitmaps or brushes.

  Repeated P/F toggles on a big wafer can eventually exhaust the 10k GDI handle limit.
- **Excel COM cleanup (B10):** `RegionBrowser.cs:500-545` never releases `Application`/`Workbook`/`Worksheet`/`Range` COM objects, and there's no `try/finally`, so an exception mid-export leaves an invisible `EXCEL.EXE` running. Add `try/finally` with `Marshal.ReleaseComObject` (or `Marshal.FinalReleaseComObject`) in reverse order, then `GC.Collect(); GC.WaitForPendingFinalizers();`.
- **Cross-thread UI access:** `PlotWorker_DoWork` reads `CriteriaOLV.Objects` on a worker thread (`ParseSEYR.cs:823,838`). Capture the list on the UI thread before `RunWorkerAsync`.
- **`Application.DoEvents()` re-entrancy:** It's used per line while parsing (`Plotter.cs:212`) and in `ToggleInfo` (`ParseSEYR.cs:436`), so users can click or close mid-operation. That's low risk today, but it explains some "random" exceptions.
- **`OnFormClosing` overrides skip `base.OnFormClosing(e)`** (`MainMenu.cs:26`, `CameraViewer.cs:56`), so `FormClosing` subscribers never fire.
- **`MainMenu.CreateForm` allocates a throwaway `new Form()`** (`MainMenu.cs:63`). Use `Form form = null;`.
- **Empty `catch` blocks** in SEYR, the plotter, and Map Flip hide real errors. Even a `Debug.WriteLine(ex)` or a small log file in `%LOCALAPPDATA%\XferSuite` would make field bug reports much easier. Optionally add a global `Application.ThreadException` / `AppDomain.UnhandledException` logger in `Program.cs` that **only** writes a log and keeps the default dialog.
- **Fragile update parsing:** `Settings.cs:57-61` regex-scrapes the tags JSON and takes `matches[1]`. It works today (verified: the API currently returns `v4.11` first, sorted by version), but any field-order change in GitHub's JSON breaks it silently. Prefer `/releases/latest` → `tag_name` with a real JSON parse. `DataContractJsonSerializer` is in-box, so no new dependency is needed.
- **Yield-string formatting relies on overflow:** In `DataSheet.cs:94` and `RegionBrowser.cs:137`, `(int)Math.Log10(0)` is undefined behavior in C#. A 0% region currently formats correctly only because of unchecked integer wraparound. Special-case 0 (and 100).

## 3. Performance (no visible change)

| Where | Issue | Suggestion |
|---|---|---|
| `Plotter.cs:243` | O(n²) backup during parse | See B4 |
| `MetroGraphs.cs:383-386` + `Functions.fs:18-20` | `normVal` rebuilds the Normal distribution (mean + stddev over all data) for every 0.01 µm step | Build `Normal` once per series |
| `MetroGraphs`/`Fingerprinting`/`Angleprinting` | `Metro.getPrint` filters the full array once per print, several times per redraw | `GroupBy` once in the constructor and reuse the groups |
| `Fingerprinting.cs:211`, `Angleprinting.cs:198` | One OxyPlot series per vector or point; slow for >10k devices and on every resize | Keep the look the same, but consider caching models and only rebuilding axes on resize |
| `DataEntry.cs:26` | `Feature` property linear-scans `Project.Features` on every access (hot in `Criteria`, image loads, `ShowImages`) | Resolve once at load and store the reference |
| `DataEntry.cs:47`, `DataSheet.cs:64`, `DataSheet.cs:180-190` | `SetPixel`/`GetPixel` per pixel | `LockBits` for image decode and sheet rendering |
| `Plotter.cs:424` | `List.IndexOf` per point for color buckets, which is O(n·k) and bad at `ColorRounding` 6-10 | `Dictionary<double,int>` |
| `ParseSEYR.cs:827` | `Data.Where(...)` per sheet | Pre-group by `(RR, RC)` |
| `MapFlip.cs` | String concatenation in nested loops | `StringBuilder` |
| `Metro.verify`/`reader` | Whole file read twice (verify, then load) | Read the header line only in `verify` |

## 4. Build, CI & release

- **CI only runs on pushes to `master`** (`.github/workflows/dotnet.yml`), so PRs and `develop` are never built. Add `pull_request` and `develop` triggers.
- **CI action versions are old** (`actions/checkout@v3`, `microsoft/setup-msbuild@v1.1`, NuGet 5.x) and on deprecated Node runtimes. Bump to current majors.
- **CI builds a different configuration than what ships.** CI builds `Release|AnyCPU` while the installer packages `bin\x64\Release`. Build `/p:Platform=x64` in CI so it tests what ships.
- **The installer script is machine-specific:** `Setup/XferSuiteSetup.iss` hard-codes `F:\source\XferSuite\...` and lists every DLL by hand. Use a relative `#define SourceDir` and a wildcard `Source: "{#SourceDir}\*.dll"` so new dependencies aren't silently left out. Shipping `.pdb`s is fine and useful for stack traces.
- **The update channel is "whatever setup exe is on `master`"**, so a bad commit to `Setup/XferSuiteSetup.exe` goes straight to every user who clicks update, with no integrity check. Non-breaking improvement:
  1. Keep the `master` raw path working, since old clients use it.
  2. Also attach the setup to each GitHub Release.
  3. Have new clients download the release asset and check its SHA-256 (published in the release notes or a sidecar file).
- **Version is defined in three places:** `MainMenu.cs:11-12`, `XferSuiteSetup.iss:5`, and `AssemblyInfo.cs` (stuck at `1.0.0.0`). **Caution:** user settings (`Properties.Settings`) are stored under a path that includes the assembly version. Today `1.0.0.0` never changes, so settings survive upgrades. If you sync `AssemblyVersion` to 4.x, also add a one-time `Properties.Settings.Default.Upgrade()` (guarded by an `UpgradeRequired` setting), or every user's SEYR fonts, palette, and Excel offsets reset. Safest option: leave `AssemblyVersion` alone and set only `AssemblyFileVersion`/`AssemblyInformationalVersion`.
- **`App.config` binding redirects point at old versions:** FSharp.Core → 5.0.0.0 while 6.0.0.0 is referenced, and System.Drawing.Common → 4.0.0.2 while 7.0.0.0 is referenced. `AutoGenerateBindingRedirects` probably fixes this in the built `XferSuite.exe.config`. **Verify** the shipped config, and if so, delete the stale hand-written entries.
- **The `XferHelper` F# project targets `net462`** and pulls `MathNet.Numerics.FSharp` while only `MathNet.Numerics.dll` is shipped. It works today, but aligning it to `net472` with the main app is cheap.
- **There are no tests.** The F# `XferHelper` module is pure functions and easy to cover: `Metro.verify`/`toPosition`, `Zed.toPosition`, plane fit, `rescore`. A small xUnit/Expecto project run in CI would have caught B1, B5, B7 and B14. The SEYR grid math (`DataSheet.Insert`/`CreateCycleRC`) is also worth a few cases.
- **`XferHelper/Script.fsx` is empty.** Remove it or put sample usage in it.

## 5. Latent risk: culture-sensitive parsing

Throughout the codebase, `double.Parse`, `float.Parse`, `DateTime.Parse`, `ToString()` and `$"{x}"` use the **current culture**:

- `DataEntry.cs:63-77,121`
- `Plotter.cs:222-235`
- `Scan.cs:40-42`
- `CalGenerator.cs`
- `StampSEYR.cs`
- `DataFilter.cs`
- `PrintLogParser.cs`
- `InspectionRoutine.cs:167-168` (splits on `,`)

The F# side uses invariant culture. On any PC set to a comma-decimal locale (de-DE, fr-FR, …), files fail to parse or round-trip incorrectly. SEYR `UpdateRaw` would write `1,5`, which then breaks the CSV-style data rows.

- If all tool PCs are en-US, this is latent. Record it as a known constraint (README or wiki).
- If not, switch file I/O to `CultureInfo.InvariantCulture`. **Compat:** this changes output only on non-US machines, and it fixes it there.

## 6. Items checked and found OK (to save the next person time)

- **Update tag ordering.** I suspected that `v4.9` would sort before `v4.11` and break update detection. Checked against the live API: GitHub returns tags version-sorted (`v4.11, v4.10, v4.9…`), and `/releases/latest` is `v4.11`. Only fragile (see §2), not broken.
- **`OrderBy(a).OrderBy(b)`** in `ParseSEYR.cs:938` and `StampSEYR.cs:82` looks like a missing `ThenBy`. Because LINQ's `OrderBy` is stable, the result equals `OrderBy(b).ThenBy(a)`, so behavior is correct. Rewrite as `OrderBy(b).ThenBy(a)` for readability only.
- **`Metro.Position.PrintNum`** off-by-one (starts at 2): never read anywhere, so it's harmless dead code.
- **`GetActivePictureBox` `Tag ==` reference comparison** (`RegionBrowser.cs:408`) works, because both tags are the same boxed object.
- **`ExtractFile` overwrite semantics** are fine once B3/B21 are addressed.

## 7. Questions for the maintainer

1. **B9:** Is the 3σ auto-fit supposed to override saved Pass/Fail thresholds on every open?
2. **MetroGraphs histogram:** The "3Sigma" bars are drawn at `median ± threeSig/2`, i.e. ±1.5σ, a total width of 3σ (`MetroGraphs.cs:373-374`). Is that the intended reading of "3 Sigma"?
3. **Fingerprint/Angleprint PNG export** uses `Height = plot.Width` (square). Intentional?
4. **B5:** Does any downstream tool consume XYZ-plotter exports and expect the current (inverted) Z?
5. **B24:** Do any scripts key off the SEYR criteria **ID numbers** in exports? (That decides how conservative the collision fix needs to be.)
6. Are all deployment PCs en-US (§5)?

## 8. Suggested order of work

1. **Small, safe, high value:** B1, B4, B8 (`REPLACEEX` + `EVAL` `continue`), B11, B16, B19, B22, B27, B34, B36, and the camera disposal (B6). Each is a few lines with no visible change except fixing the bug.
2. **Needs a quick data check first:** B2, B5, B7, B9, B12, B35. These change numbers or outputs, so verify with real files and note them in the CHANGELOG.
3. **Structural but invisible:** B3 (per-window temp folders and instance `Project`), B15 (instance plotter config), B10 (Excel COM cleanup), and the resource hygiene in §2.
4. **Build/release:** CI on PRs and x64, relative installer paths, a test project for `XferHelper`, and the release-asset update channel.
5. **Performance**, as users report slowness. B4 and the `normVal` fix give the biggest return.
