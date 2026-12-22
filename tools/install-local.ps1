# Builds the current working tree as the test app and installs it beside the released app: same Release build and
# installer, but its own name, install folder and data folder, and no self-update.
#
#   ./tools/install-local.ps1
#
# The version is the next patch with a "local" pre-release tag, e.g. 0.1.2-local.20261203.111. The suffix
# makes pack-release.ps1 build the test app. Close the test app before running this.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot

[xml] $props = Get-Content (Join-Path $root 'Directory.Build.props')
$released = [version] ($props.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1)
# The time is written without leading zeros (01:11 -> 111): SemVer forbids numeric identifiers like "0111".
$now = Get-Date
$stamp = "$($now.ToString('yyyyMMdd')).$([int] $now.ToString('HHmm'))"
$version = "$($released.Major).$($released.Minor).$($released.Build + 1)-local.$stamp"

if (Get-Process -Name 'EveIncomeCockpitTest' -ErrorAction SilentlyContinue) {
    throw 'Eve Income Cockpit Test is running. Close it first.'
}

& (Join-Path $PSScriptRoot 'pack-release.ps1') -Version $version

$setup = Join-Path $root 'Releases\Test\EveIncomeCockpitTest-win-Setup.exe'
if (-not (Test-Path $setup)) { throw "Installer not found: $setup" }

Write-Host "Installing $version ..."
Start-Process -FilePath $setup -Wait
Write-Host "Installed $version."
