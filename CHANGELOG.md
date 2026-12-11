# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Print Cycle Simulation replaces the XYZ Plotter on the main menu. Open an XferPrint recipe (`.xrec`) and a transfer map (`.xmap`) or cycle file (`.csv`, `.txt`), then play or step through the prints to see where each one picks, prints and cleans on the tool. It follows the map's loop count and the recipe's auto clean settings, shows when the cleaning tape is indexed, and highlights each print with map coordinates or stamp posts the recipe doesn't have, positions outside the stage, a clean with stamp posts off the cleaning tape, or a chiplet or print site an earlier print in the same loop already used, on the plot and in the print list, with the reason in its tooltip and the status bar. It opens on a demo, and a real recipe or map uses `C:\XferPrint\XferPrintConfig.xml` for the wafers, stage and cleaning tape when the PC has one; "Open Config" opens another. A config missing any of these still opens, and the status bar says what's missing. Zoomed in to a region, it draws each chiplet and device site. The settings choose the colors and what is shown.
- A Quality tab in Inline Positions replaces the Fingerprint and Angleprint windows. One plot switches between Vectors, Angle and the score and contrast columns, shows only the data left after the filters, and zooms to the prints picked in the print list. Its settings are in the Inline Positions settings, starting with "Print".
- Inline Positions reads the `Target_Score`, `Target_Contrast`, `Source_Score` and `Source_Contrast` columns when a file has them, and can filter on them as `TScore`, `TContrast`, `SScore` and `SContrast`.
- The print list shows each print's best-fit rotation (µrad) with a small picture, and "Copy Stats" copies every print's stats, including its scale and residual 3σ.
- "Color prints by entropy" colors each print from 0 (values all alike) to 1 (spread evenly), on a scale that compares fairly across prints. Prints with fewer than 2 values are gray.
- "Print Remove Fitted Transform" removes each print's best-fit shift, rotation and scale, so the plot, pass/fail and entropy show only the error left over.

### Changed

- The Print Cycle Simulation button on the main menu has a new icon: a circle that dissolves from solid black into a grid of chiplets.
- "Print Remove Median Error" is now on by default, and "Print Vector Magnitude" defaults to 1500 (was 200).
- The Fingerprint entropy settings are replaced by the entropy option on the Quality tab.
- Clicking empty space or the only selected print clears the print list selection, and all prints are plotted again.
- Inlinepositions files open faster and are read by column name, so column order, extra columns and spaces in the header no longer matter. The "Invalid file" message lists any missing columns.
- Plots draw faster on large files and files with many prints.
- Updates now download the installer from the latest GitHub release and check its SHA-256 before running it.
- The file version of `XferSuite.exe` now matches the app version.
- Behind the scenes: unit tests, automatic version checks and releases in CI, a portable installer script, and code cleanup.

### Removed

- The XYZ Plotter and the 10Zone Cal Generator advanced tool.

### Fixed

- The update check no longer fails when many computers share a network, no longer freezes the app at startup or while downloading, and reads versions like `v5.0.1` correctly.
- Inlinepositions files with bad rows, or still being written by the printer, now open with those rows skipped instead of crashing.
- Opening a single-format Inlinepositions file no longer breaks how later files are read.
- PASS, FAIL and NA are recognised however many spaces surround them.
- Inline Positions filters now apply to the box, sigma and yield plots, and prints with 0% yield now show on the yield plot.
- Inline Positions no longer crashes, or shows `NaN%`, when every position is filtered out.
- Plots redraw after the window is maximized or snapped, "Save Plot" keeps the on-screen X:Y scale, and saving no longer leaks memory.
- With "Print Remove Median Error" on, a position with no error value no longer empties the Quality plot and print stats.
- The print list no longer flickers when prints are selected.
- The Camera viewer no longer leaks memory with every frame, and reliably saves and restores its layout on every PC, even with the camera unplugged, a monitor disconnected or a damaged layout file from an older version.
- Unexpected errors show a short message and are logged to `%LOCALAPPDATA%\XferSuite\error.log`.
