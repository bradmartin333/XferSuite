# XferSuite Maintenance Review

## Top priorities

| Severity | Area | Issue |
|---|---|---|
| High | Inline Positions | Single-format flag is never reset |
| High | Camera | Frame bitmaps are never disposed |
| Medium | Startup | Update check blocks the UI |
| Medium | Inline Positions | Data filters break print grouping |
| Medium | Inline Positions | 0% yield prints missing from the yield plot |

---

## Bugs

### Inline Positions (`XferHelper/Functions.fs` `Metro`/`Stats`, `Apps/InlinePositions/*`)

**Single-format flag is never reset** (High)
- Where: `XferHelper/Functions.fs:43`, `:45-58`.
- Problem: `verify` sets `single <- true` for single-format files but never sets it back to `false` for normal files. `toPosition` reads it on every row.
- Impact: Open a single-format Inlinepositions file, then a normal one, and the normal one is parsed with the wrong column map. You get garbage numbers or a parse exception. It also bites later: the **Fingerprint** and **Angleprint** buttons call `Metro.data(_Path)` again (`MetroGraphs.cs:727,734`), so an older window can re-read its file with whatever the flag was last set to.
- Fix: Set `single <- false` in the other branches of `verify`. Better: have `reader` detect the format from the file's own header so nothing global is involved.
- Compat: None. Correct files parse the same way.

**Data filters break print grouping** (Medium)
- Where: `MetroGraphs.cs:140-158`, `:753`.
- Problem: `InitializeData()` adds to `_Prints` without clearing it. After **Apply Data Filters**, the print list keeps prints that may no longer exist, so box/sigma/yield plots show stale print slots.
- Fix: `_Prints.Clear()` at the top of `InitializeData()`.

**0% yield prints missing from the yield plot** (Medium)
- Where: `MetroGraphs.cs:590-594`.
- Problem: `if (FYld == 0) continue;` skips the print.
- Impact: The worst prints disappear from the plot whose job is to flag bad prints.
- Fix: Plot them as a red point at 0%.
- Compat: Visible change (an extra red point). It's a correction, but tell users.

**All-missing data crashes the plot windows** (Low)
- Where: `MetroGraphs.cs:234`, `Fingerprinting.cs:258`, `Angleprinting.cs:165`.
- Problem: `.Min()`/`.Max()` on an empty array throws when every position is missing or got filtered out.
- Fix: Guard and fall back to a default axis range.

### Camera (`Apps/Camera/CameraViewer.cs`)

**Frame bitmaps are never disposed** (High for long sessions)
- Where: `CameraViewer.cs:85-98`, `:122-136`.
- Problem: Every frame clones a full bitmap into `BackgroundImage` without disposing the previous one, and the assignment happens on the capture thread. GDI+ memory is native and the GC doesn't see it, so memory grows and the app can throw `OutOfMemory` or show the red-X control. `DrawCrosshair` also leaks a `Pen`, a `Graphics`, and the previous overlay bitmap.
- Fix: Marshal to the UI thread with `BeginInvoke`, swap the image, and dispose the old one. Wrap the `Pen`/`Graphics` in `using`.
- Compat: None.

**Session-memory file is written on every pixel of a window drag** (Low)
- Where: `CameraViewer.cs:41`, `:202`.
- Problem: `LocationChanged` triggers serialization continuously while dragging. `File.OpenWrite` also doesn't truncate the file.
- Fix: Save on `ResizeEnd`/close only, and use `File.Create`.

### App shell / update

**Update check blocks the UI** (Medium)
- Where: `MainMenu.cs:183`, `Settings.cs:52-56`.
- Problem: `WebClient.DownloadString` runs synchronously in `MainMenu_Load`. On tool PCs with flaky DNS, the main menu can freeze until the request times out (default 100 s).
- Fix: Run the check on a background task and update the button with `BeginInvoke`. It looks identical to the user.

**"Click to update" keeps running after `Application.Exit()`** (Low)
- Where: `Settings.cs:36-44`.
- Problem: There is no `return` after `Application.Exit()`.

---

## Robustness, resource hygiene & performance (no visible change)

- **Bitmaps not disposed:** plot export helpers in MetroGraphs, Fingerprinting and Angleprinting don't dispose their bitmaps or brushes (`MetroGraphs.cs:653,685,696`, `Fingerprinting.cs:397-404`, `Angleprinting.cs:222-230`).
- **`OnFormClosing` overrides skip `base.OnFormClosing(e)`** (`MainMenu.cs:26`, `CameraViewer.cs:56`), so `FormClosing` subscribers never fire.
- **`MainMenu.CreateForm` allocates a throwaway `new Form()`** (`MainMenu.cs:63`). Use `Form form = null;`.
- **Empty `catch` blocks** hide real errors. Optionally add a global `Application.ThreadException` / `AppDomain.UnhandledException` logger in `Program.cs` that **only** writes to `%LOCALAPPDATA%\XferSuite\logs` and keeps the default dialog.
- **Fragile update parsing:** `Settings.cs:57-61` regex-scrapes the tags JSON and takes `matches[1]`. It works today (the API returns `v4.11` first, sorted by version), but a field-order change breaks it silently. Prefer `/releases/latest` → `tag_name` with a real JSON parse.
- **Performance (Inline Positions):**
  - `normVal` rebuilds the Normal distribution for every 0.01 µm step (`MetroGraphs.cs:383-386`, `Functions.fs:18-20`). Build it once per series.
  - `Metro.getPrint` filters the full array once per print, several times per redraw. Group once in the constructor.
  - Fingerprint and Angleprint create one OxyPlot series per device (`Fingerprinting.cs:211`, `Angleprinting.cs:198`), which is slow above ~10k devices and on every resize.
  - `Metro.verify` reads the whole file just to check the header.

---

## Build, CI & release

- **CI only runs on pushes to `master`** (`.github/workflows/dotnet.yml`). Add `pull_request` and `develop` triggers.
- **CI action versions are old** (`actions/checkout@v3`, `microsoft/setup-msbuild@v1.1`, NuGet 5.x). Bump to current majors.
- **CI builds a different configuration than what ships.** CI builds `Release|AnyCPU` while the installer packages `bin\x64\Release`. Build `/p:Platform=x64`.
- **The installer script is machine-specific:** `Setup/XferSuiteSetup.iss` hard-codes `F:\source\XferSuite\...` and lists every DLL by hand. Use a relative `#define SourceDir` and wildcard sources.
- **The update channel is "whatever setup exe is on `master`"**, with no integrity check. Non-breaking improvement:
  1. Keep the raw `master` path working, since old clients use it.
  2. Also attach the setup to each GitHub Release.
  3. Have new clients download the release asset and verify its SHA-256.
- **Version is defined in three places:** `MainMenu.cs:11-12`, `XferSuiteSetup.iss:5`, and `AssemblyInfo.cs` (stuck at `1.0.0.0`). **Leave `AssemblyVersion` alone.** User settings are stored in a folder named after it, so changing it would reset everyone's saved settings. Sync `AssemblyFileVersion`/`AssemblyInformationalVersion` instead.
- **`App.config` binding redirects point at old versions** (FSharp.Core → 5.0.0.0, System.Drawing.Common → 4.0.0.2) while newer ones are referenced. **Verify** the generated `XferSuite.exe.config`, then delete the stale hand-written entries.
- **The `XferHelper` F# project targets `net462`**, but the app targets `net472`. Align them.
- **There are no tests.** The `XferHelper` `Metro`/`Stats` functions are pure and easy to cover; a test would have caught the single-format flag bug. Add a small test project and run it in CI on every PR.
- **`XferHelper/Script.fsx` is empty.** Remove it.

## Suggested order of work

1. **Small, safe fixes:**
   - single-format flag (plus an `XferHelper` regression test);
   - camera frame disposal;
   - data filters breaking print grouping;
   - the all-missing-data crash;
   - the blocking update check;
   - the missing `return` after `Application.Exit()`;
   - the `base.OnFormClosing` calls.
2. **Visible change, check with users first:** 0% yield prints on the yield plot.
3. **Build/release:** CI on PRs and x64, a small test project, relative installer paths, and the release-asset update channel.
4. **Robustness and performance**, as users report slowness or crashes.
