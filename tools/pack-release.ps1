# Builds the installer and update packages with Velopack for one platform.
# Windows (win-x64): Setup.exe and portable zip. Linux (linux-x64, must run on Linux): AppImage.
# Used by the release workflow and for local test builds; output goes to ./Releases (git-ignored).
#
#   ./tools/pack-release.ps1 -Version 0.1.1
#   ./tools/pack-release.ps1 -Version 0.1.1 -Runtime linux-x64
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$')]
    [string] $Version,

    [ValidateSet('win-x64', 'linux-x64')]
    [string] $Runtime = 'win-x64'
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root 'publish'
$releaseDir = Join-Path $root 'Releases'
$mainExe = if ($Runtime -eq 'win-x64') { 'EveIncomeCockpit.exe' } else { 'EveIncomeCockpit' }
$icon = Join-Path $root $(if ($Runtime -eq 'win-x64') { 'src/EveIncomeCockpit.App/Resources/app.ico' } else { 'src/EveIncomeCockpit.App/Resources/app.png' })

Push-Location $root
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }

    dotnet publish src/EveIncomeCockpit.Desktop/EveIncomeCockpit.Desktop.csproj `
        --configuration Release `
        --runtime $Runtime `
        --self-contained true `
        -p:Version=$Version `
        --output $publishDir
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    dotnet vpk pack `
        --packId EveIncomeCockpit `
        --packVersion $Version `
        --packDir $publishDir `
        --mainExe $mainExe `
        --packTitle 'Eve Income Cockpit' `
        --packAuthors 'Karybdhus' `
        --icon $icon `
        --outputDir $releaseDir
    if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }
}
finally {
    Pop-Location
}
