// "Dusza" 4/9: cele i plany - cele dnia, marzenie, zapowiedz, wytrwalosc, odmowa,
// uczenie sie wlasnych sposobow, rytualy, pamiatki.
// Projekt: projekt-dusza.md, rozdzialy 3.8 i 8.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // pamiatka: maly przedmiot zwiazany z waznym wspomnieniem, lezy w ulubionym miejscu zwierzaka
    class Keepsake : Prop
    {
        readonly string item;
        public Keepsake(string item, int cx, int k) : base("pamiątka", cx, 9, 9, k) { this.item = item; }
        public override int State { get { return 0; } set { } }
        public override bool Persist { get { return false; } }
        public override bool Unique { get { return false; } }
        protected override bool Smooth { get { return true; } }
        protected override void Render(Graphics g) { ItemArt.Draw(g, item, new RectangleF(0.5f, 1, 8, 8)); }
    }

    partial class Life
    {
        static readonly string[] DreamKeys = { "fajerwerki", "drzewo", "ptak", "domek", "choinka", "snieg", "przyjaciel", "sztuczka" };
        public static string DreamText(string k)
        {
            switch (k)
            {
                case "fajerwerki": return "zobaczyć fajerwerki";
                case "drzewo": return "mieć własną jabłonkę";
                case "ptak": return "zaprzyjaźnić się z ptakiem";
                case "domek": return "zamieszkać w gotowym domku";
                case "choinka": return "zobaczyć ubraną choinkę";
                case "snieg": return "zobaczyć śnieg";
                case "przyjaciel": return "mieć prawdziwego przyjaciela";
                case "sztuczka": return "nauczyć się sztuczki do perfekcji";
                default: return "";
            }
        }

        void PickDream(Mind m)
        {
            var t = m.T;
            double[] w = { 0.5 + (m.Fears.Contains("huk") ? -0.5 : t.Curious), HasValue(m, "dom") ? 1.2 : 0.6, t.Curious, HasValue(m, "dom") ? 1.3 : 0.5, 0.6, m.Firsts.Contains("snieg") ? 0 : 0.8,
                           t.Social + (HasValue(m, "przyjaźń") ? 0.5 : 0), t.Playful };
            for (int i = 0; i < DreamKeys.Length; i++) if (m.DreamsDone.Contains(DreamKeys[i]) || DreamKeys[i] == "przyjaciel" && m.Firsts.Any(x => x.StartsWith("fr:"))) w[i] = 0;
            if (w.All(x => x <= 0)) { m.Dream = ""; return; }
            m.Dream = DreamKeys[Weighted(w)];
            m.DreamSince = SoulNow;
        }

        void DreamCameTrue(IPet p, Mind m)
        {
            string d = m.Dream;
            m.DreamsDone.Add(d); m.Dream = ""; m.DreamSince = SoulNow;
            Social.Log("dusza: SPELNIONE MARZENIE " + m.T.Name + ": " + DreamText(d));
            Personal(p, m, "marzenie", m.T.Name, "", DreamText(d));
            QueueSay(p, m, "marzenie_spelnione", 1, null, null, false);
            GiveKeepsake(p, m, "kryształ", "ten kryształ po spełnionym marzeniu");
        }

        // ------------------------------------------------- co zdarzenie zmienia w celach
        void GoalPercept(IPet p, Mind m, Percept pc, bool self, bool target, int e, double inten, int now)
        {
            string ty = pc.Type, me = m.T.Name;
            // marzenie
            if (m.Dream != "")
            {
                bool ok = m.Dream == "fajerwerki" && ty == "fajerwerki" || m.Dream == "drzewo" && ty == "drzewo" || m.Dream == "ptak" && ty == "ptak_nasionko"
                       || m.Dream == "domek" && ty == "domek_gotowy" || m.Dream == "choinka" && ty == "choinka_gotowa" || m.Dream == "snieg" && ty == "snieg"
                       || m.Dream == "przyjaciel" && ty == "przyjazn" && self;
                if (ok) { DreamCameTrue(p, m); return; }
            }
            string other = self ? pc.Whom : pc.Who;
            if (ty == "klotnia" && (self || target) && other != "" && (HasValue(m, "przyjaźń") || m.T.Social > 0.55) && !m.Goals.Any(g => g.Kind == "przepros" && g.Target == other))
                AddGoal(m, "przepros", other, 0.65);
            else if ((ty == "sadzenie" && self || ty == "roslina") && (HasValue(m, "dom") || HasValue(m, "ciekawość świata") || self)) AddGoal(m, "roslina", "", 0.45);
            else if (ty == "domek_krok" && self) AddGoal(m, "domek", "", 0.5);
            else if (ty == "ptak" && m.T.Curious > 0.4) { m.Side = "ptak"; m.SideUntil = now + 20000; }
            else if (ty == "ty_znikasz" && m.Warmth > 0.55) { m.Side = "czeka"; m.SideUntil = now + 600000; }
            // pamiatki
            if (self && m.Keepsake == "")
            {
                if (ty == "znalezisko" && rnd.Next(100) < 35) GiveKeepsake(p, m, "kamień", "ten kamyk z pierwszego wykopaliska");
                else if (ty == "sadzenie") GiveKeepsake(p, m, "nasiono", "tę łupinkę po pierwszym nasionku");
                else if (ty == "domek_krok") GiveKeepsake(p, m, "patyk", "ten patyk z budowy domku");
            }
        }

        void AddGoal(Mind m, string kind, string target, double weight)
        {
            if (m.Goals.Any(g => g.Kind == kind && g.Target == target)) return;
            if (m.Goals.Count >= 6) m.Goals.RemoveAt(0);
            m.Goals.Add(new Goal { Kind = kind, Target = target, Weight = weight, Created = SoulNow });
            Social.Log("dusza: " + m.T.Name + " ma nowy cel: " + kind + (target != "" ? " (" + target + ")" : ""));
        }

        void GiveKeepsake(IPet p, Mind m, string item, string phrase)
        {
            if (m.Keepsake != "") return;
            var wa = Screen.FromPoint(new Point(p.CX, p.Feet)).WorkingArea;
            int x = m.T.FavSpot >= 0 ? wa.Left + (int)(m.T.FavSpot * wa.Width) : p.CX;
            m.Keepsake = phrase; m.KeepsakeWhy = item + "|" + x;
            Personal(p, m, "pamiatka", m.T.Name, "", phrase);
            QueueSay(p, m, "pamiatka", 0.6, "rzecz", phrase, false);
            Social.Log("dusza: PAMIATKA " + m.T.Name + ": " + phrase);
            // pamiatka nie lezy gdzie popadnie: zwierzak niesie ja w pyszczku do skrzyni (nie jest zwyklym zapasem do wydania)
            KeepsakeTick(p, m);
        }
        public const string PamiatkaPrefix = "pamiątka:";

        // pamiatki leza w skrzyni, nie na ziemi (dawniej: Keepsake w ulubionym miejscu). KeepsakeWhy = "rzecz|skrzynia" po odlozeniu;
        // dopoki nie odlozona (tez stare pamiatki z liczba = miejsce na ziemi), zwierzak przy okazji niesie ja w pyszczku do skrzyni
        void KeepsakeTick(IPet p, Mind m)
        {
            if (m.Keepsake == "" || !NeedsOn || !p.Alive || !p.Free || p.Sleeping) return;
            var f = m.KeepsakeWhy.Split('|');
            if (f.Length < 2 || f[1] == "skrzynia" || errands.ContainsKey(p) || carry.ContainsKey(p) || Upuscil(p)) return;
            var chest = Find<Chest>();
            if (chest == null || !SameFloor(p, chest)) return;
            NiesDoSkrzyni(p, PamiatkaPrefix + f[0], chest);
            Social.Log("niesie pamiatke do skrzyni: " + m.T.Name + " - " + f[0]);
        }
        public void PamiatkaOdlozona(IPet p)
        {
            var m = MindOf(p); if (m == null) return;
            var f = m.KeepsakeWhy.Split('|'); if (f.Length > 0 && f[0] != "") m.KeepsakeWhy = f[0] + "|skrzynia";
        }

        // ------------------------------------------------- wlasne sposoby
        void WayAdd(Mind m, string need, string way, double d)
        {
            Dictionary<string, double> w;
            if (!m.Ways.TryGetValue(need, out w)) m.Ways[need] = w = new Dictionary<string, double>();
            double v; w.TryGetValue(way, out v); w[way] = v + d;
        }

        public static string BestWay(Mind m, string need, double min)
        {
            Dictionary<string, double> w;
            if (!m.Ways.TryGetValue(need, out w) || w.Count == 0) return null;
            var b = w.OrderByDescending(x => x.Value).First();
            return b.Value >= min ? b.Key : null;
        }

        public static string WayText(string way)
        {
            switch (way)
            {
                case "ognisko": return "idę do ogniska"; case "kocyk": case "kocyk_grzanie": return "idę pod kocyk"; case "przytulenie": return "idę się przytulić";
                case "pilka": return "idę pokopać piłkę"; case "berek": return "idę się pobawić"; case "baczek": return "idę pokręcić bączkiem"; case "miska": return "idę do miski";
                case "jablko": return "idę poszukać jabłka"; case "kapiel": return "idę się wykąpać"; case "domek_krok": return "idę budować domek"; case "pocieszenie": return "idę kogoś pocieszyć";
                default: return "idę zrobić to, co mi pomaga";
            }
        }

        static readonly Dictionary<string, string[]> remedies = new Dictionary<string, string[]>
        {
            { "zimno", new[] { "ognisko", "kocyk", "kocyk_grzanie", "przytulenie", "szycie", "drewno" } },
            { "nuda", new[] { "pilka", "pilka_cios", "berek", "baczek", "znalezisko", "domek_krok", "choinka", "sadzenie", "wieza", "psota", "impreza" } },
            { "głód", new[] { "miska", "jablko", "jablonka", "zapas", "dzielenie" } },
            { "stres", new[] { "przytulenie", "kapiel", "ognisko", "kocyk", "pocieszenie", "kolysanka", "buziak", "zgoda" } },
        };

        // za kazdym razem, gdy potrzeba albo zla emocja spada, zwierzak zapamietuje, co robil tuz przed tym
        void LearnWays(IPet p, Mind m, int now)
        {
            var t = m.T;
            bool recent = m.LastDeed != "" && now - m.LastDeedAt < 40000;
            if (recent)
            {
                string learned = null;
                if (m.PrevCold - t.Cold > 0.1) learned = "zimno";
                else if (m.PrevBored - t.Bored > 0.1) learned = "nuda";
                else if (m.PrevHunger - t.Hunger > 0.15) learned = "głód";
                else if (m.PrevStress - m.Stress > 0.06) learned = "stres";
                if (learned != null && Array.IndexOf(remedies[learned], m.LastDeed) < 0) learned = null;      // tylko to, co naprawde moze pomoc
                if (learned != null)
                {
                    WayAdd(m, learned, m.LastDeed, 1);
                    Social.Log("dusza: " + t.Name + " uczy sie: na " + learned + " pomaga " + m.LastDeed + " (" + m.Ways[learned][m.LastDeed].ToString("0", IC) + ")");
                }
            }
            m.PrevCold = t.Cold; m.PrevBored = t.Bored; m.PrevHunger = t.Hunger; m.PrevStress = m.Stress;
        }

        // ------------------------------------------------- co sekunde
        void GoalTick(IPet p, Mind m, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var t = m.T;
            if (m.Timers.Due("learn",now,10000)) { LearnWays(p, m, now); KeepsakeTick(p, m); }
            if (m.Dream == "sztuczka" && t.TrickSkill >= 0.9) DreamCameTrue(p, m);
            if (m.Dream == "" && (SoulNow - m.DreamSince).TotalDays >= 3 && m.DreamsDone.Count < DreamKeys.Length) { PickDream(m); if (m.Dream != "") QueueSay(p, m, "marzenie_mowi", 0.5, "marzenie", DreamText(m.Dream), false); }
            m.Goals.RemoveAll(g => (SoulNow - g.Created).TotalDays > 2 || g.Tries >= 3);

            // rytual przed snem: zasypiajac w poblizu tej samej rzeczy, zwierzak nabiera zwyczaju
            if (!p.Sleeping) m.SleptSeen = false;
            if (p.Sleeping && !m.SleptSeen)
            {
                m.SleptSeen = true;
                var near = Prop.All.FirstOrDefault(o => !o.IsDisposed && o.Persist && Math.Abs(o.CX - p.CX) < 140);
                if (near != null)
                {
                    string key = "sen:" + near.Kind; int h; m.RitualHits.TryGetValue(key, out h); m.RitualHits[key] = ++h;
                    if (h >= 4 && !m.Rituals.Contains(key)) { m.Rituals.Add(key); Social.Log("dusza: RYTUAL " + t.Name + ": przed snem " + near.Kind); }
                }
                foreach (var k in m.RitualHits.Keys.ToList()) if (near == null || k != "sen:" + near.Kind) { if (rnd.Next(4) == 0) m.RitualHits[k] = Math.Max(0, m.RitualHits[k] - 1); }
                m.Rituals.RemoveAll(r => { int h; return !m.RitualHits.TryGetValue(r, out h) || h < 2; });       // zaniedbany rytual slabnie
            }
            if (p.Sleeping || p.Dragged) { m.Cur = null; return; }

            // cel poboczny: nie wymaga nog
            if (m.Side != "" && now - m.SideUntil < 0 && p.Free && m.Cur == null && rnd.Next(5) == 0)
            {
                if (m.Side == "ptak" && Bird.Current != null && !Bird.Current.IsDisposed) p.FaceTo(Math.Sign(Bird.Current.Left - p.CX));
                else if (m.Side == "czeka" && soulAway && rnd.Next(8) == 0) p.FaceTo(Math.Sign(Cursor.Position.X - p.CX));
            }
            else if (now - m.SideUntil >= 0) m.Side = "";

            if (m.Cur != null) { RunGoal(p, m, all, now, busy); return; }
            if (now - m.GoalAt < 0 || !p.Free || busy(p) || errands.ContainsKey(p)) return;
            m.GoalAt = now + 12000 + rnd.Next(8000);
            if (rnd.NextDouble() > m.Vigor + 0.25) return;                  // bez wigoru nie ma inicjatywy

            var cands = new List<Goal>(m.Goals);
            // wyuczony sposob na potrzebe, zanim zrobi sie pilna
            string need = t.Cold > 0.45 ? "zimno" : t.Bored > 0.5 ? "nuda" : m.Stress > 0.6 ? "stres" : null;
            if (need != null && NeedsOn) { string way = BestWay(m, need, 3); if (way != null && WayTarget(p, way, all) != int.MinValue) cands.Add(new Goal { Kind = "sposob", Target = way + "|" + need, Weight = 0.7, Created = SoulNow }); }
            // rytual
            if (t.Tired > 0.85)
                foreach (var r in m.Rituals) { string kind = r.Substring(4); if (Prop.All.Any(o => !o.IsDisposed && o.Kind == kind)) cands.Add(new Goal { Kind = "rytual", Target = kind, Weight = 0.8, Created = SoulNow }); }
            if (!string.IsNullOrEmpty(t.Trick) && !soulAway && IdleSeconds() < 60 && m.Warmth > 0.5 && t.Playful > 0.35 && rnd.Next(12) == 0) cands.Add(new Goal { Kind = "pokaz", Weight = 0.4 + t.Playful * 0.2, Created = SoulNow });
            if (m.Keepsake != "" && rnd.Next(40) == 0 && Find<Chest>() != null) cands.Add(new Goal { Kind = "pamiatka", Weight = 0.3, Created = SoulNow });
            // dobre miejsce: smutny, zestresowany albo po prostu z sentymentu wraca tam, gdzie bylo mu dobrze
            if (t.Happy < 0.5 || m.Stress > 0.5 || rnd.Next(15) == 0)
            {
                int bi = BestPlace(p, m);
                if (bi >= 0) cands.Add(new Goal { Kind = "miejsce", Target = bi.ToString(), Weight = 0.3 + m.Places[bi] * 0.35, Created = SoulNow });
            }
            if (NeedsOn && t.Bored>=0.75 && t.Tired<=0.85) cands.Add(new Goal{Kind="rozrywka",Weight=t.Bored,Created=SoulNow});
            if (t.Tired > 0.58 && t.Tired <= ProgSennosci && !lenie.ContainsKey(p)) cands.Add(new Goal { Kind = "pauza", Weight = t.Tired, Created = SoulNow });      // przy lenistwie i sennosci prowadzi kto inny
            if (cands.Count == 0) return;

            // wartosc = waga x pilnosc x szansa x zgodnosc z wartosciami - koszt; potem losowanie sposrod trzech najlepszych
            var scored = new List<KeyValuePair<Goal, double>>();
            foreach (var g in cands)
            {
                int tx = Psy.Local(g)?p.CX:GoalX(p, m, g, all);
                if (tx == int.MinValue) continue;
                double urgency = 1 + Math.Min(1, (SoulNow - g.Created).TotalHours * 0.1);
                double fit = g.Kind == "przepros" && HasValue(m, "przyjaźń") || g.Kind == "roslina" && HasValue(m, "dom") || g.Kind == "pokaz" && HasValue(m, "zabawa") || g.Kind == "domek" && HasValue(m, "dom") ? 1.3 : 1;
                double v = g.Weight * urgency * (0.5 + m.Vigor * 0.5) * fit - Math.Abs(tx - p.CX) / 4000.0;
                if (v > 0.15) scored.Add(new KeyValuePair<Goal, double>(g, v));
            }
            if (scored.Count == 0) return;
            var top = scored.OrderByDescending(x => x.Value).Take(3).ToList();
            double sum = top.Sum(x => x.Value), roll = rnd.NextDouble() * sum;
            Goal pick = top[0].Key;
            foreach (var x in top) { roll -= x.Value; if (roll <= 0) { pick = x.Key; break; } }

            // zapowiedz: najpierw spojrzenie na cel i mysl, potem dzialanie
            m.Psy.Options=string.Join(", ",top.Where(v=>v.Key!=pick).Select(v=>GoalText(m,v.Key)).ToArray());
            m.Psy.Choice=GoalText(m,pick);
            if(pick.Kind=="rozrywka"){ LocalRemark(p,m,"nuda_mowa",now); BoredActs(p,t,all,now,busy);return; }
            if(pick.Kind=="pauza"){LocalRemark(p,m,"pauza_mowa",now);if(!p.Play("sit"))p.Play("lie");return;}
            if(top.Count>1 && top[0].Value-top[1].Value<0.08)p.Play("look");
            m.Cur = pick; m.CurUntil = now + 70000; m.WalkNudge = now + 1800;
            int gx = GoalX(p, m, pick, all);
            p.FaceTo(Math.Sign(gx - p.CX) == 0 ? p.Facing : Math.Sign(gx - p.CX));
            EmoteBubble.Show(p, "goal");
            QueueSay(p, m, pick.Kind == "rytual" ? "rytual" : "zapowiedz", 0.55, "cel", GoalText(m, pick), pick.Weight < 0.5);
            Social.Log("dusza: ZAPOWIEDZ " + t.Name + ": " + GoalText(m, pick) + " (wybor z " + scored.Count + ")");
        }

        static string RitualText(string thing)
        {
            switch (thing)
            {
                case "choinka": return "przed snem przy choince";
                case "kocyk": return "przed snem na kocyku";
                case "ognisko": return "przed snem przy ognisku";
                case "buda": case "domek": return "przed snem w domku";
                case "miska": return "przed snem przy misce";
                case "woda": return "przed snem przy wodzie";
                case "balia": return "przed snem przy balii";
                case "skrzynia": return "przed snem przy skrzyni";
                case "lozko": case "łóżko": return "przed snem w łóżku";
                default: return "przed snem: " + thing;
            }
        }
        public string GoalText(Mind m, Goal g)
        {
            if(Psy.Local(g))return g.Kind=="pauza"?"idę odpocząć":"idę się pobawić";
            switch (g.Kind)
            {
                case "przepros": return "idę przeprosić " + NameCase(g.Target, 3);
                case "roslina": return "idę zobaczyć, jak rośnie nasza roślina";
                case "domek": return "idę budować domek";
                case "pokaz": return "pokażę Ci sztuczkę";
                case "szukaj": return "idę poszukać " + NameCase(g.Target.Split('|')[0], 1);
                case "swieta": return "idę pod choinkę";
            case "rytual": return g.Target == "choinka" ? "obchodzę choinkę przed snem" : g.Target == "ognisko" ? "siadam przy ognisku przed snem" : g.Target == "domek" ? "zaglądam do domku przed snem" : "sprawdzam swoje miejsce przed snem";
                case "pamiatka": return "idę sprawdzić swoją pamiątkę";
                case "miejsce": return "idę tam, gdzie było mi kiedyś dobrze";
                case "sposob": return WayText(g.Target.Split('|')[0]);
                default: return "mam coś do zrobienia";
            }
        }

        int WayTarget(IPet p, string way, List<IPet> all)
        {
            string kind = way == "ognisko" ? "ognisko" : way == "kocyk" || way == "kocyk_grzanie" ? "kocyk" : way == "baczek" ? "bączek" : way == "miska" ? "miska" : way == "kapiel" ? "balia" : way == "domek_krok" ? "domek" : null;
            if (kind != null) { var o = Prop.All.FirstOrDefault(x => !x.IsDisposed && x.Kind == kind && SameFloor(p, x)); return o == null ? int.MinValue : o.CX; }
            if (way == "przytulenie" || way == "berek" || way == "pocieszenie") { var f = BestFriend(p); return f != null && SameLevel(f, p) ? f.CX : int.MinValue; }
            if (way == "pilka") { var b = Ball.All.FirstOrDefault(); return b == null ? int.MinValue : b.CX; }
            return int.MinValue;
        }

        int GoalX(IPet p, Mind m, Goal g, List<IPet> all)
        {
            switch (g.Kind)
            {
                case "przepros": { var o = PetByName(g.Target); return o != null && SameLevel(o, p) ? o.CX : int.MinValue; }
                case "roslina": { var o = Prop.All.FirstOrDefault(x => !x.IsDisposed && x.Kind == "roślina" && SameFloor(p, x)); return o == null ? int.MinValue : o.CX; }
                case "domek": { var o = Find<Hut>(); return o != null && !o.Done && SameFloor(p, o) ? o.CX : int.MinValue; }
                case "swieta":
            case "rytual": { var o = Prop.All.FirstOrDefault(x => !x.IsDisposed && x.Kind == g.Target && SameFloor(p, x)); return o == null ? int.MinValue : o.CX; }
                case "pokaz": return Math.Abs(p.Feet - Screen.FromPoint(new Point(p.CX, p.Feet)).WorkingArea.Bottom) < 40 ? Cursor.Position.X : int.MinValue;
                case "szukaj": case "pamiatka":
                {
                    var wa = Screen.FromPoint(new Point(p.CX, p.Feet)).WorkingArea;
                    if (g.Kind == "pamiatka") { var ch = Find<Chest>(); return ch != null && SameFloor(p, ch) ? ch.CX : int.MinValue; }     // pamiatka lezy w skrzyni
                    var parts = g.Target.Split('|'); double fs = parts.Length > 1 ? D(parts[1]) : -1;
                    return wa.Left + (int)((fs >= 0 ? fs : 0.5) * wa.Width);
                }
                case "sposob": return WayTarget(p, g.Target.Split('|')[0], all);
                case "miejsce": { int i; return int.TryParse(g.Target, out i) && OnFloor(p) && PlaceReachable(p, i) ? PlaceX(i) : int.MinValue; }
            }
            return int.MinValue;
        }

        void RunGoal(IPet p, Mind m, List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var g = m.Cur;
            int tx = GoalX(p, m, g, all);
            if (tx == int.MinValue || now - m.CurUntil >= 0)
            {
                // przerwany cel wraca pozniej
                g.Tries++; m.Cur = null; m.GoalAt = now + 30000;
                Social.Log("dusza: " + m.T.Name + " odklada cel: " + g.Kind);
                return;
            }
            if (now - m.WalkNudge < 0) return;
            int dx = tx - p.CX, reach = g.Kind == "pokaz" ? 160 : g.Kind == "przepros" ? (int)(p.BodyWidth * 1.3) : 45;
            if (Math.Abs(dx) > reach)
            {
                if (!p.Free || busy(p) || errands.ContainsKey(p) || fetching.ContainsKey(p) || carry.ContainsKey(p)) return;     // inna sprawa prowadzi: cel czeka
                m.WalkNudge = now + 900;
                if (Math.Abs(dx) > 350) p.RunTowards(Math.Sign(dx)); else p.WalkTowards(Math.Sign(dx));
                return;
            }
            // na miejscu
            m.Cur = null; m.Goals.Remove(g); m.GoalAt = now + 20000;
            string name = m.T.Name;
            switch (g.Kind)
            {
                case "przepros":
                {
                    var o = PetByName(g.Target); if (o == null) break;
                    p.FaceTo(Math.Sign(o.CX - p.CX));
                    if(sulks.ContainsKey(o) && !Sulking(o,p)) break;
            Sulk sk;
                    if (sulks.TryGetValue(o, out sk) && sk.At == p && !Forgives(o, p, sk, now))
                    {
                        // jeszcze sie gniewa: odwraca sie plecami; przeprosiny i tak skracaja dasy, sprobuje pozniej
                        if (!p.Play("apologize") && !p.Play("shy")) p.Play("sad");
                        Say(p, m, "przeprosiny", Sl("kto", g.Target), false, true);
                        sk.Until -= (sk.Until - now) / 2;
                        var victim = o; var mv = MindOf(o);
                        Later(1800, () =>
                        {
                            if (!victim.Alive || victim.Sleeping || !victim.Free) return;
                            int away = Math.Sign(victim.CX - p.CX); victim.FaceTo(away == 0 ? -victim.Facing : away);
                            if (!victim.Play("headshake")) victim.Play("huff");
                            EmoteBubble.Show(victim, "anger");
                            Say(victim, mv, "dasy_jeszcze", Sl("kto", name), false, true);
                        });
                        Later(3500, () => { if (p.Alive && p.Free && !p.Sleeping) { p.Play("sad"); EmoteBubble.Show(p, "sweat"); } });
                        if (g.Tries < 2) m.Goals.Add(new Goal { Kind = "przepros", Target = g.Target, Weight = g.Weight, Created = g.Created, Tries = g.Tries + 1 });
                        m.GoalAt = now + 45000;
                        Social.Log("dusza: " + name + " przeprasza, ale " + g.Target + " jeszcze sie gniewa");
                        break;
                    }
                    bool wasSulk = Sulking(o,p) && sulks.Remove(o);
                    o.FaceTo(Math.Sign(p.CX - o.CX)); p.Cuddle();
                    if (wasSulk) { if (!o.Play("hug")) o.Cuddle(); HeartPuff.Burst((p.CX + o.CX) / 2, Math.Min(p.TopY, o.TopY) + 4, 6, false, ScaleK); Social.Log("dusza: koniec dasow, " + g.Target + " wybacza " + name); }
                    Bond(p, o, 0.2); Cheer(p, 0.1); Cheer(o, 0.08);
                    EmoteBubble.Show(o, "heart");
                    Say(p, m, "przeprosiny", Sl("kto", g.Target), false, true);
                    Perceive("zgoda", name, g.Target, "");
                    break;
                }
                case "roslina": p.Play("sniff"); QueueSay(p, m, "roslina_patrzy", 0.5, null, null, true); m.LastDeed = "sadzenie"; m.LastDeedAt = now; break;
                case "domek": { var h = Find<Hut>(); if (h != null) GoTo(p, h, now); break; }
                case "pokaz": if (!string.IsNullOrEmpty(m.T.Trick)) { p.FaceTo(Math.Sign(Cursor.Position.X - p.CX)); DoTrick(p, m.T.Trick, false); } break;
                case "szukaj": p.TurnAround(); EmoteBubble.Show(p, "?"); QueueSay(p, m, "odejscie_pyta", 0.7, "kto", g.Target.Split('|')[0], true); break;
                case "swieta": if(!p.Play("hang_ornament"))p.Play("wave"); break;
            case "rytual": p.TurnAround(); Later(1500, () => { if (p.Alive && p.Free) ZasnijTutaj(p, "rytual"); }); break;
                case "pamiatka": p.Play("sniff"); QueueSay(p, m, "pamiatka", 0.5, "rzecz", m.Keepsake, true); break;
                case "miejsce":
                    if (!p.Play(m.T.Tired > 0.5 || rnd.Next(3) == 0 ? "lie" : "sit")) p.Play("look");
                    EmoteBubble.Show(p, "heart"); Cheer(p, 0.05); m.Stress = Math.Max(0, m.Stress - 0.1);
                    QueueSay(p, m, "miejsce_dobre", 0.4, null, null, true);
                    break;
                case "sposob":
                {
                    string way = g.Target.Split('|')[0];
                    var o = Prop.All.FirstOrDefault(x => !x.IsDisposed && Math.Abs(x.CX - p.CX) < 60 && x.Persist);
                    if (o != null) GoTo(p, o, now);
                    else if (way == "przytulenie" || way == "pocieszenie") { var f = BestFriend(p); if (f != null) { p.FaceTo(Math.Sign(f.CX - p.CX)); p.Cuddle(); } }
                    Social.Log("dusza: " + name + " korzysta ze swojego sposobu: " + way);
                    break;
                }
            }
            Social.Log("dusza: " + name + " zrobil, co zapowiedzial: " + g.Kind);
        }

        void GoHomeSpot(IPet p, Mind m, int now)
        {
            if (m.T.FavSpot < 0 || !p.Free) return;
            var wa = Screen.FromPoint(new Point(p.CX, p.Feet)).WorkingArea;
            int x = wa.Left + (int)(m.T.FavSpot * wa.Width);
            if (Math.Abs(x - p.CX) > 80) p.WalkTowards(Math.Sign(x - p.CX));
        }

        // odmowa: zwierzak zajety waznym celem moze nie chciec glaskania. Rzadko, nigdy przy przenoszeniu mysza.
        public bool SoulRefuses(IPet p)
        {
            if (!SoulOn || !soulStarted) return false;
            var m = MindOf(p); int now = Environment.TickCount;
            if (m.Cur == null || m.Cur.Weight < 0.5 || now - m.RefuseAt < 20 * 60000) return false;
            if (rnd.NextDouble() > 0.12 + Math.Max(0, 0.5 - m.Trust) * 0.5) return false;
            m.RefuseAt = now;
            Say(p, m, "odmowa", Sl("cel", GoalText(m, m.Cur)), false, true);
            Social.Log("dusza: ODMOWA " + m.T.Name + " (" + m.Cur.Kind + ")");
            return true;
        }
    }
}
