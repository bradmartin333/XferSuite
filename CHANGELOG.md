# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Fingerprint plots now have a stats table below the plot, with a row for all selected prints and one per print. It shows the count, mean X/Y error, 3σ X/Y, best-fit rotation (µrad) and scale (ppm), residual 3σ after removing that fit, and the principal axes of the error spread. The table covers the devices drawn on the plot, those within the thresholds.
- Angleprint plots have the same table for angle error: count, mean, 3σ, minimum and maximum.
- Both windows show how the plot is scaled: the vector length per µm for Fingerprint, and the marker size per unit of angle error for Angleprint. Fingerprint also shows the median that was removed.
- A "Copy Stats" button copies the table, with the file name and thresholds, as tab-separated text for pasting into Excel when comparing tools against a baseline.

- `RemoveMedianError` now defaults to `True` for Fingerprint plots.
- Resolve all VisualStudio warnings in the codebase.
- Internal cleanup with no visible change: the Main Menu, Settings and Camera windows now call the base `OnFormClosing` handler, and opening a tool no longer creates an unused throwaway window.
- The update check now reads the latest published GitHub release instead of scraping the tag list, so a change in GitHub's response layout can't break it.
- Inline Positions draws the histogram normal curves faster on large files.
- Opening an Inlinepositions file is faster, because the format check reads only the header instead of the whole file.
- Inline Positions, Fingerprint and Angleprint redraw faster on files with many prints.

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
