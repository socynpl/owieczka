// Meble z paczek N29 (krzeslo, stol z dwoma krzeslami, kanapa) i pozy zwierzakow N30 (grafika/meble.png, tools/paczki_n29.py).
// Jak lozko pietrowe i balia: zwierzak na meblu jest schowany (Veil), a mebel rysuje go w pozie miedzy swoimi warstwami.
// Zachowania: drzemka i siedzenie na kanapie (para sie przytula), maluch skacze po kanapie, siedzenie na krzesle,
// wspolny posilek przy stole (jedzenie, potem rozmowa, okruszki), zabawa w chowanego pod stolem.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    static class Meblowe
    {
        static Bitmap bm; static readonly Dictionary<string, float[]> c = new Dictionary<string, float[]>(); static bool tried;
        static void Load()
        {
            if (tried) return; tried = true;
            try
            {
                bm = Nakladki.Res("meble.png");
                using (var rs = typeof(Meblowe).Assembly.GetManifestResourceStream("meble.txt"))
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

        // (fx, fy) = lewy gorny rog pola 1x w jednostkach rysowania, f = jednostki na piksel pola; flipW > 0: odbicie w poziomie w polu tej szerokosci
        public static bool Draw(Graphics g, string n, float fx, float fy, float f, float flipW = 0)
        {
            if (!Has(n)) return false;
            var v = c[n];
            var st = g.Save();
            if (flipW > 0) { g.TranslateTransform(2 * fx + flipW * f, 0); g.ScaleTransform(-1, 1); }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(bm, new RectangleF(fx + v[4] * f, fy + v[5] * f, v[2] / 2f * f, v[3] / 2f * f), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
            g.Restore(st);
            return true;
        }

        // poza zwierzaka (pole 88 x 101) w kolorze jego szalika; maluch mniejszy (oprocz poz, ktore juz sa w skali malucha)
        public static bool DrawPet(Graphics g, string n, IPet p, float fx, float fy, float f, bool flip, bool babyArt = false)
        {
            if (!Has(n)) return false;
            var xp = p as XmlPet; int sc = xp != null && xp.Def.HasScarf ? xp.Def.Scarf : 0;
            var v = c[n]; Bitmap im; string key = n + "|" + sc;
            if (!scarfCache.TryGetValue(key, out im))
            {
                im = new Bitmap((int)v[2], (int)v[3], System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var gg = Graphics.FromImage(im)) gg.DrawImage(bm, new Rectangle(0, 0, im.Width, im.Height), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
                if (sc > 0) PetDef.RecolorScarf(im, sc);
                scarfCache[key] = im;
            }
            float s = !babyArt && xp != null && (xp.SizeMul < 1 || xp.Mode == "baby") ? 0.62f : 1f;
            var st = g.Save();
            if (flip) { g.TranslateTransform(2 * fx + 88 * f, 0); g.ScaleTransform(-1, 1); }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float w = v[2] / 2f * f, h = v[3] / 2f * f;
            g.DrawImage(im, new RectangleF(fx + v[4] * f + w * (1 - s) / 2, fy + v[5] * f + h * (1 - s), w * s, h * s));
            g.Restore(st);
            return true;
        }
    }

    // ------------------------------------------------- wspolna podstawa: miejsca, na ktorych siedza schowane zwierzaki
    abstract class Mebel : Prop
    {
        protected class Miejsce { public IPet P; public string Act; public int Start, Until; public int Seat; }
        protected readonly List<Miejsce> Siedzacy = new List<Miejsce>();
        protected readonly float FW, FH, OX, OY;         // pole rysowania (piksele 1x paczki) i polozenie mebla w nim
        int lastCX = int.MinValue;
        protected static int Now { get { return Environment.TickCount; } }

        protected Mebel(string kind, int cx, int k, float fw, float fh, float ox, float oy)
            : base(kind, cx, (int)Math.Ceiling(fw * Blanket.PetScale / k), (int)Math.Ceiling(fh * Blanket.PetScale / k), k)
        { FW = fw; FH = fh; OX = ox; OY = oy; }

        public override int State { get { return 0; } set { } }
        protected override bool Smooth { get { return true; } }
        protected override int Interval { get { return 70; } }
        protected override bool Animated { get { return Siedzacy.Count > 0 || Busy; } }
        protected virtual bool Busy { get { return false; } }
        protected new float F { get { return LW / FW; } }
        public int ScreenX(float meblaX) { return CX - PixW / 2 + (int)((meblaX + OX) * F * k); }
        public bool Holds(IPet p) { return Siedzacy.Any(m => m.P == p); }
        public string Zajete { get { return string.Join(",", Siedzacy.Select(m => m.Act).ToArray()); } }
        public int Count(string act) { return Siedzacy.Count(m => m.Act == act); }
        protected Miejsce Of(IPet p) { return Siedzacy.FirstOrDefault(m => m.P == p); }
        protected static string Fr(int ms, int every, int n) { return ((ms / every) % n + 1).ToString("00"); }

        // zwierzak siada w pozie act na miejscu seat (x w polu mebla) na ms milisekund (drzemka: do obudzenia)
        protected bool Take(IPet p, string act, int seat, float seatX, int ms)
        {
            var xp = p as XmlPet;
            if (IsDisposed || xp == null || Holds(p) || Lozkowe.Species(p) == null || !Meblowe.Has("mebel-rudka-chair_sit-01")) return false;
            Siedzacy.Add(new Miejsce { P = p, Act = act, Start = Now, Until = Now + ms, Seat = seat });
            xp.SnapTo(ScreenX(seatX)); xp.Veil = true; xp.Hold(act == "sofa_nap" ? 0 : ms); xp.Repaint();
            OnSit(seat);
            Redraw();
            return true;
        }
        protected virtual void OnSit(int seat) { }

        protected void Release(Miejsce m)
        {
            Siedzacy.Remove(m);
            var xp = m.P as XmlPet;
            if (xp != null && xp.Alive)
            {
                xp.Veil = false; xp.Hold(0); xp.Repaint();
                if (!m.P.Dragged && !m.P.Sleeping) { if (!m.P.Play("land")) m.P.Bop(); }
            }
            OnLeave(m);
            if (!IsDisposed) Redraw();
        }
        protected virtual void OnLeave(Miejsce m) { }

        protected override void Step()
        {
            int now = Now;
            bool moved = lastCX != int.MinValue && lastCX != CX;
            lastCX = CX;
            foreach (var m in Siedzacy.ToList())
            {
                bool nap = m.Act == "sofa_nap";
                if (moved || !m.P.Alive || m.P.Dragged || (nap ? !m.P.Sleeping && now - m.Start > 3000 : now - m.Until >= 0)) { Release(m); continue; }
                var xp = m.P as XmlPet;
                if (xp != null && !xp.Veil) { xp.Veil = true; xp.Repaint(); }
            }
            Tick(now);
        }
        protected virtual void Tick(int now) { }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            foreach (var m in Siedzacy.ToList()) Release(m);
            base.OnFormClosed(e);
        }
    }

    // ------------------------------------------------- krzeslo przodem (pole krzesla 50 x 80)
    class Krzeslo : Mebel
    {
        int wobbleAt = int.MinValue / 2;
        public Krzeslo(int cx, int k) : base("krzeslo", cx, k, 88, 120, 19, 40) { }
        public bool Wolne { get { return Siedzacy.Count == 0; } }
        public bool Usiadz(IPet p, int ms) { return Wolne && Take(p, "chair_sit", 0, 25, ms); }
        protected override void OnSit(int seat) { wobbleAt = Now; }
        protected override bool Busy { get { return Now - wobbleAt < 330; } }
        protected override void Used() { wobbleAt = Now; }
        protected override void Render(Graphics g)
        {
            float f = F, ox = OX * f, oy = OY * f; int now = Now;
            if (!Meblowe.Has("krzeslo-przodem-tyl")) { using (var b = new SolidBrush(Color.FromArgb(200, 150, 90))) g.FillRectangle(b, ox + 8 * f, oy + 50 * f, 34 * f, 6 * f); return; }
            bool wob = now - wobbleAt < 320; string wf = ((now - wobbleAt) / 80 + 1).ToString("00");
            if (!(wob && Meblowe.Draw(g, "krzeslo-przodem-chwiej-tyl-" + wf, ox, oy, f))) Meblowe.Draw(g, "krzeslo-przodem-tyl", ox, oy, f);
            foreach (var m in Siedzacy)
                Meblowe.DrawPet(g, "mebel-" + Lozkowe.Species(m.P) + "-chair_sit-" + Fr(now - m.Start, 300, 4), m.P, ox + (25 - 44) * f, oy + (54 - 91) * f, f, false);
            if (!(wob && Meblowe.Draw(g, "krzeslo-przodem-chwiej-przod-" + wf, ox, oy, f))) Meblowe.Draw(g, "krzeslo-przodem-przod", ox, oy, f);
        }
    }

    // ------------------------------------------------- stol z dwoma krzeslami bokiem (pole zestawu 210 x 120, stol 140 x 80 od x=35)
    class Stol : Mebel
    {
        static readonly float[] Places = { 3, 137 };
        int mealUntil = int.MinValue / 2, crumbsUntil = int.MinValue / 2, crumbs, peekAt = int.MinValue / 2;
        public Stol(int cx, int k) : base("stol", cx, k, 210, 120, 35, 40) { }
        public const int EatMs = 9000;
        public static bool TestWieczor;           // test: swieczka zamiast kubka
        public int PlaceX(int i) { return ScreenX(Places[i]); }
        public int FreePlace() { for (int i = 0; i < 2; i++) if (!Siedzacy.Any(m => m.Seat == i)) return i; return -1; }
        public bool Hiding { get { return Siedzacy.Any(m => m.Act == "table_hide"); } }
        public bool Meal { get { return Siedzacy.Any(m => m.Act.StartsWith("table_e") || m.Act == "table_chat"); } }
        public bool Posilek(IPet p, int ms)
        {
            if (Hiding) return false;
            int i = FreePlace(); if (i < 0) return false;
            mealUntil = Now + ms;
            return Take(p, "table_eat", i, Places[i], ms);
        }
        public bool Schowaj(IPet p, int ms) { return Siedzacy.Count == 0 && Take(p, "table_hide", 9, 70, ms); }
        public void Zaglada() { peekAt = Now; }
        protected override bool Busy { get { return Now - crumbsUntil < 0 || Now - peekAt < 720; } }
        protected override void Tick(int now)
        {
            foreach (var m in Siedzacy) if (m.Act == "table_eat" && now - m.Start > EatMs) m.Act = "table_chat";
            if (crumbs > 0 && now - crumbsUntil >= 0) { crumbs--; crumbsUntil = now + 60000; Redraw(); }
        }
        protected override void OnLeave(Miejsce m) { if (m.Act != "table_hide") { crumbs = Math.Min(3, crumbs + 1); crumbsUntil = Now + 60000; } }
        protected override void Render(Graphics g)
        {
            float f = F, ox = OX * f, oy = OY * f; int now = Now;
            if (!Meblowe.Has("stol-przod")) { using (var b = new SolidBrush(Color.FromArgb(200, 150, 90))) g.FillRectangle(b, ox + 2 * f, oy + 34 * f, 136 * f, 8 * f); return; }
            for (int i = 0; i < 2; i++)
                {
                    float cx0 = ox + (Places[i] - (i == 0 ? 28 : 22)) * f; float flipW = i == 1 ? 50 : 0;
                    Meblowe.Draw(g, "krzeslo-bokiem-tyl", cx0, oy, f, flipW);
                    var m = Siedzacy.FirstOrDefault(q => q.Seat == i);
                    if (m != null)
                    {
                        string n = m.Act == "table_eat" ? Fr(now - m.Start, 160, 6) : Fr(now - m.Start, 250, 4);
                        Meblowe.DrawPet(g, "mebel-" + Lozkowe.Species(m.P) + "-" + m.Act + "-" + n, m.P, ox + (Places[i] - 44) * f, oy + (34 - 71) * f, f, i == 1);
                    }
                    Meblowe.Draw(g, "krzeslo-bokiem-przod", cx0, oy, f, flipW);
                }
            Meblowe.Draw(g, "stol-tyl", ox, oy, f);
            foreach (var m in Siedzacy.Where(q => q.Act == "table_hide"))
            {
                bool peek = now - peekAt < 720;
                string n = peek ? ((now - peekAt) / 120 + 1).ToString("00") : Fr(now - m.Start, 200, 6);
                Meblowe.DrawPet(g, "mebel-" + Lozkowe.Species(m.P) + "-" + (peek ? "table_peek" : "table_hide") + "-" + n, m.P, ox + (70 - 44) * f, oy + (80 - 101) * f, f, false);
            }
            Meblowe.Draw(g, "stol-przod", ox, oy, f);
            bool meal = Meal;
            if (meal) Meblowe.Draw(g, "stol-obrus", ox, oy, f);
            if (crumbs > 0) Meblowe.Draw(g, "stol-okruszki-" + crumbs, ox, oy, f);
            if (meal)
            {
                for (int i = 0; i < 2; i++)
                {
                    var m = Siedzacy.FirstOrDefault(q => q.Seat == i); if (m == null) continue;
                    float bx = (Places[i] + (i == 0 ? 21 : -21)) - 70;
                    Meblowe.Draw(g, m.Act == "table_eat" ? "stol-miseczka-pelna" : "stol-miseczka-pusta", ox + bx * f, oy, f);
                }
                int h = DateTime.Now.Hour;
                if (TestWieczor || h >= 17 || h < 6) Meblowe.Draw(g, "stol-swieczka-" + Fr(now, 120, 4), ox, oy, f);
                else Meblowe.Draw(g, "stol-kubek-" + Fr(now, 150, 6), ox, oy, f);
            }
        }
    }

    // ------------------------------------------------- kanapa na 3 miejsca (pole kanapy 150 x 80)
    class Kanapa : Mebel
    {
        static readonly float[] Seats = { 37, 75, 113 };
        int jumpAt = int.MinValue / 2, jumpSeat, dustAt = int.MinValue / 2, napUntil = int.MinValue / 2;
        public Kanapa(int cx, int k) : base("kanapa", cx, k, 164, 120, 7, 40) { }
        public int FreeSeat(int nearX)
        {
            int best = -1, bd = int.MaxValue;
            for (int i = 0; i < 3; i++)
            {
                if (Siedzacy.Any(m => m.Seat == i) || (i == 1 && Siedzacy.Any(m => m.Act.StartsWith("sofa_cuddle")))) continue;
                int d = Math.Abs(ScreenX(Seats[i]) - nearX); if (d < bd) { bd = d; best = i; }
            }
            return best;
        }
        public bool HasFree { get { return FreeSeat(CX) >= 0; } }
        public int SeatX(int i) { return ScreenX(Seats[i]); }
        public bool Siadz(IPet p, string act, int ms)
        {
            int i = FreeSeat(p.CX); if (i < 0) return false;
            return Take(p, act, i, Seats[i], ms);
        }
        public IPet Samotny { get { var m = Siedzacy.Where(q => q.Act == "sofa_sit").ToList(); return m.Count == 1 ? m[0].P : null; } }
        // dwa zwierzaki obok siebie: przytulanie (lewy i prawy srodek kanapy)
        public bool Przytul(IPet a, IPet b, int ms)
        {
            var ma = Of(a); if (ma == null || Of(b) != null) return false;
            if (Siedzacy.Any(m => m != ma && (m.Seat == 1 || m.Act.StartsWith("sofa_cuddle")))) return false;
            if (!Take(b, "sofa_sit", 1, 75, ms)) return false;
            var mb = Of(b);
            bool aLeft = a.CX <= b.CX;
            int now = Now;
            ma.Act = aLeft ? "sofa_cuddle_left" : "sofa_cuddle_right"; mb.Act = aLeft ? "sofa_cuddle_right" : "sofa_cuddle_left";
            ma.Start = mb.Start = now; ma.Until = mb.Until = now + ms;
            ma.Seat = aLeft ? 3 : 4; mb.Seat = aLeft ? 4 : 3;
            var xa = a as XmlPet; if (xa != null) { xa.SnapTo(ScreenX(aLeft ? 58 : 92)); xa.Hold(ms); }
            var xb = b as XmlPet; if (xb != null) { xb.SnapTo(ScreenX(aLeft ? 92 : 58)); xb.Hold(ms); }
            Redraw();
            return true;
        }
        protected override void OnSit(int seat) { jumpAt = Now; jumpSeat = Math.Min(2, seat); }
        protected override void OnLeave(Miejsce m) { if (m.Act == "sofa_nap") napUntil = Now + 5 * 60000; }
        protected override bool Busy { get { return Now - jumpAt < 560 || Now - dustAt < 620; } }
        protected override void Used() { jumpAt = Now; jumpSeat = 1; }
        protected override void Tick(int now)
        {
            foreach (var m in Siedzacy) if (m.Act == "sofa_bounce" && (now - m.Start) % 540 < 70) dustAt = now;
        }
        protected override void Render(Graphics g)
        {
            float f = F, ox = OX * f, oy = OY * f; int now = Now;
            if (!Meblowe.Has("kanapa-oparcie")) { using (var b = new SolidBrush(Color.FromArgb(70, 170, 170))) g.FillRectangle(b, ox, oy + 34 * f, 150 * f, 40 * f); return; }
            Meblowe.Draw(g, "kanapa-oparcie", ox, oy, f);
            bool hop = now - jumpAt < 540;
            if (!(hop && Meblowe.Draw(g, "kanapa-poduszka-podskok-" + ((now - jumpAt) / 90 + 1).ToString("00"), ox, oy, f)))
                Meblowe.Draw(g, Siedzacy.Any(m => m.Act == "sofa_nap") || now - napUntil < 0 ? "kanapa-poduszki-rozgniecione" : "kanapa-poduszki-rowno", ox, oy, f);
            foreach (var m in Siedzacy)
            {
                string sp = Lozkowe.Species(m.P);
                float x = m.Seat == 3 ? 58 : m.Seat == 4 ? 92 : Seats[m.Seat];
                int e = now - m.Start;
                string n = m.Act == "sofa_nap" ? Fr(e, 400, 4) : m.Act == "sofa_bounce" ? Fr(e, 90, 6) : m.Act.StartsWith("sofa_cuddle") ? Fr(now, 350, 4) : Fr(e, 300, 4);
                Meblowe.DrawPet(g, "mebel-" + sp + "-" + m.Act + "-" + n, m.P, ox + (x - 44) * f, oy + (54 - 91) * f, f, false, m.Act == "sofa_bounce");
            }
            if (!(now - jumpAt < 320 && Meblowe.Draw(g, "kanapa-ugiecie-" + (jumpSeat + 1) + "-" + ((now - jumpAt) / 80 + 1).ToString("00"), ox, oy, f)))
                Meblowe.Draw(g, "kanapa-przod", ox, oy, f);
            if (now - dustAt < 600) Meblowe.Draw(g, "kanapa-pylek-" + ((now - dustAt) / 100 + 1).ToString("00"), ox, oy, f);
        }
    }

    // ------------------------------------------------- test (--meble-test): kazda animacja mebli po kolei, zrzuty obok profilu
    partial class Life
    {
        public void TestMeble()
        {
            Action<string> L = s => Social.Log("meble-test: " + s);
            string dir = System.IO.Path.GetDirectoryName(SavePath);
            // 1. czy w atlasach sa wszystkie klatki dla kazdego zwierzaka
            var poses = new[] { new object[] { "chair_sit", 4 }, new object[] { "chair_sit_side", 4 }, new object[] { "table_eat", 6 }, new object[] { "table_chat", 4 },
                new object[] { "sofa_sit", 4 }, new object[] { "sofa_nap", 4 }, new object[] { "sofa_cuddle_left", 4 }, new object[] { "sofa_cuddle_right", 4 },
                new object[] { "sofa_bounce", 6 }, new object[] { "table_hide", 6 }, new object[] { "table_peek", 6 } };
            var bath = new[] { new object[] { "bath", 6 }, new object[] { "bath_scrub", 6 }, new object[] { "bath_splash", 6 }, new object[] { "bath_duck", 6 }, new object[] { "shake_wet", 8 }, new object[] { "wet_idle", 4 } };
            int ok = 0; var miss = new List<string>();
            foreach (var sp in new[] { "rudka", "mruczek", "bela", "tuptus" })
            {
                foreach (var a in poses) for (int i = 1; i <= (int)a[1]; i++) { string n = "mebel-" + sp + "-" + a[0] + "-" + i.ToString("00"); if (Meblowe.Has(n)) ok++; else miss.Add(n); }
                foreach (var a in bath) for (int i = 1; i <= (int)a[1]; i++) { string n = "kapiel-" + sp + "-" + a[0] + "-" + i.ToString("00"); if (Baliowe.Has(n)) ok++; else miss.Add(n); }
            }
            var layers = new List<string> { "krzeslo-przodem-tyl", "krzeslo-przodem-przod", "krzeslo-bokiem-tyl", "krzeslo-bokiem-przod", "stol-tyl", "stol-przod", "stol-obrus",
                "stol-miseczka-pelna", "stol-miseczka-pusta", "kanapa-oparcie", "kanapa-przod", "kanapa-poduszki-rowno", "kanapa-poduszki-rozgniecione" };
            for (int i = 1; i <= 4; i++) { layers.Add("krzeslo-przodem-chwiej-tyl-0" + i); layers.Add("krzeslo-przodem-chwiej-przod-0" + i); layers.Add("stol-swieczka-0" + i); for (int s = 1; s <= 3; s++) layers.Add("kanapa-ugiecie-" + s + "-0" + i); }
            for (int i = 1; i <= 6; i++) { layers.Add("stol-kubek-0" + i); layers.Add("kanapa-poduszka-podskok-0" + i); layers.Add("kanapa-pylek-0" + i); }
            for (int s = 1; s <= 3; s++) layers.Add("stol-okruszki-" + s);
            foreach (var n in layers) if (Meblowe.Has(n)) ok++; else miss.Add(n);
            L("atlas: " + ok + " klatek jest, brakuje " + miss.Count + (miss.Count > 0 ? ": " + string.Join(" ", miss.Take(20).ToArray()) : ""));

            // 2. kazda animacja na zywo z prawdziwymi zwierzakami
            var pets = World.Pets().Where(p => p is XmlPet && Lozkowe.Species(p) != null && !Of(p).Baby).ToList();
            if (pets.Count < 2) { L("za malo zwierzakow: " + pets.Count); return; }
            Func<int, IPet> P = i => pets[i % pets.Count];
            foreach (var p in pets) { var xp = (XmlPet)p; xp.Hold(60000); }
            var wa = Screen.PrimaryScreen.WorkingArea;
            foreach (var k in new[] { "krzeslo", "stol", "kanapa" }) { var o = Prop.All.FirstOrDefault(q => q.Kind == k); if (o != null) o.Close(); }
            var chair = PlaceProp("krzeslo", wa.Left + wa.Width / 5) as Krzeslo;
            var table = PlaceProp("stol", wa.Left + wa.Width / 2) as Stol;
            var sofa = PlaceProp("kanapa", wa.Left + wa.Width * 4 / 5) as Kanapa;
            Action<Prop, string> snap = (o, name) => { if (o != null && !o.IsDisposed) using (var b = o.Snapshot()) b.Save(System.IO.Path.Combine(dir, "mt-" + name + ".png")); };
            Later(1000, () =>
            {
                L("krzeslo: " + chair.Usiadz(P(0), 6000) + " (" + Lozkowe.Species(P(0)) + ")");
                L("stol posilek: " + table.Posilek(P(1), 14000) + " " + table.Posilek(P(2), 14000) + " (" + Lozkowe.Species(P(1)) + ", " + Lozkowe.Species(P(2)) + ")");
            });
            Later(1120, () => snap(chair, "01-krzeslo-chwiej"));
            Later(2500, () => { snap(chair, "02-krzeslo-siedzi"); snap(table, "03-stol-jedza"); });
            Later(11000, () => snap(table, "04-stol-rozmowa-kubek"));
            Later(11500, () => Stol.TestWieczor = true);
            Later(12000, () => snap(table, "05-stol-rozmowa-swieczka"));
            Later(16500, () => { Stol.TestWieczor = false; snap(table, "06-stol-okruszki"); L("stol chowany: " + table.Schowaj(P(3), 6000) + " (" + Lozkowe.Species(P(3)) + ")"); });
            Later(17500, () => snap(table, "07-stol-pod-stolem"));
            Later(18000, () => table.Zaglada());
            Later(18250, () => snap(table, "08-stol-a-kuku"));
            Later(24000, () => L("kanapa siedzi: " + sofa.Siadz(P(0), "sofa_sit", 10000) + " (" + Lozkowe.Species(P(0)) + ")"));
            Later(24400, () => snap(sofa, "09-kanapa-ugiecie"));
            Later(25000, () => snap(sofa, "10-kanapa-siedzi"));
            Later(25500, () => L("kanapa przytulanie: " + sofa.Przytul(P(0), P(1), 8000) + " (" + Lozkowe.Species(P(1)) + ")"));
            Later(26500, () => snap(sofa, "11-kanapa-przytulanie"));
            Later(35000, () => { var p = P(2); L("kanapa drzemka: " + sofa.Siadz(p, "sofa_nap", 0) + " (" + Lozkowe.Species(p) + ")"); p.Doze(); });
            Later(36500, () => snap(sofa, "12-kanapa-drzemka"));
            Later(38000, () => P(2).WakeUp());
            Later(42000, () => snap(sofa, "13-kanapa-po-drzemce"));
            Later(43000, () =>
            {
                var kid = SpawnBaby(P(0), P(1), sofa.CX, sofa.Bottom);
                if (kid == null) { L("maluch: nie urodzil sie"); return; }
                Later(1500, () => L("kanapa skoki: " + sofa.Siadz(kid, "sofa_bounce", 4000) + " (" + Lozkowe.Species(kid) + ")"));
                Later(1640, () => snap(sofa, "14-kanapa-skoki-a"));
                Later(1900, () => snap(sofa, "15-kanapa-skoki-b"));
                Later(2700, () => snap(sofa, "16-kanapa-skoki-c"));
            });
            Later(50000, () => L("koniec, zajete: krzeslo=" + chair.Zajete + " stol=" + table.Zajete + " kanapa=" + sofa.Zajete));
        }
    }

    // ------------------------------------------------- zachowania przy meblach
    partial class Life
    {
        readonly Dictionary<IPet, string> mebelCel = new Dictionary<IPet, string>();
        int posilekAt;
        static readonly Random mrnd = new Random();

        // co sekunde (z WorldTick)
        void MebleTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var p in mebelCel.Keys.ToList()) if (!p.Alive || !errands.ContainsKey(p)) mebelCel.Remove(p);
            var sofa = Find<Kanapa>(); var chair = Find<Krzeslo>(); var table = Find<Stol>();
            if (sofa == null && chair == null && table == null) return;
            if (posilekAt == 0) posilekAt = now + (NeedsFast ? 20000 : 10 * 60000);

            // wspolny posilek: najglodniejszy i jego najblizszy przyjaciel ida do stolu
            if (table != null && !table.Meal && !table.Hiding && now - posilekAt >= 0)
            {
                var free = all.Where(p => p.Free && !p.Sleeping && !busy(p) && !errands.ContainsKey(p) && OnFloor(p) && SameFloor(p, table) && Lozkowe.Species(p) != null).ToList();
                var a = free.OrderByDescending(p => Of(p).Hunger + mrnd.NextDouble() * 0.2).FirstOrDefault();
                if (a != null)
                {
                    posilekAt = now + (NeedsFast ? 60000 : (20 + mrnd.Next(20)) * 60000);
                    mebelCel[a] = "posilek"; GoTo(a, table, now);
                    var b = free.Where(p => p != a).OrderByDescending(p => Affinity(a, p) + mrnd.NextDouble() * 0.2).FirstOrDefault();
                    if (b != null) { mebelCel[b] = "posilek"; GoTo(b, table, now); }
                    Social.Log("posilek przy stole: " + Of(a).Name + (b != null ? " i " + Of(b).Name : ""));
                }
            }

            foreach (var p in all)
            {
                if (!p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || !OnFloor(p) || Lozkowe.Species(p) == null) continue;
                var t = Of(p);
                // drzemka na kanapie w dzien (w nocy spia w domku)
                if (sofa != null && t.Tired > 0.75 && !Night && sofa.HasFree && SameFloor(p, sofa) && Cd(p, "kanapa-drzemka", now, 60000))
                { mebelCel[p] = "drzemka"; GoTo(p, sofa, now); continue; }
                int r = mrnd.Next(1000), x = NeedsFast ? 8 : 1;          // test potrzeb: czesciej
                // maluch skacze po kanapie
                if (sofa != null && t.Baby && r < 8 * x && sofa.HasFree && SameFloor(p, sofa) && Cd(p, "kanapa-skoki", now, NeedsFast ? 30000 : 5 * 60000))
                { mebelCel[p] = "skoki"; GoTo(p, sofa, now); continue; }
                // posiedziec na kanapie (do kogos, kto juz siedzi - przytulanie)
                if (sofa != null && r < (sofa.Samotny != null ? 20 : 6) * x && sofa.HasFree && SameFloor(p, sofa) && Cd(p, "kanapa-siedzi", now, NeedsFast ? 30000 : 3 * 60000))
                { mebelCel[p] = "kanapa"; GoTo(p, sofa, now); continue; }
                // posiedziec na krzesle
                if (chair != null && r >= 1000 - 10 * x && chair.Wolne && SameFloor(p, chair) && Cd(p, "krzeslo", now, NeedsFast ? 30000 : 4 * 60000))
                { mebelCel[p] = "krzeslo"; GoTo(p, chair, now); continue; }
                // zabawa w chowanego pod stolem (maluch albo psotnik)
                if (table != null && (t.Baby || t.Playful > 0.65) && r >= 300 && r < 300 + 6 * x && !table.Meal && SameFloor(p, table) && Cd(p, "pod-stolem", now, NeedsFast ? 40000 : 5 * 60000))
                { mebelCel[p] = "chowany"; GoTo(p, table, now); continue; }
            }
        }

        // wywolywane z UseProp, gdy zwierzak doszedl do mebla
        bool UseMeble(IPet p, Traits t, Prop o, int now)
        {
            var sofa = o as Kanapa; var chair = o as Krzeslo; var table = o as Stol;
            if (sofa == null && chair == null && table == null) return false;
            string cel; if (!mebelCel.TryGetValue(p, out cel)) cel = sofa != null ? (t.Tired > 0.6 ? "drzemka" : "kanapa") : chair != null ? "krzeslo" : "chowany";
            mebelCel.Remove(p);
            int ms = (20000 + mrnd.Next(20000));
            if (sofa != null)
            {
                if (cel == "drzemka")
                {
                    if (sofa.Siadz(p, "sofa_nap", 0)) { p.Doze(); EmoteBubble.Show(p, "zzz"); Social.Log("drzemie na kanapie: " + t.Name); }
                    return true;
                }
                if (cel == "skoki")
                {
                    if (sofa.Siadz(p, "sofa_bounce", 6000)) { Fun(p, 0.4); Cheer(p, 0.05); EmoteBubble.Show(p, "note"); Social.Log("skacze po kanapie: " + t.Name); }
                    return true;
                }
                var friend = sofa.Samotny;
                if (friend != null && friend != p && Affinity(p, friend) > 0.15 && sofa.Przytul(friend, p, 25000))
                {
                    Bond(p, friend, 0.04); Cheer(p, 0.06); Cheer(friend, 0.06);
                    EmoteBubble.Show(p, "heart");
                    Social.Log("przytula sie na kanapie: " + t.Name + " i " + Of(friend).Name);
                    return true;
                }
                if (sofa.Siadz(p, "sofa_sit", ms)) { Fun(p, 0.15); Social.Log("siedzi na kanapie: " + t.Name); }
                return true;
            }
            if (chair != null)
            {
                if (chair.Usiadz(p, ms)) Social.Log("siedzi na krzesle: " + t.Name);
                return true;
            }
            if (cel == "posilek")
            {
                if (table.Posilek(p, Stol.EatMs + 12000 + mrnd.Next(10000)))
                {
                    Feed(p, 0.6); Cheer(p, 0.05);
                    var other = World.Pets().FirstOrDefault(q => q != p && table.Holds(q));
                    if (other != null) { Bond(p, other, 0.05); EmoteBubble.Show(p, "heart"); }
                    Social.Log("je przy stole: " + t.Name + (other != null ? " razem z " + Of(other).Name : ""));
                }
                return true;
            }
            if (table.Schowaj(p, 12000 + mrnd.Next(8000)))
            {
                Fun(p, 0.35);
                Social.Log("chowa sie pod stolem: " + t.Name);
                for (int i = 1; i <= 3; i++) Later(i * 4000, () => { if (!table.IsDisposed && table.Holds(p)) table.Zaglada(); });
            }
            return true;
        }
    }
}
