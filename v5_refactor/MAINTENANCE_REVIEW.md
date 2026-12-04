# XferSuite Maintenance Review

## Robustness, resource hygiene & performance (no visible change)

- **Empty `catch` blocks** hide real errors. Optionally add a global `Application.ThreadException` / `AppDomain.UnhandledException` logger in `Program.cs` that **only** writes to `%LOCALAPPDATA%\XferSuite\logs` and keeps the default dialog.
- **Performance (Inline Positions):**
  - `Metro.getPrint` filters the full array once per print, several times per redraw. Group once in the constructor.
  - Fingerprint and Angleprint create one OxyPlot series per device (`Fingerprinting.cs:211`, `Angleprinting.cs:198`), which is slow above ~10k devices and on every resize.
  - `Metro.verify` reads the whole file just to check the header.
