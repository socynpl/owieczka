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

    // ------------------------------------------------- lozko (N26): 1, 2 albo 3 pietra; na wyzsze po drabince
    // Lozko samo rysuje spiacych (pozy z paczki) pod kocykami i wspinajacego sie zwierzaka; sam zwierzak jest wtedy schowany (Veil).
    // Lozka 1- i 3-pietrowe skladaja sie tymczasowo z grafiki N26 (przycietej albo z doklejonym pietrem), dopoki nie bedzie paczki N33.
    class Bunk : Prop
    {
        const float FW = 170, FH2 = 195, OY2 = 35, Pietro = 70;     // pole: lozko 120 x 160 + miejsce na wspinaczke; pietra co 70 px
        const float Cut1 = 105, Cut3 = 37;                           // lozko 1: tylko dol od y 105; lozko 3: doklejona gora z y < 107 nad y 37
        static readonly float[] creakDx = { -1.85f, 1.35f, 0 };
        public readonly int Levels;
        readonly IPet[] sleepers;
        public IPet Climber, Descender;
        int climbAt, climbTo, creak, descAt, descFrom;
        // N33: osobne grafiki lozka 1- i 3-pietrowego (pole 120 x 90 / 120 x 230, nad nim 30 px na glowy i wspinaczke)
        const float OYn = 30;
        static readonly float[] creakDxN = { -0.93f, 0.78f, 0 };
        static bool N33Of(int levels) { return levels != 2 && Lozkowe.Has(KindOf(levels) + "-tyl"); }
        readonly bool n33;
        static float FHOf(int levels) { return N33Of(levels) ? OYn + (levels == 1 ? 90 : 230) : FH2 + (levels == 3 ? Pietro : 0); }
        float OY { get { return n33 ? OYn : OY2 + (Levels == 3 ? Pietro : 0); } }
        float Mattress(int i) { return Levels == 1 ? 72 : 212 - 70 * i; }
        static readonly string[] PoziomN = { "dol", "srodek", "gora" };
        public static string KindOf(int levels) { return levels == 1 ? "lozko1" : levels == 3 ? "lozko3" : "lozko"; }
        public Bunk(int cx, int k, int levels = 2) : base(KindOf(levels), cx, (int)Math.Ceiling(FW * Blanket.PetScale / k), (int)Math.Ceiling(FHOf(levels) * Blanket.PetScale / k), k)
        {
            Levels = Math.Max(1, Math.Min(3, levels)); sleepers = new IPet[Levels]; n33 = N33Of(Levels);
        }
        public override int State { get { return 0; } set { } }
        public new IPet Top { get { return Levels > 1 ? sleepers[Levels - 1] : null; } }
        public new IPet Bottom { get { return sleepers[0]; } }
        public bool AnySleeper { get { return sleepers.Any(s => s != null); } }
        protected override bool Animated { get { return AnySleeper || Climber != null || Descender != null || creak > 0; } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 100; } }
        new float F { get { return LW / FW; } }
        int ScreenX(float fieldX) { return CX - PixW / 2 + (int)(fieldX * F * k); }
        public int BedCX { get { return ScreenX(53); } }
        public int LadderX { get { return ScreenX(n33 ? 108 : 110); } }
        public bool Holds(IPet p) { return p != null && (sleepers.Contains(p) || p == Climber || p == Descender); }
        int ClimbSteps(int level) { return n33 ? (level >= 2 ? 32 : 16) : level <= 1 ? 19 : 19 + 17 * (level - 1); }
        static int DescSteps(int from) { return from >= 2 ? 24 : 12; }

        // maluch spi tylko na dole (na drabinke sie nie wspina)
        public bool FreeFor(IPet p, bool baby = false)
        {
            if (Holds(p) || Lozkowe.Species(p) == null || !(p is XmlPet) || World.Pets().Count == 0) return false;
            if (baby) return sleepers[0] == null;
            if (sleepers[0] == null) return true;
            return Climber == null && Descender == null && sleepers.Skip(1).Any(s => s == null);
        }

        // zwierzak przy lozku idzie spac: na najnizsze wolne pietro (wyzej po drabince)
        public bool Take(IPet p, bool baby = false)
        {
            var xp = p as XmlPet;
            if (IsDisposed || xp == null || !FreeFor(p, baby)) return false;      // sprzatniete lozko nie moze schowac zwierzaka na zawsze
            if (sleepers[0] == null)
            {
                sleepers[0] = p; xp.SnapTo(BedCX); p.Doze(); xp.Veil = true; xp.Repaint();
                Social.Log("spi w lozku na dole: " + p);
            }
            else
            {
                climbTo = Array.IndexOf(sleepers, null, 1);
                Climber = p; climbAt = Environment.TickCount; xp.SnapTo(LadderX); xp.Veil = true; xp.Repaint(); xp.Hold(ClimbSteps(climbTo) * 110 + 1000);
                Social.Log("wspina sie po drabince: " + p + (Levels == 3 ? " (pietro " + (climbTo + 1) + ")" : ""));
            }
            Redraw();
            return true;
        }

        void Release(IPet p)
        {
            var xp = p as XmlPet;
            bool up = p == Climber || Array.IndexOf(sleepers, p) > 0;
            for (int i = 0; i < sleepers.Length; i++) if (sleepers[i] == p) sleepers[i] = null;
            if (p == Climber) Climber = null;
            bool desc = p == Descender;
            if (desc) { Descender = null; up = false; }
            if (xp != null && xp.Alive)
            {
                if (!p.Dragged) xp.SnapTo(up || desc ? LadderX : BedCX);
                xp.Veil = false; xp.Repaint();
                if (up && !p.Sleeping && !p.Dragged) { if (!p.Play("land")) p.Bop(); }
            }
            if (!desc) Social.Log((up ? "zszedl z gornego lozka: " : "wstal z lozka: ") + p);
            if (!IsDisposed) Redraw();          // bez tego zostaje stary obraz ze spiacym, choc zwierzak juz wyszedl
        }

        protected override void Step()
        {
            if (creak > 0) creak--;
            if (Climber != null)
            {
                var c = Climber;
                if (!c.Alive || c.Dragged) Release(c);
                else if ((Environment.TickCount - climbAt) / 110 >= ClimbSteps(climbTo))
                {
                    Climber = null; sleepers[climbTo] = c; creak = 3; c.Doze();
                    Social.Log((climbTo == Levels - 1 ? "spi w lozku na gorze: " : "spi w lozku na srodku: ") + c);
                }
            }
            if (Descender != null)
            {
                var d = Descender;
                if (!d.Alive || d.Dragged || (Environment.TickCount - descAt) / 110 >= DescSteps(descFrom)) { Release(d); if (!d.Dragged && d.Alive) Social.Log("zszedl po drabince: " + d); }
            }
            for (int i = 0; i < sleepers.Length; i++)
            {
                var q = sleepers[i];
                if (q == null || q.Alive && !q.Dragged && q.Sleeping) continue;
                // N33: z gory i ze srodka schodzi tylem po drabince (gdy nikt inny akurat po niej nie idzie)
                var xq = q as XmlPet;
                // drabinka zajeta: obudzony czeka na swoim pietrze, az sie zwolni
                if (n33 && i > 0 && q.Alive && !q.Dragged && (Descender != null || Climber != null) && xq != null) { xq.Hold(400); continue; }
                if (n33 && i > 0 && q.Alive && !q.Dragged && Descender == null && Climber == null && xq != null && Lozkowe.Has("zejscie-" + Lozkowe.Species(q) + "-01"))
                {
                    sleepers[i] = null; Descender = q; descFrom = i; descAt = Environment.TickCount;
                    xq.SnapTo(LadderX); xq.Hold(DescSteps(i) * 110 + 600);
                    Social.Log("schodzi po drabince: " + q);
                    Redraw();
                }
                else Release(q);
            }
            foreach (var q in sleepers.Concat(new[] { Descender })) { var xq = q as XmlPet; if (xq != null && !xq.Veil) { xq.Veil = true; xq.Repaint(); } }
        }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var q in sleepers.Concat(new[] { Climber, Descender }).ToArray()) if (q != null) Release(q);
            base.OnFormClosed(e);
        }

        // warstwa lozka: cala (2 pietra), przycieta do dolu (1) albo z doklejonym gornym pietrem (3)
        void Layer(Graphics g, string n, float oy, float f)
        {
            if (Levels == 2) { Lozkowe.Draw(g, n, 0, oy, f); return; }
            var st = g.Save();
            if (Levels == 1) { g.SetClip(new RectangleF(0, oy + Cut1 * f, FW * f, 200 * f)); Lozkowe.Draw(g, n, 0, oy, f); g.Restore(st); return; }
            g.SetClip(new RectangleF(0, oy + Cut3 * f, FW * f, 200 * f)); Lozkowe.Draw(g, n, 0, oy, f); g.Restore(st);
            st = g.Save();
            float top = oy - Pietro * f;
            float upTo = n == "lozko-drabinka" ? 63 + Pietro : Cut3 + Pietro;          // drabinka siega az do srodkowego pietra
            g.SetClip(new RectangleF(0, top - 50 * f, FW * f, (upTo + 50) * f)); Lozkowe.Draw(g, n, 0, top, f); g.Restore(st);
        }

        void RenderN33(Graphics g)
        {
            float f = F, oy = OY * f, H = Levels == 1 ? 90 : 230;
            string b = KindOf(Levels);
            if (creak > 0)
            {
                float dx = creakDxN[3 - creak];
                using (var mx = new Matrix(1, 0, -dx / H, 1, dx * f + dx * oy / H, 0)) g.MultiplyTransform(mx);
            }
            Lozkowe.Draw(g, b + "-tyl", 0, oy, f);
            for (int i = 0; i < Levels; i++)
            {
                var s = sleepers[i]; if (s == null) continue;
                Lozkowe.DrawPet(g, "poza-srodek-" + Lozkowe.Species(s), s, 9 * f, oy + (Mattress(i) - 101) * f, f);
            }
            string br = new[] { "-przykryty", "-poruszony-01", "-poruszony-02", "-poruszony-01" }[(frame / 4) % 4];
            for (int i = 0; i < Levels; i++) Lozkowe.Draw(g, b + "-kocyk-" + (Levels == 1 ? "dol" : PoziomN[i]) + (sleepers[i] != null ? br : "-odkryty"), 0, oy, f);
            Lozkowe.Draw(g, b + "-przod", 0, oy, f);
            if (Climber != null)
            {
                int n = (Environment.TickCount - climbAt) / 110;
                string sp = Lozkowe.Species(Climber);
                string fr = "wspin3-" + sp + "-" + ((n % 8) + 1).ToString("00");
                if (!Lozkowe.Has(fr)) fr = "wspin-" + sp + "-" + ((n % 8) + 1).ToString("00");
                Lozkowe.DrawPet(g, fr, Climber, 77.5f * f, oy + (134.5f - 4.25f * Math.Min(n, ClimbSteps(climbTo))) * f, f);
            }
            if (Levels > 1) Lozkowe.Draw(g, b + "-drabinka", 0, oy, f);
            if (Descender != null)
            {
                int n = (Environment.TickCount - descAt) / 110;
                float y0 = -18.5f + (2 - descFrom) * 70;
                Lozkowe.DrawPet(g, "zejscie-" + Lozkowe.Species(Descender) + "-" + ((n % 6) + 1).ToString("00"), Descender, 64 * f, oy + (y0 + 34f / 6 * Math.Min(n, DescSteps(descFrom))) * f, f);
            }
        }

        protected override void Render(Graphics g)
        {
            if (n33) { RenderN33(g); return; }
            float f = F, oy = OY * f;
            if (!Lozkowe.Has("lozko-tyl"))
            {
                using (var b = new SolidBrush(Color.FromArgb(200, 150, 90)))
                {
                    float top = oy - (Levels == 3 ? Pietro * f : 0) + (Levels == 1 ? 80 * f : 0);
                    g.FillRectangle(b, 4 * f, top, 8 * f, oy + 160 * f - top); g.FillRectangle(b, 100 * f, top, 8 * f, oy + 160 * f - top);
                    for (int i = 0; i < Levels; i++) g.FillRectangle(b, 4 * f, oy + (142 - 70 * i) * f, 104 * f, 8 * f);
                }
                return;
            }
            if (creak > 0)
            {
                float dx = creakDx[3 - creak];
                using (var mx = new Matrix(1, 0, -dx / 160f, 1, dx * f + dx * oy / 160f, 0)) g.MultiplyTransform(mx);
            }
            float up = oy - Pietro * f;
            Layer(g, "lozko-tyl", oy, f);
            // pozy: pietro 0 = dol, 1 = "gora" z N26, 2 = ta sama poza o pietro wyzej
            for (int i = 0; i < Levels; i++)
            {
                var s = sleepers[i]; if (s == null) continue;
                Lozkowe.DrawPet(g, (i == 0 ? "poza-dol-" : "poza-gora-") + Lozkowe.Species(s), s, 0, i == 2 ? up : oy, f);
            }
            string br = "-poruszony-0" + (1 + (frame / 4) % 2);
            if (Levels >= 2) Lozkowe.Draw(g, "lozko-kocyk-gora" + (sleepers[1] != null ? br : "-odkryty"), 0, oy, f);
            if (Levels == 3) Lozkowe.Draw(g, "lozko-kocyk-gora" + (sleepers[2] != null ? br : "-odkryty"), 0, up, f);
            Lozkowe.Draw(g, "lozko-kocyk-dol" + (sleepers[0] != null ? br : "-odkryty"), 0, oy, f);
            Layer(g, "lozko-przod", oy, f);
            if (Climber != null)
            {
                int n = (Environment.TickCount - climbAt) / 110;
                float y = 58f - 4.25f * Math.Min(n, ClimbSteps(climbTo));           // start z lapami na podlodze (pole konczy sie na podlodze)
                Lozkowe.DrawPet(g, "wspin-" + Lozkowe.Species(Climber) + "-" + ((n % 8) + 1).ToString("00"), Climber, 77.5f * f, oy + y * f, f);
            }
            if (Levels > 1) Layer(g, "lozko-drabinka", oy, f);
        }
    }

    partial class Life
    {
        readonly Dictionary<IPet, double> thirst = new Dictionary<IPet, double>();
        int domoweAt;

        // lozka: kazdy rodzaj (1, 2, 3 pietra) moze stac naraz; zwierzak wybiera najblizsze wolne na swoim pietrze ekranu
        bool InBunk(IPet p) { return Prop.All.OfType<Bunk>().Any(b => !b.IsDisposed && b.Holds(p)); }
        Bunk BunkFor(IPet p, bool baby)
        {
            return Prop.All.OfType<Bunk>().Where(b => !b.IsDisposed && b.FreeFor(p, baby) && SameFloor(p, b)).OrderBy(b => Math.Abs(b.BedCX - p.CX)).FirstOrDefault();
        }

        // test (--lozka-test): lozko 1- i 3-pietrowe, zmeczone zwierzaki, zdjecia lozek
        public void TestLozka(List<IPet> all)
        {
            foreach (var b in Prop.All.OfType<Bunk>().ToList()) b.Close();
            var wa = Screen.PrimaryScreen.WorkingArea;
            var b3 = PlaceProp("lozko3", wa.Left + wa.Width / 3) as Bunk;
            var b1 = PlaceProp("lozko1", wa.Left + wa.Width * 2 / 3) as Bunk;
            Social.Log("LOZKA-TEST postawiono: " + (b3 != null) + " " + (b1 != null));
            string dir = System.IO.Path.GetDirectoryName(SavePath);
            using (var s1 = b1.Snapshot()) s1.Save(System.IO.Path.Combine(dir, "lozko1-puste.png"));
            using (var s3 = b3.Snapshot()) s3.Save(System.IO.Path.Combine(dir, "lozko3-puste.png"));
            int n = 0;
            foreach (var p in all.Where(q => q.Alive && !Of(q).Baby && Lozkowe.Species(q) != null).Take(4))
            {
                var t = Of(p); t.Tired = 1;
                var bb = n < 3 ? b3 : b1; var pp = p; int d = n * 9000;
                Later(1000 + d, () => { if (pp.Alive && !bb.IsDisposed) { (pp as XmlPet).SnapTo(bb.BedCX); pp.Doze(); Social.Log("LOZKA-TEST kladzie: " + Of(pp).Name + " -> " + bb.Kind + ": " + bb.Take(pp, false)); } });
                n++;
            }
            Later(9000 * 4 + 4000 + 1500, () => { if (!b3.IsDisposed) using (var s3 = b3.Snapshot()) s3.Save(System.IO.Path.Combine(dir, "lozko3-zejscie.png")); Social.Log("LOZKA-TEST zejscie: " + (b3.Descender != null)); });
            for (int i = 1; i <= 4; i++)
            {
                int ii = i;
                Later(9000 * ii + 4000, () =>
                {
                    if (b3.IsDisposed) return;
                    using (var s3 = b3.Snapshot()) s3.Save(System.IO.Path.Combine(dir, "lozko3-" + ii + ".png"));
                    using (var s1 = b1.Snapshot()) s1.Save(System.IO.Path.Combine(dir, "lozko1-" + ii + ".png"));
                    if (ii == 4) foreach (var q in all.Where(q => b3.Holds(q)).ToList()) { var xw = q as XmlPet; if (xw != null) xw.WakeUp(); }
                    Social.Log("LOZKA-TEST zdjecie " + ii + ": lozko3 spi " + Prop.All.OfType<Bunk>().Where(x => x.Levels == 3).Sum(x => all.Count(q => x.Holds(q))) + ", lozko1 " + all.Count(q => b1.Holds(q)));
                });
            }
        }

        public void Thirsty(IPet p, double d) { double v; thirst.TryGetValue(p, out v); thirst[p] = Math.Max(0, Math.Min(1, v + d)); }

        // pragnienie (rosnie z czasem i po jedzeniu; bez miski z woda nikt nie marudzi), lozko dla zmeczonych
        void DomoweTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!worldTimers.Due("domoweAt",now,1000)) return;
            double dt = domoweAt == 0 ? 1 : Math.Min(5,unchecked((uint)(now-domoweAt)) / 1000.0);
            domoweAt = now;
            var wb = Find<WaterBowl>();
            int wait = NeedsFast ? 8000 : 60000;
            if (wb != null && wb.Water == 0 && SelfCare[NHunger] && now - wb.EmptyAt > wait) { wb.Water = WaterBowl.Full; wb.Redraw(); Social.Log("miska z woda napelnila sie sama"); }
            foreach (var p in all)
            {
                if (InBunk(p)) continue;
                double th; thirst.TryGetValue(p, out th);
                th = Math.Min(1, th + dt / (NeedsFast ? 25.0 : 7 * 60.0) * (p.Sleeping ? 0.3 : 1));
                thirst[p] = th;
                var t = Of(p);
                if (!p.Free || busy(p) || errands.ContainsKey(p)) continue;
                if (wb != null && th > 0.7 && !p.Sleeping && wb.Water > 0 && SameFloor(p, wb) && Cd(p, "idzie-pic", now, 20000)) { GoTo(p, wb, now); continue; }
                var bunk = BunkFor(p, t.Baby);
                if (bunk == null) continue;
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
