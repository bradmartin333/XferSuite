# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## What this is

XferSuite is a Windows Forms desktop app (.NET Framework 4.7.2) for analyzing micro-transfer-printing data. It is used daily. Avoid UI/UX and breaking changes unless they are explicitly asked for.

## Build and test

MSBuild is not on PATH on this machine. Use the VS 18 Community copy:

```
"/c/Program Files/Microsoft Visual Studio/18/Community/MSBuild/Current/Bin/MSBuild.exe" XferSuite.sln -p:Configuration=Debug -m -v:minimal -nologo
```

- NuGet packages are already restored in `packages/`. CI runs `nuget restore` and then builds `Release|x64`, which is the configuration the installer ships.
- If the user is running XferSuite from `bin\Debug`, the build can't overwrite the DLLs. Add `-p:OutDir=<scratch dir>\` instead of stopping their process. `XferHelper` builds for both `net472` and `netstandard2.0`, and with one `OutDir` the two builds land in the same folder, so check that the copy of `XferHelper.dll` next to `XferSuite.exe` is the `net472` one.
- Tests (xUnit, F#, covering `XferHelper` and the `xfersuite` command line): `dotnet test XferHelper.Tests/XferHelper.Tests.fsproj -c Release`. They run twice, on `net472` and on `net10.0`, which uses the `netstandard2.0` build. CI also runs the `net10.0` tests on Linux.
- `XferHelper.Tests/BaselineTests.fs` pins every number Inline Positions reports (analysis definition 1). Never change an expected value there to make a test pass: a failure means a reported number moved.
- Single test or class: add `--filter "FullyQualifiedName~<class or test name>"`.
- Version consistency check: `powershell -File scripts/Test-Version.ps1`
- The user keeps the solution open in Visual Studio. After you add, rename or remove a source file, VS can save its stale `XferSuite.csproj` over yours and drop the new `<Compile>` entries. Tell the user to reload the project, and check `git diff XferSuite/XferSuite.csproj` if a type goes missing.

Ways to check UI code without clicking through it:
- `dotnet fsi` scripts can `#r` `XferHelper\bin\Debug\net472\XferHelper.dll` (and `XferSuite\bin\Debug\MathNet.Numerics.dll` for `Stats`) to exercise `Metro` parsing on a data file.
- In Windows PowerShell, `[Reflection.Assembly]::LoadFrom` `XferHelper.dll` and then `XferSuite.exe`, and construct a tool's form directly to catch constructor and plot exceptions. For async UI code, use `-STA`, set a `WindowsFormsSynchronizationContext` and pump `Application.DoEvents()`. To check layout, `Show()` the form off-screen and `DrawToBitmap` it to a PNG.

## Architecture

- **`XferHelper/`** (F# library) holds the data parsing and statistics, organized as modules in `Functions.fs`. Put new data logic here rather than in the forms, where nothing is tested. Every number Inline Positions shows comes from its `Analysis` module, and the form only draws them. Its `Report` module builds the result JSON (schema `xfersuite.inline.result` 1.0) that both the app and the command line write, so they write the same text.
- **`XferSuite.Cli/`** (F#, `net472` and `net10.0`) is the `xfersuite` command line, a thin layer over `Report`. `inline-result.schema.json` there is the result's public contract: a test fails if the result has a field the schema doesn't describe. Within schema 1.x, only add fields, and never change what one means.
- **`XferSuite/`** (C# WinForms) is the UI. `MainMenu` opens each tool's form, and each tool lives in its own folder under `Apps/`. Tools check a file's format through `XferHelper` before opening it, and plot with OxyPlot.
- **`Settings`** form also runs the update check on startup: it reads the latest GitHub release, downloads `XferSuiteSetup.exe`, checks its SHA-256 against the attached `.sha256` asset and runs it.

## Versioning and release

- The version is written in several files (`MainMenu.cs` `MajorVersion`/`MinorVerson` (sic), `AssemblyInfo.cs` file and informational versions, `Setup/XferSuiteSetup.iss`, the `<Version>` in `XferSuite.Cli.fsproj`), all listed in `scripts/VersionSources.ps1`. Never edit them by hand: run `scripts/Set-Version.ps1 <major.minor>`, which also turns `## [Unreleased]` in `CHANGELOG.md` into the version's section. `AssemblyVersion` stays `1.0.0.0` on purpose.
- CI (`.github/workflows/dotnet.yml`) builds and tests pushes and PRs to `master` and `develop`. For `master` it also requires the version to be newer than the latest release and to have a CHANGELOG section. A push to `master` builds the Inno Setup installer and publishes a GitHub release, with the CHANGELOG section as the release notes. A `cli` job publishes `xfersuite` self-contained on Windows and Linux, checks that each verifies a result made on Windows from `samples/inlinepositions-synthetic.txt`, and attaches the packages to the release. There's no macOS job, because macOS runners rarely take one: the README tells Mac users how to build it with the .NET SDK from Homebrew.
- The installer can also put the `net472` `xfersuite` in `{app}\cli` (an unchecked wizard task, with a subtask that adds it to the user's PATH). It needs its own folder because `xfersuite.exe` and `XferSuite.exe` are the same name on Windows.
## Conventions

- Every fix or change gets an entry in `CHANGELOG.md` (Keep a Changelog, under `## [Unreleased]`, in plain user-facing sentences) and its own commit.
- Vikunja task IDs (from `/vikunja-task`) never go in source code, comments, `CHANGELOG.md` or commit messages. When you're working on a Vikunja task and make a commit, add a comment to the task with the commit hash.
- When a fix comes from a review or plan doc, delete the item from the doc rather than marking it fixed. Don't use generated-looking IDs (`B12`, `S1`) or `§` references in docs. Refer to items by descriptive names.
- Source files are CRLF, mostly UTF-8 with a BOM. Git Bash `sed -i` converts them to LF, so use the Edit tool.
- Python isn't installed. Use `uv run --no-project python` if needed.

## Branches and worktrees

- ALWAYS ask the user before starting work whether to create a feature branch or stay on the current branch. Don't pick one yourself, even for a Vikunja task or a background job.
- ALWAYS clean up any worktree you create, as if it was never there. Before finishing, remove it (`git worktree remove`, then `git worktree prune`), delete leftover folders such as an empty `.claude/worktrees`, and remove any junctions or links you added (for example a `packages` link). Unset any upstream that `git worktree add` set on the branch. Check that `git worktree list` shows only the main checkout. Committed work stays on its branch.
