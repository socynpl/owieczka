// Gra (albo film) na pelnym ekranie: zwierzaki, przedmioty i ozdoby chowaja sie na tym monitorze, a dzwieki cichna.
// Po wyjsciu z pelnego ekranu wszystko wraca. Opcja w Ustawienia > Zachowanie (zapis "set pelny").
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    static class PelnyEkran
    {
        public static bool On = true;
        public static bool Active { get; private set; }
        public static int TestUntil;                  // --pelny-test: udaje pelny ekran do tej chwili
        static Timer timer;
        static readonly HashSet<IntPtr> hidden = new HashSet<IntPtr>();
        static uint savedVolume; static bool muted;
        static Rectangle screen;

        [DllImport("user32.dll")] static extern bool ShowWindow(IntPtr h, int cmd);
        [DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("winmm.dll")] static extern int waveOutGetVolume(IntPtr h, out uint v);
        [DllImport("winmm.dll")] static extern int waveOutSetVolume(IntPtr h, uint v);

        public static void Start()
        {
            if (timer != null) return;
            timer = new Timer { Interval = 500 };
            timer.Tick += (s, e) => Tick();
            timer.Start();
        }

        public static void Set(bool on) { On = on; if (!on && Active) Leave(); }

        // okienka, ktore same sie pokazuja ("if (!Visible) Show()"), pytaja tu przed pokazaniem: przy pelnym ekranie na tym monitorze
        // nie wolno im wrocic (ShowWindow(SW_HIDE) z HideAll ustawia im Visible = false, wiec bez tego pokazywalyby sie co klatke)
        public static bool Ukrywa(Rectangle r) { return Active && screen.IntersectsWith(r); }

        static bool FullNow(out Rectangle scr)
        {
            scr = Rectangle.Empty;
            if (Environment.TickCount - TestUntil < 0) { scr = Screen.PrimaryScreen.Bounds; return true; }
            if (!Life.IsFullNow()) return false;
            IntPtr fg = GetForegroundWindow(); uint pid;
            GetWindowThreadProcessId(fg, out pid);
            if (pid == (uint)System.Diagnostics.Process.GetCurrentProcess().Id) return false;     // nasze wlasne okno to nie gra
            scr = Screen.FromHandle(fg).Bounds;
            return true;
        }

        static void Tick()
        {
            Rectangle scr = Rectangle.Empty;
            bool full = On && FullNow(out scr);
            if (full && (!Active || scr != screen)) Enter(scr);
            else if (!full && Active) Leave();
            if (Active) HideAll();               // nowe okienka (jablko, dymek, przedmiot) tez znikaja od razu
        }

        static void Enter(Rectangle scr)
        {
            if (Active) Leave();
            Active = true; screen = scr;
            if (!SheepApp.Hidden && waveOutGetVolume(IntPtr.Zero, out savedVolume) == 0) { waveOutSetVolume(IntPtr.Zero, 0); muted = true; }
            HideAll();
            Social.Log("pelny ekran: chowam " + hidden.Count + " okienek i wyciszam");
        }

        static void HideAll()
        {
            foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
            {
                if (f.IsDisposed || !f.IsHandleCreated || !(f is AlphaForm || f.TopMost)) continue;
                var h = f.Handle;
                if (!IsWindowVisible(h) || !screen.IntersectsWith(f.Bounds)) continue;
                ShowWindow(h, 0);                // SW_HIDE (bez zmiany stanu w programie - zwierzaki zyja dalej)
                hidden.Add(h);
            }
        }

        static void Leave()
        {
            Active = false;
            int n = 0;
            var alive = new HashSet<IntPtr>(Application.OpenForms.Cast<Form>().Where(f => !f.IsDisposed && f.IsHandleCreated).Select(f => f.Handle));
            foreach (var h in hidden) if (alive.Contains(h)) { ShowWindow(h, 4); n++; }      // SW_SHOWNOACTIVATE: nie zabiera fokusu
            hidden.Clear();
            if (muted) { waveOutSetVolume(IntPtr.Zero, savedVolume); muted = false; }
            Social.Log("pelny ekran: koniec, wraca " + n + " okienek");
        }
    }
}
