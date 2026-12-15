// Mechanika do grafik z paczek N01-N15: przytulanie z objeciem, masaz, noszenie i jazda mlodego, tryby wygladu.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        // ustawia dawce tuz obok partnera (rysunki zakladaja przyjaciela tuz za lewa krawedzia pola)
        static bool Beside(IPet giver, IPet recv, double f)
        {
            var xg = giver as XmlPet;
            if (xg == null || !giver.Free || !recv.Grounded || Math.Abs(giver.Feet - recv.Feet) > 12) return false;
            int d = Math.Sign(recv.CX - giver.CX); if (d == 0) d = giver.Facing;
            xg.SnapTo(recv.CX - d * (int)(xg.BodyWidth * f));
            giver.FaceTo(d); recv.FaceTo(-d);
            xg.Hold(3500); var xr = recv as XmlPet; if (xr != null) xr.Hold(3500);   // obie strony sceny zostaja na miejscu
            return true;
        }

        // przytulanie z objeciem: cialo zwierzaka i osobna warstwa lap nad partnerem (Nakladki)
        public bool HugWithArms(IPet a, IPet b)
        {
            var xa = a as XmlPet;
            if (xa == null || !xa.Has("hug_in") || !Beside(a, b, 0.5)) return false;
            a.Play("hug_in");
            if (!b.Play("shy")) b.Play("idle");
            return true;
        }

        // ---- mlode: noszenie za kark (lis, kot) albo jazda na grzbiecie (owca, jez)
        readonly Dictionary<IPet, int> carryUntil = new Dictionary<IPet, int>();

        bool StartCarry(IPet par, IPet kid)
        {
            var xp = par as XmlPet; var xk = kid as XmlPet;
            if (xp == null || xk == null || xk.CarriedBy != null || xk.Mode != "baby" || !kid.Free || !par.Free) return false;
            string ride = xk.Has("baby_carried") && xp.Has("adult_carry") ? "baby_carried" : xk.Has("baby_ride") ? "baby_ride" : null;
            if (ride == null) return false;
            int dir = par.Facing;
            int dur = ride == "baby_carried" ? 8000 : 9000;
            if (ride == "baby_carried") xp.PlayFor("adult_carry", dur); else par.WalkTowards(dir);
            xp.Hold(dur);
            xk.Carry(xp, ride);
            carryUntil[kid] = Environment.TickCount + dur;
            EmoteBubble.Show(kid, ride == "baby_ride" ? "star" : "heart");
            Social.Log((ride == "baby_ride" ? "maluch jedzie na grzbiecie: " : "rodzic niesie malucha: ") + Of(par).Name + " -> " + Of(kid).Name);
            return true;
        }

        void CarryTick(int now)
        {
            foreach (var kv in carryUntil.ToList())
            {
                var xk = kv.Key as XmlPet;
                bool end = xk == null || !xk.Alive || xk.CarriedBy == null || now - kv.Value >= 0;
                if (!end && xk.CarryAnim == "baby_carried" && xk.CarriedBy.AnimName != "adult_carry") end = true;
                if (!end && xk.CarryAnim == "baby_ride" && (xk.CarriedBy.Sleeping || xk.CarriedBy.Dragged || !xk.CarriedBy.Grounded)) end = true;
                if (!end) continue;
                carryUntil.Remove(kv.Key);
                if (xk != null) { var par = xk.CarriedBy; xk.Uncarry(); var xpar = par as XmlPet; if (xpar != null) xpar.Hold(0); if (par != null && par.Free && par.AnimName == "adult_carry") par.Play("idle"); }
            }
        }

        // ---- tryby wygladu: maluch ma wlasny arkusz, przyszla mama chodzi z brzuszkiem
        void ModesTick(List<IPet> all)
        {
            foreach (var p in all)
            {
                var xp = p as XmlPet; if (xp == null) continue;
                Traits t; if (!traits.TryGetValue(p, out t)) continue;
                string want = t.Baby && xp.HasBabyArt ? "baby" : expecting.ContainsKey(t.Name) && xp.Has("expect_idle") ? "expect" : null;
                if (xp.Mode != want && (want != null || xp.Mode != "baby")) xp.Mode = want;     // z malucha wychodzi tylko przez dorastanie
            }
        }
    }
}

namespace Owieczka
{
    // rysunek ze sceny (arkusz "sceny"): kolejne klatki w miejscu na ekranie, opcjonalnie w ruchu; przepuszcza klikniecia
    class ScenaSprite : AlphaForm
    {
        readonly string[] names; readonly int interval; readonly System.Windows.Forms.Timer timer; readonly int born = Environment.TickCount;
        public Func<double, System.Drawing.PointF> Path;      // t w ms -> srodek dolu rysunku
        public float W, H; public int Life; public bool Flip; public bool Loop = true; public int FadeMs = 400;
        public Func<bool> Raise;                              // co jakis czas na wierzch (np. krzaczek nad zwierzakami)
        System.Drawing.Bitmap bmp;
        public ScenaSprite(string[] names, int interval, float w, float h, int life)
        {
            this.names = names; this.interval = interval; W = w; H = h; Life = life; Text = "scena";
            timer = new System.Windows.Forms.Timer { Interval = 40 };
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => { timer.Stop(); if (bmp != null) bmp.Dispose(); };
        }
        protected override System.Windows.Forms.CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public ScenaSprite Start() { Step(); Show(); timer.Start(); return this; }
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);
        int ticks;
        void Step()
        {
            int t = Environment.TickCount - born;
            if (t > Life) { Close(); return; }
            int i = t / Math.Max(1, interval); i = Loop ? i % names.Length : Math.Min(names.Length - 1, i);
            int w = Math.Max(1, (int)W), h = Math.Max(1, (int)H);
            if (bmp == null) bmp = new System.Drawing.Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            using (var g = System.Drawing.Graphics.FromImage(bmp))
            {
                g.Clear(System.Drawing.Color.Transparent);
                if (Flip) { g.TranslateTransform(w, 0); g.ScaleTransform(-1, 1); }
                Przedmioty.Draw(g, names[i], new System.Drawing.RectangleF(0, 0, w, h));
            }
            var p = Path != null ? Path(t) : new System.Drawing.PointF(0, 0);
            double a = Math.Min(1, Math.Min(t / (double)FadeMs, (Life - t) / (double)FadeMs));
            Draw(bmp, (byte)(255 * Math.Max(0, a)), (int)(p.X - w / 2f), (int)(p.Y - h));
            if (Raise != null && ticks++ % 10 == 0 && Raise()) SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
        public static string[] Seq(string prefix, int n) { var r = new string[n]; for (int i = 0; i < n; i++) r[i] = prefix + (i + 1).ToString("00"); return r; }
    }

    partial class Life
    {
        static string PetFile(IPet p)
        {
            var xp = p as XmlPet; if (xp == null) return "";
            System.Drawing.Rectangle c; int fi; bool fl; string f; xp.CellInfo(out c, out fi, out fl, out f); return f;
        }
        static void Veil(IPet p, bool on) { var xp = p as XmlPet; if (xp != null) { xp.Veil = on; xp.Repaint(); } }

        // chwila we dwoje w rysunkach: chmurka serduszek, trzesacy sie krzaczek z uszami albo zamkniety domek z zawieszka
        bool MomentArt(IPet a, IPet b, int ms)
        {
            if (!Przedmioty.Has("krzaczek-01")) return false;
            int mx = (a.CX + b.CX) / 2, floor = Math.Max(a.Feet, b.Feet), top = Math.Min(a.TopY, b.TopY);
            float k = ScaleK;
            if (MomentStyle == 0)
            {
                new ScenaSprite(ScenaSprite.Seq("chmurka-serduszek-", 4), 220, 72 * k * 0.8f, 60 * k * 0.8f, ms) { Path = t => new System.Drawing.PointF(mx, top + 4 - (float)t / ms * 30) }.Start();
                return true;
            }
            if (MomentStyle == 4)
            {
                var hut = Find<Hut>();
                if (hut != null && hut.Done && SameFloor(a, hut) && SameFloor(b, hut))
                {
                    foreach (var p in new[] { a, b }) { var xp = p as XmlPet; if (xp != null) { xp.SnapTo(hut.CX); xp.PlayFor("lie", ms); xp.Hold(ms); } Veil(p, true); }
                    hut.Privacy = true; hut.Redraw();
                    Later(ms, () => { hut.Privacy = false; if (!hut.IsDisposed) hut.Redraw(); Veil(a, false); Veil(b, false); });
                    return true;
                }
            }
            if (MomentStyle == 3 || MomentStyle == 4)
            {
                var xa = a as XmlPet; var xb = b as XmlPet;
                int pw = xa != null ? xa.BodyWidth : 80;
                float bw = pw * 2.3f, bh = bw / 2;
                if (xa != null) xa.SnapTo(mx - pw / 4); if (xb != null) xb.SnapTo(mx + pw / 4);
                foreach (var p in new[] { xa, xb }) if (p != null) { p.PlayFor("lie", ms); p.Hold(ms); }
                Veil(a, true); Veil(b, true);
                var rnd = new Random();
                Func<double, System.Drawing.PointF> shake = t => new System.Drawing.PointF(mx + (float)Math.Sin(t / 70.0) * 2.5f, floor);
                new ScenaSprite(ScenaSprite.Seq("krzaczek-", 6), 140, bw, bh, ms) { Path = shake, Raise = () => true }.Start();
                int i = 0;
                foreach (var p in new[] { a, b })
                {
                    string ears = "uszy-" + PetFile(p);
                    if (!Przedmioty.Has(ears)) { i++; continue; }
                    float ew = pw * 0.55f, eh = ew * 32 / 56f; int side = i++ == 0 ? -1 : 1;
                    new ScenaSprite(new[] { ears }, 1000, ew, eh, ms)
                    { Path = t => new System.Drawing.PointF(mx + side * bw * 0.16f + (float)Math.Sin(t / 90.0 + side) * 2, floor - bh * 0.78f + (float)Math.Abs(Math.Sin(t / 160.0)) * 3), Raise = () => true }.Start();
                }
                Later(ms, () => { Veil(a, false); Veil(b, false); HeartPuff.Burst(mx, floor - (int)bh, 5, false, ScaleK); });
                return true;
            }
            return false;
        }

        // narodziny: bocian przynosi zawiniatko do gniazdka albo maluch wychodzi z kapusty; spawn() pojawia malucha
        void BirthScene(IPet mom, Action<int> spawn)
        {
            float k = ScaleK;
            int floor = mom.Feet, cx = mom.CX + mom.Facing * mom.BodyWidth * 3 / 4;
            var vs = System.Windows.Forms.SystemInformation.VirtualScreen;
            cx = Math.Max(vs.Left + 60, Math.Min(vs.Right - 60, cx));
            if (!Przedmioty.Has("bocian-lot-01")) { spawn(cx); return; }
            bool stork = new Random().Next(3) != 0;
            if (!stork)
            {
                var cab = new ScenaSprite(ScenaSprite.Seq("kapusta-", 3), 600, 60 * k * 0.7f, 52 * k * 0.7f, 4200) { Loop = false, Path = t => new System.Drawing.PointF(cx, floor) }.Start();
                Later(1900, () => spawn(cx));
                Social.Log("narodziny: maluch w kapuscie");
                return;
            }
            float sw = 66 * k * 0.8f, sh = 52 * k * 0.8f;
            int from = mom.CX < (vs.Left + vs.Right) / 2 ? vs.Right + 80 : vs.Left - 80, dir = Math.Sign(cx - from);
            int hy = floor - (int)(mom.BodyWidth * 1.6f);
            const int fly = 2600, drop = 900, away = 2200;
            var nest = new ScenaSprite(new[] { "gniazdko-01" }, 1000, 40 * k * 0.9f, 16 * k * 0.9f, fly + drop + away + 1800) { Path = t => new System.Drawing.PointF(cx, floor) }.Start();
            new ScenaSprite(ScenaSprite.Seq("bocian-lot-", 6), 110, sw, sh, fly) { Flip = dir > 0, Path = t => new System.Drawing.PointF((float)(from + (cx - from) * t / fly), (float)(vs.Top + 60 + (hy - vs.Top - 60) * t / fly)) }.Start();
            Later(fly - 60, () =>
            {
                new ScenaSprite(ScenaSprite.Seq("bocian-opuszcza-", 4), drop / 4, sw, sh, drop) { Flip = dir > 0, Loop = false, FadeMs = 60, Path = t => new System.Drawing.PointF(cx, hy) }.Start();
                new ScenaSprite(ScenaSprite.Seq("zawiniatko-", 3), 500, 50 * k * 0.6f, 46 * k * 0.6f, drop + 1600) { Loop = false, Path = t => new System.Drawing.PointF(cx, (float)Math.Min(floor - 2, hy + (floor - hy) * Math.Max(0, t - drop * 0.6) / (drop * 0.4))) }.Start();
            });
            Later(fly + drop - 60, () =>
                new ScenaSprite(ScenaSprite.Seq("bocian-lot-", 6), 110, sw, sh, away) { Flip = dir > 0, Path = t => new System.Drawing.PointF((float)(cx + dir * 900 * t / away), (float)(hy - (hy - vs.Top + 100) * t / away)) }.Start());
            Later(fly + drop + 1400, () => spawn(cx));
            Social.Log("narodziny: bocian przynosi zawiniatko");
        }

        // zaloty z prezentem: maly rysunkowy prezent unosi sie miedzy zwierzakami
        void GiftArt(IPet from, IPet to)
        {
            var xf = from as XmlPet; if (xf != null && xf.Has("gift_give")) return;      // prezent jest juz w lapkach (warstwa N19)
            string[] g = { "prezent-mak", "prezent-piorko", "prezent-kamyk", "prezent-galazka" };
            string n = g[new Random().Next(g.Length)];
            if (!Przedmioty.Has(n)) return;
            float s = 8 * ScaleK * 1.4f;
            int x0 = from.CX, x1 = to.CX, y = Math.Min(from.TopY, to.TopY) + 10;
            new ScenaSprite(new[] { n }, 1000, s, s, 1600) { Path = t => new System.Drawing.PointF((float)(x0 + (x1 - x0) * t / 1600.0), (float)(y - Math.Sin(t / 1600.0 * Math.PI) * 18)) }.Start();
        }
    }
}

namespace Owieczka
{
    partial class Life
    {
        // test (--paczki-test): kazda nowa scena po kolei, wynik w dzienniku
        public void TestPaczki()
        {
            var all = World.Pets().Where(p => p is XmlPet).ToList();
            if (all.Count < 2) { Social.Log("paczki-test: za malo zwierzakow"); return; }
            IPet a = all[0], b = all[1];
            Action<string> L = m => Social.Log("paczki-test: " + m);
            Func<IPet, string> an = p => ((XmlPet)p).AnimName + (((XmlPet)p).Veil ? " (schowany)" : "");
            Later(500, () => { L("przytulanie z objeciem: " + HugWithArms(a, b)); Later(700, () => L("  " + Of(a).Name + " -> " + an(a))); });
            Later(4000, () => { L("upadek: hurt=" + a.Play("hurt")); });
            Later(6500, () => { b.Play("lie_belly"); L("masaz: obok=" + Beside(a, b, 0.5) + " start=" + a.Play("massage_in")); Later(900, () => L("  " + an(a) + " / " + an(b))); });
            Later(11000, () => { L("laskotanie: " + b.Play("tickle_in")); Later(1500, () => L("  " + an(b))); });
            Later(15000, () =>
            {
                var tub = PlaceProp("balia", a.CX) as Tub;
                var xa = (XmlPet)a; xa.SnapTo(tub.CX);
                L("kapiel: " + tub.Bathe(xa, 3000)); Later(800, () => L("  " + an(a) + " lift=" + xa.BathLift));
                string zd = System.IO.Path.GetDirectoryName(SavePath);
                foreach (var ms0 in new[] { 700, 1900, 3300, 4600 }) { int ms = ms0; Later(ms, () => { if (!tub.IsDisposed) using (var bm = tub.Snapshot()) bm.Save(System.IO.Path.Combine(zd, "test-balia-" + ms + ".png")); }); } Later(5500, () => { L("  po kapieli lift=" + xa.BathLift + " " + an(a)); tub.Close(); });
            });
            Later(20000, () =>
            {
                var kid = SpawnBaby(a, b, a.CX + 60, a.Feet);
                L("maluch: " + (kid != null) + " tryb=" + (kid != null ? ((XmlPet)kid).Mode : "-"));
                Later(1500, () => { if (kid != null) L("  maluch gra: " + an(kid) + " szer=" + kid.BodyWidth); });
                Later(3000, () => { if (kid != null) { L("  noszenie: " + StartCarry(a, kid)); Later(1200, () => L("  " + an(a) + " / maluch " + an(kid) + " niesiony=" + (((XmlPet)kid).CarriedBy != null))); } });
            });
            Later(30000, () =>
            {
                expecting[Of(b).Name] = new Expect { Mother = Of(b).Name, Father = Of(a).Name, Until = Environment.TickCount + 6000 };
                Later(2500, () => L("oczekiwanie: tryb=" + ((XmlPet)b).Mode + " anim=" + an(b)));
            });
            Later(41000, () => L("po narodzinach: tryb mamy=" + ((XmlPet)b).Mode + ", maluchow=" + traits.Values.Count(x => x.Baby)));
            int[] styles = { 0, 3, 4 };
            for (int i = 0; i < styles.Length; i++)
            {
                int st = styles[i];
                Later(46000 + i * 5000, () =>
                {
                    MomentStyle = st;
                    if (st == 4) { var h = PlaceProp("domek", (a.CX + b.CX) / 2) as Hut; if (h != null) { h.Stage = Hut.Steps.Length; h.Redraw(); } }
                    L("chwila we dwoje styl " + st + ": " + MomentArt(a, b, 3000)); Later(800, () => L("  " + an(a) + " / " + an(b)));
                });
            }
            Later(62000, () => L("koniec: " + an(a) + " / " + an(b) + " schowane=" + ((XmlPet)a).Veil + "," + ((XmlPet)b).Veil));
        }
    }
}

namespace Owieczka
{
    partial class Life
    {
        // test (--n2-test): ruchy z paczek N16-N22 i czy maja warstwe lapek
        public void TestN2()
        {
            var all = World.Pets().Where(p => p is XmlPet).ToList();
            if (all.Count < 2) return;
            IPet a = all[0], b = all[1];
            string[] names = { "nuzzle_give", "nuzzle_get", "tickle_give", "sit_lean", "walk_paired", "serenade", "gift_give", "gift_get", "lullaby", "feed_give", "protect" };
            for (int i = 0; i < names.Length; i++)
            {
                string n = names[i];
                Later(500 + i * 4200, () =>
                {
                    var xa = (XmlPet)a; xa.Hold(0); ((XmlPet)b).Hold(0); if (!a.Free) a.Play("idle");
                    bool obok = Beside(a, b, 0.5);
                    xa.Hold(0); bool ok = a.Play(n);
                    Later(400, () =>
                    {
                        System.Drawing.Rectangle c; int fi; bool fl; string f; xa.CellInfo(out c, out fi, out fl, out f);
                        Social.Log("n2-test: " + Of(a).Name + " (" + f + ") " + n + " gra=" + ok + " obok=" + obok + " teraz=" + xa.AnimName + " klatka=" + fi);
                    });
                });
            }
        }
    }
}
