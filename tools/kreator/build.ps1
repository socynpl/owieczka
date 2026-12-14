param($out = 'Kreator.exe')
# Buduje Kreator animacji (csc 4.0 z .NET Framework, C# 5). Uruchom: powershell -NoProfile -ExecutionPolicy Bypass -File tools\kreator\build.ps1
$fw = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319'
Push-Location $PSScriptRoot
& "$fw\csc.exe" /nologo /target:winexe /codepage:65001 /optimize+ /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Core.dll /r:System.Web.Extensions.dll /out:$out Kreator.cs Model.cs Przenies.cs 2>&1 | Select-Object -First 30
Pop-Location
