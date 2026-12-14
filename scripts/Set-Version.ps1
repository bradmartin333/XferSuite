<#
.SYNOPSIS
Sets the XferSuite version everywhere it is defined, and starts its CHANGELOG section.

.DESCRIPTION
Updates MainMenu.cs, AssemblyFileVersion, AssemblyInformationalVersion and the installer script.
AssemblyVersion is left alone, because saved user settings are stored under it.

Unless -NoChangelog is given, the "## [Unreleased]" entries in CHANGELOG.md become
"## [<version>] - <today>", under a new empty "## [Unreleased]" heading.

.EXAMPLE
./scripts/Set-Version.ps1 5.0
#>
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+$')]
    [string]$Version,

    [switch]$NoChangelog
)

$ErrorActionPreference = 'Stop'
. (Join-Path $PSScriptRoot 'VersionSources.ps1')

$v = [version]$Version

foreach ($group in $VersionSources | Group-Object { $_.File }) {
    $path = Join-Path $RepoRoot $group.Name
    $file = Read-SourceFile $path
    $text = $file.Text

    foreach ($source in $group.Group) {
        $m = Get-SourceMatch $source $text
        $value = & $source.Format $v
        $text = $text.Substring(0, $m.Groups[2].Index) + $value + $text.Substring($m.Groups[2].Index + $m.Groups[2].Length)
        Write-Host ("{0}: {1} -> {2}" -f $source.File, $m.Groups[2].Value, $value)
    }

    if ($text -ne $file.Text) { Write-SourceFile $path $text $file.Bom }
}

if (-not $NoChangelog) {
    $file = Read-SourceFile $ChangelogPath
    $label = "$($v.Major).$($v.Minor)"

    if ($null -ne (Get-ChangelogSection $v)) {
        Write-Warning "CHANGELOG.md already has a [$label] section; left it alone"
    }
    else {
        $m = [regex]::Match($file.Text, '(?m)^## \[Unreleased\][ \t]*(\r?\n)')
        if (-not $m.Success) { throw 'CHANGELOG.md has no "## [Unreleased]" heading' }
        $nl = $m.Groups[1].Value
        $heading = "## [Unreleased]$nl$nl## [$label] - $(Get-Date -Format 'yyyy-MM-dd')$nl"
        $text = $file.Text.Substring(0, $m.Index) + $heading + $file.Text.Substring($m.Index + $m.Length)
        Write-SourceFile $ChangelogPath $text $file.Bom
        Write-Host "CHANGELOG.md: [Unreleased] -> [$label]"
    }
}
