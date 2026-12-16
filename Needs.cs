// Potrzeby zwierzakow: glod, nuda, zimno, czystosc i humor zalezny od nich; proszenie o pomoc, sztuczki za nagrode,
// zachowania gatunkowe (lis chowa zapasy, jez nocny marek, kot ostrzy pazury, owca sie pasie),
// kolysanka przy pozytywce i upodobania (ulubiony utwor, ulubione miejsce).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // ------------------------------------------------- slady pazurow kota (znikaja po chwili)
    class ScratchMark : AlphaForm
    {
        readonly Bitmap bmp;
        readonly Timer timer;
        readonly int left, top;
        int age;

        ScratchMark(int cx, int y, int k)
        {
            Text = "pazury";
            CacheBitmap = true;
            int w = 14 * k, h = 12 * k;
            bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            using (var pen = new Pen(Color.FromArgb(210, 250, 245, 235), Math.Max(1f, k * 0.8f)))
            using (var sh = new Pen(Color.FromArgb(120, 40, 30, 30), Math.Max(1f, k * 0.8f)))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                float aw = h * 191f / 200;                    // rysunkowe trzy zadrapania z obrysem
                if (!Przedmioty.Draw(g, "slady-pazurow", new RectangleF((w - aw) / 2, 0, aw, h)))
                for (int i = 0; i < 3; i++)
                {
                    float x = (2 + i * 4) * k;
                    g.DrawLine(sh, x + k * 0.6f, k, x + 2.6f * k, h - k);
                    g.DrawLine(pen, x, k, x + 2 * k, h - k);
                }
            }
            left = cx - w / 2; top = y;
            timer = new Timer { Interval = 100 };
            timer.Tick += (s, e) =>
            {
                age += 100;
                if (age > 20000) { timer.Stop(); Close(); return; }
                Draw(bmp, (byte)(age > 16000 ? 255 * (20000 - age) / 4000 : 255), left, top);
            };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public static void Put(int cx, int y, int k)
        {
            var m = new ScratchMark(cx, y, k);
            m.Show();
            m.Draw(m.bmp, 255, m.left, m.top);
            m.timer.Start();
        }
    }

    partial class Life
    {
        public static bool NeedsOn = true;        // glod, nuda, zimno, czystosc
        public static bool NeedsFast;             // test: potrzeby rosna 40x szybciej

        class Ask { public string Need; public int Until; public double Start; }
        class Stash { public int X, Y; public int At; }

        readonly Dictionary<IPet, Ask> asking = new Dictionary<IPet, Ask>();
        readonly Dictionary<IPet, KeyValuePair<string, int>> lastTrick = new Dictionary<IPet, KeyValuePair<string, int>>();
        readonly Dictionary<IPet, int> nextTrick = new Dictionary<IPet, int>();
        readonly Dictionary<IPet, Stash> stashes = new Dictionary<IPet, Stash>();
        readonly Dictionary<IPet, int> bedUntil = new Dictionary<IPet, int>();
        int needsAt, lullabyAt = Environment.TickCount;
        string favSongSeen = "";

        static readonly string[] Tricks = { "bop", "turn", "wave", "stomp" };
        static readonly Dictionary<string, string> TrickNames = new Dictionary<string, string>
            { { "bop", "podskok" }, { "turn", "obrót" }, { "wave", "machanie" }, { "stomp", "tupanie" } };

        static bool IsKind(IPet p, string name) { return Kind(p).IndexOf(name, StringComparison.OrdinalIgnoreCase) >= 0; }
        static bool IsFox(IPet p) { return IsKind(p, "Rudka"); }
        static bool IsCat(IPet p) { return IsKind(p, "Mruczek"); }
        static bool IsHedgehog(IPet p) { return IsKind(p, "Tuptu"); }

        public static bool Lullaby { get { return XmasMusic.Playing && XmasMusic.Sound == 1; } }
        public static bool RobotMusic { get { return XmasMusic.Playing && XmasMusic.Sound == 2; } }

        public double Bladder(IPet p) { double v; bladder.TryGetValue(p, out v); return Math.Min(1, v); }

        // jez jest nocnym markiem: w dzien meczy sie szybko, wieczorem i w nocy prawie wcale
        double TiredMul(IPet p)
        {
            int h = DateTime.Now.Hour;
            double m;
            if (IsHedgehog(p)) m = (h >= 19 || h < 6) ? 0.4 : 2.2;
            else m = Night ? 2 : 1;
            if (Lullaby) m *= 3;                 // kolysanka usypia
            return m;
        }

        // do jakiego humoru zwierzak wraca, gdy nic sie nie dzieje: zadbany jest pogodny, zaniedbany markotny
        double MoodTarget(Traits t)
        {
            if (!NeedsOn) return 0.55;
            double worst = Math.Max(Math.Max(t.Hunger, t.Bored), Math.Max(t.Cold, t.Dirty));
            double avg = (t.Hunger + t.Bored + t.Cold + t.Dirty) / 4;
            return Math.Max(0.12, 0.72 - 0.3 * avg - 0.3 * worst * worst + t.UserBond * 0.08);
        }

        // cos fajnego sie stalo - nuda spada
        void Fun(IPet p, double amount)
        {
            Traits t;
            if (!traits.TryGetValue(p, out t)) return;
            t.Bored = Math.Max(0, t.Bored - amount);
        }

        void Feed(IPet p, double amount)
        {
            var t = Of(p);
            t.Hunger = Math.Max(0, t.Hunger - amount);
        }

        // ------------------------------------------------- co sekunde
        void NeedsTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!worldTimers.Due("needsAt",now,1000)) return;
            double dt = needsAt == 0 ? 1 : Math.Min(5, (now - needsAt) / 1000.0);
            needsAt = now;
            LullabyTick(all, now, busy);
            FavSongTick(all, now, busy);
            RestoreProps();                  // zapisane rzeczy wracaja zawsze, takze gdy potrzeby sa wylaczone
            if (!NeedsOn) return;
            ProsbyTick(all, now);            // prosby o brakujace rzeczy (ognisko, miski, lozko...)
            double sp = NeedsFast ? 40 : 1;
            int snow = SnowOverlay.Level;
            foreach (var p in all)
            {
                var t = Of(p);
                if (t.FavSpot < 0) t.FavSpot = rnd.NextDouble();
                if (string.IsNullOrEmpty(t.FavSong) && XmasMusic.Count > 0) t.FavSong = XmasMusic.TitleOf(XmasMusic.Files[rnd.Next(XmasMusic.Count)]);
                double awake = p.Sleeping ? 0.3 : 1;

                // glod: pelny po ok. 40 minutach (lakomczuch szybciej, mlode szybciej)
                t.Hunger = Math.Min(1, t.Hunger + dt * sp * awake * (0.8 + t.Greedy * 0.4) * (t.Baby ? 1.3 : 1) / (40 * 60.0));
                var sheep = p as XmlPet;
                if (p.IsSheep && sheep != null && sheep.Eating) t.Hunger = Math.Max(Math.Min(t.Hunger, SelfCare[NHunger] ? 0 : 0.45), t.Hunger - dt / 45.0);     // owca naje sie trawa

                // nuda: pelna po ok. 15-25 minutach bez zabawy
                if (!p.Sleeping) t.Bored = Math.Min(1, t.Bored + dt * sp * (0.6 + t.Playful * 0.6) / (20 * 60.0));
                if (dancing && !p.Sleeping) t.Bored = Math.Max(0, t.Bored - dt / 120.0);

                // zimno: tylko gdy pada snieg; grzeja lampki i koledzy obok, owce chroni welna
                bool warm = (Lights.Shown && UnderLights(p)) | PropWarm(p, t, dt);
                bool huddle = false;
                foreach (var o in all) if (o != p && SameLevel(o, p) && Math.Abs(o.CX - p.CX) < p.BodyWidth * 1.6) { huddle = true; break; }
                if (snow > 0 && !warm)
                    t.Cold = Math.Min(1, t.Cold + dt * sp * snow * (p.IsSheep ? 0.4 : 1) * (huddle ? 0.3 : 1) / (3 * 10 * 60.0));
                else t.Cold = Math.Max(0, t.Cold - dt * (warm ? 1 / 25.0 : 1 / 90.0));
                if (huddle && snow > 0) t.Cold = Math.Max(0, t.Cold - dt / 200.0);

                // czystosc: brud schodzi powoli sam, szybciej na sniegu
                if (t.Dirty > 0) t.Dirty = Math.Max(0, t.Dirty - dt * (snow > 0 ? 1 / 120.0 : SelfCare[NDirty] ? 1 / 600.0 : 0));

                // glodny i zmarzniety chodzi wolniej
                double slow = 1 - 0.25 * Math.Max(0, t.Hunger - 0.6) / 0.4 - 0.15 * Math.Max(0, t.Cold - 0.6) / 0.4;
                p.SetSpeed(t.SpeedMul * slow * SoulSlow(p));

                if (p.Sleeping || p.Dragged) continue;
                if (fetching.ContainsKey(p)) continue;
                if (ErrandTick(p, t, now, busy)) continue;
                HungerActs(p, t, all, now, busy);
                if(!SoulOn) BoredActs(p, t, all, now, busy);
                ColdActs(p, t, all, now, busy);
                DirtyActs(p, t, all, now, busy);
                MoodActs(p, t, now, busy);
                TrickTick(p, t, now, busy);
                SpeciesTick(p, t, all, now, busy);
                AskTick(p, t, now, busy);
            }
            StashTheft(all, now, busy);
            PropsTick(all, now, busy, dt);
            WorldTick(all, now, busy, dt);
        }

        // ------------------------------------------------- 1. glod
        void HungerActs(IPet p, Traits t, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (t.Hunger < 0.7 || !p.Free || busy(p)) return;
            var bowl = Find<Bowl>();
            if (bowl != null && bowl.Food > 0 && SameFloor(p, bowl)) { GoTo(p, bowl, now); return; }
            foreach (var o in Prop.All) { var pl = o as Plant; if (pl != null && !pl.IsDisposed && pl.FoodFor(Atlas.Species(p)) && SameFloor(p, pl)) { GoTo(p, pl, now); return; } }      // jablko z wlasnej jablonki
            if (p.IsSheep && Cd(p, "skubie", now, 20000)) { p.Eat(); return; }                 // owca po prostu sie pasie
            if (IsFox(p) && stashes.ContainsKey(p)) return;                                    // lis idzie po zapas (SpeciesTick)
            if (Cd(p, "burczy", now, 45000))
            {
                EmoteBubble.Show(p, "hungry");
                if (!p.Play("sniff")) p.Play("look");
                Social.Log("glodny: " + t.Name + " (" + t.Hunger.ToString("0.00") + ")");
            }
            if (SelfCare[NHunger])
            {
                // radzi sobie sam: znajduje jablko
                if (t.Hunger > 0.8 && Cd(p, "sam-jablko", now, 4 * 60000)) { DropApple(p.CX + p.Facing * 30 * ScaleK); Social.Log("sam znalazl sobie jablko: " + t.Name); }
            }
            else if (t.Hunger > 0.85) StartAsk(p, t, "hunger", now);
        }

        // ------------------------------------------------- 2. nuda
        void BoredActs(IPet p, Traits t, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (t.Bored < 0.75 || !p.Free || busy(p) || t.Tired > 0.85) return;
            if (!Cd(p, "nudzi", now, 30000)) return;
            var toy = Find<SpinTop>();
            if (toy != null && !toy.InAir && SameFloor(p, toy)) { GoTo(p, toy, now); return; }
            // pilka w poblizu: biegnie do niej (reszte zrobi kopanie pilki)
            foreach (var b in Ball.All)
                if (!b.IsDisposed && b.Grounded && Math.Abs(b.Bottom - p.Feet) < 10 && Math.Abs(b.CX - p.CX) < 1200)
                { p.RunTowards(Math.Sign(b.CX - p.CX)); EmoteBubble.Show(p, "ball"); return; }
            if (!SelfCare[NBored])
            {
                // bez pomocy czlowieka sam sie nie rozerwie
                EmoteBubble.Show(p, "dots");
                if (!p.Play("sit") && !p.Play("wait")) p.Play("look");     // z nudow przysiada
                if (t.Bored > 0.85) StartAsk(p, t, "bored", now);
                return;
            }
            // zaczepia kolege do zabawy
            IPet mate = null; int best = int.MaxValue;
            foreach (var o in all)
            {
                if (o == p || !o.Free || o.Sleeping || !SameLevel(o, p) || Affinity(p, o) < -0.3) continue;
                int d = Math.Abs(o.CX - p.CX);
                if (d < best && d < 900) { best = d; mate = o; }
            }
            if (mate != null && rnd.Next(100) < 70)
            {
                int dir = Math.Sign(mate.CX - p.CX); if (dir == 0) dir = 1;
                p.RunTowards(dir);
                EmoteBubble.Show(p, "note");
                var m = mate;
                Later(1600, () =>
                {
                    if (!p.Alive || !m.Alive || m.Sleeping) return;
                    p.Bop(); EmoteBubble.Show(m, "!");
                    Later(500, () => { if (m.Alive && m.Free) { m.Bop(); m.RunTowards(-dir); } });
                    Fun(p, 0.3); Fun(m, 0.2); Bond(p, m, 0.02);
                });
                Social.Log("nudzi sie, zaczepia do zabawy: " + t.Name + " -> " + Of(mate).Name);
                return;
            }
            // psotnik sam znajduje sobie pilke
            if (t.Bored > 0.9 && t.Playful > 0.5 && Ball.All.Count == 0 && Cd(p, "znajduje-pilke", now, 10 * 60000))
            {
                if (Have("piłka") > 0 && TakeToyOut("piłka")) Social.Log("z nudow wyjal pilke ze skrzyni: " + t.Name);
                else
                {
                    var b = new Ball(p.CX + p.Facing * p.BodyWidth, p.TopY - 30 * ScaleK, ScaleK);
                    b.Start(p.Facing * 3 * ScaleK, 0);
                    Social.Log("z nudow znalazl pilke: " + t.Name);
                }
                EmoteBubble.Show(p, "ball");
                return;
            }
            EmoteBubble.Show(p, "dots");
            if (!p.Play("sit") && !p.Play("wait")) p.Play("look");
            if (t.Bored > 0.85) StartAsk(p, t, "bored", now);
        }

        // ------------------------------------------------- 3. zimno
        void ColdActs(IPet p, Traits t, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (t.Cold < 0.6 || !p.Free || busy(p)) return;
            var fire = Find<Fire>(); var rug = Find<Blanket>();
            if (fire != null && fire.Burning && SameFloor(p, fire))
            {
                if (Math.Abs(fire.CX - p.CX) > p.BodyWidth * 2) GoTo(p, fire, now);
                return;                                                     // siedzi przy ogniu i sie grzeje
            }
            if (rug != null && (rug.Sleeper == null || rug.Sleeper == p) && SameFloor(p, rug))
            {
                if (Math.Abs(rug.CX - p.CX) > rug.PixW / 3) GoTo(p, rug, now);
                return;
            }
            var hut = Find<Hut>();
            if (hut != null && hut.Done && SameFloor(p, hut))                 // w domku cieplo: idzie tam i zostaje
            {
                if (!InHut(p)) GoTo(p, hut, now);
                return;
            }
            var bunk = BunkFor(p, t.Baby);
            if (bunk != null && t.Tired > 0.4) { GoTo(p, bunk, now); return; }   // w lozku pod kocykiem tez sie ogrzeje
            // zgasle ognisko rozpalaja chetniej (juz przy lekkim chlodzie); nowe buduja dopiero, gdy jest naprawde zimno
            if (SelfCare[NCold] && (t.Cold > 0.7 || (fire != null && !fire.Burning && t.Cold > 0.35)))
            {
                // radzi sobie sam: rozpala ognisko, ale potrzebuje na nie patykow i kamieni z zapasow
                bool relight = fire != null;
                if (relight && fire.Burning) return;                         // pali sie, tylko zwierzak jest gdzie indziej
                if (relight ? Have("patyk") >= 1 : Have("patyk") >= 3 && Have("kamień") >= 2)
                {
                    if (Cd(p, "rozpala", now, 25000))
                    {
                        if (relight) { Take("patyk", 1); fire.Fuel = 100; if (SameFloor(p, fire)) GoTo(p, fire, now); }
                        else { Take("patyk", 3); Take("kamień", 2); PlaceProp("ognisko", p.CX + p.Facing * (p.BodyWidth + 20 * ScaleK)); }
                        EmoteBubble.Show(p, "!");
                        Social.Log((relight ? "dolozyl patyk i rozpalil ognisko: " : "zbudowal ognisko z 3 patykow i 2 kamieni: ") + t.Name);
                        return;
                    }
                }
                else Want(Have("patyk") < (relight ? 1 : 3) ? "patyk" : "kamień", now);
            }
            if (!Cd(p, "marznie", now, 22000)) return;
            EmoteBubble.Show(p, "snow");
            if (!p.Play("shake")) p.Dizzy();
            // idzie sie ogrzac: pod lampki albo do najblizszego kolegi
            int cx;
            if (Lights.Shown && CableAbove(p, 2000, out cx) && Math.Abs(cx - p.CX) > 60) { var q = p; int d = Math.Sign(cx - p.CX); Later(1300, () => { if (q.Alive && q.Free) q.WalkTowards(d); }); }
            else
            {
                IPet near = null; int best = int.MaxValue;
                foreach (var o in all) { if (o == p || !SameLevel(o, p)) continue; int d = Math.Abs(o.CX - p.CX); if (d < best) { best = d; near = o; } }
                if (near != null && best > p.BodyWidth * 1.3) { var q = p; int d = Math.Sign(near.CX - p.CX); Later(1300, () => { if (q.Alive && q.Free) q.RunTowards(d); }); }
            }
            Social.Log("marznie: " + t.Name + " (" + t.Cold.ToString("0.00") + ")");
            if (t.Cold > 0.9) StartAsk(p, t, "cold", now);
        }

        // ------------------------------------------------- 4. czystosc
        public void GotDirty(IPet p, double how)
        {
            var t = Of(p);
            t.Dirty = Math.Min(1, Math.Max(t.Dirty, how));
        }

        void DirtyActs(IPet p, Traits t, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (t.Dirty < 0.3) return;
            // koledzy omijaja brudasa
            foreach (var o in all)
            {
                if (o == p || !o.Free || o.Sleeping || busy(o) || !SameLevel(o, p) || Math.Abs(o.CX - p.CX) > p.BodyWidth * 1.8) continue;
                if (!Cd(o, "fuj" + p.GetHashCode(), now, 40000)) continue;
                int away = o.CX >= p.CX ? 1 : -1;
                EmoteBubble.Show(o, "stink");
                o.WalkTowards(away);
                Bond(o, p, -0.01);
            }
            if (!p.Free || busy(p)) return;
            var tub = Find<Tub>();
            if (tub != null && tub.Water > 0 && SameFloor(p, tub)) { GoTo(p, tub, now); return; }
            if (!SelfCare[NDirty]) { if (t.Dirty > 0.5) StartAsk(p, t, "dirty", now); return; }      // czeka na kapiel od czlowieka
            bool cat = IsCat(p);
            if (!Cd(p, "myje", now, cat ? 15000 : 50000)) return;
            // kot myje sie sam i dokladnie, reszta tylko sie otrzepuje
            if (!p.Play("shake")) p.Dizzy();
            EmoteBubble.Show(p, cat ? "star" : "stink");
            t.Dirty = Math.Max(0, t.Dirty - (cat ? 0.5 : 0.2));
            if (t.Dirty <= 0.01) { Cheer(p, 0.05); Social.Log("znowu czysty: " + t.Name); }
        }

        // ------------------------------------------------- 5. humor: zaniedbany stroi fochy, zadbany lgnie do czlowieka
        void MoodActs(IPet p, Traits t, int now, Func<IPet, bool> busy)
        {
            if (!p.Free || busy(p) || IdleSeconds() > 120) return;
            int cx = Cursor.Position.X;
            if (t.Happy < 0.2 && Math.Abs(cx - p.CX) < 500 && Cd(p, "foch", now, 5 * 60000))
            {
                int away = p.CX >= cx ? 1 : -1;
                EmoteBubble.Show(p, "anger");
                p.FaceTo(away); p.WalkTowards(away);
                Social.Log("gorszy humor, szuka spokoju: " + t.Name);
            }
            else if (t.Happy > 0.8 && t.UserBond > 0.3 && Math.Abs(cx - p.CX) < 700 && Math.Abs(cx - p.CX) > 80 && Cd(p, "lgnie", now, 6 * 60000))
            {
                p.WalkTowards(Math.Sign(cx - p.CX));
                EmoteBubble.Show(p, "heart");
            }
        }

        // ------------------------------------------------- 7. proszenie o pomoc
        void StartAsk(IPet p, Traits t, string need, int now)
        {
            if (asking.ContainsKey(p) || IdleSeconds() > 90) return;
            if (!Cd(p, "prosi", now, 3 * 60000)) return;
            asking[p] = new Ask { Need = need, Until = now + 60000, Start = NeedValue(t, need) };
            Social.Log("prosi o pomoc (" + need + "): " + t.Name);
        }

        static double NeedValue(Traits t, string need)
        {
            switch (need) { case "hunger": return t.Hunger; case "bored": return t.Bored; case "cold": return t.Cold; default: return t.Dirty; }
        }

        void AskTick(IPet p, Traits t, int now, Func<IPet, bool> busy)
        {
            Ask a;
            if (!asking.TryGetValue(p, out a)) return;
            double v = NeedValue(t, a.Need);
            if (v < a.Start - 0.2)
            {
                // prosba spelniona: wdziecznosc i wiecej zaufania
                asking.Remove(p);
                t.UserBond = Math.Min(1, t.UserBond + 0.06);
                Cheer(p, 0.1);
                EmoteBubble.Show(p, "heart");
                var q = p; Later(900, () => { if (q.Alive) { q.Bop(); EmoteBubble.Show(q, "star"); } });
                Social.Log("prosba spelniona, dziekuje: " + t.Name + " (przywiazanie " + t.UserBond.ToString("0.00") + ")");
                return;
            }
            if (now - a.Until >= 0) { asking.Remove(p); t.UserBond = Math.Max(0, t.UserBond - 0.01); return; }
            if (!p.Free || busy(p) || !Cd(p, "prosi-krok", now, 6000)) return;
            int cx = Cursor.Position.X, dx = cx - p.CX;
            if (Math.Abs(dx) > p.BodyWidth) p.WalkTowards(Math.Sign(dx)); else p.FaceTo(dx >= 0 ? 1 : -1);
            EmoteBubble.Show(p, a.Need == "hunger" ? "apple" : a.Need == "bored" ? "ball" : a.Need == "cold" ? "snow" : "sweat");
            // wytresowany prosi sztuczka
            if (!string.IsNullOrEmpty(t.Trick) && rnd.NextDouble() < t.TrickSkill) { var q = p; Later(1500, () => { if (q.Alive && q.Free) DoTrick(q, Of(q).Trick, false); }); }
        }

        // ------------------------------------------------- 8. sztuczki za nagrode
        void DoTrick(IPet p, string trick, bool remember)
        {
            switch (trick)
            {
                case "bop": p.Bop(); break;
                case "turn": p.TurnAround(); Later(500, () => { if (p.Alive && p.Free) p.TurnAround(); }); break;
                case "wave": if (!p.Play("wave")) p.Greet(); break;
                case "stomp": if (!p.Play("stomp")) p.Bop(); break;
            }
            if (remember) lastTrick[p] = new KeyValuePair<string, int>(trick, Environment.TickCount);
        }

        void TrickTick(IPet p, Traits t, int now, Func<IPet, bool> busy)
        {
            int at;
            if (!nextTrick.TryGetValue(p, out at)) { nextTrick[p] = now + 20000 + rnd.Next(40000); return; }
            if (now - at < 0 || !p.Free || busy(p) || IdleSeconds() > 60) return;
            nextTrick[p] = now + (int)((45000 + rnd.Next(60000)) * (1.3 - t.Playful * 0.6));
            // wyuczona sztuczke pokazuje czesciej, zwlaszcza gdy kursor jest blisko
            bool near = Math.Abs(Cursor.Position.X - p.CX) < 400;
            string trick = !string.IsNullOrEmpty(t.Trick) && rnd.NextDouble() < 0.3 + t.TrickSkill * 0.6 ? t.Trick : Tricks[rnd.Next(Tricks.Length)];
            if (!near && rnd.Next(100) < 50) return;
            DoTrick(p, trick, true);
        }

        // klikniecie tuz po sztuczce = pochwala; zwraca true, gdy to byla pochwala
        bool PraiseTrick(IPet p, int now)
        {
            KeyValuePair<string, int> lt;
            if (!lastTrick.TryGetValue(p, out lt) || now - lt.Value > 3500) return false;
            lastTrick.Remove(p);
            var t = Of(p);
            if (t.Trick != lt.Key) { t.Trick = lt.Key; t.TrickSkill = Math.Min(t.TrickSkill, 0.1); }
            t.TrickSkill = Math.Min(1, t.TrickSkill + 0.12);
            t.UserBond = Math.Min(1, t.UserBond + 0.02);
            Fun(p, 0.15);
            EmoteBubble.Show(p, "star");
            Note(p, "praised");
            Social.Log("pochwala za sztuczke: " + t.Name + " - " + TrickNames[t.Trick] + " (" + t.TrickSkill.ToString("0.00") + ")");
            return true;
        }

        // ------------------------------------------------- 9, 11. zachowania gatunkowe
        void SpeciesTick(IPet p, Traits t, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!p.Free || busy(p)) return;
            // lis: glodny idzie odkopac zapas
            Stash st;
            if (IsFox(p) && stashes.TryGetValue(p, out st) && t.Hunger > 0.6)
            {
                int dx = st.X - p.CX;
                bool same = Math.Abs(p.Feet - st.Y) <= 8;
                if ((same && Math.Abs(dx) < p.BodyWidth / 2) || (!same && now - st.At > 30000 && Cd(p, "zapas-daleko", now, 20000)))
                {
                    stashes.Remove(p);
                    if (!p.Play("bury")) p.Play("sniff");
                    EmoteBubble.Show(p, "apple");
                    var q = p;
                    Later(1300, () => { if (q.Alive) { q.Eat(); Feed(q, 0.7); Cheer(q, 0.1); EmoteBubble.Show(q, "heart"); } });
                    Social.Log("lis odkopal zapas i zjadl: " + t.Name);
                }
                else if (same && Cd(p, "po-zapas", now, 1500)) p.WalkTowards(Math.Sign(dx));
                return;
            }
            // kot: ostrzy pazury i sie przeciaga
            if (IsCat(p) && p.Grounded && Cd(p, "pazury", now, 4 * 60000 + rnd.Next(4 * 60000)) && rnd.Next(100) < 60)
            {
                if (!p.Play("bury")) { if (!p.Play("kick")) p.Play("stomp"); }
                int x = p.CX + p.Facing * p.BodyWidth / 3, y = p.Feet - 13 * ScaleK;
                Later(600, () => ScratchMark.Put(x, y, ScaleK));
                var q = p;
                Later(1800, () => { if (q.Alive && q.Free) { if (!q.Play("wait")) q.Bop(); EmoteBubble.Show(q, "star"); } });
                Cheer(p, 0.05); Fun(p, 0.15);
                Social.Log("kot ostrzy pazury: " + t.Name);
            }
        }

        // lis zjadl jablko, choc nie byl glodny: zakopuje je na pozniej. Zwraca true, gdy zakopal.
        bool TryStash(IPet p, double hungerBefore)
        {
            if (!NeedsOn || !IsFox(p) || hungerBefore > 0.35 || stashes.ContainsKey(p)) return false;
            stashes[p] = new Stash { X = p.CX, Y = p.Feet, At = Environment.TickCount };
            if (!p.Play("bury")) p.Play("sniff");
            EmoteBubble.Show(p, "star");
            Social.Log("lis zakopal jablko na pozniej: " + Of(p).Name);
            return true;
        }

        // lakomczuch, ktory przechodzi nad cudzym zapasem, moze go wywachac i zjesc
        void StashTheft(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (stashes.Count == 0) return;
            foreach (var kv in stashes.ToList())
            {
                var owner = kv.Key; var st = kv.Value;
                if (!owner.Alive) { stashes.Remove(owner); continue; }
                foreach (var o in all)
                {
                    if (o == owner || !o.Free || o.Sleeping || busy(o)) continue;
                    var t = Of(o);
                    if (t.Greedy < 0.6 || t.Hunger < 0.5 || Math.Abs(o.Feet - st.Y) > 8 || Math.Abs(o.CX - st.X) > o.BodyWidth / 2) continue;
                    if (!Cd(o, "weszy-zapas", now, 30000) || rnd.Next(100) > 40) continue;
                    stashes.Remove(owner);
                    if (!o.Play("sniff")) o.Play("look");
                    EmoteBubble.Show(o, "!");
                    var thief = o;
                    Later(1200, () => { if (thief.Alive) { thief.Eat(); Feed(thief, 0.6); EmoteBubble.Show(thief, "apple"); } });
                    if (Math.Abs(owner.CX - o.CX) < 700 && !owner.Sleeping) Later(1500, () => { if (owner.Alive) { EmoteBubble.Show(owner, "anger"); owner.RunTowards(Math.Sign(thief.CX - owner.CX)); } });
                    Bond(owner, o, -0.15);
                    if (Math.Abs(owner.CX - o.CX) < 700 && !owner.Sleeping) Offend(owner, o, 0.5);     // widzial, kto zjadl jego zapas
                    Social.Log("kradziez zapasu: " + t.Name + " zjadl jablko zakopane przez " + Of(owner).Name);
                    break;
                }
            }
        }

        // ------------------------------------------------- 13. kolysanka (pozytywka) i taniec robota (stary komputer)
        void LullabyTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!Lullaby || now - lullabyAt < 9000) return;
            lullabyAt = now;
            var awake = all.Where(p => !p.Sleeping && p.Free && !busy(p)).ToList();
            if (awake.Count == 0) return;
            var who = awake[rnd.Next(awake.Count)];
            var t = Of(who);
            EmoteBubble.Show(who, t.Tired > 0.45 ? "zzz" : "moon");
            if (t.Tired > 0.45 && rnd.Next(100) < 55)
            {
                if (!ZasnijJesliWolno(who)) return;
                Social.Log("kolysanka uspila: " + t.Name);
            }
            else if (!who.Play("sit_front") && !who.Play("wait")) who.Play("look");     // slucha kolysanki na siedzaco
        }

        // ------------------------------------------------- 14. upodobania
        void FavSongTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!XmasMusic.Playing) { favSongSeen = ""; return; }
            string title = XmasMusic.Title;
            if (title == favSongSeen || XmasMusic.Loading) return;
            favSongSeen = title;
            foreach (var p in all)
            {
                var t = Of(p);
                if (t.FavSong != title || p.Sleeping) continue;
                EmoteBubble.Show(p, "heart");
                var q = p; Later(900, () => { if (q.Alive && q.Free) { q.Bop(); EmoteBubble.Show(q, "note"); } });
                Cheer(p, 0.12); Fun(p, 0.2);
                Social.Log("ulubiony utwor: " + t.Name + " cieszy sie z \"" + title + "\"");
            }
        }

        bool FavSongPlaying(Traits t) { return XmasMusic.Playing && !string.IsNullOrEmpty(t.FavSong) && XmasMusic.Title == t.FavSong; }

        // przed snem zwierzak idzie do swojego ulubionego miejsca (jesli jest na tym samym poziomie i niedaleko)
        // ------------------------------------------------- miejsce do spania na ziemi: nie za balia, ogniskiem czy meblem i nie na innym spiacym
        // (kocyk i domek sa do spania; pamiatka i list leza na ziemi i nie zaslaniaja)
        static bool Przeszkoda(Prop o) { return !(o is Blanket || o is Hut || o is Keepsake || o is Envelope); }
        public static bool MiejsceDoSnuWolne(IPet p, int x)
        {
            float hp = p.BodyWidth * 0.38f;
            foreach (var o in Prop.All)
                if (!o.IsDisposed && o.Visible && Przeszkoda(o) && SameFloor(p, o) && Math.Abs(o.CX - x) < hp + o.PixW * 0.4f) return false;
            foreach (var q in World.Pets())
            {
                if (q == p || !q.Alive || !q.Sleeping || Math.Abs(q.Feet - p.Feet) > 6) continue;
                var xq = q as XmlPet; if (xq != null && xq.Veil) continue;                     // w lozku, domku, na kanapie
                if (Math.Abs(q.CX - x) < (hp + q.BodyWidth * 0.38f) * 0.85f) return false;      // obok siebie moga sie stykac, ale nie nachodzic
            }
            return true;
        }
        public static bool MiejsceDoSnuWolne(IPet p) { return MiejsceDoSnuWolne(p, p.CX); }
        // najblizsze wolne miejsce do spania przy x na tym samym ekranie; -1 = brak
        public static int WolneMiejsceDoSnu(IPet p, int x)
        {
            var wa = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            int half = p.BodyWidth / 2;
            for (int d = 0; d <= wa.Width; d += 6)
                for (int s = -1; s <= 1; s += 2)
                {
                    int c = x + s * d;
                    if (c < wa.Left + half || c > wa.Right - half) continue;
                    if (MiejsceDoSnuWolne(p, c)) return c;
                    if (d == 0) break;
                }
            return -1;
        }
        // idzie do wolnego miejsca i zasypia, gdy tylko pod nim jest wolno (nie przechodzi dalej niz trzeba)
        static readonly HashSet<IPet> szukaSnu = new HashSet<IPet>();
        static void IdzSpacObok(IPet p, int c)
        {
            szukaSnu.Add(p);
            p.WalkTowards(Math.Sign(c - p.CX));
            Social.Log("szuka miejsca do spania: " + Life.Kind(p));
            int left = 48; var tm = new Timer { Interval = 250 };
            tm.Tick += (s, e) =>
            {
                bool stop = --left <= 0 || !p.Alive || p.Sleeping || p.Dragged || !p.Free;
                if (!stop && MiejsceDoSnuWolne(p)) { stop = true; p.Doze(); if (p.Sleeping) { EmoteBubble.Show(p, "zzz"); Social.Log("zasypia w wolnym miejscu: " + Life.Kind(p)); } }
                if (stop) { tm.Stop(); tm.Dispose(); szukaSnu.Remove(p); }
            };
            tm.Start();
        }

        // zasypia, jesli miejsce jest wolne; jesli nie, odchodzi kawalek w strone wolnego miejsca (zasnie przy nastepnej okazji)
        public static bool ZasnijJesliWolno(IPet p)
        {
            if (!MiejsceDoSnuWolne(p))
            {
                int c = WolneMiejsceDoSnu(p, p.CX);
                if (c >= 0) { if (p.Free && !szukaSnu.Contains(p)) IdzSpacObok(p, c); return false; }   // zajety: sprobuje pozniej
            }
            p.Doze();
            return p.Sleeping;
        }

        // test (--sen-test): zmeczony zwierzak przy balii i drugi tuz przy spiacym - gdzie zasypiaja
        public void TestSnu(List<IPet> all)
        {
            var ps = all.Where(x => x is XmlPet && Atlas.Species(x) != null).Take(2).ToList(); if (ps.Count < 2) return;
            var wa = Screen.FromPoint(new Point(ps[0].CX, ps[0].Feet)).WorkingArea;
            int cx = wa.Left + wa.Width / 2;
            var tub = PlaceProp("balia", cx);
            ((XmlPet)ps[0]).TestPlace(cx); ((XmlPet)ps[1]).TestPlace(cx + 600);
            Social.Log("SEN-TEST balia " + cx + ", " + Of(ps[0]).Name + " stoi przy niej, wolne=" + MiejsceDoSnuWolne(ps[0]));
            int n = 0; Timer tm = new Timer { Interval = 1500 };
            tm.Tick += (s, e) =>
            {
                n++;
                var a = ps[0]; var b = ps[1];
                if (!a.Sleeping) { ZasnijJesliWolno(a); if (a.Sleeping) { Social.Log("SEN-TEST " + Of(a).Name + " zasnal x " + a.CX + " (balia " + cx + "), wolne=" + MiejsceDoSnuWolne(a)); ((XmlPet)b).TestPlace(a.CX + 10); } }
                else if (!b.Sleeping) { ZasnijJesliWolno(b); if (b.Sleeping) Social.Log("SEN-TEST " + Of(b).Name + " zasnal x " + b.CX + " obok " + a.CX + " (odstep " + Math.Abs(a.CX - b.CX) + ", szerokosc " + b.BodyWidth + "), wolne=" + MiejsceDoSnuWolne(b)); }
                if ((a.Sleeping && b.Sleeping) || n > 40) { tm.Stop(); Social.Log("SEN-TEST koniec: " + a.Sleeping + "/" + b.Sleeping); }
            };
            tm.Start();
        }

        bool GoToFavSpot(IPet p, Traits t, int now)
        {
            if (t.FavSpot < 0) return false;
            var wa = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            if (Math.Abs(p.Feet - wa.Bottom) > 8) return false;          // tylko z podlogi
            int target = wa.Left + (int)(wa.Width * (0.06 + 0.88 * t.FavSpot));
            var bed = Find<Blanket>(); var home = Find<Hut>(); var bunk = BunkFor(p, t.Baby);
            if (home != null && home.Done && SameFloor(p, home)) target = home.CX;                 // najlepiej spi sie we wlasnym domku
            else if (bunk != null) target = bunk.BedCX;   // potem wolne lozko (zasypia przy nim i lozko go bierze)
            else if (bed != null && bed.FreeFor(p) && SameFloor(p, bed)) { target = bed.CX; bed.Reserve(p); }   // wolny kocyk jest lepszy niz gola ziemia (tylko dla jednego)
            else { int w = WolneMiejsceDoSnu(p, target); if (w >= 0) target = w; }                // ulubione miejsce, ale nie za balia ani na kims
            int dx = target - p.CX;
            int near = home != null && home.Done && target == home.CX ? Math.Max(4, Math.Min(40, home.DoorHalf - 6)) : 40;    // do domku wchodzi w drzwi
            int until;
            if (!bedUntil.TryGetValue(p, out until)) { if (Math.Abs(dx) < Math.Max(near, 10) + (near < 40 ? 0 : 10)) return false; bedUntil[p] = until = now + 20000; EmoteBubble.Show(p, "zzz"); Social.Log("idzie spac w ulubione miejsce: " + t.Name); }
            if (Math.Abs(dx) < near || now - until >= 0) { bedUntil.Remove(p); return false; }
            int nd; nudge.TryGetValue(p, out nd);
            if (now - nd >= 0) { nudge[p] = now + 1500; p.WalkTowards(Math.Sign(dx)); }
            return true;
        }

        public static string SpotName(double f) { return f < 0 ? "-" : f < 0.33 ? "lewa strona ekranu" : f < 0.66 ? "środek ekranu" : "prawa strona ekranu"; }
        public static string TrickName(string t) { string n; return !string.IsNullOrEmpty(t) && TrickNames.TryGetValue(t, out n) ? n : null; }
    }

}
