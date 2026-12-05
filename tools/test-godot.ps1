$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$p = Get-Content .local/paths.json -Raw | ConvertFrom-Json
$godot = $p.godot
$consoleExe = [IO.Path]::ChangeExtension($godot, $null).TrimEnd('.') + '_console.exe'
if (Test-Path -LiteralPath $consoleExe) { $godot = $consoleExe }
New-Item -ItemType Directory -Force .local/logs | Out-Null
& $godot --headless --path . --import *> .local/logs/import.log
$importExit = $LASTEXITCODE
if ($importExit -ne 0 -or (Select-String -Quiet -Path .local/logs/import.log -Pattern 'SCRIPT ERROR:|Parse Error:|ERROR:')) { throw 'Import failed or errors logged. Read .local/logs/import.log' }
& $godot --headless --path . --quit-after 120 *> .local/logs/smoke.log
$smokeExit = $LASTEXITCODE
if ($smokeExit -ne 0 -or (Select-String -Quiet -Path .local/logs/smoke.log -Pattern 'SCRIPT ERROR:|Parse Error:|ERROR:')) { throw 'Smoke failed or errors logged. Read .local/logs/smoke.log' }
Write-Host 'Import and smoke process passed. Visual/gameplay tests still required.'
