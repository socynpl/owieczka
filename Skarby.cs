// Skarby i gospodarstwo: zwierzaki kopia w ziemi i znajduja rzeczy, odkladaja je do skrzyni,
// z zapasow buduja ognisko, kocyk i domek, sadza nasiona, a czasem przylatuje ptak albo przychodzi kret handlarz.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // ------------------------------------------------- rysunki rzeczy z zapasow
    // rysunkowe grafiki przedmiotow: grafika\przedmioty.png + przedmioty.txt (tools/przedmioty.py)
    static class Przedmioty
    {
        // dwa arkusze: przedmioty (male rzeczy) i sceny (domek, ognisko, bocian, krzaczek - pelne pola do nakladania warstw)
        static Bitmap atlas; static Dictionary<string, Rectangle> cells; static readonly Dictionary<string, Bitmap> owner = new Dictionary<string, Bitmap>(); static bool tried;
        static void Load()
        {
            if (tried) return; tried = true;
            cells = new Dictionary<string, Rectangle>();
            foreach (var res in new[] { "przedmioty", "sceny", "domowe" })
                try
                {
                    var asm = typeof(Przedmioty).Assembly; Bitmap bm = null;
                    bm = Nakladki.Res(res + ".png");
                    if (bm == null) continue;
                    if (atlas == null) atlas = bm;
                    using (var rs = asm.GetManifestResourceStream(res + ".txt"))
                        if (rs != null) using (var rd = new System.IO.StreamReader(rs))
                        {
                            string line;
                            while ((line = rd.ReadLine()) != null)
                            {
                                var t = line.Split(' ');
                                if (t.Length == 5) { cells[t[0]] = new Rectangle(int.Parse(t[1]), int.Parse(t[2]), int.Parse(t[3]), int.Parse(t[4])); owner[t[0]] = bm; }
                            }
                        }
                }
                catch { }
        }
        public static bool Has(string name) { Load(); return atlas != null && cells != null && cells.ContainsKey(name); }
        public static SizeF Size(string name) { Load(); Rectangle r; return Has(name) && cells.TryGetValue(name, out r) ? new SizeF(r.Width, r.Height) : SizeF.Empty; }
        public static bool Draw(Graphics g, string name, RectangleF dest) { return Draw(g, name, dest, 255); }
        public static bool Draw(Graphics g, string name, RectangleF dest, int alpha)
        {
            if (!Has(name)) return false;
            var src = cells[name]; var atlas = owner[name];
            var im = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            if (alpha >= 255) g.DrawImage(atlas, dest, src, GraphicsUnit.Pixel);
            else
                using (var ia = new System.Drawing.Imaging.ImageAttributes())
                {
                    var cm = new System.Drawing.Imaging.ColorMatrix { Matrix33 = alpha / 255f };
                    ia.SetColorMatrix(cm);
                    g.DrawImage(atlas, new[] { dest.Location, new PointF(dest.Right, dest.Top), new PointF(dest.Left, dest.Bottom) }, src, GraphicsUnit.Pixel, ia);
                }
            g.InterpolationMode = im; g.PixelOffsetMode = po;
            return true;
        }
        // rysuje w skali f (piksele logiczne na piksel arkusza), srodek dolu w (cx, bottom)
        public static bool DrawAt(Graphics g, string name, float cx, float bottom, float f)
        {
            var s = Size(name); if (s.IsEmpty) return false;
            return Draw(g, name, new RectangleF(cx - s.Width * f / 2, bottom - s.Height * f, s.Width * f, s.Height * f));
        }
    }

    static class ItemArt
    {
        public static void Draw(Graphics g, string kind, RectangleF r)
        {
            string art = kind == "wełna" ? "welna" : kind == "patyk" ? "patyk" : kind == "kamień" ? "kamien" : kind == "moneta" ? "moneta"
                       : kind == "kość" ? "kosc" : kind == "nasiono" ? "nasiono" : kind == "kryształ" ? "krysztal" : null;
            if (art != null && Przedmioty.Has(art))
            {
                var sz = Przedmioty.Size(art);                     // rysunkowe ikonki (te same co w dymkach), w proporcjach
                float sc = Math.Min(r.Width / sz.Width, r.Height / sz.Height) * (art == "moneta" ? 0.8f : 1f);
                float w = sz.Width * sc, h = sz.Height * sc;
                Przedmioty.Draw(g, art, new RectangleF(r.X + (r.Width - w) / 2, r.Y + (r.Height - h) / 2, w, h));
                return;
            }
            var st = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(r.X, r.Y); g.ScaleTransform(r.Width / 16f, r.Height / 16f);
            switch (kind)
            {
                case "patyk":
                    using (var p = new Pen(Color.FromArgb(125, 80, 40), 2.2f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) { g.DrawLine(p, 2, 13, 14, 3); g.DrawLine(p, 8, 8, 12, 10); }
                    break;
                case "kamień":
                    using (var b = new LinearGradientBrush(new RectangleF(1, 4, 14, 10), Color.FromArgb(175, 175, 185), Color.FromArgb(90, 90, 100), 90f)) g.FillEllipse(b, 1.5f, 5, 13, 9);
                    break;
                case "piłka":
                    using (var b = new SolidBrush(Color.White)) g.FillEllipse(b, 2, 2, 12, 12);
                    using (var b = new SolidBrush(Color.FromArgb(225, 45, 50))) g.FillPie(b, 2, 2, 12, 12, 200, 60);
                    using (var b = new SolidBrush(Color.FromArgb(40, 110, 220))) g.FillPie(b, 2, 2, 12, 12, 320, 60);
                    using (var b = new SolidBrush(Color.FromArgb(250, 200, 30))) g.FillPie(b, 2, 2, 12, 12, 80, 60);
                    using (var p = new Pen(Color.FromArgb(50, 40, 60), 1f)) g.DrawEllipse(p, 2, 2, 12, 12);
                    break;
                case "bączek":
                    using (var b = new SolidBrush(Color.FromArgb(150, 100, 50))) g.FillRectangle(b, 7.3f, 1, 1.4f, 3);
                    using (var b = new SolidBrush(Color.FromArgb(225, 50, 60))) g.FillPolygon(b, new[] { new PointF(2, 6), new PointF(14, 6), new PointF(14, 8), new PointF(2, 8) });
                    using (var b = new SolidBrush(Color.FromArgb(245, 200, 50))) g.FillPolygon(b, new[] { new PointF(2, 8), new PointF(14, 8), new PointF(10.5f, 11.5f), new PointF(5.5f, 11.5f) });
                    using (var b = new SolidBrush(Color.FromArgb(60, 130, 230))) g.FillPolygon(b, new[] { new PointF(5.5f, 11.5f), new PointF(10.5f, 11.5f), new PointF(8, 15) });
                    using (var b = new SolidBrush(Color.FromArgb(190, 140, 80))) g.FillEllipse(b, 3, 4, 10, 3);
                    break;
                case "moneta":
                    using (var b = new SolidBrush(Color.FromArgb(240, 190, 40))) g.FillEllipse(b, 2, 2, 12, 12);
                    using (var p = new Pen(Color.FromArgb(180, 125, 15), 1.2f)) { g.DrawEllipse(p, 2, 2, 12, 12); g.DrawLine(p, 8, 5, 8, 11); }
                    break;
                case "kość":
                    using (var p = new Pen(Color.FromArgb(240, 235, 220), 2.4f)) g.DrawLine(p, 4, 12, 12, 4);
                    using (var b = new SolidBrush(Color.FromArgb(240, 235, 220))) { g.FillEllipse(b, 1, 10, 4, 4); g.FillEllipse(b, 3, 12, 4, 3.5f); g.FillEllipse(b, 10, 1, 4, 4); g.FillEllipse(b, 12, 3, 3.5f, 4); }
                    break;
                case "nasiono":
                    using (var b = new SolidBrush(Color.FromArgb(140, 90, 45))) g.FillEllipse(b, 4, 7, 8, 7);
                    using (var p = new Pen(Color.FromArgb(70, 160, 60), 1.6f)) { g.DrawLine(p, 8, 8, 8, 3); g.DrawLine(p, 8, 4, 11, 2); }
                    break;
                case "wełna":
                    using (var b = new SolidBrush(Color.FromArgb(245, 245, 240))) { g.FillEllipse(b, 2, 5, 7, 7); g.FillEllipse(b, 7, 4, 7, 7); g.FillEllipse(b, 4, 8, 8, 6); }
                    using (var p = new Pen(Color.FromArgb(190, 190, 185), 0.8f)) g.DrawArc(p, 5, 6, 6, 6, 200, 200);
                    break;
                default:    // kryształ
                    using (var b = new LinearGradientBrush(new RectangleF(3, 1, 10, 14), Color.FromArgb(170, 240, 255), Color.FromArgb(40, 130, 220), 60f))
                        g.FillPolygon(b, new[] { new PointF(8, 1), new PointF(13, 6), new PointF(8, 15), new PointF(3, 6) });
                    using (var p = new Pen(Color.FromArgb(220, 255, 255, 255), 0.8f)) { g.DrawLine(p, 3, 6, 13, 6); g.DrawLine(p, 8, 1, 8, 15); }
                    break;
            }
            g.Restore(st);
        }
    }

    // ------------------------------------------------- kopczyk ziemi po kopaniu (znika po chwili)
    class DirtMound : AlphaForm
    {
        readonly Bitmap bmp; readonly Timer timer; readonly int left, top; int age;
        DirtMound(int cx, int floor, int k)
        {
            Text = "kopczyk"; CacheBitmap = true;
            int w = 18 * k, h = 7 * k;
            bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.ScaleTransform(k, k);
                if (Mole.DrawMound(g, new RectangleF(0, 7 - 18 * 24f / 110, 18, 18 * 24f / 110))) { }      // przednia czesc kopca kreta
                else
                {
                using (var b = new LinearGradientBrush(new RectangleF(0, 0, 18, 8), Color.FromArgb(135, 90, 50), Color.FromArgb(70, 45, 25), 90f)) g.FillPie(b, 1, 1, 16, 12, 180, 180);
                using (var b = new SolidBrush(Color.FromArgb(90, 55, 30))) { g.FillEllipse(b, 4, 3, 2, 1.5f); g.FillEllipse(b, 10, 2, 2.5f, 1.5f); g.FillEllipse(b, 13, 4.5f, 2, 1.3f); }
                }
            }
            left = cx - w / 2; top = floor - h;
            timer = new Timer { Interval = 100 };
            timer.Tick += (s, e) => { age += 100; if (age > 25000) { timer.Stop(); Close(); return; } Draw(bmp, (byte)(age > 20000 ? 255 * (25000 - age) / 5000 : 255), left, top); };
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public static void Put(int cx, int floor, int k) { var m = new DirtMound(cx, floor, k); m.Show(); m.Draw(m.bmp, 255, m.left, m.top); m.timer.Start(); }
    }

    // ------------------------------------------------- skrzynia na skarby
    class Chest : Prop
    {
        public int Flash;
        public Chest(int cx, int k) : base("skrzynia", cx, 26, 22, k) { }
        public override int State { get { return 0; } set { } }
        protected override bool Animated { get { return Flash > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override void Step() { if (Flash > 0 && --Flash == 0) Redraw(); }
        protected override void Used() { ChestWindow.Toggle(); Dzwieki.Play("skrzynia"); }
        protected override void Render(Graphics g)
        {
            bool open = Flash > 0;
            if (Przedmioty.Has("skrzynia-zamknieta") && Przedmioty.Has("skrzynia-otwarta"))
            {
                const float f = 0.1075f;                  // ta sama skala dla obu stanow: podstawa i zatrzask na jednej osi
                if (open) using (var b = new SolidBrush(Color.FromArgb(70 + (frame % 2) * 50, 255, 225, 110))) g.FillEllipse(b, 4, 3, 18, 9);
                Przedmioty.DrawAt(g, open ? "skrzynia-otwarta" : "skrzynia-zamknieta", LW / 2f, LH, f);
                return;
            }
            g.TranslateTransform(0, 1.6f);            // skrzynia stoi na ziemi
            var wood = Color.FromArgb(150, 98, 50); var dark = Color.FromArgb(92, 58, 30); var metal = Color.FromArgb(215, 180, 70);
            using (var sh = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(sh, 1, 19, 24, 3);
            if (open)
            {
                using (var b = new SolidBrush(dark)) g.FillPolygon(b, new[] { new PointF(3, 10), new PointF(5, 1), new PointF(21, 1), new PointF(23, 10) });
                using (var b = new SolidBrush(Color.FromArgb(120 + (frame % 2) * 60, 255, 225, 110))) g.FillEllipse(b, 6, 6, 14, 6);
                using (var p = new Pen(metal, 0.8f)) g.DrawLine(p, 5, 1, 21, 1);
            }
            else
            {
                using (var b = new LinearGradientBrush(new RectangleF(2, 3, 22, 8), Color.FromArgb(175, 118, 62), wood, 90f)) g.FillPie(b, 3, 4, 20, 14, 180, 180);
                using (var p = new Pen(metal, 1)) g.DrawArc(p, 3, 4, 20, 14, 180, 180);
            }
            using (var b = new LinearGradientBrush(new RectangleF(2, 10, 22, 11), wood, dark, 90f)) g.FillRectangle(b, 3, 10.5f, 20, 10);
            using (var b = new SolidBrush(metal)) { g.FillRectangle(b, 3, 10.5f, 20, 1.2f); g.FillRectangle(b, 5, 10.5f, 1.4f, 10); g.FillRectangle(b, 19.6f, 10.5f, 1.4f, 10); g.FillRectangle(b, 11.5f, 12, 3, 3.5f); }
            using (var b = new SolidBrush(Color.FromArgb(60, 40, 20))) g.FillEllipse(b, 12.4f, 13, 1.2f, 1.4f);
        }
    }

    class ChestWindow : Form
    {
        static ChestWindow inst;
        public static void Toggle()
        {
            if (inst != null && !inst.IsDisposed) { inst.Close(); return; }
            inst = new ChestWindow(); inst.Show();
        }
        readonly Timer refresh; readonly float u;
        ChestWindow()
        {
            u = Lights.Scale;
            Text = "Skrzynia ze skarbami";
            FormBorderStyle = FormBorderStyle.FixedToolWindow; ShowInTaskbar = false; TopMost = true; DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size((int)(250 * u), (int)((16 + (Life.StockKinds.Length + Life.ToyKinds.Length) * 26 + 60) * u));
            var c = Cursor.Position;
            var wa = Screen.FromPoint(c).WorkingArea;
            Location = new Point(Math.Max(wa.Left, Math.Min(wa.Right - Width, c.X - Width / 2)), Math.Max(wa.Top, c.Y - Height - (int)(90 * u)));
            refresh = new Timer { Interval = 1000 };
            refresh.Tick += (s, e) => Invalidate();
            refresh.Start();
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        protected override void OnFormClosed(FormClosedEventArgs e) { refresh.Stop(); base.OnFormClosed(e); }
        int ToyAt(int y)
        {
            int i = (int)Math.Floor((y - 8 * u) / (26 * u)) - Life.StockKinds.Length;
            return i >= 0 && i < Life.ToyKinds.Length ? i : -1;
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            var life = Social.Instance != null ? Social.Instance.Life : null;
            int i = ToyAt(e.Y);
            Cursor = i >= 0 && life != null && life.Have(Life.ToyKinds[i]) > 0 ? Cursors.Hand : Cursors.Default;
        }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            var life = Social.Instance != null ? Social.Instance.Life : null;
            int i = ToyAt(e.Y);
            if (i >= 0 && life != null && life.TakeToyOut(Life.ToyKinds[i])) Invalidate();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics; bool xp = Theme.XP;
            g.Clear(xp ? Theme.Face : Color.FromArgb(34, 26, 40));
            var life = Social.Instance != null ? Social.Instance.Life : null;
            if (life == null) return;
            using (var f = new Font(xp ? "Tahoma" : "Segoe UI", 9f))
            using (var fb = new Font(f, FontStyle.Bold))
            using (var bt = new SolidBrush(xp ? Color.Black : Color.FromArgb(245, 236, 250)))
            using (var bd = new SolidBrush(xp ? Theme.Dim : Color.FromArgb(170, 155, 185)))
            {
                float y = 8 * u;
                foreach (var kind in Life.StockKinds)
                {
                    ItemArt.Draw(g, kind, new RectangleF(12 * u, y, 22 * u, 22 * u));
                    int n = life.Have(kind);
                    g.DrawString(kind, f, n > 0 ? bt : bd, 44 * u, y + 3 * u);
                    g.DrawString(n.ToString(), fb, n > 0 ? bt : bd, 200 * u, y + 3 * u);
                    y += 26 * u;
                }
                foreach (var kind in Life.ToyKinds)
                {
                    ItemArt.Draw(g, kind, new RectangleF(12 * u, y, 22 * u, 22 * u));
                    int n = life.Have(kind);
                    g.DrawString(kind + (n > 0 ? "  (kliknij, aby wyjąć)" : ""), f, n > 0 ? bt : bd, 44 * u, y + 3 * u);
                    g.DrawString(n.ToString(), fb, n > 0 ? bt : bd, 200 * u, y + 3 * u);
                    y += 26 * u;
                }
                g.DrawString("Zwierzaki wykopują rzeczy z ziemi i sprzątają porzucone zabawki.\nPatyki i kamienie idą na ognisko i domek.", f, bd, new RectangleF(10 * u, y + 4 * u, ClientSize.Width - 16 * u, 56 * u));
            }
        }
    }

    // ------------------------------------------------- domek budowany krok po kroku
    class Hut : Prop
    {
        public static readonly string[] Steps = { "fundament", "lewa ściana", "prawa ściana", "belka nad wejściem", "szczyt", "lewa połać dachu", "prawa połać dachu", "komin", "okienko" };
        static readonly string[] Mats = { "kamień", "patyk", "patyk", "patyk", "patyk", "patyk", "patyk", "kamień", "patyk" };
        public int Stage; public bool Hurry; public int Inside;
        public bool Done { get { return Stage >= Steps.Length; } }
        public string NeedMaterial { get { return Done ? "" : Mats[Stage]; } }
        public Hut(int cx, int k) : base("domek", cx, 74, 64, k, Air) { }
        public override int State { get { return Stage; } set { Stage = Math.Max(0, Math.Min(Steps.Length, value)); } }
// Wizyta przy drzwiach i pobyt w środku mają osobne czasy.
        const int Air = 21;
        protected override int Interval { get { return 60; } }
        protected override bool Animated { get { return Done && (Inside > 0 || Privacy || door > 0 || hold > 0 || heat > 0 || finalFrame); } }
        int hold;
        float door, heat;
        bool finalFrame;
        public void Passage() { if (Done && !Privacy) hold = 19; }
        public void Occupants(int count)
        {
            if (count != Inside) Passage();
            Inside = count;
        }
        protected override void Step()
        {
            if (!Done) { heat = door = 0; hold = 0; finalFrame = false; return; }
            bool active = door > 0 || heat > 0;
            if (Privacy) { hold = 0; door = 0; }
            else if (hold > 0) { hold--; door = Math.Min(1f, door + .125f); }
            else door = Math.Max(0, door - .1f);
            heat = Inside > 0 || Privacy ? Math.Min(1f, heat + .085f) : Math.Max(0, heat - .055f);
            finalFrame = active && heat == 0 && door == 0;
        }
        float Swing { get { return Privacy ? 0 : door * door * (3 - 2 * door); } }
        void Plume(Graphics g, float x, float y)
        {
            if (heat <= 0) return;
            // Ciągłe pasma o miękkich krawędziach. Fala biegnie od wylotu ku górze.
            const int count = 32;
            float time = frame * .06f;
            float height = (y + Air - 1) * (.55f + .45f * heat);
            var strip = new PointF[2 * (count + 1)];
            for (int layer = 0; layer < 4; layer++)
            {
                for (int i = 0; i <= count; i++)
                {
                    float t = (float)i / count;
                    float wave = (float)Math.Sin(10*t - 2.5*time);
                    float cx = x + t * (6 + 3*wave + 2*(float)Math.Sin(6*t - time));
                    float r = (1.45f + t * (3.4f + .7f*wave)) * (1.30f - .28f*layer);
                    strip[i] = new PointF(cx-r, y-t*height);
                    strip[strip.Length-1-i] = new PointF(cx+r, y-t*height);
                }
                int grey = 76 + layer * 17;
                using (var b = new LinearGradientBrush(new PointF(x,y+1), new PointF(x,y-height-1),
                    Color.FromArgb((int)(heat*(49+layer*10)),grey,grey+2,grey+5),
                    Color.FromArgb(0,grey,grey+2,grey+5))) g.FillPolygon(b,strip);
            }
        }
        void HouseArt(Graphics g, RectangleF field)
        {
            Plume(g,51.5f,11.4f);
            float a = Swing;
            Przedmioty.Draw(g, a == 0 ? "domek-gotowy" : "domek-otwarty", field);
            if (a > 0)
            {
                // Obrót skrzydła wokół lewej ościeżnicy z widoczną grubością krawędzi.
                var save = g.Save();
                float width = (float)Math.Cos(a*1.48);
                g.TranslateTransform(28.5f, 47.5f);
                using (var m = new Matrix(width, .14f*a, 0, 1+.08f*a, 0, 0)) g.MultiplyTransform(m);
                g.TranslateTransform(-28.5f,-47.5f);
                Przedmioty.Draw(g,"domek-drzwi",field);
                g.Restore(save);
                using (var p = new Pen(Color.FromArgb((int)(200*a),108,49,21),.9f*a))
                    g.DrawLine(p,28.5f+17*width,46+2*a,28.5f+17*width,57+3*a);
            }
            if (heat > 0)
            {
                // W atlasie światło jest 7 pikseli powyżej środka okna.
                var light = field; light.Y += 3.5f;
                Przedmioty.Draw(g,"domek-swiatlo-okna",light,(int)(255*heat));
                using (var circle = new GraphicsPath())
                {
                    circle.AddEllipse(28,19.5f,18,18);
                    using (var glow = new PathGradientBrush(circle))
                    {
                        glow.CenterColor = Color.FromArgb((int)(heat*(135+10*Math.Sin(frame*.14))),255,211,79);
                        glow.SurroundColors = new[] {Color.FromArgb(0,255,164,45)};
                        g.FillPath(glow,circle);
                    }
                }
            }
            if (Privacy) Przedmioty.Draw(g,"zawieszka-0"+(frame/6%2+1),new RectangleF(40,47,9.5f,13));
        }
        protected override bool Smooth { get { return true; } }
        public int DoorHalf { get { return 21 * k; } }
        protected override void Used()
        {
            if (Done) { Passage(); return; }
            var life = Social.Instance != null ? Social.Instance.Life : null;
            if (life != null) life.Give(NeedMaterial, 1);
            Hurry = true;
            Social.Log("czlowiek podaje material na domek: " + NeedMaterial);
        }

        static readonly Color Wood = Color.FromArgb(168, 116, 62), WoodD = Color.FromArgb(104, 68, 36);

        static void Planks(Graphics g, RectangleF r, bool vertical)
        {
            using (var b = new LinearGradientBrush(new RectangleF(r.X - 1, r.Y - 1, r.Width + 2, r.Height + 2), Wood, WoodD, vertical ? 0f : 90f)) g.FillRectangle(b, r);
            using (var p = new Pen(Color.FromArgb(110, 60, 35, 15), 0.4f))
            {
                if (vertical) for (float x = r.X + 2.6f; x < r.Right - 0.5f; x += 2.6f) g.DrawLine(p, x, r.Y, x, r.Bottom);
                else for (float y = r.Y + 2.6f; y < r.Bottom - 0.5f; y += 2.6f) g.DrawLine(p, r.X, y, r.Right, y);
            }
        }

        void Roof(Graphics g, bool left)
        {
            PointF[] pts = left ? new[] { new PointF(0, 26), new PointF(37, 0), new PointF(37, 6.5f), new PointF(3.5f, 29) }
                                : new[] { new PointF(74, 26), new PointF(37, 0), new PointF(37, 6.5f), new PointF(70.5f, 29) };
            using (var b = new LinearGradientBrush(new RectangleF(0, -1, 74, 31), Color.FromArgb(200, 70, 50), Color.FromArgb(120, 30, 25), 90f)) g.FillPolygon(b, pts);
            using (var p = new Pen(Color.FromArgb(120, 70, 15, 10), 0.4f))
                for (int i = 1; i < 7; i++)
                {
                    float t = i / 7f, x = left ? 37 - 37 * t : 37 + 37 * t, y = 26 * t;
                    g.DrawLine(p, x, y, x + (left ? 2.4f : -2.4f), y + 5.5f);
                }
            // snieg na dachu
            using (var b = new SolidBrush(Color.FromArgb(215, 250, 252, 255)))
                g.FillPolygon(b, left ? new[] { new PointF(6, 21.8f), new PointF(37, 0), new PointF(37, 2.2f), new PointF(9, 22.2f) } : new[] { new PointF(68, 21.8f), new PointF(37, 0), new PointF(37, 2.2f), new PointF(65, 22.2f) });
        }

        public bool Privacy;        // chwila we dwoje: drzwi zamkniete, zawieszka "Nie przeszkadzac!"
        protected override void Render(Graphics g)
        {
            if (Stage >= 1 && Przedmioty.Has("domek-budowa-01"))
            {
                var field = new RectangleF(7, 8, 60, 56);
                using (var sh = new SolidBrush(Color.FromArgb(50, 0, 0, 0))) g.FillEllipse(sh, 9, 60.5f, 56, 4);
                if (Done) HouseArt(g,field);
                else Przedmioty.Draw(g, "domek-budowa-0" + Stage, field);
                return;
            }
            using (var sh = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillEllipse(sh, 3, 60, 68, 5);
            if (Stage < 2)
            {
                // plac budowy: paliki i sznurek
                using (var p = new Pen(Color.FromArgb(210, 240, 230, 200), 0.4f)) g.DrawLine(p, 8, 55, 66, 55);
                using (var b = new SolidBrush(Wood)) { g.FillRectangle(b, 7, 52, 1.8f, 12); g.FillRectangle(b, 65, 52, 1.8f, 12); }
                using (var b = new SolidBrush(Color.FromArgb(220, 60, 50))) { g.FillRectangle(b, 30, 53.5f, 3, 3); g.FillRectangle(b, 44, 53.5f, 3, 3); }
            }
            if (Stage >= 4) using (var b = new SolidBrush(Color.FromArgb(Inside > 0 ? 60 : 105, 30, 18, 10))) g.FillRectangle(b, 16, 27, 42, 33);     // wnetrze: zwierzak jest widoczny w cieniu
            if (Stage >= 2) Planks(g, new RectangleF(8, 27, 8, 33), true);
            if (Stage >= 3) Planks(g, new RectangleF(58, 27, 8, 33), true);
            if (Stage >= 1)
                for (int i = 0; i < 10; i++)
                    using (var b = new LinearGradientBrush(new RectangleF(4 + i * 6.6f, 58, 8, 7), Color.FromArgb(180, 180, 190), Color.FromArgb(95, 95, 105), 90f))
                        if (i < 2 || i > 7 || Stage < 4) g.FillEllipse(b, 4.5f + i * 6.6f, 59 + (i % 2) * 0.5f, 7, 5);
            if (Stage >= 4) Planks(g, new RectangleF(6, 22, 62, 5.5f), false);
            if (Stage >= 5)
            {
                var st = g.Save();
                using (var clip = new GraphicsPath()) { clip.AddPolygon(new[] { new PointF(7, 22.5f), new PointF(37, 3.5f), new PointF(67, 22.5f) }); g.SetClip(clip, CombineMode.Intersect); }
                Planks(g, new RectangleF(6, 2, 62, 21), false);
                g.Restore(st);
            }
            if (Stage >= 8)
            {
                using (var b = new LinearGradientBrush(new RectangleF(50, 1, 9, 15), Color.FromArgb(170, 170, 178), Color.FromArgb(100, 100, 110), 0f)) g.FillRectangle(b, 51, 2, 7, 13);
                using (var b = new SolidBrush(Color.FromArgb(120, 120, 130))) g.FillRectangle(b, 50, 1, 9, 2.2f);
                using (var b = new SolidBrush(Color.FromArgb(230, 250, 252, 255))) g.FillRectangle(b, 50, 0.2f, 9, 1.2f);
            }
            if (Stage >= 6) Roof(g, true);
            if (Stage >= 7) Roof(g, false);
            if (Stage >= 9)
            {
                bool lit = heat > 0;
                using (var b = new SolidBrush(lit ? Color.FromArgb(255, 220, 110) : Color.FromArgb(50, 70, 110))) g.FillEllipse(b, 33, 11.5f, 8, 8);
                if (lit) using (var b = new SolidBrush(Color.FromArgb(60, 255, 220, 110))) g.FillEllipse(b, 30, 8.5f, 14, 14);
                using (var p = new Pen(WoodD, 0.8f)) { g.DrawEllipse(p, 33, 11.5f, 8, 8); g.DrawLine(p, 37, 11.5f, 37, 19.5f); g.DrawLine(p, 33, 15.5f, 41, 15.5f); }
            }
            if (Done)
            {
                Plume(g,54.5f,1);
                float width = 42*(1-.95f*Swing);
                Planks(g,new RectangleF(16,27,width,33),true);
                using (var knob = new SolidBrush(Color.Gold)) g.FillEllipse(knob,15+width*.85f,44,2,2);
            }
        }
    }

    // ------------------------------------------------- roslina z nasiona: rosnie przez kilka dni, na koncu daje jablka
    class Plant : Prop
    {
        int planted; double boost; double fruitTimer; int wateredAt, drops, lastStage = -1;
        public int Fruit;
        public static int NowMin { get { return (int)(DateTime.Now - new DateTime(2026, 1, 1)).TotalMinutes; } }
        public Plant(int cx, int k) : base("roślina", cx, 44, 60, k) { planted = NowMin; }
        public override bool Unique { get { return false; } }
        public override int State { get { return planted - (int)boost; } set { planted = value; boost = 0; } }
        public int AgeMin { get { return NowMin - planted + (int)boost; } }
        public int Growth { get { int a = AgeMin; return a < 360 ? 0 : a < 1080 ? 1 : a < 2160 ? 2 : 3; } }      // 6 h, 18 h, 36 h
        public bool Mature { get { return Growth == 3; } }
        protected override bool Animated { get { return drops > 0; } }
        protected override bool Smooth { get { return true; } }
        public static readonly string[] GrowthNames = { "kiełek", "sadzonka", "młode drzewko", "jabłonka" };

        protected override void Step()
        {
            double mins = 250 / 60000.0 * (Life.NeedsFast ? 1900 : 1);
            if (Life.NeedsFast) boost += mins;
            if (drops > 0) drops--;
            if (Mature && Fruit < 3) { fruitTimer += mins; if (fruitTimer >= 120) { fruitTimer = 0; Fruit++; Redraw(); } }
            int s = Growth;
            if (s != lastStage) { if (lastStage >= 0) Social.Log("roslina urosla: " + GrowthNames[s]); lastStage = s; if (s == 3 && Fruit == 0) Fruit = 1; Redraw(); }
        }

        protected override void Used()
        {
            if (Mature) return;
            if (wateredAt != 0 && NowMin - wateredAt < 60) { drops = 6; Dzwieki.Play("podlewanie"); return; }
            wateredAt = NowMin; boost += 180; drops = 10; Dzwieki.Play("podlewanie");
            Social.Log("czlowiek podlal rosline (rosnie o 3 godziny szybciej)");
        }

        static void Leaf(Graphics g, float x, float y, float w, float h, float angle, Color c)
        {
            var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(angle);
            using (var b = new SolidBrush(c)) g.FillEllipse(b, 0, -h / 2, w, h);
            using (var p = new Pen(Color.FromArgb(90, 10, 60, 20), 0.3f)) g.DrawLine(p, 0, 0, w, 0);
            g.Restore(st);
        }

        static readonly string[] StageArt = { "roslina-01-kielek", "roslina-02-sadzonka", "roslina-03-mlode-drzewko", "roslina-04-jablonka" };

        protected override void Render(Graphics g)
        {
            if (Przedmioty.Has(StageArt[Growth]))
            {
                const float f = 0.165f;                   // doniczka ma te sama szerokosc w kazdym etapie
                int s0 = Growth;
                var sz = Przedmioty.Size(StageArt[s0]);
                Przedmioty.DrawAt(g, StageArt[s0], 22, 60, f);
                if (s0 == 3)
                {
                    float w = sz.Width * f, h = sz.Height * f, x0 = 22 - w / 2, y0 = 60 - h;
                    float[][] at = { new[] { 0.26f, 0.30f }, new[] { 0.70f, 0.22f }, new[] { 0.50f, 0.42f } };
                    for (int i = 0; i < Fruit && i < 3; i++)
                        Przedmioty.Draw(g, "owoc-jablko", new RectangleF(x0 + at[i][0] * w - 2.6f, y0 + at[i][1] * h - 3f, 5.2f, 6f));
                }
                for (int i = 0; i < 4 && drops > 0; i++)
                    using (var b = new SolidBrush(Color.FromArgb(220, 110, 180, 245))) g.FillEllipse(b, 14 + i * 5, 50 - ((drops + i * 2) % 5) * 2.2f, 1.2f, 2);
                return;
            }
            float cx = 22, gy = 60;
            using (var b = new LinearGradientBrush(new RectangleF(11, 55, 22, 6), Color.FromArgb(130, 86, 48), Color.FromArgb(72, 46, 26), 90f)) g.FillPie(b, 12, 55.5f, 20, 9, 180, 180);
            int s = Growth;
            Color l1 = Color.FromArgb(80, 175, 70), l2 = Color.FromArgb(45, 135, 55), bark = Color.FromArgb(118, 78, 42);
            if (s == 0)
            {
                using (var p = new Pen(l2, 0.8f)) g.DrawLine(p, cx, gy - 4, cx, gy - 8);
                Leaf(g, cx, gy - 8, 4, 2.2f, -35, l1); Leaf(g, cx, gy - 8, 4, 2.2f, 215, l1);
            }
            else if (s == 1)
            {
                using (var p = new Pen(l2, 1.1f)) g.DrawLine(p, cx, gy - 4, cx, gy - 18);
                for (int i = 0; i < 3; i++) { Leaf(g, cx, gy - 9 - i * 4, 6, 3, -25, i % 2 == 0 ? l1 : l2); Leaf(g, cx, gy - 9 - i * 4, 6, 3, 205, i % 2 == 0 ? l2 : l1); }
                Leaf(g, cx, gy - 18, 5, 2.6f, -90, l1);
            }
            else
            {
                float th = s == 2 ? 18 : 28, cr = s == 2 ? 9 : 15;
                using (var b = new LinearGradientBrush(new RectangleF(cx - 3, gy - th - 5, 6, th + 2), Color.FromArgb(150, 100, 55), bark, 0f))
                    g.FillPolygon(b, new[] { new PointF(cx - (s == 2 ? 1.2f : 2.4f), gy - 4), new PointF(cx - (s == 2 ? 0.8f : 1.5f), gy - th - 4), new PointF(cx + (s == 2 ? 0.8f : 1.5f), gy - th - 4), new PointF(cx + (s == 2 ? 1.2f : 2.4f), gy - 4) });
                float cy = gy - th - 4 - cr * 0.55f;
                float[][] blobs = { new[] { -0.55f, 0.25f, 0.75f }, new[] { 0.55f, 0.25f, 0.75f }, new[] { 0, -0.3f, 0.9f }, new[] { -0.2f, 0.35f, 0.7f }, new[] { 0.25f, 0.3f, 0.7f } };
                foreach (var bl in blobs)
                {
                    float bx = cx + bl[0] * cr, by = cy + bl[1] * cr, br = bl[2] * cr;
                    using (var path = new GraphicsPath())
                    {
                        path.AddEllipse(bx - br, by - br * 0.85f, br * 2, br * 1.7f);
                        using (var pb = new PathGradientBrush(path)) { pb.CenterPoint = new PointF(bx - br * 0.3f, by - br * 0.4f); pb.CenterColor = Color.FromArgb(105, 195, 85); pb.SurroundColors = new[] { Color.FromArgb(30, 110, 50) }; g.FillPath(pb, path); }
                    }
                }
                float[][] spots = { new[] { -0.5f, 0.35f }, new[] { 0.45f, 0.1f }, new[] { 0.05f, 0.55f } };
                for (int i = 0; i < Fruit && i < 3; i++)
                {
                    float ax = cx + spots[i][0] * cr, ay = cy + spots[i][1] * cr;
                    using (var b = new SolidBrush(Color.FromArgb(215, 35, 45))) g.FillEllipse(b, ax - 1.9f, ay - 1.9f, 3.8f, 3.8f);
                    using (var b = new SolidBrush(Color.FromArgb(200, 255, 255, 255))) g.FillEllipse(b, ax - 1.2f, ay - 1.3f, 1.1f, 1);
                }
            }
            for (int i = 0; i < 4 && drops > 0; i++)
                using (var b = new SolidBrush(Color.FromArgb(220, 110, 180, 245))) g.FillEllipse(b, 14 + i * 5, gy - 8 - ((drops + i * 2) % 5) * 2.2f, 1.2f, 2);
        }
    }

    // ------------------------------------------------- baczek: zabawka od handlarza
    class SpinTop : Prop
    {
        public int Spin;
        public SpinTop(int cx, int k) : base("bączek", cx, 24, 20, k) { }
        public override int State { get { return 0; } set { } }
        protected override bool Animated { get { return Spin > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 60; } }
        protected override void Step() { if (Spin > 0 && --Spin == 0) Redraw(); }
        protected override void Used() { Twirl(); }
        public void Twirl() { if (!InAir) { Spin = 650; Dzwieki.Play("baczek", 1500); } }
        protected override bool Throwable { get { return true; } }
        protected override void Landed(double impact)
        {
            if (impact > 6 && Spin > 0) { Spin = 0; Redraw(); }           // twarde ladowanie przewraca krecacego sie baczka
            if (impact > 3) Social.Log("baczek spadl (" + impact.ToString("0.0") + ")");
        }
        // klatki z grafika\baczek-klatki.png (8 pol 96x80: 0 lezy, 1-7 wirowanie)
        static Bitmap art; static bool artTried;
        protected override void Render(Graphics g)
        {
            if (!artTried)
            {
                artTried = true;
                try { using (var rs = typeof(SpinTop).Assembly.GetManifestResourceStream("baczek-klatki.png")) if (rs != null) art = new Bitmap(rs); }
                catch (Exception) { art = null; }
            }
            if (art != null)
            {
                int f = Spin == 0 ? 0 : 1 + frame % 7;
                var s0 = g.Save();
                if (Spin > 0) g.TranslateTransform((float)Math.Sin(frame * 0.5) * (Spin < 120 ? 1.2f : 0.3f), 0);
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(art, new RectangleF(0, 0, 24, 20), new Rectangle(f * 96, 0, 96, 80), GraphicsUnit.Pixel);
                g.Restore(s0);
                return;
            }
            // bryla baczka: kopulka u gory, stozek zwezajacy sie do czubka; paski sa przyciete do tej bryly
            var st = g.Save();
            if (Spin == 0) { g.TranslateTransform(12, 13.2f); g.RotateTransform(97); g.TranslateTransform(-12, -10.5f); }      // lezy na boku, caly w kadrze
            else { g.TranslateTransform((float)Math.Sin(frame * 0.5) * (Spin < 120 ? 1.2f : 0.4f), 0); }
            using (var b = new SolidBrush(Color.FromArgb(150, 100, 50))) g.FillRectangle(b, 11.2f, 1, 1.6f, 5);
            using (var b = new SolidBrush(Color.FromArgb(190, 140, 80))) g.FillEllipse(b, 10.6f, 0.4f, 2.8f, 1.8f);
            Color[] cs = { Color.FromArgb(225, 50, 60), Color.FromArgb(245, 200, 50), Color.FromArgb(60, 130, 230), Color.FromArgb(70, 190, 100) };
            using (var body = new System.Drawing.Drawing2D.GraphicsPath())
            {
                body.AddPolygon(new[] { new PointF(5, 8.2f), new PointF(6.6f, 5.6f), new PointF(17.4f, 5.6f), new PointF(19, 8.2f), new PointF(19, 10.2f), new PointF(12.9f, 19.2f), new PointF(11.1f, 19.2f), new PointF(5, 10.2f) });
                var st2 = g.Save();
                g.SetClip(body, System.Drawing.Drawing2D.CombineMode.Intersect);
                float[] ys = { 5, 8.2f, 11, 14, 17, 20 };
                for (int i = 0; i < 4; i++)
                    using (var b = new SolidBrush(cs[(i + (Spin > 0 ? frame / 2 : 0)) % 4])) g.FillRectangle(b, 4, ys[i], 16, ys[i + 1] - ys[i] + 0.2f);
                using (var b = new SolidBrush(Color.FromArgb(190, 190, 200))) g.FillRectangle(b, 4, 17, 16, 3);
                using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillRectangle(b, 14.5f, 5, 5, 15);          // cien z prawej
                if (Spin > 0) using (var b = new SolidBrush(Color.FromArgb(90, 255, 255, 255))) g.FillEllipse(b, 6, 6.3f, 5, 1.5f);
                g.Restore(st2);
                using (var pen = new Pen(Color.FromArgb(200, 70, 45, 30), 0.6f)) g.DrawPath(pen, body);
            }
            g.Restore(st);
            if (Spin == 0) using (var sh = new SolidBrush(Color.FromArgb(55, 0, 0, 0))) g.FillEllipse(sh, 3, 18.6f, 18, 1.6f);
        }
    }

    // ------------------------------------------------- kret handlarz: wychodzi z kopca, sprzedaje jedna rzecz za monety
    class Mole : Prop
    {
        public string Offer; public int Price; public bool Sold;
        int age;
        readonly int life;
        public int Age { get { return age; } }
        public Mole(int cx, int k, string offer, int price) : base("handlarz", cx, 38, 36, k)
        {
            Offer = offer; Price = price; life = Life.NeedsFast ? 500 : 1500;
            Hat = HatChoice >= 0 ? HatChoice : AutoHat(DateTime.Now, new Random());
        }
        public int Hat;                         // 0 slomkowy, 1 czapka Mikolaja, 2 cylinder z monoklem, 3 jarmulka z pejsami, 4 sztrajml z pejsami
        public static int HatChoice = -1;       // -1: wedlug kalendarza (ustawienia: "Nakrycie kreta handlarza")
        public static readonly string[] HatNames = { "Słomkowy kapelusz", "Czapka Mikołaja", "Cylinder i monokl", "Jarmułka i pejsy", "Sztrajmł i pejsy" };

        // wedlug kalendarza: w szabat i swieta zydowskie sztrajml z pejsami; w grudniu i do Trzech Kroli czapka Mikolaja;
        // w pozostale dni losowo slomkowy kapelusz, cylinder z monoklem albo jarmulka z pejsami
        public static int AutoHat(DateTime d, Random r)
        {
            if (JewishFestive(d)) return 4;
            if (d.Month == 12 || (d.Month == 1 && d.Day <= 6)) return 1;
            int x = r.Next(100);
            return x < 45 ? 0 : x < 70 ? 2 : 3;
        }

        // szabat (od piatku 16:00 do konca soboty) i swieta: Rosz ha-Szana, Jom Kipur, Sukot z Simchat Tora, Chanuka, Pesach, Szawuot
        public static bool JewishFestive(DateTime d)
        {
            if (d.DayOfWeek == DayOfWeek.Saturday || (d.DayOfWeek == DayOfWeek.Friday && d.Hour >= 16)) return true;
            try
            {
                var hc = new System.Globalization.HebrewCalendar();
                var day = d.Date;
                int y = hc.GetYear(day);
                bool leap = hc.IsLeapYear(y);
                int nisan = leap ? 8 : 7, sivan = leap ? 10 : 9;
                int[,] fe = { { 1, 1, 2 }, { 1, 10, 1 }, { 1, 15, 9 }, { 3, 25, 8 }, { nisan, 15, 8 }, { sivan, 6, 2 } };   // miesiac, dzien, ile dni
                for (int i = 0; i < fe.GetLength(0); i++)
                {
                    var st = hc.ToDateTime(y, fe[i, 0], fe[i, 1], 0, 0, 0, 0);
                    if (day >= st && day < st.AddDays(fe[i, 2])) return true;
                    if (day.AddDays(1) == st && d.Hour >= 16) return true;                 // swieto zaczyna sie wieczorem dnia poprzedniego
                }
            }
            catch (Exception) { }
            return false;
        }
        int soldAt = -1;

        // ---- grafika (grafika\kret.png: komorki 114x108 = 3x pole logiczne 38x36, 8 w rzedzie)
        // klatki: 0-6 wynurza sie, 7-10 czeka, 11-14 pokazuje towar, 15-18 dziekuje, 19-25 chowa sie;
        // 26 slomkowy, 27 Mikolaja, 28 cylinder, 29 monokl, 30 nora (tyl), 31 kopiec (przod), 32 tabliczka, 33 jarmulka, 34 pejsy, 35 sztrajml
        static Bitmap art; static bool artTried;
        static Bitmap Art()
        {
            if (!artTried)
            {
                artTried = true;
                try { using (var st = typeof(Mole).Assembly.GetManifestResourceStream("kret.png")) if (st != null) art = new Bitmap(st); }
                catch (Exception) { art = null; }
            }
            return art;
        }

        // przednia czesc kopca (pole 31) - tez jako kopczyk po zakopaniu skarbu
        public static bool DrawMound(Graphics g, RectangleF dest)
        {
            var a = Art(); if (a == null) return false;
            var im = g.InterpolationMode; g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.DrawImage(a, dest, new Rectangle(7 * 114 + 2, 3 * 108 + 84, 110, 24), GraphicsUnit.Pixel);
            g.InterpolationMode = im; return true;
        }
        // przesuniecie nakrycia w dol (piksele pola 152x144) dla klatek 0..25
        static readonly int[] hatDy = { 95, 76, 60, 44, 28, 12, 0, 0, 1, 1, 1, 1, 1, 1, 1, 1, 1, 3, 1, 0, 12, 28, 44, 60, 76, 95 };
        static readonly int[] waitPat = { 0, 0, 0, 0, 0, 1, 0, 0, 0, 2, 2, 2, 0, 0, 3, 3, 3, 0 };
        static void Cell(Graphics g, Bitmap a, int i, float dy)
        {
            g.DrawImage(a, new RectangleF(0, dy, 38, 36), new RectangleF((i % 8) * 114, (i / 8) * 108, 114, 108), GraphicsUnit.Pixel);
        }
        // ktora klatka teraz i czy widac tabliczke
        int Frame(out bool sign)
        {
            sign = false;
            int left = life - age;
            if (age < 7) return age;
            if (left <= 7) return 19 + Math.Min(6, 7 - left);
            if (Sold)
            {
                int t = age - Math.Max(0, soldAt);
                return t < 16 ? 15 + (t / 2) % 4 : 7;
            }
            sign = true;
            int c = (age - 7) % 90;
            if (c >= 66) return 11 + Math.Min(3, (c - 66) / 2);                    // unosi lapke z towarem i trzyma
            return 7 + waitPat[((age - 7) / 2) % waitPat.Length];
        }
        public override bool Persist { get { return false; } }
        public override int State { get { return 0; } set { } }
        protected override bool Animated { get { return true; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 100; } }
        protected override void Step()
        {
            age++;
            if (Sold && age < life - 25) age = life - 25;
            if (Sold && soldAt < 0) soldAt = age;
            if (age >= life) { Social.Log("kret handlarz odszedl"); Close(); }
        }
        protected override void Used() { var l = Social.Instance != null ? Social.Instance.Life : null; if (l != null) l.Buy(this, null); }
        protected override void Render(Graphics g)
        {
            var a = Art();
            if (a == null) { RenderOld(g); return; }
            bool sign; int f = Frame(out sign);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            Cell(g, a, 30, 0);                                                     // wylot nory
            Cell(g, a, f, 0);                                                      // kret
            var st = g.Save();
            g.SetClip(new RectangleF(0, 0, 38, 127 / 4f));                         // nakrycie znika za kopcem razem z kretem
            float dy = hatDy[f] / 4f;
            if (Hat == 2) { Cell(g, a, 28, dy); Cell(g, a, 29, dy); }                    // cylinder z monoklem
            else if (Hat == 3) { Cell(g, a, 34, dy); Cell(g, a, 33, dy); }               // pejsy, jarmulka
            else if (Hat == 4) { Cell(g, a, 34, dy); Cell(g, a, 35, dy); }               // pejsy, sztrajml
            else Cell(g, a, Hat == 1 ? 27 : 26, dy);
            g.Restore(st);
            Cell(g, a, 31, 0);                                                     // przod kopca
            if (f >= 13 && f <= 14 && !Sold)
            {
                // towar nad uniesiona lapka
                string ic = Offer == "nasiona" ? "nasiono" : Offer == "wełna" ? "wełna" : Offer == "smakołyki" ? "kość" : null;
                if (ic != null) ItemArt.Draw(g, ic, new RectangleF(3.2f, 15f - (f == 14 ? 0.6f : 0), 7.5f, 7.5f));
            }
            if (sign && !Sold)
            {
                Cell(g, a, 32, 0);                                                 // tabliczka: pole 26,2..37 x 20,5..27,7
                ItemArt.Draw(g, "moneta", new RectangleF(27.3f, 21.6f, 4.8f, 4.8f));
                using (var fn = new Font("Segoe UI", 5.2f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(70, 40, 15)))
                    g.DrawString(Price.ToString(), fn, b, 32.1f, 20.9f);
            }
        }

        // dawny kret rysowany w kodzie (gdy brak grafiki)
        void RenderOld(Graphics g)
        {
            float up = Math.Min(1, age / 10f) * Math.Min(1, (life - age) / 10f);       // wynurza sie i chowa
            float my = 31 - 19 * up;
            var fur = Color.FromArgb(78, 66, 62);
            var st = g.Save();
            g.SetClip(new RectangleF(0, 0, 38, 31.5f));
            // worek na plecach
            using (var b = new SolidBrush(Color.FromArgb(185, 150, 95))) g.FillEllipse(b, 21, my + 6, 11, 13);
            using (var p = new Pen(Color.FromArgb(120, 90, 50), 0.6f)) g.DrawLine(p, 24, my + 7, 28, my + 5);
            // tulow i glowa
            using (var b = new LinearGradientBrush(new RectangleF(7, my - 1, 20, 26), Color.FromArgb(105, 90, 85), fur, 0f)) g.FillEllipse(b, 8, my, 18, 28);
            using (var b = new SolidBrush(Color.FromArgb(225, 200, 190))) g.FillEllipse(b, 12.5f, my + 13, 9, 12);
            using (var b = new SolidBrush(Color.FromArgb(245, 150, 165))) g.FillEllipse(b, 15, my + 6.6f, 4, 3);
            using (var b = new SolidBrush(Color.Black)) { g.FillEllipse(b, 12.6f, my + 4, 1.5f, 1.5f); g.FillEllipse(b, 19.9f, my + 4, 1.5f, 1.5f); }
            using (var p = new Pen(Color.FromArgb(200, 230, 230, 230), 0.3f)) { g.DrawLine(p, 14.5f, my + 8, 9, my + 7); g.DrawLine(p, 14.5f, my + 8.8f, 9, my + 10); g.DrawLine(p, 19.5f, my + 8, 25, my + 7); g.DrawLine(p, 19.5f, my + 8.8f, 25, my + 10); }
            // slomkowy kapelusz
            using (var b = new SolidBrush(Color.FromArgb(225, 195, 110))) { g.FillEllipse(b, 6.5f, my + 0.4f, 21, 4); g.FillPie(b, 11, my - 4.5f, 12, 11, 180, 180); }
            using (var b = new SolidBrush(Color.FromArgb(200, 50, 55))) g.FillRectangle(b, 11.4f, my - 0.4f, 11.2f, 1.3f);
            // lapki
            using (var b = new SolidBrush(Color.FromArgb(240, 185, 180))) { g.FillEllipse(b, 6, my + 14, 5, 3.4f); g.FillEllipse(b, 23, my + 14, 5, 3.4f); }
            g.Restore(st);
            // kopiec
            using (var b = new LinearGradientBrush(new RectangleF(1, 27, 36, 10), Color.FromArgb(135, 90, 50), Color.FromArgb(66, 42, 24), 90f)) g.FillPie(b, 2, 28, 34, 16, 180, 180);
            // tabliczka z cena
            if (up > 0.9f && !Sold)
            {
                using (var b = new SolidBrush(Color.FromArgb(240, 235, 215, 170))) g.FillRectangle(b, 26, 16, 12, 8);
                using (var p = new Pen(Color.FromArgb(120, 80, 40), 0.5f)) { g.DrawRectangle(p, 26, 16, 12, 8); g.DrawLine(p, 32, 24, 32, 30); }
                ItemArt.Draw(g, "moneta", new RectangleF(26.6f, 17, 5.6f, 5.6f));
                using (var f = new Font("Segoe UI", 5.2f, FontStyle.Bold, GraphicsUnit.Pixel)) using (var b = new SolidBrush(Color.FromArgb(60, 35, 15))) g.DrawString(Price.ToString(), f, b, 31.2f, 16.2f);
            }
        }
    }

    // ------------------------------------------------- ptak: przylatuje, dziobie i odlatuje
    class Bird : AlphaForm
    {
        public static Bird Current;
        readonly int k, floor; readonly Bitmap bmp; readonly Timer timer;
        double x, y; readonly int target, dir; int state, frame, peck;      // 0 leci, 1 dziobie, 2 odlatuje
        public bool Reward;
        public bool Landed { get { return state == 1; } }
        public int CX { get { return (int)x; } }
        public int Floor { get { return floor; } }

        public Bird(int k, Random r)
        {
            this.k = k; Text = "ptak";
            var wa = Screen.PrimaryScreen.WorkingArea;
            floor = wa.Bottom;
            dir = r.Next(2) == 0 ? 1 : -1;
            target = wa.Left + wa.Width / 5 + r.Next(wa.Width * 3 / 5);
            x = dir > 0 ? wa.Left - 30 * k : wa.Right + 30 * k; y = wa.Bottom - wa.Height * 0.45;
            bmp = new Bitmap(22 * k, 16 * k, PixelFormat.Format32bppArgb);
            timer = new Timer { Interval = 50 };
            timer.Tick += (s, e) => Step();
            Current = this;
            FormClosed += (s, e) => { timer.Stop(); if (Current == this) Current = null; };
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public void Start() { Show(); PaintBird(); timer.Start(); }
        public void Scare() { if (state == 1) { state = 2; Dzwieki.Play("skrzydla"); } }

        void Step()
        {
            frame++;
            if (state == 0)
            {
                double dx = target - x, dy = floor - y, d = Math.Sqrt(dx * dx + dy * dy), sp = 3.2 * k;
                if (d < sp) { x = target; y = floor; state = 1; peck = 0; Dzwieki.Play("ptak"); }
                else { x += dx / d * sp; y += dy / d * sp; }
            }
            else if (state == 1) { if (++peck > 280) { Reward = true; state = 2; Dzwieki.Play("skrzydla"); } }
            else
            {
                x += dir * 3.4 * k; y -= 1.7 * k;
                var vs = SystemInformation.VirtualScreen;
                if (y < vs.Top - 20 * k || x < vs.Left - 40 * k || x > vs.Right + 40 * k) { Close(); return; }
            }
            PaintBird();
        }

        // ---- klatki rysunkowego rudzika (grafika\ptaszek-klatki.png wkompilowana do programu):
        // rzad 0 lot: skrzydlo w gore, w tyl, w dol, powrot; rzad 1 ziemia: stanie, pochylenie, dziobanie, prostowanie
        static Bitmap atlas; static bool atlasTried;
        static readonly Dictionary<string, Bitmap> frames = new Dictionary<string, Bitmap>();
        static Bitmap Frame(int row, int col, int k, bool mirror)
        {
            if (!atlasTried)
            {
                atlasTried = true;
                try
                {
                    using (var st = typeof(Bird).Assembly.GetManifestResourceStream("ptaszek-klatki.png"))
                        if (st != null) atlas = new Bitmap(st);
                }
                catch (Exception) { atlas = null; }
            }
            if (atlas == null) return null;
            string key = row + "/" + col + "/" + k + "/" + mirror;
            Bitmap b;
            if (frames.TryGetValue(key, out b)) return b;
            int cw = atlas.Width / 4, ch = atlas.Height / 2;
            b = new Bitmap(22 * k, 16 * k, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.DrawImage(atlas, new Rectangle(0, 0, b.Width, b.Height), new Rectangle(col * cw, row * ch, cw, ch), GraphicsUnit.Pixel);
            }
            if (mirror) b.RotateFlip(RotateFlipType.RotateNoneFlipX);
            frames[key] = b;
            return b;
        }

        void PaintBird()
        {
            bool flying = state != 1;
            // lot: 4 polozenia skrzydla po 100 ms; ziemia: cykl 900 ms - pochyla sie, dziobie, prostuje i stoi
            int ph = peck % 18;
            var art = flying ? Frame(0, (frame / 2) % 4, k, dir < 0)
                             : Frame(1, ph < 2 ? 1 : ph < 6 ? 2 : ph < 8 ? 3 : 0, k, dir < 0);
            if (art != null)
            {
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent);
                    g.DrawImageUnscaled(art, 0, flying ? 0 : k);        // na ziemi stopy dokladnie na podlozu
                }
                Draw(bmp, 255, (int)x - 11 * k, (int)y - 16 * k);
                return;
            }
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(k, k);
                if (dir < 0) { g.TranslateTransform(22, 0); g.ScaleTransform(-1, 1); }
                bool fly = state != 1;
                bool down = !fly && (peck / 6) % 3 == 0;                       // dziobie
                var back = Color.FromArgb(120, 88, 60); var breast = Color.FromArgb(232, 110, 50);
                if (!fly) using (var p = new Pen(Color.FromArgb(90, 60, 40), 0.5f)) { g.DrawLine(p, 10, 12, 9.5f, 15.6f); g.DrawLine(p, 12, 12, 12.5f, 15.6f); }
                using (var b = new SolidBrush(back)) g.FillPolygon(b, new[] { new PointF(1, fly ? 8 : 6), new PointF(7, 8), new PointF(7, 10.5f) });     // ogon
                using (var b = new SolidBrush(back)) g.FillEllipse(b, 5, 6, 11, 7.5f);
                using (var b = new SolidBrush(breast)) g.FillEllipse(b, 9.5f, 8, 6.5f, 5.2f);
                float hx = down ? 15 : 14, hy = down ? 8.5f : 3.5f;
                using (var b = new SolidBrush(back)) g.FillEllipse(b, hx, hy, 5.5f, 5.2f);
                using (var b = new SolidBrush(breast)) g.FillEllipse(b, hx + 1.6f, hy + 2.6f, 3.4f, 2.6f);
                using (var b = new SolidBrush(Color.Black)) g.FillEllipse(b, hx + 3.2f, hy + 1.4f, 1.1f, 1.1f);
                using (var b = new SolidBrush(Color.FromArgb(240, 190, 50))) g.FillPolygon(b, down ? new[] { new PointF(hx + 4, hy + 4), new PointF(hx + 5.5f, hy + 4), new PointF(hx + 5.6f, hy + 7) } : new[] { new PointF(hx + 5, hy + 2), new PointF(hx + 7.6f, hy + 3), new PointF(hx + 5, hy + 3.8f) });
                using (var b = new SolidBrush(Color.FromArgb(92, 66, 44)))
                {
                    if (fly) { bool upw = (frame / 2) % 2 == 0; g.FillPolygon(b, upw ? new[] { new PointF(7, 8), new PointF(13, 8), new PointF(9, 0.5f) } : new[] { new PointF(7, 9), new PointF(13, 9), new PointF(8, 15.5f) }); }
                    else g.FillEllipse(b, 6.5f, 7, 7, 4);
                }
            }
            Draw(bmp, 255, (int)x - 11 * k, (int)y - 16 * k);
        }
    }

    partial class Life
    {
        public static readonly string[] StockKinds = { "patyk", "kamień", "moneta", "kość", "nasiono", "wełna", "kryształ" };
        public readonly Dictionary<string, int> Stock = new Dictionary<string, int>();
        readonly Dictionary<IPet, string> carry = new Dictionary<IPet, string>();
        readonly Dictionary<IPet, int> nextDig = new Dictionary<IPet, int>();
        IPet searcher, lastSearcher; string searchFor; int searchTries; string forcedFind;      // zwierzak, ktory szuka brakujacego materialu
        string wanted; int wantedUntil, forceDigAt, hutAt, plantAt, birdAt, moleAt, woolAt, quilAt;
        bool worldStarted;
        public bool TestEvents;           // test: ptak i handlarz od razu

        public int Have(string kind) { int n; Stock.TryGetValue(kind, out n); return n; }
        public void Give(string kind, int n)
        {
            Stock[kind] = Have(kind) + n;
            if (kind == wanted) { wanted = null; searcher = lastSearcher = null; }        // znalezione - szukanie skonczone
        }
        public bool Take(string kind, int n) { if (Have(kind) < n) return false; Stock[kind] = Have(kind) - n; return true; }
        void Want(string kind, int now) { if (wanted != kind || now - wantedUntil > 0) Social.Log("potrzebny material: " + kind); wanted = kind; wantedUntil = now + 60000; }

        IEnumerable<string> StockLines() { foreach (var kv in Stock) yield return "stock\t" + kv.Key + "\t" + kv.Value; }
        public string StockText() { return string.Join("  ·  ", StockKinds.Where(s => Have(s) > 0).Select(s => s + " " + Have(s)).ToArray()); }

        static bool OnFloor(IPet p)
        {
            var wa = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            return Math.Abs(p.Feet - wa.Bottom) <= 8;
        }

        static readonly Dictionary<string, string> FindEmote = new Dictionary<string, string>
            { { "patyk", "stick" }, { "kamień", "stone" }, { "moneta", "coin" }, { "kość", "bone" }, { "nasiono", "seed" }, { "kryształ", "gem" }, { "wełna", "star" } };

        // ------------------------------------------------- kopanie
        bool Dig(IPet p, int now)
        {
            if (!p.Free || !OnFloor(p)) return false;
            if (!p.Play("bury")) { if (!p.Play("sniff")) p.Bop(); }
            DirtMound.Put(p.CX + p.Facing * p.BodyWidth / 3, p.Feet, ScaleK);
            Dzwieki.Play("lopata");
            Fun(p, 0.1);
            string item;
            int r = rnd.Next(100);
            if (forcedFind != null) item = forcedFind;
            else if (wanted != null && now - wantedUntil < 0 && rnd.Next(100) < 60) item = wanted;
            else item = r < 28 ? "patyk" : r < 52 ? "kamień" : r < 72 ? "moneta" : r < 80 ? "kość" : r < 94 ? "nasiono" : "kryształ";
            Later(1800, () =>
            {
                if (!p.Alive) { Give(item, 1); return; }
                EmoteBubble.Show(p, FindEmote[item]);
                if (item == "moneta") Dzwieki.Play("moneta");
                if (item == "kryształ" || item == "kość") { p.Bop(); Cheer(p, 0.1); }
                Social.Log("wykopal: " + Of(p).Name + " - " + item);
                var chest = Find<Chest>();
                if (chest != null && SameFloor(p, chest) && !errands.ContainsKey(p)) { carry[p] = item; GoTo(p, chest, Environment.TickCount); }      // zajety czyms innym odklada od razu
                else Give(item, 1);
            });
            return true;
        }

        // zamiast kopac, zwierzak sadzi nasiono z zapasow (najwyzej trzy rosliny naraz)
        bool TryPlant(IPet p, int now)
        {
            if (Have("nasiono") <= 0 || now - plantAt < 0 || !p.Free || !OnFloor(p)) return false;
            if (Prop.All.Count(o => o is Plant && !o.IsDisposed) >= 3) return false;
            // szuka wolnego kawalka ziemi: najpierw tuz przed soba, potem coraz dalej
            var wa = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            int x = 0; bool found = false;
            for (int tries = 0; tries < 25 && !found; tries++)
            {
                x = tries == 0 ? p.CX + p.Facing * p.BodyWidth / 2 : p.CX + rnd.Next(-40 * tries, 40 * tries + 1);
                x = Math.Max(wa.Left + 30 * ScaleK, Math.Min(wa.Right - 30 * ScaleK, x));
                found = true;
                foreach (var o in Prop.All) if (Math.Abs(o.CX - x) < o.PixW / 2 + 24 * ScaleK) { found = false; break; }
            }
            if (!found) return false;
            Take("nasiono", 1);
            plantAt = now + (NeedsFast ? 15000 : 3 * 60000);
            if (!p.Play("bury")) p.Bop();
            EmoteBubble.Show(p, "seed");
            Later(1500, () => PlaceProp("roślina", x));
            Social.Log("posadzil nasiono: " + Of(p).Name);
            return true;
        }

        IPet FreePet(List<IPet> all, Func<IPet, bool> busy, int nearX)
        {
            IPet who = null; int best = int.MaxValue;
            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || fetching.ContainsKey(p) || !OnFloor(p)) continue;
                int d = (nearX == int.MinValue ? 0 : Math.Abs(p.CX - nearX)) + rnd.Next(300);
                if (d < best) { best = d; who = p; }
            }
            return who;
        }

        // ------------------------------------------------- rzeczy z tego pliku: co robi zwierzak, gdy do nich dojdzie
        bool UseWorldProp(IPet p, Traits t, Prop o, int now)
        {
            var chest = o as Chest; var hut = o as Hut; var plant = o as Plant; var top = o as SpinTop; var mole = o as Mole;
            if (chest != null)
            {
                string item;
                if (!carry.TryGetValue(p, out item)) return true;
                carry.Remove(p); Give(item, 1);
                chest.Flash = 6; chest.Redraw(); Dzwieki.Play("skrzynia");
                Social.Log("wklada do skrzyni: " + t.Name + " - " + item + " (razem " + Have(item) + ")");
            }
            else if (hut != null)
            {
                if (hut.Done)
                {
                    hut.Passage();
                    var xh = p as XmlPet;
                    if (xh != null && Math.Abs(p.CX - hut.CX) >= hut.DoorHalf) xh.SnapTo(hut.CX);       // wchodzi do srodka, nie staje obok
                    if (t.Tired > 0.25 || t.Cold > 0.4) { p.Doze(); EmoteBubble.Show(p, "zzz"); Social.Log("odpoczywa w domku: " + t.Name); }
                    return true;
                }
                if (!Take(hut.NeedMaterial, 1)) return true;
                string what = Hut.Steps[hut.Stage];
                hut.Stage++; hut.Redraw(); Dzwieki.Play("mlotek");
                if (!p.Play("bury")) p.Bop();
                EmoteBubble.Show(p, "star");
                Fun(p, 0.2); Cheer(p, 0.04);
                Social.Log("domek: " + t.Name + " buduje: " + what + " (" + hut.Stage + "/" + Hut.Steps.Length + ")");
                if (hut.Done)
                {
                    Tray("Domek gotowy! Zwierzaki będą w nim spać.");
                    foreach (var q0 in World.Pets()) { var q = q0; if (q.Sleeping) continue; Cheer(q, 0.15); Later(500 + rnd.Next(900), () => { if (q.Alive && q.Free) { q.Bop(); EmoteBubble.Show(q, "heart"); } }); }
                }
            }
            else if (plant != null)
            {
                if (plant.Fruit <= 0) return true;
                plant.Fruit--; plant.Redraw();
                p.Eat(); Feed(p, 0.6); Cheer(p, 0.05); Dzwieki.Play("chrupanie", 600);
                EmoteBubble.Show(p, "apple");
                Social.Log("zrywa jablko z jablonki: " + t.Name);
            }
            else if (top != null && tidyTops.Remove(p)) PutTopAway(p, top);
            else if (top != null)
            {
                if (rnd.Next(100) < 35)
                {
                    // traca baczka lapka: baczek jedzie po krawedzi (i moze z niej spasc)
                    int d = top.CX >= p.CX ? 1 : -1;
                    if (!p.Play("kick")) p.Bop();
                    top.Push(d * (1.6 + rnd.NextDouble() * 1.4), 1.2 + rnd.NextDouble());
                    Fun(p, 0.3);
                    EmoteBubble.Show(p, "ball");
                    Social.Log("traca baczka: " + t.Name);
                }
                else
                {
                    top.Twirl(); p.Bop(); Fun(p, 0.4);
                    EmoteBubble.Show(p, "note");
                    Social.Log("kreci baczkiem: " + t.Name);
                }
            }
            else if (mole != null) Buy(mole, p);
            else return false;
            return true;
        }

        // ------------------------------------------------- handlarz
        public bool Buy(Mole m, IPet buyer)
        {
            if (m.Sold || m.IsDisposed) return false;
            if (Have("moneta") < m.Price)
            {
                if (buyer == null) Tray("Za mało monet: " + m.Offer + " kosztuje " + m.Price + ", w skrzyni jest " + Have("moneta") + ".");
                return false;
            }
            Take("moneta", m.Price); m.Sold = true;
            switch (m.Offer)
            {
                case "nasiona": Give("nasiono", 2); break;
                case "wełna": Give("wełna", 2); break;
                case "bączek": var t = PlaceProp("bączek", m.CX + (m.CX > Screen.PrimaryScreen.WorkingArea.Left + 300 ? -1 : 1) * 40 * ScaleK) as SpinTop; if (t != null) t.Twirl(); break;
                default:
                    foreach (var p in World.Pets()) { Feed(p, 0.5); Cheer(p, 0.1); if (!p.Sleeping) EmoteBubble.Show(p, "heart"); }
                    break;
            }
            if (buyer != null) { buyer.Bop(); EmoteBubble.Show(buyer, "coin"); }
            Tray("Kupiono u kreta: " + m.Offer + " za " + m.Price + " monet.");
            return true;
        }

        void SpawnMole(List<IPet> all)
        {
            var offers = new List<KeyValuePair<string, int>> { new KeyValuePair<string, int>("nasiona", 3), new KeyValuePair<string, int>("smakołyki", 4), new KeyValuePair<string, int>("wełna", 3) };
            if (!HasProp("bączek")) { offers.Add(new KeyValuePair<string, int>("bączek", 6)); offers.Add(new KeyValuePair<string, int>("bączek", 6)); }
            var o = offers[rnd.Next(offers.Count)];
            var wa = Screen.PrimaryScreen.WorkingArea;
            int cx = wa.Left + wa.Width / 2;
            for (int tries = 0; tries < 30; tries++)
            {
                cx = wa.Left + 100 + rnd.Next(Math.Max(1, wa.Width - 200));
                bool free = true;
                foreach (var p in Prop.All) if (Math.Abs(p.CX - cx) < p.PixW / 2 + 70 * ScaleK) { free = false; break; }
                if (free) break;
            }
            var m = new Mole(cx, ScaleK, o.Key, o.Value);
            m.Start();
            Tray("Przyszedł kret handlarz: " + o.Key + " za " + o.Value + " monet (macie " + Have("moneta") + "). Kliknij go, żeby kupić.");
            foreach (var p in all) if (!p.Sleeping && p.Free && Math.Abs(p.CX - cx) < 900) { EmoteBubble.Show(p, "?"); p.FaceTo(Math.Sign(cx - p.CX)); }
        }

        // ------------------------------------------------- co sekunde
        void WorldTick(List<IPet> all, int now, Func<IPet, bool> busy, double dt)
        {
            if (!worldStarted)
            {
                worldStarted = true;
                if (Stock.Count == 0) { Give("patyk", 4); Give("kamień", 3); Give("moneta", 2); Give("nasiono", 1); }       // na dobry poczatek
                birdAt = now + (TestEvents ? 12000 : (3 + rnd.Next(4)) * 60000);
                moleAt = now + (TestEvents ? 25000 : (8 + rnd.Next(8)) * 60000);
                woolAt = now + (NeedsFast ? 15000 : 6 * 60000);
                plantAt = now + (NeedsFast ? 8000 : 60000);
            }
            ToysTick(all, now, busy);
            MebleTick(all, now, busy);
            // niesione rzeczy, ktore nie dotarly do skrzyni, i tak nie przepadaja
            foreach (var kv in carry.ToList()) if (!errands.ContainsKey(kv.Key) || !kv.Key.Alive) { carry.Remove(kv.Key); Give(kv.Value, 1); }

            // kopanie: z ciekawosci co kilka minut, a gdy brakuje materialu - od razu
            foreach (var p in all)
            {
                int at;
                var t = Of(p);
                if (!nextDig.TryGetValue(p, out at)) { nextDig[p] = now + (NeedsFast ? 6000 + rnd.Next(10000) : 60000 + rnd.Next(180000)); continue; }
                if (now - at < 0 || p.Sleeping || busy(p) || errands.ContainsKey(p)) continue;
                if (TryPlant(p, now)) { nextDig[p] = now + (NeedsFast ? 10000 : 120000); continue; }
                if (!Dig(p, now)) { nextDig[p] = now + 20000; continue; }
                nextDig[p] = now + (NeedsFast ? 12000 + rnd.Next(10000) : (int)((180000 + rnd.Next(240000)) * (1.5 - t.Curious)));
            }
            // brakuje materialu: jeden zwierzak (najbardziej ciekawski z wolnych) idzie go szukac - weszy, przechodzi kawalek i kopie,
            // az znajdzie (pierwsza proba 60%, kolejne na pewno)
            if (wanted != null && now - wantedUntil < 0 && now - forceDigAt >= 0)
            {
                if (searcher != null && (!searcher.Alive || searchFor != wanted || searcher.Sleeping || busy(searcher) || errands.ContainsKey(searcher) || !OnFloor(searcher))) searcher = null;
                if (searcher == null)
                {
                    IPet best = null; double bc = -1;
                    foreach (var q in all)
                    {
                        if (!q.Free || q.Sleeping || busy(q) || errands.ContainsKey(q) || !OnFloor(q)) continue;
                        double c = Of(q).Curious + rnd.NextDouble() * 0.3;
                        if (c > bc) { bc = c; best = q; }
                    }
                    if (best != null && best == lastSearcher && searchFor == wanted) searcher = best;     // ten sam szuka dalej
                    else if (best != null)
                    {
                        searcher = lastSearcher = best; searchFor = wanted; searchTries = 0;
                        EmoteBubble.Show(best, FindEmote.ContainsKey(wanted) ? FindEmote[wanted] : "?");
                        Social.Log("szuka materialu: " + Of(best).Name + " - " + wanted);
                    }
                }
                var p = searcher;
                if (p != null && p.Free)
                {
                    searchTries++;
                    forceDigAt = now + (NeedsFast ? 4000 : 9000);
                    p.WalkTowards(rnd.Next(2) == 0 ? -1 : 1);                       // przechodzi kawalek w poszukiwaniu
                    string want = wanted;
                    Later(2200, () =>
                    {
                        if (!p.Alive || searcher != p || wanted != want) return;
                        if (!p.Play("sniff")) p.Bop();
                        Later(900, () =>
                        {
                            if (!p.Alive || searcher != p || wanted != want) return;
                            forcedFind = searchTries >= 2 ? want : null;
                            Dig(p, Environment.TickCount);
                            forcedFind = null;
                        });
                    });
                }
            }
            else if (searcher != null) searcher = null;

            // welna od owcy, kocyk z welny
            if (now - woolAt >= 0)
            {
                woolAt = now + (NeedsFast ? 20000 : 8 * 60000);
                var sheep = all.FirstOrDefault(p => p.IsSheep && !p.Sleeping);
                if (sheep != null) { Give("wełna", 1); EmoteBubble.Show(sheep, "star"); Social.Log("owca dala klebek welny (razem " + Have("wełna") + ")"); }
            }
            if (SelfCare[NCold] && Have("wełna") >= 3 && Find<Blanket>() == null && now - quilAt >= 0)
            {
                quilAt = now + 30000;
                var p = FreePet(all, busy, int.MinValue);
                if (p != null)
                {
                    Take("wełna", 3);
                    if (!p.Play("bury")) p.Bop();
                    PlaceProp("kocyk", p.CX + p.Facing * (p.BodyWidth / 2 + 24 * ScaleK));
                    EmoteBubble.Show(p, "star");
                    Social.Log("uszyl kocyk z welny: " + Of(p).Name);
                }
            }

            HutTick(all, now, busy);

            // baczek: kto patrzy, ten sie nie nudzi
            var top = Find<SpinTop>();
            if (top != null && top.Spin > 0)
                foreach (var p in all) if (!p.Sleeping && SameFloor(p, top) && Math.Abs(p.CX - top.CX) < 500) Fun(p, dt / 60.0);

            BirdTick(all, now, busy);

            // kret handlarz
            var mole = Find<Mole>();
            if (mole == null && now - moleAt >= 0) { moleAt = now + (TestEvents ? 90000 : (30 + rnd.Next(25)) * 60000); SpawnMole(all); }
            else if (mole != null && !mole.Sold && mole.Age > 200 && SelfCare[NBored] && Have("moneta") >= mole.Price && !errands.Values.Any(e => e.Target == mole))
            {
                // zwierzaki, ktore radza sobie same, same tez robia zakupy
                var p = FreePet(all, busy, mole.CX);
                if (p != null && SameFloor(p, mole)) GoTo(p, mole, now);
            }
        }

        void HutTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var hut = Find<Hut>();
            if (hut == null) return;
            if (hut.Done)
            {
                int inside = 0;
                foreach (var p in all) if (p.Sleeping && Math.Abs(p.Feet - hut.Bottom) <= 10 && Math.Abs(p.CX - hut.CX) < hut.DoorHalf) inside++;
                if (inside != hut.Inside)
                {
                    if (inside > hut.Inside) { hut.ToTop(); Social.Log("spi w domku (zwierzakow: " + inside + ")"); }
                    hut.Occupants(inside); hut.Redraw();
                }
                return;
            }
            if (hut.Hurry) { hut.Hurry = false; hutAt = now; }
            if (now - hutAt < 0 || errands.Values.Any(e => e.Target == hut)) return;
            string mat = hut.NeedMaterial;
            if (Have(mat) <= 0) { Want(mat, now); return; }
            IPet who = null; int best = int.MaxValue;
            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || !SameFloor(p, hut)) continue;
                int d = Math.Abs(p.CX - hut.CX) + rnd.Next(300);
                if (d < best) { best = d; who = p; }
            }
            if (who == null) return;
            hutAt = now + (NeedsFast ? 2000 : 8000 + rnd.Next(8000));
            GoTo(who, hut, now);
            EmoteBubble.Show(who, mat == "kamień" ? "stone" : "stick");
        }

        // cieplo w domku
        bool InHut(IPet p)
        {
            var hut = Find<Hut>();
            return hut != null && hut.Done && Math.Abs(p.Feet - hut.Bottom) <= 10 && Math.Abs(p.CX - hut.CX) < hut.DoorHalf;
        }

        void BirdTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var b = Bird.Current;
            if (b == null)
            {
                if (now - birdAt < 0) return;
                birdAt = now + (TestEvents ? 60000 : (12 + rnd.Next(14)) * 60000);
                new Bird(ScaleK, rnd).Start();
                Dzwieki.Play("ptak");
                Social.Log("przylecial ptak");
                return;
            }
            if (b.Reward) { b.Reward = false; Give("nasiono", 1); Social.Log("ptak zostawil nasionko (razem " + Have("nasiono") + ")"); }
            if (!b.Landed) return;
            foreach (var p in all)
            {
                if (p.Sleeping || Math.Abs(p.Feet - b.Floor) > 10) continue;
                int dx = b.CX - p.CX, d = Math.Abs(dx);
                if (d < p.BodyWidth / 2 + 45 * ScaleK)
                {
                    b.Scare(); Fun(p, 0.25);
                    EmoteBubble.Show(p, "!");
                    Social.Log("sploszyl ptaka: " + Of(p).Name);
                    return;
                }
                var t = Of(p);
                if (d < 1000 && p.Free && !busy(p) && !errands.ContainsKey(p) && (t.Curious > 0.45 || IsCat(p)) && Cd(p, "ptak", now, 3000))
                {
                    if (IsCat(p)) p.WalkTowards(Math.Sign(dx)); else p.RunTowards(Math.Sign(dx));       // kot sie skrada, reszta biegnie
                    if (Cd(p, "ptak-dymek", now, 30000)) EmoteBubble.Show(p, IsCat(p) ? "!" : "?");
                }
            }
        }
    }
}
