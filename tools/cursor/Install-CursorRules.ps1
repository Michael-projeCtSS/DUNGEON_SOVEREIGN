[CmdletBinding()]
param(
    [string]$MainRepo = "$env:USERPROFILE\Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN",
    [string]$CursorRepo = "$env:USERPROFILE\Documents\PROJEKTY_AI\DS_CURSOR_U09",
    [switch]$Apply
)
$ErrorActionPreference = 'Stop'
$source = Join-Path (Split-Path -Parent (Split-Path -Parent $PSScriptRoot)) '.cursor'
if (!(Test-Path -LiteralPath $source -PathType Container)) { throw "Extract the full patch first." }
foreach ($repo in @($MainRepo,$CursorRepo)) {
    if (!(Test-Path -LiteralPath $repo -PathType Container)) { Write-Warning "Missing workspace: $repo"; continue }
    $resolved = (Resolve-Path -LiteralPath $repo).Path.TrimEnd('\')
    $gitRoot = & git -C $resolved rev-parse --show-toplevel 2>$null
    if ($LASTEXITCODE -ne 0 -or !$gitRoot -or [IO.Path]::GetFullPath($gitRoot).TrimEnd('\') -ne $resolved) { throw "Not repository root: $repo" }
    foreach ($file in Get-ChildItem -LiteralPath $source -File -Recurse -Force) {
        $relative = $file.FullName.Substring($source.Length).TrimStart('\','/')
        $dest = Join-Path (Join-Path $resolved '.cursor') $relative
        if (Test-Path -LiteralPath $dest) {
            if ((Get-FileHash -LiteralPath $dest).Hash -eq (Get-FileHash -LiteralPath $file.FullName).Hash) { Write-Host "UNCHANGED $dest" }
            else { Write-Warning "CONFLICT - preserved existing: $dest" }
            continue
        }
        Write-Host "ADD $dest"
        if ($Apply) {
            New-Item -ItemType Directory -Path (Split-Path -Parent $dest) -Force | Out-Null
            Copy-Item -LiteralPath $file.FullName -Destination $dest
        }
    }
}
if (!$Apply) { Write-Host 'Dry run only. Repeat with -Apply to install.' }
