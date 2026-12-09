# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- An `XferHelper.Tests` project with unit tests for the `Stats`, `Metro` and `Placement` functions. It includes a regression test for the bug where a single-format file changed how later files were parsed. The tests also cover malformed and truncated rows, header variants (a byte order mark, line endings, trailing whitespace), every Inline Positions filter field and operator, `Stats` on empty and single-value data, and `Placement` on positions along one line. CI runs the tests on every push and pull request.
- `scripts/Set-Version.ps1` sets the version everywhere it is defined and starts its CHANGELOG section. CI fails if the versions disagree, or, for `master`, if the version isn't newer than the latest release or has no CHANGELOG section.
- Pushes to `master` publish a GitHub release for the new version, with the installer and its SHA-256 attached and the CHANGELOG section as release notes.
- Each print in the Fingerprint print list now shows its best-fit rotation (µrad) of the placement error, with a small picture.
- A "Copy Stats" button in the Fingerprint window copies every print's stats, with its region, the file name, the thresholds and whether the median error is removed.
- Inline Positions reads the `Target_Score`, `Target_Contrast`, `Source_Score` and `Source_Contrast` columns when a file has them. The Quality tab can map each of them across the wafer, and the data filters can filter on them as `TScore`, `TContrast`, `SScore` and `SContrast`.
- A "Color prints by entropy" option on the Quality tab colors each print by how spread out its values are for the chosen plot, from 0 (all alike) to 1 (spread evenly), with a color bar. Every print is measured on the same bins, so prints can be compared. A print is measured against how spread out its number of values can be, so a print with few values compares fairly with a large one, and a print with fewer than 2 values has no entropy and is drawn gray. The plot's tooltips and Copy Stats show each print's value.
- A "Print Remove Fitted Transform" setting for the Quality tab fits each print's shift, rotation and scale to its placement errors within the print thresholds of the print's own median error, and subtracts them. A print shifted further than the thresholds still has its shift removed, and "Print Remove Median Error" has no effect while the setting is on. The Vectors plot, pass/fail against the print thresholds and the entropy then show only the error the transform can't explain; the Angle plot keeps its angle errors but shows only the positions that pass on that residual. While the setting is on, each print's picture in the print list shows the correction: an orange dashed outline at the rotation that was removed, and the solid outline at the rotation left. Copy Stats now also lists each print's scale (ppm) and its residual 3σ in X and Y (of the positions shown, when the setting is on), to show how much of the error is systematic, and whether the setting is on.

### Changed

- The Fingerprint and Angleprint windows are now one plot on the new Quality tab of Inline Positions, replacing the "Show Fingerprint Plots" and "Show Angleprint Plots" buttons. A list next to the plot switches between Vectors (Fingerprint), Angle (Angleprint) and the score and contrast columns. The print list, Save Plot and Copy Stats work as they did in the Fingerprint window, and the plot shows the data left after the Inline Positions filters. Their settings are in the Inline Positions settings, named with "Print" in front so they sort together: Print Vector Magnitude, Print Angle Magnitude, Print Threshold X and Y, and Print Remove Median Error. The Angle plot now zooms to the prints picked in the print list, and its thresholds are centered on the median error when it's removed, as in the Vectors plot.
- The Fingerprint "ShowEntropy", "EntropyLowerBound" and "EntropyUpperBound" settings are removed, replaced by the entropy option on the Quality tab.
- In the Quality tab's print list, clicking the only selected print again, clicking empty space, or ctrl-clicking away the last selected print clears the selection. With no prints selected, every print is plotted, and double-clicking clears the selection too, so the highlighted prints always match the plot.
- `RemoveMedianError` now defaults to `True` for Fingerprint plots.
- `VectorMagnitude` now defaults to 1500 for Fingerprint plots, up from 200.
- Fingerprint plots now zoom to fit the prints being shown, including the tips of the vectors, so selecting prints in the print list frames just those prints.
- Resolve all VisualStudio warnings in the codebase.
- Internal cleanup with no visible change: the Main Menu, Settings and Camera windows now call the base `OnFormClosing` handler, and opening a tool no longer creates an unused throwaway window.
- The update check now reads the latest published GitHub release instead of scraping the tag list, so a change in GitHub's response layout can't break it.
- Inline Positions draws the histogram normal curves faster on large files.
- Opening an Inlinepositions file is faster, because the format check reads only the header instead of the whole file.
- Inlinepositions files are now read by column name instead of by fixed column positions, so a file with its columns in a different order, an extra column or trailing spaces in its header opens normally. A file with none of the `Target_RR`, `Target_RC`, `Target_R` and `Target_C` columns is still read as one print. A file with only some of them, or without another column that Inline Positions needs, is rejected, and the "Invalid file" message now lists the missing columns.
- Inline Positions, Fingerprint and Angleprint redraw faster on files with many prints.
- Fingerprint and Angleprint draw and show hover details faster on large prints. They now draw every arrow or point in one plot series instead of one series each, and Fingerprint works out each print's color range once instead of once per arrow. The plots look the same.
- CI now runs on pull requests and on pushes to `develop` as well as `master`, builds the whole solution as `Release|x64` (the configuration the installer ships), and uses current versions of the checkout, MSBuild and NuGet actions.
- The installer script uses paths relative to itself instead of a fixed `F:\source\XferSuite` folder, so it builds from any clone. It picks up the build output with wildcards instead of a hand-written file list, and no longer ships the unused XML doc files.
- Updating now downloads the installer attached to the latest GitHub release instead of the copy committed to `master`, and checks it against the release's published SHA-256 before running it. If the check fails, the download is deleted and the download page opens instead, or a message gives its address if it can't be opened. Either way, the update button keeps working.
- Removed the stale binding redirects from `App.config`. They pointed at FSharp.Core 5.0.0.0 and System.Drawing.Common 4.0.0.2, which aren't shipped, and at Fizzler and `System.Runtime.CompilerServices.Unsafe`, which nothing uses. The build already generates any redirects the app needs.
- The `XferHelper` project now targets .NET Framework 4.7.2 like the app, instead of 4.6.2, and its empty `Script.fsx` is gone.
- The file version and product version of `XferSuite.exe` now match the app version instead of `1.0.0.0`. `AssemblyVersion` stays at `1.0.0.0` so saved settings are kept.
- Internal cleanup with no visible change: the Inline Positions "Save Summary" image now names the plots it includes instead of finding them by tab position, so rearranging the tabs can't change or break it.
- Internal cleanup with no visible change: removed the unused print number that Inline Positions, Fingerprint and Angleprint stored on every position, which was also one higher than it should have been.

### Fixed

- The Quality tab's print list no longer flickers when prints are selected. It now redraws all its entries only when the rotations it shows change, such as after changing a print setting, and draws each entry in one step.
- The update check no longer fails with "Check Network Connection" when many computers share one network. It used the GitHub API, which allows each internet address only 60 requests an hour, so every XferSuite start on the network used up the same allowance. It now finds the latest release from the GitHub releases page instead. If GitHub answers with an error, the button now says "Update Check Failed" instead of blaming the network.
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
- Opening an Inlinepositions file that has a bad row, such as a last line the printer is still writing, a missing column or a value that isn't a number, no longer crashes the app. Those rows are skipped, and Inline Positions says how many were skipped. Files that the printer still has open can now be opened too.
- An unexpected error now shows a short message instead of the default crash dialog, and its details are saved to `%LOCALAPPDATA%\XferSuite\error.log`.
- The Camera viewer now restores its window size, rotation, crosshair and camera list setting even when the saved camera is slow to start or unplugged. A window saved on a monitor that is no longer connected opens on a connected one, and closing the viewer while it is minimized or maximized no longer makes it reopen off-screen or as a bare title bar.
- The Camera viewer now saves its layout on every PC: next to XferPrint's layouts when that folder exists, as before, and in `%LOCALAPPDATA%\XferSuite` otherwise. The layout is now an XML file, and a layout saved by an older version is carried over the first time the viewer opens.
- Inline Positions now recognises PASS, FAIL and NA in an Inlinepositions file however many spaces surround them. Before, a file without exactly one space on each side counted every position as neither missing nor failed.
- The Inline Positions error scatter plot now says "No data" instead of showing `NaN%` yields when every position is filtered out.
- The update check now reads a release tag with three parts, such as `v5.0.1`, as version 5.0 instead of 5.1.
- Downloading an update no longer freezes the app. The update button shows the download progress, and clicking it again while it downloads does nothing. If the download fails, the GitHub releases page opens instead of the old download page, which still offers the retired installer copy from `master`.
- Inline Positions, Fingerprint and Angleprint plots now redraw after the window is maximized, restored or snapped with Windows+Arrow, instead of staying stretched until the window is dragged. Moving the window without resizing it no longer redraws the plots.
