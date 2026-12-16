// Nowe zachowania zwierzakow (propozycje-zachowan.md, punkty 1-32) oraz reakcje na fajerwerki.
// Wszystko jest czescia klasy Life; wywolania sa w TickCore (Extras), Think (ThinkMore), React (ReactExtra) i kilku hakach.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        // ------------------------------------------------- wspolne
        readonly Dictionary<IPet, KeyValuePair<string, int>> lastEvent = new Dictionary<IPet, KeyValuePair<string, int>>();
        readonly Dictionary<IPet, int> grudgeUntil = new Dictionary<IPet, int>();
        readonly Dictionary<int, int> actCd = new Dictionary<int, int>();
        int lastExcite = Environment.TickCount, awayMax;
        DateTime lastAppleDay = DateTime.MinValue;
        string morningDone = "", holidayDone = "", lunchDone = "";
        bool fwHooked;

        public static event Action<string> TrayNote;      // krotki komunikat w dymku ikony w zasobniku
        static void Tray(string s) { var h = TrayNote; if (h != null) h(s); Social.Log("komunikat: " + s); }

        void Note(IPet p, string what) { lastEvent[p] = new KeyValuePair<string, int>(what, Environment.TickCount); }
        bool Recent(IPet p, string what, int ms)
        {
            KeyValuePair<string, int> e;
            return lastEvent.TryGetValue(p, out e) && e.Key == what && Environment.TickCount - e.Value < ms;
        }
        void Excite() { lastExcite = Environment.TickCount; }
        bool Cd(IPet p, string what, int now, int ms)
        {
            int t; var key = p.GetHashCode() ^ what.GetHashCode();
            if (actCd.TryGetValue(key, out t) && now - t < 0) return false;
            actCd[key] = now + ms;
            return true;
        }
        static int FloorY(IPet p) { return Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea.Bottom; }
        static string Today { get { return DateTime.Today.ToString("yyyy-MM-dd"); } }

        // opoznione czynnosci (np. obwachanie po dojsciu, wybaczenie po chwili)
        readonly List<Tuple<int, Action>> later = new List<Tuple<int, Action>>();
        void Later(int ms, Action a) { later.Add(Tuple.Create(Environment.TickCount + ms, a)); }

        // ------------------------------------------------- co tick
        void Extras(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!fwHooked) { fwHooked = true; Fireworks.Burst += (x, y) => fwBursts.Add(new Point(x, y)); }
            foreach (var l in later.Where(x => now - x.Item1 >= 0).ToList()) { later.Remove(l); try { l.Item2(); } catch (Exception) { } }
            if (actCd.Count > 600) actCd.Clear();

            CableTick(all);
            DuelTick(now);
            Comfort(all, now, busy);
            TowerTick(now);
            Imitate(all, now, busy);
            Scratch(all, now);
            GrudgeFlee(all, now, busy);
            ThrownTick(now);
            CursorTagTick(all, now, busy);
            LaserTick(all, now, busy);
            Quake(all, now);
            NewWindows(all, now, busy);
            ClimbTick(now);
            CpuHeat(all, now);
            Morning(all, now, busy);
            Holidays(all, now);
            Birthdays(all, now);
            FireworkReactions(all, now);
            PetRocketTick(all, now, busy);
            ContestTick(all, now);
            SnowFightTick(all, now);
            PottyTick(all, now, busy);
            FootballTick(all, now);
            NeedsTick(all, now, busy);
            LiveTick(all, now, busy);
        }

        // ------------------------------------------------- 1 + 7: spotkania (obwachiwanie, pojedynek tupania)
        readonly HashSet<long> sniffed = new HashSet<long>();
        readonly Dictionary<long, int> duels = new Dictionary<long, int>();
        readonly List<Tuple<IPet, IPet, int>> duelEnd = new List<Tuple<IPet, IPet, int>>();

        public string ReactExtra(IPet a, IPet b, int toB, double aff, int r)
        {
            string live = LiveReact(a, b, toB, aff, r);                 // dasy, powitanie po rozlace, zaproszenie do zabawy
            if (live != null) return live;
            string fam = FamilyReact(a, b, toB, aff, r);               // zaloty, para, chwila we dwoje, dotyk
            if (fam != null) return fam;
            string love = AffectionReact(a, b, toB, aff, r);           // przytulanie i calusy
            if (love != null) return love;
            long key = Key(a, b);
            if (Math.Abs(aff) < 0.1 && !sniffed.Contains(key) && r < 60)
            {
                sniffed.Add(key);
                IPet c = Of(a).Curious >= Of(b).Curious ? a : b, o = c == a ? b : a;
                c.FaceTo(Math.Sign(o.CX - c.CX)); o.FaceTo(Math.Sign(c.CX - o.CX));
                if (!c.Play("sniff")) c.Play("look");
                EmoteBubble.Show(c, "?");
                double d = (Of(c).Curious + Of(o).Social - 0.9) * 0.2;
                Bond(a, b, d);
                if (d > 0.03) Later(1200, () => EmoteBubble.Show(o, "heart"));
                else if (d < -0.03) Later(1200, () => EmoteBubble.Show(o, "sweat"));
                return "obwachiwanie nieznajomego";
            }
            if (aff < -0.35 && r < 35)
            {
                a.FaceTo(toB); b.FaceTo(-toB);
                if (!a.Play("stomp")) a.Bop();
                if (!b.Play("stomp")) b.Bop();
                EmoteBubble.Show(a, "anger"); EmoteBubble.Show(b, "anger");
                int n; duels.TryGetValue(key, out n); duels[key] = n + 1;
                duelEnd.Add(Tuple.Create(a, b, Environment.TickCount + 1600));
                return "pojedynek tupania";
            }
            return null;
        }

        void DuelTick(int now)
        {
            foreach (var d in duelEnd.Where(x => now - x.Item3 >= 0).ToList())
            {
                duelEnd.Remove(d);
                IPet a = d.Item1, b = d.Item2;
                if (!a.Alive || !b.Alive) continue;
                long key = Key(a, b);
                int n; duels.TryGetValue(key, out n);
                if (n >= 3 && rnd.Next(100) < 40)
                {
                    affinity[key] = 0; duels.Remove(key);
                    EmoteBubble.Show(a, "?"); EmoteBubble.Show(b, "?");
                    Social.Log("zgoda po pojedynkach: " + Of(a).Name + " i " + Of(b).Name);
                    continue;
                }
                IPet win = Of(a).Brave >= Of(b).Brave ? a : b, lose = win == a ? b : a;
                EmoteBubble.Show(win, "star"); Cheer(win, 0.05);
                lose.Startle(Math.Sign(lose.CX - win.CX) == 0 ? -win.Facing : Math.Sign(lose.CX - win.CX));
                Cheer(lose, -0.06);
                Social.Log("pojedynek wygral " + Of(win).Name + ", " + Of(lose).Name + " ucieka");
            }
        }

        // ------------------------------------------------- myslenie (co kilka sekund dla kazdego)
        void ThinkMore(IPet p, List<IPet> all, int now, IPet friend)
        {
            var t = Of(p);
            if (!p.Free) return;

            // 2. pocieszanie smutnego przyjaciela
            if (friend != null && Of(friend).Happy < 0.25 && !comforting.ContainsKey(p) && !friend.Sleeping)
            {
                comforting[p] = new KeyValuePair<IPet, int>(friend, now + 15000);
                EmoteBubble.Show(p, "?");
                Social.Log("idzie pocieszyc: " + t.Name + " -> " + Of(friend).Name);
                return;
            }
            foreach (var o in all)
                if (o != p && Of(o).Happy < 0.2 && Affinity(p, o) < -0.35 && Math.Abs(o.CX - p.CX) < 500 && rnd.Next(100) < 25)
                { EmoteBubble.Show(p, "note"); break; }                    // zlosliwa radosc wroga

            // 3. pociag: dolacz na koniec za kims, kto juz idzie za przyjacielem
            if (!following.ContainsKey(p) && rnd.Next(100) < (dancing ? 60 : 25))
                foreach (var o in all)
                {
                    if (o == p || !following.ContainsKey(o) || !SameLevel(o, p) || Math.Abs(o.CX - p.CX) > 700 || Affinity(p, o) < 0.1) continue;
                    var c = o; int guard = 0; bool loop = false;     // nie tworz kola
                    while (following.ContainsKey(c) && guard++ < 6) { c = following[c].Key; if (c == p) { loop = true; break; } }
                    if (loop) continue;
                    following[p] = new KeyValuePair<IPet, int>(o, now + 14000);
                    EmoteBubble.Show(p, "note");
                    Social.Log("pociag! " + t.Name + " dolacza za " + Of(o).Name);
                    return;
                }

            int height = FloorY(p) - p.Feet;
            // 16. zdobywca szczytow
            if (t.Brave > 0.6 && t.Curious > 0.55 && !climbing.ContainsKey(p) && rnd.Next(100) < 6 && Cd(p, "szczyt", now, 8 * 60000))
            {
                climbing[p] = now + 60000;
                EmoteBubble.Show(p, "!");
                Social.Log("wyrusza na szczyt: " + t.Name);
                return;
            }
            // 17. lek wysokosci / odwazny na skraju
            if (height > 350)
            {
                if (t.Brave < 0.3 && rnd.Next(100) < 45 && Cd(p, "lek", now, 60000))
                {
                    EmoteBubble.Show(p, "sweat");
                    int l, r;
                    if (Ground2.Extent(p.Standing, out l, out r)) p.WalkTowards(p.CX - l < r - p.CX ? -1 : 1);   // do blizszej krawedzi - zeskoczy nizej
                    Social.Log("lek wysokosci: " + t.Name);
                    return;
                }
                if (t.Brave > 0.65 && rnd.Next(100) < 25)
                {
                    if (!p.Play("wait")) p.Play("lie");
                    Later(1500, () => { if (p.Alive) { p.Play("wave"); EmoteBubble.Show(p, "star"); } });
                    return;
                }
            }
            // 18. upal: czesciej odpoczywa
            if (hot && rnd.Next(100) < 20) { EmoteBubble.Show(p, "sweat"); if (!p.Play("lie")) p.Doze(); return; }
            // 40. deszcz, 38. zle miejsce
            if (RainThink(p, all, now)) return;
            if (AvoidBadPlace(p, now)) return;

            // 20. psotnik przelacza lampki
            if (Lights.PetsPlay && Lights.Shown && UnderLights(p) && now - prankCd >= 0)
            {
                if (Night && t.Tired > 0.7 && Lights.Brightness > 40 && rnd.Next(100) < 25)
                {
                    prankCd = now + 10 * 60000;
                    Lights.Brightness = Math.Max(30, Lights.Brightness - 30); Lights.Refresh(true);
                    if (Lights.Controller != null && !Lights.Controller.IsDisposed) Lights.Controller.Invalidate();
                    ZasnijJesliWolno(p); EmoteBubble.Show(p, "zzz");
                    Social.Log("spioch przygasil lampki: " + t.Name);
                    return;
                }
                if (t.Playful > 0.6 && rnd.Next(100) < 20)
                {
                    prankCd = now + 10 * 60000;
                    if (!p.Play("stomp")) p.Bop();
                    Lights.Pattern = (Lights.Pattern + 1) % Lights.PatternNames.Length; Lights.ResetAuto(); Lights.Refresh(true);
                    if (Lights.Controller != null && !Lights.Controller.IsDisposed) Lights.Controller.Invalidate();
                    EmoteBubble.Show(p, "star");
                    Social.Log("psotnik przelaczyl lampki: " + t.Name + " -> " + Lights.PatternNames[Lights.Pattern]);
                    return;
                }
            }

            // 25. pora obiadu
            var tn = DateTime.Now;
            if (tn.Hour >= 12 && tn.Hour < 14 && (tn.Hour > 12 || tn.Minute >= 30) && lastAppleDay != DateTime.Today)
            {
                if (t.Greedy > 0.6 && rnd.Next(100) < 30)
                {
                    EmoteBubble.Show(p, "apple");
                    p.WalkTowards(Math.Sign(Cursor.Position.X - p.CX));
                }
                if (tn.Hour >= 13 && lunchDone != Today)
                {
                    lunchDone = Today;
                    DropApple(Cursor.Position.X + rnd.Next(-200, 200));
                    Social.Log("pora obiadu: jablko z litosci");
                }
            }

            // sniezki (gdy pada snieg)
            if (MaybeSnowball(p, all, now)) return;

            // 26. lapanie platkow sniegu
            if (SnowOverlay.Level > 0 && rnd.Next(100) < 6 + SnowOverlay.Level * 3)
            {
                p.Eat();
                Fed(p, 0, 0.06);
                if (rnd.Next(2) == 0) EmoteBubble.Show(p, "snow");
                return;
            }

            // 30. nuda rodzi psoty
            if (now - lastExcite > 5 * 60000 && Cd(p, "nuda", now, 60000))
            {
                if (t.Playful > 0.6)
                {
                    IPet sleeper = all.FirstOrDefault(o => o != p && o.Sleeping && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < 700);
                    if (sleeper != null)
                    {
                        if (Math.Abs(sleeper.CX - p.CX) > sleeper.BodyWidth) p.RunTowards(Math.Sign(sleeper.CX - p.CX));
                        Later(2500, () =>
                        {
                            if (!p.Alive || !sleeper.Alive || !sleeper.Sleeping || !p.Free) return;
                            if (Math.Abs(sleeper.CX - p.CX) < sleeper.BodyWidth * 1.5)
                            {
                                // tupniecie tuz przy uchu (wskakiwanie na innych jest wylaczone)
                                p.FaceTo(Math.Sign(sleeper.CX - p.CX)); if (!p.Play("stomp")) p.Bop();
                                EmoteBubble.Show(p, "star");
                                Later(900, () =>
                                {
                                    if (!sleeper.Alive || !sleeper.Sleeping) return;
                                    sleeper.WakeUp(); EmoteBubble.Show(sleeper, "anger"); Bond(p, sleeper, -0.05);
                                    Later(300, () => Offend(sleeper, p, 0.5));
                                });
                            }
                        });
                        Social.Log("nuda: " + t.Name + " psoci spiochowi " + Of(sleeper).Name);
                        return;
                    }
                    var ball = Ball.All.FirstOrDefault(b => b.Grounded && Math.Abs(b.Bottom - p.Feet) < 8 && Math.Abs(b.CX - p.CX) < 600);
                    if (ball != null) { p.RunTowards(Math.Sign(ball.CX - p.CX)); EmoteBubble.Show(p, "!"); return; }
                    IPet victim = all.FirstOrDefault(o => o != p && o.Free && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < 400);
                    if (victim != null)
                    {
                        p.RunTowards(Math.Sign(victim.CX - p.CX)); EmoteBubble.Show(p, "note");
                        Later(1500, () => { if (victim.Alive && victim.Free) { victim.Startle(Math.Sign(victim.CX - p.CX) == 0 ? 1 : Math.Sign(victim.CX - p.CX)); EmoteBubble.Show(victim, "!"); } });
                        Social.Log("nuda: " + t.Name + " przegania " + Of(victim).Name);
                        return;
                    }
                }
                else if (t.Playful < 0.45 && rnd.Next(100) < 50)
                {
                    if (!p.Play("review")) p.Play("look");
                    return;
                }
            }

            // 34. nic innego do roboty: postawa zdradza nastroj
            Posture(p, all, now);
        }

        // ------------------------------------------------- 2. pocieszanie
        readonly Dictionary<IPet, KeyValuePair<IPet, int>> comforting = new Dictionary<IPet, KeyValuePair<IPet, int>>();

        void Comfort(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var kv in comforting.ToList())
            {
                IPet p = kv.Key, sad = kv.Value.Key;
                if (now - kv.Value.Value >= 0 || !p.Alive || !sad.Alive || p.Sleeping) { comforting.Remove(p); continue; }
                if (!p.Free || busy(p) || !SameLevel(p, sad)) continue;
                int dx = sad.CX - p.CX;
                if (Math.Abs(dx) > p.BodyWidth * 1.2)
                {
                    if (Cd(p, "pociesz", now, 900)) p.WalkTowards(Math.Sign(dx));
                    continue;
                }
                p.FaceTo(Math.Sign(dx)); sad.FaceTo(-Math.Sign(dx));
                p.Cuddle(); if (sad.Free) sad.Cuddle();
                EmoteBubble.Show(p, "heart"); Later(700, () => EmoteBubble.Show(sad, "heart"));
                Cheer(sad, 0.15); Bond(p, sad, 0.05);
                comforting.Remove(p);
                Social.Log("pocieszyl: " + Of(p).Name + " -> " + Of(sad).Name);
            }
        }

        // ------------------------------------------------- 4. wieza ze zwierzakow
        IPet towerBase, towerA, towerB; int towerStage, towerT;

        void StartTower(List<IPet> group, int now)
        {
            if (!Ground2.PetsCanStack || towerBase != null || group.Count < 3) return;
            var climbers = group.Where(o => Of(o).Brave > 0.5 && Of(o).Playful > 0.45).OrderByDescending(o => Of(o).Brave + Of(o).Playful).ToList();
            if (climbers.Count == 0) return;
            towerA = climbers[0];
            towerBase = group.Where(o => o != towerA).OrderBy(o => Math.Abs(o.CX - towerA.CX)).First();
            towerB = group.FirstOrDefault(o => o != towerA && o != towerBase && Of(o).Brave > 0.4);
            towerStage = 0; towerT = now + 1600;
            Social.Log("wieza! podstawa " + Of(towerBase).Name + ", na gore " + Of(towerA).Name + (towerB != null ? ", potem " + Of(towerB).Name : ""));
        }

        void TowerTick(int now)
        {
            if (towerBase == null) return;
            if (!towerBase.Alive || !towerA.Alive || now - towerT > 6000) { towerBase = null; return; }
            if (now - towerT < 0) return;
            switch (towerStage)
            {
                case 0:
                    if (towerA.JumpOnto(towerBase)) { towerStage = 1; towerT = now + 1500; }
                    else towerBase = null;
                    break;
                case 1:
                    if (towerA.SupportMount != towerBase) { towerT = now + 300; break; }
                    EmoteBubble.Show(towerA, "star");
                    if (towerB != null && towerB.Alive && towerB.JumpOnto(towerA)) { towerStage = 2; towerT = now + 1500; }
                    else { towerStage = 3; towerT = now + 3000; }
                    break;
                case 2:
                    if (towerB.SupportMount != towerA) { towerT = now + 300; break; }
                    foreach (var p in new[] { towerBase, towerA, towerB }) EmoteBubble.Show(p, "star");
                    Social.Log("wieza z trzech zwierzakow!");
                    towerStage = 3; towerT = now + 4000;
                    break;
                case 3:
                    IPet weak = Of(towerBase).Brave < 0.3 ? towerBase : Of(towerA).Brave < 0.3 && towerB != null ? towerA : null;
                    if (weak != null)
                    {
                        EmoteBubble.Show(weak, "sweat");
                        weak.Startle(rnd.Next(2) == 0 ? -1 : 1);
                        IPet a = towerA, b = towerB;
                        Later(900, () => { foreach (var p in new[] { a, b }) if (p != null && p.Alive) { p.Dizzy(); EmoteBubble.Show(p, "spiral"); } });
                        Social.Log("wieza sie rozsypala, bo " + Of(weak).Name + " sie wystraszyl");
                    }
                    else EmoteBubble.Show(towerBase, "note");
                    towerBase = null;
                    break;
            }
        }

        // ------------------------------------------------- 5. dzielenie sie jablkiem
        readonly Dictionary<IPet, IPet> sharedBy = new Dictionary<IPet, IPet>();

        bool TryShare(Apple a, IPet e, List<IPet> all, int now)
        {
            if (Of(e).Greedy >= 0.35) return false;
            IPet friend = null; double best = 0.3;
            foreach (var o in all)
            {
                if (o == e || !o.Alive || o.Sleeping || Math.Abs(o.Feet - a.Y) > 6 || Math.Abs(o.CX - a.CX) > 1200) continue;
                double af = Affinity(e, o);
                if (af > best) { best = af; friend = o; }
            }
            if (friend == null) return false;
            a.EatenBy = null; a.SharedWith = friend; a.SharedUntil = now + 10000;
            EmoteBubble.Show(e, "apple");
            e.WalkTowards(e.CX >= a.CX ? 1 : -1);
            friend.RunTowards(Math.Sign(a.CX - friend.CX)); EmoteBubble.Show(friend, "!");
            Bond(e, friend, 0.15);
            sharedBy[friend] = e;
            foreach (var o in all)
                if (o != e && o != friend && Of(o).Greedy > 0.6 && Math.Abs(o.CX - e.CX) < 600) { EmoteBubble.Show(o, "sweat"); break; }
            Social.Log("dzieli sie jablkiem: " + Of(e).Name + " -> " + Of(friend).Name);
            return true;
        }

        void AteApple(IPet e)
        {
            Fed(e, 0.3, 0.1);
            if (grudgeUntil.Remove(e)) { EmoteBubble.Show(e, "heart"); Social.Log("jablko: " + Of(e).Name + " wybacza potrzasanie"); }
            IPet giver;
            if (sharedBy.TryGetValue(e, out giver))
            {
                sharedBy.Remove(e);
                if (giver.Alive) { Bond(e, giver, 0.1); EmoteBubble.Show(giver, "heart"); }
            }
        }

        // ------------------------------------------------- 6. mlode nasladuje rodzica
        void Imitate(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var kv in following.ToList())
            {
                IPet kid = kv.Key, par = kv.Value.Key;
                if (!Of(kid).Baby || !kid.Alive || !par.Alive || busy(kid) || !Cd(kid, "nasladuje", now, 2500)) continue;
                if (Math.Abs(kid.CX - par.CX) > 300 || !SameLevel(kid, par)) continue;
                string act = par.Sleeping ? "sleep" : Recent(par, "apple", 2500) ? "eat" : Recent(par, "dance", 1500) ? "dance" : null;
                if (act == null) continue;
                if (rnd.Next(100) < 10) { kid.Dizzy(); EmoteBubble.Show(kid, "spiral"); continue; }    // nie wyszlo
                Later(500, () =>
                {
                    if (!kid.Alive) return;
                    if (act == "sleep") { if (!kid.Sleeping && kid.Free) { kid.Doze(); EmoteBubble.Show(kid, "zzz"); } }
                    else if (act == "eat") kid.Eat();
                    else kid.Bop();
                });
            }
        }

        // ------------------------------------------------- 8. drapanie za uchem / 12. uraza
        Point scratchLast; int scratchDirX;
        readonly Dictionary<IPet, List<int>> scratchTurns = new Dictionary<IPet, List<int>>();
        readonly Dictionary<IPet, int> scratchCount = new Dictionary<IPet, int>();

        void Scratch(List<IPet> all, int now)
        {
            Point c = Cursor.Position;
            int dx = c.X - scratchLast.X, sp = Math.Abs(dx) + Math.Abs(c.Y - scratchLast.Y);
            scratchLast = c;
            if (Control.MouseButtons != MouseButtons.None || cursorTagUntil != 0) return;
            bool turned = false;
            if (Math.Abs(dx) >= 3) { int d = Math.Sign(dx); if (scratchDirX != 0 && d != scratchDirX) turned = true; scratchDirX = d; }
            foreach (var p in all)
            {
                bool inside = Math.Abs(c.X - p.CX) < p.BodyWidth * 0.7 && c.Y > p.TopY - 10 && c.Y < p.Feet;
                List<int> l;
                if (!scratchTurns.TryGetValue(p, out l)) scratchTurns[p] = l = new List<int>();
                if (!inside || sp > 60) { l.Clear(); continue; }
                if (turned) l.Add(now);
                l.RemoveAll(x => now - x > 2000);
                if (l.Count < 3 || !Cd(p, "drapanie", now, 1500)) continue;
                var t = Of(p);
                if (p.Sleeping) { EmoteBubble.Show(p, "heart"); Cheer(p, 0.02); continue; }    // drapany przez sen: mruczy, ale sie nie budzi
                int n; scratchCount.TryGetValue(p, out n); scratchCount[p] = ++n;
                if (!p.Play("wait") && !p.Play("look")) p.Play("lie");
                EmoteBubble.Show(p, "heart");
                Cheer(p, 0.04);
                if (Grudged(p) && n >= 3) { grudgeUntil.Remove(p); Social.Log("drapanie: " + t.Name + " wybacza"); }
                if (t.Tired > 0.8 && rnd.Next(100) < 30) Later(1200, () => { if (p.Alive && !p.Sleeping) { p.Play("lie"); Later(2500, () => { if (p.Alive && !p.Sleeping) { p.Doze(); EmoteBubble.Show(p, "zzz"); } }); } });
                if (n % 4 == 1) Social.Log("drapanie za uchem: " + t.Name);
            }
        }

        bool Grudged(IPet p) { int t; return grudgeUntil.TryGetValue(p, out t) && Environment.TickCount - t < 0; }

        bool GrudgeBlocks(IPet p)
        {
            if (!Grudged(p)) return false;
            EmoteBubble.Show(p, "anger");
            Social.Log("uraza: " + Of(p).Name + " nie chce glaskania");
            return true;
        }

        void GrudgeFlee(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (grudgeUntil.Count == 0) return;
            Point c = Cursor.Position;
            foreach (var p in all)
            {
                if (!Grudged(p) || !p.Free || busy(p)) continue;
                if (Math.Abs(c.X - p.CX) > p.BodyWidth * 1.5 || c.Y < p.TopY - p.BodyWidth || c.Y > p.Feet + 10) continue;
                if (!Cd(p, "uraza", now, 4000)) continue;
                p.Startle(c.X > p.CX ? -1 : 1);
                EmoteBubble.Show(p, "anger");
            }
        }

        // ------------------------------------------------- 9. rzut zwierzakiem
        readonly Dictionary<IPet, KeyValuePair<double, int>> thrown = new Dictionary<IPet, KeyValuePair<double, int>>();

        public void Thrown(IPet p, double speed)
        {
            thrown[p] = new KeyValuePair<double, int>(speed, Environment.TickCount + 900);
            Excite();
            Social.Log("rzut: " + Of(p).Name + " (predkosc " + speed.ToString("0") + ")");
        }

        void ThrownTick(int now)
        {
            foreach (var kv in thrown.ToList())
            {
                IPet p = kv.Key;
                if (now - kv.Value.Value < 0) continue;
                if (!p.Alive) { thrown.Remove(p); continue; }
                if (!p.Grounded) { if (now - kv.Value.Value > 8000) thrown.Remove(p); continue; }
                thrown.Remove(p);
                var t = Of(p);
                if (t.Brave > 0.6) { EmoteBubble.Show(p, "star"); Cheer(p, 0.04); }
                else if (t.Brave < 0.35) { if (!p.Play("curl")) p.Dizzy(); Later(900, () => { if (p.Alive) { p.Dizzy(); EmoteBubble.Show(p, "spiral"); } }); Cheer(p, -0.05); }
                if (t.Playful > 0.65 && kv.Value.Key > 12)
                {
                    EmoteBubble.Show(p, "note");
                    Later(800, () => { if (p.Alive && p.Free) p.RunTowards(Math.Sign(Cursor.Position.X - p.CX)); });
                    Social.Log("jeszcze raz! " + t.Name);
                }
            }
        }

        // ------------------------------------------------- 10. wskaznik laserowy
        public static bool LaserOn { get { return LaserDot.Instance != null; } }
        public static void SetLaser(bool on)
        {
            if (on && LaserDot.Instance == null) { var l = new LaserDot(); l.Show(); }
            else if (!on && LaserDot.Instance != null) LaserDot.Instance.Close();
        }

        void LaserTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var dot = LaserDot.Instance;
            if (dot == null || !dot.HasSpot) return;
            Excite();
            foreach (var p in all)
            {
                if (!p.Free || busy(p) || p.Sleeping) continue;
                var t = Of(p);
                int dx = dot.Spot.X - p.CX;
                bool level = Math.Abs(p.Feet - dot.Spot.Y) <= 8;
                if (t.Playful > 0.5 && level)
                {
                    if (Math.Abs(dx) < p.BodyWidth * 0.6) { if (Cd(p, "laser-skok", now, 2500)) { p.HopOver(dx >= 0 ? 1 : -1, p.BodyWidth / 2); EmoteBubble.Show(p, "star"); } }
                    else if (Math.Abs(dx) < 180 && rnd.Next(100) < 6 && Cd(p, "laser-czai", now, 3000)) p.Play("wait");
                    else if (Cd(p, "laser-bieg", now, 600)) { if (Math.Abs(dx) > 300) p.RunTowards(Math.Sign(dx)); else p.WalkTowards(Math.Sign(dx)); }
                }
                else if (Cd(p, "laser-patrzy", now, 3000))
                {
                    p.FaceTo(Math.Sign(dx));
                    if (t.Playful > 0.5 && rnd.Next(100) < 30) EmoteBubble.Show(p, "!");
                }
            }
        }

        // ------------------------------------------------- 11. komitet powitalny
        void WelcomeBack(List<IPet> all, int away)
        {
            Point c = Cursor.Position;
            if (away > 3600)
            {
                bool night = away > 6 * 3600 || (DateTime.Now.Hour >= 6 && DateTime.Now.Hour < 11 && away > 3 * 3600);
                if (night && morningDone != Today) { MorningStart(all, Environment.TickCount); return; }
                foreach (var p in all) if (!p.Sleeping && p.Grounded) p.RunTowards(Math.Sign(c.X - p.CX));
                Later(4000, () =>
                {
                    int i = 0;
                    foreach (var p in all) if (p.Alive && p.Free) { p.FaceTo(Math.Sign(Cursor.Position.X - p.CX)); p.Greet(); EmoteBubble.Show(p, (i++ % 2) == 0 ? "heart" : "star"); Cheer(p, 0.1); }
                });
                Social.Log("komitet powitalny po " + (away / 60) + " min");
            }
        }

        // ------------------------------------------------- 13. berek z kursorem
        int cursorTagUntil;
        readonly HashSet<IPet> caught = new HashSet<IPet>();

        public void StartCursorTag(List<IPet> all)
        {
            cursorTagUntil = Environment.TickCount + 30000;
            caught.Clear();
            foreach (var p in all) { if (p.Sleeping) p.WakeUp(); EmoteBubble.Show(p, "!"); }
            Tray("Berek z kursorem przez 30 s – złap ich!");
        }

        void CursorTagTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (cursorTagUntil == 0) return;
            Excite();
            if (now - cursorTagUntil >= 0)
            {
                cursorTagUntil = 0;
                var free = all.Where(p => !caught.Contains(p)).ToList();
                foreach (var p in free) { EmoteBubble.Show(p, "star"); Cheer(p, 0.1); }
                Tray(free.Count == 0 ? "Berek: złapałeś wszystkich!" : "Berek: nie dali się złapać – " + string.Join(", ", free.Select(p => Of(p).Name)));
                return;
            }
            Point c = Cursor.Position;
            foreach (var p in all)
            {
                if (caught.Contains(p) || p.Sleeping || !p.Grounded) continue;
                int dx = c.X - p.CX;
                if (Math.Abs(dx) < p.BodyWidth / 2 && c.Y > p.TopY && c.Y < p.Feet)
                {
                    caught.Add(p); p.Dizzy(); EmoteBubble.Show(p, "spiral");
                    Social.Log("berek: zlapany " + Of(p).Name);
                    continue;
                }
                if (Math.Abs(dx) > 380 || Math.Abs(c.Y - p.Feet) > 320 || !p.Free || busy(p)) continue;
                if (Of(p).Playful > 0.6 && Math.Abs(dx) < 130 && Math.Abs(c.Y - p.Feet) < 60 && Cd(p, "berek-skok", now, 1500))
                { p.HopOver(Math.Sign(dx) == 0 ? 1 : Math.Sign(dx), Math.Abs(dx) + p.BodyWidth); EmoteBubble.Show(p, "note"); }
                else if (Cd(p, "berek-ucieka", now, 500)) p.RunTowards(dx > 0 ? -1 : 1);
            }
        }

        // ------------------------------------------------- 14. trzesienie ziemi
        readonly Dictionary<IPet, Point> quakePrev = new Dictionary<IPet, Point>();
        readonly Dictionary<IPet, int> quaking = new Dictionary<IPet, int>();

        void Quake(List<IPet> all, int now)
        {
            foreach (var p in all)
            {
                var s = p.Standing;
                if (s == null || !p.Grounded || (s.Kind != Support.Window && s.Kind != Support.Element)) { quakePrev.Remove(p); continue; }
                Native.RECT r;
                if (!Native.GetWindowRect(s.Owner, out r)) continue;
                var pos = new Point(r.Left, r.Top);
                Point old;
                if (!quakePrev.TryGetValue(p, out old)) { quakePrev[p] = pos; continue; }
                quakePrev[p] = pos;
                int d = Math.Abs(pos.X - old.X) + Math.Abs(pos.Y - old.Y);
                if (d > 35)
                {
                    if (!quaking.ContainsKey(p))
                    {
                        var t = Of(p);
                        if (t.Brave < 0.4) { if (rnd.Next(2) == 0 && p.Play("curl")) { } else p.Startle(rnd.Next(2) == 0 ? -1 : 1); EmoteBubble.Show(p, "!"); }
                        else EmoteBubble.Show(p, "star");
                        Social.Log("trzesienie ziemi pod " + t.Name + (t.Brave < 0.4 ? " (strach)" : " (surfuje)"));
                        Excite();
                    }
                    quaking[p] = now;
                }
            }
            foreach (var kv in quaking.ToList())
                if (now - kv.Value > 1100)
                {
                    quaking.Remove(kv.Key);
                    if (kv.Key.Alive && kv.Key.Grounded) { kv.Key.Dizzy(); EmoteBubble.Show(kv.Key, "spiral"); }
                }
        }

        // ------------------------------------------------- 15. nowe okno
        HashSet<IntPtr> knownWins; int winScanAt;

        void NewWindows(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (now - winScanAt < 0) return;
            winScanAt = now + 2000;
            var wins = WinScan.Scan();
            var set = new HashSet<IntPtr>(wins.Select(w => w.H));
            if (knownWins == null) { knownWins = set; return; }
            foreach (var w in wins)
            {
                if (knownWins.Contains(w.H) || w.R.Width < 300 || w.R.Height < 200) continue;
                var r = w.R;
                foreach (var p in all)                    // strachliwy pod nowym oknem
                    if (Of(p).Brave < 0.3 && p.Free && p.CX > r.Left && p.CX < r.Right && r.Top < p.Feet && r.Bottom > p.Feet)
                    { if (!p.Play("curl")) p.Startle(1); EmoteBubble.Show(p, "!"); }
                IPet cur = all.Where(p => p.Free && !busy(p) && !p.Sleeping && Of(p).Curious > 0.55).OrderBy(p => Math.Abs(p.CX - (r.Left + r.Right) / 2)).FirstOrDefault();
                if (cur == null) continue;
                int tx = Math.Max(r.Left + 30, Math.Min(r.Right - 30, cur.CX));
                if (r.Top < cur.Feet - 20 && !cur.LeapTo(tx, r.Top)) cur.WalkTowards(Math.Sign(tx - cur.CX));
                else if (r.Top >= cur.Feet - 20) cur.WalkTowards(Math.Sign(tx - cur.CX));
                EmoteBubble.Show(cur, "?");
                Later(2600, () => { if (cur.Alive && cur.Free) { if (!cur.Play("sniff")) cur.Play("look"); EmoteBubble.Show(cur, "?"); } });
                Social.Log("nowe okno: " + Of(cur).Name + " idzie zobaczyc");
                break;
            }
            knownWins = set;
        }

        // ------------------------------------------------- 16. zdobywca szczytow
        readonly Dictionary<IPet, int> climbing = new Dictionary<IPet, int>();

        void ClimbTick(int now)
        {
            foreach (var kv in climbing.ToList())
            {
                IPet p = kv.Key;
                if (!p.Alive || now - kv.Value >= 0) { climbing.Remove(p); continue; }
                if (!p.Free || !Cd(p, "wspinaczka", now, 1300)) continue;
                var wins = WinScan.Scan();
                int bestY = int.MaxValue, bestX = 0, topAll = int.MaxValue;
                for (int i = 0; i < wins.Count; i++)
                {
                    var r = wins[i].R;
                    int x = Math.Max(r.Left + 25, Math.Min(r.Right - 25, p.CX));
                    if (!WinScan.EdgeVisible(wins, i, x, r.Top) || r.Top < Screen.PrimaryScreen.WorkingArea.Top + 40) continue;
                    topAll = Math.Min(topAll, r.Top);
                    if (r.Top >= p.Feet - 20 || p.Feet - r.Top > 280 || Math.Abs(x - p.CX) > 600) continue;
                    if (r.Top < bestY) { bestY = r.Top; bestX = x; }
                }
                if (bestY != int.MaxValue) { if (p.LeapTo(bestX, bestY)) EmoteBubble.Show(p, "note"); continue; }
                climbing.Remove(p);
                if (p.Feet <= topAll + 2 && p.Standing != null && p.Standing.Kind == Support.Window)
                {
                    if (!p.Play("look")) p.Greet();
                    EmoteBubble.Show(p, "star"); Cheer(p, 0.15);
                    Social.Log("zdobyl szczyt: " + Of(p).Name);
                }
            }
        }

        // ------------------------------------------------- 18. upal od procesora
        [StructLayout(LayoutKind.Sequential)] struct FT { public uint Lo, Hi; public ulong V { get { return ((ulong)Hi << 32) | Lo; } } }
        [DllImport("kernel32.dll")] static extern bool GetSystemTimes(out FT idle, out FT kernel, out FT user);
        ulong cpuIdle, cpuTotal; int cpuAt, hotSince, coolSince; double cpuAvg; bool hot;

        void CpuHeat(List<IPet> all, int now)
        {
            if (now - cpuAt < 0) return;
            cpuAt = now + 2000;
            FT i, k, u;
            if (!GetSystemTimes(out i, out k, out u)) return;
            ulong tot = k.V + u.V;
            if (cpuTotal != 0 && tot > cpuTotal)
            {
                double use = 1 - (double)(i.V - cpuIdle) / (tot - cpuTotal);
                cpuAvg = cpuAvg * 0.7 + use * 0.3;
            }
            cpuIdle = i.V; cpuTotal = tot;
            if (cpuAvg > 0.8) { coolSince = 0; if (hotSince == 0) hotSince = now; } else hotSince = 0;
            if (cpuAvg < 0.6) { if (coolSince == 0) coolSince = now; } else coolSince = 0;
            if (!hot && hotSince != 0 && now - hotSince > 60000)
            {
                hot = true;
                foreach (var p in all) { p.SetSpeed(Of(p).SpeedMul * 0.7); EmoteBubble.Show(p, "sweat"); }
                Social.Log("upal od procesora (" + (cpuAvg * 100).ToString("0") + "%) - zwierzaki zwalniaja");
            }
            else if (hot && coolSince != 0 && now - coolSince > 30000)
            {
                hot = false;
                foreach (var p in all) { p.SetSpeed(Of(p).SpeedMul); EmoteBubble.Show(p, "note"); }
                Social.Log("procesor ostygl");
            }
        }

        // ------------------------------------------------- 19. dyskoteka z lampkami / 21. sen pod lampkami / 23. kabel
        int discoBeat, discoAt, lastPattern = -1, prankCd = Environment.TickCount + 120000;
        static readonly string[] fastPatterns = { "Błyski", "Pościg", "Iskierki", "W rytm muzyki" };

        static bool CableAbove(IPet p, int maxDist, out int cableX)
        {
            cableX = 0;
            foreach (var ls in Lights.Strings)
            {
                if (ls.IsDisposed || ls.Samples.Count < 2) continue;
                int y;
                if (Lights.CableY(ls, p.CX, out y) && y < p.Feet - 5 && p.Feet - y < maxDist) { cableX = p.CX; return true; }
            }
            return false;
        }

        static bool UnderLights(IPet p) { int x; return CableAbove(p, 450, out x); }

        void LightsDisco(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!Lights.Shown || Lights.Strings.Count == 0) { lastPattern = Lights.Pattern; return; }
            if (lastPattern != -1 && lastPattern != Lights.Pattern)
                foreach (var p in all)
                    if (UnderLights(p) && !p.Sleeping) { EmoteBubble.Show(p, "!"); var q = p; Later(700, () => EmoteBubble.Show(q, "star")); }
            lastPattern = Lights.Pattern;
            if (dancing || Array.IndexOf(fastPatterns, Lights.PatternNames[Lights.Pattern]) < 0) return;
            int period = (int)(650 / Lights.Speeds[Lights.SpeedIdx]);
            if (now - discoAt < period) return;
            discoAt = now; discoBeat++;
            foreach (var p in all)
            {
                if (!p.Free || busy(p) || p.Sleeping || !UnderLights(p)) continue;
                var t = Of(p);
                if (rnd.NextDouble() > 0.3 + t.Playful * 0.5 - t.Tired * 0.3) continue;
                if (discoBeat % 8 == 0) p.TurnAround(); else p.Bop();
                Note(p, "dance");
                if (rnd.Next(100) < 6) EmoteBubble.Show(p, "note");
            }
        }

        bool SleepUnderLights(IPet p, int now)
        {
            if (!Lights.Shown || Lights.Strings.Count == 0 || UnderLights(p)) return false;
            int bestX = 0, bestD = int.MaxValue;
            foreach (var ls in Lights.Strings)
            {
                if (ls.IsDisposed || ls.Samples.Count < 2) continue;
                foreach (var q in ls.Samples)
                {
                    if (q.Y >= p.Feet - 5 || p.Feet - q.Y > 450) continue;
                    int d = (int)Math.Abs(q.X - p.CX);
                    if (d < bestD) { bestD = d; bestX = (int)q.X; }
                }
            }
            if (bestD > 1500) return false;
            int tries; pileTries.TryGetValue(p, out tries);
            if (tries >= 6) { pileTries.Remove(p); return false; }
            int nd; nudge.TryGetValue(p, out nd);
            if (now - nd < 0) return true;
            nudge[p] = now + 2500;
            pileTries[p] = tries + 1;
            p.WalkTowards(Math.Sign(bestX - p.CX));
            if (tries == 0) { EmoteBubble.Show(p, "moon"); Social.Log("idzie spac pod lampkami: " + Of(p).Name); }
            return true;
        }

        readonly HashSet<IPet> onCable = new HashSet<IPet>();
        void CableTick(List<IPet> all)
        {
            Lights.Paws.Clear();
            foreach (var p in all)
            {
                bool on = p.Grounded && p.Standing != null && p.Standing.Kind == Support.Cable;
                if (on)
                {
                    Lights.Paws.Add(new Point(p.CX / 24 * 24 + 12, p.Feet));
                    if (onCable.Add(p) && Cd(p, "kabel", Environment.TickCount, 90000))
                    {
                        EmoteBubble.Show(p, Of(p).Brave < 0.35 ? "sweat" : "star");
                        Social.Log("spacer po kablu lampek: " + Of(p).Name);
                    }
                }
                else onCable.Remove(p);
            }
        }

        // ------------------------------------------------- 24. poranna rozgrzewka
        IPet morningLead; int morningUntil, morningBeatAt, morningBeat;

        void Morning(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var tn = DateTime.Now;
            if (morningLead == null && tn.Hour >= 6 && tn.Hour < 12 && morningDone != Today && IdleSeconds() < 10 && all.Count > 0)
                MorningStart(all, now);
            if (morningLead == null) return;
            if (now - morningUntil >= 0)
            {
                foreach (var p in all) if (!p.Sleeping) { EmoteBubble.Show(p, "star"); var t = Of(p); t.Tired = Math.Max(0, t.Tired - 0.2); }
                morningLead = null;
                Social.Log("rozgrzewka skonczona");
                return;
            }
            if (now - morningBeatAt < 900) return;
            morningBeatAt = now; morningBeat++;
            foreach (var p in all)
            {
                if (!p.Free || busy(p) || p.Sleeping) continue;
                if (p == morningLead) { if (morningBeat % 3 == 0) { if (!p.Play("wave")) p.Greet(); } else p.Bop(); continue; }
                if (morningBeat % 4 == 0) p.TurnAround(); else p.Bop();
            }
        }

        void MorningStart(List<IPet> all, int now)
        {
            morningDone = Today;
            foreach (var p in all) if (p.Sleeping) p.WakeUp();
            morningLead = all.OrderByDescending(p => Of(p).Energy).First();
            morningUntil = now + 10000; morningBeatAt = now; morningBeat = 0;
            EmoteBubble.Show(morningLead, "note");
            Social.Log("poranna rozgrzewka prowadzi " + Of(morningLead).Name);
        }

        // ------------------------------------------------- 27. Wigilia i Nowy Rok, reakcje na fajerwerki
        readonly List<Point> fwBursts = new List<Point>();

        void Holidays(List<IPet> all, int now)
        {
            var tn = DateTime.Now;
            string wig = "wigilia-" + tn.Year, ny = "nowyrok-" + tn.Year;
            if (tn.Month == 12 && tn.Day == 24 && tn.Hour >= 17 && holidayDone != wig && all.Count > 0)
            {
                holidayDone = wig;
                int mid = Screen.PrimaryScreen.WorkingArea.Left + Screen.PrimaryScreen.WorkingArea.Width / 2;
                foreach (var p in all) { if (p.Sleeping) p.WakeUp(); p.RunTowards(Math.Sign(mid - p.CX)); EmoteBubble.Show(p, "gift"); }
                Later(7000, () =>
                {
                    foreach (var p in all) if (p.Alive) { p.Greet(); EmoteBubble.Show(p, "gift"); Cheer(p, 0.2); foreach (var o in all) if (o != p) Bond(p, o, 0.05); }
                });
                Tray("Wigilia! Zwierzaki zbierają się na wieczerzę. Wesołych Świąt!");
            }
            if (tn.Month == 1 && tn.Day == 1 && tn.Hour == 0 && tn.Minute < 15 && holidayDone != ny)
            {
                holidayDone = ny;
                Fireworks.Show(30, 25);
                Tray("Szczęśliwego Nowego Roku!");
            }
        }

        void FireworkReactions(List<IPet> all, int now)
        {
            if (fwBursts.Count == 0) return;
            fwBursts.Clear();
            Excite();
            foreach (var p in all)
            {
                if (!Cd(p, "fajerwerk", now, 1800)) continue;
                var t = Of(p);
                if (p.Sleeping) { if (rnd.Next(100) < 50) { p.WakeUp(); EmoteBubble.Show(p, "!"); } continue; }
                if (!p.Free) continue;
                if (t.Brave < 0.35) { if (!p.Play("curl")) p.Startle(rnd.Next(2) == 0 ? -1 : 1); EmoteBubble.Show(p, "!"); Cheer(p, -0.02); }
                else
                {
                    if (rnd.Next(100) < 35) p.Play("sit_front");      // siada i oglada pokaz
                    else p.Bop();
                    if (rnd.Next(100) < 50) EmoteBubble.Show(p, rnd.Next(2) == 0 ? "boom" : "star"); Cheer(p, 0.02);
                }
            }
        }

        // ------------------------------------------------- 28. urodziny (co miesiac od adopcji)
        readonly Dictionary<IPet, string> birthdayDone = new Dictionary<IPet, string>();

        void Birthdays(List<IPet> all, int now)
        {
            if (!worldTimers.Due("birthday", now, 5000) || IdleSeconds() > 60) return;
            foreach (var p in all)
            {
                var t = Of(p);
                DateTime ad;
                if (t.Adopted == null || !DateTime.TryParse(t.Adopted, out ad) || ad.Date == DateTime.Today) continue;
                string d; birthdayDone.TryGetValue(p, out d);
                if (d == Today || ad.Day != DateTime.Today.Day) continue;
                birthdayDone[p] = Today;
                int months = (DateTime.Today.Year - ad.Year) * 12 + DateTime.Today.Month - ad.Month;
                EmoteBubble.Show(p, "cake");
                foreach (var o in all) if (o != p && o.Free && SameLevel(o, p)) o.WalkTowards(Math.Sign(p.CX - o.CX));
                IPet star = p;
                Later(5000, () =>
                {
                    foreach (var o in all) if (o.Alive && o.Free) { o.Greet(); EmoteBubble.Show(o, o == star ? "cake" : "heart"); Cheer(o, 0.1); }
                });
                Tray(t.Name + " ma dziś urodziny – " + months + (months == 1 ? " miesiąc" : " mies.") + " z Tobą!");
                return;
            }
        }

        // ------------------------------------------------- 29. sny w dymkach
        readonly Dictionary<IPet, int> nextDream = new Dictionary<IPet, int>();

        void Dream(IPet p, List<IPet> all, int now)
        {
            int nd;
            if (!nextDream.TryGetValue(p, out nd)) { nextDream[p] = now + 6000 + rnd.Next(6000); return; }
            if (now - nd < 0) return;
            nextDream[p] = now + 8000 + rnd.Next(7000);
            var t = Of(p);
            var opts = new List<string>();
            if (Recent(p, "hit", 180000))
            {
                EmoteBubble.Show(p, "!");
                lastEvent.Remove(p);
                if (rnd.Next(100) < 30) Later(1200, () => { if (p.Alive && p.Sleeping) { p.WakeUp(); EmoteBubble.Show(p, "sweat"); } });
                Social.Log("zly sen: " + t.Name);
                return;
            }
            if (Recent(p, "apple", 300000) || t.Greedy > 0.7) opts.Add("apple");
            if (all.Any(o => o != p && o.Sleeping && Affinity(p, o) > 0.3 && Math.Abs(o.CX - p.CX) < 250)) opts.Add("heart");
            if (Recent(p, "dance", 300000)) opts.Add("note");
            if (SnowOverlay.Level > 0) opts.Add("snow");
            opts.Add("zzz");
            string s = opts[rnd.Next(opts.Count)];
            EmoteBubble.Show(p, s);
            if (s == "zzz" && t.Energy < 0.35) Later(1500, () => { if (p.Alive && p.Sleeping) EmoteBubble.Show(p, "zzz"); });
        }

        // ------------------------------------------------- 31. deszcz jablek: konkurs
        Dictionary<Traits, int> contestStart; int contestEnd;

        public void StartAppleRain(List<IPet> all)
        {
            contestStart = all.ToDictionary(p => Of(p), p => Of(p).ApplesEaten);
            contestEnd = Environment.TickCount + 60000;
            var wa = Screen.PrimaryScreen.WorkingArea;
            for (int i = 0; i < 6; i++)
            {
                int x = wa.Left + 60 + rnd.Next(Math.Max(1, wa.Width - 120));
                Later(i * 350, () => DropApple(x));
            }
            Tray("Konkurs jedzenia jabłek! Kto zje najwięcej w minutę?");
        }

        void ContestTick(List<IPet> all, int now)
        {
            if (contestStart == null || now - contestEnd < 0) return;
            var res = all.Select(p => new { p, n = Of(p).ApplesEaten - (contestStart.ContainsKey(Of(p)) ? contestStart[Of(p)] : 0) }).OrderByDescending(x => x.n).ToList();
            contestStart = null;
            if (res.Count == 0 || res[0].n <= 0) { Tray("Konkurs jabłek: nikt nic nie zjadł…"); return; }
            int top = res[0].n;
            foreach (var x in res)
            {
                if (x.n == top) { EmoteBubble.Show(x.p, "star"); if (!x.p.Play("dance")) x.p.Bop(); Cheer(x.p, 0.15); }
                else if (Of(x.p).Greedy > 0.6) { EmoteBubble.Show(x.p, "anger"); Cheer(x.p, -0.05); }
            }
            var winners = res.Where(x => x.n == top).Select(x => Of(x.p).Name).ToList();
            Tray((winners.Count == 1 ? "Wygrał(a): " : "Remis: ") + string.Join(", ", winners) + " (" + top + ")");
        }

        // ------------------------------------------------- 32. pilkarzyki
        public bool FootballOn;
        int scoreL, scoreR, goalCd;
        readonly Dictionary<IPet, int> team = new Dictionary<IPet, int>();   // +1 atakuje w prawo (broni lewej bramki), -1 w lewo

        public void StartFootball(List<IPet> all)
        {
            FootballOn = true; scoreL = scoreR = 0; team.Clear();
            var sorted = all.OrderBy(p => p.CX).ToList();
            for (int i = 0; i < sorted.Count; i++) team[sorted[i]] = i < (sorted.Count + 1) / 2 ? 1 : -1;
            if (Ball.All.Count == 0) KickOff();
            foreach (var p in all) EmoteBubble.Show(p, team[p] > 0 ? "note" : "star");
            Tray("Piłkarzyki! Lewa drużyna: " + string.Join(", ", sorted.Where(p => team[p] > 0).Select(p => Of(p).Name)) + ". Bramki na brzegach ekranu.");
        }

        public void StopFootball() { if (!FootballOn) return; FootballOn = false; Tray("Koniec meczu: " + scoreL + " : " + scoreR); }

        void KickOff()
        {
            var vs = SystemInformation.VirtualScreen;
            var b = new Ball(vs.Left + vs.Width / 2, Screen.PrimaryScreen.WorkingArea.Top + 20, ScaleK);
            b.Start((rnd.Next(2) == 0 ? -1 : 1) * 2 * ScaleK, 0);
        }

        int FootballDir(IPet p, int dir)
        {
            if (!FootballOn) return dir;
            int tm;
            if (!team.TryGetValue(p, out tm)) { tm = team.Values.Count(v => v > 0) <= team.Values.Count(v => v < 0) ? 1 : -1; team[p] = tm; }
            return rnd.Next(100) < 88 ? tm : dir;
        }

        void FootballTick(List<IPet> all, int now)
        {
            if (!FootballOn || now - goalCd < 0) return;
            Excite();
            var vs = SystemInformation.VirtualScreen;
            foreach (var b in Ball.All.ToList())
            {
                int side = b.CX - b.Radius <= vs.Left + 3 ? -1 : b.CX + b.Radius >= vs.Right - 3 ? 1 : 0;
                if (side == 0) continue;
                goalCd = now + 3000;
                int scorer = side > 0 ? 1 : -1;           // pilka w prawej bramce = gol druzyny atakujacej w prawo
                if (scorer > 0) scoreL++; else scoreR++;
                foreach (var p in all)
                {
                    int tm; if (!team.TryGetValue(p, out tm)) continue;
                    if (tm == scorer) { p.Bop(); EmoteBubble.Show(p, rnd.Next(2) == 0 ? "goal" : "star"); Cheer(p, 0.08); }
                    else EmoteBubble.Show(p, "sweat");
                }
                Tray("GOL! Lewa " + scoreL + " : " + scoreR + " Prawa");
                b.Close();
                Later(2500, KickOff);
                break;
            }
        }

        // =================================================================================================
        // 33-40: zywsze zachowania - gapie, postawa, humor dnia, dasy i tesknota, przestrzen osobista,
        //        pamiec miejsc, zaproszenia do zabawy, deszcz
        // =================================================================================================
        class Sulk { public IPet At; public int Since, Until, Cd; public double Str; }
        readonly Dictionary<IPet, Sulk> sulks = new Dictionary<IPet, Sulk>();
        readonly Dictionary<long, int> lastMet = new Dictionary<long, int>();
        readonly HashSet<long> missed = new HashSet<long>(), reunionCalled = new HashSet<long>();
        static int ReunionGap { get { return SoulSpeed > 1 ? 120000 : 20 * 60000; } }
        int liveTickAt, bondDecayAt = Environment.TickCount + 60000;
        bool wasRaining;

        // dusza tylko wtedy, gdy juz wczytana (inaczej powstalby nowy umysl zamiast zapamietanego)
        Mind SoulOf(IPet p) { return SoulOn && soulStarted ? MindOf(p) : null; }

        // zwierzak naprawde nic nie robi: mozna mu dac nowe zajecie
        bool Idle(IPet p, Func<IPet, bool> busy)
        {
            if (!p.Alive || !p.Free || p.Sleeping || p.Dragged || busy != null && busy(p)) return false;
            if (following.ContainsKey(p) || comforting.ContainsKey(p) || errands.ContainsKey(p) || climbing.ContainsKey(p)) return false;
            var m = SoulOf(p);
            return m == null || m.Cur == null;
        }

        void LiveTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            RainTick(all, now);
            if (now - liveTickAt < 1500) return;
            liveTickAt = now;
            SulkTick(all, now, busy);
            SpaceTick(all, now, busy);
            if (now - bondDecayAt >= 0) { bondDecayAt = now + (SoulSpeed > 1 ? 10000 : 60000); BondDecay(all, now); }
        }

        // ------------------------------------------------- 33. gapie: kto stoi obok, patrzy w strone zdarzenia
        bool Gawk(IPet p, int dx, Percept pc, bool looks)
        {
            if (dx == 0 || Math.Abs(dx) > 600 || pc.Weight < 0.25 || !Idle(p, null)) return false;      // zwykle spotkanie nie przyciaga uwagi
            var t = Of(p);
            if (!looks && rnd.NextDouble() > 0.15 + t.Curious * 0.45 + pc.Weight * 0.3) return false;
            int now = Environment.TickCount;
            if (!Cd(p, "gap", now, 12000)) return false;
            int dir = Math.Sign(dx);
            if (!looks) p.FaceTo(dir);
            bool scary = pc.Info.Has('F') || pc.Charge < -0.35;
            if (scary && t.Brave < 0.35)
                Later(300 + rnd.Next(400), () => { if (p.Alive && p.Free && !p.Sleeping) { p.Startle(-dir); EmoteBubble.Show(p, "sweat"); } });
            else if (t.Curious > 0.6 && Math.Abs(dx) > p.BodyWidth * 2 && rnd.Next(100) < 45)
                Later(500 + rnd.Next(500), () => { if (p.Alive && p.Free && !p.Sleeping) { p.WalkTowards(dir); if (rnd.Next(2) == 0) EmoteBubble.Show(p, "?"); } });
            else if (!looks || rnd.Next(100) < 35)
                Later(200 + rnd.Next(400), () => { if (p.Alive && p.Free && !p.Sleeping) { p.FaceTo(dir); p.Play(pc.Charge > 0.3 && rnd.Next(2) == 0 ? "gaze" : "look"); } });
            Social.Log("gapi sie: " + t.Name + " patrzy na " + pc.Type);
            return true;
        }

        // kiedy ktos mowi, ci obok odwracaja sie do niego (przyjaciel i ciekawski chetniej)
        void Listeners(IPet sp)
        {
            foreach (var o in soulAll)
            {
                if (o == sp || o.Sleeping || !SameLevel(o, sp) || Math.Abs(o.CX - sp.CX) > 450) continue;
                int dir = Math.Sign(sp.CX - o.CX);
                if (dir == 0 || o.Facing == dir || !Idle(o, null)) continue;
                if (rnd.Next(100) >= 35 + (int)(Affinity(o, sp) * 40) + (int)(Of(o).Curious * 20)) continue;
                var who = o;
                Later(300 + rnd.Next(700), () => { if (who.Alive && who.Free && !who.Sleeping) { who.FaceTo(dir); if (rnd.Next(3) == 0) who.Play("listen"); } });
            }
        }

        // ------------------------------------------------- 34. postawa zdradza nastroj (gdy nic nie robi)
        void Posture(IPet p, List<IPet> all, int now)
        {
            if (rnd.Next(100) >= 30 || !Idle(p, null) || !Cd(p, "postawa", now, 15000)) return;
            var t = Of(p); var m = SoulOf(p);
            int te = m != null ? m.TopEmo : -1;
            double stress = m != null ? m.Stress : 0.2, day = m != null ? DayMoodNow(m) : 0, vigor = m != null ? m.Vigor : 0.6;
            string a = null, bubble = null;
            if (t.Tired > 0.75) a = rnd.Next(2) == 0 ? "lie" : "sit";
            else if (te == EMiss) { a = "gaze"; bubble = "dots"; }
            else if (te == ESad || t.Happy < 0.3) { a = rnd.Next(3) == 0 ? "lie" : "sad"; if (rnd.Next(3) == 0) bubble = "dots"; }
            else if (te == EFear || stress > 0.6) a = "look";
            else if (te == EAnger) a = "huff";
            else if (te == EPride) a = "proud";
            else if (t.Happy > 0.75 && vigor > 0.5 && t.Playful > 0.5 && rnd.Next(2) == 0) { a = "dance"; bubble = "note"; }
            else if (t.Tired > 0.5 || t.Energy < 0.35 || day < -0.3) a = rnd.Next(3) == 0 ? "lie" : "sit";
            else if (t.Curious > 0.6) a = rnd.Next(2) == 0 ? "sniff" : "look";
            else if (rnd.Next(2) == 0) a = rnd.Next(3) == 0 ? "sit" : "look";
            if (a == null) return;
            // przyjaciele odpoczywaja obok siebie
            if ((a == "sit" || a == "lie") && (t.Social > 0.4 || Rain.On))
            {
                IPet f = FriendNear(p, all, 0.3, 700);
                if (f != null) { SitBy(p, f, a, now); return; }
            }
            if (!p.Play(a)) return;
            if (bubble != null) EmoteBubble.Show(p, bubble);
            Social.Log("postawa: " + t.Name + " -> " + a);
        }

        // najblizszy sercu przyjaciel na tym samym poziomie, nie za blisko i nie za daleko
        IPet FriendNear(IPet p, List<IPet> all, double minAff, int maxDist)
        {
            IPet f = null; double fa = minAff;
            foreach (var o in all)
            {
                if (o == p || !o.Alive || !SameLevel(o, p)) continue;
                int d = Math.Abs(o.CX - p.CX);
                if (d < p.BodyWidth * 1.4 || d > maxDist) continue;
                double af = Affinity(p, o); if (af > fa) { fa = af; f = o; }
            }
            return f;
        }

        // podchodzi do przyjaciela i siada (albo kladzie sie) obok niego
        void SitBy(IPet p, IPet f, string a, int now)
        {
            int dir = Math.Sign(f.CX - p.CX), until = now + 9000, n = 0;
            if (dir == 0) return;
            p.WalkTowards(dir);
            Social.Log("postawa: " + Of(p).Name + " idzie odpoczac obok " + Of(f).Name);
            Action step = null;
            step = () =>
            {
                if (!p.Alive || !f.Alive || !p.Free || p.Sleeping || p.Dragged || Environment.TickCount - until >= 0) return;
                int dx = f.CX - p.CX;
                if (Math.Abs(dx) <= p.BodyWidth * 1.1 || Math.Sign(dx) != dir)
                {
                    p.FaceTo(Math.Sign(dx) == 0 ? dir : Math.Sign(dx));
                    if (p.Play(a) && rnd.Next(2) == 0) EmoteBubble.Show(p, "heart");
                    return;
                }
                if (p.Facing != dir) return;                      // cos go zawrocilo - rezygnuje
                if (++n % 2 == 0) p.WalkTowards(dir);
                Later(500, step);
            };
            Later(500, step);
        }

        // ------------------------------------------------- 35. humor dnia: jak sie spalo, tak sie wstaje
        double DayMoodNow(Mind m)
        {
            if (m.DayAt == DateTime.MinValue) return 0;
            double h = (SoulNow - m.DayAt).TotalHours;
            return h < 0 || h >= 8 ? 0 : m.DayMood * (1 - h / 8);
        }
        double DayBias(Traits t) { Mind m; return SoulOn && minds.TryGetValue(t, out m) ? DayMoodNow(m) * 0.12 : 0; }

        void Woke(IPet p, Mind m, int now)
        {
            if (now - m.AsleepAt < (SoulSpeed > 1 ? 8000 : 20000)) return;          // krotka drzemka sie nie liczy
            var t = m.T;
            bool dreamt = m.Consolidated && m.LastDream != "", badDream = dreamt && m.DreamBad, shortSleep = t.Tired > 0.45;
            double q = (t.Happy - 0.5) * 0.3 + (m.Warmth - 0.5) * 0.2;
            if (shortSleep) q -= 0.45; else if (t.Tired < 0.15) q += 0.25;
            if (badDream) q -= 0.35; else if (dreamt) q += 0.15;
            if (soulAll.Any(o => o != p && o.Alive && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < 250 && Affinity(p, o) > 0.3)) q += 0.25;    // spal obok przyjaciela
            if (PropWarmNear(p)) q += 0.2;
            if (t.Cold > 0.6) q -= 0.2;
            if (t.Hunger > 0.7) q -= 0.15;
            q = Math.Max(-1, Math.Min(1, q));
            bool newDay = m.DayAt.Date != SoulNow.Date || (SoulNow - m.DayAt).TotalHours > 6;
            m.DayMood = newDay ? q : m.DayMood * 0.5 + q * 0.5;
            m.DayAt = SoulNow;
            if (q > 0.2) { m.Vigor = Math.Min(1, m.Vigor + 0.1); m.Stress = Math.Max(0, m.Stress - 0.05); }
            else if (q < -0.2) m.Stress = Math.Min(1, m.Stress + 0.1);
            Social.Log("dusza: HUMOR DNIA " + t.Name + " = " + m.DayMood.ToString("0.00", IC) + " (sen " + q.ToString("0.00", IC) + (shortSleep ? ", niewyspany" : "") + (badDream ? ", zly sen" : "") + ")");
            if (Math.Abs(q) < 0.3) return;
            Later(900, () =>
            {
                if (!p.Alive || p.Sleeping || !p.Free) return;
                if (q > 0) { if (!p.Play("proud")) p.Bop(); EmoteBubble.Show(p, rnd.Next(2) == 0 ? "note" : "star"); }
                else { if (!p.Play("huff")) p.Play("sad"); EmoteBubble.Show(p, badDream ? "moon" : "anger"); }
            });
            if (newDay || rnd.Next(3) == 0)
                QueueSay(p, m, q > 0 ? "dzien_dobry" : shortSleep ? "niewyspany" : "dzien_zly", 0.45, null, null, rnd.Next(2) == 0);
            Perceive(q > 0 ? "wyspany" : "niewyspany", t.Name, "", "");
        }

        // ------------------------------------------------- 36. dasy, godzenie sie, tesknota
        public void Offend(IPet victim, IPet culprit, double str)
        {
            if (victim == null || culprit == null || victim == culprit || !victim.Alive || !culprit.Alive || victim.Sleeping) return;
            var t = Of(victim); var m = SoulOf(victim);
            int now = Environment.TickCount;
            Sulk s;
            if (sulks.TryGetValue(victim, out s))
            {
                if (s.At == culprit) { s.Until += (int)(str * 60000); s.Str = Math.Min(1, s.Str + str * 0.5); }
                return;
            }
            double day = m != null ? DayMoodNow(m) : 0;
            double chance = str * (1.3 - t.Social * 0.5 - Math.Max(0, Affinity(victim, culprit)) * 0.6) * (t.Happy < 0.4 ? 1.3 : 1) * (day < -0.2 ? 1.3 : 1);
            if (rnd.NextDouble() > chance) return;
            int dur = (int)((45000 + str * 200000) * (1.3 - t.Social * 0.6) * (SoulSpeed > 1 ? 0.3 : 1));
            sulks[victim] = new Sulk { At = culprit, Since = now, Until = now + dur, Str = str, Cd = now + 2500 };
            int away = Math.Sign(victim.CX - culprit.CX);
            Later(400, () =>
            {
                if (!victim.Alive || victim.Sleeping || !victim.Free) return;
                victim.FaceTo(away == 0 ? -victim.Facing : away);                // odwraca sie plecami
                victim.Play("huff");
                EmoteBubble.Show(victim, "anger");
            });
            Bond(victim, culprit, -0.04);
            Social.Log("dasy: " + t.Name + " obrazil sie na " + Of(culprit).Name + " (na " + dur / 1000 + " s)");
            // sprawca z sumieniem pojdzie przeprosic
            var mc = SoulOf(culprit); var tc = Of(culprit);
            if (mc != null && (tc.Social > 0.45 || HasValue(mc, "przyjaźń") || Affinity(culprit, victim) > 0.3)) AddGoal(mc, "przepros", t.Name, 0.55 + tc.Social * 0.2);
        }

        bool Sulking(IPet a, IPet b) { Sulk s; return sulks.TryGetValue(a, out s) && s.At == b; }

        // czy obrazony przyjmie przeprosiny: im dluzej juz sie gniewa i im bardziej lubi, tym latwiej
        bool Forgives(IPet v, IPet c, Sulk s, int now)
        {
            double passed = (now - s.Since) / (double)Math.Max(1, s.Until - s.Since);
            var m = SoulOf(v);
            double will = passed * 0.8 + Of(v).Social * 0.3 + Math.Max(0, Affinity(v, c)) * 0.4 - s.Str * 0.3 + (m != null ? (m.Warmth - 0.5) * 0.3 : 0);
            return rnd.NextDouble() < will;
        }

        void SulkTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var kv in sulks.ToList())
            {
                IPet p = kv.Key; var s = kv.Value;
                if (!p.Alive || !s.At.Alive) { sulks.Remove(p); continue; }
                if (now - s.Until >= 0)
                {
                    // dasy mijaja same: krotkie skinienie w strone winowajcy
                    sulks.Remove(p);
                    Bond(p, s.At, 0.03);
                    if (Idle(p, busy) && SameLevel(p, s.At) && Math.Abs(p.CX - s.At.CX) < 600)
                    { p.FaceTo(Math.Sign(s.At.CX - p.CX)); if (!p.Play("nod")) p.Play("look"); EmoteBubble.Show(p, "dots"); }
                    Social.Log("dusza: " + Of(p).Name + " juz sie nie gniewa na " + Of(s.At).Name);
                    continue;
                }
                if (now - s.Cd < 0 || !Idle(p, busy) || !SameLevel(p, s.At)) continue;
                int dx = s.At.CX - p.CX;
                if (Math.Abs(dx) > 320) continue;
                var mc = SoulOf(s.At);
                if (mc != null && mc.Cur != null && mc.Cur.Kind == "przepros" && mc.Cur.Target == Of(p).Name) continue;    // idzie przeprosic: niech podejdzie
                s.Cd = now + 7000 + rnd.Next(5000);
                int away = dx == 0 ? -p.Facing : -Math.Sign(dx);
                if (Math.Abs(dx) < 200 && rnd.Next(100) < 60) { p.WalkTowards(away); EmoteBubble.Show(p, "anger"); }
                else { p.FaceTo(away); if (!p.Play("sulk") && !p.Play("huff")) EmoteBubble.Show(p, "dots"); }
            }
        }

        // spotkanie pary: dasy, powitanie po rozlace, zaproszenie do zabawy
        string LiveReact(IPet a, IPet b, int toB, double aff, int r)
        {
            int now = Environment.TickCount;
            long key = Key(a, b);
            int lm; bool had = lastMet.TryGetValue(key, out lm);
            lastMet[key] = now; missed.Remove(key);
            if (a.Sleeping || b.Sleeping) return null;
            if (Sulking(a, b) || Sulking(b, a))
            {
                IPet v = Sulking(a, b) ? a : b, c = v == a ? b : a;
                int away = Math.Sign(v.CX - c.CX); v.FaceTo(away == 0 ? -v.Facing : away);
                if (!v.Play("huff")) v.TurnAround();
                EmoteBubble.Show(v, "anger"); EmoteBubble.Show(c, "sweat");
                return "dasy, odwraca sie plecami";
            }
            reunionCalled.Remove(key);
            if (had && aff > 0.4 && now - lm > ReunionGap)
            {
                a.FaceTo(toB); b.FaceTo(-toB);
                if (!HugWithArms(a, b)) { if (!a.Play("hug")) a.Cuddle(); if (!b.Play("hug")) b.Cuddle(); }
                EmoteBubble.Show(a, "heart"); Later(250, () => EmoteBubble.Show(b, "heart"));
                HeartPuff.Burst((a.CX + b.CX) / 2, Math.Min(a.TopY, b.TopY) + 4, 8, false, ScaleK);
                Bond(a, b, 0.05); Cheer(a, 0.12); Cheer(b, 0.12);
                var ma = SoulOf(a);
                if (ma != null) { QueueSay(a, ma, "powitanie_przyjaciela", 0.6, "kto", Of(b).Name, false); Perceive("rozlaka", Of(a).Name, Of(b).Name, ""); }
                Excite();
                return "przytulanie po rozlace";
            }
            var ta = Of(a);
            if (ta.Playful > 0.55 && (ta.Bored > 0.3 || ta.Happy > 0.7) && r < 30) return Invite(a, b, toB);
            return null;
        }

        // przyjazn bez kontaktu powoli slabnie (najwyzej do poziomu "przyjaciel"), a dawno niewidziany przyjaciel budzi tesknote
        void BondDecay(List<IPet> all, int now)
        {
            int miss = SoulSpeed > 1 ? 120000 : 30 * 60000;
            for (int i = 0; i < all.Count; i++)
                for (int j = i + 1; j < all.Count; j++)
                {
                    IPet a = all[i], b = all[j];
                    long k = Key(a, b);
                    int lm; if (!lastMet.TryGetValue(k, out lm)) { lastMet[k] = now; continue; }
                    double aff = Affinity(a, b);
                    if (SameLevel(a, b) && Math.Abs(a.CX - b.CX) < 350)
                    {
                        // dawno niewidziany przyjaciel w zasiegu wzroku: biegnie sie przywitac (powitanie zrobi spotkanie); raz, potem zwykly kontakt
                        if (now - lm >= ReunionGap && aff > 0.4 && !a.Sleeping && !b.Sleeping && reunionCalled.Add(k))
                        {
                            IPet r = Idle(a, null) ? a : Idle(b, null) ? b : null, o = r == a ? b : a;
                            if (r != null) { r.RunTowards(Math.Sign(o.CX - r.CX)); EmoteBubble.Show(r, "!"); Social.Log("dusza: " + Of(r).Name + " widzi dawno niewidzianego przyjaciela " + Of(o).Name); continue; }
                        }
                        lastMet[k] = now; missed.Remove(k); reunionCalled.Remove(k);
                        continue;
                    }
                    if (now - lm < miss || aff <= 0.35) continue;
                    Bond(a, b, -Math.Min(0.004, aff - 0.35));
                    if (aff > 0.5 && missed.Add(k))
                        foreach (var x in new[] { a, b })
                        {
                            var m = SoulOf(x); IPet y = x == a ? b : a;
                            if (m == null || x.Sleeping) continue;
                            m.Emo[EMiss] = Math.Max(m.Emo[EMiss], 0.35);
                            QueueSay(x, m, "tesknota_za", 0.4, "kto", Of(y).Name, true);
                        }
                }
        }

        // ------------------------------------------------- 37. przestrzen osobista: samotnik trzyma dystans, wrogowie sie omijaja
        // kiedy zwierzaki moga stac w jednym miejscu: dotyk, para, opieka nad maluchem, grzanie sie
        static readonly string[] Kontakt = { "hug", "massage", "tickle", "nuzzle", "sit_lean", "kiss", "nose", "pet_", "lullaby", "feed", "protect", "cuddle", "lie_belly", "adult_carry", "baby_carried", "baby_ride", "walk_paired", "push_away", "gift", "serenade", "listen" };
        bool Bliskosc(IPet a, IPet b)
        {
            foreach (var p in new[] { a, b })
            {
                var xp = p as XmlPet; string an = xp != null ? xp.AnimName ?? "" : "";
                foreach (var k in Kontakt) if (an.StartsWith(k)) return true;
                if (xp != null && (xp.CarriedBy != null || !xp.Free && !p.Dragged)) return true;   // scena trzyma zwierzaka (Hold) albo jest niesiony
            }
            if (Of(a).Cold > 0.4 || Of(b).Cold > 0.4) return true;                                 // grzeja sie razem
            return false;
        }

        void SpaceTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (all.Count < 2) return;
            foreach (var p in all)
            {
                if (!Idle(p, busy)) continue;
                IPet near = null; int nd = int.MaxValue;
                foreach (var o in all)
                {
                    if (o == p || !o.Alive || !SameLevel(o, p)) continue;
                    int d = Math.Abs(o.CX - p.CX); if (d < nd) { nd = d; near = o; }
                }
                if (near == null) continue;
                var t = Of(p); var m = SoulOf(p);
                // nie stoja jedno na drugim (zaslanialyby sie), chyba ze bliskosc jest potrzebna
                if (nd < p.BodyWidth * 0.55 && !Bliskosc(p, near) && Cd(p, "rozstaw", now, 5000))
                {
                    int away = nd == 0 ? (rnd.Next(2) == 0 ? -1 : 1) : -Math.Sign(near.CX - p.CX);
                    var scr = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
                    if (away < 0 && p.CX - p.BodyWidth < scr.Left || away > 0 && p.CX + p.BodyWidth > scr.Right) away = -away;     // przy krawedzi w druga strone
                    p.WalkTowards(away);
                    Cd(near, "rozstaw", now, 5000);                  // drugi zostaje na miejscu
                    Social.Log("rozstawienie: " + t.Name + " odsuwa sie, zeby nie zaslaniac " + Of(near).Name);
                    continue;
                }
                if (nd < 2) continue;
                double aff = Affinity(p, near);
                bool enemy = aff < -0.35 || Sulking(p, near);
                double r = t.Social < 0.45 ? p.BodyWidth * (0.4 + (0.45 - t.Social) * 4) : 0;
                if (m != null && m.Stress > 0.6) r += p.BodyWidth * 0.5;                      // zestresowany tez woli miec miejsce
                if (aff > 0.3) r *= Math.Max(0, 1 - aff * 1.5);                                 // przyjaciel moze podejsc blisko
                if (Rain.On) r *= 0.5;                                                           // w deszczu razem razniej
                if (enemy) r = Math.Max(r, 300);
                if (nd >= r || !Cd(p, "dystans", now, 14000) || rnd.Next(100) >= 55) continue;
                p.WalkTowards(-Math.Sign(near.CX - p.CX));
                if (rnd.Next(2) == 0) EmoteBubble.Show(p, enemy ? "anger" : t.Social < 0.3 ? "dots" : "sweat");
                Social.Log("dystans: " + t.Name + " odsuwa sie od " + Of(near).Name);
            }
        }

        // ------------------------------------------------- 38. pamiec miejsc: gdzie bylo dobrze, a gdzie zle
        static int PlaceIdx(int x) { var vs = SystemInformation.VirtualScreen; return Math.Max(0, Math.Min(Mind.PlaceN - 1, (int)((x - vs.Left) * (double)Mind.PlaceN / Math.Max(1, vs.Width)))); }
        static int PlaceX(int i) { var vs = SystemInformation.VirtualScreen; return vs.Left + (int)((i + 0.5) * vs.Width / Mind.PlaceN); }
        static bool PlaceReachable(IPet p, int i)
        {
            var here = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1)));
            return Screen.FromPoint(new Point(PlaceX(i), Math.Max(0, p.Feet - 1))).Equals(here);
        }

        void PlaceMark(IPet p, Mind m, double v)
        {
            if (p.Dragged || !OnFloor(p)) return;
            int i = PlaceIdx(p.CX);
            m.Places[i] = Math.Max(-1, Math.Min(1, m.Places[i] + v * 0.3));
            if (i > 0) m.Places[i - 1] = Math.Max(-1, Math.Min(1, m.Places[i - 1] + v * 0.1));
            if (i < Mind.PlaceN - 1) m.Places[i + 1] = Math.Max(-1, Math.Min(1, m.Places[i + 1] + v * 0.1));
        }

        int BestPlace(IPet p, Mind m)
        {
            if (!OnFloor(p)) return -1;
            int here = PlaceIdx(p.CX), best = -1; double bv = 0.4;
            for (int i = 0; i < Mind.PlaceN; i++)
                if (Math.Abs(i - here) >= 2 && m.Places[i] > bv && PlaceReachable(p, i)) { bv = m.Places[i]; best = i; }
            return best;
        }

        // zle miejsce: rozglada sie niespokojnie i odchodzi tam, gdzie lepiej
        bool AvoidBadPlace(IPet p, int now)
        {
            var m = SoulOf(p);
            if (m == null || !OnFloor(p) || !Idle(p, null)) return false;
            int i = PlaceIdx(p.CX);
            if (m.Places[i] > -0.35 || !Cd(p, "zle-miejsce", now, 45000) || rnd.Next(100) >= 50) return false;
            double l = i > 1 ? m.Places[i - 2] : -9, r = i < Mind.PlaceN - 2 ? m.Places[i + 2] : -9;
            int dir = l > r ? -1 : 1;
            p.Play("look");
            EmoteBubble.Show(p, "sweat");
            Later(1500, () => { if (p.Alive && p.Free && !p.Sleeping) p.WalkTowards(dir); });
            if (rnd.Next(100) < 35) QueueSay(p, m, "miejsce_zle", 0.4, null, null, true);
            Social.Log("dusza: " + m.T.Name + " nie lubi tego miejsca, odchodzi");
            return true;
        }

        // ------------------------------------------------- 39. zaproszenie do zabawy: drugi przyjmuje albo odmawia, po swojemu
        public string Invite(IPet a, IPet b, int toB)
        {
            int now = Environment.TickCount;
            if (a.Sleeping || b.Sleeping || !a.Free || !b.Free || !Cd(a, "zaproszenie", now, SoulSpeed > 1 ? 15000 : 60000)) return null;
            Traits ta = Of(a), tb = Of(b);
            Mind ma = SoulOf(a), mb = SoulOf(b);
            a.FaceTo(toB); b.FaceTo(-toB);
            if (!a.Play("wave")) a.Bop();
            EmoteBubble.Show(a, Ball.All.Count > 0 ? "ball" : "note");
            if (ma != null && rnd.Next(100) < 40) QueueSay(a, ma, "zabawa_zaproszenie", 0.4, "kto", tb.Name, false);
            bool sulk = Sulking(b, a);
            double will = 0.3 + tb.Playful * 0.45 + Affinity(a, b) * 0.35 + (tb.Happy - 0.5) * 0.5 - tb.Tired * 0.6
                          - (tb.Hunger > 0.6 ? 0.25 : 0) - (tb.Cold > 0.6 ? 0.15 : 0);
            if (mb != null) will += DayMoodNow(mb) * 0.25 - mb.Stress * 0.2 - (mb.Cur != null ? 0.3 : 0);
            bool yes = !sulk && rnd.NextDouble() < will;
            string why = sulk ? "obraza" : tb.Tired > 0.65 ? "zmeczenie" : tb.Hunger > 0.6 ? "glod" : mb != null && mb.Cur != null ? "zajety" : "humor";
            Later(1200, () =>
            {
                if (!a.Alive || !b.Alive || a.Sleeping || b.Sleeping) return;
                if (yes)
                {
                    if (!b.Play("nod")) b.Bop();
                    EmoteBubble.Show(b, "star");
                    Fun(a, 0.25); Fun(b, 0.25); Bond(a, b, 0.05); Cheer(a, 0.06); Cheer(b, 0.06); Excite();
                    Social.Log("wspolna zabawa: " + ta.Name + " i " + tb.Name);
                    Later(900, () => PlayTogether(a, b));
                }
                else
                {
                    int away = Math.Sign(b.CX - a.CX);
                    if (why == "obraza" || why == "humor") { b.FaceTo(away == 0 ? -b.Facing : away); if (!b.Play("huff")) b.TurnAround(); }
                    else b.Play("headshake");
                    EmoteBubble.Show(b, why == "zmeczenie" ? "zzz" : why == "glod" ? "hungry" : why == "zajety" ? "goal" : why == "obraza" ? "anger" : "dots");
                    if (mb != null) QueueSay(b, mb, "odmowa_zabawy_" + why, 0.5, "kto", ta.Name, false);
                    Later(900, () => { if (a.Alive && a.Free && !a.Sleeping) { if (!a.Play("sad")) a.TurnAround(); EmoteBubble.Show(a, "sweat"); } });
                    Cheer(a, -0.05);
                    Social.Log("odmowa zabawy: " + tb.Name + " nie chce sie bawic z " + ta.Name + " (" + why + ")");
                }
            });
            return yes ? "zaproszenie do zabawy, zgoda" : "zaproszenie do zabawy, odmowa (" + why + ")";
        }

        void PlayTogether(IPet a, IPet b)
        {
            if (!a.Alive || !b.Alive || !a.Free || !b.Free || a.Sleeping || b.Sleeping) return;
            int k = rnd.Next(3);
            if (k == 0 && Social.Instance != null && Social.Instance.StartChase(b, a)) return;            // berek: zaproszony goni
            if (k == 1)                                                                                    // taniec we dwoje
            {
                a.Bop(); b.Bop(); EmoteBubble.Show(a, "note");
                Later(1500, () => { if (a.Alive && b.Alive && !a.Sleeping && !b.Sleeping) { a.Bop(); b.Bop(); EmoteBubble.Show(b, "note"); } });
                return;
            }
            int dir = Math.Sign(b.CX - a.CX); if (dir == 0) dir = 1;                                         // zabawa w zabke
            int dist = a.BodyWidth + b.BodyWidth;
            a.HopOver(dir, dist); EmoteBubble.Show(a, "star");
            Later(1500, () => { if (b.Alive && b.Free && !b.Sleeping) { b.HopOver(-dir, dist); EmoteBubble.Show(b, "star"); } });
        }

        // ------------------------------------------------- 40. deszcz (stan z Pogoda.cs: Rain.On)
        void RainTick(List<IPet> all, int now)
        {
            bool on = Rain.On;
            if (on == wasRaining) return;
            wasRaining = on;
            foreach (var p in all)
            {
                if (p.Sleeping) continue;
                var q = p; var t = Of(p);
                if (on) Later(300 + rnd.Next(1500), () => { if (q.Alive && q.Free && !q.Sleeping) { q.Play("look"); EmoteBubble.Show(q, t.Playful > 0.6 ? "note" : t.Brave < 0.35 ? "sweat" : "?"); } });
                else Later(800 + rnd.Next(2500), () => { if (q.Alive && q.Free && !q.Sleeping) { if (!q.Play("shake")) q.Bop(); Social.Log("otrzasa sie po deszczu: " + Of(q).Name); } });
            }
        }

        // w deszczu: strachliwy albo towarzyski przysiada blisko przyjaciela, ciekawski patrzy w niebo
        bool RainThink(IPet p, List<IPet> all, int now)
        {
            if (!Rain.On || !Idle(p, null) || !Cd(p, "deszcz", now, 30000) || rnd.Next(100) >= 40) return false;
            var t = Of(p);
            if (t.Brave < 0.45 || t.Social > 0.6)
            {
                IPet f = FriendNear(p, all, 0.15, 900);
                if (f != null) SitBy(p, f, "sit", now); else p.Play("sit_front");
                return true;
            }
            if (t.Curious > 0.5) { p.Play("gaze"); EmoteBubble.Show(p, "?"); return true; }
            return false;
        }
    }

    // ------------------------------------------------- czerwona kropka lasera
    class LaserDot : AlphaForm
    {
        public static LaserDot Instance;
        public Point Spot { get; private set; } public bool HasSpot;
        readonly Timer timer;
        readonly Bitmap bmp;
        const int S = 22;

        public LaserDot()
        {
            Instance = this;
            Text = "laser";
            CacheBitmap = true;
            bmp = new Bitmap(S, S, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
            for (int y = 0; y < S; y++)
                for (int x = 0; x < S; x++)
                {
                    double d = Math.Sqrt((x - S / 2 + 0.5) * (x - S / 2 + 0.5) + (y - S / 2 + 0.5) * (y - S / 2 + 0.5));
                    double core = Math.Max(0, Math.Min(1, 3.2 - d)), glow = Math.Max(0, 1 - d / (S / 2.0));
                    int a = (int)Math.Min(255, core * 255 + glow * glow * 150);
                    int r = 255, g = (int)(40 + core * 180), bl = (int)(40 + core * 160);
                    bmp.SetPixel(x, y, Color.FromArgb(a, r, Math.Min(255, g), Math.Min(255, bl)));
                }
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => { timer.Stop(); if (Instance == this) Instance = null; };
        }

        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); timer.Start(); }

        void Step()
        {
            Point c = Cursor.Position;
            int floor = Screen.FromPoint(c).WorkingArea.Bottom;
            var s = Ground2.FindLanding(null, c.X, c.Y, floor + 1, true);
            if (s == null) { HasSpot = false; return; }
            Spot = new Point(c.X, s.Y); HasSpot = true;
            Draw(bmp, 255, c.X - S / 2, s.Y - S / 2 - 2);
        }
    }
}

