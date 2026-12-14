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
        static bool Warstwowy(Prop o) { return Duzy(o) || o is Bunk || o is Fire || o is Bowl || o is WaterBowl || o is Tub; }
        static string Nazwa(Prop o)
        {
            if (o is Tree) return "choinką"; if (o is Hut) return "domkiem"; if (o is Chest) return "skrzynią"; if (o is Plant) return "roślinką";
            if (o is Fire) return "ogniskiem"; if (o is Bowl) return "miską"; if (o is WaterBowl) return "miską z wodą"; if (o is Tub) return "balią"; return o.Kind;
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
            if (o is Bunk) { powod = "łóżko: zawsze z przodu"; return false; }                   // za lozkiem zwierzaka nie widac (spiacych rysuje samo lozko)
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

        void GlebiaTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!glebiaHooked) { glebiaHooked = true; Fireworks.Burst += (x, y) => Strach(x, y); }
            if (now - glebiaAt < 150) return;
            bool force = now - glebiaAt > 1500;               // co jakis czas ponownie ustaw kolejnosc (inne okna moga ja zmienic)
            glebiaAt = now;
            var props = Prop.All.Where(o => !o.IsDisposed && o.IsHandleCreated && Warstwowy(o)).ToList();
            foreach (var p in all)
            {
                var xp = p as XmlPet;
                if (xp == null || !xp.Alive || !xp.IsHandleCreated) continue;
                Strona s; strony.TryGetValue(p, out s);
                // sceny z wlasna kolejnoscia okien: kocyk, kapiel, domek, noszenie, schowany za krzaczkiem
                bool scena = xp.Veil || xp.BathLift != 0 || xp.CarriedBy != null || Prop.All.OfType<Blanket>().Any(b => b.Sleeper == p);
                Prop na = null; double best = 0;
                if (!scena)
                    foreach (var o in props)
                    {
                        if (Math.Abs(o.Bottom - p.Feet) > 14 && !(p.Dragged && Zaslania(p, o) > 0)) continue;
                        var hut = o as Hut; if (hut != null && (hut.Inside > 0 || hut.Privacy)) continue;
                        var tub = o as Tub; if (tub != null && tub.Bather != null) continue;
                        double z = Zaslania(p, o); if (z > best) { best = z; na = o; }
                    }
                if (na == null) { if (s != null) strony.Remove(p); continue; }
                bool nowy = s == null || s.Przedmiot != na;
                if (nowy)
                {
                    string powod; bool za = Wybierz(p, na, out powod);
                    s = new Strona { Przedmiot = na, Za = za, Od = now, Powod = powod };
                    strony[p] = s;
                    if (!p.Dragged) nawyk[Of(p).Name + "|" + na.Kind] = za;
                    if (now - logGlebiaAt > 4000) { logGlebiaAt = now; Social.Log("przed czy za: " + Of(p).Name + " przechodzi " + (za ? "za " : "przed ") + Nazwa(na) + " (" + powod + ")"); }
                }
                else if (p.Dragged && s.Za) { s.Za = false; s.Powod = "niesiony przez człowieka"; nowy = true; }
                else if (s.Za && (Leni(p) || na is Bunk)) { s.Za = false; s.Powod = "odpoczywa: siedzi z przodu"; nowy = true; }   // usiadl na dluzej - wychodzi przed przedmiot
                else if (s.Za && now - s.Od > 4000 && now - strachAt > 20000 && Stoi(xp)) { s.Za = false; s.Powod = "stał schowany: wychodzi przed"; nowy = true; }
                if (nowy || force)
                {
                    if (s.Za) SetWindowPos(xp.Handle, na.Handle, 0, 0, 0, 0, 0x13);          // zwierzak tuz pod przedmiotem
                    else SetWindowPos(na.Handle, xp.Handle, 0, 0, 0, 0, 0x13);              // przedmiot tuz pod zwierzakiem
                }
                // wie, ze jest schowany: czasem wyglada zza przedmiotu
                if (nowy && s.Za && Duzy(na) && Zaslania(p, na) > 0.6 && Of(p).Curious > 0.6 && frnd.Next(100) < 25)
                { var q = p; Later(900, () => { if (q.Alive && Schowany(q)) EmoteBubble.Show(q, "!"); }); }
            }
            foreach (var k in strony.Keys.Where(k => !k.Alive).ToList()) strony.Remove(k);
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
