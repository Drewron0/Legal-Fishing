# Creates a lightweight shareable ZIP (~45 MB) excluding Unity Library/Temp/Logs, .git, and .blend1 backups.
$ErrorActionPreference = "Stop"

$root = Split-Path -Parent $PSScriptRoot
$stamp = Get-Date -Format "yyyyMMdd_HHmm"
$outZip = Join-Path $root "DermagaLestari_CleanShare_$stamp.zip"
$stageDir = Join-Path $env:TEMP "DL_CleanShare_$stamp"

if (Test-Path $stageDir) { Remove-Item $stageDir -Recurse -Force }
New-Item -ItemType Directory -Path $stageDir | Out-Null

Write-Host "Menyiapkan paket bersih di $stageDir ..." -ForegroundColor Cyan

# 1. Copy root docs & reference files
Get-ChildItem $root -File | Where-Object {
    $_.Name -notin @("AGENTS.md", "CLAUDE.md") -and (
        $_.Extension -in @(".md", ".html", ".pdf", ".py", ".gitignore", ".gitattributes") -or $_.Name -eq "README.md"
    )
} | Copy-Item -Destination $stageDir

# 2. Copy Docs, Tools (excluding __pycache__), and Blender (excluding .blend1/.blend2)
foreach ($dir in @("Docs", "Tools", "Blender", "Audio", "UI")) {
    $src = Join-Path $root $dir
    if (Test-Path $src) {
        $dst = Join-Path $stageDir $dir
        robocopy $src $dst /E /XD __pycache__ _cadangan /XF *.blend1 *.blend2 *.blend@ *.pyc | Out-Null
    }
}

# 3. Copy ONLY essential Unity folders (Assets, ProjectSettings, Packages)
$unitySrc = Join-Path $root "My project (1)"
$unityDst = Join-Path $stageDir "My project (1)"
New-Item -ItemType Directory -Path $unityDst | Out-Null

foreach ($uDir in @("Assets", "ProjectSettings", "Packages")) {
    $s = Join-Path $unitySrc $uDir
    if (Test-Path $s) {
        $d = Join-Path $unityDst $uDir
        robocopy $s $d /E /XF *.tmp *.log | Out-Null
    }
}

if (Test-Path $outZip) { Remove-Item $outZip -Force }
Write-Host "Mengompres ke $outZip ..." -ForegroundColor Cyan
Compress-Archive -Path "$stageDir\*" -DestinationPath $outZip -CompressionLevel Optimal

Remove-Item $stageDir -Recurse -Force
$sizeMB = [math]::Round((Get-Item $outZip).Length / 1MB, 2)
Write-Host "Selesai! File siap dibagikan: $outZip ($sizeMB MB)" -ForegroundColor Green
