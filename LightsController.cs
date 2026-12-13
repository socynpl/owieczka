// Sterownik lampek: male okienko na ekranie (jak pilot do prawdziwych lampek choinkowych).
// Program migania z podgladem na zywo, wl./wyl., tryb auto, kolory, tempo, jasnosc, rozwieszanie.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Owieczka
{
    class LightsController : Form
    {
        class Btn { public string Id; public RectangleF R; public Action Do; }

        readonly Action save;
        readonly List<Btn> btns = new List<Btn>();
        readonly float u;
        RectangleF display;
        string hover, pressed;
        float seekX = -1;       // gdzie jest myszka przy przeciaganiu paska odtwarzania
        bool dragging; Point dragOff;

        const int BW = 330, BH = 444;

        public LightsController(Action save)
        {
            this.save = save;
            u = Lights.Scale;
            Text = "Sterownik lampek";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            ClientSize = new Size((int)(BW * u), (int)(BH * u));
            var wa = Screen.PrimaryScreen.WorkingArea;
            Point p = Lights.ControllerPos;
            if (p.X == int.MinValue || !SystemInformation.VirtualScreen.Contains(new Point(p.X + 40, p.Y + 20)))
                p = new Point(wa.Right - Width - 24, wa.Bottom - Height - 24);
            var area = Screen.FromPoint(new Point(p.X + 40, p.Y + 20)).WorkingArea;      // caly sterownik na ekranie
            p = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, p.X)), Math.Max(area.Top, Math.Min(area.Bottom - Height, p.Y)));
            Location = p;
            ApplyTheme();
            Theme.Changed += ApplyTheme;
            Build();
        }

        void ApplyTheme()
        {
            if (IsDisposed) return;
            BackColor = Theme.XP ? Theme.Face : Color.FromArgb(34, 26, 40);
            var old = Region;
            if (Theme.XP) Region = Theme.WindowRegion(Width, Height, u);
            else using (var path = Round(new RectangleF(0, 0, Width, Height), 14 * u)) Region = new Region(path);
            if (old != null) old.Dispose();
            Invalidate();
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { Theme.Changed -= ApplyTheme; base.OnFormClosed(e); }

        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x8; return cp; }   // TOOLWINDOW | NOACTIVATE | TOPMOST
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        void Changed() { Lights.Refresh(true); Invalidate(); save(); }

        void Build()
        {
            btns.Clear();
            Func<float, float, float, float, RectangleF> R = (x, y, w, h) => new RectangleF(x * u, y * u, w * u, h * u);
            btns.Add(new Btn { Id = "close", R = R(BW - 34, 6, 26, 24), Do = () => { Lights.ShowController(false, save); save(); } });
            display = R(50, 40, 230, 92);
            btns.Add(new Btn { Id = "prev", R = R(14, 62, 30, 48), Do = () => { Lights.Pattern = (Lights.Pattern + Lights.PatternNames.Length - 1) % Lights.PatternNames.Length; Lights.ResetAuto(); Changed(); } });
            btns.Add(new Btn { Id = "next", R = R(286, 62, 30, 48), Do = () => { Lights.Pattern = (Lights.Pattern + 1) % Lights.PatternNames.Length; Lights.ResetAuto(); Changed(); } });
            btns.Add(new Btn { Id = "power", R = R(14, 142, 96, 32), Do = () => { Lights.SetShown(!Lights.Shown); Changed(); } });
            btns.Add(new Btn { Id = "auto", R = R(117, 142, 96, 32), Do = () => { Lights.Auto = !Lights.Auto; Lights.ResetAuto(); Changed(); } });
            btns.Add(new Btn { Id = "edit", R = R(220, 142, 96, 32), Do = () => Lights.Edit(save) });
            for (int i = 0; i < 4; i++)
            {
                int ii = i;
                btns.Add(new Btn { Id = "theme" + i, R = R(78 + i * 60, 184, 54, 24), Do = () => { Lights.Theme = ii; Changed(); } });
            }
            btns.Add(new Btn { Id = "slow", R = R(64, 220, 22, 22), Do = () => { Lights.SpeedIdx = Math.Max(0, Lights.SpeedIdx - 1); Changed(); } });
            btns.Add(new Btn { Id = "fast", R = R(140, 220, 22, 22), Do = () => { Lights.SpeedIdx = Math.Min(Lights.Speeds.Length - 1, Lights.SpeedIdx + 1); Changed(); } });
            btns.Add(new Btn { Id = "dim", R = R(234, 220, 22, 22), Do = () => { Lights.Brightness = Math.Max(30, Lights.Brightness - 10); Changed(); } });
            btns.Add(new Btn { Id = "bright", R = R(294, 220, 22, 22), Do = () => { Lights.Brightness = Math.Min(100, Lights.Brightness + 10); Changed(); } });
            int nb = LightStyles.BulbNames.Length, nw = LightStyles.WireNames.Length;
            btns.Add(new Btn { Id = "mplay", R = R(72, 276, 22, 22), Do = () => { XmasMusic.Set(!XmasMusic.Playing); Changed(); } });
            btns.Add(new Btn { Id = "mnext", R = R(294, 276, 22, 22), Do = () => { XmasMusic.Next(1); Changed(); } });
            btns.Add(new Btn { Id = "mlist", R = R(14, 276, 54, 22), Do = () => { MusicList.Toggle(save); Invalidate(); } });
            btns.Add(new Btn { Id = "mseek", R = R(100, 289, 190, 15), Do = () => { } });      // pasek odtwarzania: przewijanie myszka
            btns.Add(new Btn { Id = "gdim", R = R(72, 248, 22, 22), Do = () => { LightStyles.GlowIdx = Math.Max(0, LightStyles.GlowIdx - 1); Changed(); } });
            btns.Add(new Btn { Id = "gmore", R = R(140, 248, 22, 22), Do = () => { LightStyles.GlowIdx = Math.Min(LightStyles.GlowNames.Length - 1, LightStyles.GlowIdx + 1); Changed(); } });
            int nd = LightStyles.Density.Length;
            btns.Add(new Btn { Id = "dprev", R = R(84, 376, 22, 22), Do = () => { Lights.NewDensity = Math.Max(0, Lights.NewDensity - 1); Changed(); } });
            btns.Add(new Btn { Id = "dnext", R = R(294, 376, 22, 22), Do = () => { Lights.NewDensity = Math.Min(nd - 1, Lights.NewDensity + 1); Changed(); } });
            btns.Add(new Btn { Id = "bprev", R = R(84, 320, 22, 22), Do = () => { Lights.NewBulb = (Lights.NewBulb + nb - 1) % nb; Changed(); } });
            btns.Add(new Btn { Id = "bnext", R = R(294, 320, 22, 22), Do = () => { Lights.NewBulb = (Lights.NewBulb + 1) % nb; Changed(); } });
            btns.Add(new Btn { Id = "wprev", R = R(84, 348, 22, 22), Do = () => { Lights.NewWire = (Lights.NewWire + nw - 1) % nw; Changed(); } });
            btns.Add(new Btn { Id = "wnext", R = R(294, 348, 22, 22), Do = () => { Lights.NewWire = (Lights.NewWire + 1) % nw; Changed(); } });
            btns.Add(new Btn { Id = "all", R = R(226, 406, 90, 28), Do = () => { Lights.ApplyToAll(); Changed(); } });
        }

        public void Tick()
        {
            Invalidate(Rectangle.Ceiling(display));
            Invalidate(new Rectangle(0, (int)(400 * u), (int)(220 * u), (int)(42 * u)));   // podglad nowych sznurow
        }

        // ------------------------------------------------------------ rysowanie
        static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        Btn Find(string id) { return btns.Find(b => b.Id == id); }

        void Button(Graphics g, string id, bool on, Color onColor)
        {
            var b = Find(id);
            if (Theme.XP) { Theme.Button(g, b.R, u, on, onColor, true, hover == id, pressed == id); return; }
            Color c = on ? onColor : Color.FromArgb(62, 50, 72);
            if (hover == id) c = Mix(c, Color.White, 0.15f);
            if (pressed == id) c = Mix(c, Color.Black, 0.25f);
            using (var path = Round(b.R, 7 * u))
            {
                using (var br = new SolidBrush(c)) g.FillPath(br, path);
                using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255), 1)) g.DrawPath(pen, path);
            }
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        void Label(Graphics g, string s, RectangleF r, Font f, Color c, StringAlignment h)
        {
            using (var br = new SolidBrush(c))
            using (var sf = new StringFormat { Alignment = h, LineAlignment = StringAlignment.Center })
                g.DrawString(s, f, br, r, sf);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var white = Theme.XP ? Theme.Text : Color.FromArgb(255, 245, 236, 250);
            var dim = Theme.XP ? Theme.Dim : Color.FromArgb(255, 170, 155, 185);
            var off = Theme.XP ? Theme.Disabled : dim;
            using (var fTitle = new Font(Theme.FontName, 10f * u, FontStyle.Bold))
            using (var fSmall = new Font(Theme.FontName, (Theme.XP ? 7.2f : 7.5f) * u, FontStyle.Bold))
            using (var fBig = new Font("Segoe UI", 15f * u, FontStyle.Bold))
            using (var fBtn = new Font(Theme.FontName, 8f * u + (Theme.XP ? 0 : 0.5f * u), Theme.XP ? FontStyle.Regular : FontStyle.Bold))
            {
                // obramowanie i pasek tytulu
                if (Theme.XP) Theme.DrawWindow(g, Width, Height, u, "Sterownik lampek", 62 * u, Find("close").R, hover == "close", pressed == "close");
                else
                using (var path = Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 14 * u))
                using (var pen = new Pen(Color.FromArgb(255, 255, 80, 200), 1.5f * u)) g.DrawPath(pen, path);
                var pal0 = new[] { Color.FromArgb(235, 45, 45), Color.FromArgb(40, 190, 70), Color.FromArgb(250, 200, 40), Color.FromArgb(45, 110, 245) };
                for (int i = 0; i < 4; i++)                                   // mini lampki przy tytule
                    Lights.DrawBulb(g, (18 + i * 10) * u, 8 * u, pal0[i], Lights.Level(Lights.Pattern, i, 4, Lights.Clock), u * 0.85f);
                if (!Theme.XP)
                {
                Label(g, "Sterownik lampek", new RectangleF(62 * u, 4 * u, 200 * u, 28 * u), fTitle, white, StringAlignment.Near);
                Button(g, "close", false, Color.Empty);
                }
                var cb = Find("close").R;
                if (!Theme.XP)
                using (var pen = new Pen(white, 1.6f * u))
                {
                    float m = 8 * u;
                    g.DrawLine(pen, cb.Left + m, cb.Top + m - 1, cb.Right - m, cb.Bottom - m + 1);
                    g.DrawLine(pen, cb.Right - m, cb.Top + m - 1, cb.Left + m, cb.Bottom - m + 1);
                }

                // wyswietlacz programu z podgladem
                using (var path = Round(display, 9 * u))
                {
                    using (var br = new SolidBrush(Color.FromArgb(255, 14, 30, 24))) g.FillPath(br, path);
                    using (var pen = new Pen(Color.FromArgb(255, 60, 110, 80), 1.2f * u)) g.DrawPath(pen, path);
                }
                var lcd = Lights.Shown ? Color.FromArgb(255, 150, 255, 180) : Color.FromArgb(255, 70, 110, 85);
                Label(g, "PROGRAM " + (Lights.Pattern + 1) + "/" + Lights.PatternNames.Length,
                    new RectangleF(display.Left + 10 * u, display.Top + 4 * u, 150 * u, 18 * u), fSmall, lcd, StringAlignment.Near);
                if (Lights.Auto)
                    Label(g, "AUTO", new RectangleF(display.Right - 70 * u, display.Top + 4 * u, 60 * u, 18 * u), fSmall, Color.FromArgb(255, 255, 200, 90), StringAlignment.Far);
                Label(g, Lights.Shown ? Lights.PatternNames[Lights.Pattern] : "WYŁĄCZONE",
                    new RectangleF(display.Left, display.Top + 18 * u, display.Width, 34 * u), fBig, lcd, StringAlignment.Center);
                var pal = Lights.Palette();
                int n = 11;
                float step = (display.Width - 30 * u) / (n - 1);
                using (var pen = new Pen(Color.FromArgb(255, 40, 80, 50), 1.4f * u))
                {
                    var pts = new PointF[n];
                    for (int i = 0; i < n; i++)
                    {
                        float x = display.Left + 15 * u + i * step;
                        pts[i] = new PointF(x, display.Top + 60 * u + (float)Math.Sin(i * Math.PI / (n - 1) * 2) * 2 * u);
                    }
                    g.DrawCurve(pen, pts);
                    for (int i = 0; i < n; i++)
                        Lights.DrawBulb(g, pts[i].X, pts[i].Y, pal[i % pal.Length], Lights.Shown ? Lights.Level(i, n) : 0.05f, u * 0.95f);
                }

                // poprzedni / nastepny program
                foreach (var id in new[] { "prev", "next" })
                {
                    Button(g, id, false, Color.Empty);
                    var r = Find(id).R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, a = 6 * u, dir = id == "prev" ? -1 : 1;
                    using (var br = new SolidBrush(white))
                        g.FillPolygon(br, new[] { new PointF(cx + dir * a, cy), new PointF(cx - dir * a * 0.7f, cy - a), new PointF(cx - dir * a * 0.7f, cy + a) });
                }

                // wl./wyl., auto, rozwies
                Button(g, "power", Lights.Shown, Color.FromArgb(255, 40, 150, 80));
                var pr = Find("power").R;
                using (var pen = new Pen(white, 1.8f * u))
                {
                    float r = 6 * u, cx = pr.Left + 18 * u, cy = pr.Top + pr.Height / 2;
                    g.DrawArc(pen, cx - r, cy - r, 2 * r, 2 * r, -60, 300);
                    g.DrawLine(pen, cx, cy - r - 2 * u, cx, cy - 1 * u);
                }
                Label(g, Lights.Shown ? "Włączone" : "Wyłączone", new RectangleF(pr.Left + 28 * u, pr.Top, pr.Width - 30 * u, pr.Height), fBtn, white, StringAlignment.Near);
                Button(g, "auto", Lights.Auto, Color.FromArgb(255, 190, 120, 30));
                Label(g, "Auto (co " + Lights.AutoSeconds + " s)", Find("auto").R, fBtn, white, StringAlignment.Center);
                Button(g, "edit", Lights.Editor != null, Color.FromArgb(255, 200, 50, 140));
                Label(g, "Rozwieś…", Find("edit").R, fBtn, white, StringAlignment.Center);

                // kolory
                Label(g, "Kolory", new RectangleF(14 * u, 184 * u, 64 * u, 24 * u), fBtn, dim, StringAlignment.Near);
                int keep = Lights.Theme;
                for (int i = 0; i < 4; i++)
                {
                    Button(g, "theme" + i, i == keep, Color.FromArgb(255, 110, 70, 130));
                    var r = Find("theme" + i).R;
                    Lights.Theme = i;
                    var tp = Lights.Palette();
                    for (int j = 0; j < 3; j++)
                        using (var br = new SolidBrush(tp[j % tp.Length]))
                            g.FillEllipse(br, r.Left + (9 + j * 14) * u, r.Top + 7 * u, 9 * u, 10 * u);
                }
                Lights.Theme = keep;

                // tempo i jasnosc
                Label(g, "Tempo", new RectangleF(14 * u, 220 * u, 50 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                Label(g, "Jasność", new RectangleF(176 * u, 220 * u, 58 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                foreach (var id in new[] { "slow", "fast", "dim", "bright" })
                {
                    Button(g, id, false, Color.Empty);
                    var r = Find(id).R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
                    using (var pen = new Pen(white, 1.8f * u))
                    {
                        g.DrawLine(pen, cx - 5 * u, cy, cx + 5 * u, cy);
                        if (id == "fast" || id == "bright") g.DrawLine(pen, cx, cy - 5 * u, cx, cy + 5 * u);
                    }
                }
                Bar(g, new RectangleF(90 * u, 227 * u, 46 * u, 8 * u), (Lights.SpeedIdx + 1f) / Lights.Speeds.Length);

                // rodzaj lampek i sznura dla nowych sznurow, z podgladem
                // sila poswiaty
                Label(g, "Poświata", new RectangleF(14 * u, 248 * u, 60 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                foreach (var id in new[] { "gdim", "gmore" })
                {
                    Button(g, id, false, Color.Empty);
                    var r = Find(id).R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
                    using (var pen = new Pen(white, 1.8f * u))
                    {
                        g.DrawLine(pen, cx - 5 * u, cy, cx + 5 * u, cy);
                        if (id == "gmore") g.DrawLine(pen, cx, cy - 5 * u, cx, cy + 5 * u);
                    }
                }
                Bar(g, new RectangleF(98 * u, 255 * u, 38 * u, 8 * u), LightStyles.GlowIdx / (float)(LightStyles.GlowNames.Length - 1));
                Label(g, LightStyles.GlowNames[LightStyles.GlowIdx], new RectangleF(170 * u, 248 * u, 140 * u, 22 * u), fBtn, white, StringAlignment.Near);

                // muzyka swiateczna (pliki .mid z folderu "muzyka")
                Button(g, "mlist", MusicList.IsOpen, Color.FromArgb(255, 110, 70, 130));
                Label(g, "♪ Lista", Find("mlist").R, fSmall, white, StringAlignment.Center);
                Button(g, "mplay", XmasMusic.Playing, Color.FromArgb(255, 40, 150, 80));
                {
                    var r = Find("mplay").R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, a2 = 5 * u;
                    using (var br = new SolidBrush(white))
                        if (XmasMusic.Playing) g.FillRectangle(br, cx - a2 * 0.8f, cy - a2 * 0.8f, a2 * 1.6f, a2 * 1.6f);
                        else g.FillPolygon(br, new[] { new PointF(cx + a2, cy), new PointF(cx - a2 * 0.7f, cy - a2), new PointF(cx - a2 * 0.7f, cy + a2) });
                }
                Button(g, "mnext", false, Color.Empty);
                {
                    var r = Find("mnext").R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, a2 = 4 * u;
                    using (var br = new SolidBrush(white))
                    {
                        g.FillPolygon(br, new[] { new PointF(cx + a2 * 0.6f, cy), new PointF(cx - a2, cy - a2), new PointF(cx - a2, cy + a2) });
                        g.FillRectangle(br, cx + a2 * 0.6f, cy - a2, 1.6f * u, a2 * 2);
                    }
                }
                if (XmasMusic.Count == 0) XmasMusic.Scan();
                bool timed = XmasMusic.Playing && !XmasMusic.Loading && XmasMusic.LengthMs > 0;
                using (var sfT = new StringFormat { Alignment = StringAlignment.Near, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                using (var brT = new SolidBrush(XmasMusic.Count == 0 ? off : white))
                    g.DrawString((XmasMusic.Playing ? "♪ " : "") + XmasMusic.Title, fBtn, brT, new RectangleF(100 * u, 274 * u, (timed || XmasMusic.Loading ? 120 : 190) * u, 20 * u), sfT);
                if (XmasMusic.Playing && XmasMusic.Loading)
                    Label(g, "wczytuję…", new RectangleF(218 * u, 274 * u, 74 * u, 20 * u), fSmall, dim, StringAlignment.Far);
                if (timed)
                {
                    var br2 = new RectangleF(100 * u, 295 * u, 190 * u, 5 * u);
                    bool seeking = pressed == "mseek" && seekX >= 0;
                    float frac = seeking ? Math.Max(0, Math.Min(1, (seekX - br2.Left) / br2.Width)) : XmasMusic.PositionMs / (float)XmasMusic.LengthMs;
                    int shownMs = seeking ? (int)(frac * XmasMusic.LengthMs) : XmasMusic.PositionMs;
                    Label(g, XmasMusic.Fmt(shownMs) + " / " + XmasMusic.Fmt(XmasMusic.LengthMs),
                        new RectangleF(218 * u, 274 * u, 74 * u, 20 * u), fSmall, seeking ? white : dim, StringAlignment.Far);
                    Bar(g, br2, frac);
                    if (hover == "mseek" || seeking)        // uchwyt: mozna kliknac albo przeciagnac
                    {
                        float kx = br2.Left + frac * br2.Width, ky = br2.Top + br2.Height / 2, kr = 5 * u;
                        using (var kb = new SolidBrush(Theme.XP ? Color.White : Color.FromArgb(255, 255, 160, 225))) g.FillEllipse(kb, kx - kr, ky - kr, 2 * kr, 2 * kr);
                        using (var kp = new Pen(Theme.XP ? Color.FromArgb(0, 60, 116) : Color.White, 1.2f * u)) g.DrawEllipse(kp, kx - kr, ky - kr, 2 * kr, 2 * kr);
                    }
                }

                if (Theme.XP) Theme.Separator(g, 14 * u, (BW - 14) * u, 307 * u);
                else using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1)) g.DrawLine(pen, 14 * u, 307 * u, (BW - 14) * u, 307 * u);
                Label(g, "Nowe sznury", new RectangleF(14 * u, 308 * u, 120 * u, 12 * u), fSmall, dim, StringAlignment.Near);
                Label(g, "Lampki", new RectangleF(14 * u, 320 * u, 66 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                Label(g, "Sznur", new RectangleF(14 * u, 348 * u, 66 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                Label(g, "Gęstość", new RectangleF(14 * u, 376 * u, 66 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                Label(g, LightStyles.BulbNames[Lights.NewBulb], new RectangleF(108 * u, 320 * u, 184 * u, 22 * u), fBtn, white, StringAlignment.Center);
                Label(g, LightStyles.WireNames[Lights.NewWire], new RectangleF(108 * u, 348 * u, 184 * u, 22 * u), fBtn, white, StringAlignment.Center);
                Label(g, LightStyles.DensityNames[Lights.NewDensity], new RectangleF(108 * u, 376 * u, 184 * u, 22 * u), fBtn, white, StringAlignment.Center);
                foreach (var id in new[] { "bprev", "bnext", "wprev", "wnext", "dprev", "dnext" })
                {
                    Button(g, id, false, Color.Empty);
                    var r = Find(id).R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, a = 4.5f * u, dir = id.EndsWith("prev") ? -1 : 1;
                    using (var br = new SolidBrush(white))
                        g.FillPolygon(br, new[] { new PointF(cx + dir * a, cy), new PointF(cx - dir * a * 0.7f, cy - a), new PointF(cx - dir * a * 0.7f, cy + a) });
                }
                var prev = new RectangleF(14 * u, 402 * u, 200 * u, 38 * u);
                var oldClip = g.Clip;
                g.SetClip(prev);
                Lights.DrawSample(g, new RectangleF(prev.Left + 4 * u, prev.Top - 2 * u, prev.Width - 8 * u, 24 * u), Lights.NewBulb, Lights.NewWire, u * 0.8f, Lights.Shown, LightStyles.Density[Lights.NewDensity]);
                g.Clip = oldClip;
                Button(g, "all", false, Color.Empty);
                Label(g, "Na wszystkie", Find("all").R, fBtn, white, StringAlignment.Center);
                Bar(g, new RectangleF(260 * u, 227 * u, 30 * u, 8 * u), (Lights.Brightness - 20f) / 80f);
            }
        }

        void Bar(Graphics g, RectangleF r, float v)
        {
            if (Theme.XP) { Theme.Bar(g, r, v, u); return; }
            using (var path = Round(r, r.Height / 2))
            using (var br = new SolidBrush(Color.FromArgb(255, 20, 14, 26))) g.FillPath(br, path);
            var f = new RectangleF(r.Left, r.Top, Math.Max(r.Height, r.Width * Math.Max(0, Math.Min(1, v))), r.Height);
            using (var path = Round(f, r.Height / 2))
            using (var br = new SolidBrush(Color.FromArgb(255, 255, 90, 200))) g.FillPath(br, path);
        }

        // ------------------------------------------------------------ myszka
        Btn Hit(Point p) { return btns.Find(b => b.R.Contains(p)); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var b = Hit(e.Location);
            if (b != null) { pressed = b.Id; if (b.Id == "mseek") seekX = e.X; Invalidate(); return; }
            dragging = true;                                   // przeciaganie za tlo
            dragOff = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) { Location = new Point(Cursor.Position.X - dragOff.X, Cursor.Position.Y - dragOff.Y); return; }
            if (pressed == "mseek") { seekX = e.X; Invalidate(); return; }
            var b = Hit(e.Location);
            string h = b == null ? null : b.Id;
            if (h != hover) { hover = h; Invalidate(); Cursor = h != null ? Cursors.Hand : Cursors.SizeAll; }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = null; Invalidate(); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging) { dragging = false; Lights.ControllerPos = Location; save(); return; }
            var b = Hit(e.Location);
            string was = pressed;
            pressed = null;
            Invalidate();
            if (was == "mseek")
            {
                // przewiniecie w miejsce puszczenia myszki (takze gdy zjechala troche z paska)
                var r = Find("mseek").R;
                float f = Math.Max(0, Math.Min(1, (e.X - (r.Left)) / r.Width));
                if (XmasMusic.Playing && XmasMusic.LengthMs > 0) XmasMusic.Seek((int)(f * XmasMusic.LengthMs));
                seekX = -1;
                return;
            }
            if (b != null && b.Id == was) b.Do();
        }
    }
}
