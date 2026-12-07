# XferSuite v5.0: Build, CI & Release

Developer-facing work: CI, the installer, versioning and project housekeeping. None of it changes what users see.

## Findings

- **`App.config` binding redirects point at old versions** (FSharp.Core → 5.0.0.0, System.Drawing.Common → 4.0.0.2) while newer ones are referenced. **Verify** the generated `XferSuite.exe.config`, then delete the stale hand-written entries.
- **The `XferHelper` F# project targets `net462`**, but the app targets `net472`. Align them.
- **`XferHelper/Script.fsx` is empty.** Remove it.

## Releasing v5.0

v5.0 is the last release that old clients find through the committed `Setup/XferSuiteSetup.exe`. Clients before v5.0 download that file from the raw `master` path whenever a newer tag appears. From v5.0 on, clients download the installer attached to the latest release and check its SHA-256.

1. On `develop`, run `scripts/Set-Version.ps1 5.0` and commit.
2. Merge `develop` into `master`. CI checks the version, builds, tests, and publishes the `v5.0` release with `XferSuiteSetup.exe` and `XferSuiteSetup.exe.sha256` attached.
3. **Straight away**, download `XferSuiteSetup.exe` from the v5.0 release, commit it to `master` as `Setup/XferSuiteSetup.exe` and push. Until this lands, old clients that check for updates reinstall v4.11.
4. Once old clients have had time to update, run `git rm --cached Setup/XferSuiteSetup.exe` and add `Setup/XferSuiteSetup.exe` to `.gitignore`. Clients still on v4.x then get a download error instead of an update, so leave it as long as practical.

## Suggested order

1. Housekeeping: binding redirects, `XferHelper` target framework, the empty `Script.fsx`.
2. Release v5.0 as above.
