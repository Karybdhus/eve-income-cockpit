# Runs the four local checks the CI runs: format, build, size guard, tests.
# Build output goes to %TEMP% so the working tree stays unchanged.
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Push-Location $root
try {
    $artifacts = Join-Path $env:TEMP 'eic-art'
    $steps = @(
        @{ Name = 'format';    Run = { dotnet format EveIncomeCockpit.slnx --verify-no-changes } },
        @{ Name = 'build';     Run = { dotnet build EveIncomeCockpit.slnx --artifacts-path $artifacts -p:NuGetAudit=false } },
        @{ Name = 'sizeguard'; Run = { dotnet run tools/SizeGuard.cs -p:NuGetAudit=false -- src } },
        @{ Name = 'tests';     Run = { & (Join-Path $artifacts 'bin/EveIncomeCockpit.Tests/debug/EveIncomeCockpit.Tests.exe') } }
    )
    foreach ($step in $steps) {
        $output = & $step.Run 2>&1
        if ($LASTEXITCODE -ne 0) {
            $output | Select-Object -Last 30
            throw "Check '$($step.Name)' failed."
        }
        "OK  $($step.Name)"
    }
}
finally { Pop-Location }
