// Jedzenie z paczek N23 (kaski w trzech stanach, okruszki) i miska z N24 (grafika/domowe.png, tools/paczki_n23.py),
// miska z woda N25 i lozko pietrowe N26 (grafika/lozko.png, tools/paczki_n25.py) z piciem, pragnieniem i spaniem we dwoje.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    static class Jedzenie
    {
        static readonly Random rnd = new Random();

        static double Scale(IPet p) { var x = p as XmlPet; return x != null ? x.Scale : Blanket.PetScale; }

        // ulubiony kasek gatunku (czasem cos wspolnego: marchewka, karma, ciastko)
        public static string For(IPet p)
        {
            string k = Life.Kind(p);
            if (rnd.Next(5) == 0) return new[] { "marchewka", "karma", "ciastko" }[rnd.Next(3)];
            if (k.IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0) return "rybka";
            if (k.IndexOf("Rudka", StringComparison.OrdinalIgnoreCase) >= 0) return rnd.Next(2) == 0 ? "jajko" : "kurze-udko";
            if (k.IndexOf("Bela", StringComparison.OrdinalIgnoreCase) >= 0) return rnd.Next(2) == 0 ? "koniczyna" : "siano";
            if (k.IndexOf("Tuptu", StringComparison.OrdinalIgnoreCase) >= 0) return rnd.Next(2) == 0 ? "jagody" : "grzybek";
            return "karma";
        }

        // zawartosc miski dla gatunku
        public static string BowlFor(string kind)
        {
            if (kind.IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0) return "rybki";
            if (kind.IndexOf("Bela", StringComparison.OrdinalIgnoreCase) >= 0) return "koniczyna";
            if (kind.IndexOf("Tuptu", StringComparison.OrdinalIgnoreCase) >= 0) return "jagody";
            return "karma";
        }

        // kasek lezacy na ziemi: caly -> nadgryziony -> resztka, potem znika
        public static bool Bite(IPet p, string food, int cx, int feet, int ms)
        {
            string n = "jedzenie-" + food + "-";
            if (!Przedmioty.Has(n + "caly")) return false;
            float s = (float)(32 * Scale(p));
            var sp = new ScenaSprite(new[] { n + "caly", n + "nadgryziony", n + "resztka" }, ms / 3, s, s, ms) { Loop = false, FadeMs = 250 };
            sp.Path = t => new PointF(cx, feet);
            sp.Start();
            return true;
        }

        // okruszki spadajace z pyszczka jedzacego zwierzaka
        public static void Crumbs(IPet p)
        {
            if (!Przedmioty.Has("okruszki-01")) return;
            float s = (float)(32 * Scale(p));
            int cx = p.CX + p.Facing * (int)(p.BodyWidth * 0.38), feet = p.Feet;
            var sp = new ScenaSprite(ScenaSprite.Seq("okruszki-", 4), 64 * 2, s, s, 64 * 2 * 4 * 2) { Loop = true, FadeMs = 150 };
            sp.Path = t => new PointF(cx, feet);
            sp.Start();
        }
    }

    // arkusz z wycinkami do obrysu: nazwa x y w h ox oy (ox, oy = polozenie wycinka w polu 1x)
    static class Lozkowe
    {
        static Bitmap bm; static readonly Dictionary<string, float[]> c = new Dictionary<string, float[]>(); static bool tried;
        static void Load()
        {
            if (tried) return; tried = true;
            try
            {
                bm = Nakladki.Res("lozko.png");
                using (var rs = typeof(Lozkowe).Assembly.GetManifestResourceStream("lozko.txt"))
                    if (rs != null) using (var rd = new System.IO.StreamReader(rs))
                    {
                        string line;
                        while ((line = rd.ReadLine()) != null)
                        {
                            var s = line.Split(' ');
                            if (s.Length != 7) continue;
                            var v = new float[6];
                            for (int i = 0; i < 6; i++) v[i] = float.Parse(s[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                            c[s[0]] = v;
                        }
                    }
            }
            catch { bm = null; }
        }
        public static bool Has(string n) { Load(); return bm != null && c.ContainsKey(n); }
        static readonly Dictionary<string, Bitmap> scarfCache = new Dictionary<string, Bitmap>();
        // poza zwierzaka w kolorze jego szalika (rysunki lozka maja szalik turkusowy)
        public static bool DrawPet(Graphics g, string n, IPet p, float fx, float fy, float f)
        {
            var xp = p as XmlPet; int sc = xp != null && xp.Def.HasScarf ? xp.Def.Scarf : 0;
            if (!Has(n)) return false;
            var v = c[n]; Bitmap im; string key = n + "|" + sc;
            float s = xp != null && (xp.SizeMul < 1 || xp.Mode == "baby") ? 0.62f : 1f;     // maluch: mniejsza poza, stopy w tym samym miejscu
            if (!scarfCache.TryGetValue(key, out im))
            {
                im = new Bitmap((int)v[2], (int)v[3], System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var gg = Graphics.FromImage(im)) gg.DrawImage(bm, new Rectangle(0, 0, im.Width, im.Height), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
                if (sc > 0) PetDef.RecolorScarf(im, sc);
                scarfCache[key] = im;
            }
            var ip = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float w = v[2] / 2f * f, h = v[3] / 2f * f;
            g.DrawImage(im, new RectangleF(fx + v[4] * f + w * (1 - s) / 2, fy + v[5] * f + h * (1 - s), w * s, h * s));
            g.InterpolationMode = ip; g.PixelOffsetMode = po;
            return true;
        }
        // f = jednostki rysowania na piksel pola 1x; (fx, fy) = lewy gorny rog pola
        public static bool Draw(Graphics g, string n, float fx, float fy, float f)
        {
            if (!Has(n)) return false;
            var v = c[n];
            var im = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(bm, new RectangleF(fx + v[4] * f, fy + v[5] * f, v[2] / 2f * f, v[3] / 2f * f), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
            g.InterpolationMode = im; g.PixelOffsetMode = po;
            return true;
        }
        public static string Species(IPet p)
        {
            string k = Life.Kind(p);
            if (k.IndexOf("Rudka", StringComparison.OrdinalIgnoreCase) >= 0) return "rudka";
            if (k.IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0) return "mruczek";
            if (k.IndexOf("Bela", StringComparison.OrdinalIgnoreCase) >= 0) return "bela";
            if (k.IndexOf("Tuptu", StringComparison.OrdinalIgnoreCase) >= 0) return "tuptus";
            return null;
        }
    }

    // ------------------------------------------------- miska z woda (N25): falowanie, picie, chlapanie
    class WaterBowl : Prop
    {
        public const int Full = 4;
        public int Water = Full;
        public int EmptyAt;
        int anim; string animKind = "picie";
        static bool Art { get { return Lozkowe.Has("miska-woda-4"); } }
        public WaterBowl(int cx, int k) : base("woda", cx, (int)Math.Ceiling(60 * Blanket.PetScale / k), (int)Math.Ceiling(32 * Blanket.PetScale / k), k) { }
        public override int State { get { return Water; } set { Water = Math.Max(0, Math.Min(Full, value)); } }
        protected override void Used() { Water = Full; Social.Log("miska z woda napelniona przez czlowieka"); }
        protected override bool Animated { get { return anim > 0 || Water > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 85; } }
        protected override void Step() { if (anim > 0) anim--; }
        public void Drink() { animKind = "picie"; anim = 6; }
        public void Splash() { animKind = "chlap"; anim = 6; Dzwieki.Play("plusk"); }

        protected override void Render(Graphics g)
        {
            float f = LW / 60f;
            if (Art)
            {
                string n = anim > 0 ? "miska-woda-" + animKind + "-" + (7 - anim).ToString("00")
                         : Water > 0 ? "miska-woda-fala-" + Water + "-" + ((frame % 6) + 1).ToString("00")
                         : "miska-woda-0";
                if (!Lozkowe.Draw(g, n, 0, 0, f)) Lozkowe.Draw(g, "miska-woda-" + Water, 0, 0, f);
                return;
            }
            using (var b = new SolidBrush(Color.FromArgb(70, 150, 220))) if (Water > 0) g.FillRectangle(b, 3 * f, (14 - Water * 2) * f, 54 * f, (Water * 2 + 2) * f);
            using (var b = new SolidBrush(Color.FromArgb(235, 225, 205))) g.FillRectangle(b, 2 * f, 16 * f, 56 * f, 14 * f);
            using (var b = new SolidBrush(Color.FromArgb(60, 140, 200))) g.FillRectangle(b, 2 * f, 16 * f, 56 * f, 3 * f);
        }
    }

    // ------------------------------------------------- lozko pietrowe (N26): dwa zwierzaki spia naraz, na gore po drabince
    // Lozko samo rysuje spiacych (pozy z paczki) pod kocykami i wspinajacego sie zwierzaka; sam zwierzak jest wtedy schowany (Veil).
    class Bunk : Prop
    {
        const float FW = 170, FH = 195, OY = 35;          // pole rysowania: lozko 120 x 160 + miejsce na wspinaczke (prawo, gora)
        static readonly float[] creakDx = { -1.85f, 1.35f, 0 };
        public new IPet Top, Bottom;
        public IPet Climber;
        int climbAt, creak;
        public Bunk(int cx, int k) : base("lozko", cx, (int)Math.Ceiling(FW * Blanket.PetScale / k), (int)Math.Ceiling(FH * Blanket.PetScale / k), k) { }
        public override int State { get { return 0; } set { } }
        protected override bool Animated { get { return Top != null || Bottom != null || Climber != null || creak > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 100; } }
        new float F { get { return LW / FW; } }
        int ScreenX(float fieldX) { return CX - PixW / 2 + (int)(fieldX * F * k); }
        public int BedCX { get { return ScreenX(53); } }
        public int LadderX { get { return ScreenX(110); } }
        public bool Holds(IPet p) { return p != null && (p == Top || p == Bottom || p == Climber); }

        // maluch spi tylko na dole (na drabinke sie nie wspina)
        public bool FreeFor(IPet p, bool baby = false)
        {
            if (Holds(p) || Lozkowe.Species(p) == null || !(p is XmlPet) || World.Pets().Count == 0) return false;
            if (baby) return Bottom == null;
            return Bottom == null || Top == null && Climber == null;
        }

        // zwierzak przy lozku idzie spac: na dol, a gdy dol zajety - po drabince na gore
        public bool Take(IPet p, bool baby = false)
        {
            var xp = p as XmlPet;
            if (IsDisposed || xp == null || !FreeFor(p, baby)) return false;      // sprzatniete lozko nie moze schowac zwierzaka na zawsze
            if (Bottom == null)
            {
                Bottom = p; xp.SnapTo(BedCX); p.Doze(); xp.Veil = true; xp.Repaint();
                Social.Log("spi w lozku na dole: " + p);
            }
            else
            {
                Climber = p; climbAt = Environment.TickCount; xp.SnapTo(LadderX); xp.Veil = true; xp.Repaint(); xp.Hold(6000);
                Social.Log("wspina sie po drabince: " + p);
            }
            Redraw();
            return true;
        }

        void Release(IPet p, bool top)
        {
            var xp = p as XmlPet;
            if (p == Top) Top = null; if (p == Bottom) Bottom = null; if (p == Climber) Climber = null;
            if (xp != null && xp.Alive)
            {
                if (!p.Dragged) xp.SnapTo(top ? LadderX : BedCX);
                xp.Veil = false; xp.Repaint();
                if (top && !p.Sleeping && !p.Dragged) { if (!p.Play("land")) p.Bop(); }
            }
            Social.Log((top ? "zszedl z gornego lozka: " : "wstal z lozka: ") + p);
            if (!IsDisposed) Redraw();          // bez tego zostaje stary obraz ze spiacym, choc zwierzak juz wyszedl
        }

        protected override void Step()
        {
            if (creak > 0) creak--;
            if (Climber != null)
            {
                var c = Climber;
                if (!c.Alive || c.Dragged) Release(c, true);
                else if ((Environment.TickCount - climbAt) / 110 >= 19)
                {
                    Climber = null; Top = c; creak = 3; c.Doze();
                    Social.Log("spi w lozku na gorze: " + c);
                }
            }
            if (Top != null && (!Top.Alive || Top.Dragged || !Top.Sleeping)) Release(Top, true);
            if (Bottom != null && (!Bottom.Alive || Bottom.Dragged || !Bottom.Sleeping)) Release(Bottom, false);
            foreach (var q in new[] { Top, Bottom }) { var xq = q as XmlPet; if (xq != null && !xq.Veil) { xq.Veil = true; xq.Repaint(); } }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var q in new[] { Top, Bottom, Climber }) if (q != null) Release(q, q != Bottom);
            base.OnFormClosed(e);
        }

        protected override void Render(Graphics g)
        {
            float f = F, oy = OY * f;
            if (!Lozkowe.Has("lozko-tyl"))
            {
                using (var b = new SolidBrush(Color.FromArgb(200, 150, 90))) { g.FillRectangle(b, 4 * f, oy, 8 * f, 160 * f); g.FillRectangle(b, 100 * f, oy, 8 * f, 160 * f); g.FillRectangle(b, 4 * f, oy + 72 * f, 104 * f, 8 * f); g.FillRectangle(b, 4 * f, oy + 142 * f, 104 * f, 8 * f); }
                return;
            }
            if (creak > 0)
            {
                float dx = creakDx[3 - creak];
                using (var mx = new Matrix(1, 0, -dx / 160f, 1, dx * f + dx * oy / 160f, 0)) g.MultiplyTransform(mx);
            }
            Lozkowe.Draw(g, "lozko-tyl", 0, oy, f);
            if (Top != null) Lozkowe.DrawPet(g, "poza-gora-" + Lozkowe.Species(Top), Top, 0, oy, f);
            if (Bottom != null) Lozkowe.DrawPet(g, "poza-dol-" + Lozkowe.Species(Bottom), Bottom, 0, oy, f);
            string br = "-poruszony-0" + (1 + (frame / 4) % 2);
            Lozkowe.Draw(g, "lozko-kocyk-gora" + (Top != null ? br : "-odkryty"), 0, oy, f);
            Lozkowe.Draw(g, "lozko-kocyk-dol" + (Bottom != null ? br : "-odkryty"), 0, oy, f);
            Lozkowe.Draw(g, "lozko-przod", 0, oy, f);
            if (Climber != null)
            {
                int n = (Environment.TickCount - climbAt) / 110;
                float y = 58f - 4.25f * Math.Min(n, 19);           // start z lapami na podlodze (pole konczy sie na podlodze)
                Lozkowe.DrawPet(g, "wspin-" + Lozkowe.Species(Climber) + "-" + ((n % 8) + 1).ToString("00"), Climber, 77.5f * f, oy + y * f, f);
            }
            Lozkowe.Draw(g, "lozko-drabinka", 0, oy, f);
        }
    }

    partial class Life
    {
        readonly Dictionary<IPet, double> thirst = new Dictionary<IPet, double>();
        int domoweAt;

        public void Thirsty(IPet p, double d) { double v; thirst.TryGetValue(p, out v); thirst[p] = Math.Max(0, Math.Min(1, v + d)); }

        // pragnienie (rosnie z czasem i po jedzeniu; bez miski z woda nikt nie marudzi), lozko dla zmeczonych
        void DomoweTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!worldTimers.Due("domoweAt",now,1000)) return;
            double dt = domoweAt == 0 ? 1 : Math.Min(5,unchecked((uint)(now-domoweAt)) / 1000.0);
            domoweAt = now;
            var wb = Find<WaterBowl>(); var bunk = Find<Bunk>();
            int wait = NeedsFast ? 8000 : 60000;
            if (wb != null && wb.Water == 0 && SelfCare[NHunger] && now - wb.EmptyAt > wait) { wb.Water = WaterBowl.Full; wb.Redraw(); Social.Log("miska z woda napelnila sie sama"); }
            foreach (var p in all)
            {
                if (bunk != null && bunk.Holds(p)) continue;
                double th; thirst.TryGetValue(p, out th);
                th = Math.Min(1, th + dt / (NeedsFast ? 25.0 : 7 * 60.0) * (p.Sleeping ? 0.3 : 1));
                thirst[p] = th;
                var t = Of(p);
                if (!p.Free || busy(p) || errands.ContainsKey(p)) continue;
                if (wb != null && th > 0.7 && !p.Sleeping && wb.Water > 0 && SameFloor(p, wb) && Cd(p, "idzie-pic", now, 20000)) { GoTo(p, wb, now); continue; }
                if (bunk == null || !bunk.FreeFor(p, t.Baby) || !SameFloor(p, bunk)) continue;
                if (p.Sleeping)
                {
                    if (Math.Abs(p.CX - bunk.BedCX) < bunk.PixW / 2) bunk.Take(p, t.Baby);          // zasnal tuz przy lozku
                }
                else if (t.Tired > 0.75 && Cd(p, "idzie-do-lozka", now, 30000)) GoTo(p, bunk, now);
            }
            foreach (var k in thirst.Keys.Where(k => !k.Alive).ToList()) thirst.Remove(k);
        }

        // wywolywane z UseProp: picie i klad zenie sie do lozka
        bool UseDomowe(IPet p, Traits t, Prop o, int now)
        {
            var wb = o as WaterBowl; var bunk = o as Bunk;
            if (wb != null)
            {
                if (wb.Water <= 0) return true;
                wb.Water--; if (wb.Water == 0) wb.EmptyAt = now;
                wb.Drink();
                if (!p.Play("drink")) p.Eat();
                Fed(p, 0, 0.5); thirst[p] = 0; Cheer(p, 0.03);
                if (t.Playful > 0.7 && prnd.Next(100) < 30) Later(900, () => { if (!wb.IsDisposed && p.Alive) { wb.Splash(); EmoteBubble.Show(p, "note"); Social.Log("chlapie w misce z woda: " + t.Name); } });
                else EmoteBubble.Show(p, "heart");
                Social.Log("pije z miski: " + t.Name + " (zostalo wody: " + wb.Water + ")");
                return true;
            }
            if (bunk != null)
            {
                if (t.Tired > 0.4 && bunk.Take(p, t.Baby)) { EmoteBubble.Show(p, "zzz"); return true; }
                if (!p.Play("look")) p.Bop();
                return true;
            }
            return false;
        }
    }
}
