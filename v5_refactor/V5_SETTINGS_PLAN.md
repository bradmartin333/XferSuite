# XferSuite v5.0: Settings Persistence Plan

This plan is for later work, separate from the maintenance review. It covers:
- making every "User Parameters" value persist between sessions;
- carrying existing v4.x settings over on upgrade, with no visible change to users;
- the unit tests that prove the upgrade works before it ships.

Decided: settings are stored **per Windows user**.

Related release notes:
- **Don't change `AssemblyVersion`** in the same release (see the plan below).
- **Pinning the install mode** helps but is no longer critical once settings don't depend on the install path. That means dropping `PrivilegesRequiredOverridesAllowed=dialog` from `Setup/XferSuiteSetup.iss`, or defaulting to the existing install location.
- **CI:** run the unit tests on every PR and require them to pass before a release build.

**Suggested order:**
1. Build the test project and sample files. Capture `v411_full.user.config` from a real tool PC first.
2. Implement the store and the importer, and wire up each window, until the unit tests pass.
3. Run the manual release check.

---

## User settings that persist

**Goal:** In v5.0, every "User Parameters" value persists between sessions. Values that v4.x users already have must carry over on upgrade, and nobody should see a reset.

> **Correction to the earlier maintenance review:** It said settings survive upgrades because `AssemblyVersion` is pinned at `1.0.0.0`. That is true only for the version part of the storage path. It ignored the two problems below, which together explain why settings appear not to persist.

### What happens today

**Almost nothing is saved.** `Properties.Settings` holds only 16 `SEYR_*` values, all written by `ParseSEYR`. Every other parameter shown in the Settings window is a plain field with a hard-coded default, so it resets each time its window opens:

| Window | Parameters that reset every time (current default) |
|---|---|
| Inline Positions (`MetroGraphs`) | Target 3 Sigma (1.5), Target %Yield (98), Threshold X (10), Threshold Y (10), Histogram Bin Count (50), PointSize (1) |
| Fingerprint (`Fingerprinting`) | VectorMagnitude (200), Threshold X (1.5), Threshold Y (1.5), ShowEntropy (false), EntropyLowerBound (0), EntropyUpperBound (1), RemoveMedianError (true) |
| Angleprint (`Angleprinting`) | PointMagnitude (2), Threshold X (1.5), Threshold Y (1.5) |
| Other windows | XYZ Plotter `ColorRounding` and checkbox states, Map Flip `Delimeter` |

Values in these windows have never been written anywhere, so there is nothing to migrate for them. v5.0 can only start saving them from first use. Users will see today's defaults once, which is what they see now anyway.

**The SEYR values that are saved are tied to the install path.** .NET stores user settings at:

```
%LOCALAPPDATA%\XferSuite\XferSuite.exe_Url_<hash of exe path>\1.0.0.0\user.config
```

`XferSuite.exe` isn't strong-named, so `<hash>` is computed from the exe's full path. On one dev machine the folder is `XferSuite.exe_Url_zb3upb4zjabc3etnfb00o3fbyacedz5p`, for an install at `%LOCALAPPDATA%\Programs\XferSuite`. Settings silently start over when:
- the installer's privilege dialog (`PrivilegesRequiredOverridesAllowed=dialog`) is answered differently, which switches between `%LOCALAPPDATA%\Programs\XferSuite` and `C:\Program Files\XferSuite`;
- someone runs a copied exe, a build from `bin\`, or a copy on a network share;
- `AssemblyVersion` ever changes, because the `1.0.0.0` folder changes.

Also note that the GridMaker package writes its own section (Composer window size and location) into the **same** `user.config`. Migration must not delete or rewrite that file.

### Plan for v5.0 (non-breaking)

1. **One settings file per Windows user (decided), whose location doesn't depend on the install path:** `%LOCALAPPDATA%\XferSuite\settings.xml`. It is a single serializable settings class written with `XmlSerializer`, which the app already uses for SEYR projects, so there's no new dependency. The Settings window and property grid don't change. Each window's properties read from and write to this object instead of private fields.
2. **Keep the existing names and formats.** Keep the `SEYR_*` keys as they are, and store fonts in the same string form `user.config` uses (`"Segoe UI, 9.75pt, style=Bold"`, via `FontConverter.ConvertToInvariantString`). Defaults stay exactly at today's hard-coded values (table above and `Settings.settings`), so behavior on a clean machine is unchanged.
3. **One-time migration on the first v5.0 start**, run only when `settings.xml` doesn't exist yet:
   1. Scan `%LOCALAPPDATA%\XferSuite\XferSuite.exe_*\*\user.config`. This finds every v4 settings file, including the one for the current install path. Don't go through `Properties.Settings.Default`: it only sees the current path's folder, and it returns defaults when nothing is saved, which looks the same as a user who never changed anything.
   2. Keep only files that parse as XML and contain a `userSettings/XferSuite.Properties.Settings` section. Skip files that only have GridMaker's section.
   3. Pick the one with the newest `LastWriteTime` and take its values as a whole set. Don't merge keys across files, which could produce combinations nobody ever had.
   4. Convert each `SEYR_*` value with the invariant culture and validate it against the same rules the property setters use. Anything missing, unparseable, or out of range falls back to that key's default, and the rest still import.
   5. Write `settings.xml`, including the source path and import date for troubleshooting. Write it even when nothing was found, so the import never runs again. **Leave every old `user.config` untouched**, so a downgrade to v4.11 still finds its settings and GridMaker's section stays intact.
4. **Save safely:** write to `settings.xml.tmp`, then use `File.Replace`, so a crash mid-save can't corrupt the file. If the file can't be read, rename it to `settings.bad.xml`, fall back to defaults, and keep going. Never crash on startup because of settings.
5. **Don't touch `AssemblyVersion`** in the same release. Once settings no longer depend on it, it's safe to sync later. Set `AssemblyFileVersion`/`AssemblyInformationalVersion` to 5.0 instead.
6. **Don't persist one-shot actions.** SEYR's Transpose A / Flip AX / Flip AY / Split B are documented as "toggles itself off after use", so they must stay per-session. Per-file state (selected prints, the loaded file) also stays out.
7. **Camera:** it already has its own session memory (`C:\XferPrint\Data\Log\Layouts\XferSuiteCamera.bin`, saved only if that folder exists, using `BinaryFormatter`). Either leave it as-is for v5.0 or fold it into `settings.xml`, importing the `.bin` once. Doing so would also retire `BinaryFormatter`, which is deprecated.

**Manual release check** (on top of the unit tests below):
- Install v4.11, change several SEYR settings, then install v5.0 into the **same** folder. The values should be present.
- Repeat with v5.0 installed to a **different** folder (Program Files vs per-user). The values should be present, found by the folder scan in the migration step.
- Change Inline Positions and Fingerprint parameters, then restart. The values should be kept.
- Downgrade to v4.11. SEYR settings should be the pre-v5 values, and GridMaker's window position should be intact.
- Corrupt `settings.xml` by hand. The app should start with defaults and leave `settings.bad.xml` behind.

---

## Unit tests for the settings migration

**Goal:** Prove the upgrade is invisible to users before it ships: every value they had carries over, every value they never set keeps today's default, and nothing they rely on is damaged. These tests must pass in CI before a v5.0 build is released.

### Make the code testable

- **Keep the settings logic out of forms.** Put it in two plain classes:
  - `LegacySettingsImporter`: scans for v4 files, picks one, converts the values.
  - `UserSettingsStore`: loads, saves, sets defaults, and recovers from a bad file.

  Forms only read and write properties on the settings object.
- **Pass the base folder in** (production passes `%LOCALAPPDATA%\XferSuite`). Tests then run against a fresh temp folder per test and never touch the real user profile.
- **Set file dates explicitly** in tests with `File.SetLastWriteTimeUtc`, so "newest wins" doesn't depend on timing.
- **Test project:** a `net472` test project (MSTest or xUnit) added to the solution, referencing `XferSuite`. It runs on the existing Windows CI runner because fonts need `System.Drawing`.

### Fixtures

Commit sample files under `Tests/Fixtures/`:

| Fixture | Contents |
|---|---|
| `v411_full.user.config` | A real v4.11 file with all 16 `SEYR_*` values changed from their defaults and a GridMaker section. Capture it from a tool PC and check it has no personal data. |
| `v411_partial.user.config` | Only some `SEYR_*` keys present |
| `gridmaker_only.user.config` | Only GridMaker's section, like a user who never changed a SEYR setting |
| `corrupt.user.config` | Truncated XML |
| `bad_values.user.config` | `SEYR_Excel_Left_Start=0`, `SEYR_Palette=99`, `SEYR_Delimeter=7`, an unreadable font, a non-numeric int |

### Tests: legacy import

| Scenario | Setup | Expected |
|---|---|---|
| No old settings | No `XferSuite` folder at all | Defaults everywhere. `settings.xml` written with "no source". No exception |
| Full file | One `v411_full` | All 16 values equal the fixture exactly, including both fonts |
| Partial file | One `v411_partial` | Present keys imported, missing keys at default |
| GridMaker only | One `gridmaker_only` | Treated as "nothing to import" (defaults) |
| Newest wins | Two valid files in different `XferSuite.exe_*` folders, different dates | The newest file's values in full. No keys taken from the older file |
| Corrupt newest | Newest file `corrupt`, older file valid | Corrupt file skipped, older file imported |
| Bad values | `bad_values` | Each invalid key at default. The valid keys in the same file still imported |
| Old files untouched | Any fixture | Every source `user.config` is byte-for-byte unchanged after import (hash before and after). This protects downgrades and GridMaker |
| Runs only once | `settings.xml` already exists **and** a newer `user.config` exists | The import does not run, and `settings.xml` is unchanged |
| Other locale | `v411_full` imported under the `de-DE` culture | Same values as the full-file test. Locale doesn't affect the result |
| Parallel start | Two imports started in parallel on the same folder | One valid `settings.xml`, no exception |

### Tests: settings store

| Scenario | Setup | Expected |
|---|---|---|
| Defaults match v4.11 | Fresh store | **Every default equals v4.11.** The SEYR defaults are compared with the `DefaultSettingValueAttribute`s on the existing generated `Properties.Settings` class, so they can't drift. Inline Positions, Fingerprint and Angleprint defaults are compared with the table of today's hard-coded values above |
| Round trip | Change every setting, save, load in a new store | All values come back identical, fonts included |
| Other locale | Save and load under `de-DE` | Same file contents and values as under `en-US` |
| Corrupt file | `settings.xml` contains garbage | Load returns defaults, file renamed to `settings.bad.xml`, no exception |
| Interrupted save | Save fails partway through (injected failure after the temp file is written) | The previous `settings.xml` is intact and still loads |
| Newer version's file | `settings.xml` from a future version with an extra unknown element | Loads without error, and known values are kept |
| One-shot actions | Settings object with one of the per-session actions (Transpose A, Flip AX/AY, Split B) set | Not written to `settings.xml` |

### Tests: window wiring

| Scenario | Setup | Expected |
|---|---|---|
| Every parameter persists | For each persisted parameter (the table above and the 16 SEYR values), set the property the Settings window binds to | The store saves it, and a new store reads the same value back. A table-driven test over every parameter, so a newly added parameter that isn't persisted fails CI |

### Out of scope for unit tests

- Installer behavior and real install paths. These are covered by the manual release check.
- Visual checks of the Settings window. The property grid and its contents don't change.
