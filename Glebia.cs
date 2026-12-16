// Przed czy za przedmiotem: kazdy zwierzak, wchodzac na choinke, skrzynie, rosline, domek, ognisko, miske albo balie,
// sam wybiera, czy przejdzie przed nia, czy za nia (charakter, nawyk, sytuacja), i wie, po ktorej stronie jest.
// Okna sa ustawiane wzgledem siebie (z-order), wiec wybor jest widoczny na ekranie.
using System;
using System.Collections.Generic;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        public class Strona { public Prop Przedmiot; public bool Za; public int Od; public string Powod; }
        readonly Dictionary<IPet, Strona> strony = new Dictionary<IPet, Strona>();
        readonly Dictionary<string, bool> nawyk = new Dictionary<string, bool>();      // "imie|rodzaj" -> ostatnio za
        int glebiaAt = Environment.TickCount, strachAt = unchecked(Environment.TickCount-20000), logGlebiaAt = Environment.TickCount;
        bool glebiaHooked;

        // co zwierzak wie o swoim polozeniu
        public Strona StronaOf(IPet p) { Strona s; return strony.TryGetValue(p, out s) && s.Przedmiot != null && !s.Przedmiot.IsDisposed ? s : null; }
        public bool Schowany(IPet p) { var s = StronaOf(p); return s != null && s.Za && Duzy(s.Przedmiot) && Zaslania(p, s.Przedmiot) > 0.6; }

        static bool Duzy(Prop o) { return o is Tree || o is Hut || o is Chest || o is Plant; }
        static bool Warstwowy(Prop o) { return Duzy(o) || o is Bunk || o is Fire || o is Bowl || o is WaterBowl || o is Tub || o is Mebel || o is Keepsake; }
        static string Nazwa(Prop o)
        {
            if (o is Tree) return "choinką"; if (o is Hut) return "domkiem"; if (o is Chest) return "skrzynią"; if (o is Plant) return "roślinką";
            if (o is Fire) return "ogniskiem"; if (o is Bowl) return "miską"; if (o is WaterBowl) return "miską z wodą"; if (o is Tub) return "balią";
            if (o is Krzeslo) return "krzesłem"; if (o is Stol) return "stołem"; if (o is Kanapa) return "kanapą"; if (o is Keepsake) return "pamiątką"; return o.Kind;
        }
        // jaka czesc szerokosci zwierzaka nachodzi na przedmiot
        static double Zaslania(IPet p, Prop o)
        {
            int pl = p.CX - p.BodyWidth / 2, pr = p.CX + p.BodyWidth / 2, ol = o.CX - o.PixW / 2, or = o.CX + o.PixW / 2;
            int ov = Math.Min(pr, or) - Math.Max(pl, ol);
            return ov <= 0 ? 0 : ov / (double)Math.Max(1, p.BodyWidth);
        }

        bool Wybierz(IPet p, Prop o, out string powod)
        {
            var t = Of(p); var xp = p as XmlPet; string an = xp != null ? xp.AnimName : "";
            // sytuacje maja pierwszenstwo przed charakterem
            if (p.Dragged) { powod = "niesiony przez człowieka"; return false; }
            if (o is Bowl && (an == "eat" || an.StartsWith("eat"))) { powod = "je z miski"; return true; }
            if (o is WaterBowl && (an == "drink" || an.StartsWith("eat"))) { powod = "pije z miski"; return true; }
            if (o is Bowl || o is WaterBowl) { powod = "przy misce: z przodu (za miską tylko przy jedzeniu)"; return false; }
            if (o is Fire && t.Cold > 0.4) { powod = "grzeje się przy ognisku"; return false; }
            if (o is Bunk) { powod = "łóżko: zawsze z przodu"; return false; }
            if (o is Mebel) { powod = "mebel: zawsze z przodu"; return false; }                // za kanapa, stolem czy krzeslem zwierzaka prawie nie widac
            if (o is Keepsake) { powod = "pamiątka: leży na ziemi, przechodzi przed nią"; return false; }                   // za lozkiem zwierzaka nie widac (spiacych rysuje samo lozko)
            if (Leni(p)) { powod = "odpoczywa: siedzi z przodu"; return false; }
            if (Duzy(o) && Environment.TickCount - strachAt < 20000 && t.Brave < 0.6) { powod = "chowa się ze strachu"; return true; }
            if (Duzy(o) && t.Baby) { powod = "maluch zagląda za " + Nazwa(o); return frnd.Next(100) < 65; }
            // nawyk: zwierzak zwykle wybiera tak jak poprzednio przy takim przedmiocie
            bool was; string key = t.Name + "|" + o.Kind;
            if (nawyk.TryGetValue(key, out was) && frnd.Next(100) < 50) { powod = was ? "jak zwykle, za" : "jak zwykle, przed"; return was; }
            // charakter: niesmiale i ciekawskie zagladaja za, smiale i towarzyskie ida przodem
            double za = 0.45 + (0.5 - t.Brave) * 0.5 + (t.Curious - 0.5) * 0.3 - (t.Social - 0.5) * 0.3;
            if (o is Fire) za -= 0.15;                         // przy ogniu raczej z przodu, gdzie cieplo i widac
            bool wybor = frnd.NextDouble() < Math.Max(0.1, Math.Min(0.9, za));
            powod = wybor ? (t.Brave < 0.45 ? "nieśmiało, za" : "z ciekawości, za") : (t.Social > 0.55 ? "żeby go było widać, przed" : "przed");
            return wybor;
        }

        static bool Stoi(XmlPet xp)
        {
            string a = xp.AnimName ?? "";
            return a == "idle" || a == "look" || a == "breathe_idle" || a == "sit" || a == "lie" || a == "sniff" || a == "talk" || a == "wait";
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        // wszystkie wybory zwierzaka: po jednym dla kazdej rzeczy, na ktora nachodzi (strony = glowna, najbardziej zaslaniajaca)
        readonly Dictionary<IPet, Dictionary<Prop, Strona>> wybory = new Dictionary<IPet, Dictionary<Prop, Strona>>();

        void GlebiaTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!glebiaHooked) { glebiaHooked = true; Fireworks.Burst += (x, y) => Strach(x, y); }
            if (now - glebiaAt < 300) return;
            glebiaAt = now;
            var props = Prop.All.Where(o => !o.IsDisposed && o.IsHandleCreated && Warstwowy(o)).ToList();
            // drobiazgi na ziemi (kopczyk, kupka): zwierzak zawsze przechodzi przed nimi
            var drobne = System.Windows.Forms.Application.OpenForms.Cast<System.Windows.Forms.Form>()
                .Where(f => (f is DirtMound || f is Dropping) && !f.IsDisposed && f.IsHandleCreated && f.Visible).ToList();
            var wiezy = new List<Tuple<XmlPet, IntPtr, bool>>();      // zwierzak, okno, true = zwierzak nad oknem
            foreach (var p in all)
            {
                var xp = p as XmlPet;
                if (xp == null || !xp.Alive || !xp.IsHandleCreated) continue;
                // sceny z wlasna kolejnoscia okien: kocyk, kapiel, domek, noszenie, schowany za krzaczkiem
                bool scena = xp.Veil || xp.BathLift != 0 || xp.CarriedBy != null || Prop.All.OfType<Blanket>().Any(b => b.Sleeper == p);
                // kocyk lezy na ziemi: zwierzak (takze ten, ktory na nim spi) jest zawsze nad nim; przykrycie ma osobne okno nad spiacym
                if (!xp.Veil && xp.CarriedBy == null)
                    foreach (var bl in Prop.All.OfType<Blanket>())
                        if (!bl.IsDisposed && bl.IsHandleCreated && (bl.Sleeper == p || (Math.Abs(bl.Bottom - p.Feet) <= 14 && Zaslania(p, bl) > 0)))
                            wiezy.Add(Tuple.Create(xp, bl.Handle, true));
                Dictionary<Prop, Strona> moje;
                if (!wybory.TryGetValue(p, out moje)) wybory[p] = moje = new Dictionary<Prop, Strona>();
                if (scena) { moje.Clear(); strony.Remove(p); continue; }
                var teraz = new List<Prop>(); Prop glowny = null; double best = 0;
                foreach (var o in props)
                {
                    if (Math.Abs(o.Bottom - p.Feet) > 14 && !(p.Dragged && Zaslania(p, o) > 0)) continue;
                    var hut = o as Hut; if (hut != null && (hut.Inside > 0 || hut.Privacy)) continue;
                    var tub = o as Tub; if (tub != null && tub.Bather != null) continue;
                    double z = Zaslania(p, o); if (z <= 0) continue;
                    teraz.Add(o); if (z > best) { best = z; glowny = o; }
                }
                foreach (var o in moje.Keys.Where(o => !teraz.Contains(o)).ToList()) moje.Remove(o);
                foreach (var o in teraz)
                {
                    Strona s;
                    bool nowy = !moje.TryGetValue(o, out s);
                    if (nowy)
                    {
                        string powod; bool za = Wybierz(p, o, out powod);
                        moje[o] = s = new Strona { Przedmiot = o, Za = za, Od = now, Powod = powod };
                        if (!p.Dragged) nawyk[Of(p).Name + "|" + o.Kind] = za;
                        if (o == glowny && now - logGlebiaAt > 4000) { logGlebiaAt = now; Social.Log("przed czy za: " + Of(p).Name + " przechodzi " + (za ? "za " : "przed ") + Nazwa(o) + " (" + powod + ")"); }
                        // wie, ze jest schowany: czasem wyglada zza przedmiotu
                        if (za && o == glowny && Duzy(o) && Zaslania(p, o) > 0.6 && Of(p).Curious > 0.6 && frnd.Next(100) < 25)
                        { var q = p; Later(900, () => { if (q.Alive && Schowany(q)) EmoteBubble.Show(q, "!"); }); }
                    }
                    else
                    {
                        string an = xp.AnimName ?? "";
                        bool je = (o is Bowl && an.StartsWith("eat")) || (o is WaterBowl && (an == "drink" || an.StartsWith("eat")));
                        if (o is Bowl || o is WaterBowl) { if (s.Za != je) { s.Za = je; s.Powod = je ? "je z miski" : "przy misce: z przodu"; } }   // za miska tylko w trakcie jedzenia
                        else if (s.Za)
                        {
                            if (p.Dragged) { s.Za = false; s.Powod = "niesiony przez człowieka"; }
                            else if (Leni(p) || o is Bunk || o is Mebel || o is Keepsake) { s.Za = false; s.Powod = "odpoczywa: siedzi z przodu"; }   // usiadl na dluzej - wychodzi przed przedmiot
                            else if (now - s.Od > 4000 && now - strachAt > 20000 && Stoi(xp)) { s.Za = false; s.Powod = "stał schowany: wychodzi przed"; }
                        }
                    }
                    wiezy.Add(Tuple.Create(xp, o.Handle, !s.Za));
                }
                if (glowny != null) strony[p] = moje[glowny]; else strony.Remove(p);
                foreach (var f in drobne)
                {
                    RECT r; GetWindowRect(f.Handle, out r);
                    int pl = p.CX - p.BodyWidth / 2, pr = p.CX + p.BodyWidth / 2;
                    if (Math.Min(pr, r.R) - Math.Max(pl, r.L) > 0 && Math.Abs(r.B - p.Feet) <= 14) wiezy.Add(Tuple.Create(xp, f.Handle, true));
                }
            }
            foreach (var k in wybory.Keys.Where(k => !k.Alive).ToList()) wybory.Remove(k);
            foreach (var k in strony.Keys.Where(k => !k.Alive).ToList()) strony.Remove(k);
            Uloz(wiezy);
        }

        // poprawia tylko to, co sie nie zgadza: okno rzeczy idzie tuz pod najnizszego zwierzaka, ktory ma byc przed nia,
        // a zwierzaki, ktore maja byc za nia, schodza pod nia (bez przestawiania reszty, wiec dymki zostaja na wierzchu)
        void Uloz(List<Tuple<XmlPet, IntPtr, bool>> wiezy)
        {
            if (wiezy.Count == 0) return;
            var okna = wiezy.GroupBy(w => w.Item2).ToList();
            for (int pass = 0; pass < 6; pass++)
            {
                var idx = new Dictionary<IntPtr, int>(); int n = 0;
                for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero && n < 5000; h = GetWindow(h, 2)) idx[h] = n++;
                bool moved = false;
                foreach (var g in okna)
                {
                    int xi; if (!idx.TryGetValue(g.Key, out xi)) continue;
                    var nad = g.Where(w => w.Item3 && idx.ContainsKey(w.Item1.Handle)).Select(w => w.Item1).ToList();
                    var pod = g.Where(w => !w.Item3 && idx.ContainsKey(w.Item1.Handle)).Select(w => w.Item1).ToList();
                    bool zle = nad.Any(q => idx[q.Handle] > xi) || pod.Any(q => idx[q.Handle] < xi);
                    if (!zle) continue;
                    int cel = xi;
                    if (nad.Count > 0 && nad.Any(q => idx[q.Handle] > xi))
                    {
                        var low = nad.OrderByDescending(q => idx[q.Handle]).First();
                        SetWindowPos(g.Key, low.Handle, 0, 0, 0, 0, 0x13);          // rzecz tuz pod zwierzakiem
                        cel = idx[low.Handle];
                    }
                    foreach (var q in pod.Where(q => idx[q.Handle] <= cel).OrderBy(q => idx[q.Handle]))
                        SetWindowPos(q.Handle, g.Key, 0, 0, 0, 0, 0x13);            // zwierzak tuz pod rzecza
                    moved = true;
                    break;                                                         // kolejnosc sie zmienila: odczyt od nowa
                }
                if (!moved) break;
            }
        }

        // test (--kolejnosc-test): rzeczywista kolejnosc okien - co bylo przed, a co za zwierzakiem, gdy na siebie nachodzily
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetTopWindow(IntPtr h);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern IntPtr GetWindow(IntPtr h, uint cmd);
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
        struct RECT { public int L, T, R, B; }
        static System.Drawing.Rectangle Prost(System.Windows.Forms.Form f) { RECT r; GetWindowRect(f.Handle, out r); return System.Drawing.Rectangle.FromLTRB(r.L, r.T, r.R, r.B); }
        readonly Dictionary<string, int[]> kolejnosc = new Dictionary<string, int[]>();
        readonly Dictionary<string, int[]> zgodnosc = new Dictionary<string, int[]>();
        static string Etykieta(System.Windows.Forms.Form f)
        {
            var o = f as Prop; if (o != null) return "rzecz:" + o.Kind + (o is Hut && ((Hut)o).Inside > 0 ? "(ktos w srodku)" : "");
            return f.GetType().Name;
        }
        public void KolejnoscProbka()
        {
            var order = new List<System.Windows.Forms.Form>();
            for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, 2))
            { var f = System.Windows.Forms.Control.FromHandle(h) as System.Windows.Forms.Form; if (f != null && f.Visible && !f.IsDisposed) order.Add(f); }
            for (int i = 0; i < order.Count; i++)
            {
                var xp = order[i] as XmlPet; if (xp == null || !xp.Alive || xp.Veil) continue;
                IPet ip = xp; int pl = ip.CX - ip.BodyWidth / 2, pr = ip.CX + ip.BodyWidth / 2;
                var pb = Prost(xp);
                for (int j = 0; j < order.Count; j++)
                {
                    var f = order[j]; if (f == xp || f is XmlPet) continue;
                    var b = Prost(f);
                    if (Math.Min(pr, b.Right) - Math.Max(pl, b.Left) <= 4 || Math.Min(pb.Bottom, b.Bottom) - Math.Max(pb.Top, b.Top) <= 4) continue;
                    string key = Etykieta(f); int[] c; if (!kolejnosc.TryGetValue(key, out c)) kolejnosc[key] = c = new int[2];
                    c[i < j ? 0 : 1]++;
                    // zgodnosc z wyborem: rzecz z wyborem zwierzaka albo drobiazg na ziemi (zwierzak zawsze przed nim)
                    bool? chce = null;
                    Dictionary<Prop, Strona> moje; Strona st;
                    if (f is Prop && wybory.TryGetValue(xp, out moje) && moje.TryGetValue((Prop)f, out st)) chce = !st.Za;
                    else if ((f is DirtMound || f is Dropping || f is Blanket) && Math.Abs(b.Bottom - ((IPet)xp).Feet) <= 14) chce = true;
                    if (chce == null) continue;
                    int[] z; if (!zgodnosc.TryGetValue(key, out z)) zgodnosc[key] = z = new int[2];
                    bool jest = i < j;
                    if (jest == chce.Value) z[0]++;
                    else { z[1]++; if (z[1] <= 4) Social.Log("kolejnosc-test: NIEZGODNE " + key + " - " + Of(xp).Name + " chce " + (chce.Value ? "przed" : "za") + ", anim=" + xp.AnimName); }
                }
            }
        }
        public void KolejnoscRaport()
        {
            var widziane = new List<string>();
            for (IntPtr h = GetTopWindow(IntPtr.Zero); h != IntPtr.Zero; h = GetWindow(h, 2))
            { var f = System.Windows.Forms.Control.FromHandle(h) as System.Windows.Forms.Form; if (f != null) widziane.Add(Etykieta(f) + (f.Visible ? "" : "(ukryte)") + "@" + Prost(f)); }
            Social.Log("kolejnosc-test: okna od gory: " + string.Join(" | ", widziane.ToArray()));
            foreach (var kv in zgodnosc.OrderBy(k => k.Key))
                Social.Log("kolejnosc-test: ZGODNOSC " + kv.Key + " zgodne=" + kv.Value[0] + " niezgodne=" + kv.Value[1]);
            foreach (var kv in kolejnosc.OrderBy(k => k.Key))
                Social.Log("kolejnosc-test: " + kv.Key + " zwierzak przed=" + kv.Value[0] + " za=" + kv.Value[1]);
        }

        // huk fajerwerkow: strachliwe zwierzaki biegna schowac sie za najblizszy duzy przedmiot
        void Strach(int x, int y)
        {
            strachAt = Environment.TickCount;
            foreach (var p in World.Pets())
            {
                var t = Of(p); var xp = p as XmlPet;
                if (xp == null || !p.Free || p.Sleeping || t.Brave >= 0.5 || Schowany(p)) continue;
                Prop cel = null; int best = 500;
                foreach (var o in Prop.All)
                    if (!o.IsDisposed && Duzy(o) && Math.Abs(o.Bottom - p.Feet) <= 14 && Math.Abs(o.CX - p.CX) < best) { best = Math.Abs(o.CX - p.CX); cel = o; }
                if (cel == null || frnd.Next(100) > 60) continue;
                int d = Math.Sign(cel.CX - p.CX);
                if (d != 0) p.RunTowards(d);
                var q = xp; var c = cel;
                Later(Math.Min(2500, best * 6 + 300), () =>
                {
                    if (!q.Alive || c.IsDisposed || q.Dragged || !q.Free || q.Veil || q.BathLift != 0 || q.CarriedBy != null) return;   // w kapieli, w lozku albo niesiony zostaje
                    q.SnapTo(c.CX); strony.Remove(q);                      // nastepny tik wybierze "za" (strach)
                    q.Play("sit"); q.Hold(4000);
                    EmoteBubble.Show(q, "sweat");
                    Social.Log("przed czy za: " + Of(q).Name + " chowa się za " + Nazwa(c) + " przed hukiem");
                });
            }
        }
    }
}
