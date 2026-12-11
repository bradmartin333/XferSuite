<#
.SYNOPSIS
Checks that the XferSuite version is the same everywhere, for CI.

.DESCRIPTION
Fails if any version location disagrees with MainMenu.cs. Prints the version, and in GitHub
Actions also writes it to the step output "version".

With -Release, also fails unless the version is newer than the latest GitHub release and
CHANGELOG.md has a section for it. Needs the gh CLI and GH_TOKEN. -NotesPath writes that
section to a file for the release notes.

.EXAMPLE
./scripts/Test-Version.ps1 -Release -NotesPath release-notes.md
#>
param(
    [switch]$Release,
    [string]$NotesPath
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'VersionSources.ps1')

$version = Get-AppVersion
$label = "$($version.Major).$($version.Minor)"
$problems = @()

foreach ($source in $VersionSources) {
    $text = (Read-SourceFile (Join-Path $RepoRoot $source.File)).Text
    $actual = (Get-SourceMatch $source $text).Groups[2].Value
    $expected = & $source.Format $version
    if ($actual -ne $expected) {
        $problems += "$($source.File) has '$actual', expected '$expected'"
    }
}

if ($problems) {
    throw ("Version $label from MainMenu.cs doesn't match everywhere. Run scripts/Set-Version.ps1 $label`n" + ($problems -join "`n"))
}

Write-Host "Version $label is consistent"
# Written without a BOM, which Windows PowerShell's -Encoding utf8 would add
$utf8 = New-Object Text.UTF8Encoding($false)
if ($env:GITHUB_OUTPUT) { [IO.File]::AppendAllText($env:GITHUB_OUTPUT, "version=$label`n", $utf8) }

if ($Release) {
    $latestTag = gh release view --json tagName --jq .tagName
    if ($LASTEXITCODE -ne 0 -or -not $latestTag) { throw 'Could not read the latest GitHub release' }
    $latest = [version]($latestTag.Trim() -replace '^v', '')

    if ($version -le $latest) {
        throw "Version $label is not newer than the latest release $latestTag. Run scripts/Set-Version.ps1 <new version>"
    }
    Write-Host "Version $label is newer than the latest release $latestTag"

    $notes = Get-ChangelogSection $version
    if ([string]::IsNullOrWhiteSpace($notes)) {
        throw "CHANGELOG.md has no entries under a [$label] heading"
    }
    if ($NotesPath) { [IO.File]::WriteAllText($ExecutionContext.SessionState.Path.GetUnresolvedProviderPathFromPSPath($NotesPath), $notes, $utf8) }
}
