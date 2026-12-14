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

    // ------------------------------------------------------------ pixel art
    // Wlasny projekt: biala welna, ciemna buzia i nozki, rozowy nosek.
    static class Sprites
    {
        public const int W = 28, H = 24;

        public static readonly string[] Names = {
            "stand", "blink", "walkA", "walkB", "runA", "runB", "grazeA", "grazeB",
            "lie", "lieBlink", "sleep1", "sleep2", "fall", "jump", "happy", "dragA", "dragB"
        };

        class Pose
        {
            public int BodyDy = 0, HeadX = 20, HeadY = 6;
            public char Legs = 'S', Eyes = 'o';
            public bool Mouth = false;
            public string Over = "";
        }

        static Pose PoseFor(string n)
        {
            var p = new Pose();
            switch (n)
            {
                case "blink": p.Eyes = 'c'; break;
                case "walkA": p.Legs = 'A'; break;
                case "walkB": p.Legs = 'B'; p.HeadY = 7; break;
                case "runA": p.Legs = 'R'; break;
                case "runB": p.Legs = 'Q'; p.BodyDy = -1; p.HeadY = 5; break;
                case "grazeA": p.HeadY = 12; p.Eyes = 'c'; p.Over = "grass"; break;
                case "grazeB": p.HeadY = 12; p.Eyes = 'c'; p.Mouth = true; p.Over = "grass"; break;
                case "lie": p.BodyDy = 3; p.HeadY = 9; p.Legs = 'N'; break;
                case "lieBlink": p.BodyDy = 3; p.HeadY = 9; p.Legs = 'N'; p.Eyes = 'c'; break;
                case "sleep1": p.BodyDy = 3; p.HeadY = 9; p.Legs = 'N'; p.Eyes = 'c'; p.Over = "z1"; break;
                case "sleep2": p.BodyDy = 3; p.HeadY = 9; p.Legs = 'N'; p.Eyes = 'c'; p.Over = "z2"; break;
                case "fall": p.Legs = 'F'; p.Eyes = 'w'; p.HeadY = 5; break;
                case "jump": p.Legs = 'T'; p.HeadY = 5; break;
                case "happy": p.Legs = 'T'; p.HeadY = 5; p.Eyes = 'h'; p.Over = "heart"; break;
                case "dragA": p.Legs = 'D'; p.Eyes = 'w'; break;
                case "dragB": p.Legs = 'E'; p.Eyes = 'w'; break;
            }
            return p;
        }

        static void Set(char[,] g, int x, int y, char c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) g[x, y] = c;
        }

        static void Disc(char[,] g, int cx, int cy, int r, char c)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                    if ((x - cx) * (x - cx) + (y - cy) * (y - cy) <= r * r + r) g[x, y] = c;
        }

        static void Stamp(char[,] g, int ox, int oy, string[] rows, bool onlyEmpty)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char c = rows[y][x];
                    if (c == ' ' || c == '.') continue;
                    int px = ox + x, py = oy + y;
                    if (px < 0 || py < 0 || px >= W || py >= H) continue;
                    if (onlyEmpty && g[px, py] != '.') continue;
                    g[px, py] = c;
                }
        }

        static bool IsBody(char c) { return c == 'W' || c == 'G' || c == 'F' || c == 'P' || c == 'E' || c == 'g' || c == 'K' || c == 'X' || c == 'I'; }
        static bool IsWool(char c) { return c == 'W' || c == 'G'; }

        static char[,] Build(Pose p)
        {
            var g = new char[W, H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) g[x, y] = '.';

            // welna: chmurka z kilku kolek
            int bd = p.BodyDy;
            int[][] circles = { new[] { 9, 12, 6 }, new[] { 14, 11, 6 }, new[] { 18, 13, 5 }, new[] { 12, 15, 4 }, new[] { 6, 14, 4 } };
            foreach (var c in circles) Disc(g, c[0], c[1] + bd, c[2], 'W');

            int hx = p.HeadX, hy = p.HeadY;
            Disc(g, hx + 2, hy, 2, 'W');                     // grzywka na czubku glowy
            Stamp(g, hx, hy, new[] {
                " FFFF  ",
                "FFFFFF ",
                "FFFFFFF",
                "FFFFFFF",
                "FFFFFFF",
                " FFFFFF",
                "  FFFF " }, false);
            Set(g, hx - 1, hy + 2, 'F'); Set(g, hx - 2, hy + 2, 'F');   // ucho
            Set(g, hx - 3, hy + 3, 'F'); Set(g, hx - 2, hy + 3, 'P');

            switch (p.Eyes)
            {
                case 'o':
                    Set(g, hx + 3, hy + 2, 'E'); Set(g, hx + 3, hy + 3, 'E');
                    Set(g, hx + 4, hy + 2, 'K'); Set(g, hx + 4, hy + 3, 'K');
                    break;
                case 'c':
                    Set(g, hx + 3, hy + 3, 'g'); Set(g, hx + 4, hy + 3, 'g');
                    break;
                case 'w':
                    for (int y = 1; y <= 3; y++) for (int x = 2; x <= 4; x++) Set(g, hx + x, hy + y, 'E');
                    Set(g, hx + 3, hy + 2, 'K');
                    break;
                case 'h':
                    Set(g, hx + 2, hy + 3, 'E'); Set(g, hx + 3, hy + 2, 'E'); Set(g, hx + 4, hy + 3, 'E');
                    break;
            }
            Set(g, hx + 6, hy + 3, 'P');                     // nosek
            Set(g, hx + 2, hy + 5, 'P');                     // rumieniec
            if (p.Mouth) Set(g, hx + 4, hy + 6, 'P');        // przezuwanie

            // cieniowanie welny
            var s = (char[,])g.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (!IsWool(g[x, y])) continue;
                    bool bottom = y + 1 >= H || !IsWool(g[x, y + 1]);
                    bool curl = (x * 3 + y * 5) % 11 == 0;
                    if (bottom || curl) s[x, y] = 'G';
                }
            g = s;

            if (PetLook.HasHat("Owieczka"))                 // czapka Mikolaja
                Stamp(g, hx - 1, hy - 4, new[] { "I.......", "IXX.....", ".XXXX...", ".XXXXXX.", "IIIIIIII" }, false);

            // obrys
            s = (char[,])g.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (g[x, y] != '.') continue;
                    if ((x > 0 && IsBody(g[x - 1, y]) && g[x - 1, y] != 'K') ||
                        (x < W - 1 && IsBody(g[x + 1, y]) && g[x + 1, y] != 'K') ||
                        (y > 0 && IsBody(g[x, y - 1]) && g[x, y - 1] != 'K') ||
                        (y < H - 1 && IsBody(g[x, y + 1]) && g[x, y + 1] != 'K'))
                        s[x, y] = 'K';
                }
            g = s;

            // nozki (za welna)
            if (p.Legs != 'N')
            {
                int[] xs = { 6, 10, 15, 19 };
                int top = 16 + bd;
                for (int i = 0; i < 4; i++)
                {
                    bool back = i < 2;
                    int bottom = 23;
                    if (p.Legs == 'R' || p.Legs == 'F') bottom = 22;
                    if (p.Legs == 'Q') bottom = 21;
                    if (p.Legs == 'T') bottom = 20;
                    for (int y = top; y <= bottom; y++)
                    {
                        int dx = 0;
                        switch (p.Legs)
                        {
                            case 'A': if (y >= 20) dx = (i % 2 == 0) ? -1 : 1; break;
                            case 'B': if (y >= 20) dx = (i % 2 == 0) ? 1 : -1; break;
                            case 'R':
                            case 'F': if (y >= 19) dx = back ? -(y - 18) : (y - 18); break;
                            case 'Q':
                            case 'T': if (y >= 19) dx = back ? 1 : -1; break;
                            case 'D': if (y >= 21) dx = 1; break;
                            case 'E': if (y >= 21) dx = -1; break;
                        }
                        for (int k = 0; k < 2; k++)
                        {
                            int px = xs[i] + k + dx;
                            if (px < 0 || px >= W) continue;
                            if (g[px, y] == '.' || g[px, y] == 'K')
                                g[px, y] = (y == bottom) ? 'K' : 'L';
                        }
                    }
                }
            }

            // dodatki
            switch (p.Over)
            {
                case "z1": Stamp(g, 20, 1, new[] { "ZZZZ", "...Z", "..Z.", ".Z..", "ZZZZ" }, false); break;
                case "z2": Stamp(g, 23, 0, new[] { "ZZZZ", "...Z", "..Z.", ".Z..", "ZZZZ" }, false); break;
                case "heart": Stamp(g, 23, 0, new[] { ".H.H.", "HHHHH", ".HHH.", "..H.." }, false); break;
                case "grass": Stamp(g, 22, 20, new[] { "..V.V.", ".V.VV.", "VV.VVV", "VVVVVV" }, true); break;
            }
            return g;
        }

        static Color ColorOf(char c)
        {
            switch (c)
            {
                case 'K': return Color.FromArgb(24, 22, 30);
                case 'W': return Color.FromArgb(255, 255, 255);
                case 'G': return Color.FromArgb(214, 212, 228);
                case 'F':
                case 'L': return Color.FromArgb(62, 58, 72);
                case 'E': return Color.FromArgb(255, 255, 255);
                case 'g': return Color.FromArgb(160, 156, 176);
                case 'P': return Color.FromArgb(244, 150, 178);
                case 'Z': return Color.FromArgb(70, 110, 220);
                case 'H': return Color.FromArgb(232, 52, 78);
                case 'V': return Color.FromArgb(76, 175, 80);
                case 'X': return Color.FromArgb(214, 34, 46);
                case 'I': return Color.FromArgb(255, 255, 255);
            }
            return Color.Empty;
        }

        public static void ClearCache() { cache.Clear(); }

        public static Bitmap Render(char[,] g, int k, bool mirror, Color bg)
        {
            var bmp = new Bitmap(W * k, H * k, PixelFormat.Format32bppArgb);
            using (var gr = Graphics.FromImage(bmp))
            {
                gr.Clear(bg);
                for (int y = 0; y < H; y++)
                    for (int x = 0; x < W; x++)
                    {
                        char c = g[x, y];
                        if (c == '.') continue;
                        using (var br = new SolidBrush(ColorOf(c)))
                            gr.FillRectangle(br, (mirror ? W - 1 - x : x) * k, y * k, k, k);
                    }
            }
            return bmp;
        }

        static readonly Dictionary<string, Bitmap[]> cache = new Dictionary<string, Bitmap[]>();
        public static int K = 3;
        public static bool Classic;      // true = stara (oryginalna) grafika owieczki, false = Bela

        public static Bitmap Get(string name, int dir) { return Get(name, dir, K); }

        public static Bitmap Get(string name, int dir, int k)
        {
            Bitmap[] pair;
            bool bela = !Classic;
            string key = (bela ? "bela/" : "") + name + "/" + k;
            if (!cache.TryGetValue(key, out pair))
            {
                if (bela)
                    pair = new[] { Bela.Render(name, k, false, Color.Magenta), Bela.Render(name, k, true, Color.Magenta) };
                else
                {
                    var g = Build(PoseFor(name));
                    pair = new[] { Render(g, k, false, Color.Magenta), Render(g, k, true, Color.Magenta) };
                }
                cache[key] = pair;
            }
            return dir >= 0 ? pair[0] : pair[1];
        }

        public static Icon MakeIcon()
        {
            var g = Build(PoseFor("stand"));
            using (var small = Classic ? Render(g, 1, false, Color.Transparent) : Bela.Render("stand", 1, false, Color.Transparent))
            {
                var bmp = new Bitmap(32, 32, PixelFormat.Format32bppArgb);
                using (var gr = Graphics.FromImage(bmp))
                {
                    gr.Clear(Color.Transparent);
                    gr.DrawImageUnscaled(small, 2, 4);
                }
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        // Podglad wszystkich klatek do pliku PNG (do sprawdzania grafiki).
        public static void SaveSheet(string path)
        {
            int k = 5, cols = 6, pad = 6;
            int rows = (Names.Length + cols - 1) / cols;
            using (var sheet = new Bitmap(cols * (W * k + pad) + pad, rows * (H * k + pad) + pad))
            using (var gr = Graphics.FromImage(sheet))
            {
                gr.Clear(Color.FromArgb(120, 170, 120));
                for (int i = 0; i < Names.Length; i++)
                    using (var b = Classic ? Render(Build(PoseFor(Names[i])), k, false, Color.FromArgb(150, 200, 240))
                                           : Bela.Render(Names[i], k, false, Color.FromArgb(150, 200, 240)))
                        gr.DrawImageUnscaled(b, pad + (i % cols) * (W * k + pad), pad + (i / cols) * (H * k + pad));
                sheet.Save(path, ImageFormat.Png);
            }
        }
    }

    // ------------------------------------------------------------ owieczka
    class Sheep : Form, IPet
    {
        enum St { Fall, Walk, Run, Stand, Graze, Sit, Sleep, Jump, Happy, Drag }

        static readonly Random rnd = new Random();

        int k, w, h;
        double x, feet, vx, vy;          // x = lewa krawedz, feet = linia kopytek
        int dir = 1;
        St st = St.Fall;
        int t, dur;
        Support sup;                     // na czym stoi (null = w powietrzu)
        bool onGround { get { return sup != null; } }
        Point dragOff, downPos;
        bool dragMoved;
        Bitmap cur;
        readonly Timer timer;

        public Sheep(SheepApp app, int k)
        {
            this.k = k;
            w = Sprites.W * k; h = Sprites.H * k;
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            BackColor = Color.Magenta;
            TransparencyKey = Color.Magenta;
            DoubleBuffered = true;
            ClientSize = new Size(w, h);
            Text = "Owieczka";

            var wa = Screen.PrimaryScreen.WorkingArea;
            x = wa.Left + rnd.Next(Math.Max(1, wa.Width - w));
            feet = wa.Top + h;
            dir = rnd.Next(2) == 0 ? 1 : -1;
            Location = new Point((int)x, (int)feet - h);
            cur = Sprites.Get("fall", dir);

            ContextMenuStrip = app.BuildSheepMenu(this);
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) => Step();
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80 | 0x08000000 | 0x8;   // TOOLWINDOW (bez Alt+Tab) | NOACTIVATE | TOPMOST
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        protected override void OnShown(EventArgs e) { base.OnShown(e); timer.Start(); }

        protected override void OnFormClosed(FormClosedEventArgs e) { timer.Stop(); base.OnFormClosed(e); }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        protected override void OnPaint(PaintEventArgs e) { e.Graphics.DrawImageUnscaled(cur, 0, 0); }

        // ---------------------------------------------------------- myszka
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Point c = Cursor.Position;
            dragOff = new Point(c.X - (int)x, c.Y - ((int)feet - h));
            downPos = c;
            dragMoved = false;
            vx = vy = 0;
            sup = null;
            SetState(St.Drag, 0, 1);
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || st != St.Drag) return;
            if (!dragMoved)
            {
                // klikniecie = glaskanie i radosny podskok
                vx = 0; vy = -3.2 * k;
                SetState(St.Happy, 0, 1);
                Social.Clicked(this);
            }
            else
            {
                // rzut
                vx = Math.Max(-10.0 * k, Math.Min(10.0 * k, vx));
                vy = Math.Max(-12.0 * k, Math.Min(12.0 * k, vy));
                double tsp = Math.Sqrt(vx * vx + vy * vy) / k;
                if (tsp > 3.5) Social.Thrown(this, tsp * 2.5);
                if (Math.Abs(vx) > 1) dir = vx > 0 ? 1 : -1;
                dropped = true;
                SetState(St.Fall, 0, 1);
            }
        }

        public void GoSleep() { if (onGround) SetState(St.Sleep, 500, 900); }
        public void WakeUp() { if (st == St.Sleep || st == St.Sit) SetState(St.Stand, 20, 40); }

        // ---------------------------------------------------------- logika
        void SetState(St s, int min, int max) { st = s; t = 0; dur = rnd.Next(min, Math.Max(min + 1, max)); }

        int CenterX { get { return (int)(x + w / 2.0); } }

        int FloorAt(int cx) { return Screen.FromPoint(new Point(cx, (int)feet - 1)).WorkingArea.Bottom; }

        void StartFall()
        {
            sup = null;
            vy = 0; vx = 0;
            SetState(St.Fall, 0, 1);
        }

        long airT;                                   // czas poprzedniego kroku lotu
        double G { get { return 0.53 * k; } }       // grawitacja na 40 ms, taka sama jak u zwierzakow XML

        void Step() { if (onGround || st == St.Drag) airT = 0; long _t = Perf.Start(); StepCore(); Perf.Stop("owca", _t); }
        void StepCore()
        {
            t++;
            Rectangle vs = SystemInformation.VirtualScreen;

            if (st == St.Drag)
            {
                Point p = Cursor.Position;
                double nx = p.X - dragOff.X, nf = p.Y - dragOff.Y + h;
                vx = vx * 0.5 + (nx - x) * 0.5;
                vy = vy * 0.5 + (nf - feet) * 0.5;
                x = nx; feet = nf;
                if (Math.Abs(p.X - downPos.X) + Math.Abs(p.Y - downPos.Y) > 5) dragMoved = true;
            }
            else if (!onGround)
            {
                double dt = Perf.PhysDt(ref airT, 40);
                vy = Math.Min(vy + G * dt, 21.0 * k);      // ~1000 px/s^2, maks. ~1600 px/s (przy 100%)
                // z wysokosci owieczka nie skacze, tylko powoli schodzi (chyba ze wypuscil ja czlowiek albo dopiero spada z nieba)
                if (!dropped && !skyFall && vy > 0)
                {
                    int far = (int)(130 * k), ft = (int)Math.Round(feet);
                    if (!gentle && Ground2.FloorAt(CenterX, ft) - ft > far && Ground2.FindLanding(this, CenterX, ft, ft + far) == null) gentle = true;
                    if (gentle) { vy = Math.Min(vy, 1.25 * k); vx *= 0.8; }
                }
                x += vx * dt;
                if (x < vs.Left) { x = vs.Left; vx = -vx * 0.6; dir = 1; }
                if (x + w > vs.Right) { x = vs.Right - w; vx = -vx * 0.6; dir = -1; }
                double nf = feet + vy * dt;
                Support l = vy > 0 ? Ground2.FindLanding(this, CenterX, (int)Math.Round(feet), (int)Math.Round(nf)) : null;
                if (l != null)
                {
                    feet = l.Y; sup = l; vx = vy = 0; dropped = gentle = skyFall = false;
                    if (pendingRun) SetState(St.Run, 25, 60);   // ucieka po wystraszeniu
                    else SetState(St.Stand, 12, 30);            // chwilka po wyladowaniu
                    pendingRun = false;
                }
                else feet = nf;
            }
            else
            {
                if (!CheckSurface()) StartFall();
                else
                {
                    if ((st == St.Walk || st == St.Run) && SpeechBubble.Asking(this)) SetState(St.Stand, 30, 50);      // pyta czlowieka: stoi
                    double sp = (st == St.Walk ? 0.55 * k : st == St.Run ? 1.6 * k : 0) * speedMul;
                    int eL, eR;
                    if (sp > 0 && Ground2.Extent(sup, out eL, out eR))
                    {
                        // krawedz podloza: zawroc, zeskocz albo zejdz
                        int edge = dir > 0 ? eR : eL;
                        bool near = Math.Abs(edge - CenterX) < sp * 3 + 2;
                        if (near && !edgeDecided)
                        {
                            edgeDecided = true;
                            int r = rnd.Next(100);
                            if (r < 30) dir = -dir;
                            else if (r < 65) { HopDown(); sp = 0; }
                        }
                        else if (!near) edgeDecided = false;
                    }
                    if (sp > 0)
                    {
                        x += dir * sp;
                        if (x < vs.Left) { x = vs.Left; dir = 1; }
                        else if (x + w > vs.Right) { x = vs.Right - w; dir = -1; }
                    }
                    if (t >= dur) Next();
                }
            }

            Location = new Point((int)Math.Round(x), (int)Math.Round(feet) - h);
            UpdateFrame();
        }

        // Czy wciaz ma po czym chodzic? Jezeli podloze sie przesunelo - jedzie razem z nim.
        bool CheckSurface()
        {
            int dx, nf;
            if (!Ground2.Validate(sup, CenterX, (int)Math.Round(feet), out dx, out nf)) return false;
            x += dx;
            feet = nf;
            return true;
        }

        void Jump(double power)
        {
            sup = null;
            vy = -power * k;
            vx = dir * 0.8 * k;
            SetState(St.Jump, 0, 1);
        }

        // ---------------------------------------------------- skoki
        bool pendingRun, edgeDecided;

        bool TryLedgeJump()
        {
            int tx, top; string label;
            if (!Ground2.FindJumpTarget(CenterX, (int)feet, dir, 110 * k, 90 * k, w / 3, h, out tx, out top, out label)) return false;
            JumpTo(tx, top);
            Social.Log("skok na polke: " + this + " -> " + label + " y=" + top);
            return true;
        }

        // Balistyczny skok, ktory konczy sie na krawedzi top w punkcie tx.
        void JumpTo(int tx, int top)
        {
            double g = G, h = feet - top, extra = 10.0 * k;
            double v = Math.Sqrt(2 * g * (h + extra)) + g;
            double T = v / g + Math.Sqrt(2 * extra / g);
            vx = (tx - CenterX) / T;
            vy = -v;
            if (Math.Abs(vx) > 0.1) dir = vx > 0 ? 1 : -1;
            sup = null;
            SetState(St.Jump, 0, 1);
        }

        void HopDown()
        {
            vx = dir * 1.4 * k; vy = -2.2 * k;
            sup = null;
            SetState(St.Jump, 0, 1);
        }

        void Hop(double vxx, double vyy, St s)
        {
            if (SpeechBubble.Asking(this)) return;          // pyta czlowieka: nie skacze
            vx = vxx; vy = vyy;
            sup = null;
            SetState(s, 0, 1);
        }

        // ---------------------------------------------------- IPet
        public int CX { get { return CenterX; } }
        public int TopY { get { return (int)feet - h + ((st == St.Sit || st == St.Sleep) ? 8 : 5) * k; } }
        public bool Grounded { get { return onGround && st != St.Drag; } }
        public bool Alive { get { return !IsDisposed && Visible; } }
        public bool Dragged { get { return st == St.Drag; } }
        bool dropped, gentle, skyFall = true;
        public bool Dropped { get { return dropped; } }
        public IPet SupportMount { get { return sup != null && sup.Kind == Support.Pet ? sup.Mount : null; } }
        public void RunTowards(int d) { FaceTo(d); if (onGround) SetState(St.Run, 25, 50); }
        public void Cuddle() { if (onGround) SetState(St.Stand, 60, 110); }
        public bool JumpOnto(IPet other)
        {
            if (!onGround || other.TopY >= feet - 4 || feet - other.TopY > 110 * k) return false;
            JumpTo(other.CX, other.TopY);
            return true;
        }
        public int Feet { get { return (int)feet; } }
        public int BodyWidth { get { return w; } }
        public int Facing { get { return dir; } }
        public bool IsSheep { get { return true; } }
        public bool Sleeping { get { return st == St.Sleep; } }
        public bool Free
        {
            get { return onGround && (st == St.Walk || st == St.Run || st == St.Stand || st == St.Graze); }
        }
        public void FaceTo(int d) { if (d != 0) dir = d > 0 ? 1 : -1; }
        public void Greet() { Hop(0, -3.2 * k, St.Happy); }
        public void TurnAround() { dir = -dir; SetState(St.Walk, 40, 120); }
        public void HopOver(int d, int distance)
        {
            FaceTo(d);
            double g = G, v = 3.4 * k;
            double T = 2 * v / g;
            Hop(dir * distance / T, -v, St.Jump);
        }
        public void Startle(int away) { FaceTo(away); pendingRun = true; Hop(dir * 1.0 * k, -2.4 * k, St.Jump); }
        public void WalkTowards(int d) { FaceTo(d); SetState(St.Walk, 60, 160); }
        public void Doze() { if (onGround) SetState(St.Sleep, 300, 600); }
        double speedMul = 1;
        public void SetSpeed(double m) { speedMul = m; }
        public void BreakFree() { if (st != St.Drag) return; vx = (rnd.Next(2) * 2 - 1) * 2.0 * k; vy = -2.6 * k; dir = vx > 0 ? 1 : -1; SetState(St.Fall, 0, 1); }
        public void Eat() { if (onGround && st != St.Drag) SetState(St.Graze, 30, 40); }
        public bool Grazing { get { return onGround && st == St.Graze; } }
        public void Dizzy() { if (onGround) SetState(St.Sit, 40, 70); }
        public void KickMove() { if (onGround && st != St.Drag) Hop(dir * 1.2 * k, -2.2 * k, St.Jump); }
        public bool Play(string name)
        {
            if (!onGround || st == St.Drag) return false;
            switch (name)
            {
                case "sniff": case "eat": SetState(St.Graze, 30, 50); return true;
                case "look": case "wait": case "review": SetState(St.Stand, 40, 80); return true;
                case "stomp": case "wave": case "jump": case "dance": Hop(0, -2.6 * k, St.Happy); return true;
                case "curl": case "lie": SetState(St.Sit, 40, 80); return true;
                case "sleep": SetState(St.Sleep, 300, 600); return true;
            }
            return false;
        }
        public bool LeapTo(int cx, int top)
        {
            if (!onGround || top >= feet - 4 || feet - top > 110 * k) return false;
            JumpTo(cx, top);
            return true;
        }
        public void TestDrop() { dropped = true; feet = Screen.PrimaryScreen.Bounds.Top + h + 5; Location = new Point((int)x, (int)feet - h); StartFall(); }
        public Support Standing { get { return sup; } }
        public void Bop() { if (onGround && st != St.Drag) Hop(0, -2.0 * k, St.Happy); }

        public void PlaceAt(int cx, int feetY)
        {
            x = cx - w / 2.0; feet = feetY - 1;
            Location = new Point((int)x, (int)feet - h);
            Hop(0, -2.5 * k, St.Happy);
        }

        public void SetK(int nk)
        {
            if (nk == k) return;
            int cx = CenterX;
            k = nk; w = Sprites.W * k; h = Sprites.H * k;
            ClientSize = new Size(w, h);
            x = cx - w / 2.0;
            Location = new Point((int)Math.Round(x), (int)Math.Round(feet) - h);
        }
        public bool TryInteract(IPet other) { return false; }
        public override string ToString() { return "Owieczka@" + CenterX; }

        void Next()
        {
            if (st == St.Sit) { SetState(St.Sleep, 150, 400); return; }
            if (st == St.Sleep) { SetState(St.Stand, 20, 40); return; }
            if (sup != null && sup.Kind == Support.Pet && rnd.Next(100) < 40) { HopDown(); return; }   // zejdz z plecow kolegi
            double hgt = Ground2.Height01(CenterX, (int)feet);
            if (sup != null && sup.Kind != Support.Floor && hgt > 0.45 && rnd.Next(100) < (int)(hgt * 45)) { HopDown(); return; }
            if (rnd.Next(100) < (hgt > 0.6 ? 8 : 35) && TryLedgeJump()) return;
            int r = rnd.Next(100);
            if (r < 34) SetState(St.Walk, 75, 250);
            else if (r < 44) SetState(St.Run, 25, 70);
            else if (r < 56) SetState(St.Stand, 25, 75);
            else if (r < 69) SetState(St.Graze, 75, 150);
            else if (r < 77) SetState(St.Sit, 50, 100);
            else if (r < 87) { dir = -dir; SetState(St.Walk, 50, 150); }
            else if (r < 95) Jump(2.6);
            else { dir = -dir; SetState(St.Run, 20, 50); }
        }

        void UpdateFrame()
        {
            string n;
            switch (st)
            {
                case St.Walk: { int ph = (t / 3) % 4; n = ph == 0 ? "walkA" : ph == 2 ? "walkB" : "stand"; break; }
                case St.Run: n = (t / 2) % 2 == 0 ? "runA" : "runB"; break;
                case St.Stand: n = (t % 70) < 3 ? "blink" : "stand"; break;
                case St.Graze: n = (t / 5) % 2 == 0 ? "grazeA" : "grazeB"; break;
                case St.Sit: n = (t % 80) < 3 ? "lieBlink" : "lie"; break;
                case St.Sleep: n = (t / 12) % 2 == 0 ? "sleep1" : "sleep2"; break;
                case St.Jump: n = "jump"; break;
                case St.Happy: n = "happy"; break;
                case St.Drag: n = (t / 5) % 2 == 0 ? "dragA" : "dragB"; break;
                default: n = "fall"; break;
            }
            Bitmap b = Sprites.Get(n, dir, k);
            if (b != cur) { cur = b; Invalidate(); }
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

        public SheepApp(string[] args)
        {
            float dpi;
            using (var g = Graphics.FromHwnd(IntPtr.Zero)) dpi = g.DpiX;
            k = Math.Max(2, (int)Math.Round(3 * dpi / 96f));
            dpiFactor = dpi / 96.0;
            Sprites.K = k;

            var menu = new ContextMenuStrip();
            menu.Opening += (s, e) => FillTrayMenu(menu);
            FillTrayMenu(menu);

            tray = new NotifyIcon
            {
                Icon = Sprites.MakeIcon(),
                Text = "Owieczka i przyjaciele (dwuklik = nowa owieczka)",
                ContextMenuStrip = menu,
                Visible = true
            };
            tray.DoubleClick += (s, e) => Add();
            World.Pets = LivePets;
            EmoteBubble.K = Math.Max(2, k - 1);
            LedgeMap.Start();
            social = new Social(LivePets);
            social.Life.ScaleK = Math.Max(2, k - 1);
            Life.Host = this;
            if (Life.SavePath == null) Life.SavePath = Path.Combine(Application.StartupPath, "owieczka-pamiec.txt");
            Neon.Init(k);
            social.Life.Load();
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
            tray.Icon = Sprites.MakeIcon();          // wyglad owieczki z pamieci
            Lights.Init(k);
            if (Lights.MusicOnStart) XmasMusic.Set(true);
            int isn = Array.IndexOf(args, "--snieg");
            if (isn >= 0 && isn + 1 < args.Length) { int sl; if (int.TryParse(args[isn + 1], out sl)) SnowOverlay.Level = sl; }
            if (SnowOverlay.Level > 0) SnowOverlay.Set(SnowOverlay.Level);
            Life.TrayNote += s => { try { tray.ShowBalloonTip(4000, "Owieczka", s, ToolTipIcon.None); } catch (Exception) { } };
            if (Array.IndexOf(args, "--fajerwerki") >= 0) Fireworks.Show(10, 6);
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
                var names = new[] { "ask", "talk", "think", "nod", "headshake", "sad", "proud", "huff", "whisper", "listen", "gaze", "write", "hug", "kiss", "pee", "poop", "throw", "hit", "shy", "shake", "stink", "bury", "kick", "dance" };
                int ai = 0;
                var at = new Timer { Interval = 2500 };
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
            if (PetLook.IsPermanent("Owieczka")) Add();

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
            if (Array.IndexOf(args, "--ball") >= 0) social.Life.ThrowBall();
            if (Array.IndexOf(args, "--pilki") >= 0)          // test: 7 rzutow co 0,7 s (najstarsza znika przy siodmej)
            {
                int left = 7;
                var bt = new Timer { Interval = 700 };
                bt.Tick += (s, e) => { social.Life.ThrowBall(); if (--left <= 0) bt.Stop(); };
                bt.Start();
            }
            if (Array.IndexOf(args, "--droptest") >= 0)
            {
                int n = 0;
                var dt = new Timer { Interval = 10000 };
                dt.Tick += (s, e) =>
                {
                    var list = flock.Where(f => f is Sheep || (f is XmlPet && !((XmlPet)f).IsChild)).ToList();
                    if (list.Count == 0) return;
                    var f0 = list[n++ % list.Count];
                    bool own = Array.IndexOf(args, "--zejscie") >= 0 && n % 2 == 0;     // co drugi sam schodzi, zamiast byc zrzuconym
                    if (f0 is Sheep) ((Sheep)f0).TestDrop(); else ((XmlPet)f0).TestDrop(own);
                };
                dt.Start();
            }
            Social.Log("dzwiek systemu: " + AudioMeter.Peak().ToString("0.000"));
        }

        // ---- IPetHost: mlode, dorastanie, powrot zwierzakow z pamieci
        public IPet SpawnLike(IPet parent, int cx, int feet, bool baby)
        {
            if (flock.Count >= MaxPets) return null;
            if (parent is Sheep)
            {
                if (SheepCount >= MaxSheep) return null;
                var sh = new Sheep(this, baby ? Math.Max(2, k - 1) : k);
                Track(sh); sh.Show(); sh.PlaceAt(cx, feet);
                return sh;
            }
            var xp = parent as XmlPet;
            if (xp == null) return null;
            var p = new XmlPet(xp.Def, this, PetScale * (baby ? 0.6 : 1), false);
            p.SizeMul = baby ? 0.6 : 1;
            Track(p); p.Show(); p.PlaceAt(cx, feet);
            return p;
        }

        public void SetBaby(IPet pet, bool baby)
        {
            var sh = pet as Sheep;
            if (sh != null) { sh.SetK(baby ? Math.Max(2, k - 1) : k); return; }
            var xp = pet as XmlPet;
            if (xp != null) { xp.SizeMul = baby ? 0.6 : 1; xp.SetScale(PetScale * xp.SizeMul); }
        }

        public void SpawnKind(string kind)
        {
            if (kind == "Owieczka") { Add(); return; }
            foreach (var d in defs) if (d.DisplayName == kind) { AddPet(d); return; }
        }

        // ---- dla sterownika zwierzakow
        PetsController petsCtl;
        Bitmap sheepPrev, sheepPrevSrc;

        public List<string> Kinds()
        {
            var l = new List<string> { "Owieczka" };
            foreach (var d in defs) if (!l.Contains(d.DisplayName)) l.Add(d.DisplayName);
            return l;
        }

        public PetDef DefOf(string kind) { foreach (var d in defs) if (d.DisplayName == kind) return d; return null; }

        static string KindOf(IPet p) { var xp = p as XmlPet; return xp != null ? xp.Def.DisplayName : "Owieczka"; }

        public int CountOf(string kind) { int n = 0; foreach (var p in LivePets()) if (KindOf(p) == kind) n++; return n; }

        public void RemoveOne(string kind)
        {
            var l = LivePets();
            for (int i = l.Count - 1; i >= 0; i--) if (KindOf(l[i]) == kind) { ((Form)l[i]).Close(); return; }
        }

        public Bitmap Preview(string kind)
        {
            if (kind == "Owieczka")
            {
                var src = Sprites.Get("stand", 1, 3);           // grafika owieczki ma tlo magenta (klucz przezroczystosci)
                if (src != sheepPrevSrc)
                {
                    if (sheepPrev != null) sheepPrev.Dispose();
                    sheepPrev = (Bitmap)src.Clone();
                    sheepPrev.MakeTransparent(Color.Magenta);
                    sheepPrevSrc = src;
                }
                return sheepPrev;
            }
            var d = DefOf(kind);
            if (d == null || d.AnimList.Count == 0) return null;
            return d.GetFrame(d.AnimList[0].Frames[0], 1, false);
        }

        public void RefreshLooks()
        {
            Sprites.ClearCache();
            foreach (var d in defs) d.ClearFrames();
            foreach (var f in flock) { var xp = f as XmlPet; if (xp != null && !xp.IsDisposed) xp.Repaint(); }
        }

        public void ShowKindInfo(string kind)
        {
            var d = DefOf(kind);
            if (d != null) MessageBox.Show(d.InfoText(), d.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information);
            else MessageBox.Show("Owieczka – pierwszy zwierzak programu. Wygląd zmienisz w menu w zasobniku (Bela albo klasyczna).", "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Information);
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
            foreach (var p in LivePets()) { var sh = p as Sheep; if (sh != null) sh.GoSleep(); else if (p.Free) p.Doze(); }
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
                string[] poses = { "stand", "walkA", "runA", "grazeA", "lie", "sleep1", "jump", "happy", "fall", "dragA" };
                for (int i = 0; i < poses.Length; i++) g.DrawImage(Sprites.Get(poses[i], i % 2 == 0 ? 1 : -1, 3), i * cw + 8, 20);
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

        int SheepCount { get { int n = 0; foreach (var f in flock) if (f is Sheep) n++; return n; } }
        double PetScale { get { return Math.Round(sizePercent / 100.0 * dpiFactor, 2); } }

        void FillTrayMenu(ContextMenuStrip menu)
        {
            menu.Items.Clear();
            Action save = () => social.Life.Save(LivePets());
            menu.Font = Theme.XP ? new Font("Tahoma", 8.25f) : SystemFonts.MenuFont;

            // --- the two controllers, on top
            menu.Items.Add(new ToolStripMenuItem("Sterownik zwierzaków", null, (s, e) => ShowPetsController(!PetLook.ControllerShown)) { Checked = PetLook.ControllerShown, Font = new Font(menu.Font, FontStyle.Bold) });
            menu.Items.Add(new ToolStripMenuItem("Sterownik lampek", null, (s, e) => { Lights.ShowController(!Lights.ControllerShown, save); save(); }) { Checked = Lights.ControllerShown });
            menu.Items.Add(new ToolStripSeparator());

            // --- Pets
            var pets = new ToolStripMenuItem("Zwierzaki");
            pets.DropDownItems.Add("Dodaj owieczkę", null, (s, e) => Add());
            pets.DropDownItems.Add(new ToolStripMenuItem("Potrzeby zwierzaków…", null, (s, e) => { NeedsPanel.Saved = SaveAll; NeedsPanel.Toggle(); }) { Checked = NeedsPanel.IsOpen });
            var others = new ToolStripMenuItem("Inne zwierzaki (eSheep)");
            foreach (var d in defs)
            {
                var def = d;
                bool esheep = def.Path != null && def.Path.IndexOf("esheep", StringComparison.OrdinalIgnoreCase) >= 0;
                var it = new ToolStripMenuItem("Dodaj: " + def.DisplayName, null, (s, e) => AddPet(def));
                if (esheep) others.DropDownItems.Add(it); else pets.DropDownItems.Add(it);
            }
            if (others.DropDownItems.Count > 0) pets.DropDownItems.Add(others);
            pets.DropDownItems.Add("Wczytaj zwierzaka z pliku XML…", null, (s, e) => OpenXml());
            pets.DropDownItems.Add(new ToolStripSeparator());
            pets.DropDownItems.Add(new ToolStripMenuItem("Czapki Mikołaja dla wszystkich", null, (s, e) =>
            {
                bool on = Kinds().Exists(kk => !PetLook.HasHat(kk));
                foreach (var kk in Kinds()) PetLook.SetHat(kk, on);
                RefreshLooks(); SaveAll();
            }) { Checked = !Kinds().Exists(kk => !PetLook.HasHat(kk)) });
            var look = new ToolStripMenuItem("Wygląd owieczki");
            look.DropDownItems.Add(new ToolStripMenuItem("Bela (nowa)", null, (s, e) => { Sprites.Classic = false; tray.Icon = Sprites.MakeIcon(); save(); }) { Checked = !Sprites.Classic });
            look.DropDownItems.Add(new ToolStripMenuItem("Klasyczna (stara wersja)", null, (s, e) => { Sprites.Classic = true; tray.Icon = Sprites.MakeIcon(); save(); }) { Checked = Sprites.Classic });
            pets.DropDownItems.Add(look);
            var size = new ToolStripMenuItem("Rozmiar zwierzaków z XML");
            foreach (int p in new[] { 50, 75, 100, 150, 200, 300 })
            {
                int pc = p;
                size.DropDownItems.Add(new ToolStripMenuItem(pc + "%", null, (s, e) => SetSize(pc)) { Checked = pc == sizePercent });
            }
            pets.DropDownItems.Add(size);
            pets.DropDownItems.Add(new ToolStripSeparator());
            if (Life.DroppingCount > 0) pets.DropDownItems.Add("Sprzątnij kupki i kałuże (" + Life.DroppingCount + ")", null, (s, e) => Life.CleanAll());
            pets.DropDownItems.Add("Wszyscy spać", null, (s, e) => AllSleep());
            pets.DropDownItems.Add("Pobudka!", null, (s, e) => AllWake());
            pets.DropDownItems.Add("Usuń wszystkie zwierzaki", null, (s, e) => { foreach (var f in flock.ToArray()) f.Close(); });
            menu.Items.Add(pets);

            // --- Games
            var fun = new ToolStripMenuItem("Zabawy");
            fun.DropDownItems.Add("Rzuć jabłko", null, (s, e) => DropApple());
            fun.DropDownItems.Add("Rzuć piłkę", null, (s, e) => social.Life.ThrowBall());
            if (Ball.All.Count > 0) fun.DropDownItems.Add("Schowaj piłki", null, (s, e) => social.Life.HideBalls());
            fun.DropDownItems.Add(new ToolStripSeparator());
            fun.DropDownItems.Add(new ToolStripMenuItem("Bitwa na śnieżki (45 s)", null, (s, e) => SnowFight()) { Enabled = !SnowFightOn });
            fun.DropDownItems.Add("Pokaz fajerwerków", null, (s, e) => FireworksShow());
            fun.DropDownItems.Add("Deszcz jabłek (konkurs)", null, (s, e) => AppleRain());
            fun.DropDownItems.Add(new ToolStripMenuItem("Piłkarzyki", null, (s, e) => ToggleFootball()) { Checked = FootballOn });
            fun.DropDownItems.Add("Berek z kursorem (30 s)", null, (s, e) => CursorTag());
            fun.DropDownItems.Add(new ToolStripMenuItem("Wskaźnik laserowy", null, (s, e) => Life.SetLaser(!Life.LaserOn)) { Checked = Life.LaserOn });
            menu.Items.Add(fun);

            // --- Decorations
            var deco = new ToolStripMenuItem("Dekoracje");
            var lamp = new ToolStripMenuItem("Lampki choinkowe");
            lamp.DropDownItems.Add(new ToolStripMenuItem("Rozkładaj lampki (tryb edycji)…", null, (s, e) => Lights.Edit(() => social.Life.Save(LivePets()))));
            lamp.DropDownItems.Add(new ToolStripMenuItem("Automatyczna zmiana programów", null, (s, e) => { Lights.Auto = !Lights.Auto; Lights.ResetAuto(); social.Life.Save(LivePets()); }) { Checked = Lights.Auto });
            lamp.DropDownItems.Add(new ToolStripMenuItem("Chowaj lampki za oknami na wierzchu", null, (s, e) => { Lights.Occlude = !Lights.Occlude; Lights.Refresh(true); social.Life.Save(LivePets()); }) { Checked = Lights.Occlude });
            lamp.DropDownItems.Add(new ToolStripMenuItem("Świąteczna muzyka w tle", null, (s, e) => { XmasMusic.Set(!XmasMusic.Playing); social.Life.Save(LivePets()); }) { Checked = XmasMusic.Playing });
            {
                var snd = new ToolStripMenuItem("Brzmienia muzyki");
                string sfn = XmasMusic.SoundFontName;
                int cur = XmasMusic.Sound;
                if (sfn == null && cur <= 1) cur = 3;          // bez pliku .sf2 gra syntezator Windows
                for (int m = 0; m < 4; m++)
                {
                    int mode = m;
                    string label = m == 0 ? (sfn != null ? "Obecne (SoundFont: " + sfn + ")" : "Obecne (brak pliku .sf2 w folderze „brzmienia”)") : XmasMusic.SoundNames[m];
                    snd.DropDownItems.Add(new ToolStripMenuItem(label, null, (s, e) => { XmasMusic.SetSound(mode); social.Life.Save(LivePets()); })
                    { Checked = cur == m, Enabled = m >= 2 || sfn != null });
                }
                lamp.DropDownItems.Add(snd);
            }
            lamp.DropDownItems.Add(new ToolStripMenuItem("Lista utworów…", null, (s, e) => MusicList.Toggle(() => social.Life.Save(LivePets()))) { Checked = MusicList.IsOpen });
            lamp.DropDownItems.Add(new ToolStripMenuItem("Otwórz folder z muzyką…", null, (s, e) => { Directory.CreateDirectory(XmasMusic.Folder); Process.Start("explorer.exe", "\"" + XmasMusic.Folder + "\""); }));
            lamp.DropDownItems.Add(new ToolStripMenuItem("Pokazuj lampki", null, (s, e) => { Lights.SetShown(!Lights.Shown); social.Life.Save(LivePets()); }) { Checked = Lights.Shown });
            lamp.DropDownItems.Add(new ToolStripSeparator());
            lamp.DropDownItems.Add(Lights.StyleMenu("Rodzaj lampek (nowe sznury)", LightStyles.BulbNames, () => Lights.NewBulb, i => { Lights.NewBulb = i; social.Life.Save(LivePets()); }));
            lamp.DropDownItems.Add(Lights.StyleMenu("Rodzaj sznura (nowe sznury)", LightStyles.WireNames, () => Lights.NewWire, i => { Lights.NewWire = i; social.Life.Save(LivePets()); }));
            lamp.DropDownItems.Add(Lights.StyleMenu("Gęstość lampek (nowe sznury)", LightStyles.DensityNames, () => Lights.NewDensity, i => { Lights.NewDensity = i; social.Life.Save(LivePets()); }));
            lamp.DropDownItems.Add(Lights.StyleMenu("Poświata", LightStyles.GlowNames, () => LightStyles.GlowIdx, i => { LightStyles.GlowIdx = i; Lights.Refresh(true); social.Life.Save(LivePets()); }));
            lamp.DropDownItems.Add(new ToolStripMenuItem("Ustaw ten rodzaj na wszystkich sznurach", null, (s, e) => { Lights.ApplyToAll(); social.Life.Save(LivePets()); }) { Enabled = Lights.Strings.Count > 0 });
            lamp.DropDownItems.Add(new ToolStripSeparator());
            for (int i = 0; i < Lights.PatternNames.Length; i++)
            {
                int ii = i;
                lamp.DropDownItems.Add(new ToolStripMenuItem("Program: " + Lights.PatternNames[i], null, (s, e) => { Lights.Pattern = ii; Lights.ResetAuto(); Lights.Refresh(true); social.Life.Save(LivePets()); }) { Checked = Lights.Pattern == i });
            }
            lamp.DropDownItems.Add(new ToolStripSeparator());
            for (int i = 0; i < Lights.ThemeNames.Length; i++)
            {
                int ii = i;
                lamp.DropDownItems.Add(new ToolStripMenuItem("Kolory: " + Lights.ThemeNames[i], null, (s, e) => { Lights.Theme = ii; Lights.Refresh(true); social.Life.Save(LivePets()); }) { Checked = Lights.Theme == i });
            }
            lamp.DropDownItems.Add(new ToolStripSeparator());
            lamp.DropDownItems.Add(new ToolStripMenuItem("Zdejmij wszystkie lampki", null, (s, e) =>
            {
                if (Lights.Strings.Count == 0) return;
                if (MessageBox.Show("Zdjąć wszystkie sznury lampek (" + Lights.Strings.Count + ")?", "Lampki choinkowe", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
                Lights.ClearAll(); social.Life.Save(LivePets());
            }) { Enabled = Lights.Strings.Count > 0 });
            deco.DropDownItems.Add(lamp);
            var snow = new ToolStripMenuItem("Śnieg");
            for (int i = 0; i < SnowOverlay.LevelNames.Length; i++)
            {
                int ii = i;
                snow.DropDownItems.Add(new ToolStripMenuItem(SnowOverlay.LevelNames[i], null, (s, e) => { SnowOverlay.Set(ii); SaveAll(); }) { Checked = SnowOverlay.Level == i });
            }
            deco.DropDownItems.Add(snow);
            deco.DropDownItems.Add(new ToolStripMenuItem("Neonowe podświetlenie półek", null, (s, e) => { Neon.Set(!Neon.Enabled); save(); }) { Checked = Neon.Enabled });
            deco.DropDownItems.Add(new ToolStripMenuItem("Ledy na możliwych półkach", null, (s, e) => { Leds.Set(!Leds.Enabled); save(); }) { Checked = Leds.Enabled });
            menu.Items.Add(deco);

            // --- Settings
            var opt = new ToolStripMenuItem("Ustawienia");
            var ledges = new ToolStripMenuItem("Po czym chodzą");
            ledges.DropDownItems.Add(new ToolStripMenuItem("Pasek zadań i dół ekranu (zawsze)") { Checked = true, Enabled = false });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Okna (górne krawędzie)", null, (s, e) => { LedgeMap.UseWindows = !LedgeMap.UseWindows; save(); }) { Checked = LedgeMap.UseWindows });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Elementy programów (przyciski, paski, panele)", null, (s, e) => { LedgeMap.UseElements = !LedgeMap.UseElements; save(); }) { Checked = LedgeMap.UseElements });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Krawędzie wykryte na obrazie ekranu", null, (s, e) => { LedgeMap.SetVisual(!LedgeMap.UseVisual); save(); }) { Checked = LedgeMap.UseVisual });
            ledges.DropDownItems.Add(new ToolStripMenuItem("Kabel lampek choinkowych", null, (s, e) => { Lights.CableWalk = !Lights.CableWalk; save(); }) { Checked = Lights.CableWalk });
            opt.DropDownItems.Add(ledges);
            opt.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki rzucają śnieżkami, gdy pada", null, (s, e) => { Life.SnowballsAuto = !Life.SnowballsAuto; save(); }) { Checked = Life.SnowballsAuto });
            var soul = new ToolStripMenuItem("Dusza (pamięć, mowa, charakter)");
            soul.DropDownItems.Add(new ToolStripMenuItem("Włączona", null, (s, e) => { Life.SoulOn = !Life.SoulOn; save(); }) { Checked = Life.SoulOn });
            soul.DropDownItems.Add(new ToolStripSeparator());
            string[] talkNames = { "Cisza (nie mówią)", "Mówią tylko o ważnych sprawach", "Mówią zwyczajnie", "Gadatliwe" };
            for (int i = 0; i < talkNames.Length; i++)
            {
                int ti = i;
                soul.DropDownItems.Add(new ToolStripMenuItem(talkNames[i], null, (s, e) => { Life.Talk = ti; save(); }) { Checked = Life.Talk == i });
            }
            soul.DropDownItems.Add(new ToolStripSeparator());
            soul.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki patrzą na Twój ekran (program, tytuł okna, treść strony)", null, (s, e) => { Life.WatchApps = !Life.WatchApps; save(); }) { Checked = Life.WatchApps });
            var arch = social == null ? new List<string>() : social.Life.Archived();
            if (arch.Count > 0)
            {
                var back = new ToolStripMenuItem("Przywróć z archiwum");
                foreach (var an in arch) { string name = an; back.DropDownItems.Add(name, null, (s, e) => social.Life.Restore(name)); }
                soul.DropDownItems.Add(back);
            }
            opt.DropDownItems.Add(soul);
            opt.DropDownItems.Add(new ToolStripMenuItem("Tuptuś realistyczny (odznacz = rysunkowy); zmiana uruchamia program ponownie", null, (s, e) =>
            {
                Life.TuptusFoto = !Life.TuptusFoto; save();
                try { System.Diagnostics.Process.Start(Application.ExecutablePath, "--po-zmianie"); } catch { }
                Quit();
            }) { Checked = Life.TuptusFoto });
            opt.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki mają potrzeby (głód, nuda, zimno, czystość)", null, (s, e) => { Life.NeedsOn = !Life.NeedsOn; save(); }) { Checked = Life.NeedsOn });
            var care = new ToolStripMenuItem("Potrzeby zaspokajają same (odznacz = z Twoją pomocą)");
            string[] careNames = { "Głód", "Nuda", "Zimno", "Czystość" };
            for (int i = 0; i < careNames.Length; i++)
            {
                int ci = i;
                care.DropDownItems.Add(new ToolStripMenuItem(careNames[i], null, (s, e) => { Life.SelfCare[ci] = !Life.SelfCare[ci]; save(); }) { Checked = Life.SelfCare[i] });
            }
            opt.DropDownItems.Add(care);
            var things = new ToolStripMenuItem("Rzeczy dla zwierzaków");
            string[] thingNames = { "Miska z karmą", "Kocyk", "Ognisko", "Balia z wodą", "Choinka do ubrania", "Domek do zbudowania", "Skrzynia na skarby" };
            for (int i = 0; i < thingNames.Length; i++)
            {
                string kind = Life.PropKinds[i];
                things.DropDownItems.Add(new ToolStripMenuItem(thingNames[i], null, (s, e) => { social.Life.ToggleProp(kind); save(); }) { Checked = Life.HasProp(kind) });
            }
            opt.DropDownItems.Add(things);
            opt.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki robią potrzeby (siku, kupa)", null, (s, e) => { Life.PottyOn = !Life.PottyOn; save(); }) { Checked = Life.PottyOn });
            opt.DropDownItems.Add(new ToolStripMenuItem("Zwierzaki mogą bawić się lampkami", null, (s, e) => { Lights.PetsPlay = !Lights.PetsPlay; save(); }) { Checked = Lights.PetsPlay });
            opt.DropDownItems.Add(new ToolStripMenuItem("Dźwięk fajerwerków", null, (s, e) => { Fireworks.SoundOn = !Fireworks.SoundOn; save(); }) { Checked = Fireworks.SoundOn });
            var winLook = new ToolStripMenuItem("Wygląd okien");
            for (int i = 0; i < Theme.Names.Length; i++)
            {
                int st = i;
                winLook.DropDownItems.Add(new ToolStripMenuItem(Theme.Names[i], null, (s, e) => { Theme.Set(st); save(); }) { Checked = Theme.Style == i });
            }
            opt.DropDownItems.Add(winLook);
            opt.DropDownItems.Add(new ToolStripSeparator());
            opt.DropDownItems.Add(new ToolStripMenuItem("Uruchamiaj razem z Windows", null, (s, e) => SetAutostart(!Autostart)) { Checked = Autostart });
            opt.DropDownItems.Add("Otwórz folder programu", null, (s, e) => Process.Start("explorer.exe", "\"" + Application.StartupPath + "\""));
            menu.Items.Add(opt);

            menu.Items.Add(new ToolStripSeparator());
            menu.Items.Add("Zamknij", null, (s, e) => Quit());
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

        public void Add()
        {
            if (SheepCount >= MaxSheep || flock.Count >= MaxPets) return;
            var sh = new Sheep(this, k);
            Track(sh);
            sh.Show();
        }

        public void AddPet(PetDef def)
        {
            if (flock.Count >= MaxPets) return;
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

        public void Quit()
        {
            social.Life.Save(LivePets());
            social.Life.SoulSave();
            Life.Quitting = true;
            XmasMusic.Shutdown();
            tray.Visible = false;
            tray.Dispose();
            foreach (var f in flock.ToArray()) f.Close();
            ExitThread();
        }

        void AddLifeItems(ContextMenuStrip m, IPet p)
        {
            var who = new ToolStripMenuItem("O mnie…", null, (s, e) =>
            {
                var t = social.Life.Of(p);
                MessageBox.Show(t.Describe() + "\r\n\r\nZnajomi:\r\n" + social.Life.Friends(p, LivePets()),
                    t.Name + " (" + Life.Kind(p) + ")", MessageBoxButtons.OK, MessageBoxIcon.Information);
            });
            m.Items.Add(who);
            if (Life.SoulOn)
            {
                m.Items.Add("Dusza…", null, (s, e) => SoulWindow.Open(social.Life, p));
                var talk = new ToolStripMenuItem("Zapytaj");
                foreach (var it in Life.AskItems) { string key = it[0]; talk.DropDownItems.Add(it[1], null, (s, e) => social.Life.AskPet(p, key)); }
                m.Items.Add(talk);
            }
            m.Opening += (s, e) => { var t = social.Life.Of(p); who.Text = "O mnie: " + t.Name + " – " + t.Label + ", " + t.Mood; };
            m.Items.Add("Daj jabłko", null, (s, e) => social.Life.DropApple(p.CX + p.Facing * p.BodyWidth));
            m.Items.Add(new ToolStripSeparator());
        }

        public ContextMenuStrip BuildSheepMenu(Sheep sh)
        {
            var m = new ContextMenuStrip();
            m.Items.Add("Nowa owieczka", null, (s, e) => Add());
            AddLifeItems(m, sh);
            m.Items.Add("Idź spać", null, (s, e) => sh.GoSleep());
            m.Items.Add("Obudź się", null, (s, e) => sh.WakeUp());
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Usuń tę owieczkę", null, (s, e) => sh.Close());
            m.Items.Add("Zamknij wszystkie", null, (s, e) => Quit());
            return m;
        }

        public ContextMenuStrip BuildPetMenu(XmlPet p)
        {
            var m = new ContextMenuStrip();
            m.Items.Add("Jeszcze jeden: " + p.Def.DisplayName, null, (s, e) => AddPet(p.Def));
            m.Items.Add("Nowa owieczka", null, (s, e) => Add());
            AddLifeItems(m, p);
            if (p.Def.HasScarf)
            {
                var sc = new ToolStripMenuItem("Kolor szalika");
                for (int i = 0; i < PetDef.ScarfNames.Length; i++)
                {
                    int ii = i;
                    sc.DropDownItems.Add(new ToolStripMenuItem(PetDef.ScarfNames[i], null, (s, e) => { p.Def.SetScarf(ii); p.Repaint(); social.Life.Save(LivePets()); })
                        { Checked = p.Def.Scarf == i });
                }
                m.Items.Add(sc);
            }
            m.Items.Add("Informacje o pliku", null, (s, e) =>
                MessageBox.Show(p.Def.InfoText(), p.Def.DisplayName, MessageBoxButtons.OK, MessageBoxIcon.Information));
            m.Items.Add(new ToolStripSeparator());
            m.Items.Add("Usuń tego zwierzaka", null, (s, e) => p.Close());
            m.Items.Add("Zamknij wszystkie", null, (s, e) => Quit());
            return m;
        }
    }

    static class Program
    {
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
            if (Array.IndexOf(args, "--fast") >= 0) { Life.Fast = true; Life.GrowMs = 60000; }
            if (Array.IndexOf(args, "--visual") >= 0) LedgeMap.UseVisual = true;
            if (Array.IndexOf(args, "--elements") >= 0) LedgeMap.UseElements = true;
            if (Array.IndexOf(args, "--log") >= 0) Social.LogPath = Path.Combine(Application.StartupPath, "owieczka-log.txt");
            if (args.Length == 2 && args[0] == "--ikona") { using (var f = File.Create(args[1])) Sprites.MakeIcon().Save(f); return; }
            if (args.Length == 2 && args[0] == "--lampki-arkusz") { Lights.Scale = 1; Lights.SaveSheet(args[1]); return; }
            if (args.Length == 3 && args[0] == "--sheet" && args[2] == "--classic") Sprites.Classic = true;
            if (args.Length >= 2 && args[0] == "--sheet")
            {
                Sprites.SaveSheet(args[1]);
                return;
            }
            AppDomain.CurrentDomain.UnhandledException += (o, e) => { try { File.AppendAllText(Path.Combine(Application.StartupPath, "owieczka-blad.txt"), DateTime.Now + "\r\n" + e.ExceptionObject + "\r\n\r\n"); } catch (Exception) { } };
            Native.SetProcessDPIAware();
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new SheepApp(args));
        }
    }
}


