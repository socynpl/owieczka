// Rodzina i dotyk: etapy zwiazku (znajomi -> przyjaciele -> zakochani -> para), zaloty (prezenty, serenada),
// zycie pary (spacer we dwoje, siedzenie razem), dyskretna "chwila we dwoje", oczekiwanie na mlode z narodzinami,
// opieka nad mlodym (karmienie, kolysanka, ochrona, patrzenie w dol) oraz dotyk miedzy przyjaciolmi
// (glaskanie, tracanie nosem, nosek w nosek, laskotanie, masaz).
// Animacje wolane po nazwach z projektu (pet_give, tickle_get, lie_belly...); gdy zwierzak ich nie ma, gra gest zastepczy.
// Projekt: czesci/zamowienia/interakcje/*.md

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        public static bool LoveOn = true;        // zakochiwanie sie, zaloty i pary
        public static bool BabiesOn = true;      // mlode (po chwili we dwoje i oczekiwaniu)
        public static int MomentStyle;           // jak pokazac chwile we dwoje
        public static readonly string[] MomentNames = { "Chmurka serduszek nad parą", "Przygaszony ekran z serduszkiem", "Nic nie pokazuj (tylko wpis w dzienniku)", "Trzęsący się krzaczek (widać tylko uszy)", "Zamknięty domek z zawieszką (gdy domek stoi; inaczej krzaczek)" };
        public static int WaitTestMs;            // scena testowa: krotkie oczekiwanie
        public static int WaitMs { get { return WaitTestMs > 0 ? WaitTestMs : Fast ? 40000 : 12 * 60000; } }

        class Expect { public string Mother, Father; public int Until; public bool Slowed; public int NextSign = Environment.TickCount; }

        readonly HashSet<string> couples = new HashSet<string>();
        readonly Dictionary<string, int> wooed = new Dictionary<string, int>();      // ile prezentow / serenad przyjeto
        readonly Dictionary<string, Expect> expecting = new Dictionary<string, Expect>();
        readonly Random frnd = new Random();
        int famAt;

        // zmiana imienia: imie jest kluczem w rodzinie, parach i pamieci, wiec przepisujemy je wszedzie
        public static string CleanName(string n)
        {
            n = new string((n ?? "").Where(c => !char.IsControl(c) && c != '|' && c != '\t').ToArray()).Trim();
            while (n.Contains("  ")) n = n.Replace("  ", " ");
            return n.Length > 20 ? n.Substring(0, 20).Trim() : n;
        }

        public string RenamePet(IPet p, string nn)
        {
            nn = CleanName(nn);
            var t = Of(p); string old = t.Name;
            if (nn.Length == 0) return "Imię nie może być puste.";
            if (nn == old) return null;
            if (traits.Values.Any(x => x != t && x.Name == nn)) return "Jest już zwierzak o imieniu " + nn + ".";
            if (t.Gender == 0) Sex(p);                      // plec ustalona jeszcze ze starego imienia
            t.Name = nn;
            var word = new System.Text.RegularExpressions.Regex(@"(?<![\p{L}\p{N}])" + System.Text.RegularExpressions.Regex.Escape(old) + @"(?![\p{L}\p{N}])");
            foreach (var x in traits.Values) if (!string.IsNullOrEmpty(x.Parents)) x.Parents = word.Replace(x.Parents, nn);
            Func<string, string> pk = k => { var f = k.Split('|'); return f.Length == 2 ? PairKey(f[0] == old ? nn : f[0], f[1] == old ? nn : f[1]) : k; };
            foreach (var k in wooed.Keys.ToList()) { int v = wooed[k]; wooed.Remove(k); wooed[pk(k)] = v; }
            foreach (var k in couples.ToList()) { couples.Remove(k); couples.Add(pk(k)); }
            foreach (var k in expecting.Keys.ToList())
            {
                var e = expecting[k]; if (e.Mother == old) e.Mother = nn; if (e.Father == old) e.Father = nn;
                if (k == old) { expecting.Remove(k); expecting[nn] = e; }
            }
            foreach (var m in minds.Values)
            {
                if (m.Name == old) m.Name = nn;
                foreach (var ep in m.Work.Concat(m.Epi).Concat(m.Auto)) { if (ep.Who == old) ep.Who = nn; if (ep.Whom == old) ep.Whom = nn; }
                Dictionary<string, double> o;
                if (m.Opin.TryGetValue(old, out o)) { m.Opin.Remove(old); m.Opin[nn] = o; }
            }
            Social.Log("zmiana imienia: " + old + " -> " + nn);
            return null;
        }

        static string PairKey(string a, string b) { return string.CompareOrdinal(a, b) < 0 ? a + "|" + b : b + "|" + a; }
        string PairKey(IPet a, IPet b) { return PairKey(Of(a).Name, Of(b).Name); }
        int Sex(IPet p) { var t = Of(p); if (t.Gender == 0) t.Gender = t.Name.Split(' ')[0].EndsWith("a") ? 2 : 1; return t.Gender; }
        IPet PetNamed(List<IPet> all, string n) { return all.FirstOrDefault(p => p.Alive && Of(p).Name == n); }

        // pary maluch -> rodzic wedlug zapisanego pochodzenia (Traits.Parents), nie wedlug tego, za kim maluch akurat chodzi.
        // Z dwojga rodzicow liczy sie ten na tym samym pietrze i blizej.
        List<KeyValuePair<IPet, IPet>> Maluchy(List<IPet> all)
        {
            var l = new List<KeyValuePair<IPet, IPet>>();
            foreach (var kid in all)
            {
                if (!kid.Alive) continue;
                var t = Of(kid);
                if (!t.Baby || string.IsNullOrEmpty(t.Parents)) continue;
                IPet best = null;
                foreach (var n in t.Parents.Split(new[] { " i " }, StringSplitOptions.RemoveEmptyEntries))
                {
                    var par = PetNamed(all, n.Trim());
                    if (par == null || par == kid) continue;
                    if (best == null || (SameLevel(par, kid) && !SameLevel(best, kid)) || (SameLevel(par, kid) == SameLevel(best, kid) && Math.Abs(par.CX - kid.CX) < Math.Abs(best.CX - kid.CX))) best = par;
                }
                if (best != null) l.Add(new KeyValuePair<IPet, IPet>(kid, best));
            }
            return l;
        }
        static T2 Pick<T2>(Random r, params T2[] xs) { return xs[r.Next(xs.Length)]; }

        public bool IsCouple(IPet a, IPet b) { return couples.Contains(PairKey(a, b)); }
        public bool Expecting(IPet p) { return expecting.ContainsKey(Of(p).Name); }

        bool CanFallInLove(IPet a, IPet b)
        {
            Traits ta = Of(a), tb = Of(b);
            if (ta.Baby || tb.Baby || Kind(a) != Kind(b) || Sex(a) == Sex(b)) return false;
            if (ta.Parents.Contains(tb.Name) || tb.Parents.Contains(ta.Name)) return false;          // rodzic i dziecko
            if (ta.Parents != "" && ta.Parents == tb.Parents) return false;                            // rodzenstwo
            return !couples.Any(k => k.Split('|').Contains(ta.Name) || k.Split('|').Contains(tb.Name)); // juz w parze z kims
        }

        public string Stage(IPet a, IPet b)
        {
            if (IsCouple(a, b)) return "para";
            double aff = Affinity(a, b);
            if (aff >= 0.7 && LoveOn && CanFallInLove(a, b)) return "zakochani";
            if (aff >= 0.4) return "przyjaciele";
            if (aff >= 0.1) return "znajomi";
            return aff <= -0.35 ? "nie lubią się" : "obcy";
        }

        bool CanHaveBaby(List<IPet> all) { return all.Count < 20 && traits.Values.Count(x => x.Baby) < 3; }

        // ------------------------------------------------- spotkanie (z lancucha ReactExtra, przed przytulaniem)
        string FamilyReact(IPet a, IPet b, int toB, double aff, int r)
        {
            if (a.Sleeping || b.Sleeping) return null;
            int now = Environment.TickCount;
            long key = Key(a, b);
            if (LoveOn && IsCouple(a, b))
            {
                var all = World.Pets();
                if (r < (Fast ? 60 : 12) && BabiesOn && Of(a).Happy > 0.55 && Of(b).Happy > 0.55 && !Expecting(a) && !Expecting(b)
                    && CanHaveBaby(all) && PairCd(key, "we-dwoje", now, Fast ? 30000 : 6 * 60000))
                { Moment(a, b); return "chwila we dwoje"; }
                if (r < 30 && PairCd(key, "razem", now, 60000))
                {
                    a.FaceTo(toB); b.FaceTo(-toB);
                    if (a.Free && b.Grounded && Beside(a, b, 0.55)) { }            // siedza ramie w ramie (N18)
                    if (!a.Play("sit_lean")) a.Cuddle();
                    if (!b.Play("sit_lean")) b.Cuddle();
                    HeartPuff.Burst((a.CX + b.CX) / 2, Math.Min(a.TopY, b.TopY), 3, false, ScaleK);
                    Bond(a, b, 0.02); Cheer(a, 0.04); Cheer(b, 0.04);
                    return "para siedzi razem";
                }
                if (r < 45 && PairCd(key, "spacer", now, 90000))
                {
                    IPet lead = Of(a).Energy >= Of(b).Energy ? a : b, other = lead == a ? b : a;
                    following[other] = new KeyValuePair<IPet, int>(lead, now + 20000);
                    if (!lead.Play("walk_paired")) lead.WalkTowards(lead.Facing);
                    EmoteBubble.Show(lead, "note"); Later(500, () => EmoteBubble.Show(other, "heart"));
                    return "spacer we dwoje";
                }
            }
            else if (LoveOn && aff >= 0.7 && CanFallInLove(a, b) && r < 40 && PairCd(key, "zaloty", now, Fast ? 8000 : 60000))
                return Woo(a, b);

            if (aff >= 0.4 && r < 45 && PairCd(key, "dotyk", now, 30000)) return Touch(a, b);
            return null;
        }

        // zaloty: prezent albo serenada; po trzech przyjetych (w trybie szybkim po jednym) zostaja para
        string Woo(IPet a, IPet b)
        {
            IPet suitor = Sex(a) == 1 ? a : Sex(b) == 1 ? b : (Of(a).Social >= Of(b).Social ? a : b), loved = suitor == a ? b : a;
            int d = Math.Sign(loved.CX - suitor.CX); if (d == 0) d = 1;
            suitor.FaceTo(d); loved.FaceTo(-d);
            bool song = frnd.Next(2) == 0;
            if (song)
            {
                if (!suitor.Play("serenade") && !suitor.Play("dance")) suitor.Greet();
                EmoteBubble.Show(suitor, "note");
                Later(700, () => { if (suitor.Alive) EmoteBubble.Show(suitor, "note"); });
            }
            else
            {
                Beside(suitor, loved, 0.75);                                     // prezent w lapkach (N19)
                if (!suitor.Play("gift_give") && !suitor.Play("wave")) suitor.Greet();
                EmoteBubble.Show(suitor, Pick(frnd, "gift", "gem", "seed"));
                GiftArt(suitor, loved);
            }
            double chance = 0.45 + Affinity(a, b) * 0.4 + (Of(loved).Happy - 0.5) * 0.4;
            bool yes = Fast || frnd.NextDouble() < chance;
            string k = PairKey(a, b);
            Later(1300, () =>
            {
                if (!suitor.Alive || !loved.Alive) return;
                if (!yes)
                {
                    EmoteBubble.Show(loved, "blush"); loved.FaceTo(-loved.Facing); loved.Play("shy");
                    Social.Log("zaloty odrzucone (na razie): " + Of(suitor).Name + " -> " + Of(loved).Name);
                    return;
                }
                if (!loved.Play(song ? "listen" : "gift_get")) loved.Cuddle();
                EmoteBubble.Show(loved, "heart");
                HeartPuff.Burst(loved.CX, loved.TopY, 3, false, ScaleK);
                int n; wooed.TryGetValue(k, out n); wooed[k] = ++n;
                Bond(a, b, 0.04); Cheer(a, 0.05); Cheer(b, 0.05);
                if (n >= (Fast ? 1 : 3) && CanFallInLove(a, b))
                {
                    couples.Add(k); wooed.Remove(k);
                    Later(900, () =>
                    {
                        if (!a.Alive || !b.Alive) return;
                        EmoteBubble.Show(a, "heart"); EmoteBubble.Show(b, "heart");
                        HeartPuff.Burst((a.CX + b.CX) / 2, Math.Min(a.TopY, b.TopY), 9, true, ScaleK);
                        a.Bop(); b.Bop();
                    });
                    Note(a, "love"); Note(b, "love");
                    Excite();
                    Social.Log("para! " + Of(a).Name + " i " + Of(b).Name);
                }
            });
            return song ? "zaloty: serenada" : "zaloty: prezent";
        }

        // dotyk miedzy przyjaciolmi
        string Touch(IPet a, IPet b)
        {
            Traits ta = Of(a), tb = Of(b);
            IPet giver = ta.Social + ta.Playful >= tb.Social + tb.Playful ? a : b, recv = giver == a ? b : a;
            Traits tg = Of(giver), tr = Of(recv);
            int d = Math.Sign(recv.CX - giver.CX); if (d == 0) d = 1;
            giver.FaceTo(d); recv.FaceTo(-d);
            int top = Math.Min(giver.TopY, recv.TopY), mx = (giver.CX + recv.CX) / 2;
            int pick = frnd.Next(100);
            if (tr.Tired > 0.45 && pick < 40)
            {
                if (!recv.Play("lie_belly") && !recv.Play("lie")) recv.Cuddle();
                Later(900, () =>
                {
                    if (!giver.Alive || !recv.Alive) return;
                    if (!(Beside(giver, recv, 0.5) && giver.Play("massage_in")) && !giver.Play("stomp")) giver.Bop();
                    EmoteBubble.Show(recv, "zzz");
                    tr.Tired = Math.Max(0, tr.Tired - 0.15);
                });
                Bond(a, b, 0.03); Cheer(recv, 0.06);
                return "masaz";
            }
            if (tg.Playful > 0.5 && pick < 45)
            {
                if (!(Beside(giver, recv, 0.5) && giver.Play("tickle_give")) && !giver.Play("dance")) giver.Bop();     // lapka nad partnerem (N17)
                Later(300, () =>
                {
                    if (!recv.Alive) return;
                    bool enough = tr.Brave < 0.3 || Affinity(a, b) < 0.5 && frnd.Next(3) == 0;
                    if (!recv.Play("tickle_in") && !recv.Play("shake")) recv.Bop();
                    EmoteBubble.Show(recv, "note");
                    if (enough) Later(1200, () =>
                    {
                        if (!recv.Alive) return;
                        if (!recv.Play("push_away") && !recv.Play("huff")) recv.Play("headshake");
                        EmoteBubble.Show(recv, "anger");
                        Bond(a, b, -0.01);
                    });
                    else Cheer(recv, 0.08);
                });
                Cheer(giver, 0.06); Bond(a, b, 0.02);
                return "laskotanie";
            }
            if (pick < 60)
            {
                if (!giver.Play("nose_pair")) giver.Play("sniff");
                if (!recv.Play("nose_pair")) recv.Play("sniff");
                Later(500, () => HeartPuff.Burst(mx, top + 6, 2, true, ScaleK));
                Bond(a, b, 0.03);
                return "nosek w nosek";
            }
            if (pick < 80)
            {
                if (!(Beside(giver, recv, 0.5) && giver.Play("nuzzle_give"))) giver.Play("sniff");     // pyszczek przy policzku partnera (N16)
                Later(500, () => { if (!recv.Alive) return; if (!recv.Play("nuzzle_get")) recv.Cuddle(); EmoteBubble.Show(recv, "heart"); });
                Bond(a, b, 0.02); Cheer(recv, 0.04);
                return "tracenie nosem";
            }
            if (!giver.Play("pet_give") && !giver.Play("wave")) giver.Greet();
            Later(400, () =>
            {
                if (!recv.Alive) return;
                if (!recv.Play("pet_get") && !(tr.Brave < 0.35 && recv.Play("shy"))) recv.Cuddle();
                EmoteBubble.Show(recv, tr.Brave < 0.35 ? "blush" : "heart");
            });
            Bond(a, b, 0.03); Cheer(recv, 0.05);
            return "glaskanie";
        }

        // ------------------------------------------------- chwila we dwoje (wersja dyskretna)
        void Moment(IPet a, IPet b)
        {
            int d = Math.Sign(b.CX - a.CX); if (d == 0) d = 1;
            a.FaceTo(d); b.FaceTo(-d);
            a.Cuddle(); b.Cuddle();
            EmoteBubble.Show(a, "heart"); Later(300, () => EmoteBubble.Show(b, "heart"));
            int mx = (a.CX + b.CX) / 2, top = Math.Min(a.TopY, b.TopY);
            if (MomentStyle != 1 && MomentStyle != 2 && MomentArt(a, b, 3400)) { }
            else if (MomentStyle == 0)
                for (int i = 0; i < 6; i++) Later(i * 450, () => HeartPuff.Burst(mx + frnd.Next(-20, 21), top + 10, 4, false, ScaleK));
            else if (MomentStyle == 1)
                new MomentCurtain(new Point(mx, top), ScaleK).Begin();
            Social.Log("chwila we dwoje: " + Of(a).Name + " i " + Of(b).Name);
            Later(3600, () =>
            {
                if (!a.Alive || !b.Alive) return;
                EmoteBubble.Show(a, "blush"); EmoteBubble.Show(b, "heart");
                Cheer(a, 0.12); Cheer(b, 0.12); Bond(a, b, 0.05);
                if (!BabiesOn || !CanHaveBaby(World.Pets()) || Expecting(a) || Expecting(b)) return;
                if (!Fast && frnd.Next(100) >= 60) return;
                IPet mom = Sex(a) == 2 ? a : b, dad = mom == a ? b : a;
                expecting[Of(mom).Name] = new Expect { Mother = Of(mom).Name, Father = Of(dad).Name, Until = Environment.TickCount + WaitMs };
                Later(1500, () => { if (mom.Alive) { EmoteBubble.Show(mom, "heart"); HeartPuff.Burst(mom.CX, mom.TopY, 3, true, ScaleK); } });
                Social.Log("oczekuje na mlode: " + Of(mom).Name + " (z " + Of(dad).Name + ")");
            });
        }

        // ------------------------------------------------- co sekunde: oczekiwanie, narodziny, opieka
        void FamilyTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            GlebiaTick(all, now, busy);                 // przed czy za przedmiotem: co 150 ms
            if (!worldTimers.Due("famAt",now,1000)) return;
            famAt = now;
            foreach (var e in expecting.Values.ToList())
            {
                var mom = PetNamed(all, e.Mother);
                if (mom == null) continue;
                var t = Of(mom);
                if (!e.Slowed) { mom.SetSpeed(t.SpeedMul * 0.75); e.Slowed = true; }
                if (now - e.NextSign >= 0 && mom.Free && !mom.Sleeping && !busy(mom))
                {
                    e.NextSign = now + (Fast ? 8000 : 45000) + frnd.Next(20000);
                    if (!mom.Play("expect_idle")) mom.Play("look");
                    EmoteBubble.Show(mom, "heart");
                    var dad = PetNamed(all, e.Father);
                    if (dad != null && dad.Free && !dad.Sleeping && SameLevel(dad, mom) && Math.Abs(dad.CX - mom.CX) < 600 && frnd.Next(3) == 0)
                    {
                        following[dad] = new KeyValuePair<IPet, int>(mom, now + 15000);       // przyszly tata pilnuje
                        EmoteBubble.Show(dad, "star");
                    }
                }
                if (now - e.Until < 0 || !mom.Free || mom.Sleeping || busy(mom) || !mom.Grounded) continue;
                expecting.Remove(e.Mother);
                Birth(mom, e.Father, all);
            }
            ModesTick(all);
            CarryTick(now);
            Care(all, now, busy);
        }

        void Birth(IPet mom, string fatherName, List<IPet> all)
        {
            if (!mom.Play("curl")) mom.Doze();
            EmoteBubble.Show(mom, "!");
            for (int i = 0; i < 4; i++) Later(i * 400, () => { if (mom.Alive) HeartPuff.Burst(mom.CX, mom.TopY, 3, false, ScaleK); });
            BirthScene(mom, bx =>
            {
                if (!mom.Alive) return;
                mom.SetSpeed(Of(mom).SpeedMul);
                var dad = PetNamed(World.Pets(), fatherName);
                var kid = SpawnBaby(mom, dad, bx, mom.Feet);
                if (kid == null) return;
                mom.WakeUp();
                EmoteBubble.Show(mom, "heart");
                if (dad != null) { EmoteBubble.Show(dad, "star"); if (dad.Free) dad.RunTowards(Math.Sign(mom.CX - dad.CX)); }
                Excite();
            });
        }

        // wspolne narodziny (takze stary sposob, gdy zakochiwanie jest wylaczone)
        IPet SpawnBaby(IPet a, IPet b, int cx, int feet)
        {
            if (Host == null) return null;
            var kid = Host.SpawnLike(a, cx, feet, true);
            if (kid == null) return null;
            int now = Environment.TickCount;
            Traits ta = Of(a), tb = b != null ? Of(b) : ta;
            var t = Traits.Random(rnd);
            Func<double, double, double> mix = (x, y) => Math.Max(0, Math.Min(1, Math.Round((x + y) / 2 + (rnd.NextDouble() - 0.5) * 0.4, 2)));
            t.Energy = Math.Min(1, mix(ta.Energy, tb.Energy) + 0.15);
            t.Social = mix(ta.Social, tb.Social);
            t.Brave = mix(ta.Brave, tb.Brave);
            t.Playful = Math.Min(1, mix(ta.Playful, tb.Playful) + 0.2);
            t.Curious = Math.Min(1, mix(ta.Curious, tb.Curious) + 0.15);
            t.Greedy = mix(ta.Greedy, tb.Greedy);
            t.Happy = 0.9;
            t.Baby = true;
            t.Kind = Kind(a);
            t.Parents = b != null && b != a ? ta.Name + " i " + tb.Name : ta.Name;
            t.LoadedAt = now;
            traits[kid] = t;
            kid.SetSpeed(t.SpeedMul);
            Bond(kid, a, 0.8); if (b != null && b != a) { Bond(kid, b, 0.8); Bond(a, b, 0.1); }
            following[kid] = new KeyValuePair<IPet, int>(a, now + Math.Min(GrowMs, 30 * 60000));     // pierwsze pol godziny chodzi krok w krok za rodzicem
            EmoteBubble.Show(a, "heart"); if (b != null) EmoteBubble.Show(b, "heart");
            Social.Log("narodziny! " + t.Name + " - mlode " + t.Parents);
            return kid;
        }

        // opieka: karmienie, kolysanka, ochrona, patrzenie w dol na malucha
        void Care(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var kv in Maluchy(all))
            {
                IPet kid = kv.Key, par = kv.Value;
                if (!kid.Alive || !par.Alive || !Of(kid).Baby || par.Sleeping) continue;
                var tk = Of(kid);
                if ((kid.Dragged || kid.Dropped) && Cd(par, "ochrona", now, 20000))
                {
                    if (!kid.Play("baby_cry")) EmoteBubble.Show(kid, "sweat");
                    if (!par.Play("protect")) par.RunTowards(Math.Sign(kid.CX - par.CX));
                    EmoteBubble.Show(par, "!");
                    Social.Log("rodzic biegnie do malucha: " + Of(par).Name + " -> " + tk.Name);
                    continue;
                }
                if (!par.Free || busy(par) || !SameLevel(kid, par) || Math.Abs(kid.CX - par.CX) > par.BodyWidth * 2) continue;
                int d = Math.Sign(kid.CX - par.CX); if (d == 0) d = par.Facing;
                if (kid.Sleeping && Cd(par, "kolysanka", now, 180000))
                {
                    par.FaceTo(d); Beside(par, kid, 0.6);
                    if (!par.Play("lullaby") && !par.Play("sit")) par.Cuddle();
                    EmoteBubble.Show(par, "note"); Later(1500, () => { if (par.Alive) EmoteBubble.Show(par, "note"); });
                    Social.Log("kolysanka: " + Of(par).Name + " -> " + tk.Name);
                    continue;
                }
                if (kid.Sleeping || !kid.Free) continue;
                if ((NeedsOn && tk.Hunger > 0.4 || frnd.Next(100) < 4) && Cd(par, "karmienie", now, 120000))
                {
                    par.FaceTo(d); kid.FaceTo(-d); Beside(par, kid, 0.6);
                    if (!par.Play("feed_give")) par.Greet();
                    if (!Jedzenie.Bite(kid, Jedzenie.For(kid), (par.CX + kid.CX) / 2, kid.Feet, 1800)) EmoteBubble.Show(par, "apple");
                    Later(700, () =>
                    {
                        if (!kid.Alive) return;
                        if (!kid.Play("baby_beg")) kid.Eat();
                        Feed(kid, 0.5);
                        EmoteBubble.Show(kid, "heart");
                    });
                    Social.Log("karmienie mlodego: " + Of(par).Name + " -> " + tk.Name);
                    continue;
                }
                if (frnd.Next(100) < 4 && Cd(par, "noszenie", now, Fast ? 15000 : 150000) && StartCarry(par, kid)) continue;
                if (frnd.Next(100) < 3 && Cd(par, "patrzy-w-dol", now, 90000))
                {
                    par.FaceTo(d);
                    if (!par.Play("look_down")) par.Play("look");
                    Later(600, () => { if (kid.Alive) { if (!kid.Play("baby_hop")) kid.Bop(); EmoteBubble.Show(kid, "star"); } });
                }
            }
        }

        // ------------------------------------------------- informacja i zapis
        public string FamilyInfo(IPet p, List<IPet> all)
        {
            var t = Of(p); var s = new List<string>();
            foreach (var k in couples) { var n = k.Split('|'); if (n[0] == t.Name) s.Add("Para z: " + n[1]); else if (n[1] == t.Name) s.Add("Para z: " + n[0]); }
            Expect e;
            if (expecting.TryGetValue(t.Name, out e)) s.Add("Oczekuje na młode (za około " + Math.Max(1, (e.Until - Environment.TickCount) / 60000 + 1) + " min)");
            if (t.Parents != "") s.Add("Rodzice: " + t.Parents);
            var kids = traits.Values.Where(x => x.Parents.Split(new[] { " i " }, StringSplitOptions.None).Contains(t.Name)).Select(x => x.Name).ToList();
            if (kids.Count > 0) s.Add("Dzieci: " + string.Join(", ", kids));
            return string.Join("\r\n", s);
        }

        bool LoadFamily(string[] f)
        {
            if (f[0] == "para" && f.Length >= 3) { couples.Add(PairKey(f[1], f[2])); return true; }
            if (f[0] == "zaloty" && f.Length >= 4) { int n; if (int.TryParse(f[3], out n)) wooed[PairKey(f[1], f[2])] = n; return true; }
            if (f[0] == "oczekuje" && f.Length >= 4)
            {
                int ms; if (!int.TryParse(f[3], out ms)) ms = WaitMs;
                expecting[f[1]] = new Expect { Mother = f[1], Father = f[2], Until = Environment.TickCount + Math.Max(5000, ms) };
                return true;
            }
            if (f[0] == "set" && f.Length >= 3 && f[1] == "milosc") { LoveOn = f[2] == "1"; return true; }
            if (f[0] == "set" && f.Length >= 3 && f[1] == "mlode") { BabiesOn = f[2] == "1"; return true; }
            if (f[0] == "set" && f.Length >= 3 && f[1] == "chwila") { int m; if (int.TryParse(f[2], out m) && m >= 0 && m < MomentNames.Length) MomentStyle = m; return true; }
            return false;
        }

        IEnumerable<string> FamilyLines()
        {
            yield return "set\tmilosc\t" + (LoveOn ? "1" : "0");
            yield return "set\tmlode\t" + (BabiesOn ? "1" : "0");
            yield return "set\tchwila\t" + MomentStyle;
            foreach (var k in couples) { var n = k.Split('|'); yield return "para\t" + n[0] + "\t" + n[1]; }
            foreach (var kv in wooed) { var n = kv.Key.Split('|'); yield return "zaloty\t" + n[0] + "\t" + n[1] + "\t" + kv.Value; }
            foreach (var e in expecting.Values) yield return "oczekuje\t" + e.Mother + "\t" + e.Father + "\t" + Math.Max(0, e.Until - Environment.TickCount);
        }
    }

    // przygaszony ekran z pulsujacym serduszkiem (wariant "chwili we dwoje"); przepuszcza klikniecia
    class MomentCurtain : Form
    {
        readonly Timer timer = new Timer { Interval = 40 };
        readonly Point heart;
        readonly int k;
        int step;
        const int Steps = 95;

        public MomentCurtain(Point heartAt, int k)
        {
            this.k = k;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            StartPosition = FormStartPosition.Manual; BackColor = Color.Black; Opacity = 0;
            var vs = SystemInformation.VirtualScreen;
            Bounds = vs;
            heart = new Point(heartAt.X - vs.Left, heartAt.Y - vs.Top);
            DoubleBuffered = true;
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => timer.Stop();
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { var cp = base.CreateParams; cp.ExStyle |= 0x20 | 0x80000 | 0x80 | 0x08000000; return cp; }   // przezroczysty dla myszy, bez aktywacji
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Begin() { Show(); timer.Start(); }

        void Step()
        {
            step++;
            double a = step < 15 ? step / 15.0 : step > Steps - 15 ? (Steps - step) / 15.0 : 1;
            Opacity = Math.Max(0, a) * 0.6;
            Invalidate(new Rectangle(heart.X - 30 * k, heart.Y - 40 * k, 60 * k, 60 * k));
            if (step >= Steps) Close();
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            float s = k * (6f + 1.2f * (float)Math.Sin(step * 0.25));
            float x = heart.X, y = heart.Y - 14 * k;
            using (var path = new GraphicsPath())
            {
                path.AddBezier(x, y + s * 0.9f, x - s * 1.6f, y - s * 0.2f, x - s * 0.9f, y - s * 1.5f, x, y - s * 0.6f);
                path.AddBezier(x, y - s * 0.6f, x + s * 0.9f, y - s * 1.5f, x + s * 1.6f, y - s * 0.2f, x, y + s * 0.9f);
                using (var br = new SolidBrush(Color.FromArgb(255, 120, 150))) g.FillPath(br, path);
            }
        }
    }
}
