# Odswieza podfolder GitHub: kopiuje do niego z folderu glownego tylko to, co ma byc publikowane.
# Nie trafiaja tam: wewnetrzne pliki .md i prompty (poza README.md), folder czesci, kopie zapasowe,
# pamiec i dusze zwierzakow, zwierzaki eSheep innych autorow, pliki robocze instalatora.
# Uzycie (z folderu glownego):  powershell -ExecutionPolicy Bypass -File tools\do-githuba.ps1
# Skrypt niczego nie wysyla: commit i push robi sie osobno, w podfolderze GitHub.
param([string]$src = (Split-Path -Parent $PSScriptRoot), [string]$dst = '')
if (-not $dst) { $dst = Join-Path $src 'GitHub' }
# zabezpieczenie: zrodlo musi byc folderem projektu, cel - repozytorium git (inaczej /MIR moglby skasowac zle foldery)
if (-not (Test-Path -LiteralPath (Join-Path $src 'Owieczka.cs'))) { throw "To nie jest folder projektu Owieczki: $src" }
if (-not (Test-Path -LiteralPath (Join-Path $dst '.git'))) { throw "Folder docelowy nie jest repozytorium git: $dst" }
# nigdy nie publikujemy: profilu, kopii, dziennikow, sum, plikow tymczasowych, profili testowych i wewnetrznych instrukcji
$xf = @('owieczka-*.txt*', '*.bak', '*.original', '*.pending', '*.sha256', '*.tmp', 'INSTRUKCJA-DLA-AI.md', '*.pyc', '*-dane.js', 'handlarz.html')
$xd = @('profil-test', 'profil-narzedzi', '__pycache__', 'kopie-zapasowe', 'archiwum', 'gify')
function Mirror($a, $b, [string[]]$extra) {
    robocopy $a $b @extra /XF @xf /XD @xd /NFL /NDL /NJH /NJS /NP | Out-Null
    if ($LASTEXITCODE -ge 8) { throw "Kopiowanie nie powiodlo sie ($a -> $b), kod robocopy $LASTEXITCODE" }
}
New-Item -ItemType Directory -Force $dst | Out-Null
# pliki z folderu glownego
foreach ($pat in '*.cs', 'README.md', '.gitignore', 'Owieczka.exe', '*.png') {
    Get-ChildItem -LiteralPath $src -File -Filter $pat -Force | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $dst -Force }
}
# pliki .cs i .png usuniete z projektu (np. przeniesione do archiwum) znikaja tez z kopii
foreach ($pat in '*.cs', '*.png') {
    Get-ChildItem -LiteralPath $dst -File -Filter $pat | Where-Object { -not (Test-Path -LiteralPath (Join-Path $src $_.Name)) } | Remove-Item -Force
}
# cale foldery (lustrzana kopia w obrebie danego podfolderu)
foreach ($d in 'brzmienia', 'dzwieki', 'grafika', 'grafika-wzory', 'muzyka', 'tools', 'narzedzia') {
    if (Test-Path -LiteralPath (Join-Path $src $d)) { Mirror (Join-Path $src $d) (Join-Path $dst $d) @('/MIR') }
    elseif (Test-Path -LiteralPath (Join-Path $dst $d)) { Remove-Item -LiteralPath (Join-Path $dst $d) -Recurse -Force }     # folder usuniety z projektu
}
# zwierzaki: tylko wlasne (bez pets\esheep)
Mirror (Join-Path $src 'pets') (Join-Path $dst 'pets') @('*.xml', 'pyszczki.txt')
if (Test-Path -LiteralPath (Join-Path $src 'pets\warianty')) { Mirror (Join-Path $src 'pets\warianty') (Join-Path $dst 'pets\warianty') @('*.xml', '/MIR') }
# instalator: zrodla, bez plikow roboczych i gotowego instalatora
Mirror (Join-Path $src 'installer') (Join-Path $dst 'installer') @('Setup.cs', 'baner.png', 'build-installer.ps1', 'owieczka.ico')
$n = (Get-ChildItem -LiteralPath $dst -Recurse -File -Force | Where-Object { $_.FullName -notlike '*\.git\*' }).Count
Write-Output "GitHub: $n plikow w $dst"
exit 0
