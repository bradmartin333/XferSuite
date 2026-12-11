# XferSuite v4.12: Build, CI & Release

The CI, installer, versioning and housekeeping work is done. What remains is the v4.12 release itself.

## Releasing v4.12

v4.12 is the last release that old clients find through the committed `Setup/XferSuiteSetup.exe`. Clients up to v4.11 download that file from the raw `master` path whenever a newer tag appears. From v4.12 on, clients download the installer attached to the latest release and check its SHA-256.

1. On `develop`, run `scripts/Set-Version.ps1 4.12` and commit.
2. Merge `develop` into `master`. CI checks the version, builds, tests, and publishes the `v4.12` release with `XferSuiteSetup.exe` and `XferSuiteSetup.exe.sha256` attached.
3. **Straight away**, download `XferSuiteSetup.exe` from the v4.12 release, commit it to `master` as `Setup/XferSuiteSetup.exe` and push. Until this lands, old clients that check for updates reinstall v4.11. Put `[skip ci]` in the commit message: otherwise CI's version check fails, because 4.12 is not newer than the v4.12 release it just published. For example:

   ```
   git checkout master
   git pull
   gh release download v4.12 --pattern XferSuiteSetup.exe --dir Setup --clobber
   git add Setup/XferSuiteSetup.exe
   git commit -m "Commit the v4.12 installer for clients before v4.12 [skip ci]" -m "Clients before v4.12 download Setup/XferSuiteSetup.exe from master. CI is skipped because the version check fails when the version matches the latest release."
   git push
   ```
4. Once old clients have had time to update, run `git rm --cached Setup/XferSuiteSetup.exe` and add `Setup/XferSuiteSetup.exe` to `.gitignore`. Clients still on v4.11 or earlier then get a download error instead of an update, so leave it as long as practical.
5. Until then, don't create any other tags, including pre-releases such as `v5.0-beta.1`. Clients up to v4.11 take the first tag GitHub lists, pre-release or not, and would install whatever `Setup/XferSuiteSetup.exe` is on `master`.
