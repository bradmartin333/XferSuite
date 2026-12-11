# Releasing a new version

Releases are published by CI. Don't tag or upload installers by hand.

1. On `develop`, make sure `CHANGELOG.md` has entries under `## [Unreleased]`.
2. Run `scripts/Set-Version.ps1 <major.minor>` (for example `scripts/Set-Version.ps1 4.13`). It updates the version everywhere and turns `## [Unreleased]` into that version's section. Don't edit the version files by hand. `scripts/Test-Version.ps1` checks that they agree.
3. Commit, push `develop` and wait for CI to pass.
4. Merge `develop` into `master`. CI checks that the version is newer than the latest release and has a CHANGELOG section. It then builds, tests and publishes the `v<major.minor>` release with `XferSuiteSetup.exe` and its `.sha256` attached and the CHANGELOG section as its notes. Clients find it through the update check on startup.

**v4.12 only:** clients up to v4.11 install `Setup/XferSuiteSetup.exe` from `master`. Straight after CI publishes v4.12, commit that release's `XferSuiteSetup.exe` to `master` as `Setup/XferSuiteSetup.exe`, with `[skip ci]` in the message. Until old clients have updated, don't create any other tags, including pre-releases.
