<#
.SYNOPSIS
    Builds a release draft or publishes one, without opening GitHub.

.DESCRIPTION
    -Action Draft   checks the working tree and runs tools/check.ps1, sets the version, commits, pushes main and the
                    version tag, waits for the release workflow and writes notes from the commits since the last tag.
                    The release stays a draft.
    -Action Publish shows the newest draft with its files and publishes it after a typed confirmation.

    Needs the GitHub CLI (gh), signed in with push rights to the repository. VS Code runs both through
    .vscode/tasks.json ("Run Task").
#>
param(
    [Parameter(Mandatory)]
    [ValidateSet('Draft', 'Publish')]
    [string] $Action,

    [string] $Version
)

$ErrorActionPreference = 'Stop'
Set-Location (Split-Path $PSScriptRoot -Parent)

$Props = 'Directory.Build.props'
$Workflow = 'release.yml'
$RequiredAssets = @('EveIncomeCockpit-win-Setup.exe', 'EveIncomeCockpit-win-Portable.zip', 'EveIncomeCockpit.AppImage')

function Invoke-Native {
    param([Parameter(Mandatory)][scriptblock] $Command, [string] $Failure)

    & $Command
    if ($LASTEXITCODE -ne 0) {
        throw $(if ($Failure) { $Failure } else { "Failed: $Command" })
    }
}

function Assert-Tools {
    if (-not (Get-Command gh -ErrorAction SilentlyContinue)) {
        throw 'The GitHub CLI (gh) is missing: https://cli.github.com, then "gh auth login".'
    }

    # Windows PowerShell turns redirected native error output into errors, so the check runs without -Stop.
    $ErrorActionPreference = 'Continue'
    gh auth status *> $null
    $signedIn = $LASTEXITCODE -eq 0
    $ErrorActionPreference = 'Stop'

    if (-not $signedIn) {
        throw 'gh is not signed in: run "gh auth login".'
    }
}

function Get-CurrentVersion {
    $match = Select-String -Path $Props -Pattern '<Version>([^<]+)</Version>'
    return $match.Matches[0].Groups[1].Value
}

function Get-NextPatch([string] $current) {
    $core = ($current -split '-')[0]
    $parts = $core.Split('.')
    return "$($parts[0]).$($parts[1]).$([int]$parts[2] + 1)"
}

function Assert-CleanMain {
    if ((git rev-parse --abbrev-ref HEAD) -ne 'main') {
        throw 'Releases are built from main only.'
    }

    if (git status --porcelain --untracked-files=no) {
        throw 'There are uncommitted changes. Commit them first.'
    }

    Invoke-Native { git fetch --quiet origin main --tags } 'Fetching origin failed.'

    if ([int](git rev-list --count HEAD..origin/main) -gt 0) {
        throw 'origin/main has commits that are missing here. Pull first.'
    }
}

function Read-Version {
    $current = Get-CurrentVersion
    $suggested = Get-NextPatch $current

    if ($Version) {
        $chosen = $Version
    }
    else {
        $answer = Read-Host "Version (current $current, Enter for $suggested)"
        $chosen = if ($answer) { $answer.Trim().TrimStart('v') } else { $suggested }
    }

    if ($chosen -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.]+)?$') {
        throw "'$chosen' is not a version like 1.2.3 or 1.2.3-beta.1."
    }

    if (git tag --list "v$chosen") {
        throw "Tag v$chosen exists already. Tags are never moved: choose the next version."
    }

    return $chosen
}

function Set-Version([string] $newVersion) {
    $text = [IO.File]::ReadAllText((Resolve-Path $Props))
    $text = [regex]::Replace($text, '<Version>[^<]+</Version>', "<Version>$newVersion</Version>", 1)
    [IO.File]::WriteAllText((Resolve-Path $Props), $text)

    Invoke-Native { git add -- $Props }
    Invoke-Native { git commit --quiet -m "Set version $newVersion" } 'Committing the version failed.'
}

function Wait-ReleaseRun([string] $tag) {
    Write-Host "Waiting for the release build of $tag ..."
    $runId = $null

    for ($attempt = 0; $attempt -lt 30 -and -not $runId; $attempt++) {
        Start-Sleep -Seconds 5
        $runId = gh run list --workflow $Workflow --branch $tag --limit 1 --json databaseId --jq '.[0].databaseId'
    }

    if (-not $runId) {
        throw "No release run for $tag appeared. Check the Actions tab."
    }

    Invoke-Native { gh run watch $runId --exit-status --interval 30 } "The release build failed. Fix it and release the next patch version; $tag stays as it is."
}

function Get-InstallationSection([string] $previousTag) {
    if (-not $previousTag) {
        return ''
    }

    # gh prints one line per array element; joined, the body is one string again.
    $body = (gh release view $previousTag --json body --jq '.body') -join "`n"
    $start = $body.IndexOf('Installation')

    return $(if ($start -ge 0) { $body.Substring($start).Trim() } else { '' })
}

function Write-Notes([string] $tag, [string] $newVersion) {
    $previousTag = git tag --merged "$tag^" --sort=-creatordate --list 'v*' | Select-Object -First 1
    $range = if ($previousTag) { "$previousTag..$tag" } else { $tag }
    $changes = git log --format='- %s' $range | Where-Object { $_ -notmatch '^- Set version ' }

    $notes = @(
        "Eve Income Cockpit $newVersion.",
        '',
        'Changes',
        ($changes -join "`n"),
        '',
        (Get-InstallationSection $previousTag)
    ) -join "`n"

    $file = Join-Path ([IO.Path]::GetTempPath()) "eic-notes-$newVersion.md"
    [IO.File]::WriteAllText($file, $notes.Trim() + "`n")

    try {
        Invoke-Native { gh release edit $tag --notes-file $file } 'Writing the release notes failed.'
    }
    finally {
        Remove-Item -LiteralPath $file -ErrorAction SilentlyContinue
    }
}

function Show-Release([string] $tag) {
    $release = gh release view $tag --json isDraft,url,assets | ConvertFrom-Json
    $names = @($release.assets | ForEach-Object { $_.name })
    $missing = @($RequiredAssets | Where-Object { $names -notcontains $_ })

    Write-Host ''
    Write-Host "$tag  draft: $($release.isDraft)  $($release.url)"
    $names | ForEach-Object { Write-Host "  $_" }

    if ($missing.Count -gt 0) {
        Write-Host "Missing: $($missing -join ', ')" -ForegroundColor Yellow
    }

    return $missing.Count -eq 0
}

function Invoke-Draft {
    Assert-CleanMain
    $newVersion = Read-Version
    $tag = "v$newVersion"

    Write-Host 'Running the checks ...'
    Invoke-Native { powershell -ExecutionPolicy Bypass -File .\tools\check.ps1 } 'The checks failed; nothing was released.'

    Set-Version $newVersion
    Invoke-Native { git push --quiet origin main } 'Pushing main failed.'
    Invoke-Native { git tag $tag }
    Invoke-Native { git push --quiet origin $tag } 'Pushing the tag failed.'

    Wait-ReleaseRun $tag
    Write-Notes $tag $newVersion
    [void](Show-Release $tag)

    Write-Host ''
    Write-Host "Draft $tag is ready. Install it to test; publish with the task 'Release: veröffentlichen'." -ForegroundColor Green
}

function Invoke-Publish {
    $tag = if ($Version) { "v$($Version.TrimStart('v'))" } else {
        gh release list --limit 20 --json tagName,isDraft --jq '[.[] | select(.isDraft)][0].tagName'
    }

    if (-not $tag) {
        throw 'There is no draft to publish.'
    }

    if (-not (Show-Release $tag)) {
        throw "$tag lacks files; it is not published."
    }

    $answer = Read-Host "Type the version ($($tag.TrimStart('v'))) to publish $tag for everyone"

    if ($answer.Trim().TrimStart('v') -ne $tag.TrimStart('v')) {
        Write-Host 'Not published.'
        return
    }

    Invoke-Native { gh release edit $tag --draft=false } 'Publishing failed.'
    Write-Host "$tag is published. Installed apps update on their next start." -ForegroundColor Green
}

Assert-Tools

if ($Action -eq 'Draft') {
    Invoke-Draft
}
else {
    Invoke-Publish
}
