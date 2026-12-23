# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/).

## [Unreleased]

### Added

- Several Inlinepositions files can be selected at once, and open merged in one Inline Positions window. Data filters apply to every merged file.
- Inline Positions exports say where their numbers came from. Save Summary and Save Plot images end with a footer, and Copy Stats ends with the same lines: each file's name, SHA-256 and last-modified time, the rows read and skipped, the parameters and data filters used, the tool's own pass and fail counts, any warnings, and the XferSuite version, analysis definition and export time. Save Summary also warns where the tool's own verdict differs from XferSuite's at the thresholds used. No number changes.
- A command line tool, `xfersuite`, for scripts and other systems. `xfersuite inline analyze` reads Inlinepositions files as Inline Positions does and writes its numbers as JSON: counts, yields, medians and 3σ, each print's stats, the files' SHA-256 hashes, the parameters and the warnings. `xfersuite inline validate` checks files without analyzing them, and `xfersuite inline verify` analyzes a saved result's files again and reports any difference. `xfersuite schema inline-result` writes the JSON's schema, and `xfersuite --help` lists the options and exit codes. Errors are one line of JSON with a code that never changes meaning.
- The installer can install the `xfersuite` command line tool, and add it to PATH. It is off unless chosen, needs nothing more installed, and later installs and in-app updates remember the choice. Uninstalling takes it off PATH again.
- Each release also has the `xfersuite` command line for Windows and Linux, as one file that needs nothing installed. The README shows how to build it on Ubuntu and macOS.
- Save Summary and Save Plot in Inline Positions also save the result as JSON beside the image, with the same name and `.json`. It asks before replacing an existing `.json`. It holds the numbers with the files' SHA-256 hashes, the parameters and the warnings, is what `xfersuite inline analyze` writes for the same files and parameters, and `xfersuite inline verify` checks it against the files.
- XferSuite opens Inlinepositions files given on its command line, or dropped on its icon, merged in one Inline Positions window.

### Changed

- Cleaned up code style issues flagged by CodeFactor (explicit parentheses in arithmetic and simpler empty checks). Nothing changes in how the tools behave.
- Inline Positions warns when it opens data with stamp sites measured more than once, prints with an unusual number of rows, or `Yield_Measure`/`Alignment_Measure` values that XferPrint doesn't write. Every row is still counted, so no number changes. Rows skipped because they use decimal commas are named as such, instead of blamed on a file still being written.
- Inline Positions computes every number it shows (counts, yields, medians, 3σ, each print's stats and entropy) in its tested library instead of in the window, where tests pin them to what 4.12 shows. No number changes.

## [4.12] - 2026-12-11

### Added

- Print Cycle Simulation replaces the XYZ Plotter on the main menu.
- A Quality tab in Inline Positions replaces the Fingerprint and Angleprint windows and adds new features in the tab as well as the settings parameters.
- Inline Positions reads the `Target_Score`, `Target_Contrast`, `Source_Score` and `Source_Contrast` columns when a file has them.
- The print list shows each print's best-fit rotation (µrad) with a small picture.

### Changed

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
- The Camera viewer no longer leaks a frame when it is closed while a frame is still waiting to be shown.
- Print vectors in the print plot are no longer drawn gray when every vector in a print has the same error, for example a print with a single vector.
- Inline Positions position plots no longer come out with wrong axis ranges or stay blank when drawn before the window has a size.
- Inline Positions histograms no longer slow down or freeze when a file has extreme outlier values, because the normal curve now uses a limited number of points.
- Plots redraw after the window is maximized or snapped, "Save Plot" keeps the on-screen X:Y scale, and saving no longer leaks memory.
- The Camera viewer no longer leaks memory with every frame, and reliably saves and restores its layout on every PC.
- Unexpected errors show a short message and are logged to `%LOCALAPPDATA%\XferSuite\error.log`.
- In Inline Positions, a position with a missing X or Y error now fails instead of passing, so it no longer turns the histogram and box plot statistics into NaN.
