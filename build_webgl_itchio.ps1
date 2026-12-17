$ErrorActionPreference = "Stop"

$ProjectRoot = Split-Path -Parent $MyInvocation.MyCommand.Path
$BuildDir = Join-Path $ProjectRoot "Builds\WebGL"
$ZipPath = Join-Path $ProjectRoot "Builds\CarMatch_WebGL_ItchIO.zip"
$LogFile = Join-Path $ProjectRoot "Builds\webgl_build.log"
$LocalDemoDir = Join-Path $ProjectRoot "Builds\LocalDemo"
$Level6Asset = Join-Path $ProjectRoot "Assets\Resources\Levels\level_06.json"
$Level6Meta = Join-Path $ProjectRoot "Assets\Resources\Levels\level_06.json.meta"
$Level6Backup = Join-Path $LocalDemoDir "level_06.json"
$Level6MetaBackup = Join-Path $LocalDemoDir "level_06.json.meta"

Write-Host "=== Car Match: Low-RAM Headless WebGL Build for itch.io ===" -ForegroundColor Cyan

# 1. Check if Unity Editor is already running
$runningUnity = Get-Process -Name "Unity" -ErrorAction SilentlyContinue
if ($runningUnity) {
    Write-Host "[WARNING] Unity Editor is currently open. Close Unity Editor first to free RAM and release the project lock!" -ForegroundColor Yellow
    exit 1
}

# 2. Locate Unity 6000.6.11f1 executable
$candidatePaths = @(
    "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe",
    "D:\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe",
    "C:\Program Files\Unity 6000.6.11f1\Editor\Unity.exe"
)
$UnityExe = $candidatePaths | Where-Object { Test-Path $_ } | Select-Object -First 1

if (-not $UnityExe) {
    $hubRoot = "C:\Program Files\Unity\Hub\Editor"
    if (Test-Path $hubRoot) {
        $UnityExe = Get-ChildItem -Path $hubRoot -Filter "Unity.exe" -Recurse -ErrorAction SilentlyContinue |
            Sort-Object FullName -Descending |
            Select-Object -First 1 -ExpandProperty FullName
    }
}

if (-not $UnityExe) {
    Write-Host "[ERROR] Could not find Unity.exe automatically. Edit build_webgl_itchio.ps1 to set `$UnityExe." -ForegroundColor Red
    exit 1
}

Write-Host "Using Unity: $UnityExe" -ForegroundColor Gray

# 3. Temporarily exclude local level_06.json so itch.io build has the 5 official levels
New-Item -ItemType Directory -Force -Path $LocalDemoDir | Out-Null
$movedLevel6 = $false
if (Test-Path $Level6Asset) {
    Move-Item -Path $Level6Asset -Destination $Level6Backup -Force
    if (Test-Path $Level6Meta) {
        Move-Item -Path $Level6Meta -Destination $Level6MetaBackup -Force
    }
    $movedLevel6 = $true
    Write-Host "Temporarily moved local level_06.json out of Assets/Resources/Levels/ for 5-level release build." -ForegroundColor Yellow
}

try {
    if (Test-Path $BuildDir) {
        Remove-Item -Path $BuildDir -Recurse -Force
    }
    New-Item -ItemType Directory -Force -Path $BuildDir | Out-Null

    Write-Host "Running Unity in headless batchmode (no GUI = much lower RAM)..." -ForegroundColor Cyan
    Write-Host "Log file: $LogFile" -ForegroundColor Gray

    $argsList = @(
        "-batchmode",
        "-nographics",
        "-quit",
        "-projectPath", "`"$ProjectRoot`"",
        "-buildTarget", "WebGL",
        "-executeMethod", "CarMatch.Editor.WebGLBuildConfigurator.BuildWebGLBatch",
        "-logFile", "`"$LogFile`""
    )

    $proc = Start-Process -FilePath $UnityExe -ArgumentList $argsList -Wait -PassThru -NoNewWindow
    if ($proc.ExitCode -ne 0) {
        Write-Host "[ERROR] Unity build failed with exit code $($proc.ExitCode). Check log: $LogFile" -ForegroundColor Red
        exit $proc.ExitCode
    }

    $indexHtml = Join-Path $BuildDir "index.html"
    if (-not (Test-Path $indexHtml)) {
        Write-Host "[ERROR] Builds/WebGL/index.html was not produced. Check log: $LogFile" -ForegroundColor Red
        exit 1
    }

    # 4. Package itch.io zip (index.html at root of archive)
    if (Test-Path $ZipPath) {
        Remove-Item -Path $ZipPath -Force
    }

    Write-Host "Creating itch.io zip package (POSIX forward slashes)..." -ForegroundColor Cyan
    Add-Type -AssemblyName System.IO.Compression
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $zip = [System.IO.Compression.ZipFile]::Open($ZipPath, [System.IO.Compression.ZipArchiveMode]::Create)
    try {
        Get-ChildItem -Path $BuildDir -File -Recurse | ForEach-Object {
            $rel = $_.FullName.Substring($BuildDir.Length + 1).Replace('\', '/')
            [System.IO.Compression.ZipFileExtensions]::CreateEntryFromFile($zip, $_.FullName, $rel, [System.IO.Compression.CompressionLevel]::Optimal) | Out-Null
        }
    }
    finally {
        $zip.Dispose()
    }

    $zipSizeMB = [math]::Round((Get-Item $ZipPath).Length / 1MB, 2)
    Write-Host ""
    Write-Host "=== BUILD COMPLETE ===" -ForegroundColor Green
    Write-Host "Folder : $BuildDir" -ForegroundColor Green
    Write-Host "Zip    : $ZipPath ($zipSizeMB MB)" -ForegroundColor Green
    Write-Host ""
    Write-Host "itch.io Upload Settings:" -ForegroundColor Cyan
    Write-Host "  1. Kind of project: HTML"
    Write-Host "  2. Upload file: Builds\CarMatch_WebGL_ItchIO.zip"
    Write-Host "  3. Check: 'This file will be played in the browser'"
    Write-Host "  4. Viewport dimensions: 540 x 960 (or enable Fullscreen button)"
    Write-Host "  5. Check: 'Mobile friendly'"
}
finally {
    if ($movedLevel6 -or (Test-Path $Level6Backup)) {
        Move-Item -Path $Level6Backup -Destination $Level6Asset -Force
        if (Test-Path $Level6MetaBackup) {
            Move-Item -Path $Level6MetaBackup -Destination $Level6Meta -Force
        }
        Write-Host "Restored local level_06.json back to Assets/Resources/Levels/." -ForegroundColor Gray
    }
}
