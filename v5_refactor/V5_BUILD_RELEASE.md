# XferSuite v5.0: Build, CI & Release

Developer-facing work: CI, the installer, versioning and project housekeeping. None of it changes what users see.

## Findings

- **The installer script is machine-specific:** `Setup/XferSuiteSetup.iss` hard-codes `F:\source\XferSuite\...` and lists every DLL by hand. Use a relative `#define SourceDir` and wildcard sources.
- **The update channel is "whatever setup exe is on `master`"**, with no integrity check. Non-breaking improvement:
  1. Keep the raw `master` path working, since old clients use it.
  2. Also attach the setup to each GitHub Release.
  3. Have new clients download the release asset and verify its SHA-256.
- **Version is defined in three places:** `MainMenu.cs:11-12`, `XferSuiteSetup.iss:5`, and `AssemblyInfo.cs` (stuck at `1.0.0.0`). **Leave `AssemblyVersion` alone.** User settings are stored in a folder named after it, so changing it would reset everyone's saved settings. Sync `AssemblyFileVersion`/`AssemblyInformationalVersion` instead.
- **`App.config` binding redirects point at old versions** (FSharp.Core → 5.0.0.0, System.Drawing.Common → 4.0.0.2) while newer ones are referenced. **Verify** the generated `XferSuite.exe.config`, then delete the stale hand-written entries.
- **The `XferHelper` F# project targets `net462`**, but the app targets `net472`. Align them.
- **`XferHelper/Script.fsx` is empty.** Remove it.

## Suggested order

1. Relative paths and wildcard sources in the installer script.
2. The release-asset update channel with SHA-256 verification.
3. Housekeeping: binding redirects, `XferHelper` target framework, the empty `Script.fsx`.
