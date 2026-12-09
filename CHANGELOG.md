# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- An `XferHelper.Tests` project with unit tests for the `Stats`, `Metro` and `Placement` functions. It includes a regression test for the bug where a single-format file changed how later files were parsed. CI runs the tests on every push and pull request.
- `scripts/Set-Version.ps1` sets the version everywhere it is defined and starts its CHANGELOG section. CI fails if the versions disagree, or, for `master`, if the version isn't newer than the latest release or has no CHANGELOG section.
- Pushes to `master` publish a GitHub release for the new version, with the installer and its SHA-256 attached and the CHANGELOG section as release notes.
- Each print in the Fingerprint print list now shows its best-fit rotation (µrad) of the placement error, with a small picture.
- A "Copy Stats" button in the Fingerprint window copies every print's stats, with its region, the file name, the thresholds and whether the median error is removed.

### Changed

- `RemoveMedianError` now defaults to `True` for Fingerprint plots.
- `VectorMagnitude` now defaults to 1500 for Fingerprint plots, up from 200.
- Fingerprint plots now zoom to fit the prints being shown, including the tips of the vectors, so selecting prints in the print list frames just those prints.
- Resolve all VisualStudio warnings in the codebase.
- Internal cleanup with no visible change: the Main Menu, Settings and Camera windows now call the base `OnFormClosing` handler, and opening a tool no longer creates an unused throwaway window.
- The update check now reads the latest published GitHub release instead of scraping the tag list, so a change in GitHub's response layout can't break it.
- Inline Positions draws the histogram normal curves faster on large files.
- Opening an Inlinepositions file is faster, because the format check reads only the header instead of the whole file.
- Inline Positions, Fingerprint and Angleprint redraw faster on files with many prints.
- CI now runs on pull requests and on pushes to `develop` as well as `master`, builds the whole solution as `Release|x64` (the configuration the installer ships), and uses current versions of the checkout, MSBuild and NuGet actions.
- The installer script uses paths relative to itself instead of a fixed `F:\source\XferSuite` folder, so it builds from any clone. It picks up the build output with wildcards instead of a hand-written file list, and no longer ships the unused XML doc files.
- Updating now downloads the installer attached to the latest GitHub release instead of the copy committed to `master`, and checks it against the release's published SHA-256 before running it. If the check fails, the download is deleted and the download page opens instead.
- Removed the stale binding redirects from `App.config`. They pointed at FSharp.Core 5.0.0.0 and System.Drawing.Common 4.0.0.2, which aren't shipped, and at Fizzler and `System.Runtime.CompilerServices.Unsafe`, which nothing uses. The build already generates any redirects the app needs.
- The `XferHelper` project now targets .NET Framework 4.7.2 like the app, instead of 4.6.2, and its empty `Script.fsx` is gone.
- The file version and product version of `XferSuite.exe` now match the app version instead of `1.0.0.0`. `AssemblyVersion` stays at `1.0.0.0` so saved settings are kept.
- The main menu has a new layout in the logo's colors: a large labeled tile for each tool, a blue-to-green accent strip along the top that fades into the background and a Settings button underneath. When an update is available, the Settings button turns green and reads "Update to vX.Y" instead of switching to a picture.

### Removed

- **Breaking:** The XYZ Plotter (HeightSensorLog), the SEYR parser (region browser, Pass/Fail, inspection and cycle files) and the Advanced Tools window (GridMaker, Data Filtering, Stamp SEYR Parser, Map Flip, 10Zone Cal Generator, uTP Log Parser and Swap AB Grid) are gone. They stay available in the v4.11 installer. XferSuite now has Inline Positions and the Camera Viewer.
- The saved SEYR settings, which were the only user settings XferSuite kept.
- The dependencies only those tools used: Excel interop (Excel no longer needs to be installed), Accord.Statistics and Accord.Math, ScottPlot, ObjectListView, GridMaker, and the height-scan (`Zed`) module of `XferHelper`.

### Fixed

- Fingerprint and Angleprint PNG exports now match the plot window's size instead of always being square, so the exported map keeps the same X:Y scale as on screen.
- Opening a single-format Inlinepositions file no longer causes later normal files (and the Fingerprint/Angleprint windows) to be parsed with the wrong columns. Each file is now parsed by its own header.
- Applying data filters in Inline Positions no longer leaves filtered-out prints in the box, sigma and yield plots.
- Prints with 0% functional yield now appear as red points on the Inline Positions yield plot instead of being left off.
- Inline Positions, Fingerprint and Angleprint windows no longer crash when every position is missing or filtered out.
- The Camera viewer no longer leaks memory with every video frame, so it can stay open for long sessions without slowing down or crashing.
- The Camera viewer no longer rewrites its session-memory file continuously while the window is dragged. It saves when a move or resize ends and when the window closes.
- Clicking "Click here to update" no longer runs another update check after the installer has been launched and the app is closing.
- The main menu no longer freezes at startup while checking for updates on a slow or offline network. The check now runs in the background.
- Saving Inline Positions, Fingerprint and Angleprint plots no longer leaks image memory.
- Fingerprint and Angleprint now show only the data left after the filters applied in Inline Positions, instead of every print in the file. Their print list and Copy Stats match the filtered data too.
