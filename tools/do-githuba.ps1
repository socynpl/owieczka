# Odswieza podfolder GitHub: kopiuje do niego z folderu glownego tylko to, co ma byc publikowane.
# Nie trafiaja tam: wewnetrzne pliki .md i prompty (poza README.md), folder czesci, kopie zapasowe,
# pamiec i dusze zwierzakow, zwierzaki eSheep innych autorow, pliki robocze instalatora.
# Uzycie (z folderu glownego):  powershell -ExecutionPolicy Bypass -File tools\do-githuba.ps1
# Skrypt niczego nie wysyla: commit i push robi sie osobno, w podfolderze GitHub.
param([string]$src = (Split-Path -Parent $PSScriptRoot), [string]$dst = '')
if (-not $dst) { $dst = Join-Path $src 'GitHub' }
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
foreach ($d in 'brzmienia', 'dzwieki', 'grafika', 'grafika-wzory', 'muzyka', 'tools') {
    if (Test-Path -LiteralPath (Join-Path $src $d)) { robocopy (Join-Path $src $d) (Join-Path $dst $d) /MIR /NFL /NDL /NJH /NJS /NP | Out-Null }
    elseif (Test-Path -LiteralPath (Join-Path $dst $d)) { Remove-Item -LiteralPath (Join-Path $dst $d) -Recurse -Force }     # folder usuniety z projektu
}
# zwierzaki: tylko wlasne (bez pets\esheep)
robocopy (Join-Path $src 'pets') (Join-Path $dst 'pets') *.xml /NFL /NDL /NJH /NJS /NP | Out-Null
if (Test-Path -LiteralPath (Join-Path $src 'pets\warianty')) { robocopy (Join-Path $src 'pets\warianty') (Join-Path $dst 'pets\warianty') *.xml /MIR /NFL /NDL /NJH /NJS /NP | Out-Null }
# instalator: zrodla, bez plikow roboczych i gotowego instalatora
robocopy (Join-Path $src 'installer') (Join-Path $dst 'installer') Setup.cs baner.png build-installer.ps1 owieczka.ico /NFL /NDL /NJH /NJS /NP | Out-Null
$n = (Get-ChildItem -LiteralPath $dst -Recurse -File -Force | Where-Object { $_.FullName -notlike '*\.git\*' }).Count
Write-Output "GitHub: $n plikow w $dst"
exit 0
