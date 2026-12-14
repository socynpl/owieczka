# Builds Owieczka.exe (with an icon) and installer\OwieczkaSetup.exe with all program files embedded.
# Run from the main project folder:  powershell -File installer\build-installer.ps1
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
Set-Location $root
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
$src = 'Owieczka.cs XmlPet.cs Social.cs Surfaces.cs Life.cs LifeMore.cs Fun.cs Neon.cs Perf.cs AppIcon.cs Katalog.cs Lights.cs LightsController.cs LightStyles.cs XmasMusic.cs PetLook.cs PetsController.cs Snow.cs Fireworks.cs Rakietki.cs Lab.cs Pogoda.cs Behaviors.cs Snowballs.cs Affection.cs Theme.cs MusicList.cs SoundFont.cs Needs.cs Props.cs Skarby.cs Mind.cs Memory.cs Beliefs.cs Goals.cs Dreams.cs Speech.cs SpeechDataA.cs SpeechDataB.cs SpeechDataC.cs SpeechDataD.cs SpeechDataE.cs SpeechDataF.cs SpeechDataG.cs SpeechDataH.cs Watch.cs SpeechBubble.cs SoulWindow.cs' -split ' '
$refs = '/r:System.Windows.Forms.dll','/r:System.Drawing.dll','/r:System.Xml.dll','/r:System.Core.dll','/r:UIAutomationClient.dll','/r:UIAutomationTypes.dll','/r:WindowsBase.dll'
$out = Join-Path $PSScriptRoot 'out'
New-Item -ItemType Directory -Force $out | Out-Null

# 1. program without an icon -> it writes its own icon -> program with the icon
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /nowarn:414,649 "/lib:$fw\WPF" $refs "/out:$out\Owieczka.exe" $src
if ($LASTEXITCODE) { throw 'program compilation failed' }
$ico = Join-Path $PSScriptRoot 'owieczka.ico'
# ikona: glowka rysunkowej Beli (installer\owieczka.ico); program bierze ja tez do zasobnika
if (-not (Test-Path $ico)) { throw 'brak installer\owieczka.ico' }
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /nowarn:414,649 "/lib:$fw\WPF" $refs "/win32icon:$ico" "/resource:$ico,owieczka.ico" "/resource:grafika\ptaszek-klatki.png,ptaszek-klatki.png" "/resource:grafika\pilka-klatki.png,pilka-klatki.png" "/resource:grafika\ikony-emocji.png,ikony-emocji.png" "/resource:grafika\czapki.png,czapki.png" "/resource:grafika\pogoda.png,pogoda.png" "/out:$out\Owieczka.exe" $src
if ($LASTEXITCODE) { throw 'program compilation failed' }

# 2. files to embed: the program, own pets, music
$files = @(@{ Path = "$out\Owieczka.exe"; Rel = 'Owieczka.exe' })
foreach ($f in Get-ChildItem pets -File -Filter *.xml) { $files += @{ Path = $f.FullName; Rel = "pets/$($f.Name)" } }
foreach ($f in Get-ChildItem pets/warianty -File -Filter *.xml) { $files += @{ Path = $f.FullName; Rel = "pets/warianty/$($f.Name)" } }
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
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll "/win32icon:$ico" "/out:$PSScriptRoot\OwieczkaSetup.exe" $res "$PSScriptRoot\Setup.cs"
if ($LASTEXITCODE) { throw 'installer compilation failed' }
Remove-Item $stage -Recurse -Force
"Gotowe: $PSScriptRoot\OwieczkaSetup.exe ($([math]::Round((Get-Item "$PSScriptRoot\OwieczkaSetup.exe").Length/1KB)) KB, plików: $($files.Count))"
