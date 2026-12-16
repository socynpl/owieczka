// Sterownik zwierzakow: okienko na ekranie w stylu sterownika lampek.
// Wybor gatunku z podgladem, czapka Mikolaja, kolor szalika, dodawanie / zabieranie i zabawy.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Owieczka
{
    class PetsController : Form
    {
        static string Gatunek(string k)
        {
            if (k.IndexOf("Rudka", StringComparison.OrdinalIgnoreCase) >= 0) return "Lisek";
            if (k.IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0) return "Kotek";
            if (k.IndexOf("Bela", StringComparison.OrdinalIgnoreCase) >= 0) return "Owieczka";
            if (k.IndexOf("Tuptu", StringComparison.OrdinalIgnoreCase) >= 0) return "Jeżyk";
            return k;
        }

        class Btn { public string Id; public RectangleF R; public Action Do; }

        readonly SheepApp app;
        readonly List<Btn> btns = new List<Btn>();
        readonly float u;
        readonly Timer refresh;
        RectangleF display;
        string hover, pressed;
        bool dragging; Point dragOff;
        int kind;

        const int BW = 330, BH = 600;

        public PetsController(SheepApp app)
        {
            this.app = app;
            u = Lights.Scale;
            Text = "Sterownik zwierzaków";
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            DoubleBuffered = true;
            ClientSize = new Size((int)(BW * u), (int)(BH * u));
            var wa = Screen.PrimaryScreen.WorkingArea;
            Point p = PetLook.ControllerPos;
            if (p.X == int.MinValue || !SystemInformation.VirtualScreen.Contains(new Point(p.X + 40, p.Y + 20)))
                p = new Point(wa.Left + 24, wa.Bottom - Height - 24);
            var area = Screen.FromPoint(new Point(p.X + 40, p.Y + 20)).WorkingArea;
            p = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, p.X)), Math.Max(area.Top, Math.Min(area.Bottom - Height, p.Y)));
            Location = p;
            ApplyTheme();
            Theme.Changed += ApplyTheme;
            Build();
            refresh = new Timer { Interval = 1000 };
            refresh.Tick += (s, e) => Invalidate();
            refresh.Start();
        }

        void ApplyTheme()
        {
            if (IsDisposed) return;
            BackColor = Theme.XP ? Theme.Face : Color.FromArgb(26, 32, 44);
            var old = Region;
            if (Theme.XP) Region = Theme.WindowRegion(Width, Height, u);
            else using (var path = Round(new RectangleF(0, 0, Width, Height), 14 * u)) Region = new Region(path);
            if (old != null) old.Dispose();
            Invalidate();
        }


        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x80 | 0x08000000 | 0x8; return cp; }   // TOOLWINDOW | NOACTIVATE | TOPMOST
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        protected override void OnFormClosed(FormClosedEventArgs e) { refresh.Stop(); Theme.Changed -= ApplyTheme; base.OnFormClosed(e); }

        string Kind { get { var k = app.Kinds(); if (kind >= k.Count) kind = 0; return k[kind]; } }

        void Changed() { Invalidate(); app.SaveAll(); }

        void Build()
        {
            btns.Clear();
            Func<float, float, float, float, RectangleF> R = (x, y, w, h) => new RectangleF(x * u, y * u, w * u, h * u);
            btns.Add(new Btn { Id = "close", R = R(BW - 34, 6, 26, 24), Do = () => app.ShowPetsController(false) });
            display = R(50, 40, 230, 100);
            btns.Add(new Btn { Id = "prev", R = R(14, 66, 30, 48), Do = () => { int n = app.Kinds().Count; kind = (kind + n - 1) % n; Invalidate(); } });
            btns.Add(new Btn { Id = "next", R = R(286, 66, 30, 48), Do = () => { kind = (kind + 1) % app.Kinds().Count; Invalidate(); } });
            btns.Add(new Btn { Id = "add", R = R(14, 150, 96, 32), Do = () => { app.SpawnKind(Kind); Changed(); } });
            btns.Add(new Btn { Id = "remove", R = R(117, 150, 96, 32), Do = () => { app.RemoveOne(Kind); Changed(); } });
            btns.Add(new Btn { Id = "info", R = R(220, 150, 96, 32), Do = () => app.ShowKindInfo(Kind) });
            btns.Add(new Btn { Id = "perm", R = R(84, 192, 132, 26), Do = () => { PetLook.SetPermanent(Kind, !PetLook.IsPermanent(Kind)); Changed(); } });
            btns.Add(new Btn { Id = "permall", R = R(226, 192, 90, 26), Do = () =>
            {
                bool on = !AllPermanent();
                foreach (var kk in app.Kinds()) PetLook.SetPermanent(kk, on);
                Changed();
            } });
            btns.Add(new Btn { Id = "hat", R = R(84, 228, 132, 26), Do = () => { PetLook.SetHat(Kind, !PetLook.HasHat(Kind)); app.RefreshLooks(); Changed(); } });
            btns.Add(new Btn { Id = "hatall", R = R(226, 228, 90, 26), Do = () =>
            {
                bool on = !AllHats();
                foreach (var k in app.Kinds()) PetLook.SetHat(k, on);
                app.RefreshLooks(); Changed();
            } });
            btns.Add(new Btn { Id = "sprev", R = R(84, 266, 22, 22), Do = () => Scarf(-1) });
            btns.Add(new Btn { Id = "snext", R = R(294, 266, 22, 22), Do = () => Scarf(1) });
            btns.Add(new Btn { Id = "sall", R = R(226, 294, 90, 24), Do = () =>
            {
                var d = app.DefOf(Kind);
                if (d == null || !d.HasScarf) return;
                foreach (var k in app.Kinds())
                {
                    var o = app.DefOf(k);
                    if (o != null && o.HasScarf && o != d) o.SetScarf(d.Scarf);
                }
                app.RefreshLooks(); Changed();
            } });
            // zabawy
            btns.Add(new Btn { Id = "apple", R = R(14, 346, 96, 30), Do = () => app.DropApple() });
            btns.Add(new Btn { Id = "ball", R = R(117, 346, 96, 30), Do = () => app.ThrowBallPublic() });
            btns.Add(new Btn { Id = "music", R = R(220, 346, 96, 30), Do = () => { XmasMusic.Set(!XmasMusic.Playing); Changed(); } });
            btns.Add(new Btn { Id = "sleep", R = R(14, 384, 96, 30), Do = () => app.AllSleep() });
            btns.Add(new Btn { Id = "wake", R = R(117, 384, 96, 30), Do = () => app.AllWake() });
            btns.Add(new Btn { Id = "snowless", R = R(84, 498, 22, 22), Do = () => { SnowOverlay.Set(SnowOverlay.Level - 1); Changed(); } });
            btns.Add(new Btn { Id = "snowmore", R = R(294, 498, 22, 22), Do = () => { SnowOverlay.Set(SnowOverlay.Level + 1); Changed(); } });
            btns.Add(new Btn { Id = "needs", R = R(14, 528, 302, 28), Do = () => { NeedsPanel.Saved = app.SaveAll; NeedsPanel.Toggle(); Changed(); } });
            btns.Add(new Btn { Id = "fw", R = R(14, 422, 96, 30), Do = () => app.FireworksShow() });
            btns.Add(new Btn { Id = "laser", R = R(117, 422, 96, 30), Do = () => { Life.SetLaser(!Life.LaserOn); Changed(); } });
            btns.Add(new Btn { Id = "rain", R = R(220, 422, 96, 30), Do = () => app.AppleRain() });
            btns.Add(new Btn { Id = "foot", R = R(14, 460, 96, 30), Do = () => { app.ToggleFootball(); Changed(); } });
            btns.Add(new Btn { Id = "tag", R = R(117, 460, 96, 30), Do = () => app.CursorTag() });
            btns.Add(new Btn { Id = "snowfight", R = R(220, 460, 96, 30), Do = () => { app.SnowFight(); Changed(); } });
            btns.Add(new Btn { Id = "lights", R = R(220, 384, 96, 30), Do = () => { Lights.ShowController(!Lights.ControllerShown, app.SaveAll); Changed(); } });
            // mowa: blokada poziomu mowy (dla zwierzakow wybranego gatunku albo wszystkich)
            btns.Add(new Btn { Id = "speech", R = R(84, 564, 132, 26), Do = () =>
            {
                var life = Social.Instance != null ? Social.Instance.Life : null; bool locked;
                if (life == null || life.SpeechLevelOfKind(Kind, out locked) < 0) return;
                life.SetSpeechLock(Kind, !locked); Invalidate();
            } });
            btns.Add(new Btn { Id = "speechall", R = R(226, 564, 90, 26), Do = () =>
            {
                var life = Social.Instance != null ? Social.Instance.Life : null;
                if (life == null) return;
                bool any = AnySpeechLocked();
                foreach (var kk in app.Kinds()) { bool l; if (life.SpeechLevelOfKind(kk, out l) >= 0) life.SetSpeechLock(kk, !any); }
                Invalidate();
            } });
        }

        bool AnySpeechLocked()
        {
            var life = Social.Instance != null ? Social.Instance.Life : null;
            if (life == null) return false;
            foreach (var k in app.Kinds()) { bool l; if (life.SpeechLevelOfKind(k, out l) >= 0 && l) return true; }
            return false;
        }

        bool AllPermanent() { foreach (var k in app.Kinds()) if (!PetLook.IsPermanent(k)) return false; return true; }

        bool AllHats() { foreach (var k in app.Kinds()) if (!PetLook.HasHat(k)) return false; return true; }

        void Scarf(int d)
        {
            var def = app.DefOf(Kind);
            if (def == null || !def.HasScarf) return;
            int n = PetDef.ScarfNames.Length;
            def.SetScarf((def.Scarf + d + n) % n);
            app.RefreshLooks(); Changed();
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

        void Button(Graphics g, string id, bool on, Color onColor, bool enabled = true)
        {
            var b = Find(id);
            if (Theme.XP) { Theme.Button(g, b.R, u, on, onColor, enabled, hover == id, pressed == id); return; }
            Color c = on ? onColor : Color.FromArgb(50, 60, 80);
            if (!enabled) c = Color.FromArgb(38, 44, 58);
            else if (hover == id) c = Mix(c, Color.White, 0.15f);
            if (pressed == id && enabled) c = Mix(c, Color.Black, 0.25f);
            using (var path = Round(b.R, 7 * u))
            {
                using (var br = new SolidBrush(c)) g.FillPath(br, path);
                using (var pen = new Pen(Color.FromArgb(enabled ? 90 : 40, 255, 255, 255), 1)) g.DrawPath(pen, path);
            }
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        void Label(Graphics g, string s, RectangleF r, Font f, Color c, StringAlignment h)
        {
            using (var br = new SolidBrush(c))
            using (var sf = new StringFormat { Alignment = h, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
                g.DrawString(s, f, br, r, sf);
        }

        void Arrow(Graphics g, string id, Color c, float size)
        {
            var r = Find(id).R;
            float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2, a = size * u, dir = id.EndsWith("prev") ? -1 : 1;
            using (var br = new SolidBrush(c))
                g.FillPolygon(br, new[] { new PointF(cx + dir * a, cy), new PointF(cx - dir * a * 0.7f, cy - a), new PointF(cx - dir * a * 0.7f, cy + a) });
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            var white = Theme.XP ? Theme.Text : Color.FromArgb(255, 238, 244, 252);
            var dim = Theme.XP ? Theme.Dim : Color.FromArgb(255, 150, 165, 190);
            var off = Theme.XP ? Theme.Disabled : dim;
            var accent = Color.FromArgb(255, 90, 200, 255);
            string k = Kind;
            var def = app.DefOf(k);
            using (var fTitle = new Font(Theme.FontName, 10f * u, FontStyle.Bold))
            using (var fSmall = new Font(Theme.FontName, (Theme.XP ? 7.2f : 7.5f) * u, FontStyle.Bold))
            using (var fBig = new Font("Segoe UI", 14f * u, FontStyle.Bold))
            using (var fBtn = new Font(Theme.FontName, 8f * u + (Theme.XP ? 0 : 0.5f * u), Theme.XP ? FontStyle.Regular : FontStyle.Bold))
            {
                if (Theme.XP) Theme.DrawWindow(g, Width, Height, u, "Sterownik zwierzaków", 48 * u, Find("close").R, hover == "close", pressed == "close");
                else
                using (var path = Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 14 * u))
                using (var pen = new Pen(accent, 1.5f * u)) g.DrawPath(pen, path);
                // mala lapka przy tytule
                using (var br = new SolidBrush(Theme.XP ? (Theme.Style == 3 ? Color.FromArgb(255, 40, 60, 110) : Color.White) : accent))
                {
                    g.FillEllipse(br, 20 * u, 14 * u, 12 * u, 10 * u);
                    foreach (var t in new[] { new PointF(17, 8), new PointF(23, 5), new PointF(30, 5), new PointF(36, 8) })
                        g.FillEllipse(br, t.X * u - 2.5f * u, t.Y * u, 5 * u, 5.5f * u);
                }
                if (!Theme.XP)
                {
                Label(g, "Sterownik zwierzaków", new RectangleF(48 * u, 4 * u, 220 * u, 28 * u), fTitle, white, StringAlignment.Near);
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

                // wyswietlacz: podglad zwierzaka
                using (var path = Round(display, 9 * u))
                {
                    using (var br = new LinearGradientBrush(display, Color.FromArgb(255, 120, 180, 235), Color.FromArgb(255, 200, 230, 250), 90f)) g.FillPath(br, path);
                    using (var pen = new Pen(Color.FromArgb(255, 70, 110, 160), 1.2f * u)) g.DrawPath(pen, path);
                }
                var img = app.Preview(k);
                if (img != null)
                {
                    float maxH = display.Height - 14 * u, sc = Math.Min(maxH / img.Height, (display.Width * 0.45f) / img.Width);
                    float iw = img.Width * sc, ih = img.Height * sc;
                    var old = g.InterpolationMode;
                    g.InterpolationMode = k == "Owieczka" ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(img, display.Left + 12 * u, display.Bottom - ih - 5 * u, iw, ih);
                    g.InterpolationMode = old;
                    g.PixelOffsetMode = PixelOffsetMode.Default;
                }
                var txt = Color.FromArgb(255, 20, 40, 70);
                float tx = display.Left + display.Width * 0.5f;
                Label(g, "ZWIERZAK " + (kind + 1) + "/" + app.Kinds().Count, new RectangleF(tx, display.Top + 6 * u, display.Right - tx - 6 * u, 16 * u), fSmall, Color.FromArgb(255, 50, 80, 120), StringAlignment.Near);
                // gatunek duzymi literami; "Bela", "Rudka"... to nazwy wzorow, a kazdy zwierzak ma wlasne imie
                Label(g, Gatunek(k), new RectangleF(tx, display.Top + 22 * u, display.Right - tx - 4 * u, 30 * u), fBig, txt, StringAlignment.Near);
                int cnt = app.CountOf(k);
                Label(g, "wzór: " + k + "  ·  " + (cnt == 0 ? "brak na ekranie" : "na ekranie: " + cnt), new RectangleF(tx, display.Top + 54 * u, display.Right - tx - 4 * u, 18 * u), fSmall, txt, StringAlignment.Near);
                var imiona = app.NamesOf(k);
                string look = (PetLook.HasHat(k) ? "w czapce" : "") + (def != null && def.HasScarf ? (PetLook.HasHat(k) ? ", " : "") + "szalik: " + PetDef.ScarfNames[def.Scarf].Split(' ')[0].ToLower() : "");
                if (imiona.Count > 0) look = (imiona.Count == 1 ? "imię: " : "imiona: ") + string.Join(", ", imiona.GetRange(0, Math.Min(3, imiona.Count))) + (imiona.Count > 3 ? "…" : "");
                Label(g, look, new RectangleF(tx, display.Top + 72 * u, display.Right - tx - 4 * u, 18 * u), fSmall, Color.FromArgb(255, 50, 80, 120), StringAlignment.Near);

                foreach (var id in new[] { "prev", "next" }) { Button(g, id, false, Color.Empty); Arrow(g, id, white, 6); }

                Button(g, "add", false, Color.Empty);
                Label(g, "+  Dodaj", Find("add").R, fBtn, white, StringAlignment.Center);
                Button(g, "remove", false, Color.Empty, cnt > 0);
                Label(g, "−  Zabierz", Find("remove").R, fBtn, cnt > 0 ? white : off, StringAlignment.Center);
                Button(g, "info", false, Color.Empty);
                Label(g, "Informacje", Find("info").R, fBtn, white, StringAlignment.Center);

                // na stale = pojawia sie sam przy kazdym uruchomieniu programu
                Label(g, "Na stałe", new RectangleF(14 * u, 192 * u, 70 * u, 26 * u), fBtn, dim, StringAlignment.Near);
                bool perm = PetLook.IsPermanent(k);
                Button(g, "perm", perm, Color.FromArgb(255, 40, 140, 200));
                Label(g, perm ? "Przy starcie: tak" : "Przy starcie: nie", Find("perm").R, fBtn, white, StringAlignment.Center);
                Button(g, "permall", AllPermanent(), Color.FromArgb(255, 40, 140, 200));
                Label(g, AllPermanent() ? "Nikt" : "Wszyscy", Find("permall").R, fSmall, white, StringAlignment.Center);

                // czapka
                Label(g, "Czapka", new RectangleF(14 * u, 228 * u, 70 * u, 26 * u), fBtn, dim, StringAlignment.Near);
                bool hat = PetLook.HasHat(k);
                Button(g, "hat", hat, Color.FromArgb(255, 200, 40, 56));
                Label(g, hat ? "Mikołajowa: tak" : "Mikołajowa: nie", Find("hat").R, fBtn, white, StringAlignment.Center);
                Button(g, "hatall", AllHats(), Color.FromArgb(255, 200, 40, 56));
                Label(g, AllHats() ? "Zdejmij" : "Wszystkim", Find("hatall").R, fSmall, white, StringAlignment.Center);

                // szalik
                Label(g, "Szalik", new RectangleF(14 * u, 266 * u, 70 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                bool sc2 = def != null && def.HasScarf;
                foreach (var id in new[] { "sprev", "snext" }) { Button(g, id, false, Color.Empty, sc2); Arrow(g, id, sc2 ? white : off, 4.5f); }
                if (sc2)
                {
                    var sw = new RectangleF(112 * u, 270 * u, 14 * u, 14 * u);
                    using (var br = new SolidBrush(PetDef.ScarfColor(def.Scarf))) g.FillEllipse(br, sw);
                    using (var pen = new Pen(Theme.XP ? Color.FromArgb(255, 60, 60, 60) : white, 1)) g.DrawEllipse(pen, sw);
                    Label(g, PetDef.ScarfNames[def.Scarf], new RectangleF(130 * u, 266 * u, 162 * u, 22 * u), fBtn, white, StringAlignment.Center);
                }
                else Label(g, k == "Owieczka" ? "owieczka ma obróżkę z dzwonkiem" : "ten zwierzak nie ma szalika", new RectangleF(108 * u, 266 * u, 184 * u, 22 * u), fSmall, dim, StringAlignment.Center);
                Button(g, "sall", false, Color.Empty, sc2);
                Label(g, "Ten kolor wszystkim", new RectangleF(84 * u, 294 * u, 140 * u, 24 * u), fSmall, dim, StringAlignment.Near);
                Label(g, "Ustaw", Find("sall").R, fSmall, sc2 ? white : off, StringAlignment.Center);

                // zabawy
                if (Theme.XP) Theme.Separator(g, 14 * u, (BW - 14) * u, 328 * u);
                else using (var pen = new Pen(Color.FromArgb(60, 255, 255, 255), 1)) g.DrawLine(pen, 14 * u, 328 * u, (BW - 14) * u, 328 * u);
                Label(g, "Zabawy (dla wszystkich)", new RectangleF(14 * u, 330 * u, 200 * u, 14 * u), fSmall, dim, StringAlignment.Near);
                Button(g, "apple", false, Color.Empty); Label(g, "Jabłko", Find("apple").R, fBtn, white, StringAlignment.Center);
                Button(g, "ball", false, Color.Empty); Label(g, "Piłka", Find("ball").R, fBtn, white, StringAlignment.Center);
                Button(g, "music", XmasMusic.Playing, Color.FromArgb(255, 40, 150, 80)); Label(g, XmasMusic.Playing ? "♪ Gra muzyka" : "♪ Muzyka", Find("music").R, fBtn, white, StringAlignment.Center);
                Button(g, "sleep", false, Color.Empty); Label(g, "Spać", Find("sleep").R, fBtn, white, StringAlignment.Center);
                Button(g, "wake", false, Color.Empty); Label(g, "Pobudka!", Find("wake").R, fBtn, white, StringAlignment.Center);
                Button(g, "needs", NeedsPanel.IsOpen, Color.FromArgb(255, 40, 150, 80)); Label(g, "Potrzeby zwierzaków…", Find("needs").R, fBtn, white, StringAlignment.Center);
                Label(g, "Śnieg", new RectangleF(14 * u, 498 * u, 70 * u, 22 * u), fBtn, dim, StringAlignment.Near);
                foreach (var id in new[] { "snowless", "snowmore" })
                {
                    Button(g, id, false, Color.Empty);
                    var r = Find(id).R;
                    float cx = r.Left + r.Width / 2, cy = r.Top + r.Height / 2;
                    using (var pen = new Pen(white, 1.8f * u))
                    {
                        g.DrawLine(pen, cx - 5 * u, cy, cx + 5 * u, cy);
                        if (id == "snowmore") g.DrawLine(pen, cx, cy - 5 * u, cx, cy + 5 * u);
                    }
                }
                Bar(g, new RectangleF(112 * u, 505 * u, 70 * u, 8 * u), SnowOverlay.Level / (float)(SnowOverlay.LevelNames.Length - 1));
                Label(g, SnowOverlay.LevelNames[SnowOverlay.Level], new RectangleF(188 * u, 498 * u, 104 * u, 22 * u), fBtn, white, StringAlignment.Near);
                Button(g, "fw", false, Color.Empty); Label(g, "Fajerwerki", Find("fw").R, fBtn, white, StringAlignment.Center);
                Button(g, "laser", Life.LaserOn, Color.FromArgb(255, 200, 40, 40)); Label(g, "Laser", Find("laser").R, fBtn, white, StringAlignment.Center);
                Button(g, "rain", false, Color.Empty); Label(g, "Deszcz jabłek", Find("rain").R, fSmall, white, StringAlignment.Center);
                Button(g, "foot", app.FootballOn, Color.FromArgb(255, 40, 150, 80)); Label(g, app.FootballOn ? "Koniec meczu" : "Piłkarzyki", Find("foot").R, fSmall, white, StringAlignment.Center);
                Button(g, "tag", false, Color.Empty); Label(g, "Berek", Find("tag").R, fBtn, white, StringAlignment.Center);
                Button(g, "snowfight", app.SnowFightOn, Color.FromArgb(255, 60, 110, 190)); Label(g, "Śnieżki!", Find("snowfight").R, fBtn, white, StringAlignment.Center);
                Button(g, "lights", Lights.ControllerShown, Color.FromArgb(255, 200, 50, 140)); Label(g, "Lampki…", Find("lights").R, fBtn, white, StringAlignment.Center);

                // mowa: poziom 1-4 i blokada
                Label(g, "Mowa", new RectangleF(14 * u, 564 * u, 70 * u, 26 * u), fBtn, dim, StringAlignment.Near);
                var life = Social.Instance != null ? Social.Instance.Life : null;
                bool sLocked = false;
                int lvl = life != null ? life.SpeechLevelOfKind(k, out sLocked) : -1;
                Button(g, "speech", sLocked, Color.FromArgb(255, 150, 90, 200), lvl >= 0);
                Label(g, lvl < 0 ? "brak na ekranie" : "Poziom " + lvl + (sLocked ? ": zablokowany" : ": rośnie"), Find("speech").R, fBtn, lvl >= 0 ? white : off, StringAlignment.Center);
                bool anyLock = AnySpeechLocked();
                Button(g, "speechall", anyLock, Color.FromArgb(255, 150, 90, 200));
                Label(g, anyLock ? "Odblokuj" : "Zablokuj", Find("speechall").R, fSmall, white, StringAlignment.Center);
            }
        }

        void Bar(Graphics g, RectangleF r, float v)
        {
            if (Theme.XP) { Theme.Bar(g, r, v, u); return; }
            using (var path = Round(r, r.Height / 2))
            using (var br = new SolidBrush(Color.FromArgb(255, 16, 20, 30))) g.FillPath(br, path);
            var f = new RectangleF(r.Left, r.Top, Math.Max(r.Height, r.Width * Math.Max(0, Math.Min(1, v))), r.Height);
            using (var path = Round(f, r.Height / 2))
            using (var br = new SolidBrush(Color.FromArgb(255, 200, 230, 255))) g.FillPath(br, path);
        }

        // ------------------------------------------------------------ myszka
        Btn Hit(Point p) { return btns.Find(b => b.R.Contains(p)); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            var b = Hit(e.Location);
            if (b != null) { pressed = b.Id; Invalidate(); return; }
            dragging = true;
            dragOff = new Point(Cursor.Position.X - Left, Cursor.Position.Y - Top);
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (dragging) { Location = new Point(Cursor.Position.X - dragOff.X, Cursor.Position.Y - dragOff.Y); return; }
            var b = Hit(e.Location);
            string h = b == null ? null : b.Id;
            if (h != hover) { hover = h; Invalidate(); Cursor = h != null ? Cursors.Hand : Cursors.SizeAll; }
        }

        protected override void OnMouseLeave(EventArgs e) { base.OnMouseLeave(e); hover = null; Invalidate(); }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (dragging) { dragging = false; PetLook.ControllerPos = Location; app.SaveAll(); return; }
            var b = Hit(e.Location);
            string was = pressed;
            pressed = null;
            Invalidate();
            if (b != null && b.Id == was) b.Do();
        }
    }
}
