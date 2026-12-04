# XferSuite Maintenance Review

## Top priorities

| Severity | Area | Issue |
|---|---|---|

---

## Bugs

### Inline Positions (`XferHelper/Functions.fs` `Metro`/`Stats`, `Apps/InlinePositions/*`)

### Camera (`Apps/Camera/CameraViewer.cs`)

### App shell / update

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
