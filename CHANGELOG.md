# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Fingerprint plots now have stats tables below the plot, with a row for each selected print, numbered as in the print list. They show the best-fit rotation (µrad) and scale (ppm) of the placement error, and the direction of the error spread's major axis (°). The stats cover the devices drawn on the plot, those within the thresholds.
- Angleprint plots have similar tables for angle error: count, mean, 3σ, minimum and maximum.
- Each stats table is shaded so prints can be compared at a glance: blue for negative and red for positive values, and white to amber for spreads and counts. A vertical colour bar beside each table is labelled with the values its colours stand for. The major axis is drawn as a small compass showing its direction as it appears on the plot. The tables scroll together with one scrollbar.
- A "Copy Stats" button copies the stats, with the file name and thresholds, as tab-separated text for pasting into Excel when comparing tools against a baseline.

### Changed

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
