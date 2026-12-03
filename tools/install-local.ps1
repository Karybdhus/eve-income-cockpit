# Builds the current working tree with the real installer and installs it, so a local test runs exactly
# like a release: same Release build, same install folder, same data folder, same update check.
#
#   ./tools/install-local.ps1
#
# The version is the next patch with a "local" pre-release tag, e.g. 0.1.2-local.20261203.111. It is newer
# than the last release, so the update check does not replace it, and older than the next real release,
# which then updates it as for every user. Close the app before running this.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

[xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
$released = [version] ($props.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1)
# The time is written without leading zeros (01:11 -> 111): SemVer forbids numeric identifiers like "0111".
$now = Get-Date
$stamp = "$($now.ToString('yyyyMMdd')).$([int] $now.ToString('HHmm'))"
$version = "$($released.Major).$($released.Minor).$($released.Build + 1)-local.$stamp"

if (Get-Process -Name 'EveIncomeCockpit' -ErrorAction SilentlyContinue) {
    throw 'Eve Income Cockpit is running. Close it first.'
}

& (Join-Path $PSScriptRoot 'pack-release.ps1') -Version $version

$setup = Join-Path $root 'Releases\EveIncomeCockpit-win-Setup.exe'
if (-not (Test-Path $setup)) { throw "Installer not found: $setup" }

Write-Host "Installing $version ..."
Start-Process -FilePath $setup -Wait
Write-Host "Installed $version."
