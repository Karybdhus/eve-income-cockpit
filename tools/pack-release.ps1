# Builds the installer and update packages with Velopack for one platform.
# Windows (win-x64): Setup.exe and portable zip. Linux (linux-x64, must run on Linux): AppImage.
# Used by the release workflow and for local test builds; output goes to ./Releases (git-ignored).
#
# A version with a "-local." suffix builds the test app: own name, icon, install folder and data folder, so it is
# installed beside the released app. Its output goes to ./Releases/Test; the "Update" button in the
# settings of an installed test app fetches the newest build from there, never a published release.
#
#   ./tools/pack-release.ps1 -Version 0.1.1
#   ./tools/pack-release.ps1 -Version 0.1.1 -Runtime linux-x64
#   ./tools/pack-release.ps1 -Version 0.1.2-local.20261203.111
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
$isTest = $Version -match '-local\.'
$edition = if ($isTest) { 'Test' } else { 'Release' }
$releaseDir = Join-Path $root $(if ($isTest) { 'Releases\Test' } else { 'Releases' })
$packId = if ($isTest) { 'EveIncomeCockpitTest' } else { 'EveIncomeCockpit' }
$title = if ($isTest) { 'Eve Income Cockpit Test' } else { 'Eve Income Cockpit' }
$mainExe = if ($Runtime -eq 'win-x64') { "$packId.exe" } else { $packId }
$iconName = if ($isTest) { 'app-test' } else { 'app' }
$iconType = if ($Runtime -eq 'win-x64') { 'ico' } else { 'png' }
$icon = Join-Path $root "src/EveIncomeCockpit.App/Resources/$iconName.$iconType"

# Shown in the window title of the test app, so it is clear which state is being tested.
$origin = @()
if ($isTest) {
    $branch = git -C $root branch --show-current
    $origin = @("-p:BuildBranch=$branch", "-p:BuildTime=$(Get-Date -Format 'yyyy-MM-dd HH:mm')", "-p:TestBuildFolder=$releaseDir")
}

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
        -p:AppEdition=$edition `
        @origin `
        --output $publishDir
    if ($LASTEXITCODE -ne 0) { throw 'dotnet publish failed.' }

    dotnet vpk pack `
        --packId $packId `
        --packVersion $Version `
        --packDir $publishDir `
        --mainExe $mainExe `
        --packTitle $title `
        --packAuthors 'Karybdhus' `
        --icon $icon `
        --outputDir $releaseDir
    if ($LASTEXITCODE -ne 0) { throw 'vpk pack failed.' }
}
finally {
    Pop-Location
}
