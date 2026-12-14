// Rakietki odpalane przez zwierzaki: zwierzak stawia rakietke na patyku obok siebie (na pasku zadan albo krawedzi okna),
// podpala lont, odskakuje, a po chwili rakietka wylatuje (z widocznym korpusem) i wybucha jak w pokazie fajerwerkow.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    class PetRocket : AlphaForm
    {
        const int LW = 22, LH = 26;              // rozmiar w pikselach logicznych (rakietka 12 na srodku, po bokach miejsce na iskry lontu)
        public const double FuseMs = 2600;
        readonly int k, cx, ground;
        readonly Bitmap bmp;
        readonly Timer timer;
        readonly Random rnd = new Random();
        double fuse = -1;                        // -1 = nie podpalona; potem ms od podpalenia
        int last;
        public bool Lit { get { return fuse >= 0; } }
        public event Action Launched;

        public PetRocket(int cx, int ground, int k)
        {
            this.k = Math.Max(1, k); this.cx = cx; this.ground = ground;
            Text = "rakietka";
            bmp = new Bitmap(LW * this.k, LH * this.k, PixelFormat.Format32bppArgb);
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => timer.Stop();
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Start() { Show(); Render(); last = Environment.TickCount; timer.Start(); }

        public void Light()
        {
            if (Lit) return;
            fuse = 0; last = Environment.TickCount;
            Fireworks.Play("fuse");
        }

        void Step()
        {
            int now = Environment.TickCount, dt = now - last; last = now;
            if (Lit)
            {
                fuse += dt;
                if (fuse >= FuseMs)
                {
                    timer.Stop();
                    // korpus rakietki startuje z miejsca, w ktorym stoi na patyku
                    Fireworks.LaunchTube(cx, ground - 15 * k);
                    var l = Launched; if (l != null) try { l(); } catch (Exception) { }
                    Close();
                    return;
                }
            }
            Render();
        }

        // iskra lontu jak zimne ognie: migajaca poswiata, jasny srodek i rozpryskujace sie, rozwidlone iskierki (co klatke inne)
        void ZimneOgnie(Graphics g, float x, float y)
        {
            float glow = 2.2f + (float)rnd.NextDouble() * 0.8f;
            using (var b = new SolidBrush(Color.FromArgb(70 + rnd.Next(40), 255, 200, 90))) g.FillEllipse(b, x - glow, y - glow, glow * 2, glow * 2);
            using (var b = new SolidBrush(Color.FromArgb(200, 255, 230, 120))) g.FillEllipse(b, x - 1.2f, y - 1.2f, 2.4f, 2.4f);
            int n = 9 + rnd.Next(6);
            for (int i = 0; i < n; i++)
            {
                double a = rnd.NextDouble() * Math.PI * 2, len = 1.4 + rnd.NextDouble() * 3.2;
                float ex = x + (float)(Math.Cos(a) * len), ey = y + (float)(Math.Sin(a) * len);
                var c = rnd.Next(3) == 0 ? Color.FromArgb(230, 255, 255, 235) : rnd.Next(2) == 0 ? Color.FromArgb(230, 255, 215, 90) : Color.FromArgb(220, 255, 150, 40);
                using (var p = new Pen(c, 0.28f))
                {
                    g.DrawLine(p, x + (float)(Math.Cos(a) * 0.6), y + (float)(Math.Sin(a) * 0.6), ex, ey);
                    if (len > 2.6 && rnd.Next(2) == 0)                       // rozwidlenie na koncu iskierki
                        for (int s = -1; s <= 1; s += 2)
                        {
                            double b2 = a + s * 0.7;
                            g.DrawLine(p, ex, ey, ex + (float)(Math.Cos(b2) * 0.8), ey + (float)(Math.Sin(b2) * 0.8));
                        }
                }
            }
            for (int i = 0; i < 4; i++)                                          // luzne drobinki dalej od srodka
            {
                double a = rnd.NextDouble() * Math.PI * 2, r = 3 + rnd.NextDouble() * 2.2;
                using (var b = new SolidBrush(i % 2 == 0 ? Color.FromArgb(255, 255, 220, 110) : Color.FromArgb(255, 255, 140, 40)))
                    g.FillRectangle(b, x + (float)(Math.Cos(a) * r), y + (float)(Math.Sin(a) * r), 0.5f, 0.5f);
            }
            using (var b = new SolidBrush(Color.FromArgb(255, 255, 255, 245))) g.FillEllipse(b, x - 0.55f, y - 0.55f, 1.1f, 1.1f);
        }

        void Render()
        {
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.ScaleTransform(k, k);
                g.TranslateTransform((LW - 12) / 2f, 0);
                if (Przedmioty.Has("rakietka"))
                {
                    var sz = Przedmioty.Size("rakietka");
                    float h = 25.5f, w = sz.Width * h / sz.Height, x0 = 6 - w / 2, y0 = 25.6f - h;
                    Przedmioty.Draw(g, "rakietka", new RectangleF(x0, y0, w, h));
                    if (Lit)
                    {
                        // iskra biegnie po loncie od konca do tuby
                        double t = Math.Min(1, fuse / FuseMs);
                        float fx = x0 + w * (float)(0.93 - 0.33 * t), fy = y0 + h * (float)(0.66 - 0.08 * t);
                        ZimneOgnie(g, fx, fy);
                    }
                }
                else
                {
                // patyk wbity w podloze
                using (var p = new Pen(Color.FromArgb(150, 105, 60), 1f)) g.DrawLine(p, 6, 15, 6, 25.5f);
                // korpus: czerwona tuba ze zlotym paskiem, stozek u gory
                using (var b = new SolidBrush(Color.FromArgb(215, 45, 50))) g.FillRectangle(b, 3.5f, 6, 5, 10);
                using (var b = new SolidBrush(Color.FromArgb(240, 195, 60))) g.FillRectangle(b, 3.5f, 9.5f, 5, 1.6f);
                using (var b = new SolidBrush(Color.FromArgb(60, 0, 0, 0))) g.FillRectangle(b, 6.8f, 6, 1.7f, 10);
                using (var b = new SolidBrush(Color.FromArgb(240, 195, 60))) g.FillPolygon(b, new[] { new PointF(3.2f, 6.2f), new PointF(6, 1.2f), new PointF(8.8f, 6.2f) });
                using (var p = new Pen(Color.FromArgb(200, 70, 30, 30), 0.5f)) { g.DrawRectangle(p, 3.5f, 6, 5, 10); g.DrawPolygon(p, new[] { new PointF(3.2f, 6.2f), new PointF(6, 1.2f), new PointF(8.8f, 6.2f) }); }
                // lont: wychodzi spod tuby i zawija sie w bok; podpalony skraca sie, na koncu iskry
                double left = Lit ? Math.Max(0, 1 - fuse / FuseMs) : 1;
                var pts = new List<PointF>();
                for (int i = 0; i <= 10; i++) { double t = i / 10.0; pts.Add(new PointF((float)(6 + 4.5 * t), (float)(16 + 4 * t - 3 * t * t))); }
                int n = Math.Max(1, (int)Math.Round(10 * left));
                if (n >= 1) using (var p = new Pen(Color.FromArgb(70, 60, 50), 0.7f)) g.DrawLines(p, pts.Take(n + 1).ToArray());
                if (Lit)
                {
                    var tip = pts[Math.Min(n, pts.Count - 1)];
                    ZimneOgnie(g, tip.X, tip.Y);
                }
                }
            }
            Draw(bmp, 255, cx - LW * k / 2, ground - LH * k);
        }
    }

    partial class Life
    {
        public static bool PetsLaunch = true;           // zwierzaki same odpalaja rakietki (ustawienia)
        public static int RocketTestMs;                 // test: co ile ms rakietka (0 = normalnie)
        int rocketAt;                                   // kiedy nastepna proba
        PetRocket rocketNow;

        // wywolywane co tick z Extras
        void PetRocketTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (rocketNow != null && !rocketNow.IsDisposed) return;
            if (rocketAt == 0) { rocketAt = now + NextRocketMs(); return; }
            if (now - rocketAt < 0) return;
            rocketAt = now + NextRocketMs();
            if (!PetsLaunch && RocketTestMs == 0) return;
            LaunchByPet(all, busy, false);
        }

        int NextRocketMs()
        {
            if (RocketTestMs > 0) return RocketTestMs;
            var t = DateTime.Now;
            bool sylwester = (t.Month == 12 && t.Day == 31 && t.Hour >= 18) || (t.Month == 1 && t.Day == 1 && t.Hour < 3);
            return sylwester ? (2 + rnd.Next(4)) * 60000 : (20 + rnd.Next(26)) * 60000;
        }

        // odpala najodwazniejszy wolny zwierzak (z menu: "Daj zwierzakom rakietke" - wtedy tez mniej odwazny)
        // laboratorium: rakietke odpala wskazany zwierzak
        public bool LaunchBy(IPet who)
        {
            if (who == null || !who.Alive || !who.Free) return false;
            return LaunchByPet(new List<IPet> { who }, null, true);
        }

        public bool LaunchByPet(List<IPet> all, Func<IPet, bool> busy, bool asked)
        {
            if (rocketNow != null && !rocketNow.IsDisposed) return false;
            var cands = all.Where(p => p.Alive && p.Free && !p.Sleeping && (busy == null || !busy(p)) && (asked || Of(p).Brave >= 0.35)).ToList();
            if (cands.Count == 0) return false;
            var p0 = cands.OrderByDescending(p => Of(p).Brave + rnd.NextDouble() * 0.3).First();
            all = World.Pets().ToList();
            var t = Of(p0);
            int side = p0.Facing;
            var wa = Screen.FromPoint(new Point(p0.CX, Math.Max(0, p0.Feet - 1))).WorkingArea;
            int x = p0.CX + side * (p0.BodyWidth / 2 + 10 * ScaleK);
            if (x < wa.Left + 20 || x > wa.Right - 20) { side = -side; x = p0.CX + side * (p0.BodyWidth / 2 + 10 * ScaleK); }
            var r = new PetRocket(x, p0.Feet, ScaleK);
            rocketNow = r;
            r.Start();
            Social.Log("stawia rakietke: " + t.Name);
            if (!p0.Play("review") && !p0.Play("sniff")) p0.Bop();
            EmoteBubble.Show(p0, "!");
            var pet = p0;
            Later(1400, () =>
            {
                if (r.IsDisposed) return;
                r.Light();
                Social.Log("odpala rakietke: " + t.Name);
                if (pet.Alive) { pet.Startle(-side); EmoteBubble.Show(pet, "boom"); }
                foreach (var o in all) if (o != pet && o.Alive && !o.Sleeping && Math.Abs(o.CX - x) < 600) EmoteBubble.Show(o, "star");
            });
            r.Launched += () => { Fun(pet, 0.4); Cheer(pet, 0.1); };
            return true;
        }
    }
}
