# Uruchamia Owieczke (kopie testowa) niewidocznie dla uzytkownika: na osobnym pulpicie Windows,
# ktorego nie widac na ekranie (bez okien zwierzakow i bez ikonki w zasobniku), z przelacznikiem --ukryty (bez dzwieku).
# Uzycie:
#   powershell -NoProfile -ExecutionPolicy Bypass -File tools/ukryty.ps1 -Exe C:\Owieczka\Owieczka-new.exe -Argumenty '--katalog C:\x\kat' [-Wait 60]
# Szybki test jednej mechaniki (kilkanascie sekund): -Argumenty "--ukryty --log --scena lozko --koniec 18"
#   sceny: lozko, woda, miska, dotyk, zaloty, rodzina (ta z --koniec 30); opis w Sceny.cs
# Wypisuje PID. Z -Wait N czeka najwyzej N sekund na zakonczenie, a potem zamyka ten jeden proces (po PID).
param(
    [Parameter(Mandatory = $true)][string]$Exe,
    [string]$Argumenty = '',
    [int]$Wait = 0
)
$ErrorActionPreference = 'Stop'
Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
public static class UkrytyPulpit
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SI { public int cb; public string r; public string desk; public string title; public int x, y, w, h, cx, cy, fill, flags; public short show, r2; public IntPtr r3, i, o, e; }
    [StructLayout(LayoutKind.Sequential)]
    struct PI { public IntPtr hp, ht; public int pid, tid; }
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr CreateDesktop(string name, IntPtr dev, IntPtr mode, int flags, uint access, IntPtr sa);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool CreateProcess(string app, string cmd, IntPtr pa, IntPtr ta, bool inherit, int flags, IntPtr env, string dir, ref SI si, out PI pi);
    [DllImport("kernel32.dll")] static extern bool CloseHandle(IntPtr h);
    public static int Start(string exe, string args, string dir)
    {
        const string name = "Owieczka-test";
        if (CreateDesktop(name, IntPtr.Zero, IntPtr.Zero, 0, 0x10000000, IntPtr.Zero) == IntPtr.Zero)
            throw new Exception("CreateDesktop: " + Marshal.GetLastWin32Error());
        var si = new SI(); si.cb = Marshal.SizeOf(typeof(SI)); si.desk = "WinSta0\\" + name;
        PI pi;
        if (!CreateProcess(exe, "\"" + exe + "\" " + args, IntPtr.Zero, IntPtr.Zero, false, 0, IntPtr.Zero, dir, ref si, out pi))
            throw new Exception("CreateProcess: " + Marshal.GetLastWin32Error());
        CloseHandle(pi.ht); CloseHandle(pi.hp);
        return pi.pid;
    }
}
'@
$exePath = (Resolve-Path $Exe).Path
$name = [IO.Path]::GetFileNameWithoutExtension($exePath)
if ($name -ieq 'Owieczka') { throw 'Ukryty start tylko dla kopii testowych (np. Owieczka-new.exe), nie dla Owieczka.exe uzytkownika.' }
$procId = [UkrytyPulpit]::Start($exePath, ("--ukryty " + $Argumenty).Trim(), (Split-Path $exePath))
$procId
if ($Wait -gt 0) {
    $p = Get-Process -Id $procId -ErrorAction SilentlyContinue
    if ($p -and -not $p.WaitForExit($Wait * 1000)) { Stop-Process -Id $procId -Force }
}
