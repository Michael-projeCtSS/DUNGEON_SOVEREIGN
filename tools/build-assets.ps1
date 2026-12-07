$ErrorActionPreference = 'Stop'
Set-Location (Split-Path -Parent $PSScriptRoot)
$p = Get-Content .local/paths.json -Raw | ConvertFrom-Json
& $p.blender --background --factory-startup --python-exit-code 1 --python tools/blender/generate_tile.py
if ($LASTEXITCODE -ne 0) { throw 'Blender generation failed' }
Write-Host 'GLB generated (archival Godot sample). For Unity use tools/blender/u01_race_bases.py (FBX) and inspect in engine before acceptance.'
