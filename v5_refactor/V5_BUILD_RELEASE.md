# XferSuite v5.0: Build, CI & Release

Developer-facing work: CI, the installer, versioning and project housekeeping. None of it changes what users see, so it's kept apart from the maintenance review.

## Findings

- **CI only runs on pushes to `master`** (`.github/workflows/dotnet.yml`). Add `pull_request` and `develop` triggers.
- **CI action versions are old** (`actions/checkout@v3`, `microsoft/setup-msbuild@v1.1`, NuGet 5.x). Bump to current majors.
- **CI builds a different configuration than what ships.** CI builds `Release|AnyCPU` while the installer packages `bin\x64\Release`. Build `/p:Platform=x64`.
- **The installer script is machine-specific:** `Setup/XferSuiteSetup.iss` hard-codes `F:\source\XferSuite\...` and lists every DLL by hand. Use a relative `#define SourceDir` and wildcard sources.
- **The update channel is "whatever setup exe is on `master`"**, with no integrity check. Non-breaking improvement:
  1. Keep the raw `master` path working, since old clients use it.
  2. Also attach the setup to each GitHub Release.
  3. Have new clients download the release asset and verify its SHA-256.
- **Version is defined in three places:** `MainMenu.cs:11-12`, `XferSuiteSetup.iss:5`, and `AssemblyInfo.cs` (stuck at `1.0.0.0`). **Leave `AssemblyVersion` alone.** User settings are stored in a folder named after it, so changing it would reset everyone's saved settings. Sync `AssemblyFileVersion`/`AssemblyInformationalVersion` instead.
- **`App.config` binding redirects point at old versions** (FSharp.Core → 5.0.0.0, System.Drawing.Common → 4.0.0.2) while newer ones are referenced. **Verify** the generated `XferSuite.exe.config`, then delete the stale hand-written entries.
- **The `XferHelper` F# project targets `net462`**, but the app targets `net472`. Align them.
- **There are no tests.** The `XferHelper` `Metro`/`Stats` functions are pure and easy to cover; a test would have caught the single-format flag bug. Add a small test project and run it in CI on every PR.
- **`XferHelper/Script.fsx` is empty.** Remove it.

## Suggested order

1. CI on PRs and `develop`, building x64, with current action versions.
2. A small test project, run in CI. Start with the `XferHelper` `Metro`/`Stats` functions, including a regression test for the single-format flag bug.
3. Relative paths and wildcard sources in the installer script.
4. The release-asset update channel with SHA-256 verification.
5. Housekeeping: binding redirects, `XferHelper` target framework, the empty `Script.fsx`.
