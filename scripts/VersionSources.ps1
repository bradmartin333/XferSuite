# Shared by Set-Version.ps1 and Test-Version.ps1: every place the XferSuite version is written.
# AssemblyVersion is deliberately not here. User settings are stored in a folder named after it,
# so changing it would reset everyone's saved settings.

$RepoRoot = Split-Path $PSScriptRoot -Parent

# Each source has a regex with three groups (prefix, value, suffix) that must match exactly once,
# and a script block that formats a [version] (major.minor) the way that file expects.
$VersionSources = @(
    @{ File = 'XferSuite\MainMenu.cs'
       Pattern = '(public static int MajorVersion = )(\d+)(;)'
       Format = { param($v) "$($v.Major)" } }
    @{ File = 'XferSuite\MainMenu.cs'
       Pattern = '(public static int MinorVerson = )(\d+)(;)'
       Format = { param($v) "$($v.Minor)" } }
    @{ File = 'XferSuite\Properties\AssemblyInfo.cs'
       Pattern = '(\[assembly: AssemblyFileVersion\(")([^"]*)("\)\])'
       Format = { param($v) "$($v.Major).$($v.Minor).0.0" } }
    @{ File = 'XferSuite\Properties\AssemblyInfo.cs'
       Pattern = '(\[assembly: AssemblyInformationalVersion\(")([^"]*)("\)\])'
       Format = { param($v) "$($v.Major).$($v.Minor)" } }
    @{ File = 'Setup\XferSuiteSetup.iss'
       Pattern = '(#define MyAppVersion ")([^"]*)(")'
       Format = { param($v) "$($v.Major).$($v.Minor)" } }
    @{ File = 'XferSuite.Cli\XferSuite.Cli.fsproj'
       Pattern = '(<Version>)([^<]*)(</Version>)'
       Format = { param($v) "$($v.Major).$($v.Minor)" } }
)

$ChangelogPath = Join-Path $RepoRoot 'CHANGELOG.md'

# Reads a text file, remembering whether it had a UTF-8 BOM so it can be written back the same way
function Read-SourceFile([string]$Path) {
    $bytes = [IO.File]::ReadAllBytes($Path)
    $hasBom = $bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF
    $offset = if ($hasBom) { 3 } else { 0 }
    @{ Text = [Text.Encoding]::UTF8.GetString($bytes, $offset, $bytes.Length - $offset); Bom = $hasBom }
}

function Write-SourceFile([string]$Path, [string]$Text, [bool]$Bom) {
    [IO.File]::WriteAllText($Path, $Text, (New-Object Text.UTF8Encoding($Bom)))
}

# Returns the single match of a source's pattern, or throws if there isn't exactly one
function Get-SourceMatch($Source, [string]$Text) {
    $found = [regex]::Matches($Text, $Source.Pattern)
    if ($found.Count -ne 1) {
        throw "Expected one match for '$($Source.Pattern)' in $($Source.File), found $($found.Count)"
    }
    $found[0]
}

# The version the app reports, from MainMenu.cs
function Get-AppVersion {
    $text = (Read-SourceFile (Join-Path $RepoRoot $VersionSources[0].File)).Text
    $major = (Get-SourceMatch $VersionSources[0] $text).Groups[2].Value
    $minor = (Get-SourceMatch $VersionSources[1] $text).Groups[2].Value
    [version]"$major.$minor"
}

# The changelog section for a version: everything after its heading up to the next heading, trimmed
function Get-ChangelogSection([version]$Version) {
    $text = (Read-SourceFile $ChangelogPath).Text
    $heading = '(?m)^## \[' + [regex]::Escape("$($Version.Major).$($Version.Minor)") + '\][^\r\n]*\r?\n'
    $m = [regex]::Match($text, $heading + '(?s)(.*?)(?=^## \[|\z)')
    if (-not $m.Success) { return $null }
    $m.Groups[1].Value.Trim()
}
