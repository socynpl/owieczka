// Owieczka - mala owieczka, ktora mieszka na pulpicie.
// Kompilacja (wbudowany kompilator .NET Framework w Windows):
//   C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe /target:winexe /codepage:65001
//       /r:System.Windows.Forms.dll /r:System.Drawing.dll /out:Owieczka.exe Owieczka.cs
// Kod celowo w C# 5, zeby kompilowal sie bez instalowania czegokolwiek.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Owieczka
{
    // ------------------------------------------------------------------ WinAPI
    static class Native
    {
        [StructLayout(LayoutKind.Sequential)]
        public struct RECT { public int Left, Top, Right, Bottom; }

        public delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);

        [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
        [DllImport("user32.dll")] public static extern bool EnumWindows(EnumProc cb, IntPtr lParam);
        [DllImport("user32.dll")] public static extern bool IsWindowVisible(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] public static extern bool IsWindow(IntPtr h);
        [DllImport("user32.dll")] public static extern int GetWindowTextLength(IntPtr h);
        [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int GetClassName(IntPtr h, StringBuilder sb, int max);
        [DllImport("user32.dll")] public static extern int GetWindowLong(IntPtr h, int index);
        [DllImport("user32.dll")] public static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out RECT r, int size);
        [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(IntPtr h, int attr, out int v, int size);
    }

    // ------------------------------------------------- okna, po ktorych chodzi
    class Win { public IntPtr H; public Rectangle R; }

    static class WinScan
    {
        static readonly uint myPid = (uint)Process.GetCurrentProcess().Id;
        [ThreadStatic] static List<Win> result;
        static readonly Native.EnumProc proc = Visit;

        // Zwraca widoczne okna aplikacji w kolejnosci Z (od najwyzszego).
        public static List<Win> Scan()
        {
            result = new List<Win>();
            Native.EnumWindows(proc, IntPtr.Zero);
            return result;
        }

        static bool Visit(IntPtr h, IntPtr l)
        {
            if (!Native.IsWindowVisible(h) || Native.IsIconic(h)) return true;
            uint pid; Native.GetWindowThreadProcessId(h, out pid);
            if (pid == myPid) return true;                       // inne owieczki
            int ex = Native.GetWindowLong(h, -20);               // GWL_EXSTYLE
            if ((ex & 0x80) != 0 || (ex & 0x20) != 0) return true; // TOOLWINDOW / TRANSPARENT
            if (Native.GetWindowTextLength(h) == 0) return true;
            int cloaked;
            if (Native.DwmGetWindowAttribute(h, 14, out cloaked, 4) == 0 && cloaked != 0) return true;
            var sb = new StringBuilder(64);
            Native.GetClassName(h, sb, 64);
            string c = sb.ToString();
            if (c == "Progman" || c == "WorkerW" || c == "Shell_TrayWnd" || c == "Shell_SecondaryTrayWnd") return true;
            Native.RECT r;
            if (Native.DwmGetWindowAttribute(h, 9, out r, Marshal.SizeOf(typeof(Native.RECT))) != 0)
                Native.GetWindowRect(h, out r);                  // 9 = EXTENDED_FRAME_BOUNDS
            if (r.Right - r.Left < 60 || r.Bottom - r.Top < 30) return true;
            result.Add(new Win { H = h, R = Rectangle.FromLTRB(r.Left, r.Top, r.Right, r.Bottom) });
            return true;
        }

        // Czy gorna krawedz okna i w punkcie x nie jest zaslonieta innym oknem?
        public static bool EdgeVisible(List<Win> list, int i, int x, int top)
        {
            if (top <= Screen.FromPoint(new Point(x, top)).Bounds.Top + 2) return false;
            for (int j = 0; j < i; j++)
                if (list[j].R.Contains(x, top + 2)) return false;
            return true;
        }
    }

    // ---------------------------------------------- aplikacja + ikona w zasobniku
    class SheepApp : ApplicationContext, IPetHost
    {
        public const int MaxSheep = 16, MaxPets = 40;
        readonly List<Form> flock = new List<Form>();
        readonly List<PetDef> defs = new List<PetDef>();
        readonly NotifyIcon tray;
        readonly int k;
        readonly double dpiFactor;
        int sizePercent = 100;
        readonly Social social;

        // --ukryty: uruchomienie testowe/narzedziowe - bez ikonki w zasobniku i bez dzwieku (patrz tools/ukryty.ps1)
        public static bool Hidden;

        public SheepApp(string[] args)
        {
            float dpi;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX;
            k = Math.Max(2, (int)Math.Round(3 * dpi / 96f));
            dpiFactor = dpi / 96.0;

            var menu = new ContextMenuStrip();
            menu.Opening += (s, e) => FillTrayMenu(menu);
            FillTrayMenu(menu);

            tray = new NotifyIcon
            {
                Icon = AppIcon.Make(),
                Text = "Owieczka i przyjaciele (dwuklik = sterownik zwierzaków)",
                ContextMenuStrip = menu,
                Visible = !Hidden
            };
            tray.DoubleClick += (s, e) => ShowPetsController(true);
            World.Pets = LivePets;
            EmoteBubble.K = Math.Max(2, k - 1);
            LedgeMap.Start();
            social = new Social(LivePets);
            social.Life.ScaleK = Math.Max(2, k - 1);
            Life.Host = this;
            if (Life.SavePath == null) Life.SavePath = Life.ProfilePath(Application.StartupPath, args);
            Neon.Init(k);
            social.Life.Load();
            if (Life.IsDiagnostic(args)) Life.WatchApps = false;
            if (Array.IndexOf(args, "--dusza-bol") >= 0)
            {
                // test: po 35 s pierwszy zwierzak "obrywa" (bol), drugi zaczyna cierpiec
                var bt = new System.Windows.Forms.Timer { Interval = 35000 };
                bt.Tick += (s, e) =>
                {
                    bt.Stop();
                    var lp = new List<IPet>(LivePets());
                    if (lp.Count > 0) Social.Log("rzut: " + social.Life.Of(lp[0]).Name + " (predkosc 20)");
                    if (lp.Count > 1) social.Life.TestSuffer(lp[1]);
                };
                bt.Start();
            }
            if (Array.IndexOf(args, "--dusza-okno") >= 0)
            {
                // test: po 50 s otwiera karte "Dusza" pierwszego zwierzaka i zapisuje jej tresc do dziennika
                var st = new System.Windows.Forms.Timer { Interval = 50000 };
                st.Tick += (s, e) =>
                {
                    st.Stop();
                    var lp = new List<IPet>(LivePets());
                    if (lp.Count == 0) return;
                    SoulWindow.Open(social.Life, lp[0]);
                    for (int i = 0; i < 6; i++) Social.Log("dusza: KARTA " + i + "\r\n" + social.Life.SoulText(lp[0], i, i == 2));
                    social.Life.AskPet(lp[0], "pamietasz");
                };
                st.Start();
            }
            Lights.Init(k);
            if (Lights.MusicOnStart) XmasMusic.Set(true);
            int ist = Array.IndexOf(args, "--platki");      // test: styl platkow 0..5
            if (ist >= 0 && ist + 1 < args.Length) { int st; if (int.TryParse(args[ist + 1], out st)) SnowOverlay.Style = st; }
            int isn = Array.IndexOf(args, "--snieg");
            if (isn >= 0 && isn + 1 < args.Length) { int sl; if (int.TryParse(args[isn + 1], out sl)) SnowOverlay.Level = sl; }
            if (SnowOverlay.Level > 0) SnowOverlay.Set(SnowOverlay.Level);
            Life.TrayNote += s => { try { tray.ShowBalloonTip(4000, "Owieczka", s, ToolTipIcon.None); } catch (Exception) { } };
            PelnyEkran.Start();
            if (Array.IndexOf(args, "--pelny-test") >= 0)
            {
                var pt = new Timer { Interval = 20000 };
                pt.Tick += (s3, e3) => { pt.Stop(); PelnyEkran.TestUntil = Environment.TickCount + 10000; Social.Log("PELNY-TEST start, wlaczone " + PelnyEkran.On); };
                pt.Start();
            }
            Aktualizacje.Start(this, Hidden || Life.IsDiagnostic(args) || Array.IndexOf(args, "--cicho") >= 0);   // testy nie lacza sie z siecia
            if (Array.IndexOf(args, "--aktualizacje-test") >= 0) Aktualizacje.Test();
            if (Array.IndexOf(args, "--animacje-log") >= 0) XmlPet.AnimLog = true;
            if (Array.IndexOf(args, "--menu-zrzut") >= 0)            // diagnostyka: drzewo obu menu do dziennika
            {
                var mz = new Timer { Interval = 6000 };
                mz.Tick += (s2, e2) =>
                {
                    mz.Stop();
                    Action<ToolStripItemCollection, string> dump = null;
                    dump = (items, ind) =>
                    {
                        foreach (ToolStripItem it in items)
                        {
                            if (it is ToolStripSeparator) { Social.Log("menu: " + ind + "---"); continue; }
                            var mi = it as ToolStripMenuItem;
                            Social.Log("menu: " + ind + it.Text + (mi != null && mi.Checked ? " [x]" : "") + (it.Enabled ? "" : " (nieaktywne)"));
                            if (mi != null) dump(mi.DropDownItems, ind + "  ");
                        }
                    };
                    Social.Log("menu: === ZASOBNIK ===");
                    dump(MenuForLab().Items, "");
                    var xp0 = LivePets().OfType<XmlPet>().FirstOrDefault();
                    if (xp0 != null) { Social.Log("menu: === ZWIERZAK ==="); dump(BuildPetMenu(xp0).Items, ""); }
                };
                mz.Start();
            }
            Microsoft.Win32.SystemEvents.SessionEnding += (s, e) => { try { social.Life.Save(LivePets()); } catch (Exception) { } };   // wylogowanie / wylaczanie Windows: zapis przed koncem
            if (Array.IndexOf(args, "--fajerwerki") >= 0) Fireworks.Show(10, 6);
            if (Array.IndexOf(args, "--rakietka") >= 0) Life.RocketTestMs = 20000;          // test: zwierzak odpala rakietke co 20 s
            if (Array.IndexOf(args, "--laser") >= 0) Life.SetLaser(true);
            if (Array.IndexOf(args, "--mecz") >= 0) StartFootball();
            if (Array.IndexOf(args, "--deszcz") >= 0) AppleRain();
            if (Array.IndexOf(args, "--sniezki") >= 0) SnowFight();
            {
                int si = Array.IndexOf(args, "--styl"), st;
                if (si >= 0 && si + 1 < args.Length && int.TryParse(args[si + 1], out st)) Theme.Set(st);      // test wygladu okien
            }
            {
                int bi = Array.IndexOf(args, "--brzmienie"), bm;
                if (bi >= 0 && bi + 1 < args.Length && int.TryParse(args[bi + 1], out bm) && bm >= 0 && bm <= 3) XmasMusic.Sound = bm;     // test brzmien muzyki
            }
            if (Array.IndexOf(args, "--animacje") >= 0)
            {
                // test nowych klatek: co 2,5 s kazdy zwierzak gra kolejna nowa animacje
                var names = new[] { "ask", "talk", "think", "nod", "headshake", "sad", "proud", "huff", "whisper", "listen", "gaze", "write", "hug", "kiss", "pee", "poop", "throw", "hit", "shy", "shake", "stink", "bury", "kick", "dance", "lie", "sit_front", "sit" };
                int iAn = Array.IndexOf(args, "--animacje");
                if (iAn + 1 < args.Length && !args[iAn + 1].StartsWith("--")) names = args[iAn + 1].Split(',');     // np. --animacje lie,sit
                int every = names.Length <= 4 ? 7000 : 2500;
                int ai = 0;
                var at = new Timer { Interval = every };
                at.Tick += (s, e) =>
                {
                    if (ai >= names.Length) { at.Stop(); Social.Log("test animacji: koniec"); return; }
                    string n = names[ai++];
                    var res = new List<string>();
                    foreach (var pet in LivePets()) res.Add(KindOf(pet) + "=" + (pet.Play(n) ? "ok" : "-"));
                    Social.Log("test animacji: " + n + ": " + string.Join(", ", res));
                };
                at.Start();
            }
            if (Array.IndexOf(args, "--lista-test") >= 0)
            {
                // test listy i przewijania: lista -> utwor 17 -> po 3 s skok na 1/3 -> po 3 s na 3/4
                MusicList.Toggle(() => social.Life.Save(LivePets()));
                int step = 0;
                var lt = new Timer { Interval = 3000 };
                lt.Tick += (s, e) =>
                {
                    step++;
                    if (step == 1) MusicList.TestPick(16);
                    else if (step == 2 || step == 3)
                    {
                        int to = (int)(XmasMusic.LengthMs * (step == 2 ? 0.33 : 0.75));
                        Social.Log("test listy: skok do " + XmasMusic.Fmt(to) + " w " + XmasMusic.Title);
                        XmasMusic.Seek(to);
                    }
                    else Social.Log("test listy: gra " + XmasMusic.Title + " pozycja " + XmasMusic.Fmt(XmasMusic.PositionMs) + " / " + XmasMusic.Fmt(XmasMusic.LengthMs));
                    if (step >= 6) lt.Stop();
                };
                lt.Start();
            }
            if (Array.IndexOf(args, "--dusza-test") >= 0)
            {
                // test duszy: czas duszy plynie 720x szybciej (doba w dwie minuty), osobny plik pamieci, gadatliwe zwierzaki
                Life.SoulOn = true; Life.SoulSpeed = 720; Life.Talk = 3; Life.SoulInfoShown = true;
                int ie = Array.IndexOf(args, "--dusza-etap"); int st;
                if (ie >= 0 && ie + 1 < args.Length && int.TryParse(args[ie + 1], out st)) Life.StageForce = st;
            }
            int isc = Array.IndexOf(args, "--scena");
            if (isc >= 0 && isc + 1 < args.Length)
            {
                // scena testowa: po 3 s (zwierzaki juz stoja) ustawia sytuacje od razu
                string scena = args[isc + 1];
                var stt = new Timer { Interval = 3000 };
                stt.Tick += (s, e) => { stt.Stop(); social.Life.StartScene(scena, LivePets()); };
                stt.Start();
            }
            int iko = Array.IndexOf(args, "--koniec"); int koniecS;
            if (iko >= 0 && iko + 1 < args.Length && int.TryParse(args[iko + 1], out koniecS))
            {
                var kocTimer = new Timer { Interval = Math.Max(1, koniecS) * 1000 };
                kocTimer.Tick += (s, e) => { kocTimer.Stop(); Social.Log("koniec testu po " + koniecS + " s"); Quit(); };
                kocTimer.Start();
            }
            if (Array.IndexOf(args, "--potrzeby-test") >= 0)
            {
                // test potrzeb: rosna 40x szybciej, co 5 s zapis stanu kazdego zwierzaka
                Life.NeedsOn = true; Life.NeedsFast = true;
                if (Array.IndexOf(args, "--wydarzenia") >= 0) social.Life.TestEvents = true;
                NeedsPanel.Toggle();
                if (Array.IndexOf(args, "--rzeczy") >= 0)
                {
                    var twa = Screen.PrimaryScreen.WorkingArea;
                    for (int i = 0; i < Life.PropKinds.Length; i++)
                        if (!Life.HasProp(Life.PropKinds[i])) social.Life.PlaceProp(Life.PropKinds[i], twa.Left + twa.Width * (i + 1) / (Life.PropKinds.Length + 1));
                    if (Array.IndexOf(args, "--z-pomoca") >= 0) for (int i = 0; i < 4; i++) Life.SelfCare[i] = false;
                    if (Array.IndexOf(args, "--meble-zrzuty") >= 0)           // test: obraz zajetego mebla co 2 s (do 40 plikow) obok profilu
                    {
                        int mz = 0; var mt = new Timer { Interval = 2000 };
                        mt.Tick += (s2, e2) =>
                        {
                            foreach (var mb in Prop.All.OfType<Mebel>().ToList())
                                if (!mb.IsDisposed && mb.Zajete != "" && mz < 40)
                                    using (var bm = mb.Snapshot()) bm.Save(System.IO.Path.Combine(System.IO.Path.GetDirectoryName(Life.SavePath), "test-" + mb.Kind + "-" + (mz++).ToString("00") + "-" + mb.Zajete.Replace(",", "+") + ".png"));
                        };
                        mt.Start();
                    }
                    if (Array.IndexOf(args, "--domek-gotowy") >= 0)          // test: domek od razu zbudowany (wejscie, dym, swiatlo)
                        foreach (var h in Prop.All.OfType<Hut>()) { h.State = Hut.Steps.Length; h.Redraw(); }
                }
                int tiredTicks = 0;
                var nt = new Timer { Interval = 5000 };
                nt.Tick += (s, e) =>
                {
                    Social.Log("test rzeczy: " + social.Life.PropSummary() + " | zapasy: " + social.Life.StockText());
                    if (Array.IndexOf(args, "--zmecz") >= 0 && ++tiredTicks == 2)
                        foreach (var p in LivePets()) { var t = social.Life.Of(p); t.Tired = 1; t.Dirty = 1; }
                    foreach (var p in LivePets())
                    {
                        var t = social.Life.Of(p);
                        var xv = p as XmlPet;
                        if (p.Sleeping && (xv == null || !xv.Veil)) Social.Log("test snu: " + t.Name + " x " + p.CX + (Life.MiejsceDoSnuWolne(p) ? " wolne" : " ZASLONIETY"));
                        Social.Log("test potrzeb: " + t.Name + " glod " + t.Hunger.ToString("0.00") + " nuda " + t.Bored.ToString("0.00") + " zimno " + t.Cold.ToString("0.00") + " brud " + t.Dirty.ToString("0.00") + " humor " + t.Happy.ToString("0.00") + " wiez " + t.UserBond.ToString("0.00"));
                    }
                };
                nt.Start();
            }
            if (Array.IndexOf(args, "--rytm-test") >= 0)
            {
                // test programu "W rytm muzyki": co 100 ms zapisuje jasnosc 6 lampek i sile perkusji
                Lights.Pattern = Lights.MusicPattern;
                XmasMusic.Set(true);
                int ticks = 0;
                var rt = new Timer { Interval = 100 };
                rt.Tick += (s, e) =>
                {
                    if (++ticks < 30) return;      // najpierw niech utwor ruszy
                    var pc = new float[12]; float dr;
                    bool on = XmasMusic.Energy(pc, out dr);
                    var sb = new System.Text.StringBuilder("test rytmu: " + XmasMusic.Fmt(XmasMusic.PositionMs) + (on ? "" : " (cisza)") + " lampki");
                    for (int i = 0; i < 6; i++) sb.Append(" " + Lights.Level(i, 30).ToString("0.00"));
                    sb.Append("  perkusja " + dr.ToString("0.00"));
                    Social.Log(sb.ToString());
                    if (ticks >= 90) { rt.Stop(); XmasMusic.Set(false); }
                };
                rt.Start();
            }
            if (Array.IndexOf(args, "--muzyka-test") >= 0)
            {
                // test odtwarzacza: wlacza muzyke i co 3 s zmienia utwor, mierzac czas wywolania w watku okien
                XmasMusic.Set(true);
                int n = 0;
                var mt = new Timer { Interval = 6000 };
                mt.Tick += (s, e) =>
                {
                    var sw = System.Diagnostics.Stopwatch.StartNew();
                    XmasMusic.Next(1);
                    Social.Log("test muzyki: Next() trwal " + sw.ElapsedMilliseconds + " ms, pozycja poprzedniego " + XmasMusic.PositionMs + " ms");
                    if (++n >= XmasMusic.Count) { mt.Stop(); XmasMusic.Set(false); Social.Log("test muzyki: koniec, gra dalej " + XmasMusic.Title + ", dlugosc " + XmasMusic.Fmt(XmasMusic.LengthMs)); }
                };
                mt.Start();
            }
            if (Lights.ControllerShown || Array.IndexOf(args, "--sterownik") >= 0) Lights.ShowController(true, () => social.Life.Save(LivePets()));
            if (Array.IndexOf(args, "--lampki-test") >= 0) Lights.Demo();
            if (Array.IndexOf(args, "--lampki-edytor") >= 0) Lights.Edit(() => { });
            if (Array.IndexOf(args, "--neon") >= 0) Neon.Set(true);
            if (Array.IndexOf(args, "--leds") >= 0) Leds.Set(true);

            // zwierzaki z folderu "pets" obok programu + pliki podane w wierszu polecen
            var files = new List<string>();
            string dir = Path.Combine(Application.StartupPath, "pets");
            if (Directory.Exists(dir)) files.AddRange(Directory.GetFiles(dir, "*.xml"));
            foreach (var a in args) if (a.EndsWith(".xml", StringComparison.OrdinalIgnoreCase)) files.Add(a);
            foreach (var f0 in files)
            {
                // Tuptus ma dwa wyglady: rysunkowy (domyslny, pets/tuptus.xml) i realistyczny (pets/warianty/tuptus-foto.xml, wybierany w ustawieniach)
                string f = f0, foto = Path.Combine(Path.Combine(dir, "warianty"), "tuptus-foto.xml");
                if (Life.TuptusFoto && string.Equals(Path.GetFileName(f0), "tuptus.xml", StringComparison.OrdinalIgnoreCase) && File.Exists(foto)) f = foto;
                var d = LoadDef(f, false);
                if (d != null && PetLook.IsPermanent(d.DisplayName)) AddPet(d);
            }
            social.Life.SpawnRemembered(LivePets());
            if (PetLook.ControllerShown || Array.IndexOf(args, "--sterzw") >= 0) ShowPetsController(true);
            int ia = Array.IndexOf(args, "--czapki-arkusz");
            if (ia >= 0 && ia + 1 < args.Length) HatSheet(args[ia + 1]);
            if (Array.IndexOf(args, "--baczek-test") >= 0)
            {
                // test: baczek na srodku ekranu; co 6 s na zmiane podrzut (jak rzut mysza), pchniecie (jak lapka zwierzaka) i zakrecenie
                var top = Prop.All.OfType<SpinTop>().FirstOrDefault() ?? social.Life.PlaceProp("bączek", Screen.PrimaryScreen.WorkingArea.Width / 2) as SpinTop;
                int ti = 0;
                var tt = new Timer { Interval = 6000 };
                tt.Tick += (s, e) =>
                {
                    if (top == null || top.IsDisposed) { tt.Stop(); return; }
                    switch (ti++ % 3)
                    {
                        case 0: top.Push(3, 9); Social.Log("test: podrzut baczka"); break;
                        case 1: top.Push(-2.5, 1.5); Social.Log("test: pchniecie baczka"); break;
                        default: top.Twirl(); Social.Log("test: zakrecenie baczka (krecil sie: " + (top.Spin > 0) + ")"); break;
                    }
                };
                tt.Start();
            }
            int ik = Array.IndexOf(args, "--katalog");           // test: grafiki rysowane w kodzie do plikow
            if (ik >= 0 && ik + 1 < args.Length) { Katalog.Dump(args[ik + 1]); Environment.Exit(0); }   // narzedzie: po zapisie konczy, nie zostaje druga Owieczka
            if (Array.IndexOf(args, "--ball") >= 0) social.Life.ThrowBall();
            if (Array.IndexOf(args, "--pilki") >= 0)          // test: 7 rzutow co 0,7 s (najstarsza znika przy siodmej)
            {
                int left = 7;
                var bt = new Timer { Interval = 700 };
                bt.Tick += (s, e) => { social.Life.ThrowBall(); if (--left <= 0) bt.Stop(); };
                bt.Start();
            }
            if (Array.IndexOf(args, "--lab") >= 0) ShowLab();
            int iZr = Array.IndexOf(args, "--zrzut-okien");     // test: po 4 s zapisuje obrazy okien sterownika i laboratorium do folderu i konczy
            if (iZr >= 0 && iZr + 1 < args.Length)
            {
                string zdir = args[iZr + 1]; Directory.CreateDirectory(zdir);
                ShowPetsController(true); ShowLab();
                LetterForm.ShowLetter("Rudka", new Note2 { When = DateTime.Now, Text = "Dziękuję za jabłko! Było pyszne. Jutro zbudujemy razem domek." });
                var zt = new Timer { Interval = 4000 };
                zt.Tick += (s, e) =>
                {
                    zt.Stop();
                    foreach (Form f in Application.OpenForms.Cast<Form>().ToList())
                    {
                        if (!(f is PetsController) && !(f is LabWindow) && !(f is LetterForm)) continue;
                        try { using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(Path.Combine(zdir, f.GetType().Name + ".png")); } }
                        catch (Exception ex) { Social.Log("zrzut: " + ex.Message); }
                    }
                    Environment.Exit(0);
                };
                zt.Start();
            }
            if (Array.IndexOf(args, "--deszcz-parasol") >= 0) Rain.Start(45);      // test: deszcz z parasolkami na 45 s
            int iZak = Array.IndexOf(args, "--lab-zakladka");      // test: ktora zakladka laboratorium na starcie (0..)
            if (iZak >= 0 && iZak + 1 < args.Length && lab != null) { int zi; if (int.TryParse(args[iZak + 1], out zi) && zi < lab.Tabs.TabPages.Count) lab.Tabs.SelectedIndex = zi; }
            int iPas = Array.IndexOf(args, "--lab-pasek");       // np. --lab-pasek "Bela:curl;Tuptuś:*" -> paski animacji w folderze laboratorium
            if (iPas >= 0 && iPas + 1 < args.Length)
            {
                foreach (var spec in args[iPas + 1].Split(';'))
                {
                    var kv = spec.Split(':'); if (kv.Length != 2) continue;
                    var xp = flock.OfType<XmlPet>().FirstOrDefault(f => f.Def.DisplayName.Equals(kv[0].Trim(), StringComparison.OrdinalIgnoreCase));
                    if (xp == null) { Social.Log("lab-pasek: nie ma zwierzaka " + kv[0]); continue; }
                    foreach (var a in xp.Def.AnimList.Where(a => kv[1].Trim() == "*" || a.Name == kv[1].Trim()))
                        Social.Log("lab-pasek: " + LabPreview.SaveStrip(xp.Def, a, 2));
                }
            }
            if (Array.IndexOf(args, "--lab-test") >= 0)        // test: pierwszy zwierzak wstrzymany i siedzi w petli, co 3 s wpis w dzienniku
            {
                var lt = new Timer { Interval = 3000 }; int n = 0;
                lt.Tick += (s, e) =>
                {
                    var p = flock.OfType<XmlPet>().FirstOrDefault(f => !f.IsChild);
                    if (p == null) return;
                    if (n == 0) { Social.Log("lab-test: menu programu " + MenuForLab().Items.Count + " pozycji, menu zwierzaka " + BuildPetMenu(p).Items.Count); Lab.Hold(p, true); Lab.Loop(p, "sit"); Social.Log("lab-test: " + p.Def.DisplayName + " gra sit: " + p.Play("sit")); }
                    else Social.Log("lab-test: " + p.Def.DisplayName + " animacja=" + p.AnimName + " stoi na=" + p.SupportName);
                    if (++n > 6) { Lab.Hold(p, false); Social.Log("lab-test: puszczony"); lt.Stop(); }
                };
                lt.Start();
            }
            if (Array.IndexOf(args, "--przejscia") >= 0)       // test: kazdy zwierzak po kolei kladzie sie, zasypia, budzi, siada, idzie, obraca; dziennik zmian animacji
            {
                var tt = new Timer { Interval = 60 }; int ms = 0; var last = new Dictionary<XmlPet, string>();
                string[] cmd = { "lie", "doze", "wake", "sit", "walk", "turn", "sit_front", "walk" };
                tt.Tick += (s, e) =>
                {
                    ms += 60;
                    foreach (var p in flock.OfType<XmlPet>().Where(f => !f.IsChild))
                    {
                        string nm = p.AnimName, o;
                        if (!last.TryGetValue(p, out o) || o != nm) { last[p] = nm; Social.Log("przejscia: " + p.Def.DisplayName + " " + (ms / 1000.0).ToString("0.00") + " -> " + nm + (p.InTransition ? " (przejscie)" : "")); }
                        if (ms % 5000 < 60 && ms >= 5000 && ms / 5000 - 1 < cmd.Length)
                        {
                            string c = cmd[ms / 5000 - 1];
                            Social.Log("przejscia: " + p.Def.DisplayName + " polecenie " + c);
                            if (c == "doze") p.Doze(); else if (c == "wake") p.WakeUp(); else if (c == "turn") p.TurnAround(); else p.Play(c);
                        }
                    }
                    if (ms > 5000 * (cmd.Length + 2)) tt.Stop();
                };
                tt.Start();
            }
            if (Array.IndexOf(args, "--n2-test") >= 0) { var pt1 = new Timer { Interval = 4000 }; pt1.Tick += (s1, e1) => { pt1.Stop(); social.Life.TestN2(); }; pt1.Start(); }
            if (Array.IndexOf(args, "--kolejnosc-test") >= 0)
            {
                int kq = 0; var kti = new Timer { Interval = 1000 };
                kti.Tick += (sk, ek) => { social.Life.KolejnoscProbka(); if (++kq % 30 == 0) social.Life.KolejnoscRaport(); };
                kti.Start();
            }
            if (Array.IndexOf(args, "--imie-test") >= 0) { var it = new Timer { Interval = 30000 }; it.Tick += (s7, e7) => { it.Stop(); var lp = LivePets(); if (lp.Count < 2) return; var a7 = lp[0] as XmlPet; if (a7 == null) return; string o7 = social.Life.Of(a7).Name; Social.Log("IMIE-TEST podpowiedz: " + PetTip(a7).Replace("\n", " / ")); Social.Log("IMIE-TEST puste: " + social.Life.RenamePet(a7, "  ")); Social.Log("IMIE-TEST zajete: " + social.Life.RenamePet(a7, social.Life.Of(lp[1]).Name)); Social.Log("IMIE-TEST zmiana: " + (social.Life.RenamePet(a7, "Nowe|Imię\t") ?? "ok") + " -> " + social.Life.Of(a7).Name + ", podpowiedz: " + PetTip(a7).Replace("\n", " / ")); SaveNow(); }; it.Start(); }
            if (Array.IndexOf(args, "--rosliny-test") >= 0) { var rt = new Timer { Interval = 6000 }; rt.Tick += (s6, e6) => { rt.Stop(); social.Life.TestRosliny(new List<IPet>(LivePets())); }; rt.Start(); }
            if (Array.IndexOf(args, "--ustaw-test") >= 0)
            {
                var ut = new Timer { Interval = 8000 };
                ut.Tick += (s7, e7) => { ut.Stop(); var lp = new List<IPet>(LivePets()); social.Life.UstawTest(lp); SaveNow(); Social.Log("STAN-PRZED " + social.Life.StanTest(lp)); };
                ut.Start();
            }
            if (Array.IndexOf(args, "--stan-test") >= 0)
            {
                var st2 = new Timer { Interval = 35000 };
                st2.Tick += (s8, e8) => { st2.Stop(); Social.Log("STAN-PO " + social.Life.StanTest(new List<IPet>(LivePets()))); };
                st2.Start();
            }
            if (Array.IndexOf(args, "--woreczki-test") >= 0) { var wzt = new Timer { Interval = 6000 }; wzt.Tick += (s4, e4) => { wzt.Stop(); social.Life.TestWoreczki(new List<IPet>(LivePets())); }; wzt.Start(); }
            int ipd = Array.IndexOf(args, "--pyszczki-dane");      // dane dla edytora miejsca niesienia (narzedzia/pyszczki.html), potem koniec
            if (ipd >= 0 && ipd + 1 < args.Length)
            {
                string plik = args[ipd + 1]; var pdt = new Timer { Interval = 3000 };
                pdt.Tick += (s12, e12) =>
                {
                    pdt.Stop();
                    var jeden = LivePets().OfType<XmlPet>().FirstOrDefault();
                    double sk = jeden != null ? jeden.Skala : 1;
                    string pd = Path.Combine(Application.StartupPath, "pets");
                    var pliki = new List<string>(Directory.GetFiles(pd, "*.xml"));
                    string war = Path.Combine(pd, "warianty"); if (Directory.Exists(war)) pliki.AddRange(Directory.GetFiles(war, "*.xml"));
                    var sb = new System.Text.StringBuilder("var DANE = [");
                    for (int i = 0; i < pliki.Count; i++)
                    {
                        var d = PetDef.Load(pliki[i]);
                        if (i > 0) sb.Append(",\n");
                        d.PyszczkiDane(sb, (float)(8 * social.Life.ScaleK / (d.CellW * sk)));
                    }
                    sb.Append("];\nvar WYBOR = {");
                    sb.Append(string.Join(",", PetDef.NiesieWybor.Select(kv => "\"" + kv.Key + "\":" + (kv.Value ? "true" : "false")).ToArray()));
                    sb.Append("};\nvar CHWYT = {");
                    sb.Append(string.Join(",", PetDef.ChwytLapka.Select(kv => "\"" + kv.Key + "\":" + (kv.Value ? "true" : "false")).ToArray()));
                    sb.Append("};\nvar RZECZY = {");
                    bool pr = true;
                    foreach (var it in new[] { "kamień", "patyk", "moneta", "kość", "nasiono", "kryształ", "wełna", "piłka", "bączek" })
                        using (var ib = new Bitmap(64, 64, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
                        using (var ms = new MemoryStream())
                        {
                            using (var ig = Graphics.FromImage(ib)) ItemArt.Draw(ig, it, new RectangleF(0, 0, 64, 64));
                            ib.Save(ms, System.Drawing.Imaging.ImageFormat.Png);
                            if (!pr) sb.Append(','); pr = false;
                            sb.Append("\"").Append(it).Append("\":\"data:image/png;base64,").Append(Convert.ToBase64String(ms.ToArray())).Append("\"");
                        }
                    sb.Append("};\n");
                    File.WriteAllText(plik, sb.ToString(), new System.Text.UTF8Encoding(false));
                    Application.Exit();
                };
                pdt.Start();
            }
            int inz = Array.IndexOf(args, "--niesione-zrzut");     // test: jak wyglada rzecz w pyszczku w ruchu (pliki PNG), potem koniec
            if (inz >= 0 && inz + 1 < args.Length)
            {
                string nzd = args[inz + 1]; var nzt = new Timer { Interval = 4000 };
                nzt.Tick += (s11, e11) =>
                {
                    nzt.Stop(); System.IO.Directory.CreateDirectory(nzd);
                    var an = new[] { "walk", "n24_ease_a", "n24_ease_b", "run", "sniff", "idle", "sit" };
                    foreach (var xp in LivePets().OfType<XmlPet>())
                        for (int f = 0; f < 2; f++)
                            using (var bm = xp.NiesioneKlatki(an, social.Life.ScaleK, "kamień", f == 1)) bm.Save(System.IO.Path.Combine(nzd, Life.Kind(xp).Split('@')[0] + (f == 1 ? "-prawo" : "-lewo") + ".png"));
                    Application.Exit();
                };
                nzt.Start();
            }
            if (Array.IndexOf(args, "--niesione-widoczne") >= 0) Niesione.Widoczne = true;   // podglad niesionych rzeczy mimo ukrycia
            if (Array.IndexOf(args, "--tupanie-test") >= 0)          // test: tupanie alternatywne - kazdy tupie, log nazwy animacji
            {
                var tut = new Timer { Interval = 6000 }; int tn = 0;
                tut.Tick += (s14, e14) =>
                {
                    Life.TupanieAlt = tn++ % 2 == 0;
                    foreach (var xp in LivePets().OfType<XmlPet>()) { bool ok = ((IPet)xp).Play("stomp"); Social.Log("TUPANIE-TEST alt=" + Life.TupanieAlt + " " + social.Life.Of(xp).Name + " " + (ok ? xp.AnimName : "nie gra")); }
                    if (tn >= 4) tut.Stop();
                };
                tut.Start();
            }
            int spt = Array.IndexOf(args, "--spanie-test"); if (spt >= 0) { bool zd = spt + 1 < args.Length && args[spt + 1] == "domek"; var spx = new Timer { Interval = 7000 }; spx.Tick += (s14, e14) => { spx.Stop(); social.Life.TestSpania(zd); }; spx.Start(); }
            if (Array.IndexOf(args, "--upusc-test") >= 0) { var upt = new Timer { Interval = 7000 }; upt.Tick += (s13, e13) => { upt.Stop(); social.Life.TestUpusc(LivePets()); }; upt.Start(); }
            if (Array.IndexOf(args, "--dymek-test") >= 0)            // test: tresc dymka nad kazdym zwierzakiem co 6 s
            { var dyt = new Timer { Interval = 6000 }; dyt.Tick += (s10, e10) => { foreach (var xp in LivePets().OfType<XmlPet>()) Social.Log("DYMEK " + (PetTip(xp) ?? "-").Replace("\n", " | ")); }; dyt.Start(); }
            if (Array.IndexOf(args, "--ognisko-test") >= 0)          // test: zgasle ognisko i patyki w skrzyni - czy ktos je rozpali
            {
                var ogt = new Timer { Interval = 7000 };
                ogt.Tick += (s8, e8) =>
                {
                    ogt.Stop();
                    var f = Prop.All.OfType<Fire>().FirstOrDefault() ?? (Fire)social.Life.PlaceProp("ognisko", Screen.PrimaryScreen.WorkingArea.Left + Screen.PrimaryScreen.WorkingArea.Width / 2);
                    f.Fuel = 0; f.OutAt = Environment.TickCount; f.Redraw(); social.Life.Give("patyk", 2);
                    Social.Log("OGNISKO-TEST zgaszone, patyki: 2");
                    var ok = new Timer { Interval = 2000 }; int n = 0;
                    ok.Tick += (s9, e9) => { n++; if (f.Burning || n > 40) { ok.Stop(); Social.Log("OGNISKO-TEST " + (f.Burning ? "pali sie po " + n * 2 + " s" : "nadal zgaszone")); } };
                    ok.Start();
                };
                ogt.Start();
            }
            if (Array.IndexOf(args, "--sen-test") >= 0) { var snt = new Timer { Interval = 6000 }; snt.Tick += (s7, e7) => { snt.Stop(); social.Life.TestSnu(new List<IPet>(LivePets())); }; snt.Start(); }
            int iaz = Array.IndexOf(args, "--atlas-zrzut");          // test: pozy z arkuszy (z czapka i bez) do plikow, potem koniec
            if (iaz >= 0 && iaz + 1 < args.Length) { string azd = args[iaz + 1]; var azt = new Timer { Interval = 5000 }; azt.Tick += (s6, e6) => { azt.Stop(); Atlas.ZrzutPoz(azd, new List<IPet>(LivePets())); Application.Exit(); }; azt.Start(); }
            if (Array.IndexOf(args, "--lozka-test") >= 0) { var lzt = new Timer { Interval = 6000 }; lzt.Tick += (s5, e5) => { lzt.Stop(); social.Life.TestLozka(new List<IPet>(LivePets())); }; lzt.Start(); }
            if (Array.IndexOf(args, "--listy-test") >= 0) { var lt0 = Life.SoulNow; var lt = new Timer { Interval = 240000 }; lt.Tick += (s8, e8) => { lt.Stop(); social.Life.TestLetters(new List<IPet>(LivePets()), lt0); }; lt.Start(); }      // test listow: 4 min zycia, potem przeglad tematow
            if (Array.IndexOf(args, "--meble-test") >= 0) { var pt9 = new Timer { Interval = 4000 }; pt9.Tick += (s9, e9) => { pt9.Stop(); social.Life.TestMeble(); }; pt9.Start(); }
            if (Array.IndexOf(args, "--paczki-test") >= 0) { var pt0 = new Timer { Interval = 4000 }; pt0.Tick += (s0, e0) => { pt0.Stop(); social.Life.TestPaczki(); }; pt0.Start(); }
            int kt = Array.IndexOf(args, "--kocyk-test");
            if (kt >= 0 && kt + 1 < args.Length)                // test: kocyk z miska i roslina w tym samym miejscu, jeden spioch pod kocykiem
            {
                string kdir = args[kt + 1]; System.IO.Directory.CreateDirectory(kdir);
                int ms = 0; XmlPet a = null, b = null; Blanket rug = null; int shot = 0;
                var tt = new Timer { Interval = 100 };
                Action<string> log = m => Social.Log("kocyk-test " + (ms / 1000.0).ToString("0.0") + ": " + m);
                Action snap = () => { if (rug != null && a != null) { rug.SaveScene(a, System.IO.Path.Combine(kdir, "scena-" + (++shot) + ".png")); log("zrzut " + shot + " sleeper=" + (rug.Sleeper != null) + " przykrycie=" + rug.CoverShown + " anim=" + a.AnimName); } };
                tt.Tick += (s, e) =>
                {
                    ms += 100;
                    var list = flock.OfType<XmlPet>().Where(f => !f.IsChild).ToList();
                    if (list.Count < 2) return;
                    if (ms == 3000)
                    {
                        a = list[0]; b = list[1];
                        foreach (var o in Prop.All.ToList()) o.Close();
                        int x = Screen.PrimaryScreen.WorkingArea.Left + Screen.PrimaryScreen.WorkingArea.Width / 2;
                        rug = (Blanket)social.Life.PlaceProp("kocyk", x);
                        var m = social.Life.PlaceProp("miska", x); var r = social.Life.PlaceProp("roślina", x);
                        log("kocyk cx=" + rug.CX + " w=" + rug.PixW + " | miska cx=" + m.CX + " w=" + m.PixW + " | roslina cx=" + r.CX + " w=" + r.PixW);
                        a.TestPlace(rug.CX); a.FaceTo(-1); a.Doze();
                    }
                    if (ms == 9000) { snap(); log("wolny dla drugiego: " + rug.FreeFor(b)); b.TestPlace(rug.CX + 4); b.Doze(); }
                    if (ms == 12000) { log("spioch to nadal pierwszy: " + (rug.Sleeper == a)); snap(); }
                    if (ms == 13000) a.WakeUp();
                    if (ms == 13300) snap();
                    if (ms == 16000) { snap(); log("po obudzeniu sleeper=" + (rug.Sleeper != null)); b.WakeUp(); }
                    if (ms == 19000) { a.TestPlace(rug.CX); a.FaceTo(1); a.Doze(); }
                    if (ms == 25000) snap();
                    if (ms == 26000) { rug.Close(); log("kocyk sprzatniety"); tt.Stop(); }
                };
                tt.Start();
            }
            if (Array.IndexOf(args, "--na-plecy") >= 0)        // test: co 8 s zwierzak spada prosto na innego
            {
                int n = 0;
                var pt = new Timer { Interval = 8000 };
                pt.Tick += (s, e) =>
                {
                    var list = flock.OfType<XmlPet>().Where(f => !f.IsChild).ToList();
                    if (list.Count < 2) return;
                    var a = list[n % list.Count]; var b = list[(n + 1) % list.Count]; n++;
                    Social.Log("test plecy: " + a.Def.DisplayName + " spada na " + b.Def.DisplayName);
                    a.TestDropOn(b);
                    var chk = new Timer { Interval = 5000 };
                    chk.Tick += (s2, e2) => { chk.Stop(); chk.Dispose(); Social.Log("test plecy: " + a.Def.DisplayName + " stoi na: " + a.SupportName); };
                    chk.Start();
                };
                pt.Start();
            }
            if (Array.IndexOf(args, "--droptest") >= 0)
            {
                int n = 0;
                var dt = new Timer { Interval = 10000 };
                dt.Tick += (s, e) =>
                {
                    var list = flock.Where(f => f is XmlPet && !((XmlPet)f).IsChild).ToList();
                    if (list.Count == 0) return;
                    var f0 = list[n++ % list.Count];
                    bool own = Array.IndexOf(args, "--zejscie") >= 0 && n % 2 == 0;     // co drugi sam schodzi, zamiast byc zrzuconym
                    ((XmlPet)f0).TestDrop(own);
                };
                dt.Start();
            }
            Social.Log("dzwiek systemu: " + AudioMeter.Peak().ToString("0.000"));
        }

        // ---- IPetHost: mlode, dorastanie, powrot zwierzakow z pamieci
        public IPet SpawnLike(IPet parent, int cx, int feet, bool baby)
        {
            if (flock.Count >= MaxPets) return null;
            var xp = parent as XmlPet;
            if (xp == null) return null;
            bool art = baby && xp.HasBabyArt;                  // maluch z wlasnym arkuszem: pelna skala, rysunek juz jest maly
            var p = new XmlPet(xp.Def, this, PetScale * (baby && !art ? 0.6 : 1), false);
            p.SizeMul = baby && !art ? 0.6 : 1;
            if (art) p.Mode = "baby";
            Track(p); p.Show(); p.PlaceAt(cx, feet);
            return p;
        }

        public void SetBaby(IPet pet, bool baby)
        {
            var xp = pet as XmlPet;
            if (xp == null) return;
            bool art = xp.HasBabyArt;
            xp.SizeMul = baby && !art ? 0.6 : 1; xp.SetScale(PetScale * xp.SizeMul);
            xp.Mode = baby && art ? "baby" : null;
        }

        public void SpawnKind(string kind)
        {
            foreach (var d in defs) if (d.DisplayName == kind) { AddPet(d); return; }
        }

        // ---- dla sterownika zwierzakow
        PetsController petsCtl;

        public List<string> Kinds()
        {
            var l = new List<string>();
            foreach (var d in defs) if (!l.Contains(d.DisplayName)) l.Add(d.DisplayName);
            return l;
        }

        public PetDef DefOf(string kind) { foreach (var d in defs) if (d.DisplayName == kind) return d; return null; }

        static string KindOf(IPet p) { var xp = p as XmlPet; return xp != null ? xp.Def.DisplayName : "Owieczka"; }

        public List<string> NamesOf(string kind) { var l = new List<string>(); foreach (var p in LivePets()) if (KindOf(p) == kind) l.Add(social.Life.Of(p).Name); return l; }
        public int CountOf(string kind) { int n = 0; foreach (var p in LivePets()) if (KindOf(p) == kind) n++; return n; }

        public void RemoveOne(string kind)
        {
            var l = LivePets();
            for (int i = l.Count - 1; i >= 0; i--) if (KindOf(l[i]) == kind) { ((Form)l[i]).Close(); return; }
        }

        public Bitmap Preview(string kind)
        {
            var d = DefOf(kind);
            if (d == null || d.AnimList.Count == 0) return null;
            return d.GetFrame(d.AnimList[0].Frames[0], 1, false);
        }

        public void RefreshLooks()
        {
            foreach (var d in defs) d.ClearFrames();
            foreach (var f in flock) { var xp = f as XmlPet; if (xp != null && !xp.IsDisposed) xp.Repaint(); }
        }

        public void ShowKindInfo(string kind)
        {
            var d = DefOf(kind);
            if (d != null) MessageBox.Show(d.InfoText(), d.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        public void SaveAll() { social.Life.Save(LivePets()); }

        public void DropApple()
        {
            var all = LivePets();
            var rnd = new Random();
            int cx = all.Count > 0 ? all[rnd.Next(all.Count)].CX + rnd.Next(-300, 300) : Screen.PrimaryScreen.Bounds.Width / 2;
            social.Life.DropApple(cx);
        }

        public void ThrowBallPublic() { social.Life.ThrowBall(); }

        public void AllSleep()
        {
            social.Life.WszyscySpac();                          // kazdy idzie do swojego miejsca (Spanie.cs)
        }

        public void AllWake() { foreach (var p in LivePets()) p.WakeUp(); }

        // zabawy
        public void FireworksShow() { Fireworks.Show(12, 8); }
        public void AppleRain() { social.Life.StartAppleRain(LivePets()); }
        public void StartFootball() { social.Life.StartFootball(LivePets()); }
        public void ToggleFootball() { if (social.Life.FootballOn) social.Life.StopFootball(); else StartFootball(); }
        public bool FootballOn { get { return social != null && social.Life.FootballOn; } }
        public void CursorTag() { social.Life.StartCursorTag(LivePets()); }
        public void SnowFight() { social.Life.StartSnowFight(LivePets()); }
        public bool SnowFightOn { get { return social != null && social.Life.SnowFightOn; } }

        // test: klatki kazdego zwierzaka w czapce (i z biezacym szalikiem) na jednym obrazku
        void HatSheet(string path)
        {
            var keep = new HashSet<string>(PetLook.Hats);
            foreach (var kk in Kinds()) PetLook.SetHat(kk, true);
            RefreshLooks();
            int cols = 10, cw = 100, ch = 110;
            using (var bmp = new Bitmap(cols * cw, (defs.Count + 1) * ch))
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.FromArgb(150, 200, 240));
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.NearestNeighbor;
                for (int r = 0; r < defs.Count; r++)
                {
                    var d = defs[r];
                    for (int c = 0; c < cols && c < d.AnimList.Count; c++)
                    {
                        var a2 = d.AnimList[(c * 3) % d.AnimList.Count];
                        var f = d.GetFrame(a2.Frames[a2.Frames.Count / 2], 1, c % 2 == 1);
                        g.DrawImage(f, c * cw + 6, (r + 1) * ch + 4);
                    }
                }
                bmp.Save(path);
            }
            PetLook.Hats.Clear(); foreach (var h in keep) PetLook.Hats.Add(h);
            RefreshLooks();
        }

        // laboratorium: okno do testowania zwierzakow i rzeczy bez restartu programu
        LabWindow lab;
        public void ShowLab()
        {
            if (lab == null || lab.IsDisposed) { lab = new LabWindow(this, LivePets); lab.Show(); }
            else { lab.WindowState = FormWindowState.Normal; lab.BringToFront(); }
        }
        // swiezo zbudowane menu programu (do drzewa polecen w laboratorium)
        public ContextMenuStrip MenuForLab() { var m = new ContextMenuStrip(); FillTrayMenu(m); return m; }

        public void ShowPetsController(bool show)
        {
            PetLook.ControllerShown = show;
            if (show)
            {
                if (petsCtl == null || petsCtl.IsDisposed) { petsCtl = new PetsController(this); petsCtl.Show(); }
                else petsCtl.BringToFront();
            }
            else if (petsCtl != null) { PetLook.ControllerPos = petsCtl.Location; petsCtl.Close(); petsCtl = null; }
            SaveAll();
        }

        List<IPet> LivePets()
        {
            var list = new List<IPet>();
            foreach (var f in flock)
            {
                var p = f as IPet;
                var xp = f as XmlPet;
                if (p != null && !f.IsDisposed && f.Visible && (xp == null || !xp.IsChild)) list.Add(p);
            }
            return list;
        }

        double PetScale { get { return Math.Round(sizePercent / 100.0 * dpiFactor, 2); } }

        // ------------------------------------------------- menu programu (ikona w zasobniku) i menu zwierzaka
        // Wspolne czesci (sterowniki, rzeczy, zabawy) sa budowane tymi samymi funkcjami w obu menu.
        static Font menuFontXP;
        Font MenuFont() { if (!Theme.XP) return SystemFonts.MenuFont; return menuFontXP ?? (menuFontXP = new Font("Tahoma", 8.25f)); }      // jedna czcionka zamiast nowej przy kazdym menu
        void SaveNow() { social.Life.Save(LivePets()); }

        void FillTrayMenu(ContextMenuStrip menu)
        {
            menu.Items.Clear();
            menu.Font = MenuFont();
            AddControllers(menu.Items, menu.Font);
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add(PetsMenu());
            menu.Items.Add(ThingsMenu());
            menu.Items.Add(FunMenu());
            menu.Items.Add(DecoMenu());
            menu.Items.Add(SoundMenu());
            menu.Items.Add(SettingsMenu());
            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Zamknij", null, (s, e) => Quit());
        }

        void AddControllers(ToolStripItemCollection items, Font f)
        {
            items.Add(new ToolStripMenuItem("Sterownik zwierzaków", null, (s, e) => ShowPetsController(!PetLook.ControllerShown)) { Checked = PetLook.ControllerShown, Font = new Font(f, FontStyle.Bold) });
            items.Add(new ToolStripMenuItem("Sterownik lampek", null, (s, e) => { Lights.ShowController(!Lights.ControllerShown, SaveNow); SaveNow(); }) { Checked = Lights.ControllerShown });
        }

        ToolStripMenuItem PetsMenu()
        {
            var pets = new ToolStripMenuItem("Zwierzaki");
            var add = new ToolStripMenuItem("Dodaj zwierzaka");
            var others = new ToolStripMenuItem("Inne zwierzaki (eSheep)");
            foreach (var d in defs)
            {
                var def = d;
                bool esheep = def.Path != null && def.Path.IndexOf("esheep", StringComparison.OrdinalIgnoreCase) >= 0;
                var it = new ToolStripMenuItem(def.DisplayName, null, (s, e) => AddPet(def));
                if (esheep) others.DropDownItems.Add(it); else add.DropDownItems.Add(it);
            }
            if (others.DropDownItems.Count > 0) add.DropDownItems.Add(others);
            add.DropDownItems.Add(new ToolStripSeparator());
            add.DropDownItems.Add("Wczytaj z pliku XML…", null, (s, e) => OpenXml());
            pets.DropDownItems.Add(add);
            pets.DropDownItems.Add(new ToolStripMenuItem("Potrzeby zwierzaków…", null, (s, e) => { NeedsPanel.Saved = SaveAll; NeedsPanel.Toggle(); }) { Checked = NeedsPanel.IsOpen });
            pets.DropDownItems.Add(new ToolStripSeparator());
            pets.DropDownItems.Add("Wszyscy spać", null, (s, e) => AllSleep());
            pets.DropDownItems.Add("Pobudka!", null, (s, e) => AllWake());
            if (Life.DroppingCount > 0) pets.DropDownItems.Add("Sprzątnij kupki i kałuże (" + Life.DroppingCount + ")", null, (s, e) => Life.CleanAll());
            pets.DropDownItems.Add(new ToolStripSeparator());
            pets.DropDownItems.Add("Usuń wszystkie zwierzaki…", null, (s, e) =>
            {
                int n = flock.OfType<XmlPet>().Count();
                if (n == 0 || MessageBox.Show("Usunąć wszystkie zwierzaki z ekranu (" + n + ")?", "Owieczka", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
                foreach (var f in flock.ToArray()) f.Close();
            });
            return pets;
        }

        ToolStripMenuItem ThingsMenu()
        {
            var things = new ToolStripMenuItem("Rzeczy dla zwierzaków");
            string[] thingNames = { "Miska z karmą", "Kocyk", "Ognisko", "Balia z wodą", "Choinka do ubrania", "Domek do zbudowania", "Skrzynia na skarby", "Miska z wodą", "Łóżko piętrowe", "Krzesło", "Stół z krzesłami", "Kanapa", "Łóżko", "Łóżko trzypiętrowe" };
            for (int i = 0; i < thingNames.Length; i++)
            {
                string kind = Life.PropKinds[i];
                things.DropDownItems.Add(new ToolStripMenuItem(thingNames[i], null, (s, e) => { social.Life.ToggleProp(kind); SaveNow(); }) { Checked = Life.HasProp(kind) });
            }
            return things;
        }

        ToolStripMenuItem FunMenu()
        {
            var fun = new ToolStripMenuItem("Zabawy");
            fun.DropDownItems.Add("Rzuć jabłko", null, (s, e) => DropApple());
            fun.DropDownItems.Add("Rzuć piłkę", null, (s, e) => social.Life.ThrowBall());
            if (Ball.All.Count > 0) fun.DropDownItems.Add("Schowaj piłki", null, (s, e) => social.Life.HideBalls());
            fun.DropDownItems.Add(new ToolStripSeparator());
            fun.DropDownItems.Add(new ToolStripMenuItem("Bitwa na śnieżki (45 s)", null, (s, e) => SnowFight()) { Enabled = !SnowFightOn });
            fun.DropDownItems.Add("Pokaz fajerwerków", null, (s, e) => FireworksShow());
            fun.DropDownItems.Add("Daj zwierzakom rakietkę", null, (s, e) => social.Life.LaunchByPet(LivePets(), null, true));
            fun.DropDownItems.Add(new ToolStripMenuItem("Deszcz z parasolkami", null, (s, e) => Rain.Toggle()) { Checked = Rain.On });
            fun.DropDownItems.Add("Deszcz jabłek (konkurs)", null, (s, e) => AppleRain());
            fun.DropDownItems.Add(new ToolStripMenuItem("Piłkarzyki", null, (s, e) => ToggleFootball()) { Checked = FootballOn });
            fun.DropDownItems.Add("Berek z kursorem (30 s)", null, (s, e) => CursorTag());
            fun.DropDownItems.Add(new ToolStripMenuItem("Wskaźnik laserowy", null, (s, e) => Life.SetLaser(!Life.LaserOn)) { Checked = Life.LaserOn });
            return fun;
        }

        ToolStripMenuItem DecoMenu()
        {
            Action save = SaveNow;
            var deco = new ToolStripMenuItem("Dekoracje");
            var lamp = new ToolStripMenuItem("Lampki choinkowe");
            lamp.DropDownItems.Add(new ToolStripMenuItem("Rozkładaj lampki (tryb edycji)…", null, (s, e) => Lights.Edit(save)));
            lamp.DropDownItems.Add(new ToolStripMenuItem("Pokazuj lampki", null, (s, e) => { Lights.SetShown(!Lights.Shown); save(); }) { Checked = Lights.Shown });
            lamp.DropDownItems.Add(new ToolStripMenuItem("Automatyczna zmiana programów", null, (s, e) => { Lights.Auto = !Lights.Auto; Lights.ResetAuto(); save(); }) { Checked = Lights.Auto });
            lamp.DropDownItems.Add(new ToolStripMenuItem("Chowaj lampki za oknami na wierzchu", null, (s, e) => { Lights.Occlude = !Lights.Occlude; Lights.Refresh(true); save(); }) { Checked = Lights.Occlude });
            lamp.DropDownItems.Add(new ToolStripSeparator());
            var prog = new ToolStripMenuItem("Program świecenia");
            for (int i = 0; i < Lights.PatternNames.Length; i++)
            {
                int ii = i;
                prog.DropDownItems.Add(new ToolStripMenuItem(Lights.PatternNames[i], null, (s, e) => { Lights.Pattern = ii; Lights.ResetAuto(); Lights.Refresh(true); save(); }) { Checked = Lights.Pattern == i });
            }
            lamp.DropDownItems.Add(prog);
            var cols = new ToolStripMenuItem("Kolory");
            for (int i = 0; i < Lights.ThemeNames.Length; i++)
            {
                int ii = i;
                cols.DropDownItems.Add(new ToolStripMenuItem(Lights.ThemeNames[i], null, (s, e) => { Lights.Theme = ii; Lights.Refresh(true); save(); }) { Checked = Lights.Theme == i });
            }
            lamp.DropDownItems.Add(cols);
            var wyg = new ToolStripMenuItem("Wygląd sznurów");
            wyg.DropDownItems.Add(Lights.StyleMenu("Rodzaj lampek (nowe sznury)", LightStyles.BulbNames, () => Lights.NewBulb, i => { Lights.NewBulb = i; save(); }));
            wyg.DropDownItems.Add(Lights.StyleMenu("Rodzaj sznura (nowe sznury)", LightStyles.WireNames, () => Lights.NewWire, i => { Lights.NewWire = i; save(); }));
            wyg.DropDownItems.Add(Lights.StyleMenu("Gęstość lampek (nowe sznury)", LightStyles.DensityNames, () => Lights.NewDensity, i => { Lights.NewDensity = i; save(); }));
            wyg.DropDownItems.Add(Lights.StyleMenu("Poświata", LightStyles.GlowNames, () => LightStyles.GlowIdx, i => { LightStyles.GlowIdx = i; Lights.Refresh(true); save(); }));
            wyg.DropDownItems.Add(new ToolStripSeparator());
            wyg.DropDownItems.Add(new ToolStripMenuItem("Ustaw ten rodzaj na wszystkich sznurach", null, (s, e) => { Lights.ApplyToAll(); save(); }) { Enabled = Lights.Strings.Count > 0 });
            lamp.DropDownItems.Add(wyg);
            lamp.DropDownItems.Add(new ToolStripSeparator());
            lamp.DropDownItems.Add(new ToolStripMenuItem("Zdejmij wszystkie lampki…", null, (s, e) =>
            {
                if (Lights.Strings.Count == 0) return;
                if (MessageBox.Show("Zdjąć wszystkie sznury lampek (" + Lights.Strings.Count + ")?", "Lampki choinkowe", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Lights.ClearAll(); save();
            }) { Enabled = Lights.Strings.Count > 0 });
            deco.DropDownItems.Add(lamp);
            var snow = new ToolStripMenuItem("Śnieg");
            for (int i = 0; i < SnowOverlay.LevelNames.Length; i++)
            {
                int ii = i;
                snow.DropDownItems.Add(new ToolStripMenuItem(SnowOverlay.LevelNames[i], null, (s, e) => { SnowOverlay.Set(ii); SaveAll(); }) { Checked = SnowOverlay.Level == i });
            }
            snow.DropDownItems.Add(new ToolStripSeparator());
            var look = new ToolStripMenuItem("Wygląd płatków");
            for (int i = 0; i < SnowOverlay.StyleNames.Length; i++)
            {
                int ii = i;
                look.DropDownItems.Add(new ToolStripMenuItem(SnowOverlay.StyleNames[i], null, (s, e) => { SnowOverlay.SetStyle(ii); SaveAll(); }) { Checked = SnowOverlay.Style == i });
            }
            snow.DropDownItems.Add(look);
            deco.DropDownItems.Add(snow);
            deco.DropDownItems.Add(new ToolStripMenuItem("Neonowe podświetlenie półek", null, (s, e) => { Neon.Set(!Neon.Enabled); save(); }) { Checked = Neon.Enabled });
            deco.DropDownItems.Add(new ToolStripMenuItem("Ledy na możliwych półkach", null, (s, e) => { Leds.Set(!Leds.Enabled); save(); }) { Checked = Leds.Enabled });
            return deco;
        }

        ToolStripMenuItem SoundMenu()
        {
            Action save = SaveNow;
            var snd = new ToolStripMenuItem("Muzyka i dźwięki");
            snd.DropDownItems.Add(new ToolStripMenuItem("Świąteczna muzyka w tle", null, (s, e) => { XmasMusic.Set(!XmasMusic.Playing); save(); }) { Checked = XmasMusic.Playing });
            var brz = new ToolStripMenuItem("Brzmienia muzyki");
            string sfn = XmasMusic.SoundFontName;
            int cur = XmasMusic.Sound;
            if (sfn == null && cur <= 1) cur = 3;          // bez pliku .sf2 gra syntezator Windows
            for (int m = 0; m < 4; m++)
            {
                int mode = m;
                string label = m == 0 ? (sfn != null ? "Obecne (SoundFont: " + sfn + ")" : "Obecne (brak pliku .sf2 w folderze „brzmienia”)") : XmasMusic.SoundNames[m];
                brz.DropDownItems.Add(new ToolStripMenuItem(label, null, (s, e) => { XmasMusic.SetSound(mode); save(); }) { Checked = cur == m, Enabled = m >= 2 || sfn != null });
            }
            snd.DropDownItems.Add(brz);
            snd.DropDownItems.Add(new ToolStripMenuItem("Lista utworów…", null, (s, e) => MusicList.Toggle(save)) { Checked = MusicList.IsOpen });
            snd.DropDownItems.Add(new ToolStripMenuItem("Otwórz folder z muzyką…", null, (s, e) => { Directory.CreateDirectory(XmasMusic.Folder); Process.Start("explorer.exe", "\"" + XmasMusic.Folder + "\""); }));
            snd.DropDownItems.Add(new ToolStripSeparator());
            snd.DropDownItems.Add(new ToolStripMenuItem("Dźwięki zwierzaków i przedmiotów", null, (s, e) => { Dzwieki.On = !Dzwieki.On; save(); }) { Checked = Dzwieki.On });
            snd.DropDownItems.Add(new ToolStripMenuItem("Dźwięk fajerwerków", null, (s, e) => { Fireworks.SoundOn = !Fireworks.SoundOn; save(); }) { Checked = Fireworks.SoundOn });
            return snd;
        }

        ToolStripMenuItem SettingsMenu()
        {
            Action save = SaveNow;
            var opt = new ToolStripMenuItem("Ustawienia");

            // --- zachowanie
            var beh = new ToolStripMenuItem("Zachowanie");
            var ledges = new ToolStripMenuItem("Po czym chodzą");
            beh.DropDownItems.Add(new ToolStripMenuItem("Chowaj zwierzaki i wycisz przy grze na pełnym ekranie", null, (s, e) => { PelnyEkran.Set(!PelnyEkran.On); save(); }) { Checked = PelnyEkran.On });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Pasek zadań i dół ekranu (zawsze)") { Checked = true, Enabled = false });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Okna (górne krawędzie)", null, (s, e) => { LedgeMap.UseWindows = !LedgeMap.UseWindows; save(); }) { Checked = LedgeMap.UseWindows });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Elementy programów (przyciski, paski, panele)", null, (s, e) => { LedgeMap.UseElements = !LedgeMap.UseElements; save(); }) { Checked = LedgeMap.UseElements });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Krawędzie wykryte na obrazie ekranu", null, (s, e) => { LedgeMap.SetVisual(!LedgeMap.UseVisual); save(); }) { Checked = LedgeMap.UseVisual });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Kabel lampek choinkowych", null, (s, e) => { Lights.CableWalk = !Lights.CableWalk; save(); }) { Checked = Lights.CableWalk });
            beh.DropDownItems.Add(ledges);
            beh.DropDownItems.Add(new ToolStripSeparator());
            beh.DropDownItems.Add(new ToolStripMenuItem("Mają potrzeby (głód, nuda, zimno, czystość)", null, (s, e) => { Life.NeedsOn = !Life.NeedsOn; save(); }) { Checked = Life.NeedsOn });
            var care = new ToolStripMenuItem("Same zaspokajają potrzeby");
            string[] careNames = { "Głód", "Nuda", "Zimno", "Czystość" };
            for (int i = 0; i < careNames.Length; i++)
            {
                int ci = i;
                care.DropDownItems.Add(new ToolStripMenuItem(careNames[i], null, (s, e) => { Life.SelfCare[ci] = !Life.SelfCare[ci]; save(); }) { Checked = Life.SelfCare[i], ToolTipText = "Odznaczone: potrzebują Twojej pomocy" });
            }
            beh.DropDownItems.Add(care);
            beh.DropDownItems.Add(new ToolStripMenuItem("Robią potrzeby (siku, kupa)", null, (s, e) => { Life.PottyOn = !Life.PottyOn; save(); }) { Checked = Life.PottyOn });
            var fam = new ToolStripMenuItem("Rodzina");
            fam.DropDownItems.Add(new ToolStripMenuItem("Zakochiwanie się, zaloty i pary", null, (s, e) => { Life.LoveOn = !Life.LoveOn; save(); }) { Checked = Life.LoveOn });
            fam.DropDownItems.Add(new ToolStripMenuItem("Młode", null, (s, e) => { Life.BabiesOn = !Life.BabiesOn; save(); }) { Checked = Life.BabiesOn });
            var moment = new ToolStripMenuItem("Chwila we dwoje");
            for (int i = 0; i < Life.MomentNames.Length; i++)
            {
                int mi = i;
                moment.DropDownItems.Add(new ToolStripMenuItem(Life.MomentNames[i], null, (s, e) => { Life.MomentStyle = mi; save(); }) { Checked = Life.MomentStyle == i });
            }
            fam.DropDownItems.Add(moment);
            beh.DropDownItems.Add(fam);
            beh.DropDownItems.Add(new ToolStripSeparator());
            beh.DropDownItems.Add(new ToolStripMenuItem("Same odpalają rakietki", null, (s, e) => { Life.PetsLaunch = !Life.PetsLaunch; save(); }) { Checked = Life.PetsLaunch });
            beh.DropDownItems.Add(new ToolStripMenuItem("Bawią się lampkami", null, (s, e) => { Lights.PetsPlay = !Lights.PetsPlay; save(); }) { Checked = Lights.PetsPlay });
            beh.DropDownItems.Add(new ToolStripMenuItem("Rzucają śnieżkami, gdy pada", null, (s, e) => { Life.SnowballsAuto = !Life.SnowballsAuto; save(); }) { Checked = Life.SnowballsAuto });
            opt.DropDownItems.Add(beh);

            // --- dusza i mowa
            var soul = new ToolStripMenuItem("Dusza i mowa");
            soul.DropDownItems.Add(new ToolStripMenuItem("Dusza włączona (pamięć, mowa, charakter)", null, (s, e) => { if (social.Life.ToggleSoul()) save(); }) { Checked = Life.SoulOn });
            soul.DropDownItems.Add(new ToolStripSeparator());
            string[] talkNames = { "Cisza (nie mówią)", "Mówią tylko o ważnych sprawach", "Mówią zwyczajnie", "Gadatliwe" };
            for (int i = 0; i < talkNames.Length; i++)
            {
                int ti = i;
                soul.DropDownItems.Add(new ToolStripMenuItem(talkNames[i], null, (s, e) => { Life.Talk = ti; if (ti == 0) social.Life.ResetSupport(); save(); }) { Checked = Life.Talk == i });
            }
            soul.DropDownItems.Add(new ToolStripSeparator());
            var myslMenu = new ToolStripMenuItem("Myśli (chmurki)");
            string[] myslNames = { "Rzadko", "Normalnie", "Często" };
            for (int i = 0; i < myslNames.Length; i++)
            {
                int mi = i;
                myslMenu.DropDownItems.Add(new ToolStripMenuItem(myslNames[i], null, (s, e) => { Life.Thoughts = mi; save(); }) { Checked = Life.Thoughts == i });
            }
            soul.DropDownItems.Add(myslMenu);
            var support = new ToolStripMenuItem("Chwila dla mnie");
            var modes = new[] { "Wyłączone", "Na życzenie", "Rozpoznawaj nastrój i pytaj w dogodnej chwili" };
            for (int j = 0; j < modes.Length; j++)
            {
                int choice = j;
                support.DropDownItems.Add(new ToolStripMenuItem(modes[j], null, (s, e) => { social.Life.SetSupport(choice); save(); }) { Checked = Life.SupportMode == choice });
            }
            soul.DropDownItems.Add(support);
            soul.DropDownItems.Add(new ToolStripSeparator());
            soul.DropDownItems.Add(new ToolStripMenuItem("Dostosuj rozmowy do pracy i przerw", null, (s, e) => { Life.AutoTalk = !Life.AutoTalk; save(); }) { Checked = Life.AutoTalk });
            soul.DropDownItems.Add(new ToolStripMenuItem("Po uruchomieniu odtwórz życie po zamknięciu programu", null, (s, e) => { Life.OfflineStories = !Life.OfflineStories; save(); }) { Checked = Life.OfflineStories });
            soul.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki patrzą na Twój ekran (program, tytuł okna, treść strony)", null, (s, e) => { Life.WatchApps = !Life.WatchApps; if (social != null) { social.Life.ResetSupport(); social.Life.ClearPage(); } if (!Life.WatchApps) Life.UserTopics.Clear(); save(); }) { Checked = Life.WatchApps });
            var arch = social == null ? new List<string>() : social.Life.Archived();
            if (arch.Count > 0)
            {
                var back = new ToolStripMenuItem("Przywróć z archiwum");
                foreach (var an in arch) { string name = an; back.DropDownItems.Add(name, null, (s, e) => social.Life.Restore(name)); }
                soul.DropDownItems.Add(back);
            }
            opt.DropDownItems.Add(soul);

            // --- wyglad
            var wyg = new ToolStripMenuItem("Wygląd");
            wyg.DropDownItems.Add(new ToolStripMenuItem("Czapki Mikołaja dla wszystkich", null, (s, e) =>
            {
                bool on = Kinds().Exists(kk => !PetLook.HasHat(kk));
                foreach (var kk in Kinds()) PetLook.SetHat(kk, on);
                RefreshLooks(); SaveAll();
            }) { Checked = !Kinds().Exists(kk => !PetLook.HasHat(kk)) });
            var size = new ToolStripMenuItem("Rozmiar zwierzaków");
            foreach (int p in new[] { 50, 75, 100, 150, 200, 300 })
            {
                int pc = p;
                size.DropDownItems.Add(new ToolStripMenuItem(pc + "%", null, (s, e) => SetSize(pc)) { Checked = pc == sizePercent });
            }
            wyg.DropDownItems.Add(size);
            wyg.DropDownItems.Add(new ToolStripMenuItem("Tuptuś realistyczny (zmiana uruchamia program ponownie)", null, (s, e) =>
            {
                Life.TuptusFoto = !Life.TuptusFoto; save();
                if (social.Life.ProfileBlocked) return;
                try
                {
                    string flags = "--po-zmianie" + (Life.SoulSpeed != 1 ? " --dusza-test" :
                        !string.Equals(Path.GetDirectoryName(Life.SavePath), Application.StartupPath, StringComparison.OrdinalIgnoreCase) ? " --profil-test" : "");
                    if (System.Diagnostics.Process.Start(Application.ExecutablePath, flags) == null) return;
                }
                catch (Exception ex) { MessageBox.Show(ex.Message, "Nie udało się uruchomić ponownie"); return; }
                Quit();
            }) { Checked = Life.TuptusFoto, ToolTipText = "Odznaczone: Tuptuś rysunkowy" });
            wyg.DropDownItems.Add(new ToolStripMenuItem("Tupanie z unoszonymi nóżkami (Bela, Tuptuś)", null, (s, e) => { Life.TupanieAlt = !Life.TupanieAlt; save(); })
                { Checked = Life.TupanieAlt, ToolTipText = "Odznaczone: dotychczasowe tupanie" });
            wyg.DropDownItems.Add(new ToolStripSeparator());
            var treeLook = new ToolStripMenuItem("Choinka");
            Action redrawTrees = () => { foreach (var pr in Prop.All.ToArray()) if (pr is Tree && !pr.IsDisposed) pr.Redraw(); };
            var treeKind = new ToolStripMenuItem("Drzewko (z lampkami i łańcuchami)");
            for (int i = 0; i < Tree.LookNames.Length; i++)
            {
                int ti = i;
                treeKind.DropDownItems.Add(new ToolStripMenuItem(Tree.LookNames[i], null, (s, e) => { Tree.Look = ti; redrawTrees(); save(); }) { Checked = Tree.Look == i });
            }
            var treeOrn = new ToolStripMenuItem("Ozdoby (bombki, cukierki, szpic, prezenty)");
            for (int i = 0; i < Tree.OrnamentNames.Length; i++)
            {
                int oi = i;
                treeOrn.DropDownItems.Add(new ToolStripMenuItem(Tree.OrnamentNames[i], null, (s, e) => { Tree.Ornaments = oi; redrawTrees(); save(); }) { Checked = Tree.Ornaments == i });
            }
            treeLook.DropDownItems.Add(treeKind);
            treeLook.DropDownItems.Add(treeOrn);
            wyg.DropDownItems.Add(treeLook);
            var fireLook = new ToolStripMenuItem("Ognisko");
            for (int i = 0; i < Fire.StyleNames.Length; i++)
            {
                int fi = i;
                fireLook.DropDownItems.Add(new ToolStripMenuItem(Fire.StyleNames[i], null, (s, e) => { Fire.Style = fi; foreach (var pr in Prop.All.ToArray()) if (pr is Fire && !pr.IsDisposed) pr.Redraw(); save(); }) { Checked = Fire.Style == i });
            }
            wyg.DropDownItems.Add(fireLook);
            var bowlMenu = new ToolStripMenuItem("Zawartość miski");
            for (int i = 0; i < Bowl.ContentNames.Length; i++)
            {
                int bi = i;
                bowlMenu.DropDownItems.Add(new ToolStripMenuItem(Bowl.ContentNames[i], null, (s, e) =>
                {
                    Bowl.Content = bi; save();
                    foreach (var o in Prop.All.OfType<Bowl>().ToList()) { o.Refill(); o.Redraw(); }
                }) { Checked = Bowl.Content == i });
            }
            wyg.DropDownItems.Add(bowlMenu);
            var moleHat = new ToolStripMenuItem("Nakrycie kreta handlarza");
            moleHat.DropDownItems.Add(new ToolStripMenuItem("Według kalendarza (szabat i święta: sztrajmł; grudzień: czapka Mikołaja)", null, (s, e) => { Mole.HatChoice = -1; save(); }) { Checked = Mole.HatChoice < 0 });
            for (int i = 0; i < Mole.HatNames.Length; i++)
            {
                int hi = i;
                moleHat.DropDownItems.Add(new ToolStripMenuItem(Mole.HatNames[i], null, (s, e) => { Mole.HatChoice = hi; save(); }) { Checked = Mole.HatChoice == i });
            }
            wyg.DropDownItems.Add(moleHat);
            wyg.DropDownItems.Add(new ToolStripSeparator());
            var iconLook = new ToolStripMenuItem("Ikony w dymkach");
            for (int i = 0; i < EmoteBubble.IconStyleNames.Length; i++)
            {
                int ii = i;
                iconLook.DropDownItems.Add(new ToolStripMenuItem(EmoteBubble.IconStyleNames[i], null, (s, e) => { EmoteBubble.IconStyle = ii; save(); }) { Checked = EmoteBubble.IconStyle == i });
            }
            wyg.DropDownItems.Add(iconLook);
            var winLook = new ToolStripMenuItem("Wygląd okien");
            for (int i = 0; i < Theme.Names.Length; i++)
            {
                int st = i;
                winLook.DropDownItems.Add(new ToolStripMenuItem(Theme.Names[i], null, (s, e) => { Theme.Set(st); save(); }) { Checked = Theme.Style == i });
            }
            wyg.DropDownItems.Add(winLook);
            opt.DropDownItems.Add(wyg);

            // --- program
            opt.DropDownItems.Add(new ToolStripSeparator());
            opt.DropDownItems.Add(new ToolStripMenuItem("Uruchamiaj razem z Windows", null, (s, e) => SetAutostart(!Autostart)) { Checked = Autostart });
            var akt = new ToolStripMenuItem("Aktualizacje (wersja " + Wersja.Nr + ")");
            akt.DropDownItems.Add(new ToolStripMenuItem(Aktualizacje.Opis, null, (s, e) => Aktualizacje.Menu()));
            akt.DropDownItems.Add(new ToolStripMenuItem("Sprawdzaj automatycznie raz dziennie", null, (s, e) => { Aktualizacje.Auto = !Aktualizacje.Auto; save(); }) { Checked = Aktualizacje.Auto });
            opt.DropDownItems.Add(akt);
            opt.DropDownItems.Add("Otwórz folder programu", null, (s, e) => Process.Start("explorer.exe", "\"" + Application.StartupPath + "\""));
            opt.DropDownItems.Add(new ToolStripMenuItem("Laboratorium (testy)…", null, (s, e) => ShowLab()));
            return opt;
        }

        const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
        static bool Autostart
        {
            get
            {
                using (var k = Microsoft.Win32.Registry.CurrentUser.OpenSubKey(RunKey))
                    return k != null && k.GetValue("Owieczka") != null;
            }
        }
        static void SetAutostart(bool on)
        {
            using (var k = Microsoft.Win32.Registry.CurrentUser.CreateSubKey(RunKey))
            {
                if (on) k.SetValue("Owieczka", "\"" + Application.ExecutablePath + "\"");
                else k.DeleteValue("Owieczka", false);
            }
        }

        void Track(Form f)
        {
            flock.Add(f);
            f.FormClosed += (s, e) => flock.Remove(f);
        }

        public void AddPet(PetDef def)
        {
            if (flock.Count >= MaxPets) return;
            Blanket.PetScale = PetScale;
            var p = new XmlPet(def, this, PetScale, false);
            Track(p);
            p.Show();
            p.StartSpawn();
        }

        public void SpawnChild(XmlPet parent, PetDef def, double scale, int x, int y, int next, bool flip)
        {
            if (flock.Count >= MaxPets) return;
            var p = new XmlPet(def, this, scale, true);
            Track(p);
            p.Show();
            p.StartAsChild(x, y, next, flip);
        }

        void SetSize(int percent)
        {
            sizePercent = percent;
            Blanket.PetScale = PetScale;
            foreach (var f in flock) { var p = f as XmlPet; if (p != null) p.SetScale(PetScale * p.SizeMul); }
        }

        PetDef LoadDef(string path, bool showErrors)
        {
            string full = Path.GetFullPath(path);
            foreach (var d in defs)
                if (string.Equals(d.Path, full, StringComparison.OrdinalIgnoreCase)) return d;
            try
            {
                var d = PetDef.Load(full);
                defs.Add(d);
                return d;
            }
            catch (Exception ex)
            {
                if (showErrors)
                    MessageBox.Show("Nie udało się wczytać zwierzaka:\n" + full + "\n\n" + ex.Message,
                        "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return null;
            }
        }

        void OpenXml()
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Title = "Wczytaj zwierzaka (animations.xml)";
                dlg.Filter = "Zwierzaki eSheep (*.xml)|*.xml|Wszystkie pliki (*.*)|*.*";
                string dir = Path.Combine(Application.StartupPath, "pets");
                if (Directory.Exists(dir)) dlg.InitialDirectory = dir;
                if (dlg.ShowDialog() != DialogResult.OK) return;
                var d = LoadDef(dlg.FileName, true);
                if (d != null) AddPet(d);
            }
        }

        public void SaveSettings() { social.Life.Save(LivePets()); }

        public void Quit()
        {
            social.Life.Save(LivePets());
            // Save commits both memory and the active soul in a single transaction.
            Life.Quitting = true;
            XmasMusic.Shutdown();
            tray.Visible = false;
            tray.Dispose();
            foreach (var f in flock.ToArray()) f.Close();
            ExitThread();
        }

        // Menu zwierzaka budowane od nowa przy kazdym otwarciu (dusza, rzeczy i stan sterownikow zawsze aktualne).
        // podpowiedz po najechaniu myszka na zwierzaka
        public string PetTip(XmlPet p)
        {
            if (social == null || !p.Alive) return null;
            string w = social.Life.WoreczekOpis(p);
            string co = social.Life.CoRobi(p), hum = social.Life.HumorOpis(p);
            return social.Life.Of(p).Name + (co != null ? "\nTeraz: " + co : "") + (hum != null ? "\nHumor: " + hum : "") + (w != null ? "\n" + w : "");
        }

        void RenamePet(XmlPet p)
        {
            string old = social.Life.Of(p).Name;
            using (var f = new Form { Text = "Zmień imię", FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen, TopMost = true, ShowInTaskbar = false, Font = MenuFont(), AutoScaleMode = AutoScaleMode.Dpi })
            {
                var lab = new Label { Text = "Nowe imię dla: " + old, AutoSize = true, Left = 12, Top = 12 };
                var box = new TextBox { Text = old, Left = 12, Top = 40, Width = 260, MaxLength = 20 };
                var ok = new Button { Text = "Zmień", DialogResult = DialogResult.OK, Left = 116, Top = 76, Width = 75 };
                var no = new Button { Text = "Anuluj", DialogResult = DialogResult.Cancel, Left = 197, Top = 76, Width = 75 };
                f.Controls.AddRange(new Control[] { lab, box, ok, no });
                f.AcceptButton = ok; f.CancelButton = no; f.ClientSize = new Size(284, 112);
                box.SelectAll();
                while (f.ShowDialog() == DialogResult.OK)
                {
                    string err = social.Life.RenamePet(p, box.Text);
                    if (err == null) { SaveNow(); break; }
                    MessageBox.Show(f, err, "Zmień imię", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
        }

        public ContextMenuStrip BuildPetMenu(XmlPet p, bool teraz = true)
        {
            var m = new ContextMenuStrip();
            if (teraz) FillPetMenu(m, p); else m.Items.Add("…");
            m.Opening += (s, e) => { FillPetMenu(m, p); e.Cancel = false; };
            return m;
        }

        void FillPetMenu(ContextMenuStrip m, XmlPet p)
        {
            m.Items.Clear();
            m.Font = MenuFont();
            IPet ip = p;
            var t = social.Life.Of(p);
            m.Items.Add(new ToolStripMenuItem("O mnie: " + t.Name + " – " + t.Label + ", " + t.Mood, null, (s, e) =>
            {
                var tt = social.Life.Of(p);
                string rodzina = social.Life.FamilyInfo(p, LivePets());
                MessageBox.Show(tt.Describe() + (rodzina != "" ? "\r\n\r\n" + rodzina : "") + "\r\n\r\nZnajomi:\r\n" + social.Life.Friends(p, LivePets()),
                    tt.Name + " (" + Life.Kind(p) + ")", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }) { Font = new Font(m.Font, FontStyle.Bold) });
            if (Life.SoulOn)
            {
                m.Items.Add("Dusza…", null, (s, e) => SoulWindow.Open(social.Life, p));
                var talk = new ToolStripMenuItem("Zapytaj");
                foreach (var it in Life.AskItems) { string key = it[0]; talk.DropDownItems.Add(it[1], null, (s, e) => social.Life.AskPet(p, key)); }
                m.Items.Add(talk);
                if (Life.SupportMode != 0) m.Items.Add(social.Life.SupportMenu(p));
            }
            m.Items.Add("Daj jabłko", null, (s, e) => social.Life.DropApple(ip.CX + ip.Facing * ip.BodyWidth));
            if (p.Def.HasScarf)
            {
                var sc = new ToolStripMenuItem("Kolor szalika");
                for (int i = 0; i < PetDef.ScarfNames.Length; i++)
                {
                    int ii = i;
                    sc.DropDownItems.Add(new ToolStripMenuItem(PetDef.ScarfNames[i], null, (s, e) => { p.Def.SetScarf(ii); p.Repaint(); SaveNow(); }) { Checked = p.Def.Scarf == i });
                }
                m.Items.Add(sc);
            }
            m.Items.Add(new ToolStripSeparator());
            AddControllers(m.Items, m.Font);
            m.Items.Add(ThingsMenu());
            m.Items.Add(FunMenu());
            m.Items.Add(new ToolStripSeparator());
            var more = new ToolStripMenuItem("Więcej");
            more.DropDownItems.Add("Jeszcze jeden taki: " + p.Def.DisplayName, null, (s, e) => AddPet(p.Def));
            more.DropDownItems.Add("Informacje o pliku", null, (s, e) =>
                MessageBox.Show(p.Def.InfoText(), p.Def.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information));
            m.Items.Add(more);
            m.Items.Add("Zmień imię…", null, (s, e) => RenamePet(p));
            var wor = social.Life.Woreczek(p);
            if (wor != null)
            {
                var wi = new ToolStripMenuItem(social.Life.WoreczekOpis(p));
                if (wor.Count > 0) wi.DropDownItems.Add("Przełóż do skrzyni", null, (s, e) => { social.Life.WoreczekDoSkrzyni(p); SaveNow(); });
                else wi.Enabled = false;
                m.Items.Add(wi);
            }
            string potTxt = social.Life.PotMenuText(p);
            if (potTxt != null) m.Items.Add(potTxt, null, (s, e) => { social.Life.PotMenuAction(p); SaveNow(); });
            int pk, po;
            if (social.Life.PotLook(p, out pk, out po))
            {
                var look = new ToolStripMenuItem("Wygląd doniczki");
                var kol = new ToolStripMenuItem("Kolor");
                for (int i = 0; i < Plant.Kolory.Length; i++) { int ii = i; kol.DropDownItems.Add(new ToolStripMenuItem(Plant.KoloryNazwy[i], null, (s, e) => { social.Life.SetPotLook(p, ii, -2); SaveNow(); }) { Checked = pk == i }); }
                var ozd = new ToolStripMenuItem("Ozdoba");
                ozd.DropDownItems.Add(new ToolStripMenuItem("bez ozdoby", null, (s, e) => { social.Life.SetPotLook(p, -1, -1); SaveNow(); }) { Checked = po == -1 });
                for (int i = 0; i < Plant.Ozdoby.Length; i++) { int ii = i; ozd.DropDownItems.Add(new ToolStripMenuItem(Plant.OzdobyNazwy[i], null, (s, e) => { social.Life.SetPotLook(p, -1, ii); SaveNow(); }) { Checked = po == i }); }
                look.DropDownItems.Add(kol); look.DropDownItems.Add(ozd);
                m.Items.Add(look);
            }
            m.Items.Add("Usuń tego zwierzaka…", null, (s, e) =>
            {
                if (MessageBox.Show("Usunąć z ekranu: " + social.Life.Of(p).Name + "?", "Owieczka", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes) p.Close();
            });
            m.Items.Add("Zamknij program", null, (s, e) => Quit());
        }
    }

    static class Program
    {
        [System.Runtime.InteropServices.DllImport("winmm.dll")] static extern int waveOutSetVolume(IntPtr dev, uint vol);
        [STAThread]
        static void Main(string[] args)
        {
            if (args.Length == 3 && args[0] == "--test")
            {
                // sprawdza wczytywanie wszystkich plikow XML z folderu, raport do pliku
                var sb = new System.Text.StringBuilder();
                int ok = 0, all = 0;
                foreach (var f in Directory.GetFiles(args[1], "*.xml"))
                {
                    all++;
                    try
                    {
                        var d = PetDef.Load(f);
                        d.GetFrame(d.AnimList[0].Frames[0], 1, false);
                        ok++;
                        sb.AppendLine("OK   " + Path.GetFileName(f) + "  [" + d.DisplayName + "] " + d.CellW + "x" + d.CellH +
                            ", anim " + d.AnimList.Count + ", spawn " + d.Spawns.Count + ", child " + d.Childs.Count +
                            (d.ByName("drag") == null ? ", BRAK drag" : "") + (d.ByName("fall") == null ? ", BRAK fall" : ""));
                    }
                    catch (Exception ex) { sb.AppendLine("BLAD " + Path.GetFileName(f) + ": " + ex.Message); }
                }
                sb.Insert(0, "Wczytano " + ok + " z " + all + "\r\n");
                File.WriteAllText(args[2], sb.ToString());
                return;
            }
            if (Array.IndexOf(args, "--apples") >= 0) Life.DemoApples = true;
            if (Array.IndexOf(args, "--siku") >= 0) Life.PottyFast = true;
            if (Array.IndexOf(args, "--prosby") >= 0) { Life.ProsbyTest = true; Life.NeedsFast = true; }
            if (Array.IndexOf(args, "--fast") >= 0) { Life.Fast = true; Life.GrowMs = 60000; }
            if (Array.IndexOf(args, "--visual") >= 0) LedgeMap.UseVisual = true;
            if (Array.IndexOf(args, "--elements") >= 0) LedgeMap.UseElements = true;
            if (Array.IndexOf(args, "--dusza-test") >= 0) Life.SoulSpeed = 720;
            if (args.Length == 2 && args[0] == "--lampki-arkusz") { Lights.Scale = 1; Lights.SaveSheet(args[1]); return; }
            // blad w ticku na watku okien: wpis do owieczka-blad.txt zamiast stosu okienek bledu (kazdy tick otwieralby nowe)
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (o, e) => Bledy.Zapisz("okna", e.Exception);
            AppDomain.CurrentDomain.UnhandledException += (o, e) => { try { File.AppendAllText(Path.Combine(Application.StartupPath, "owieczka-blad.txt"), DateTime.Now + "\r\n" + e.ExceptionObject + "\r\n\r\n"); } catch (Exception) { } };
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (Array.IndexOf(args, "--ukryty") >= 0 || Array.IndexOf(args, "--cicho") >= 0 || Array.IndexOf(args, "--katalog") >= 0 || Array.IndexOf(args, "--czapki-arkusz") >= 0)
            {
                SheepApp.Hidden = true;
                try { waveOutSetVolume(IntPtr.Zero, 0); } catch (Exception) { }     // glosnosc tego programu w mikserze = 0
            }
            Life.SavePath = Life.ProfilePath(Application.StartupPath, args);
            Directory.CreateDirectory(Path.GetDirectoryName(Life.SavePath));
            if (Array.IndexOf(args, "--log") >= 0) Social.LogPath = Path.Combine(Path.GetDirectoryName(Life.SavePath), "owieczka-log.txt");
            string key;
            using (var h = System.Security.Cryptography.SHA256.Create())
                key = BitConverter.ToString(h.ComputeHash(System.Text.Encoding.UTF8.GetBytes(
                    Path.GetFullPath(Life.SavePath).ToUpperInvariant())));
            using (var single = new System.Threading.Mutex(false, @"Local\Owieczka-profil-" + key))
            {
                bool acquired;
                try { acquired = single.WaitOne(Array.IndexOf(args, "--po-zmianie") >= 0 ? 15000 : 0); }
                catch (System.Threading.AbandonedMutexException) { acquired = true; }
                if (!acquired)
                {
                    MessageBox.Show("Ten profil jest już otwarty.", "Owieczka");
                    return;
                }
                try
                {
                Application.Run(new SheepApp(args));
                }
                finally { single.ReleaseMutex(); }
            }
        }
    }
}


