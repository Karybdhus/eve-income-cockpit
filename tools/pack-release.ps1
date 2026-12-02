# Builds the Windows installer (Setup.exe) and update packages with Velopack.
# Used by the release workflow and for local test builds; output goes to ./Releases (git-ignored).
#
#   ./tools/pack-release.ps1 -Version 0.1.0
param(
    [Parameter(Mandatory = $true)]
    [ValidatePattern('^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$')]
    [string] $Version
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publishDir = Join-Path $root 'publish'
$releaseDir = Join-Path $root 'Releases'

Push-Location $root
try {
    dotnet tool restore
    if ($LASTEXITCODE -ne 0) { throw 'dotnet tool restore failed.' }

    if (Test-Path $publishDir) { Remove-Item -Recurse -Force $publishDir }

    dotnet publish src/EveIncomeCockpit.App/EveIncomeCockpit.App.csproj `
        --configuration Release `
        --runtime win-x64 `
        --self-contained true `
        -p:Version=$Version `
        --output $publishDir
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    dotnet vpk pack `
        --packId EveIncomeCockpit `
        --packVersion $Version `
        --packDir $publishDir `
        --mainExe EveIncomeCockpit.exe `
        --packTitle 'Eve Income Cockpit' `
        --packAuthors 'Karybdhus' `
        --outputDir $releaseDir
    if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }
}
finally {
    Pop-Location
}
