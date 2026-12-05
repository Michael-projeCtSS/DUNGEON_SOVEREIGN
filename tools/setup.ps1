param([string]$Godot, [string]$Blender)
$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
Set-Location $root
foreach ($tool in @('git','node','npm','python','uv','claude','codex')) {
    if (Get-Command $tool -ErrorAction SilentlyContinue) { Write-Host "FOUND $tool" } else { Write-Warning "MISSING $tool" }
}
if (!$Godot) { $Godot = Read-Host 'Full path to Godot EXE' }
if (!$Blender) { $Blender = Read-Host 'Full path to Blender EXE' }
$Godot = $Godot.Trim('"'); $Blender = $Blender.Trim('"')
foreach ($path in @($Godot,$Blender)) { if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Not found: $path" } }
$Godot = (Resolve-Path -LiteralPath $Godot).Path; $Blender = (Resolve-Path -LiteralPath $Blender).Path
New-Item -ItemType Directory -Force .local | Out-Null
@{godot=$Godot;blender=$Blender} | ConvertTo-Json | Set-Content -Encoding UTF8 .local/paths.json
& $Godot --version
& $Blender --version
Get-CimInstance Win32_VideoController | Select-Object Name,AdapterRAM,DriverVersion | Format-Table
if (Get-Command nvidia-smi -ErrorAction SilentlyContinue) { & nvidia-smi --query-gpu=name,memory.total --format=csv }
Write-Host 'Paths saved. Review README and run MCP init separately.'
