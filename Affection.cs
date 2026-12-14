// Czulosci i potrzeby: przytulanie z ulatujacymi serduszkami, calusy (takze rodzic -> mlode)
// oraz siku i kupa (kaluza, kupka ze smrodkiem, kot zakopuje; klikniecie sprzata).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // ------------------------------------------------- ulatujace serduszka (i buziak)
    class HeartPuff : AlphaForm
    {
        const int W = 140, H = 150;
        readonly Bitmap bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
        readonly Timer timer;
        readonly int left, top, n;
        readonly bool kiss;
        readonly double[] hx, hs, hp, hd;
        int frame;
        const int Frames = 42;

        HeartPuff(int x, int y, int count, bool kiss, int k)
        {
            Text = "serduszka"; CacheBitmap = false;
            this.kiss = kiss; n = count;
            left = x - W / 2; top = y - H + 10;
            var rnd = new Random(x * 31 + y + Environment.TickCount);
            hx = new double[n]; hs = new double[n]; hp = new double[n]; hd = new double[n];
            for (int i = 0; i < n; i++)
            {
                hx[i] = W / 2 + rnd.Next(-22, 23);
                hs[i] = (kiss ? 7 : 5) + rnd.NextDouble() * 5 * Math.Max(1, k / 2.0);
                hp[i] = rnd.NextDouble() * Math.PI * 2;
                hd[i] = rnd.Next(0, 12);          // opoznienie startu (klatki)
            }
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => { timer.Stop(); bmp.Dispose(); };
        }

        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public static void Burst(int x, int y, int count, bool kiss, int k)
        {
            var h = new HeartPuff(x, y, count, kiss, k);
            h.Show(); h.timer.Start(); h.Step();
        }

        static GraphicsPath Heart(float cx, float cy, float s)
        {
            var p = new GraphicsPath();
            p.AddBezier(cx, cy + s * 0.9f, cx - s * 1.3f, cy, cx - s * 0.9f, cy - s * 1.1f, cx, cy - s * 0.35f);
            p.AddBezier(cx, cy - s * 0.35f, cx + s * 0.9f, cy - s * 1.1f, cx + s * 1.3f, cy, cx, cy + s * 0.9f);
            p.CloseFigure();
            return p;
        }

        void Step()
        {
            if (++frame > Frames) { Close(); return; }
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                for (int i = 0; i < n; i++)
                {
                    double t = frame - hd[i];
                    if (t < 0) continue;
                    double life = t / (Frames - hd[i]);
                    if (life > 1) continue;
                    float cx = (float)(hx[i] + Math.Sin(hp[i] + t * 0.25) * 8);
                    float cy = (float)(H - 18 - t * 2.6);
                    float s = (float)(hs[i] * Math.Min(1, t / 5.0));
                    int a = (int)(255 * Math.Min(1, (1 - life) * 2.2));
                    Color c = (i % 3 == 0) ? Color.FromArgb(a, 255, 120, 170) : Color.FromArgb(a, 236, 50, 80);
                    using (var path = Heart(cx, cy, s))
                    using (var br = new SolidBrush(c)) g.FillPath(br, path);
                    using (var hl = new SolidBrush(Color.FromArgb(a * 2 / 3, 255, 255, 255)))
                        g.FillEllipse(hl, cx - s * 0.6f, cy - s * 0.55f, s * 0.35f, s * 0.3f);
                }
                if (kiss && frame < 26)     // odcisk ust w srodku
                {
                    int a = (int)(255 * Math.Min(1, (26 - frame) / 8.0));
                    float cx = W / 2, cy = H - 40 - frame * 0.8f, s = 9;
                    using (var br = new SolidBrush(Color.FromArgb(a, 225, 30, 70)))
                    {
                        g.FillEllipse(br, cx - s * 1.3f, cy - s * 0.55f, s * 1.35f, s * 0.75f);
                        g.FillEllipse(br, cx - s * 0.05f, cy - s * 0.55f, s * 1.35f, s * 0.75f);
                        g.FillEllipse(br, cx - s * 1.1f, cy - s * 0.05f, s * 2.2f, s * 0.8f);
                    }
                    using (var pen = new Pen(Color.FromArgb(a, 140, 10, 40), 1.4f)) g.DrawLine(pen, cx - s * 1.1f, cy + 0.1f * s, cx + s * 1.1f, cy + 0.1f * s);
                }
            }
            Draw(bmp, 255, left, top);
        }
    }

    // ------------------------------------------------- kaluza / kupka
    class Dropping : AlphaForm
    {
        public static readonly List<Dropping> All = new List<Dropping>();
        public const int Max = 12;
        public readonly bool Poop;
        public readonly IPet Maker;
        public bool Buried;
        public int CX { get { return cx; } }
        public int Y { get { return y; } }
        public int Born = Environment.TickCount;
        public Action<Dropping> Cleaned;
        int cx, y, k, frame, life, fadeOut = -1;
        readonly IntPtr wnd; int wx, wy;          // podloze - okno (kupka jedzie razem z nim)
        readonly Timer timer;
        Bitmap bmp;
        readonly int size;

        public Dropping(IPet owner, bool poop, int cx, int y, int k)
        {
            Maker = owner; Poop = poop; this.cx = cx; this.y = y; this.k = Math.Max(1, k);
            Text = poop ? "kupka" : "kałuża";
            Cursor = Cursors.Hand;
            size = Math.Max(10, (int)((owner != null ? owner.BodyWidth : 60 * this.k) * (poop ? 0.22 : 0.55)));
            life = poop ? 90000 : 30000;
            var s = owner != null ? owner.Standing : null;
            if (s != null && (s.Kind == Support.Window || s.Kind == Support.Element))
            {
                Native.RECT r;
                if (Native.GetWindowRect(s.Owner, out r)) { wnd = s.Owner; wx = r.Left; wy = r.Top; }
            }
            timer = new Timer { Interval = 120 };
            timer.Tick += (o, e) => Step();
            All.Add(this);
            while (All.Count > Max) All[0].Close();
            FormClosed += (o, e) => { timer.Stop(); All.Remove(this); if (bmp != null) bmp.Dispose(); };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Start() { Show(); timer.Start(); Render(); }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (fadeOut >= 0) return;
            fadeOut = 0;
            var c = Cleaned; if (c != null) c(this);
        }

        public void Clean() { if (fadeOut < 0) fadeOut = 0; }

        public void Bury() { if (!Poop || Buried) return; Buried = true; life = Math.Min(life, Environment.TickCount - Born + 20000); Render(); }

        void Step()
        {
            frame++;
            if (fadeOut >= 0) { fadeOut++; if (fadeOut > 5) { Close(); return; } }
            int age = Environment.TickCount - Born;
            if (age > life) { Close(); return; }
            if (wnd != IntPtr.Zero)
            {
                Native.RECT r;
                if (!Native.IsWindow(wnd) || Native.IsIconic(wnd) || !Native.GetWindowRect(wnd, out r)) { Close(); return; }
                if (r.Left != wx || r.Top != wy) { cx += r.Left - wx; y += r.Top - wy; wx = r.Left; wy = r.Top; }
            }
            Render();
        }

        void Render()
        {
            int age = Environment.TickCount - Born;
            double alpha = 1;
            if (life - age < 5000) alpha = Math.Max(0, (life - age) / 5000.0);
            if (fadeOut >= 0) alpha *= Math.Max(0, 1 - fadeOut / 5.0);
            int W, H;
            if (!Poop)
            {
                double grow = Math.Min(1, age / 1200.0);
                W = size + 8; H = Math.Max(6, size / 3) + 6;
                if (bmp == null || bmp.Width != W) { if (bmp != null) bmp.Dispose(); bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb); }
                using (var g = Graphics.FromImage(bmp))
                {
                    g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias;
                    float w = (float)(size * (0.3 + 0.7 * grow)), h = Math.Max(3f, w / 3.2f);
                    var rc = new RectangleF(W / 2f - w / 2, H - h - 2, w, h);
                    if (Przedmioty.Draw(g, "kaluza-zwierzaka", new RectangleF(rc.X - w * 0.05f, rc.Y - h * 0.25f, w * 1.1f, h * 1.4f), 215)) { }
                    else
                    using (var br = new SolidBrush(Color.FromArgb(150, 245, 215, 40))) g.FillEllipse(br, rc);
                    using (var br = new SolidBrush(Color.FromArgb(120, 255, 250, 200))) g.FillEllipse(br, rc.X + w * 0.2f, rc.Y + h * 0.2f, w * 0.25f, h * 0.3f);
                }
                Draw(bmp, (byte)(255 * alpha), cx - W / 2, y - H + 2);
                return;
            }
            W = size * 3; H = size * 3;
            if (bmp == null) bmp = new Bitmap(W, H, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent); g.SmoothingMode = SmoothingMode.AntiAlias;
                float s = size, bx = W / 2f, by = H - 2;
                if (Buried)
                {
                    using (var br = new SolidBrush(Color.FromArgb(230, 150, 125, 95))) g.FillEllipse(br, bx - s * 0.9f, by - s * 0.55f, s * 1.8f, s * 0.7f);
                    using (var br = new SolidBrush(Color.FromArgb(230, 120, 98, 72)))
                        for (int i = 0; i < 5; i++) g.FillEllipse(br, bx - s * 0.8f + i * s * 0.35f, by - s * 0.45f - (i % 2) * 2, 3, 3);
                }
                else
                {
                    Color dark = Color.FromArgb(255, 105, 62, 28), mid = Color.FromArgb(255, 140, 86, 40);
                    if (Przedmioty.Has("kupka"))
                    {
                        float kw = s * 1.7f, kh = kw * 38f / 42;           // rysunkowa kupka z ikonek
                        Przedmioty.Draw(g, "kupka", new RectangleF(bx - kw / 2, by - kh, kw, kh));
                    }
                    else
                    {
                    // trzy pietra
                    using (var br = new SolidBrush(dark)) g.FillEllipse(br, bx - s * 0.75f, by - s * 0.5f, s * 1.5f, s * 0.55f);
                    using (var br = new SolidBrush(mid)) g.FillEllipse(br, bx - s * 0.55f, by - s * 0.85f, s * 1.1f, s * 0.5f);
                    using (var br = new SolidBrush(dark)) g.FillEllipse(br, bx - s * 0.35f, by - s * 1.15f, s * 0.7f, s * 0.42f);
                    using (var path = new GraphicsPath())
                    {
                        path.AddBezier(bx - s * 0.1f, by - s * 1.05f, bx, by - s * 1.45f, bx + s * 0.25f, by - s * 1.35f, bx + s * 0.18f, by - s * 1.6f);
                        using (var pen = new Pen(dark, Math.Max(2f, s * 0.18f)) { StartCap = LineCap.Round, EndCap = LineCap.Round }) g.DrawPath(pen, path);
                    }
                    using (var br = new SolidBrush(Color.FromArgb(150, 255, 230, 200))) g.FillEllipse(br, bx - s * 0.35f, by - s * 0.78f, s * 0.25f, s * 0.13f);
                    }
                    // smrodek: falujace zielone linie
                    if (age < life - 3000)
                        using (var pen = new Pen(Color.FromArgb(170, 90, 170, 60), Math.Max(1.5f, s * 0.1f)) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            for (int j = -1; j <= 1; j++)
                            {
                                float lx = bx + j * s * 0.6f, ph = (frame + j * 3) * 0.6f;
                                var pts = new PointF[6];
                                for (int q = 0; q < 6; q++) pts[q] = new PointF(lx + (float)Math.Sin(ph + q * 1.1) * s * 0.18f, by - s * 1.6f - q * s * 0.22f - (frame % 6) * 0.6f);
                                g.DrawCurve(pen, pts);
                            }
                }
            }
            Draw(bmp, (byte)(255 * alpha), cx - W / 2, y - H + 2);
        }
    }

    partial class Life
    {
        public static bool PottyOn = true;      // zwierzaki robia potrzeby
        public static bool PottyFast;            // test: --siku
        readonly Dictionary<IPet, double> bladder = new Dictionary<IPet, double>(), bowel = new Dictionary<IPet, double>();
        readonly Dictionary<IPet, int> pottyStage = new Dictionary<IPet, int>();
        readonly Dictionary<long, int> stinkSeen = new Dictionary<long, int>();
        int pottyAt;
        readonly Random prnd = new Random();

        // ------------------------------------------------- przytulanie i calusy (wywolywane przy spotkaniu)
        string AffectionReact(IPet a, IPet b, int toB, double aff, int r)
        {
            int now = Environment.TickCount;
            if (a.Sleeping || b.Sleeping) return null;
            long key = Key(a, b);
            int mx = (a.CX + b.CX) / 2, top = Math.Min(a.TopY, b.TopY);
            if (aff > 0.6 && r < 30 && PairCd(key, "calus", now, 45000))
            {
                IPet kisser = Of(a).Social >= Of(b).Social ? a : b, kissed = kisser == a ? b : a;
                int d = Math.Sign(kissed.CX - kisser.CX); if (d == 0) d = 1;
                kisser.FaceTo(d); kissed.FaceTo(-d);
                bool para = kisser is XmlPet && kissed is XmlPet && ((XmlPet)kisser).Has("kiss_give") && ((XmlPet)kissed).Has("kiss_get");
                if (para) { kisser.Play("kiss_give"); kissed.Play("kiss_get"); }    // calus w parze: daje i dostaje
                else if (!kisser.Play("kiss")) kisser.Bop();          // nowe klatki: cmok (gdy zwierzak je ma)
                Later(350, () =>
                {
                    if (!kisser.Alive || !kissed.Alive) return;
                    EmoteBubble.Show(kisser, "kiss");
                    HeartPuff.Burst((kisser.CX + kissed.CX) / 2, Math.Min(kisser.TopY, kissed.TopY) + 6, 5, true, ScaleK);
                    if (para) EmoteBubble.Show(kissed, Of(kissed).Brave < 0.35 ? "blush" : "heart");
                    else if (Of(kissed).Brave < 0.35) { EmoteBubble.Show(kissed, "blush"); kissed.FaceTo(d); kissed.Play("shy"); }     // wstydliwy - odwraca sie zarumieniony
                    else { EmoteBubble.Show(kissed, "heart"); kissed.Cuddle(); }
                });
                Bond(a, b, 0.05); Cheer(a, 0.06); Cheer(b, 0.06);
                Note(a, "love"); Note(b, "love");
                Excite();
                return "calus (i przytulenie)";
            }
            if (aff > 0.35 && r < 40 && PairCd(key, "przytulas", now, 40000))
            {
                a.FaceTo(toB); b.FaceTo(-toB);
                if (!HugWithArms(a, b)) { if (!a.Play("hug")) a.Cuddle(); if (!b.Play("hug")) b.Cuddle(); }
                EmoteBubble.Show(a, "hug"); Later(250, () => EmoteBubble.Show(b, "hug"));
                HeartPuff.Burst(mx, top + 4, 7, false, ScaleK);
                Later(1700, () => { if (a.Alive && b.Alive && !a.Sleeping && !b.Sleeping && prnd.Next(2) == 0) { a.Bop(); b.Bop(); } });   // kolysanie w objeciach
                Bond(a, b, 0.03); Cheer(a, 0.05); Cheer(b, 0.05);
                Note(a, "love"); Note(b, "love");
                Excite();
                return "mocne przytulanie";
            }
            return null;
        }

        bool PairCd(long key, string what, int now, int ms)
        {
            int k = (int)(key ^ (key >> 32)) ^ what.GetHashCode();
            int t;
            if (actCd.TryGetValue(k, out t) && now - t < 0) return false;
            actCd[k] = now + ms;
            return true;
        }

        // rodzic daje buziaka mlodemu, ktore za nim chodzi
        void ParentKiss(List<IPet> all, int now)
        {
            foreach (var kv in following.ToList())
            {
                IPet kid = kv.Key, par = kv.Value.Key;
                if (!Of(kid).Baby || !kid.Alive || !par.Alive || kid.Sleeping || par.Sleeping || !par.Free) continue;
                if (Math.Abs(kid.CX - par.CX) > par.BodyWidth || !SameLevel(kid, par) || !Cd(par, "buziak-mlode", now, 90000) || prnd.Next(100) > 30) continue;
                par.FaceTo(Math.Sign(kid.CX - par.CX)); par.Bop();
                EmoteBubble.Show(par, "kiss");
                Later(400, () => { if (kid.Alive) { EmoteBubble.Show(kid, "heart"); HeartPuff.Burst(kid.CX, kid.TopY, 3, true, ScaleK); } });
                Social.Log("buziak dla mlodego: " + Of(par).Name + " -> " + Of(kid).Name);
            }
        }

        // ------------------------------------------------- potrzeby
        public void Fed(IPet p, double food, double drink)
        {
            double v;
            bowel.TryGetValue(p, out v); bowel[p] = v + food;
            bladder.TryGetValue(p, out v); bladder[p] = v + drink;
        }

        void PottyTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            ParentKiss(all, now);
            DroppingReactions(all, now);
            if (now - pottyAt < 1000) return;
            double dt = pottyAt == 0 ? 1 : (now - pottyAt) / 1000.0;
            pottyAt = now;
            if (!PottyOn) return;
            double speed = PottyFast ? 25 : 1;
            foreach (var p in all)
            {
                if (pottyStage.ContainsKey(p) || p.Dragged) continue;
                var t = Of(p);
                double m = (p.Sleeping ? 0.3 : 1) * (t.Baby ? 1.5 : 1) * speed;
                double b, w;
                bladder.TryGetValue(p, out b); bowel.TryGetValue(p, out w);
                b += dt * m / (9 * 60.0);            // siku mniej wiecej co 9 minut
                w += dt * m / (25 * 60.0);           // kupa co ~25 minut (szybciej po jedzeniu)
                bladder[p] = b; bowel[p] = w;
                if (p.Sleeping || !p.Free || busy(p) || !p.Grounded) continue;
                bool poop = w >= 1, pee = b >= 1;
                if (!poop && !pee) continue;
                double level = Math.Max(b, w);
                var sup = p.Standing;
                bool good = sup != null && (sup.Kind == Support.Floor || sup.Kind == Support.Window || sup.Kind == Support.Element || sup.Kind == Support.Visual);
                if (!good && level < 1.3) continue;           // na plecach kolegi / kablu - poczeka
                StartPotty(p, poop, level >= 1.3, now);
            }
        }

        void StartPotty(IPet p, bool poop, bool urgent, int now)
        {
            var t = Of(p);
            pottyStage[p] = 1;
            bool cat = Kind(p).IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0;
            EmoteBubble.Show(p, urgent ? "sweat" : poop ? "poop" : "pee");
            if (cat || t.Curious > 0.6) { if (!p.Play("sniff")) p.Play("look"); }     // najpierw wybiera miejsce
            Later(cat ? 1300 : 600, () =>
            {
                if (!p.Alive || p.Dragged || !p.Grounded) { pottyStage.Remove(p); return; }
                if (!p.Play(poop ? "poop" : "pee") && !p.Play(poop ? "curl" : "wait")) p.Play("look");                     // kucniecie / postoj
                Later(900, () =>
                {
                    if (!p.Alive || !p.Grounded) { pottyStage.Remove(p); return; }
                    int back = p.CX - p.Facing * (int)(p.BodyWidth * (poop ? 0.32 : 0.2));
                    var d = new Dropping(p, poop, back, p.Feet, ScaleK);
                    d.Cleaned = Cleaned;
                    d.Start();
                    if (poop) bowel[p] = 0; else bladder[p] = 0;
                    if (poop && bladder.ContainsKey(p) && bladder[p] > 0.6) bladder[p] = 0;   // przy okazji
                    Social.Log((poop ? "kupa: " : "siku: ") + t.Name + (urgent ? " (nie zdazyl!)" : ""));
                    Later(1400, () =>
                    {
                        pottyStage.Remove(p);
                        if (!p.Alive) return;
                        if (cat && poop)
                        {
                            // kot zakopuje: odwraca sie i grzebie
                            p.FaceTo(Math.Sign(d.CX - p.CX) == 0 ? -p.Facing : Math.Sign(p.CX - d.CX));
                            if (!p.Play("bury") && !p.Play("kick")) p.Play("stomp");
                            Later(1100, () => { if (!d.IsDisposed) d.Bury(); if (p.Alive) EmoteBubble.Show(p, "star"); });
                        }
                        else
                        {
                            EmoteBubble.Show(p, urgent ? "blush" : "note");
                            if (p.Free) p.WalkTowards(p.Facing);
                        }
                    });
                });
            });
        }

        void Cleaned(Dropping d)
        {
            // najblizszy zwierzak dziekuje za sprzatniecie
            IPet best = null; int bd = 500;
            foreach (var p in World.Pets())
            {
                int dd = Math.Abs(p.CX - d.CX) + Math.Abs(p.Feet - d.Y);
                if (dd < bd && !p.Sleeping) { bd = dd; best = p; }
            }
            if (best != null) { EmoteBubble.Show(best, "heart"); Cheer(best, 0.03); }
            Social.Log("sprzatniete: " + (d.Poop ? "kupka" : "kaluza"));
        }

        public static int DroppingCount { get { return Dropping.All.Count; } }
        public static void CleanAll() { foreach (var d in Dropping.All.ToList()) d.Clean(); }

        void DroppingReactions(List<IPet> all, int now)
        {
            if (Dropping.All.Count == 0) return;
            foreach (var d in Dropping.All.ToList())
            {
                if (d.IsDisposed || d.Buried) continue;
                foreach (var p in all)
                {
                    if (p == d.Maker && now - d.Born < 20000) continue;
                    if (!p.Free || p.Sleeping || Math.Abs(p.Feet - d.Y) > 6 || Math.Abs(p.CX - d.CX) > p.BodyWidth * 0.5) continue;
                    long key = ((long)p.GetHashCode() << 32) ^ d.GetHashCode();
                    if (stinkSeen.ContainsKey(key)) continue;
                    stinkSeen[key] = now;
                    if (stinkSeen.Count > 300) stinkSeen.Clear();
                    int away = p.CX >= d.CX ? 1 : -1;
                    if (d.Poop && Of(p).Curious > 0.55 && prnd.Next(100) < 50)
                    {
                        p.FaceTo(-away);
                        if (!p.Play("sniff")) p.Play("look");
                        EmoteBubble.Show(p, "?");
                        Later(1200, () => { if (p.Alive) { EmoteBubble.Show(p, "stink"); if (p.Play("stink")) Later(650, () => { if (p.Alive) p.Startle(away); }); else p.Startle(away); } });
                        GotDirty(p, 0.6);
                    }
                    else if (d.Poop) { EmoteBubble.Show(p, "stink"); p.Startle(away); GotDirty(p, 1); }
                    else { EmoteBubble.Show(p, "sweat"); p.HopOver(p.Facing, p.BodyWidth); }      // przeskakuje kaluze
                    Cheer(p, -0.01);
                    Social.Log("fuj! " + Of(p).Name + (d.Poop ? " wdepnal w kupke" : " omija kaluze"));
                }
            }
        }
    }
}
