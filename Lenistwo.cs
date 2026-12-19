// Lenistwo: zwierzaki nie musza byc ciagle w ruchu. Co jakis czas zwierzak siada albo kladzie sie na 0,5-4 minuty,
// patrzy przed siebie, oddycha, myje sie, dzierga, grzeje lapki - a obok przyjaciela rozmawia na siedzaco.
// W tym czasie drobne zachowania (chodzenie za kims, spotkania, zaproszenia, wlasny lancuch animacji z XML) go nie ruszaja
// (XmlPet.Hold: Free == false). Podnosza go tylko wazne rzeczy: przeciagniecie, glod, pragnienie, zimno, brud, huk, sen.
// Ten sam mechanizm trzyma tanczacych przy muzyce (sesja tanca zamiast przelaczania co uderzenie rytmu).
using System;
using System.Collections.Generic;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        class Lenie
        {
            public string Pose;          // null = jeszcze idzie do kolegi
            public string Extra;         // krotka spokojna czynnosc w trakcie (oddech, mycie, dzierganie...)
            public int Until, NextExtra, ExtraEnd, Started, Fixed, Chat;
            public IPet Kolega;
            public string Why;
            public bool Spacer; public int Dir, NextStep, Steps;
            public Prop Cel; public int CelDo;                  // spacer do przedmiotu: choinka, roslina, ognisko, domek...    // spokojny spacer: krok - przystanek - krok
        }
        readonly Dictionary<IPet, Lenie> lenie = new Dictionary<IPet, Lenie>();
        readonly Dictionary<IPet, int> nextLaze = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, int> danceUntil = new Dictionary<IPet, int>(), danceNext = new Dictionary<IPet, int>();
        bool lenieHooked;
        bool Zarezerwuj(IPet a, IPet b, int now) { ostatniCalus[a] = ostatniCalus[b] = now; return true; }
        readonly Dictionary<IPet, int> ostatniCalus = new Dictionary<IPet, int>();

        public bool Leni(IPet p) { return lenie.ContainsKey(p); }
        bool Tanczy(IPet p) { int u; return danceUntil.TryGetValue(p, out u) && Environment.TickCount - u < 0; }

        static readonly string[] Ruch = { "walk", "run", "n24_launch", "n24_turn", "n24_ease", "n24_brake", "dance", "jump", "climb", "turn", "kick", "stomp", "fall" };
        static bool WRuchu(string a) { a = (a ?? "").Trim().ToLowerInvariant(); return Ruch.Any(r => a.StartsWith(r)); }

        double Lenistwo(Traits t)
        {
            double l = 0.2 + t.Tired * 0.6 + (1 - t.Energy) * 0.25 - t.Playful * 0.15 + (Night ? 0.15 : 0);
            return Math.Max(0.15, Math.Min(0.95, l));
        }

        bool PilnePotrzeby(IPet p, Traits t)
        {
            double th; thirst.TryGetValue(p, out th);
            return t.Hunger >= ProgGlodu || th >= ProgPragnienia || t.Dirty > ProgBrudu || t.Cold >= ProgZimna;      // te same progi, od ktorych zwierzak sam dziala
        }

        string Poza(XmlPet xp, Traits t)
        {
            if (t.Tired > 0.55 && xp.Has("lie") && rnd.Next(100) < 70) return "lie";
            int r = rnd.Next(100);
            if (r < 55 && xp.Has("sit")) return "sit";
            if (r < 70 && xp.Has("lie")) return "lie";
            if (r < 85 && xp.Has("look")) return "look";
            return xp.Has("sit") ? "sit" : xp.Has("idle") ? "idle" : null;
        }

        // spokojne dodatki w trakcie lenienia: tylko te, ktore zwierzak ma narysowane
        string Dodatek(XmlPet xp, Traits t, Lenie L)
        {
            var l = new List<string>();
            if (t.Cold > 0.3) l.Add(PrzyOgniu(xp) ? "warm_paws" : "shiver");
            l.Add("breathe_idle"); l.Add("breathe_idle");
            l.Add("groom_self"); l.Add("tailwag"); l.Add("look");
            if (L.Pose == "sit") { l.Add("knit"); if (t.Curious > 0.55 || t.Playful > 0.6) l.Add("hammer"); }
            l.Add("yawn");
            var ok = l.Where(xp.Has).ToList();
            return ok.Count == 0 ? null : ok[rnd.Next(ok.Count)];
        }

        void LenistwoTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!lenieHooked) { lenieHooked = true; Fireworks.Burst += (x, y) => { foreach (var p in lenie.Keys.ToList()) WstanZLenienia(p, "huk", false); }; }
            foreach (var p in lenie.Keys.Where(k => !k.Alive).ToList()) lenie.Remove(p);
            foreach (var p in danceUntil.Keys.Where(k => !k.Alive).ToList()) { danceUntil.Remove(p); danceNext.Remove(p); }

            CiszaPrzyLozku(all, now);
            foreach (var p in all)
            {
                var xp = p as XmlPet; if (xp == null) continue;
                var t = Of(p);
                Lenie L;
                if (lenie.TryGetValue(p, out L)) { Prowadz(xp, t, L, all, now); continue; }

                int n;
                if (!nextLaze.TryGetValue(p, out n)) { nextLaze[p] = now + 20000 + rnd.Next(40000); continue; }
                if (now - n < 0) continue;
                if (!p.Free || busy(p) || p.Sleeping || p.Dragged || Following(p) || Tanczy(p) || xp.Veil || xp.CarriedBy != null) { nextLaze[p] = now + 4000; continue; }
                if (PilnePotrzeby(p, t) || (t.Tired > ProgSennosci && MaLegowisko(p)) || Prowadzony(p)) { nextLaze[p] = now + 20000; continue; }      // senny z legowiskiem idzie spac; bez niego moze odpoczac lezac
                if (PrzySpiacym(p) != null) { nextLaze[p] = now + 5000; continue; }                    // przy lozku ze spiacym nie siada
                double lz = Lenistwo(t);
                if (rnd.NextDouble() > lz)
                {
                    if (rnd.Next(100) < 65) { ZacznijSpacer(xp, t, now); continue; }                    // spokojny spacer zamiast biegania
                    nextLaze[p] = now + 15000 + rnd.Next(25000); continue;                              // tym razem cos porobi
                }

                int dur = (int)((20000 + rnd.Next(60000)) * (0.6 + lz));                               // ok. 15 s - 2 min
                IPet kolega = null;
                if (rnd.Next(100) < 55)
                    kolega = all.Where(o => o != p && o is XmlPet && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < 450 && Affinity(p, o) > 0.15 && !o.Sleeping
                                            && (lenie.ContainsKey(o) && lenie[o].Pose != null && !lenie[o].Spacer && lenie[o].Kolega == null || o.Free && !busy(o) && !Tanczy(o) && !PilnePotrzeby(o, Of(o))))
                                .OrderByDescending(o => Affinity(p, o) + rnd.NextDouble() * 0.3).FirstOrDefault();
                ZacznijLenic(xp, t, dur, kolega, kolega != null ? "z " + Of(kolega).Name : "sam", now);
            }
        }

        void ZacznijLenic(XmlPet xp, Traits t, int dur, IPet kolega, string why, int now, string poza = null)
        {
            var L = new Lenie { Until = now + dur, Started = now, Kolega = kolega, Why = why, NextExtra = now + 15000 + rnd.Next(20000) };
            lenie[xp] = L;
            xp.Hold(dur + 2000);
            if (kolega != null && Math.Abs(kolega.CX - ((IPet)xp).CX) > ((IPet)xp).BodyWidth * 1.5)
            {
                L.Pose = null; L.Fixed = now; L.Chat = now + 12000;                 // najpierw podchodzi (najwyzej 12 s)
                xp.WalkTowards(Math.Sign(kolega.CX - ((IPet)xp).CX));
                Social.Log("lenistwo: " + t.Name + " idzie posiedziec " + why);
                return;
            }
            Usiadz(xp, t, L, now, poza);
        }

        void ZacznijSpacer(XmlPet xp, Traits t, int now)
        {
            int dur = 15000 + rnd.Next(25000);
            var L = new Lenie { Spacer = true, Pose = "spacer", Until = now + dur, Started = now, Why = "spacer", NextStep = now, Steps = 0, Dir = rnd.Next(2) == 0 ? -1 : 1 };
            lenie[xp] = L;
            xp.Hold(dur + 2000);
            IPet ip = xp;
            if (rnd.Next(100) < 55)
            {
                var cele = Prop.All.Where(o => !o.IsDisposed && Ogladane.Contains(o.Kind) && !(o is Bunk && Spi((Bunk)o)) && Math.Abs(o.Bottom - ip.Feet) <= 12 && Math.Abs(o.CX - ip.CX) > 60 && Math.Abs(o.CX - ip.CX) < 1400).ToList();
                if (cele.Count > 0)
                {
                    L.Cel = cele[rnd.Next(cele.Count)]; L.CelDo = now + 20000;
                    L.Until = Math.Max(L.Until, now + 30000); xp.Hold(L.Until - now + 2000);
                    Social.Log("lenistwo: " + t.Name + " idzie obejrzec " + L.Cel.Kind);
                    return;
                }
            }
            Social.Log("lenistwo: " + t.Name + " idzie na spacer na " + dur / 1000 + " s");
        }

        void Spaceruj(XmlPet xp, Traits t, Lenie L, int now)
        {
            IPet ip = xp;
            if (WRuchu(xp.AnimName) && xp.AnimName.StartsWith("run")) xp.WalkTowards(L.Dir);    // na spacerze sie nie biega
            if (L.Steps % 2 == 1 && L.Cel == null && now - L.NextStep < 0 && WRuchu(xp.AnimName)) xp.ProwadzRuch();   // krok trwa: XML nie przerywa chodu
            if (now - L.NextStep < 0) return;
            if (L.Cel != null) { DoCelu(xp, t, L, now); return; }
            var scr = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(ip.CX, ip.Feet)).WorkingArea;
            if (ip.CX < scr.Left + 150) L.Dir = 1; else if (ip.CX > scr.Right - 150) L.Dir = -1;
            if (L.Steps % 2 == 0)
            {
                if (rnd.Next(100) < 10) L.Dir = -L.Dir;                                           // czasem zawraca
                xp.WalkTowards(L.Dir);
                L.NextStep = now + 5000 + rnd.Next(7000);                                         // dluzsze kroki, mniej szarpania
            }
            else
            {
                string stop = xp.Has("look") && rnd.Next(100) < 60 ? "look" : xp.Has("idle") ? "idle" : "look";
                if (t.Curious > 0.5 && xp.Has("sniff") && rnd.Next(100) < 30) stop = "sniff";
                int ms = 3000 + rnd.Next(4000);
                xp.PlayFor(stop, ms);
                L.NextStep = now + ms;
            }
            L.Steps++;
        }

        // ------------------------------------------------- cisza przy lozku: nie przeszkadzac spiacym
        static bool Spi(Bunk b) { return b.AnySleeper; }
        Bunk PrzySpiacym(IPet p)
        {
            foreach (var b in Prop.All.OfType<Bunk>())
                if (!b.IsDisposed && Spi(b) && !b.Holds(p) && Math.Abs(((Prop)b).Bottom - p.Feet) <= 12 && Math.Abs(b.CX - p.CX) < b.PixW / 2 + p.BodyWidth * 0.6) return b;
            return null;
        }
        readonly Dictionary<IPet, int> ciszaAt = new Dictionary<IPet, int>();
        void CiszaPrzyLozku(List<IPet> all, int now)
        {
            foreach (var p in all)
            {
                var xp = p as XmlPet;
                if (xp == null || p.Sleeping || p.Dragged || xp.Veil || xp.CarriedBy != null || !xp.Grounded || Prowadzony(p)) continue;     // je, pije, idzie gdzies - nie przeganiamy
                var t = Of(p);
                var b = PrzySpiacym(p);
                if (b == null) continue;
                if (t.Tired > ProgSennosci || t.Cold > 0.4 && b.FreeFor(p, t.Baby)) continue;        // sam chce spac (albo jest mu zimno) - zajmie wolne miejsce
                if (WRuchu(xp.AnimName)) continue;                                            // tylko przechodzi obok - nie zawracamy go
                int c; if (ciszaAt.TryGetValue(p, out c) && now - c < 60000) continue;        // po odejsciu minute spokoju
                ciszaAt[p] = now;
                Lenie L;
                if (lenie.TryGetValue(p, out L)) { if (L.Spacer) L.Dir = Math.Sign(p.CX - b.CX) == 0 ? 1 : Math.Sign(p.CX - b.CX); else { WstanZLenienia(p, "ktos spi obok", false); } }
                if (!p.Free && !lenie.ContainsKey(p)) continue;                              // scena (kapiel itp.) - nie ruszamy
                int d = Math.Sign(p.CX - b.CX); if (d == 0) d = rnd.Next(2) == 0 ? -1 : 1;
                var wa = System.Windows.Forms.Screen.FromPoint(new System.Drawing.Point(p.CX, p.Feet - 1)).WorkingArea;
                if (b.CX - b.PixW / 2 - wa.Left < p.BodyWidth * 2) d = 1; else if (wa.Right - (b.CX + b.PixW / 2) < p.BodyWidth * 2) d = -1;
                xp.WalkTowards(d);
                Social.Log("cisza: " + t.Name + " odchodzi od lozka, zeby nie budzic spiacych");
            }
        }

        static readonly string[] Ogladane = { "choinka", "roślina", "ognisko", "domek", "bączek", "skrzynia", "handlarz", "kocyk", "lozko", "lozko1", "lozko3", "balia" };

        // idzie do przedmiotu i przez chwile sie nim zajmuje
        void DoCelu(XmlPet xp, Traits t, Lenie L, int now)
        {
            IPet ip = xp; var c = L.Cel;
            if (c.IsDisposed || now - L.CelDo >= 0) { L.Cel = null; return; }
            int dx = c.CX - ip.CX;
            if (Math.Abs(dx) > c.PixW / 2 + ip.BodyWidth * 0.5)
            {
                if (!WRuchu(xp.AnimName) || xp.AnimName.StartsWith("run")) xp.WalkTowards(Math.Sign(dx));
                L.NextStep = now + 400;
                return;
            }
            xp.FaceTo(Math.Sign(dx) == 0 ? 1 : Math.Sign(dx));
            string a = "look", bub = "dots", co = "oglada";
            switch (c.Kind)
            {
                case "choinka": bub = rnd.Next(2) == 0 ? "star" : "heart"; co = "podziwia choinke"; if (xp.Has("wave") && rnd.Next(100) < 30) a = "wave"; break;
                case "roślina": bub = "heart"; co = "oglada roslinke";
                    if (xp.Has("water") && rnd.Next(100) < 35) { a = "water"; co = "podlewa roslinke"; } else if (xp.Has("sniff")) { a = "sniff"; co = "wacha roslinke"; } break;
                case "ognisko": a = xp.Has("warm_paws") ? "warm_paws" : xp.Has("sit") ? "sit" : "look"; bub = "heart"; co = "grzeje sie przy ognisku"; break;
                case "domek": bub = "note"; co = "zaglada do domku"; break;
                case "bączek": bub = "dots"; co = "przyglada sie baczkowi"; break;
                case "skrzynia": case "handlarz": bub = "dots"; co = "zaglada do " + c.Kind; if (xp.Has("sniff")) a = "sniff"; break;
                default: co = "oglada " + c.Kind; break;
            }
            if (!xp.Has(a)) a = xp.Has("look") ? "look" : "idle";
            int ms = 4000 + rnd.Next(6000);
            xp.PlayFor(a, ms);
            Later(600, () => { if (xp.Alive) EmoteBubble.Show(xp, bub); });
            Social.Log("lenistwo: " + t.Name + " " + co);
            L.Cel = null; L.Steps = 1;                                // potem zwykly spacer: przystanek juz byl
            L.NextStep = now + ms;
            L.Until = Math.Max(L.Until, now + ms + 6000);
            xp.Hold(L.Until - now + 2000);
        }

        void Usiadz(XmlPet xp, Traits t, Lenie L, int now, string poza = null)
        {
            L.Pose = poza != null && xp.Has(poza) ? poza : Poza(xp, t);
            if (L.Pose == null) { lenie.Remove(xp); xp.Hold(0); return; }
            if (L.Kolega != null) xp.FaceTo(Math.Sign(L.Kolega.CX - ((IPet)xp).CX));
            xp.PlayFor(L.Pose, Math.Max(1000, L.Until - now));
            L.Fixed = now;
            L.Chat = now + 4000 + rnd.Next(6000);
            Social.Log("lenistwo: " + t.Name + " " + (L.Pose == "lie" ? "kladzie sie" : L.Pose == "sit" ? "siada" : "stoi i patrzy") + " na " + (L.Until - now) / 1000 + " s (" + L.Why + ")");

            // kolega siada naprzeciwko (jesli sam jeszcze nie odpoczywa)
            var k = L.Kolega as XmlPet;
            if (k != null && !lenie.ContainsKey(k) && k.Free && !k.Sleeping)
            {
                var kl = new Lenie { Until = L.Until + rnd.Next(-15000, 15000), Started = now, Kolega = xp, Why = "z " + t.Name, NextExtra = now + 20000 + rnd.Next(20000) };
                lenie[k] = kl;
                k.Hold(Math.Max(1000, kl.Until - now) + 2000);
                Usiadz(k, Of(k), kl, now, L.Pose == "look" ? "sit" : null);
                kl.Chat = int.MaxValue;                                         // rozmowe zaczyna ten, kto przyszedl
            }
            else if (k != null && lenie.ContainsKey(k) && lenie[k].Kolega == null) lenie[k].Kolega = xp;
        }

        void Prowadz(XmlPet xp, Traits t, Lenie L, List<IPet> all, int now)
        {
            if (xp.Dragged || xp.CarriedBy != null || xp.Veil) { WstanZLenienia(xp, "przerwane", false); return; }
            if (xp.Sleeping) { lenie.Remove(xp); xp.Hold(0); Social.Log("lenistwo: " + t.Name + " zasnal"); return; }
            if (t.Tired >= 1 || (t.Tired > ProgSennosci && MaLegowisko(xp)))                      // spac: wspolny wybor miejsca (Spanie.cs)
            {
                WstanZLenienia(xp, "zmeczony, idzie spac", false);
                Later(400, () => { if (xp.Alive && !xp.Sleeping) IdzSpac(xp, t.Tired >= 1 ? Sen.Zwykly : Sen.Wczesny, "z lenienia"); });
                return;
            }
            if (PilnePotrzeby(xp, t) || Apple.All.Any(a => !a.IsDisposed && a.Landed && a.EatenBy == null && Math.Abs(a.CX - ((IPet)xp).CX) < 400 && t.Hunger > 0.3))
            { WstanZLenienia(xp, "potrzeba", false); return; }
            if (now - L.Until >= 0) { WstanZLenienia(xp, "koniec", true); return; }
            if (L.Spacer) { Spaceruj(xp, t, L, now); return; }

            if (L.Pose == null)                                                   // podchodzi do kolegi
            {
                var k = L.Kolega;
                bool blisko = k != null && k.Alive && Math.Abs(((IPet)k).CX - ((IPet)xp).CX) <= ((IPet)xp).BodyWidth * 1.4;
                if (blisko || k == null || !k.Alive || now - L.Chat >= 0) { if (!blisko) L.Kolega = null; Usiadz(xp, t, L, now); return; }
                if (!WRuchu(xp.AnimName) && now - L.Fixed > 1500) { L.Fixed = now; xp.WalkTowards(Math.Sign(((IPet)k).CX - ((IPet)xp).CX)); }
                return;
            }

            // ktos (XML, inne zachowanie) poderwal zwierzaka do ruchu: wraca do pozy
            if (L.Extra == null && WRuchu(xp.AnimName) && now - L.Fixed > 1200)
            {
                L.Fixed = now;
                xp.PlayFor(L.Pose, Math.Max(1000, L.Until - now));
            }

            // krotka spokojna czynnosc i powrot do pozy
            if (L.Extra != null && now - L.ExtraEnd >= 0)
            {
                L.Extra = null; L.Fixed = now;
                xp.PlayFor(L.Pose, Math.Max(1000, L.Until - now));
            }
            else if (L.Extra == null && now - L.NextExtra >= 0)
            {
                L.NextExtra = now + 20000 + rnd.Next(30000);
                string d = Dodatek(xp, t, L);
                if (d != null && d != L.Pose)
                {
                    int ms = d == "knit" || d == "hammer" ? 7000 + rnd.Next(6000) : 3000 + rnd.Next(3000);
                    L.Extra = d; L.ExtraEnd = now + ms;
                    xp.PlayFor(d, ms);
                    Social.Log("lenistwo: " + t.Name + " " + d);
                }
            }

            // rozmowa na siedzaco z kolega obok
            var kol = L.Kolega;
            if (kol != null && L.Extra == null && now - L.Chat >= 0)
            {
                L.Chat = now + 25000 + rnd.Next(35000);
                Lenie KL;
                if (kol.Alive && lenie.TryGetValue(kol, out KL) && KL.Pose != null && Math.Abs(kol.CX - ((IPet)xp).CX) <= ((IPet)xp).BodyWidth * 2)
                {
                    xp.FaceTo(Math.Sign(kol.CX - ((IPet)xp).CX)); kol.FaceTo(Math.Sign(((IPet)xp).CX - kol.CX));
                    if (RozmowaNaSiedzaco(xp, kol, all, now)) Social.Log("lenistwo: rozmowa na siedzaco " + t.Name + " + " + Of(kol).Name);
                    else Pogawedka(xp, kol as XmlPet, L, KL, now);
                }
            }
        }

        // rozmowa bez slow (dusza wylaczona albo mowa jeszcze nie gotowa): na zmiane "mowia", dymki, czasem calus
        void Pogawedka(XmlPet a, XmlPet b, Lenie La, Lenie Lb, int now)
        {
            if (b == null) return;
            if (a.Has("talk")) { La.Extra = "talk"; La.ExtraEnd = now + 2500; a.PlayFor("talk", 2500); }
            EmoteBubble.Show(a, rnd.Next(100) < 50 ? "note" : "dots");
            var aa = a; var bb = b;
            Later(2800, () =>
            {
                if (!bb.Alive || !lenie.ContainsKey(bb)) return;
                var Lb2 = lenie[bb];
                if (bb.Has("talk") && Lb2.Pose != null && Lb2.Extra == null) { Lb2.Extra = "talk"; Lb2.ExtraEnd = Environment.TickCount + 2500; bb.PlayFor("talk", 2500); }
                EmoteBubble.Show(bb, rnd.Next(100) < 60 ? "heart" : "note");
            });
            int ka, kb; ostatniCalus.TryGetValue(a, out ka); ostatniCalus.TryGetValue(b, out kb);
            bool wolno = (ka == 0 || now - ka > 300000) && (kb == 0 || now - kb > 300000);     // najwyzej jeden calus na 5 minut
            if (wolno && Affinity(a, b) > 0.5 && rnd.Next(100) < 10 && a.Has("kiss_give") && b.Has("kiss_get") && Zarezerwuj(a, b, now))
                Later(5800, () =>
                {
                    if (!aa.Alive || !bb.Alive || !lenie.ContainsKey(aa) || !lenie.ContainsKey(bb)) return;
                    int t2 = Environment.TickCount;
                    ostatniCalus[aa] = ostatniCalus[bb] = t2;
                    var L1 = lenie[aa]; var L2 = lenie[bb];
                    L1.Extra = "kiss_give"; L1.ExtraEnd = t2 + 2600; aa.PlayFor("kiss_give", 2600);
                    L2.Extra = "kiss_get"; L2.ExtraEnd = t2 + 2600; bb.PlayFor("kiss_get", 2600);
                    EmoteBubble.Show(bb, "blush");
                    Bond(aa, bb, 0.03);
                    Social.Log("lenistwo: calus " + Of(aa).Name + " -> " + Of(bb).Name);
                });
            Bond(a, b, 0.01);
            Social.Log("lenistwo: pogawedka " + Of(a).Name + " + " + Of(b).Name);
        }

        void WstanZLenienia(IPet p, string why, bool spokojnie)
        {
            Lenie L;
            if (!lenie.TryGetValue(p, out L)) return;
            lenie.Remove(p);
            var xp = p as XmlPet;
            if (xp != null) { xp.Hold(0); if (spokojnie && xp.Alive && !xp.Sleeping && !xp.Dragged && xp.Has("idle")) xp.Play("idle"); }
            var t = Of(p);
            double lz = Lenistwo(t);
            nextLaze[p] = Environment.TickCount + (L.Spacer ? 3000 + rnd.Next(8000) : (int)((20000 + rnd.Next(40000)) * (1.4 - lz)));      // potem chwila aktywnosci
            Social.Log("lenistwo: " + t.Name + " wstaje (" + why + ") po " + (Environment.TickCount - L.Started) / 1000 + " s");
        }

        // ------------------------------------------------- muzyka: sesje tanca i sluchanie na siedzaco
        // Zamiast "taniec na kazde uderzenie rytmu" kazdy zwierzak wybiera na 20-60 s: tanczy (bez przerw) albo siada i slucha.
        void MuzykaSesje(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var p in all)
            {
                var xp = p as XmlPet; if (xp == null || p.Sleeping || Lullaby) continue;
                int u;
                if (danceUntil.TryGetValue(p, out u))
                {
                    if (now - u < 0 && Of(p).Tired <= ProgSennosci && !PilnePotrzeby(p, Of(p))) continue;     // zmeczony albo glodny konczy taniec
                    danceUntil.Remove(p); xp.Hold(0);
                    danceNext[p] = now + 8000 + rnd.Next(20000);
                    if (xp.Has("idle")) xp.Play("idle");
                    continue;
                }
                int nx; if (danceNext.TryGetValue(p, out nx) && now - nx < 0) continue;
                if (!p.Free || busy(p) || lenie.ContainsKey(p) || p.Dragged) continue;
                var t = Of(p);
                if (t.Tired > ProgSennosci || PilnePotrzeby(p, t)) continue;
                double groove = 0.1 + t.Playful * 0.4 + t.Energy * 0.3 - t.Tired * 0.4 + (FavSongPlaying(t) ? 0.4 : 0);
                if (rnd.NextDouble() < groove && xp.Has("dance"))
                {
                    int dur = 20000 + rnd.Next(40000);
                    danceUntil[p] = now + dur;
                    xp.Hold(dur);
                    xp.PlayFor("dance", dur);
                    Social.Log("muzyka: " + t.Name + " tanczy " + dur / 1000 + " s");
                }
                else
                {
                    danceNext[p] = now + 30000 + rnd.Next(40000);
                    if (rnd.Next(100) < 50) ZacznijLenic(xp, t, 20000 + rnd.Next(25000), null, "slucha muzyki", now, "sit"); else ZacznijSpacer(xp, t, now);
                }
            }
        }

        void MuzykaKoniec()
        {
            foreach (var p in danceUntil.Keys.ToList()) { var xp = p as XmlPet; if (xp != null && xp.Alive) { xp.Hold(0); if (xp.Has("idle")) xp.Play("idle"); } }
            danceUntil.Clear(); danceNext.Clear();
        }

        // tanczacy na uderzenie rytmu: wraca do tanca, gdy cos go wybilo; co jakis czas zwrot (bez restartu animacji co uderzenie)
        void MuzykaRytm(List<IPet> all)
        {
            foreach (var p in all)
            {
                var xp = p as XmlPet; if (xp == null || !Tanczy(p) || p.Sleeping || p.Dragged) continue;
                var t = Of(p);
                if (RobotMusic) { if (beatNo % 4 == 3) { if (!p.Play("stomp")) p.Bop(); } else if (xp.AnimName != "dance") xp.PlayFor("dance", 4000); else p.FaceTo(beatNo % 2 == 0 ? 1 : -1); }
                else if (xp.AnimName != "dance") { int u; danceUntil.TryGetValue(p, out u); xp.PlayFor("dance", Math.Max(1000, u - Environment.TickCount)); }
                else if (beatNo % 16 == 0) p.FaceTo(-p.Facing);
                Note(p, "dance");
                if (rnd.Next(100) < 1) EmoteBubble.Show(p, "note");
                t.Tired = Math.Min(1, t.Tired + 0.002);
                Cheer(p, 0.005);
            }
        }
    }
}
