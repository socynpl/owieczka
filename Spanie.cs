// Spanie: jedno wejscie do snu dla wszystkich przyczyn (zmeczenie, nuda, kolysanka, lampki, przycisk "Spac").
// Zwierzak zbiera miejsca na swoim pietrze, kazde ocenia (domek zawsze wygrywa), odejmuje droge,
// rezerwuje wybrane i idzie tam. Gdy cos przeszkodzi, wybiera jeszcze raz; po dwoch porazkach zasypia na miejscu.
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // bledy w trakcie dzialania: do owieczka-blad.txt, ten sam blad najwyzej raz na minute (tick co ~60 ms nie zaleje pliku)
    static class Bledy
    {
        static readonly Dictionary<string, DateTime> ostatnio = new Dictionary<string, DateTime>();
        public static void Zapisz(string gdzie, Exception ex)
        {
            try
            {
                string klucz = gdzie + "|" + ex.GetType().Name + "|" + ex.TargetSite;
                lock (ostatnio)
                {
                    DateTime t;
                    if (ostatnio.TryGetValue(klucz, out t) && (DateTime.Now - t).TotalSeconds < 60) return;
                    ostatnio[klucz] = DateTime.Now;
                }
                System.IO.File.AppendAllText(System.IO.Path.Combine(Application.StartupPath, "owieczka-blad.txt"), DateTime.Now + " [" + gdzie + "]\r\n" + ex + "\r\n\r\n");
                Social.Log("BLAD w " + gdzie + ": " + ex.GetType().Name + " " + ex.Message);
            }
            catch (Exception) { }
        }
    }

    partial class Life
    {
        // Wczesny: od 75% zmeczenia, tylko prawdziwe legowiska (domek, lozko, kanapa, kocyk)
        // Zwykly: zmeczenie 100%, kolysanka, przycisk "Spac" - najlepsze miejsce na pietrze
        // Leniwy: nuda, przygaszone lampki - idzie tylko, gdy dobre miejsce jest blisko
        public enum Sen { Wczesny, Zwykly, Leniwy }

        class MiejsceSnu
        {
            public string Rodzaj;          // domek, lozko, kanapa, kocyk, przyjaciel, lampki, ulubione, tu
            public int X;
            public Prop Cel;
            public IPet Przy;
            public double Baza, Ocena;
            public string Opis { get { return Rodzaj == "domek" ? "do domku" : Rodzaj == "lozko" ? "do łóżka" : Rodzaj == "kanapa" ? "na kanapę" : Rodzaj == "kocyk" ? "na kocyk" : Rodzaj == "lampki" ? "pod lampki" : Rodzaj == "ulubione" ? "w ulubione miejsce" : "obok przyjaciela"; } }
        }
        class DrogaSnu
        {
            public MiejsceSnu M; public Sen Tryb; public string Powod;
            public int Start, Do, Proby, Sign, TurnAt, Ostatni; public bool Run;
            public readonly List<object> Odrzucone = new List<object>();
        }
        readonly Dictionary<IPet, DrogaSnu> spac = new Dictionary<IPet, DrogaSnu>();

        public bool IdzieSpac(IPet p) { return spac.ContainsKey(p); }

        // wspolne progi potrzeb: od nich zwierzak dziala sam (Needs) i od nich lenistwo czy taniec ustepuja
        public const double ProgGlodu = 0.7, ProgPragnienia = 0.7, ProgZimna = 0.6, ProgBrudu = 0.8, ProgSennosci = 0.75;

        // czy na pietrze jest prawdziwe legowisko (domek, wolne lozko, kanapa, kocyk), do ktorego senny poszedlby juz od 75%
        public bool MaLegowisko(IPet p)
        {
            var t = Of(p);
            return Miejsca(p, t, new DrogaSnu { Tryb = Sen.Wczesny }).Count > 0;
        }

        // jedno wspolne "zajety": ktos juz prowadzi tego zwierzaka (droga do snu, do rzeczy, po pilke, z rzecza do skrzyni,
        // wspinaczka, pocieszanie, cel duszy). Kazdy, kto chce nim pokierowac, najpierw tu pyta.
        public bool Prowadzony(IPet p)
        {
            if (spac.ContainsKey(p) || errands.ContainsKey(p) || fetching.ContainsKey(p) || carry.ContainsKey(p) || climbing.ContainsKey(p) || comforting.ContainsKey(p)) return true;
            var m = SoulOf(p);
            return m != null && m.Cur != null;
        }
        public string DokadIdzieSpac(IPet p) { DrogaSnu d; return spac.TryGetValue(p, out d) ? "idzie spać " + d.M.Opis : null; }

        // ------------------------------------------------- wejscie do snu
        // true = zasnal od razu albo jest w drodze do miejsca
        public bool IdzSpac(IPet p, Sen tryb, string powod)
        {
            if (p == null || !p.Alive || p.Sleeping || p.Dragged || !p.Free) return false;
            if (spac.ContainsKey(p)) return true;
            if (errands.ContainsKey(p) || fetching.ContainsKey(p) || carry.ContainsKey(p)) return false;      // najpierw konczy sprawe (niesie, sprzata, idzie do czegos)
            var d = new DrogaSnu { Tryb = tryb, Powod = powod, Start = Environment.TickCount };
            return Wybierz(p, d);
        }

        // sen "tu i teraz" z innych mechanik (kocyk przy zimnie, rytual, upal, grzybek): gotowy domek na tym pietrze wygrywa
        public bool ZasnijTutaj(IPet p, string powod)
        {
            if (p == null || !p.Alive || p.Sleeping) return p != null && p.Sleeping;
            var hut = Find<Hut>();
            if (hut != null && hut.Done && SameFloor(p, hut) && !InHut(p)) return IdzSpac(p, Sen.Zwykly, powod);
            if (!ZasnijJesliWolno(p)) return false;
            EmoteBubble.Show(p, "zzz");
            Social.Log("zasypia na miejscu (" + powod + "): " + Of(p).Name);
            return true;
        }

        // ------------------------------------------------- budzenie
        // sila 0 = delikatnie (powitanie, ranek): tylko wyspany (zmeczenie < 0.5), w legowisku dopiero < 0.3, nie w trakcie minimalnej drzemki
        // sila 1 = halas (muzyka, fajerwerki, jablko): w legowisku spi dalej, jesli jest zmeczony
        // sila 2 = mocno (czlowiek, uderzenie): zawsze
        public bool Obudz(IPet p, string powod, int sila)
        {
            if (p == null || !p.Alive || !p.Sleeping) return false;
            var t = Of(p); var xp = p as XmlPet;
            bool legowisko = (xp != null && xp.Veil) || InHut(p) || Prop.All.OfType<Blanket>().Any(b => !b.IsDisposed && b.Sleeper == p);
            if (sila == 0 && (t.Tired >= 0.5 || (legowisko && t.Tired >= 0.3) || (xp != null && xp.SenTrwa && t.Tired >= 0.2))) return false;
            if (sila == 1 && legowisko && t.Tired >= 0.5) return false;
            p.WakeUp();
            Social.Log("budzi sie (" + powod + "): " + t.Name);
            return true;
        }

        public void WszyscySpac()
        {
            foreach (var p in World.Pets().ToList()) if (p.Alive && p.Free && !p.Sleeping) IdzSpac(p, Sen.Zwykly, "przycisk Spać");
        }

        bool Wybierz(IPet p, DrogaSnu d)
        {
            var t = Of(p); int now = Environment.TickCount;
            var lista = Miejsca(p, t, d);
            var m = lista.OrderByDescending(x => x.Ocena).FirstOrDefault();
            if (m == null) return false;                                     // wczesny tryb bez legowiska: jeszcze nie idzie
            Social.Log("SEN wybor " + t.Name + " (" + d.Powod + ", " + d.Tryb + "): " +
                string.Join("; ", lista.OrderByDescending(x => x.Ocena).Take(4).Select(x => x.Rodzaj + " " + (int)x.Baza + "-" + (int)(x.Baza - x.Ocena) + "=" + (int)x.Ocena)));
            if (m.Rodzaj == "tu") { spac.Remove(p); return Zasnij(p, d, null); }
            d.M = m; d.Sign = 0; d.Run = false;
            int dist = Math.Abs(m.X - p.CX);
            d.Do = now + Math.Min(60000, 6000 + dist * 25);
            if (m.Cel is Blanket) ((Blanket)m.Cel).Reserve(p);
            spac[p] = d;
            if (d.Proby == 0) EmoteBubble.Show(p, "zzz");
            Social.Log("idzie spac " + m.Opis + ": " + t.Name + " (odleglosc " + dist + ")");
            if (dist <= Zasieg(p, m)) Dotarl(p, d);
            return true;
        }

        int Zasieg(IPet p, MiejsceSnu m)
        {
            if (m.Cel is Hut) return Math.Max(4, ((Hut)m.Cel).DoorHalf - 6);
            return Math.Max(14 * ScaleK, p.BodyWidth / 2);
        }

        List<MiejsceSnu> Miejsca(IPet p, Traits t, DrogaSnu d)
        {
            var l = new List<MiejsceSnu>();
            var wa = Screen.FromPoint(new System.Drawing.Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            bool baby = t.Baby, gatunek = Atlas.Species(p) != null;
            Func<object, bool> ok = o => !d.Odrzucone.Contains(o);
            foreach (var o in Prop.All.ToList())
            {
                if (o.IsDisposed || !o.Visible || !SameFloor(p, o) || !ok(o)) continue;
                var hut = o as Hut; var bunk = o as Bunk; var rug = o as Blanket; var sofa = o as Kanapa;
                if (hut != null && hut.Done) l.Add(new MiejsceSnu { Rodzaj = "domek", Cel = o, X = hut.CX, Baza = 1000 });        // domek zawsze wygrywa
                else if (bunk != null && gatunek && bunk.FreeFor(p, baby) && Zarezerwowane(o, p) < bunk.WolneMiejsca(baby))
                {
                    double b = 80;
                    foreach (var q in World.Pets()) if (q != p && bunk.Holds(q)) b += 25 * Math.Max(0, Affinity(p, q));      // spi tam przyjaciel
                    l.Add(new MiejsceSnu { Rodzaj = "lozko", Cel = o, X = bunk.BedCX, Baza = b });
                }
                else if (sofa != null && gatunek && sofa.HasFree && Zarezerwowane(o, p) == 0) l.Add(new MiejsceSnu { Rodzaj = "kanapa", Cel = o, X = sofa.CX, Baza = 60 });
                else if (rug != null && rug.FreeFor(p) && Zarezerwowane(o, p) == 0) l.Add(new MiejsceSnu { Rodzaj = "kocyk", Cel = o, X = rug.CX, Baza = 50 + (t.Cold > 0.4 ? 20 : 0) });
            }
            if (d.Tryb != Sen.Wczesny)
            {
                // przyjaciel spiacy na ziemi albo (w nocy) czuwajacy obok
                foreach (var q in World.Pets())
                {
                    if (q == p || !q.Alive || !SameLevel(q, p) || !ok(q)) continue;
                    var xq = q as XmlPet; if (xq != null && xq.Veil) continue;                     // w lozku czy domku: liczy sie samo miejsce
                    if (!q.Sleeping && !Night) continue;
                    double a = Affinity(p, q); if (a <= 0.2) continue;
                    int side = p.CX < q.CX ? -1 : 1;
                    int x = q.CX + side * (int)((p.BodyWidth + q.BodyWidth) * 0.4);
                    l.Add(new MiejsceSnu { Rodzaj = "przyjaciel", Przy = q, X = x, Baza = 20 + 30 * a + (Night ? 10 : 0) + (q.Sleeping ? 10 : 0) });
                }
                int lx = LampkiX(p);
                if (lx != int.MinValue && Night && ok("lampki")) l.Add(new MiejsceSnu { Rodzaj = "lampki", X = lx, Baza = 25 });
                if (t.FavSpot >= 0 && Math.Abs(p.Feet - wa.Bottom) <= 8 && ok("ulubione"))
                {
                    int fx = wa.Left + (int)(wa.Width * (0.06 + 0.88 * t.FavSpot));
                    int w = WolneMiejsceDoSnu(p, fx); if (w >= 0) fx = w;
                    l.Add(new MiejsceSnu { Rodzaj = "ulubione", X = fx, Baza = 20 });
                }
                l.Add(new MiejsceSnu { Rodzaj = "tu", X = p.CX, Baza = 0 });
            }
            double szer = Math.Max(800, wa.Width);
            int blisko = Math.Max(300, p.BodyWidth * 4);
            foreach (var m in l)
            {
                int dist = Math.Abs(m.X - p.CX);
                m.Ocena = m.Baza - 30.0 * dist / szer;
                if (d.Tryb == Sen.Leniwy && m.Rodzaj != "tu" && dist > blisko) m.Ocena = -1;              // z nudow nie chodzi daleko
            }
            l.RemoveAll(m => m.Ocena < 0);
            return l;
        }

        int Zarezerwowane(object cel, IPet poza) { return spac.Count(kv => kv.Key != poza && kv.Key.Alive && kv.Value.M != null && kv.Value.M.Cel == cel); }

        // najblizsze miejsce pod lampkami (int.MinValue = brak)
        int LampkiX(IPet p)
        {
            if (!Lights.Shown || Lights.Strings.Count == 0 || UnderLights(p)) return int.MinValue;
            int bestX = 0, bestD = int.MaxValue;
            foreach (var ls in Lights.Strings)
            {
                if (ls.IsDisposed || ls.Samples.Count < 2) continue;
                foreach (var q in ls.Samples)
                {
                    if (q.Y >= p.Feet - 5 || p.Feet - q.Y > 450) continue;
                    int dd = (int)Math.Abs(q.X - p.CX);
                    if (dd < bestD) { bestD = dd; bestX = (int)q.X; }
                }
            }
            return bestD > 1500 ? int.MinValue : bestX;
        }

        // ------------------------------------------------- droga
        void SenTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var p in spac.Keys.ToList())
            {
                var d = spac[p];
                if (!p.Alive || p.Sleeping) { spac.Remove(p); continue; }
                if (p.Dragged) { spac.Remove(p); Social.Log("SEN przerwany (podniesiony): " + Of(p).Name); continue; }
                var m = d.M;
                bool znikl = (m.Cel != null && (m.Cel.IsDisposed || !SameFloor(p, m.Cel))) || (m.Przy != null && (!m.Przy.Alive || !SameLevel(m.Przy, p)));
                int krok = d.Ostatni == 0 ? 0 : Math.Max(0, Math.Min(1000, now - d.Ostatni)); d.Ostatni = now;
                if (!znikl && (!p.Free || busy(p))) { if (now - d.Start < 120000) d.Do += krok; else { spac.Remove(p); Social.Log("SEN porzucony (zajety za dlugo): " + Of(p).Name); } continue; }     // zajety: zegar stoi, najwyzej 2 min          // zajety (berek, scena): zegar drogi stoi
                if (!znikl && now - d.Do >= 0 && Math.Abs(m.X - p.CX) < p.BodyWidth * 1.5) { Dotarl(p, d); continue; }     // prawie na miejscu
                if (znikl || now - d.Do >= 0) { Ponow(p, d, znikl ? "miejsce zniklo" : "za dlugo"); continue; }
                if (m.Przy != null) { int side = p.CX < m.Przy.CX ? -1 : 1; m.X = m.Przy.CX + side * (int)((p.BodyWidth + m.Przy.BodyWidth) * 0.4); }
                int dx = m.X - p.CX, sign = Math.Sign(dx);
                if (Math.Abs(dx) <= Zasieg(p, m) || (d.Sign != 0 && sign != d.Sign && Math.Abs(dx) < p.BodyWidth)) { Dotarl(p, d); continue; }
                if (sign != 0 && sign != p.Facing && now - d.TurnAt < 600) continue;
                if (sign != 0 && sign != p.Facing) d.TurnAt = now;
                d.Sign = sign;
                if (Math.Abs(dx) > 300) d.Run = true; else if (Math.Abs(dx) < 200) d.Run = false;
                if (d.Run) p.RunTowards(sign); else p.WalkTowards(sign);
            }
        }

        void Ponow(IPet p, DrogaSnu d, string czemu)
        {
            spac.Remove(p);
            Social.Log("SEN nie wyszlo " + d.M.Opis + " (" + czemu + "): " + Of(p).Name);
            d.Odrzucone.Add(d.M.Cel ?? (object)d.M.Przy ?? d.M.Rodzaj);
            d.Proby++;
            if (!p.Alive || p.Dragged) return;
            if (d.Tryb == Sen.Wczesny) { if (d.Proby < 2) Wybierz(p, d); return; }     // wczesny sen tylko w legowisku: bez niego jeszcze czuwa
            if (d.Proby >= 2 || !Wybierz(p, d)) Zasnij(p, d, null);          // po dwoch porazkach: tu, gdzie stoi
        }

        void Dotarl(IPet p, DrogaSnu d)
        {
            spac.Remove(p);
            var m = d.M; var t = Of(p); var xp = p as XmlPet;
            var hut = m.Cel as Hut; var bunk = m.Cel as Bunk; var sofa = m.Cel as Kanapa;
            if (hut != null)
            {
                hut.Passage();
                if (xp != null && Math.Abs(p.CX - hut.CX) >= hut.DoorHalf) xp.SnapTo(hut.CX);
                p.Doze();
                if (p.Sleeping) { Po(p, d); Social.Log("spi w domku: " + t.Name); } else Ponow(p, d, "nie zasnal");
                return;
            }
            if (bunk != null)
            {
                if (bunk.Take(p, t.Baby)) { Po(p, d); return; }
                Ponow(p, d, "lozko zajete"); return;
            }
            if (sofa != null)
            {
                if (sofa.Siadz(p, "sofa_nap", 0)) { p.Doze(); Po(p, d); Social.Log("drzemie na kanapie: " + t.Name); return; }
                Ponow(p, d, "kanapa zajeta"); return;
            }
            if (m.Przy != null && m.Przy.CX != p.CX) p.FaceTo(Math.Sign(m.Przy.CX - p.CX));
            Zasnij(p, d, m);                                                   // kocyk bierze spiocha sam (PropsTick)
        }

        bool Zasnij(IPet p, DrogaSnu d, MiejsceSnu m)
        {
            if (!ZasnijJesliWolno(p))                                         // zajete miejsce: odejdzie kawalek i zasnie tam
            {
                if (!szukaSnu.Contains(p) && !p.Sleeping) Of(p).Tired = 0.5;      // zwierzak bez animacji snu - po prostu odpoczal
                return false;
            }
            Po(p, d);
            Social.Log("doszedl i zasypia (" + (m != null ? m.Opis : "tu, gdzie stoi") + "): " + Of(p).Name + " (" + d.Powod + ")");
            return true;
        }

        void Po(IPet p, DrogaSnu d)
        {
            EmoteBubble.Show(p, "zzz");
            if (d.Tryb == Sen.Leniwy && d.Powod == "nuda") zNudow.Add(p);
        }

        // test (--spanie-test [domek]): lozko i kocyk (i gotowy domek), zmeczone zwierzaki - kto gdzie zasypia
        public void TestSpania(bool domek)
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            foreach (var o in Prop.All.ToList()) if (o is Bunk || o is Blanket || o is Hut || o is Kanapa) o.Close();
            PlaceProp("lozko", wa.Left + wa.Width / 5);
            PlaceProp("kocyk", wa.Left + wa.Width * 4 / 5);
            if (domek) { var h = PlaceProp("domek", wa.Left + wa.Width / 2) as Hut; if (h != null) { h.Stage = Hut.Steps.Length; h.Redraw(); } }
            Later(4000, () =>
            {
                foreach (var q in World.Pets().ToList()) if (q.Alive) { Of(q).Tired = 1; if (!q.Sleeping && q.Free) IdzSpac(q, Sen.Zwykly, "test"); }
            });
            Later(45000, () =>
            {
                foreach (var q in World.Pets().ToList())
                    Social.Log("SPANIE-TEST " + Of(q).Name + ": " + (CoRobi(q) ?? "-") + " x=" + q.CX + (spac.ContainsKey(q) ? " (w drodze)" : ""));
            });
        }
    }
}
