// Rzeczy dla zwierzakow: miska (glod), kocyk i ognisko (zimno), balia (czystosc), choinka ubierana krok po kroku.
// Kazda potrzebe mozna ustawic: zwierzaki radza sobie same albo potrzebuja pomocy czlowieka.
// Rzeczy przesuwa sie lewym przyciskiem, klikniecie = uzupelnienie (karma, drewno, woda, ozdoba), prawy przycisk = sprzatniecie.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    abstract class Prop : AlphaForm
    {
        public static readonly List<Prop> All = new List<Prop>();
        public readonly string Kind;
        protected readonly int k;
        protected readonly int LW, LH;        // rozmiar w pikselach logicznych
        int px, floorY;
        readonly Bitmap bmp;
        readonly Timer timer;
        protected int frame;
        bool down, moved; int grabX; Point downAt;

        public int CX { get { return px + LW * k / 2; } }
        public new int Bottom { get { return floorY; } }
        public int PixW { get { return LW * k; } }
        public abstract int State { get; set; }
        protected virtual bool Animated { get { return false; } }
        protected virtual bool Smooth { get { return false; } }
        public virtual bool Persist { get { return true; } }       // zapisywane w pamieci
        public virtual bool Unique { get { return true; } }        // tylko jedna taka rzecz naraz
        protected virtual int Interval { get { return 250; } }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        public void ToTop() { if (IsHandleCreated) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13); }      // nad zwierzaka: bez ruchu, rozmiaru i aktywacji

        protected Prop(string kind, int cx, int lw, int lh, int k)
        {
            Kind = kind; this.k = k; LW = lw; LH = lh;
            Text = kind;
            bmp = new Bitmap(lw * k, lh * k, PixelFormat.Format32bppArgb);
            MoveTo(cx, Cursor.Position.Y);
            sup = Ground2.FloorSupport(floorY);
            timer = new Timer { Interval = Interval };
            timer.Tick += (s, e) => { frame++; Step(); if (Animated) Redraw(); };
            All.Add(this);
            FormClosed += (s, e) => { timer.Stop(); All.Remove(this); };
        }

        protected void MoveTo(int cx, int y)
        {
            var wa = Screen.FromPoint(new Point(cx, y)).WorkingArea;
            px = Math.Max(wa.Left, Math.Min(wa.Right - LW * k, cx - LW * k / 2));
            floorY = wa.Bottom;
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Start() { Show(); Redraw(); timer.Start(); }

        public void Redraw()
        {
            if (IsDisposed) return;
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (Smooth) g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(k, k);
                Render(g);
            }
            Draw(bmp, 255, px, floorY - LH * k);
        }

        protected abstract void Render(Graphics g);

        // test: obraz przedmiotu w biezacym stanie (katalog grafik)
        public Bitmap Snapshot()
        {
            var b = new Bitmap(LW * k, LH * k, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.PixelOffsetMode = PixelOffsetMode.Half;
                if (Smooth) g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(k, k);
                Render(g);
            }
            return b;
        }
        protected virtual void Step() { }
        protected virtual void Used() { }           // klikniecie czlowieka

        // ---- przedmioty do rzucania (np. baczek): da sie je podniesc mysza i rzucic, spadaja na pasek zadan albo krawedz okna
        protected virtual bool Throwable { get { return false; } }
        protected virtual void Landed(double impact) { }          // impact: predkosc w chwili uderzenia (px na krok / k)
        Support sup;                                               // na czym lezy (null = w powietrzu)
        bool held; double fx, fb, vx, vy; Point lastCur; Timer phys;
        public bool Held { get { return held; } }
        public bool InAir { get { return held || sup == null; } }

        // pchniecie (zwierzak traca lapka): poziomo i troche w gore
        public void Push(double pvx, double pvy)
        {
            if (!Throwable || held) return;
            vx = pvx * k; vy = -pvy * k; sup = null;
            StartPhys();
        }

        void StartPhys()
        {
            fx = CX; fb = floorY;
            if (phys == null) { phys = new Timer { Interval = 30 }; phys.Tick += (s, e) => PhysStep(); FormClosed += (s, e) => phys.Stop(); }
            phys.Start();
        }

        void Place()
        {
            var vs = SystemInformation.VirtualScreen;
            fx = Math.Max(vs.Left + PixW / 2, Math.Min(vs.Right - PixW / 2, fx));
            px = (int)Math.Round(fx) - PixW / 2; floorY = (int)Math.Round(fb);
            Redraw();
        }

        void PhysStep()
        {
            if (IsDisposed) return;
            var vs = SystemInformation.VirtualScreen;
            if (held)
            {
                var c = Cursor.Position;
                vx = vx * 0.4 + (c.X - lastCur.X) * 0.6; vy = vy * 0.4 + (c.Y - lastCur.Y) * 0.6;
                lastCur = c;
                fx = c.X; fb = c.Y + LH * k / 2.0;                 // trzymany za srodek
                Place();
                return;
            }
            if (sup == null)
            {
                double oldB = fb;
                vy = Math.Min(vy + 0.35 * k, 16 * k);
                fx += vx; fb += vy;
                if (fx - PixW / 2 < vs.Left || fx + PixW / 2 > vs.Right) vx = -vx * 0.6;
                if (fb - LH * k < vs.Top) { fb = vs.Top + LH * k; vy = Math.Abs(vy) * 0.4; }
                if (vy > 0)
                {
                    var l = Ground2.FindLanding(null, (int)fx, (int)oldB, (int)fb, true);
                    if (l != null)
                    {
                        double impact = vy / k;
                        fb = l.Y;
                        if (vy > 3 * k) { vy = -vy * 0.35; vx *= 0.7; }          // male odbicie
                        else { vy = 0; sup = l; }
                        Landed(impact);
                    }
                    else if (fb > vs.Bottom + 100) { fb = Ground2.FloorAt((int)fx, vs.Bottom - 2); vy = 0; sup = Ground2.FloorSupport((int)fb); }
                }
            }
            else
            {
                fx += vx; vx *= 0.9;
                if (Math.Abs(vx) < 0.1) vx = 0;
                if (fx - PixW / 2 < vs.Left || fx + PixW / 2 > vs.Right) vx = -vx * 0.5;
                int dx, nf;
                if (Ground2.Validate(sup, (int)fx, (int)fb, out dx, out nf)) { fx += dx; fb = nf; }
                else { sup = null; vy = 0; }                       // zsunal sie z krawedzi albo okno zniknelo
                if (sup != null && sup.Kind == Support.Floor && vx == 0) { Place(); phys.Stop(); return; }   // spoczywa na pasku zadan
            }
            Place();
        }

        protected static void F(Graphics g, Color c, float x, float y, float w, float h) { using (var b = new SolidBrush(c)) g.FillRectangle(b, x, y, w, h); }
        protected static void Poly(Graphics g, Color c, params float[] xy)
        {
            var pts = new PointF[xy.Length / 2];
            for (int i = 0; i < pts.Length; i++) pts[i] = new PointF(xy[i * 2], xy[i * 2 + 1]);
            using (var b = new SolidBrush(c)) g.FillPolygon(b, pts);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right) { Social.Log("sprzatnieto: " + Kind); Close(); return; }
            if (e.Button != MouseButtons.Left) return;
            down = true; moved = false; downAt = Cursor.Position; grabX = downAt.X - CX;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!down) return;
            var c = Cursor.Position;
            if (Math.Abs(c.X - downAt.X) > 4 || (Throwable && Math.Abs(c.Y - downAt.Y) > 4)) moved = true;
            if (!moved) return;
            if (Throwable)
            {
                if (!held) { held = true; sup = null; vx = vy = 0; lastCur = c; StartPhys(); Social.Log("podniesiono: " + Kind); }
                return;                                            // reszte robi PhysStep
            }
            MoveTo(c.X - grabX, c.Y); Redraw();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!down) return;
            down = false;
            if (held)
            {
                held = false;
                double max = 14 * k;
                vx = Math.Max(-max, Math.Min(max, vx)); vy = Math.Max(-max, Math.Min(max, vy));
                Social.Log("rzucono: " + Kind);
                return;
            }
            if (!moved) { Used(); Redraw(); }
        }
    }

    // ------------------------------------------------- miska z karma
    class Bowl : Prop
    {
        public const int Full = 4;
        public int Food = Full;
        public int EmptyAt;
        public Bowl(int cx, int k) : base("miska", cx, 22, 11, k) { }
        public override int State { get { return Food; } set { Food = Math.Max(0, Math.Min(Full, value)); } }
        protected override void Used() { Food = Full; Social.Log("miska napelniona przez czlowieka"); }
        protected override void Render(Graphics g)
        {
            if (Food > 0)
            {
                var kib = Color.FromArgb(150, 95, 50);
                F(g, kib, 5, 5 - Food, 12, Food + 1);
                F(g, kib, 7, 4 - Food, 8, 1);
                F(g, Color.FromArgb(190, 130, 70), 7, 5 - Food, 2, 1); F(g, Color.FromArgb(190, 130, 70), 12, 6 - Food, 2, 1);
            }
            Poly(g, Color.FromArgb(200, 40, 45), 1, 5, 21, 5, 18, 11, 4, 11);
            F(g, Color.FromArgb(235, 90, 90), 1, 5, 20, 1);
            F(g, Color.FromArgb(140, 20, 30), 4, 10, 14, 1);
            F(g, Color.White, 9, 7, 4, 1); F(g, Color.White, 10, 6, 2, 3);
        }
    }

    // ------------------------------------------------- kocyk: zwierzak przykrywa sie nim i spi pod spodem
    class Blanket : Prop
    {
        public IPet Sleeper;
        public Blanket(int cx, int k) : base("kocyk", cx, 46, 30, k) { }
        public override int State { get { return 0; } set { } }
        protected override bool Animated { get { return Sleeper != null; } }
        protected override bool Smooth { get { return Sleeper != null; } }

        public void Cover(IPet p)
        {
            Sleeper = p;
            MoveTo(p.CX, Bottom - 5);
            ToTop();
            Redraw();
        }

        protected override void Step()
        {
            if (Sleeper == null) return;
            if (!Sleeper.Alive || !Sleeper.Sleeping || Sleeper.Dragged || Math.Abs(Sleeper.Feet - Bottom) > 10 || Math.Abs(Sleeper.CX - CX) > PixW)
            { Sleeper = null; Redraw(); return; }
            if (Math.Abs(Sleeper.CX - CX) > 2) MoveTo(Sleeper.CX, Bottom - 5);
        }

        static readonly Color Red = Color.FromArgb(190, 40, 50), Cream = Color.FromArgb(240, 235, 225);

        protected override void Render(Graphics g)
        {
            if (Sleeper == null)
            {
                // lezy plasko na ziemi
                for (int i = 0; i < 21; i++)
                {
                    F(g, i % 2 == 0 ? Red : Cream, 2 + i * 2, LH - 4, 2, 2);
                    F(g, i % 2 == 0 ? Cream : Red, 2 + i * 2, LH - 2, 2, 2);
                }
                F(g, Color.FromArgb(120, 20, 30), 2, LH - 5, 42, 1);
                for (int i = 0; i < 3; i++) { F(g, Cream, 0, LH - 4 + i * 2 - 1, 2, 1); F(g, Cream, 44, LH - 4 + i * 2 - 1, 2, 1); }
                return;
            }
            // przykrywa spiocha: garb nad grzbietem, glowa wystaje, kocyk unosi sie w rytm oddechu
            float bw = Sleeper.BodyWidth / (float)k, ph = (Sleeper.Feet - Sleeper.TopY) / (float)k;
            float breathe = (float)Math.Sin(frame * 0.45) * 0.5f;
            float mw = Math.Min(LW - 10, bw * 0.78f), mh = Math.Min(LH - 3, ph * 0.66f) + breathe;
            float cx = LW / 2f - Sleeper.Facing * bw * 0.14f;
            float gy = LH - 1.5f;
            using (var path = new GraphicsPath())
            {
                path.AddLine(1, LH, 1, gy);
                path.AddLine(1, gy, cx - mw / 2 - 4, gy);
                path.AddBezier(cx - mw / 2 - 4, gy, cx - mw / 2, gy - mh * 0.2f, cx - mw * 0.42f, LH - mh, cx, LH - mh);
                path.AddBezier(cx, LH - mh, cx + mw * 0.42f, LH - mh, cx + mw / 2, gy - mh * 0.2f, cx + mw / 2 + 4, gy);
                path.AddLine(cx + mw / 2 + 4, gy, LW - 1, gy);
                path.AddLine(LW - 1, gy, LW - 1, LH);
                path.CloseFigure();
                var st = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var b = new SolidBrush(Red)) g.FillRectangle(b, 0, 0, LW, LH);
                using (var b = new SolidBrush(Cream))
                    for (int y = 0; y < LH / 3 + 1; y++)
                        for (int x = 0; x < LW / 3 + 1; x++)
                            if ((x + y) % 2 == 0) g.FillRectangle(b, x * 3, LH - 3 - y * 3, 3, 3);
                // cien u dolu i swiatlo na szczycie daja wypuklosc
                using (var sh = new LinearGradientBrush(new RectangleF(0, LH - mh - 1, LW, mh + 2), Color.FromArgb(50, 255, 255, 255), Color.FromArgb(95, 40, 0, 10), 90f))
                    g.FillRectangle(sh, 0, LH - mh - 1, LW, mh + 2);
                using (var fold = new Pen(Color.FromArgb(70, 60, 0, 10), 0.5f))
                {
                    g.DrawBezier(fold, cx - mw * 0.3f, gy, cx - mw * 0.25f, LH - mh * 0.5f, cx - mw * 0.1f, LH - mh * 0.8f, cx - mw * 0.05f, LH - mh);
                    g.DrawBezier(fold, cx + mw * 0.34f, gy, cx + mw * 0.3f, LH - mh * 0.5f, cx + mw * 0.2f, LH - mh * 0.7f, cx + mw * 0.12f, LH - mh * 0.96f);
                }
                g.Restore(st);
                using (var edge = new Pen(Color.FromArgb(120, 20, 30), 0.6f)) g.DrawPath(edge, path);
            }
        }
    }

    // ------------------------------------------------- ognisko: plomien liczony jak prawdziwy ogien (siatka temperatur)
    class Fire : Prop
    {
        public double Fuel = 100;            // 0..100; pelne pali sie ok. 8 minut
        public bool Burning { get { return Fuel > 0; } }
        const int GW = 46, GH = 56;
        readonly int[] heat = new int[GW * GH];
        readonly int[] pix = new int[GW * GH];
        readonly Bitmap flame = new Bitmap(GW, GH, PixelFormat.Format32bppArgb);
        readonly Random r = new Random();
        readonly List<float[]> sparks = new List<float[]>();     // x, y, vx, vy, zycie
        static readonly int[] Pal = MakePal();

        public Fire(int cx, int k) : base("ognisko", cx, 60, 44, k) { }
        public override int State { get { return (int)Fuel; } set { Fuel = Math.Max(0, Math.Min(100, value)); } }
        protected override bool Animated { get { return true; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 60; } }
        protected override void Used() { Fuel = 100; Social.Log("czlowiek dolozyl drewna do ogniska"); }

        static int[] MakePal()
        {
            // od przezroczystej czerni przez czerwien i pomarancz do bialo-zoltego srodka
            double[] at = { 0, 0.12, 0.3, 0.5, 0.72, 0.9, 1 };
            int[][] c = { new[] { 0, 60, 0, 0 }, new[] { 70, 130, 15, 0 }, new[] { 190, 215, 50, 5 }, new[] { 235, 245, 110, 15 }, new[] { 250, 255, 180, 40 }, new[] { 255, 255, 230, 120 }, new[] { 255, 255, 250, 215 } };
            var pal = new int[37];
            for (int i = 1; i < 37; i++)
            {
                double t = i / 36.0; int s = 0;
                while (s < at.Length - 2 && t > at[s + 1]) s++;
                double f = (t - at[s]) / (at[s + 1] - at[s]);
                int[] v = new int[4];
                for (int j = 0; j < 4; j++) v[j] = (int)(c[s][j] + (c[s + 1][j] - c[s][j]) * f);
                pal[i] = (v[0] << 24) | (v[1] << 16) | (v[2] << 8) | v[3];
            }
            return pal;
        }

        protected override void Step()
        {
            if (Fuel > 0) Dzwieki.Hold("ognisko");
            if (Fuel > 0) { Fuel -= 100.0 / (8 * 60 * 1000 / 60.0); if (Fuel <= 0) { Fuel = 0; Social.Log("ognisko zgaslo"); } }
            double power = Fuel <= 0 ? 0 : 0.6 + 0.4 * Math.Min(1, Fuel / 45);
            double wind = Math.Sin(frame * 0.07) * 0.6 + Math.Sin(frame * 0.023) * 0.5;
            // zrodlo ciepla: zar na polanach, najgoretszy posrodku
            for (int x = 0; x < GW; x++)
            {
                double d = Math.Abs(x - GW / 2.0) / (GW * 0.3);
                double b = d < 1 ? 1 - d * d : 0;
                heat[(GH - 1) * GW + x] = (int)(36 * b * power * (0.7 + 0.3 * r.NextDouble()));
            }
            // cieplo unosi sie, rozchodzi na boki i stygnie
            for (int y = 1; y < GH; y++)
                for (int x = 0; x < GW; x++)
                {
                    int h = heat[y * GW + x];
                    int q = r.Next(8);
                    int dx = x + r.Next(3) - 1 + (r.NextDouble() < Math.Abs(wind) * 0.25 ? Math.Sign(wind) : 0);
                    if (dx < 0 || dx >= GW) continue;
                    int cool = q < 3 ? 0 : q < 7 ? 1 : 2;
                    heat[(y - 1) * GW + dx] = Math.Max(0, h - cool);
                }
            // iskry
            if (Fuel > 0 && r.Next(5) == 0) sparks.Add(new[] { 15 + (float)(r.NextDouble() * 8 - 4), 26f, (float)(r.NextDouble() - 0.5) * 0.5f, -(0.5f + (float)r.NextDouble() * 0.6f), 1f });
            for (int i = sparks.Count - 1; i >= 0; i--)
            {
                var s = sparks[i];
                s[0] += s[2] + (float)wind * 0.08f; s[1] += s[3]; s[2] += (float)(r.NextDouble() - 0.5) * 0.12f; s[4] -= 0.035f;
                if (s[4] <= 0 || s[1] < 0) sparks.RemoveAt(i);
            }
        }

        static void Log(Graphics g, float x, float y, float len, float angle, bool charred)
        {
            var st = g.Save();
            g.TranslateTransform(x, y); g.RotateTransform(angle);
            Color a = charred ? Color.FromArgb(52, 40, 36) : Color.FromArgb(128, 82, 44), b = charred ? Color.FromArgb(22, 18, 18) : Color.FromArgb(62, 38, 22);
            using (var br = new LinearGradientBrush(new RectangleF(-len / 2, -2.2f, len, 4.4f), a, b, 90f))
                g.FillRectangle(br, -len / 2, -2, len, 4);
            using (var pen = new Pen(Color.FromArgb(90, 20, 10, 5), 0.35f)) { g.DrawLine(pen, -len / 2 + 2, -0.6f, len / 2 - 3, -0.4f); g.DrawLine(pen, -len / 2 + 4, 0.9f, len / 2 - 2, 1f); }
            using (var end = new SolidBrush(Color.FromArgb(200, 165, 110))) g.FillEllipse(end, len / 2 - 1.2f, -2, 2.4f, 4);
            using (var ring = new Pen(Color.FromArgb(140, 100, 60), 0.35f)) g.DrawEllipse(ring, len / 2 - 0.6f, -1, 1.2f, 2);
            g.Restore(st);
        }

        protected override void Render(Graphics g)
        {
            bool on = Burning;
            g.TranslateTransform(15, 4);          // okno jest szersze niz ognisko, zeby poswiata miala gdzie zgasnac
            float flick = on ? 0.85f + 0.15f * (float)Math.Sin(frame * 0.9) * (float)r.NextDouble() : 0;
            // poswiata na ziemi i w powietrzu
            if (on)
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(-14, 2, 58, 38);
                    using (var glow = new PathGradientBrush(path))
                    {
                        glow.CenterPoint = new PointF(15, 29);
                        glow.CenterColor = Color.FromArgb((int)(95 * flick), 255, 150, 40);
                        glow.SurroundColors = new[] { Color.FromArgb(0, 255, 120, 20) };
                        g.FillPath(glow, path);
                    }
                }
            using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(sh, 3, 36, 24, 4);
            Log(g, 15, 34, 20, -8, !on);                 // tylne polano
            if (on)
            {
                // wygladzenie: kazdy punkt bierze srednia z sasiadow, wiec plomien jest zwarty, a nie ziarnisty
                for (int y = 0; y < GH; y++)
                    for (int x = 0; x < GW; x++)
                    {
                        int sum = 0, cnt = 0;
                        for (int yy = Math.Max(0, y - 1); yy <= Math.Min(GH - 1, y + 2); yy++)
                            for (int xx = Math.Max(0, x - 1); xx <= Math.Min(GW - 1, x + 1); xx++) { sum += heat[yy * GW + xx]; cnt++; }
                        pix[y * GW + x] = Pal[Math.Min(36, sum * 11 / (cnt * 10))];
                    }
                var data = flame.LockBits(new Rectangle(0, 0, GW, GH), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
                System.Runtime.InteropServices.Marshal.Copy(pix, 0, data.Scan0, pix.Length);
                flame.UnlockBits(data);
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(flame, new RectangleF(0, -1, 30, 36.5f), new RectangleF(0, 0, GW, GH - 0.5f), GraphicsUnit.Pixel);
            }
            else
            {
                // zgaslo: dym
                for (int i = 0; i < 3; i++)
                {
                    float t = ((frame * 0.012f) + i / 3f) % 1f;
                    float sx = 15 + (float)Math.Sin(t * 5 + i * 2) * 3 * t, sy = 30 - t * 28, sr = 2 + t * 5;
                    using (var sm = new SolidBrush(Color.FromArgb((int)(70 * (1 - t)), 190, 190, 195))) g.FillEllipse(sm, sx - sr, sy - sr, sr * 2, sr * 2);
                }
            }
            Log(g, 11, 35.5f, 19, 14, !on);              // przednie polana na krzyz
            Log(g, 19, 35.5f, 19, -15, !on);
            // zar na polanach
            if (on)
                for (int i = 0; i < 7; i++)
                    using (var em = new SolidBrush(Color.FromArgb(120 + r.Next(120), 255, 120 + r.Next(90), 20)))
                        g.FillEllipse(em, 6 + i * 2.7f + (i % 2), 33.2f + (i * 5 % 3) * 0.8f, 1.6f, 0.9f);
            else
                for (int i = 0; i < 4; i++)
                    using (var em = new SolidBrush(Color.FromArgb(60 + (int)(40 * Math.Sin(frame * 0.05 + i)), 220, 60, 20)))
                        g.FillEllipse(em, 9 + i * 3.5f, 34.5f, 1.4f, 0.8f);
            // kamienie wokol
            float[] sx2 = { 1, 6, 12.5f, 19, 24.5f };
            float[] sw = { 5.5f, 6.5f, 6, 6, 5 };
            for (int i = 0; i < sx2.Length; i++)
            {
                using (var st = new LinearGradientBrush(new RectangleF(sx2[i], 35.5f, sw[i], 4.6f), on ? Color.FromArgb(200, 170, 150) : Color.FromArgb(160, 160, 168), Color.FromArgb(70, 70, 80), 90f))
                    g.FillEllipse(st, sx2[i], 36, sw[i], 4);
            }
            foreach (var s in sparks)
                using (var sp = new SolidBrush(Color.FromArgb((int)(255 * Math.Min(1, s[4] * 1.5)), 255, 200 + (int)(50 * s[4]), 90)))
                    g.FillEllipse(sp, s[0], s[1], 0.7f, 0.7f);
        }
    }

    // ------------------------------------------------- balia z woda: drewniane klepki, obrecze, piana, para i kaczuszka
    class Tub : Prop
    {
        public const int Full = 3;
        public int Water = Full;
        public int EmptyAt;
        int splash;
        public Tub(int cx, int k) : base("balia", cx, 38, 30, k) { }
        public override int State { get { return Water; } set { Water = Math.Max(0, Math.Min(Full, value)); } }
        protected override bool Animated { get { return splash > 0 || Water > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 110; } }
        protected override void Step() { if (splash > 0) splash--; }
        protected override void Used() { Water = Full; Social.Log("balia napelniona przez czlowieka"); }
        public void Splash() { splash = 22; Dzwieki.Play("plusk"); }

        protected override void Render(Graphics g)
        {
            Color woodL = Color.FromArgb(196, 140, 78), wood = Color.FromArgb(160, 106, 56), woodD = Color.FromArgb(92, 58, 30);
            float t = frame * 0.11f;
            g.TranslateTransform(0, 2.2f);            // dno balii stoi na ziemi
            using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(sh, 3, 26.5f, 32, 3.5f);
            // uchwyty: dwie dluzsze klepki z otworem
            foreach (float hx in new[] { 2.2f, 32.6f })
            {
                using (var b = new LinearGradientBrush(new RectangleF(hx - 1, 5, 5, 10), woodL, wood, 0f)) g.FillRectangle(b, hx, 6, 3.2f, 9);
                using (var b = new SolidBrush(woodD)) g.FillEllipse(b, hx + 0.9f, 7.4f, 1.4f, 2.2f);
            }
            // wnetrze i tylna scianka
            using (var b = new SolidBrush(Color.FromArgb(70, 42, 22))) g.FillEllipse(b, 3, 10, 32, 8);
            if (Water > 0)
            {
                float lvl = 12.2f - Water * 0.5f;
                using (var b = new LinearGradientBrush(new RectangleF(4, lvl - 1, 30, 8), Color.FromArgb(235, 150, 215, 250), Color.FromArgb(235, 60, 140, 215), 90f)) g.FillEllipse(b, 4.5f, lvl, 29, 6.2f);
                using (var p = new Pen(Color.FromArgb(170, 255, 255, 255), 0.5f))
                {
                    g.DrawArc(p, 8 + (float)Math.Sin(t) * 1.5f, lvl + 1.2f, 8, 2.4f, 200, 140);
                    g.DrawArc(p, 20 - (float)Math.Sin(t * 0.8f) * 1.5f, lvl + 2.4f, 9, 2.2f, 200, 140);
                }
                // kaczuszka
                float dx = 23.5f + (float)Math.Sin(t * 0.6f) * 2.2f, dy = lvl + 0.6f + (float)Math.Sin(t * 1.7f) * 0.35f;
                using (var b = new SolidBrush(Color.FromArgb(250, 210, 50))) { g.FillEllipse(b, dx, dy, 5.6f, 3.4f); g.FillEllipse(b, dx + 3.2f, dy - 2.3f, 3, 3); g.FillPolygon(b, new[] { new PointF(dx, dy + 1.2f), new PointF(dx - 1.1f, dy), new PointF(dx + 1.2f, dy + 0.4f) }); }
                using (var b = new SolidBrush(Color.FromArgb(240, 130, 30))) g.FillPolygon(b, new[] { new PointF(dx + 6, dy - 1.2f), new PointF(dx + 7.6f, dy - 0.7f), new PointF(dx + 6, dy - 0.2f) });
                using (var b = new SolidBrush(Color.Black)) g.FillEllipse(b, dx + 4.9f, dy - 1.7f, 0.7f, 0.7f);
                // piana: babelki przy brzegu, kolysza sie
                var r = new Random(3);
                for (int i = 0; i < Water * 5; i++)
                {
                    float bx = 6 + (float)r.NextDouble() * 15, br = 0.9f + (float)r.NextDouble() * 1.5f;
                    float by = lvl + 0.4f + (float)r.NextDouble() * 2.6f + (float)Math.Sin(t * 1.3f + i) * 0.35f;
                    using (var b = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) g.FillEllipse(b, bx - br, by - br, br * 2, br * 2);
                    using (var p = new Pen(Color.FromArgb(120, 150, 200, 240), 0.3f)) g.DrawEllipse(p, bx - br, by - br, br * 2, br * 2);
                    using (var b = new SolidBrush(Color.FromArgb(160, 190, 225, 250))) g.FillEllipse(b, bx - br * 0.1f, by - br * 0.1f, br * 0.7f, br * 0.7f);
                }
                // babelki unoszace sie w powietrzu
                for (int i = 0; i < 3; i++)
                {
                    float u = (t * 0.22f + i / 3f) % 1f, ax = 9 + i * 6 + (float)Math.Sin(u * 6 + i) * 1.5f, ay = lvl - u * 11, ar = 0.7f + i * 0.25f;
                    using (var p = new Pen(Color.FromArgb((int)(200 * (1 - u)), 235, 245, 255), 0.35f)) g.DrawEllipse(p, ax - ar, ay - ar, ar * 2, ar * 2);
                }
                // para
                for (int i = 0; i < 2; i++)
                {
                    float u = (t * 0.12f + i * 0.5f) % 1f, sx = 15 + i * 9, sy = lvl - 1 - u * 9;
                    using (var p = new Pen(Color.FromArgb((int)(75 * (1 - u)), 255, 255, 255), 0.9f) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                        g.DrawBezier(p, sx, sy, sx + 1.6f, sy - 1.6f, sx - 1.6f, sy - 3.2f, sx + 0.4f, sy - 5);
                }
            }
            // przod z klepek
            using (var path = new GraphicsPath())
            {
                path.AddArc(3, 10, 32, 8, 0, 180);
                path.AddLine(3, 14, 6.5f, 25.5f);
                path.AddArc(6.5f, 23, 25, 5, 180, -180);
                path.CloseFigure();
                using (var b = new LinearGradientBrush(new RectangleF(2, 9, 34, 20), wood, woodD, 0f))
                {
                    b.InterpolationColors = new ColorBlend { Colors = new[] { woodD, wood, woodL, wood, woodD }, Positions = new[] { 0f, 0.18f, 0.42f, 0.75f, 1f } };
                    g.FillPath(b, path);
                }
                var st = g.Save();
                g.SetClip(path, CombineMode.Intersect);
                using (var p = new Pen(Color.FromArgb(120, 50, 28, 12), 0.4f))
                    for (int i = 1; i < 9; i++) { float f = i / 9f; g.DrawLine(p, 3 + 32 * f, 10, 6.5f + 25 * f, 29); }
                using (var sh2 = new LinearGradientBrush(new RectangleF(0, 13, 38, 16), Color.FromArgb(0, 0, 0, 0), Color.FromArgb(70, 20, 8, 0), 90f)) g.FillRectangle(sh2, 0, 13, 38, 16);
                // metalowe obrecze
                using (var p = new Pen(Color.FromArgb(120, 125, 135), 1.5f)) { g.DrawArc(p, 3.7f, 12.2f, 30.6f, 7.6f, 0, 180); g.DrawArc(p, 5.6f, 18.6f, 26.8f, 6, 0, 180); }
                using (var p = new Pen(Color.FromArgb(200, 225, 228, 235), 0.4f)) { g.DrawArc(p, 3.7f, 11.8f, 30.6f, 7.6f, 60, 70); g.DrawArc(p, 5.6f, 18.2f, 26.8f, 6, 60, 70); }
                g.Restore(st);
            }
            // jasna krawedz
            using (var p = new Pen(woodL, 0.9f)) g.DrawArc(p, 3, 10, 32, 8, 0, 180);
            using (var p = new Pen(woodD, 0.6f)) g.DrawArc(p, 3, 10, 32, 8, 180, 180);
            // chlapanie przy kapieli
            if (splash > 0)
                for (int i = 0; i < 9; i++)
                {
                    float u = ((22 - splash) * 0.09f + i * 0.13f) % 1f;
                    float ang = -2.6f + i * 0.26f;
                    float px = 19 + (float)Math.Cos(ang) * 17 * u, py = 12 + (float)Math.Sin(ang) * 15 * u + 14 * u * u;
                    using (var b = new SolidBrush(Color.FromArgb((int)(235 * (1 - u * 0.6f)), 140, 205, 250))) g.FillEllipse(b, px - 0.8f, py - 1.1f, 1.6f, 2.2f);
                }
        }
    }

    // ------------------------------------------------- choinka: kazda ozdobe zwierzaki wieszaja osobno
    class Tree : Prop
    {
        class Item { public string Type; public int N; }
        public static int Total { get { return Items.Count; } }
        public int Stage;                    // ile ozdob juz wisi
        public bool Hurry;                   // czlowiek podal ozdobe - nastepna od razu
        public bool Done { get { return Stage >= Items.Count; } }
        public string NextName { get { return Done ? "" : Items[Stage].Type; } }
        Bitmap baseBmp;
        const float MX = 36;                 // os drzewka

        public Tree(int cx, int k) : base("choinka", cx, 72, 112, k) { }
        public override int State { get { return Stage; } set { Stage = Math.Max(0, Math.Min(Items.Count, value)); } }
        protected override bool Animated { get { return Stage >= 1; } }
        protected override bool Smooth { get { return true; } }
        protected override void Used() { if (!Done) { Hurry = true; Social.Log("czlowiek podaje ozdobe na choinke"); } }

        static List<Item> BuildItems()
        {
            // kolejnosc jak przy prawdziwym ubieraniu: lampki, lancuchy, bombki, cukierki, szpic, prezenty
            var l = new List<Item>();
            for (int i = 0; i < 6; i++) l.Add(new Item { Type = "lampki", N = i });
            for (int i = 0; i < 5; i++) l.Add(new Item { Type = "łańcuch", N = i });
            for (int i = 0; i < Baubles.Length; i++) l.Add(new Item { Type = "bombka", N = i });
            for (int i = 0; i < Canes.Length; i++) l.Add(new Item { Type = "cukierek", N = i });
            l.Add(new Item { Type = "szpic", N = 0 });
            for (int i = 0; i < 3; i++) l.Add(new Item { Type = "prezent", N = i });
            return l;
        }

        static float HW(float y) { return 3 + (y - 14) * 0.385f; }      // polowa szerokosci drzewka na wysokosci y

        static readonly PointF[] Baubles = Scatter(5, 14, 26, 93, 8.5f, null);
        static readonly PointF[] Canes = Scatter(9, 4, 32, 88, 6.5f, Baubles);
        static readonly List<Item> Items = BuildItems();

        static PointF[] Scatter(int seed, int n, float y0, float y1, float minDist, PointF[] avoid)
        {
            var r = new Random(seed); var res = new List<PointF>();
            for (int tries = 0; tries < 4000 && res.Count < n; tries++)
            {
                float y = y0 + (float)r.NextDouble() * (y1 - y0);
                var p = new PointF(MX + ((float)r.NextDouble() * 2 - 1) * HW(y) * 0.8f, y);
                bool ok = true;
                foreach (var q in res) if (Dist(p, q) < minDist) { ok = false; break; }
                if (ok && avoid != null) foreach (var q in avoid) if (Dist(p, q) < minDist) { ok = false; break; }
                if (ok) res.Add(p);
            }
            return res.ToArray();
        }
        static float Dist(PointF a, PointF b) { return (float)Math.Sqrt((a.X - b.X) * (a.X - b.X) + (a.Y - b.Y) * (a.Y - b.Y)); }

        // ---- samo drzewko: szesc pieter galezi z cieniowaniem, iglami i sniegiem; rysowane raz
        static PointF[] Tier(int i, float dy)
        {
            float yT = i == 0 ? 14 : 14 + i * 13.2f - 5, yB = 14 + (i + 1) * 14f;
            float wB = HW(yB) + 1.5f, wT = i == 0 ? 0.4f : HW(yT) * 0.45f;
            var pts = new List<PointF>();
            pts.Add(new PointF(MX - wT, yT + dy));
            pts.Add(new PointF(MX - (wT + (wB - wT) * 0.42f), yT + (yB - yT) * 0.55f + dy));
            int n = 6 + i * 2;
            for (int j = 0; j <= n; j++)
            {
                float edge = Math.Abs(2f * j / n - 1);                 // 1 na brzegach, 0 posrodku
                pts.Add(new PointF(MX - wB + 2 * wB * j / n, yB + dy - (j % 2 == 1 ? 3.4f : 0) + (1 - edge) * 1.6f));
            }
            pts.Add(new PointF(MX + (wT + (wB - wT) * 0.42f), yT + (yB - yT) * 0.55f + dy));
            pts.Add(new PointF(MX + wT, yT + dy));
            return pts.ToArray();
        }

        void BuildBase()
        {
            baseBmp = new Bitmap(LW * k, LH * k, PixelFormat.Format32bppArgb);
            var r = new Random(7);
            using (var g = Graphics.FromImage(baseBmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(k, k);
                using (var sh = new SolidBrush(Color.FromArgb(70, 0, 0, 0))) g.FillEllipse(sh, 8, 106, 56, 7);
                // pien i doniczka
                using (var tr = new LinearGradientBrush(new RectangleF(32, 94, 8, 14), Color.FromArgb(135, 88, 48), Color.FromArgb(70, 42, 22), 0f)) g.FillRectangle(tr, 33, 95, 6, 12);
                using (var pot = new LinearGradientBrush(new RectangleF(26, 102, 20, 11), Color.FromArgb(205, 60, 50), Color.FromArgb(120, 25, 25), 0f))
                    g.FillPolygon(pot, new[] { new PointF(27.5f, 104), new PointF(44.5f, 104), new PointF(42.5f, 112), new PointF(29.5f, 112) });
                using (var rim = new SolidBrush(Color.FromArgb(225, 85, 70))) g.FillRectangle(rim, 26.5f, 102.5f, 19, 2.4f);
                for (int i = 5; i >= 0; i--)
                {
                    float yT = i == 0 ? 14 : 14 + i * 13.2f - 5, yB = 14 + (i + 1) * 14f;
                    float wB = HW(yB) + 1.5f, wT = i == 0 ? 0.4f : HW(yT) * 0.45f;
                    var pts = Tier(i, 0);
                    // cien, jaki to pietro rzuca na nizsze
                    if (i < 5) using (var sh = new SolidBrush(Color.FromArgb(85, 0, 25, 10))) g.FillPolygon(sh, Tier(i, 2.6f));
                    using (var br = new LinearGradientBrush(new RectangleF(0, yT - 1, LW, yB - yT + 5), Color.FromArgb(52, 158, 84), Color.FromArgb(8, 74, 40), 90f))
                        g.FillPolygon(br, pts);
                    // swiatlo z lewej, cien z prawej
                    var st = g.Save();
                    using (var clip = new GraphicsPath()) { clip.AddPolygon(pts); g.SetClip(clip, CombineMode.Intersect); }
                    using (var side = new LinearGradientBrush(new RectangleF(MX - wB - 1, yT, 2 * wB + 2, yB - yT + 4), Color.FromArgb(40, 190, 255, 170), Color.FromArgb(75, 0, 30, 20), 0f))
                        g.FillRectangle(side, MX - wB - 1, yT - 1, 2 * wB + 2, yB - yT + 6);
                    // igly: krotkie kreski w dol i na zewnatrz
                    for (int nIdx = 0; nIdx < 150 + i * 60; nIdx++)
                    {
                        float y = yT + 1 + (float)r.NextDouble() * (yB - yT + 1);
                        float w = wT + (wB - wT) * (y - yT) / (yB - yT);
                        float x = MX + ((float)r.NextDouble() * 2 - 1) * w;
                        float dir = (x - MX) / Math.Max(1, w);
                        bool light = r.Next(100) < 45;
                        using (var pen = new Pen(light ? Color.FromArgb(120 + r.Next(80), 95, 200, 115) : Color.FromArgb(120 + r.Next(80), 4, 55, 28), 0.35f))
                            g.DrawLine(pen, x, y, x + dir * (1.2f + (float)r.NextDouble() * 1.5f), y + 1.3f + (float)r.NextDouble() * 1.4f);
                    }
                    g.Restore(st);
                    // (dawniej: biale czapy sniegu na koncach galezi - usuniete, wygladaly jak wiszace krazki; losowanie zostaje, zeby reszta rysunku sie nie zmienila)
                    int n = 6 + i * 2;
                    for (int j = 0; j <= n; j += 2)
                    {
                        if (r.Next(100) < 35) continue;
                    }
                }
            }
        }

        static PointF Sag(float x0, float y0, float x1, float y1, float sag, float t)
        {
            return new PointF(x0 + (x1 - x0) * t, y0 + (y1 - y0) * t + (float)Math.Sin(Math.PI * t) * sag);
        }

        static readonly Color[] BulbColors = { Color.FromArgb(255, 70, 70), Color.FromArgb(255, 215, 70), Color.FromArgb(90, 160, 255), Color.FromArgb(90, 235, 120), Color.FromArgb(255, 120, 220) };
        static readonly Color[] BaubleColors = { Color.FromArgb(214, 30, 44), Color.FromArgb(236, 180, 36), Color.FromArgb(48, 104, 220), Color.FromArgb(200, 205, 215), Color.FromArgb(150, 60, 190), Color.FromArgb(30, 160, 150) };

        protected override void Render(Graphics g)
        {
            if (baseBmp == null) BuildBase();
            var st = g.Save();
            g.ResetTransform();
            g.DrawImageUnscaled(baseBmp, 0, 0);
            g.Restore(st);
            for (int i = 0; i < Stage && i < Items.Count; i++) DrawItem(g, Items[i]);
        }

        void DrawItem(Graphics g, Item it)
        {
            int n = it.N;
            if (it.Type == "lampki")
            {
                // jeden zwoj sznura: przewod biegnie ukosnie po galeziach, na nim zaroweczki
                float y0 = 22 + n * 13, y1 = y0 + 8, x0 = MX - HW(y0) * 0.92f, x1 = MX + HW(y1) * 0.92f;
                var pts = new PointF[13];
                for (int i = 0; i < pts.Length; i++) pts[i] = Sag(x0, y0, x1, y1, 2.2f, i / 12f);
                using (var wire = new Pen(Color.FromArgb(230, 12, 40, 22), 0.45f)) g.DrawLines(wire, pts);
                int cnt = 3 + n;
                for (int b = 0; b < cnt; b++)
                {
                    var p = Sag(x0, y0, x1, y1, 2.2f, (b + 0.5f) / cnt);
                    var col = BulbColors[(n * 3 + b) % BulbColors.Length];
                    bool on = (b + n * 2 + frame / 2) % 4 != 0;
                    p.Y += 1.1f;                                   // zarowka zwisa pod przewodem
                    if (on)
                    {
                        using (var h1 = new SolidBrush(Color.FromArgb(45, col))) g.FillEllipse(h1, p.X - 3.4f, p.Y - 3.4f, 6.8f, 6.8f);
                        using (var h2 = new SolidBrush(Color.FromArgb(95, col))) g.FillEllipse(h2, p.X - 2, p.Y - 2, 4, 4);
                    }
                    using (var cap = new SolidBrush(Color.FromArgb(40, 60, 40))) g.FillRectangle(cap, p.X - 0.45f, p.Y - 1.7f, 0.9f, 0.8f);
                    using (var bb = new SolidBrush(on ? col : Color.FromArgb(col.R / 3, col.G / 3, col.B / 3))) g.FillEllipse(bb, p.X - 0.9f, p.Y - 1.1f, 1.8f, 2.4f);
                    if (on) using (var w = new SolidBrush(Color.FromArgb(230, 255, 255, 255))) g.FillEllipse(w, p.X - 0.45f, p.Y - 0.6f, 0.8f, 0.9f);
                }
            }
            else if (it.Type == "łańcuch")
            {
                // puszysty lancuch: zwisa lukiem w przeciwna strone niz lampki
                float y0 = 29 + n * 13.5f, x0 = MX + HW(y0) * 0.9f, x1 = MX - HW(y0 + 7) * 0.9f;
                var r = new Random(100 + n);
                int cnt = (int)((x0 - x1) * 3.2f);
                for (int i = 0; i < cnt; i++)
                {
                    var p = Sag(x0, y0, x1, y0 + 7, 4.5f, i / (float)(cnt - 1));
                    double a = r.NextDouble() * Math.PI * 2; float len = 0.9f + (float)r.NextDouble() * 1.1f;
                    bool silver = n % 2 == 1;
                    int v = r.Next(70);
                    Color c = silver ? Color.FromArgb(235, 185 + v, 195 + v / 2, 215 + v / 2) : Color.FromArgb(235, 185 + v, 140 + v, 30 + v);
                    using (var pen = new Pen(c, 0.4f)) g.DrawLine(pen, p.X - (float)Math.Cos(a) * len, p.Y - (float)Math.Sin(a) * len, p.X + (float)Math.Cos(a) * len, p.Y + (float)Math.Sin(a) * len);
                    if (i % 9 == (frame / 2 + n) % 9) using (var w = new SolidBrush(Color.FromArgb(240, 255, 255, 255))) g.FillEllipse(w, p.X - 0.5f, p.Y - 0.5f, 1, 1);
                }
            }
            else if (it.Type == "bombka")
            {
                var p = Baubles[n];
                float rad = 2.5f + (n % 3) * 0.45f;
                var col = BaubleColors[n % BaubleColors.Length];
                using (var thread = new Pen(Color.FromArgb(220, 230, 215, 150), 0.3f)) g.DrawLine(thread, p.X, p.Y - rad - 2.6f, p.X, p.Y - rad);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(p.X - rad, p.Y - rad, rad * 2, rad * 2);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterPoint = new PointF(p.X - rad * 0.35f, p.Y - rad * 0.4f);
                        br.CenterColor = Color.FromArgb(Math.Min(255, col.R + 70), Math.Min(255, col.G + 70), Math.Min(255, col.B + 70));
                        br.SurroundColors = new[] { Color.FromArgb(col.R * 5 / 10, col.G * 5 / 10, col.B * 5 / 10) };
                        br.FocusScales = new PointF(0.15f, 0.15f);
                        g.FillPath(br, path);
                    }
                }
                if (n % 4 == 1) using (var band = new Pen(Color.FromArgb(200, 255, 255, 255), 0.45f)) g.DrawArc(band, p.X - rad, p.Y - rad * 0.45f, rad * 2, rad * 0.9f, 10, 160);
                using (var cap = new SolidBrush(Color.FromArgb(225, 190, 90))) g.FillRectangle(cap, p.X - 0.8f, p.Y - rad - 0.9f, 1.6f, 1.2f);
                using (var hl = new SolidBrush(Color.FromArgb(215, 255, 255, 255))) g.FillEllipse(hl, p.X - rad * 0.62f, p.Y - rad * 0.68f, rad * 0.55f, rad * 0.42f);
            }
            else if (it.Type == "cukierek")
            {
                var p = Canes[n];
                using (var path = new GraphicsPath())
                {
                    path.AddLine(p.X, p.Y + 5.5f, p.X, p.Y);
                    path.AddArc(p.X, p.Y - 1.6f, 3.2f, 3.2f, 180, 190);
                    using (var white = new Pen(Color.White, 1.25f) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(white, path);
                    using (var red = new Pen(Color.FromArgb(220, 30, 45), 1.25f) { DashPattern = new[] { 0.7f, 0.9f } }) g.DrawPath(red, path);
                }
            }
            else if (it.Type == "szpic")
            {
                // szklany szpic na czubku: kula i dluga iglica
                if (frame % 6 < 3) using (var gl = new SolidBrush(Color.FromArgb(55, 255, 235, 140))) g.FillEllipse(gl, MX - 7, 1, 14, 16);
                using (var sp = new LinearGradientBrush(new RectangleF(MX - 2, -1, 4, 12), Color.FromArgb(255, 240, 150), Color.FromArgb(200, 140, 20), 0f))
                    g.FillPolygon(sp, new[] { new PointF(MX, 0.3f), new PointF(MX + 1.25f, 9.5f), new PointF(MX - 1.25f, 9.5f) });
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(MX - 3.1f, 8.2f, 6.2f, 6.2f);
                    using (var br = new PathGradientBrush(path))
                    {
                        br.CenterPoint = new PointF(MX - 1.1f, 10);
                        br.CenterColor = Color.FromArgb(255, 250, 200);
                        br.SurroundColors = new[] { Color.FromArgb(190, 120, 15) };
                        g.FillPath(br, path);
                    }
                }
                using (var band = new Pen(Color.FromArgb(215, 35, 45), 0.7f)) g.DrawArc(band, MX - 3.1f, 10, 6.2f, 2.4f, 0, 180);
                using (var col = new SolidBrush(Color.FromArgb(210, 160, 40))) g.FillRectangle(col, MX - 1.5f, 14, 3, 2.2f);
                if (frame % 8 < 3)
                    using (var w = new Pen(Color.FromArgb(240, 255, 255, 255), 0.4f)) { g.DrawLine(w, MX - 2.4f, 1.5f, MX + 2.4f, 1.5f); g.DrawLine(w, MX, -1, MX, 4); }
            }
            else if (it.Type == "prezent")
            {
                float[][] b = { new[] { 5f, 98, 13, 12 }, new[] { 49f, 101, 15, 9.5f }, new[] { 19f, 104, 8.5f, 7.5f } };
                Color[] c = { Color.FromArgb(205, 40, 50), Color.FromArgb(50, 110, 215), Color.FromArgb(125, 60, 175) };
                Color[] rb = { Color.FromArgb(255, 225, 95), Color.FromArgb(245, 245, 250), Color.FromArgb(255, 225, 95) };
                float x = b[n][0], y = b[n][1], w = b[n][2], h = b[n][3];
                using (var br = new LinearGradientBrush(new RectangleF(x - 1, y, w + 2, h), c[n], Color.FromArgb(c[n].R / 2, c[n].G / 2, c[n].B / 2), 0f)) g.FillRectangle(br, x, y, w, h);
                using (var lid = new SolidBrush(Color.FromArgb(40, 255, 255, 255))) g.FillRectangle(lid, x, y, w, 2);
                using (var rbb = new SolidBrush(rb[n]))
                {
                    g.FillRectangle(rbb, x + w / 2 - 0.9f, y, 1.8f, h); g.FillRectangle(rbb, x, y + h * 0.38f, w, 1.5f);
                    g.FillEllipse(rbb, x + w / 2 - 3.2f, y - 2.4f, 3.2f, 2.6f); g.FillEllipse(rbb, x + w / 2, y - 2.4f, 3.2f, 2.6f);
                }
            }
        }
    }

    partial class Life
    {
        // kto zaspokaja potrzebe: true = zwierzaki same, false = potrzebna pomoc czlowieka
        public const int NHunger = 0, NBored = 1, NCold = 2, NDirty = 3;
        public static readonly bool[] SelfCare = { true, true, true, true };
        public static readonly string[] PropKinds = { "miska", "kocyk", "ognisko", "balia", "choinka", "domek", "skrzynia" };

        class Errand { public Prop Target; public int Until; public int Sign; }
        readonly Dictionary<IPet, Errand> errands = new Dictionary<IPet, Errand>();
        readonly List<string[]> pendingProps = new List<string[]>();
        int treeAt;

        static T Find<T>() where T : Prop { foreach (var p in Prop.All) { var t = p as T; if (t != null && !t.IsDisposed) return t; } return null; }
        public static bool HasProp(string kind) { return Prop.All.Any(p => p.Kind == kind && !p.IsDisposed); }

        public Prop PlaceProp(string kind, int cx)
        {
            Prop p;
            switch (kind)
            {
                case "miska": p = new Bowl(cx, ScaleK); break;
                case "kocyk": p = new Blanket(cx, ScaleK); break;
                case "ognisko": p = new Fire(cx, ScaleK); break;
                case "balia": p = new Tub(cx, ScaleK); break;
                case "choinka": p = new Tree(cx, ScaleK); break;
                case "domek": p = new Hut(cx, ScaleK); break;
                case "skrzynia": p = new Chest(cx, ScaleK); break;
                case "roślina": p = new Plant(cx, ScaleK); break;
                case "bączek": p = new SpinTop(cx, ScaleK); break;
                default: return null;
            }
            p.Start();
            Social.Log("postawiono: " + kind);
            return p;
        }

        // przycisk: postaw albo sprzatnij
        public void ToggleProp(string kind)
        {
            var old = Prop.All.FirstOrDefault(p => p.Kind == kind && !p.IsDisposed);
            if (old != null) { old.Close(); return; }
            PlaceProp(kind, Cursor.Position.X);
        }

        static bool SameFloor(IPet p, Prop o) { return Math.Abs(p.Feet - o.Bottom) <= 10 && Math.Abs(o.CX - p.CX) < 3000; }

        void GoTo(IPet p, Prop o, int now)
        {
            if (errands.ContainsKey(p)) return;
            errands[p] = new Errand { Target = o, Until = now + 90000 };
            Social.Log("idzie do: " + o.Kind + " - " + Of(p).Name + " (odleglosc " + Math.Abs(o.CX - p.CX) + ")");
        }

        // true = zwierzak jest w drodze do jakiejs rzeczy
        bool ErrandTick(IPet p, Traits t, int now, Func<IPet, bool> busy)
        {
            Errand e;
            if (!errands.TryGetValue(p, out e)) return false;
            if (e.Target.IsDisposed || now - e.Until >= 0 || !SameFloor(p, e.Target))
            {
                Social.Log("nie doszedl do: " + e.Target.Kind + " - " + t.Name + (now - e.Until >= 0 ? " (za dlugo)" : " (inny poziom)"));
                errands.Remove(p); return false;
            }
            if (!p.Free || busy(p)) return true;
            int dx = e.Target.CX - p.CX, sign = Math.Sign(dx);
            int reach = Math.Max(14 * ScaleK, p.BodyWidth / 2);
            if (e.Target is Fire || e.Target is Mole || e.Target is SpinTop) reach = p.BodyWidth / 2 + 22 * ScaleK;          // przy ognisku siada obok, nie w ogniu
            if (Math.Abs(dx) <= reach || (e.Sign != 0 && sign != e.Sign))
            {
                errands.Remove(p);
                if (sign != 0) p.FaceTo(sign);
                UseProp(p, t, e.Target, now);
                return true;
            }
            e.Sign = sign;
            if (Math.Abs(dx) > 250) p.RunTowards(sign); else p.WalkTowards(sign);
            return true;
        }

        void UseProp(IPet p, Traits t, Prop o, int now)
        {
            if (UseWorldProp(p, t, o, now)) return;
            var bowl = o as Bowl; var fire = o as Fire; var tub = o as Tub; var tree = o as Tree;
            if (bowl != null)
            {
                if (bowl.Food <= 0) return;
                bowl.Food--; if (bowl.Food == 0) bowl.EmptyAt = now;
                bowl.Redraw();
                p.Eat(); Feed(p, 0.6); Cheer(p, 0.05); Dzwieki.Play("chrupanie", 600);
                EmoteBubble.Show(p, "heart");
                Social.Log("je z miski: " + t.Name + " (zostalo porcji: " + bowl.Food + ")");
            }
            else if (fire != null)
            {
                if (SelfCare[NCold] && fire.Fuel < 50 && Take("patyk", 1)) { fire.Fuel = 100; Social.Log("doklada drewna do ogniska: " + t.Name); }
                // przy ognisku siada i sie grzeje
                if (!p.Play(Environment.TickCount % 2 == 0 ? "sit_front" : "sit") && !p.Play("wait")) p.Play("look");
                EmoteBubble.Show(p, "heart");
                Social.Log("grzeje sie przy ognisku: " + t.Name);
            }
            else if (o is Blanket)
            {
                if (t.Tired > 0.25 || t.Cold > 0.4) { p.Doze(); EmoteBubble.Show(p, "zzz"); }
                else { if (!p.Play("wait")) p.Play("look"); EmoteBubble.Show(p, "heart"); }
                Social.Log("grzeje sie na kocyku: " + t.Name);
            }
            else if (tub != null)
            {
                if (tub.Water <= 0) return;
                tub.Water--; if (tub.Water == 0) tub.EmptyAt = now;
                tub.Splash();
                if (!p.Play("shake")) p.Dizzy();
                EmoteBubble.Show(p, "sweat");
                t.Dirty = 0; Cheer(p, 0.08); Fun(p, 0.1);
                var q = p; Later(1500, () => { if (q.Alive) EmoteBubble.Show(q, "star"); });
                Social.Log("kapiel w balii: " + t.Name + " (zostalo wody na kapieli: " + tub.Water + ")");
            }
            else if (tree != null)
            {
                if (tree.Done) return;
                string what = tree.NextName;
                tree.Stage++;
                tree.Redraw();
                p.Bop();
                EmoteBubble.Show(p, what == "prezent" ? "gift" : "star");
                Fun(p, 0.2); Cheer(p, 0.04);
                Social.Log("choinka: " + t.Name + (what == "prezent" ? " kladzie prezent" : what == "szpic" ? " zaklada szpic" : " wiesza: " + what) + " (" + tree.Stage + "/" + Tree.Total + ")");
                if (tree.Done)
                {
                    Tray("Choinka ubrana!");
                    foreach (var o2 in World.Pets())
                    {
                        if (o2.Sleeping || !SameFloor(o2, tree)) continue;
                        var q = o2;
                        Later(600 + rnd.Next(900), () => { if (q.Alive && q.Free) { q.Bop(); EmoteBubble.Show(q, "heart"); } });
                        Cheer(o2, 0.15);
                    }
                }
            }
        }

        // cieplo od ogniska i kocyka; true = zwierzak jest w cieple
        bool PropWarm(IPet p, Traits t, double dt)
        {
            bool warm = false;
            if (InHut(p)) { t.Cold = Math.Max(0, t.Cold - dt / 12.0); warm = true; }
            foreach (var o in Prop.All)
            {
                if (o.IsDisposed || Math.Abs(p.Feet - o.Bottom) > 10) continue;
                int d = Math.Abs(o.CX - p.CX);
                var fire = o as Fire;
                if (fire != null && fire.Burning && d < p.BodyWidth * 2 + 20 * ScaleK) { t.Cold = Math.Max(0, t.Cold - dt / 12.0); warm = true; }
                else if (o is Blanket && (((Blanket)o).Sleeper == p || d < o.PixW / 2 + p.BodyWidth / 3))
                {
                    // pod kocykiem jest najcieplej
                    t.Cold = Math.Max(0, t.Cold - dt / (((Blanket)o).Sleeper == p ? 12.0 : 40.0)); warm = true;
                }
            }
            return warm;
        }

        void PropsTick(List<IPet> all, int now, Func<IPet, bool> busy, double dt)
        {
            if (pendingProps.Count > 0)
            {
                foreach (var f in pendingProps)
                {
                    int cx, st;
                    if (!int.TryParse(f[2], out cx) || !int.TryParse(f[3], out st) || (f[1] != "roślina" && HasProp(f[1]))) continue;
                    var p = PlaceProp(f[1], cx);
                    if (p != null) { p.State = st; p.Redraw(); }
                }
                pendingProps.Clear();
            }
            int wait = NeedsFast ? 8000 : 60000;
            var bowl = Find<Bowl>();
            if (bowl != null && bowl.Food == 0 && SelfCare[NHunger] && now - bowl.EmptyAt > wait) { bowl.Food = Bowl.Full; bowl.Redraw(); Social.Log("miska napelnila sie sama (zwierzaki radza sobie same)"); }
            var tub = Find<Tub>();
            if (tub != null && tub.Water == 0 && SelfCare[NDirty] && now - tub.EmptyAt > wait) { tub.Water = Tub.Full; tub.Redraw(); Social.Log("balia napelnila sie sama (zwierzaki radza sobie same)"); }

            var rug = Find<Blanket>();
            if (rug != null && rug.Sleeper == null)
                foreach (var p in all)
                    if (p.Sleeping && !p.Dragged && Math.Abs(p.Feet - rug.Bottom) <= 10 && Math.Abs(p.CX - rug.CX) < rug.PixW / 2 + p.BodyWidth / 3)
                    {
                        rug.Cover(p);
                        Social.Log("spi pod kocykiem: " + Of(p).Name + " x=" + p.CX);
                        break;
                    }
            var tree = Find<Tree>();
            if (tree == null) return;
            // ubrana choinka cieszy: przy niej nikt sie nie nudzi
            if (tree.Stage > 0)
                foreach (var p in all)
                    if (!p.Sleeping && SameFloor(p, tree) && Math.Abs(p.CX - tree.CX) < 600)
                        Fun(p, dt / 400.0 * tree.Stage / Tree.Total);
            if (tree.Done) return;
            if (tree.Hurry) { tree.Hurry = false; treeAt = now; }
            if (now - treeAt < 0 || errands.Values.Any(e => e.Target == tree)) return;
            IPet who = null; int best = int.MaxValue;
            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || !SameFloor(p, tree)) continue;
                int d = Math.Abs(p.CX - tree.CX) + rnd.Next(300);
                if (d < best) { best = d; who = p; }
            }
            if (who == null) return;
            treeAt = now + (NeedsFast ? 1500 : 6000 + rnd.Next(9000));
            GoTo(who, tree, now);
            EmoteBubble.Show(who, "star");
        }

        IEnumerable<string> PropLines()
        {
            foreach (var p in Prop.All)
                if (!p.IsDisposed && p.Persist) yield return "prop\t" + p.Kind + "\t" + p.CX + "\t" + p.State;
        }

        public string PropSummary()
        {
            return string.Join(", ", Prop.All.Where(p => !p.IsDisposed).Select(p => p.Kind + "=" + p.State).ToArray());
        }

        static string CareText() { return new string(SelfCare.Select(b => b ? '1' : '0').ToArray()); }
        static void CareParse(string s) { for (int i = 0; i < SelfCare.Length && i < s.Length; i++) SelfCare[i] = s[i] == '1'; }
    }

    // ------------------------------------------------- okno z paskami potrzeb i rzeczami
    class NeedsPanel : Form
    {
        static NeedsPanel inst;
        public static bool IsOpen { get { return inst != null && !inst.IsDisposed; } }
        public static Action Saved;

        public static void Toggle()
        {
            if (IsOpen) { inst.Close(); return; }
            inst = new NeedsPanel();
            inst.Show();
        }

        readonly Timer refresh;
        readonly float u;
        readonly List<KeyValuePair<RectangleF, Action>> hits = new List<KeyValuePair<RectangleF, Action>>();
        static readonly string[] Cols = { "Głód", "Zmęcz.", "Nuda", "Zimno", "Brud", "Pęcherz", "Humor" };
        static readonly int[] CareOf = { Life.NHunger, -1, Life.NBored, Life.NCold, Life.NDirty, -1, -1 };
        static readonly string[] PropNames = { "Miska", "Kocyk", "Ognisko", "Balia", "Choinka", "Domek", "Skrzynia" };

        NeedsPanel()
        {
            u = Lights.Scale;
            Text = "Potrzeby zwierzaków";
            FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ShowInTaskbar = false;
            TopMost = true;
            DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size((int)(640 * u), (int)(140 * u));
            var wa = Screen.PrimaryScreen.WorkingArea;
            Location = new Point(wa.Left + 24, wa.Top + 24);
            refresh = new Timer { Interval = 1000 };
            refresh.Tick += (s, e) => { Fit(); Invalidate(); };
            refresh.Start();
            Theme.Changed += OnTheme;
            Fit();
        }

        void OnTheme() { if (!IsDisposed) Invalidate(); }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        protected override void OnFormClosed(FormClosedEventArgs e) { refresh.Stop(); Theme.Changed -= OnTheme; base.OnFormClosed(e); }

        List<IPet> Pets() { try { return World.Pets(); } catch { return new List<IPet>(); } }

        void Fit()
        {
            int n = Math.Max(1, Pets().Count);
            int h = (int)((52 + n * 26 + 114) * u);
            if (ClientSize.Height != h) ClientSize = new Size(ClientSize.Width, h);
        }

        protected override void OnMouseClick(MouseEventArgs e)
        {
            base.OnMouseClick(e);
            foreach (var h in hits.ToArray())
                if (h.Key.Contains(e.Location)) { h.Value(); if (Saved != null) Saved(); Invalidate(); return; }
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            bool xp = Theme.XP;
            g.Clear(xp ? Theme.Face : Color.FromArgb(34, 26, 40));
            g.SmoothingMode = SmoothingMode.AntiAlias;
            hits.Clear();
            var text = xp ? Color.Black : Color.FromArgb(245, 236, 250);
            var dim = xp ? Theme.Dim : Color.FromArgb(170, 155, 185);
            var life = Social.Instance != null ? Social.Instance.Life : null;
            using (var f = new Font(xp ? "Tahoma" : "Segoe UI", 8.25f))
            using (var fb = new Font(f, FontStyle.Bold))
            using (var bt = new SolidBrush(text))
            using (var bd = new SolidBrush(dim))
            using (var back = new SolidBrush(xp ? Color.White : Color.FromArgb(24, 18, 30)))
            using (var btn = new SolidBrush(xp ? Color.FromArgb(236, 233, 216) : Color.FromArgb(62, 48, 74)))
            using (var onB = new SolidBrush(Color.FromArgb(40, 150, 80)))
            using (var userB = new SolidBrush(Color.FromArgb(200, 110, 30)))
            using (var white = new SolidBrush(Color.White))
            using (var frame = new Pen(xp ? Color.FromArgb(127, 157, 185) : Color.FromArgb(90, 75, 105)))
            {
                float nameW = 96 * u, colW = (ClientSize.Width - nameW - 14 * u) / Cols.Length, y = 8 * u;
                var center = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
                for (int c = 0; c < Cols.Length; c++) g.DrawString(Cols[c], f, bd, new RectangleF(nameW + c * colW, y, colW, 16 * u), center);
                y += 19 * u;
                // kto zaspokaja potrzebe
                g.DrawString("Kto zaspokaja:", f, bd, 10 * u, y + 1 * u);
                for (int c = 0; c < Cols.Length; c++)
                {
                    int n = CareOf[c];
                    if (n < 0) continue;
                    var r = new RectangleF(nameW + c * colW + 5 * u, y, colW - 10 * u, 17 * u);
                    bool self = Life.SelfCare[n];
                    g.FillRectangle(self ? onB : userB, r);
                    g.DrawString(self ? "same" : "Ty", fb, white, r, center);
                    int nn = n;
                    hits.Add(new KeyValuePair<RectangleF, Action>(r, () => Life.SelfCare[nn] = !Life.SelfCare[nn]));
                }
                y += 25 * u;
                var pets = Pets();
                if (life == null || pets.Count == 0) { g.DrawString("Nie ma teraz żadnego zwierzaka.", f, bd, 10 * u, y); y += 26 * u; }
                else foreach (var p in pets)
                {
                    var t = life.Of(p);
                    g.DrawString(t.Name + (p.Sleeping ? " (śpi)" : ""), fb, bt, 10 * u, y + 2 * u);
                    double[] v = { t.Hunger, t.Tired, t.Bored, t.Cold, t.Dirty, life.Bladder(p), t.Happy };
                    for (int c = 0; c < v.Length; c++)
                    {
                        var r = new RectangleF(nameW + c * colW + 5 * u, y + 4 * u, colW - 10 * u, 11 * u);
                        g.FillRectangle(back, r);
                        double val = Math.Max(0, Math.Min(1, v[c]));
                        bool good = c == 6;                    // humor: duzo = dobrze; reszta: duzo = zle
                        double bad = good ? 1 - val : val;
                        Color col = bad < 0.5 ? Color.FromArgb(70, 185, 80) : bad < 0.75 ? Color.FromArgb(240, 180, 40) : Color.FromArgb(225, 70, 60);
                        using (var br = new SolidBrush(col)) g.FillRectangle(br, r.Left, r.Top, (float)(r.Width * val), r.Height);
                        g.DrawRectangle(frame, r.Left, r.Top, r.Width, r.Height);
                    }
                    y += 26 * u;
                }
                // rzeczy do postawienia
                y += 4 * u;
                g.DrawString("Rzeczy:", f, bd, 10 * u, y + 5 * u);
                float bw = (ClientSize.Width - 70 * u - 14 * u) / PropNames.Length;
                for (int i = 0; i < PropNames.Length; i++)
                {
                    var r = new RectangleF(70 * u + i * bw + 3 * u, y, bw - 6 * u, 24 * u);
                    string kind = Life.PropKinds[i];
                    bool on = Life.HasProp(kind);
                    g.FillRectangle(on ? onB : btn, r);
                    g.DrawRectangle(frame, r.Left, r.Top, r.Width, r.Height);
                    string label = PropNames[i];
                    if (kind == "choinka" && on) { var tr = Prop.All.OfType<Tree>().FirstOrDefault(); if (tr != null) label += " " + tr.Stage + "/" + Tree.Total; }
                    if (kind == "domek" && on) { var hu = Prop.All.OfType<Hut>().FirstOrDefault(); if (hu != null && !hu.Done) label += " " + hu.Stage + "/" + Hut.Steps.Length; }
                    g.DrawString(label, f, on ? white : bt, r, center);
                    if (life != null) hits.Add(new KeyValuePair<RectangleF, Action>(r, () => life.ToggleProp(kind)));
                }
                y += 30 * u;
                if (life != null) g.DrawString("Zapasy: " + life.StockText(), f, bt, 10 * u, y);
                y += 18 * u;
                g.DrawString(Life.NeedsOn ? "Zielony pasek = dobrze, czerwony = pilne. „same” – zwierzaki radzą sobie same, „Ty” – czekają na Ciebie." : "Potrzeby są wyłączone (menu: Ustawienia).", f, bd, 10 * u, y);
                g.DrawString("Rzecz przesuwasz myszą; klik = dołóż karmy, drewna, wody lub ozdoby; prawy klik = sprzątnij.", f, bd, 10 * u, y + 16 * u);
            }
        }
    }
}
