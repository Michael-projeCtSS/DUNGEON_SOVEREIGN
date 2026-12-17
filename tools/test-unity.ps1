# Dungeon Sovereign · Unity smoke test (U00). Wymaga otwartego edytora z pakietem com.unity.pipeline.
# Użycie: powershell -NoProfile -ExecutionPolicy Bypass -File tools/test-unity.ps1 [-Out reports/U01/data/test-unity.json] [-SkipPlayMode]
# Kroki: status edytora -> rekompilacja C# -> testy EditMode -> testy PlayMode -> konsola. Brak edytora = NOT RUN, nie PASS.
param(
    [string]$Out = '',
    [switch]$SkipPlayMode
)
$ErrorActionPreference = 'Continue'
$repo = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repo 'Unity\DUNGEON SOVEREIGN'
$result = [ordered]@{ utc = (Get-Date).ToUniversalTime().ToString('o'); project = 'Unity/DUNGEON SOVEREIGN'; steps = [ordered]@{} }

function Invoke-Unity([string[]]$UnityArgs) {
    $output = & unity command --project-path $project @UnityArgs 2>&1 | Out-String
    return @{ code = $LASTEXITCODE; text = $output }
}
function Set-Step([string]$name, [string]$status, [string]$evidence) {
    $result.steps[$name] = [ordered]@{ status = $status; evidence = $evidence.Trim() }
    $color = @{ PASS = 'Green'; FAIL = 'Red'; 'NOT RUN' = 'Yellow' }[$status]
    Write-Host ("{0,-8} {1}" -f $status, $name) -ForegroundColor $color
}

if (-not (Get-Command unity -ErrorAction SilentlyContinue)) {
    Set-Step 'unity-cli' 'NOT RUN' 'unity CLI not on PATH'
} else {
    $status = Invoke-Unity @('editor', 'status')
    if ($status.code -ne 0 -or $status.text -notmatch 'status: ready') {
        Set-Step 'editor' 'NOT RUN' ('Editor not reachable: ' + $status.text)
    } else {
        Set-Step 'editor' 'PASS' (($status.text -split "`n" | Select-String 'unityVersion|playMode') -join '; ')
        $null = Invoke-Unity @('script', 'recompile')
        $compile = $null
        for ($i = 0; $i -lt 90; $i++) {
            $compile = Invoke-Unity @('script', 'recompile_status')
            if ($compile.text -match 'status: (completed|up_to_date)' -or $compile.text -match 'failed: true') { break }
            Start-Sleep -Milliseconds 1000
        }
        if ($compile.text -match 'failed: false') { Set-Step 'csharp-compile' 'PASS' 'recompile_status completed, failed=false' }
        else { Set-Step 'csharp-compile' 'FAIL' $compile.text }

        $edit = Invoke-Unity @('test', 'run', '--mode', 'editor', '--filter-type', 'assembly', '--filter', 'DungeonSovereign.Tests.EditMode', '--timeout', '1500')
        $passed = ([regex]::Matches($edit.text, '\bPassed\b')).Count
        $failed = ([regex]::Matches($edit.text, '\bFailed\b')).Count
        if ($passed -gt 0 -and $failed -eq 0) { Set-Step 'tests-editmode' 'PASS' "$passed passed, 0 failed" }
        else { Set-Step 'tests-editmode' 'FAIL' "$passed passed, $failed failed`n$($edit.text)" }

        if ($SkipPlayMode) { Set-Step 'tests-playmode' 'NOT RUN' 'skipped by -SkipPlayMode' }
        else {
            $null = Invoke-Unity @('test', 'run', '--mode', 'playmode', '--async-tests', 'true', '--filter-type', 'assembly', '--filter', 'DungeonSovereign.Tests.PlayMode')
            $play = $null
            for ($i = 0; $i -lt 120; $i++) {
                $play = Invoke-Unity @('test', 'status')
                if ($play.text -match 'status: completed') { break }
                Start-Sleep -Milliseconds 1000
            }
            if ($play.text -match '"failed":0' -and $play.text -match '"passed":[1-9]') { Set-Step 'tests-playmode' 'PASS' (($play.text -split "`n" | Select-String 'summary') -join '') }
            else { Set-Step 'tests-playmode' 'FAIL' $play.text }
        }
        $console = Invoke-Unity @('console', 'status')
        if ($console.text -match '"consoleErrors":0' -and $console.text -match '"compilationFailed":false') { Set-Step 'console' 'PASS' 'consoleErrors=0, compilationFailed=false' }
        else { Set-Step 'console' 'FAIL' $console.text }
    }
}
if ($Out) {
    $path = if ([IO.Path]::IsPathRooted($Out)) { $Out } else { Join-Path $repo $Out }
    New-Item -ItemType Directory -Force (Split-Path -Parent $path) | Out-Null
    ($result | ConvertTo-Json -Depth 5) | Out-File -FilePath $path -Encoding utf8
    Write-Host "Saved $Out"
}
if ($result.steps.Values | Where-Object { $_.status -eq 'FAIL' }) { exit 1 }
if ($result.steps.Values | Where-Object { $_.status -eq 'NOT RUN' }) { exit 2 }
exit 0
