# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Each print in the Fingerprint print list now shows its best-fit rotation (µrad) and scale (ppm) of the placement error, with a small picture of both: the print outline turned by its rotation (exaggerated relative to the largest in the file) and grown or shrunk by its scale over a dashed nominal outline. The print list is wider to fit them. The stats cover the devices drawn on the plot, those within the thresholds.
- New `GraphicScaleMagnitude` Fingerprint setting (default 20000) sets how much the picture exaggerates scale: the outline grows by scale (ppm) × the setting / 1,000,000.
- Each print in the Angleprint print list shows its mean and 3σ angle error.
- A "Copy Stats" button copies every print's stats, with its region, the file name and thresholds, as tab-separated text for pasting into Excel when comparing tools against a baseline.

### Changed

- `RemoveMedianError` now defaults to `True` for Fingerprint plots.
- `VectorMagnitude` now defaults to 1500 for Fingerprint plots, up from 200.
- Fingerprint and Angleprint plots now zoom to fit the prints being shown, so selecting prints in the print list frames just those prints. Fingerprint includes the tips of the vectors in the fit.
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
