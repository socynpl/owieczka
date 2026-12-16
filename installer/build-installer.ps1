# Builds Owieczka.exe (with an icon) and installer\OwieczkaSetup.exe with all program files embedded.
# Run from the main project folder:  powershell -File installer\build-installer.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null

# 1. Same source list and embedded graphics as the developer build.
$ico = Join-Path $PSScriptRoot 'owieczka.ico'
& "$root\tools\build.ps1" -out "$out\Owieczka.exe"

# 2. files to embed: the program, own pets, music
$files = @(@{ Path = "$out\Owieczka.exe"; Rel = 'Owieczka.exe' })
foreach ($f in Get-ChildItem pets -File -Filter *.xml) { $files += @{ Path = $f.FullName; Rel = "pets/$($f.Name)" } }
foreach ($f in Get-ChildItem pets/warianty -File -Filter *.xml) { $files += @{ Path = $f.FullName; Rel = "pets/warianty/$($f.Name)" } }
if (Test-Path pets/pyszczki.txt) { $files += @{ Path = (Resolve-Path pets/pyszczki.txt).Path; Rel = "pets/pyszczki.txt" } }   # reczne miejsca niesienia rzeczy
# muzyka i dzwieki razem z podfolderami (np. muzyka\Koledy); bez folderu "nieuzywane"
foreach ($d in 'muzyka', 'dzwieki') {
    if (-not (Test-Path $d)) { continue }
    $root = (Resolve-Path $d).Path
    foreach ($f in Get-ChildItem $d -File -Recurse) {
        $rel = $f.FullName.Substring($root.Length + 1).Replace('\', '/')
        if ($rel -like 'nieuzywane/*') { continue }
        $files += @{ Path = $f.FullName; Rel = "$d/$rel" }
    }
}
if (Test-Path brzmienia) { foreach ($f in Get-ChildItem brzmienia -File) { $files += @{ Path = $f.FullName; Rel = "brzmienia/$($f.Name)" } } }
# file names may contain commas (csc /resource syntax), so: numbered copies + a manifest with real names
$stage = Join-Path $PSScriptRoot 'stage'
Remove-Item $stage -Recurse -Force -ErrorAction SilentlyContinue; New-Item -ItemType Directory $stage | Out-Null
$res = @(); $manifest = @(); $i = 0
foreach ($f in $files) { $i++; $n = "f$i"; Copy-Item -LiteralPath $f.Path (Join-Path $stage $n); $res += "/resource:$stage\$n,$n"; $manifest += "$n`t$($f.Rel)" }
[IO.File]::WriteAllLines((Join-Path $stage 'manifest.txt'), $manifest, (New-Object Text.UTF8Encoding $false))
$res += "/resource:$stage\manifest.txt,manifest.txt"
$res += "/resource:$PSScriptRoot\baner.png,baner.png"

# 3. installer
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "/win32icon:$ico" "/out:$PSScriptRoot\OwieczkaSetup.exe" $res "$PSScriptRoot\Setup.cs" "$PSScriptRoot\..\Wersja.cs"
if ($LASTEXITCODE) { throw 'installer compilation failed' }
Remove-Item $stage -Recurse -Force
"Gotowe: $PSScriptRoot\OwieczkaSetup.exe ($([math]::Round((Get-Item "$PSScriptRoot\OwieczkaSetup.exe").Length/1KB)) KB, plików: $($files.Count))"
