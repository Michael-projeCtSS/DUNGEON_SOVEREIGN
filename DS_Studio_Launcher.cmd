@echo off
setlocal
set "DS_LAUNCHER=%~f0"
title Dungeon Sovereign - Studio Launcher
powershell.exe -NoLogo -NoProfile -Command "$ErrorActionPreference='Stop'; $s=[IO.File]::ReadAllText($env:DS_LAUNCHER); & ([scriptblock]::Create(($s -split '(?m)^# POWERSHELL_PAYLOAD\r?$',2)[1]))"
set "DS_RESULT=%ERRORLEVEL%"
echo.
echo Press any key to close this launcher. Started applications stay open.
pause >nul
exit /b %DS_RESULT%
# POWERSHELL_PAYLOAD
$ErrorActionPreference = 'Stop'
$launcherDir = Split-Path -Parent $env:DS_LAUNCHER
$defaultProject = Join-Path $env:USERPROFILE 'Documents\PROJEKTY_AI\DUNGEON_SOVEREIGN'
$project = $null
$unityProject = $null
foreach ($root in @($launcherDir, $defaultProject)) {
    foreach ($relative in @('Unity\DUNGEON SOVEREIGN', 'Unity')) {
        $candidate = Join-Path $root $relative
        if (Test-Path -LiteralPath (Join-Path $candidate 'ProjectSettings\ProjectVersion.txt') -PathType Leaf) {
            $project = (Resolve-Path -LiteralPath $root).Path
            $unityProject = (Resolve-Path -LiteralPath $candidate).Path
            break
        }
    }
    if ($unityProject) { break }
}
if (!$unityProject) { throw 'Unity project not found. Expected Unity\DUNGEON SOVEREIGN\ProjectSettings\ProjectVersion.txt under the repo root.' }
Set-Location -LiteralPath $project
$pathsFile = Join-Path $project '.local\paths.json'
$paths = $null
if (Test-Path -LiteralPath $pathsFile) {
    try { $paths = Get-Content -LiteralPath $pathsFile -Raw | ConvertFrom-Json } catch { Write-Warning 'Cannot read .local/paths.json; using known installation paths.' }
}
$versionText = Get-Content -LiteralPath (Join-Path $unityProject 'ProjectSettings\ProjectVersion.txt') -Raw
if ($versionText -notmatch '(?m)^m_EditorVersion:\s*(\S+)') { throw 'Cannot read Unity editor version from ProjectVersion.txt.' }
$unityVersion = $Matches[1]
$defaultUnity = Join-Path $env:ProgramFiles "Unity\Hub\Editor\$unityVersion\Editor\Unity.exe"
$defaultBlender = 'C:\Program Files\Blender Foundation\Blender 5.3\blender.exe'
function First-File($candidates) {
    foreach ($candidate in $candidates) {
        if ($candidate -and (Test-Path -LiteralPath $candidate -PathType Leaf)) { return (Resolve-Path -LiteralPath $candidate).Path }
    }
}
$unityEditor = First-File @($paths.unityEditor, $defaultUnity)
$unityCli = Get-Command unity.exe -CommandType Application -ErrorAction SilentlyContinue | Select-Object -First 1
$blender = First-File @($paths.blender, $defaultBlender)
if ($blender -and [IO.Path]::GetFileName($blender) -eq 'blender-launcher.exe') {
    $blender = First-File @((Join-Path (Split-Path -Parent $blender) 'blender.exe'), $defaultBlender)
}
$comfyRoot = 'C:\AI\ComfyUI_windows_portable'
$comfyBat = Join-Path $comfyRoot 'run_nvidia_gpu.bat'
$mak = First-File @(
    (Join-Path $env:LOCALAPPDATA 'Mr. Mak Workspace\mrmak-workspace.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Mr. Mak Workspace\mrmak-workspace.exe'),
    (Join-Path $env:ProgramFiles 'Mr. Mak Workspace\mrmak-workspace.exe'),
    (Join-Path $env:LOCALAPPDATA 'Programs\Mr. Mak Workspace\Mr. Mak Workspace.exe')
)
if (!$mak) {
    $shortcutDirs = @((Join-Path $env:APPDATA 'Microsoft\Windows\Start Menu\Programs'), (Join-Path $env:ProgramData 'Microsoft\Windows\Start Menu\Programs'))
    try {
        $shell = New-Object -ComObject WScript.Shell
        $shortcuts = Get-ChildItem -LiteralPath $shortcutDirs -Filter '*.lnk' -Recurse -ErrorAction SilentlyContinue | Where-Object { $_.Name -match 'Mr\.?\s*Mak|mrmak' }
        foreach ($shortcut in $shortcuts) {
            $target = $shell.CreateShortcut($shortcut.FullName).TargetPath
            if ($target -and [IO.Path]::GetFileName($target) -match '^(mrmak-workspace|Mr\. Mak Workspace)\.exe$' -and (Test-Path -LiteralPath $target -PathType Leaf)) { $mak = $target; break }
        }
    } catch { Write-Warning 'Could not inspect Start menu shortcuts.' }
}
function Test-LocalPort([int]$port) {
    $tcp = New-Object System.Net.Sockets.TcpClient
    try { $task = $tcp.ConnectAsync('127.0.0.1', $port); return ($task.Wait(300) -and $tcp.Connected) } catch { return $false } finally { $tcp.Dispose() }
}
function Test-UnityPipeline {
    if (!$unityCli) { return $false }
    try {
        $ErrorActionPreference = 'Continue'
        Push-Location -LiteralPath $unityProject
        try {
            $output = & $unityCli.Source command 2>$null
            $code = $LASTEXITCODE
        } finally { Pop-Location }
        $result = $output -join "`n"
        return ($code -eq 0 -and $result -match '(?m)\bscene\s+\d+' -and $result -match '(?m)\bgameobject\s+\d+')
    } catch { return $false }
}
function Test-UnityProjectRunning {
    try {
        $expected = $unityProject.Replace('/', '\').TrimEnd('\')
        $editors = Get-CimInstance Win32_Process -Filter "Name = 'Unity.exe'" -ErrorAction Stop
        foreach ($editor in $editors) {
            if ($editor.CommandLine -and $editor.CommandLine -match '(?i)(?:^|\s)-projectPath\s+(?:"([^"]+)"|(\S+))') {
                $actual = if ($Matches[1]) { $Matches[1] } else { $Matches[2] }
                if ($actual.Replace('/', '\').TrimEnd('\') -ieq $expected) { return $true }
            }
        }
    } catch { Write-Warning 'Could not inspect Unity process list.' }
    return ((Test-Path -LiteralPath (Join-Path $unityProject 'Temp\UnityLockfile')) -and [bool](Get-Process -Name Unity -ErrorAction SilentlyContinue))
}
function Test-ComfyAPI {
    try {
        $response = Invoke-RestMethod -Uri 'http://127.0.0.1:8188/system_stats' -TimeoutSec 3
        return ($null -ne $response.system.comfyui_version)
    } catch { return $false }
}
function Test-ExecutableRunning([string]$exe) {
    if (!$exe) { return $false }
    $name = [IO.Path]::GetFileNameWithoutExtension($exe)
    return [bool](Get-Process -Name $name -ErrorAction SilentlyContinue)
}
function Start-StudioApp([string]$label, [string]$exe, [string]$arguments) {
    if (!$exe -or !(Test-Path -LiteralPath $exe -PathType Leaf)) { Write-Warning "$label not found."; return }
    try {
        $params = @{FilePath=$exe; WorkingDirectory=(Split-Path -Parent $exe); ErrorAction='Stop'}
        if ($arguments) { $params.ArgumentList = $arguments }
        Start-Process @params
        Write-Host "START: $label" -ForegroundColor Cyan
    } catch { Write-Warning "$label could not start: $_" }
}
Write-Host 'DUNGEON SOVEREIGN - Studio Launcher' -ForegroundColor Cyan
Write-Host "Project: $project"
Write-Host "Unity project: $unityProject ($unityVersion)"
Write-Host 'No agents, paid APIs or image generation will be started by this launcher.'
Write-Host ''
if (Test-UnityProjectRunning) {
    Write-Host 'SKIP: Unity project already running or starting.' -ForegroundColor Yellow
} elseif (Test-UnityPipeline) {
    Write-Host 'SKIP: Unity Pipeline already connected.' -ForegroundColor Yellow
} else {
    Start-StudioApp 'Unity Editor' $unityEditor ('-projectPath "' + $unityProject + '"')
}
if (Test-LocalPort 9876) {
    Write-Host 'SKIP: Blender bridge already listening on 9876.' -ForegroundColor Yellow
} elseif (Test-ExecutableRunning $blender) {
    Write-Warning 'Blender already running; MCP bridge not ready. Check addon Auto Start / Start MCP Server.'
} else {
    Start-StudioApp 'Blender' $blender ''
}
$comfyStarted = $false
if (Test-LocalPort 8188) {
    Write-Host 'SKIP: Port 8188 already in use; checking ComfyUI API.' -ForegroundColor Yellow
} else {
    $running = $false
    try {
        $running = [bool](Get-CimInstance Win32_Process -Filter "Name = 'python.exe' OR Name = 'pythonw.exe'" -ErrorAction Stop | Where-Object { $_.ExecutablePath -and $_.ExecutablePath.StartsWith($comfyRoot,[StringComparison]::OrdinalIgnoreCase) -and $_.CommandLine -match 'main\.py' } | Select-Object -First 1)
    } catch { Write-Warning 'Could not inspect ComfyUI process list.' }
    if ($running) { Write-Host 'SKIP: ComfyUI Python process is already starting.' -ForegroundColor Yellow }
    elseif (Test-Path -LiteralPath $comfyBat -PathType Leaf) {
        try {
            Start-Process -FilePath $env:ComSpec -ArgumentList '/d /c run_nvidia_gpu.bat' -WorkingDirectory $comfyRoot -WindowStyle Minimized -ErrorAction Stop
            $comfyStarted = $true
            Write-Host 'START: ComfyUI NVIDIA (separate console)' -ForegroundColor Cyan
        } catch { Write-Warning "ComfyUI could not start: $_" }
    } else { Write-Warning "ComfyUI launcher not found: $comfyBat" }
}
if ($mak) {
    # Original Mr. Mak supports --repo; a running single instance reveals its windows.
    if (Test-ExecutableRunning $mak) { Write-Host 'Mr. Mak is already running; revealing windows in existing workspace.' -ForegroundColor Yellow }
    Start-StudioApp 'Mr. Mak Workspace' $mak ('--repo "' + $project + '"')
} else { Write-Warning 'Mr. Mak Workspace executable not found. Open it from Start menu.' }
Write-Host ''
Write-Host 'Checking local services (up to 60 seconds)...'
$deadline = (Get-Date).AddSeconds(60)
do {
    $u = Test-UnityPipeline
    $b = Test-LocalPort 9876
    $c = Test-ComfyAPI
    if ($u -and $b -and $c) { break }
    if ((Get-Date) -ge $deadline) { break }
    Start-Sleep -Seconds 2
} while ($true)
function Show-Result([string]$name,[bool]$ok) {
    if ($ok) { Write-Host "PASS: $name" -ForegroundColor Green }
    else { Write-Host "CHECK: $name" -ForegroundColor Yellow }
}
Write-Host ''
Show-Result 'Unity Pipeline CLI (project-specific)' $u
Show-Result 'Blender bridge TCP 9876' $b
Show-Result 'ComfyUI API 8188 /system_stats' $c
if ($c -and $comfyStarted) { Start-Process 'http://127.0.0.1:8188' }
Write-Host ''
Write-Host 'Service checks do not prove MCP tool calls inside agents.'
Write-Host 'Mr. Mak: select Codex OR Claude in the Dungeon Sovereign workspace.'
Write-Host 'If already open on a different workspace, switch project manually.'
Write-Host 'FFmpeg, Audacity and asset tools are available on demand; no need to run them now.'
if (!$u -or !$b -or !$c -or !$mak) { exit 1 }
exit 0
