# Packages a clean, version-free download ZIP (dist/Virtual-EFB.zip -> extracts to Virtual-EFB/)
# Usage: powershell -ExecutionPolicy Bypass -File tools\make-release-zip.ps1 [-FolderName Virtual-EFB] [-OutDir dist]
param(
  [string]$FolderName = 'Virtual-EFB',
  [string]$OutDir = ''
)

$ErrorActionPreference = 'Stop'
$proj = Split-Path -Parent $PSScriptRoot
if ([string]::IsNullOrWhiteSpace($OutDir)) {
  $OutDir = Join-Path $proj 'dist'
} elseif (-not [IO.Path]::IsPathRooted($OutDir)) {
  $OutDir = Join-Path $proj $OutDir
}

New-Item -ItemType Directory -Force $OutDir | Out-Null
$zipPath = Join-Path $OutDir ($FolderName + '.zip')
if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$include = @(
  'Start-EFB.bat',
  'EFB.apk',
  'index.html',
  'manifest.webmanifest',
  'README.md',
  'LICENSE',
  'css',
  'js',
  'icons',
  'apps',
  'vendor',
  'checklists\README.txt',
  'data\runway-corrections.json',
  'tools\server.ps1'
)

$projRoot = (Resolve-Path $proj).Path.TrimEnd('\') + '\'
$zip = [System.IO.Compression.ZipFile]::Open($zipPath, 'Create')
$count = 0

try {
  foreach ($item in $include) {
    $src = Join-Path $proj $item
    if (-not (Test-Path $src)) { continue }
    if ((Get-Item $src).PSIsContainer) {
      Get-ChildItem $src -Recurse -File | ForEach-Object {
        $rel = $_.FullName.Substring($projRoot.Length).Replace('\', '/')
        if ($rel -ieq 'data/state.json' -or $rel -ieq 'data/.checklists-migrated') { return }
        $entry = $zip.CreateEntry("$FolderName/$rel", [System.IO.Compression.CompressionLevel]::Optimal)
        $bytes = [IO.File]::ReadAllBytes($_.FullName)
        $s = $entry.Open(); $s.Write($bytes, 0, $bytes.Length); $s.Dispose()
        $count++
      }
    } else {
      $rel = (Resolve-Path $src).Path.Substring($projRoot.Length).Replace('\', '/')
      if ($rel -ieq 'data/state.json' -or $rel -ieq 'data/.checklists-migrated') { continue }
      $entry = $zip.CreateEntry("$FolderName/$rel", [System.IO.Compression.CompressionLevel]::Optimal)
      $bytes = [IO.File]::ReadAllBytes($src)
      $s = $entry.Open(); $s.Write($bytes, 0, $bytes.Length); $s.Dispose()
      $count++
    }
  }
  $idxEntry = $zip.CreateEntry("$FolderName/checklists/index.json", [System.IO.Compression.CompressionLevel]::Optimal)
  $idxBytes = (New-Object Text.UTF8Encoding($false)).GetBytes("[]`r`n")
  $idxStream = $idxEntry.Open(); $idxStream.Write($idxBytes, 0, $idxBytes.Length); $idxStream.Dispose()
  $count++
} finally {
  $zip.Dispose()
}

$info = Get-Item $zipPath
Write-Host "Built version-free release zip ($count files): $zipPath ($([math]::Round($info.Length / 1KB, 1)) KB) -> root folder '$FolderName/'"
