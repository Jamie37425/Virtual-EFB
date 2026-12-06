# Builds EFB.apk (no Android Studio / Gradle needed).  Usage:  powershell -ExecutionPolicy Bypass -File android\build.ps1
$ErrorActionPreference = 'Stop'
$here = $PSScriptRoot
$proj = Split-Path -Parent $here

$sdk = @($env:ANDROID_HOME, $env:ANDROID_SDK_ROOT, "$env:LOCALAPPDATA\Android\Sdk") |
  Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $sdk) { throw "Android SDK not found. Set ANDROID_HOME or install to %LOCALAPPDATA%\Android\Sdk" }

$bt = Join-Path $sdk 'build-tools\34.0.0'
if (-not (Test-Path $bt)) {
  $bt = (Get-ChildItem (Join-Path $sdk 'build-tools') -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
}
if (-not $bt -or -not (Test-Path (Join-Path $bt 'aapt2.exe'))) { throw "Android build-tools not found under $sdk\build-tools" }

$jar = Join-Path $sdk 'platforms\android-34\android.jar'
if (-not (Test-Path $jar)) {
  $plat = Get-ChildItem (Join-Path $sdk 'platforms') -Directory | Sort-Object Name -Descending | Select-Object -First 1
  if ($plat) { $jar = Join-Path $plat.FullName 'android.jar' }
}
if (-not $jar -or -not (Test-Path $jar)) { throw "android.jar not found under $sdk\platforms" }

$jdk = $env:JAVA_HOME
if (-not $jdk -or -not (Test-Path (Join-Path $jdk 'bin\javac.exe'))) {
  if (Test-Path 'C:\Program Files\Eclipse Adoptium') {
    $jdk = (Get-ChildItem 'C:\Program Files\Eclipse Adoptium' -Directory | Sort-Object Name -Descending | Select-Object -First 1).FullName
  }
}
if (-not $jdk -or -not (Test-Path (Join-Path $jdk 'bin\javac.exe'))) { throw "JDK not found. Set JAVA_HOME or install JDK 17+." }
$env:JAVA_HOME = $jdk
$javac = "$jdk\bin\javac.exe"; $keytool = "$jdk\bin\keytool.exe"

Write-Host "Using SDK: $sdk"
Write-Host "Using Build-Tools: $bt"
Write-Host "Using JDK: $jdk"

$out = Join-Path $here 'build'
if (Test-Path $out) { Remove-Item $out -Recurse -Force }
New-Item -ItemType Directory -Force "$out\assets", "$out\classes", "$out\res\mipmap-xxhdpi" | Out-Null

# 1. Bundle the EFB web files into the app (excluding personal checklists/*.pdf)
foreach ($item in 'index.html', 'manifest.webmanifest', 'css', 'js', 'icons', 'apps', 'vendor') {
  $src = Join-Path $proj $item
  if (Test-Path $src) { Copy-Item $src "$out\assets\$item" -Recurse -Force }
}
New-Item -ItemType Directory -Force "$out\assets\checklists" | Out-Null
if (Test-Path (Join-Path $proj 'checklists\README.txt')) {
  Copy-Item (Join-Path $proj 'checklists\README.txt') "$out\assets\checklists\README.txt" -Force
}
[IO.File]::WriteAllText("$out\assets\checklists\index.json", "[]`r`n", (New-Object Text.UTF8Encoding($false)))
Copy-Item (Join-Path $proj 'icons\icon-192.png') "$out\res\mipmap-xxhdpi\ic_launcher.png"

# 2. Resources + manifest -> base.apk
& "$bt\aapt2.exe" compile --dir "$out\res" -o "$out\res.zip"
if ($LASTEXITCODE -ne 0) { throw "aapt2 compile failed" }
& "$bt\aapt2.exe" link -o "$out\base.apk" -I $jar --manifest "$here\AndroidManifest.xml" `
  --min-sdk-version 24 --target-sdk-version 34 "$out\res.zip"
if ($LASTEXITCODE -ne 0) { throw "aapt2 link failed" }

# 3. Java -> classes -> classes.dex
$srcs = Get-ChildItem "$here\src" -Filter *.java -Recurse | ForEach-Object { $_.FullName }
& $javac --release 8 -nowarn -classpath $jar -d "$out\classes" $srcs
if ($LASTEXITCODE -ne 0) { throw "javac failed" }
$cls = Get-ChildItem "$out\classes" -Filter *.class -Recurse | ForEach-Object { $_.FullName }
& "$bt\d8.bat" --lib $jar --min-api 24 --output $out @cls
if ($LASTEXITCODE -ne 0) { throw "d8 failed" }

Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem
$zip = [System.IO.Compression.ZipFile]::Open("$out\base.apk", 'Update')
function Add-ZipFile($zip, $file, $name) {
  $e = $zip.CreateEntry($name, [System.IO.Compression.CompressionLevel]::Optimal)
  $s = $e.Open(); $b = [IO.File]::ReadAllBytes($file); $s.Write($b, 0, $b.Length); $s.Dispose()
}
Add-ZipFile $zip "$out\classes.dex" 'classes.dex'
$assetRoot = (Resolve-Path "$out\assets").Path
Get-ChildItem $assetRoot -Recurse -File | ForEach-Object {
  Add-ZipFile $zip $_.FullName ('assets/' + $_.FullName.Substring($assetRoot.Length + 1).Replace('\', '/'))
}
$zip.Dispose()

# 4. Align + sign
$ks = Join-Path $here 'efb.keystore'
if (-not (Test-Path $ks)) {
  & $keytool -genkeypair -keystore $ks -storepass efbefb123 -keypass efbefb123 -alias efb -keyalg RSA -keysize 2048 -validity 36500 -dname 'CN=Virtual EFB' | Out-Null
}
$apkOut = Join-Path $proj 'EFB.apk'
& "$bt\zipalign.exe" -f -p 4 "$out\base.apk" "$out\aligned.apk"
if ($LASTEXITCODE -ne 0) { throw "zipalign failed" }
& "$bt\apksigner.bat" sign --v4-signing-enabled false --ks $ks --ks-pass pass:efbefb123 --key-pass pass:efbefb123 --out $apkOut "$out\aligned.apk"
if ($LASTEXITCODE -ne 0) { throw "apksigner failed" }
Write-Host "Built: $apkOut  ($([math]::Round((Get-Item $apkOut).Length/1MB,1)) MB)"
