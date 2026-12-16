// "Dusza" 2/9: pamiec - robocza, epizodyczna, autobiograficzna, wspomnienia rdzenne,
// zapominanie, wybor wspomnienia, wnioski, porzadkowanie we snie, zapis na dysk.
// Projekt: projekt-dusza.md, rozdzial 3.5 i 11.3.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        const int MaxEpi = 400, MaxMisty = 200, MaxAuto = 60, MaxCore = 8;
        static readonly HashSet<string> firstTypes = new HashSet<string>
        {
            "jablko", "glaskanie", "snieg", "fajerwerki", "kapiel", "znalezisko", "domek_krok", "sadzenie", "ptak", "impreza", "szczyt",
            "pochwala", "przytulenie", "klotnia", "kocyk", "ognisko", "choinka", "potrzasanie", "narodziny", "doroslosc", "muzyka", "berek"
        };
        static readonly HashSet<string> autoTypes = new HashSet<string> { "domek_gotowy", "choinka_gotowa", "drzewo", "odejscie", "powrot", "rocznica", "marzenie", "przyjazn", "para", "oczekiwanie", "narodziny", "doroslosc", "pamiatka" };

        static string TagNow()
        {
            int h = SoulNow.Hour;
            return (h < 6 ? "noc" : h < 12 ? "rano" : h < 18 ? "dzien" : "wieczor") + (SnowOverlay.Level > 0 ? ",snieg" : "");
        }

        // ------------------------------------------------- zapis zdarzenia w pamieci roboczej
        void Remember(IPet p, Mind m, Percept pc, string source, int e, double inten, double sal)
        {
            var ep = new Episode
            {
                EventId=pc.EventId, Type = pc.Type, Who = pc.Who, Whom = pc.Whom, Where = pc.Where, Extra = pc.Extra, When = pc.When, LastRecall = pc.When,
                Emotion = e, EmoStr = e < 0 ? 0 : inten, Source = source, Tag = TagNow(),
                Importance = Math.Min(1, (pc.Weight * 0.6 + (e < 0 ? 0 : inten) * 0.5) * (source == "ja" ? 1 : 0.7) * (0.7 + m.Focus * 0.4))
            };
            m.Work.Add(ep);
            if (m.Work.Count > 8) m.Work.Remove(m.Work.OrderBy(x => x.Importance).First());
            m.InferAcc += ep.Importance;
            bool first = firstTypes.Contains(pc.Type) && (source == "ja" || pc.Info.Has('N')) && m.Firsts.Add(pc.Type);
            if (first) { ep.Importance = Math.Min(1, ep.Importance + 0.3); AddAuto(m, ep, "pierwszy raz"); }
            else if (autoTypes.Contains(pc.Type)) AddAuto(m, ep, "");
            MaybeCore(p, m, ep);
        }

        Episode Clone(Episode a)
        {
            return new Episode { EventId=a.EventId, Type = a.Type, Who = a.Who, Whom = a.Whom, Where = a.Where, Extra = a.Extra, When = a.When, LastRecall = a.LastRecall,
                Emotion = a.Emotion, EmoStr = a.EmoStr, Importance = a.Importance, Against = a.Against, Recalls = a.Recalls, Source = a.Source, Misty = a.Misty, Chapter = a.Chapter, Tag = a.Tag };
        }

        // ------------------------------------------------- historia zycia (nie blednie)
        void AddAuto(Mind m, Episode src, string note)
        {
            if (m.Auto.Any(x => x.Type == src.Type && x.Who == src.Who && x.Whom == src.Whom && (src.When - x.When).TotalHours < 12)) return;
            var a = Clone(src);
            if (note != "") a.Extra = note;
            m.Auto.Add(a);
            if (Social.LogPath != null) Social.Log("dusza: " + m.T.Name + " zapisuje w historii zycia: " + a.Type + (note != "" ? " (" + note + ")" : ""));
            if (m.Auto.Count <= MaxAuto) return;
            // za duzo wpisow: najmniej wazne z najstarszego miesiaca lacza sie w rozdzial
            var plain = m.Auto.Where(x => !x.Chapter).OrderBy(x => x.When).ToList();
            if (plain.Count < 6) return;
            string month = plain[0].When.ToString("yyyy-MM");
            var grp = plain.Where(x => x.When.ToString("yyyy-MM") == month).OrderBy(x => x.Importance).Take(5).ToList();
            if (grp.Count < 2) grp = plain.OrderBy(x => x.Importance).Take(5).ToList();
            foreach (var g in grp) m.Auto.Remove(g);
            m.Auto.Add(new Episode { Type = "rozdzial", Chapter = true, When = grp.Min(x => x.When), LastRecall = SoulNow, Importance = 0.6, Source = "ja",
                Extra = SeasonName(grp[0].When) + ": " + string.Join(", ", grp.Select(x => x.Type).Distinct().ToArray()) });
        }

        static string SeasonName(DateTime d)
        {
            int mo = d.Month;
            return (mo == 12 || mo <= 2 ? "zima" : mo <= 5 ? "wiosna" : mo <= 8 ? "lato" : "jesień") + " " + d.Year;
        }

        // ------------------------------------------------- wspomnienia rdzenne: jedyna droga zmiany charakteru
        void MaybeCore(IPet p, Mind m, Episode ep)
        {
            if (ep.Emotion < 0 || ep.Importance * ep.EmoStr < 0.42 || ep.Source != "ja" && !TypeInfo(ep.Type).Has('N')) return;
            if ((SoulNow - m.LastCore).TotalDays < 5 || rnd.Next(100) >= 50) return;
            var t = m.T;
            string trait = null; int dir = 0;
            switch (ep.Emotion)
            {
                case EFear: trait = "Brave"; dir = t.Brave >= 0.5 ? 1 : -1; break;           // odwazny sie hartuje, strachliwy tchorzeje
                case EPride: trait = ep.Type == "pochwala" ? "Playful" : "Curious"; dir = 1; break;
                case EThanks: case EJoy: trait = "Social"; dir = 1; break;
                case EMiss: trait = "Social"; dir = t.Social >= 0.5 ? 1 : -1; break;
                case EAnger: trait = "Brave"; dir = 1; break;
                case ESad: trait = ep.Type == "glod" || ep.Type == "zaniedbanie" ? "Greedy" : "Energy"; dir = trait == "Greedy" ? 1 : -1; break;
                case EShame: trait = "Playful"; dir = -1; break;
            }
            if (trait == null) return;
            double d = Math.Round(0.05 + rnd.NextDouble() * 0.10, 2) * dir;
            double before = GetTrait(t, trait);
            SetTrait(t, trait, Math.Max(0.02, Math.Min(0.98, before + d)));
            if (trait == "Energy") p.SetSpeed(t.SpeedMul);
            m.LastCore = SoulNow;
            string change = TraitChangeText(trait, dir);
            string fr = PhraseOf(m, ep);
            m.Cores.Add(new Core { Trait = trait, Delta = d, When = SoulNow, Text = change + " po tym, jak " + fr });
            if (m.Cores.Count > MaxCore) m.Cores.Remove(m.Cores.OrderBy(c => Math.Abs(c.Delta)).First());     // wspomnienie wypada, zmiana zostaje
            ep.Importance = 1;
            AddAuto(m, ep, "to mnie zmieniło");
            Social.Log("dusza: WSPOMNIENIE RDZENNE " + t.Name + ": " + trait + " " + d.ToString("+0.00;-0.00", IC) + " (" + ep.Type + ")");
            QueueSay(p, m, "wniosek", 0.9, "wniosek", Resolve(m, change, null), false);
        }

        static string TraitChangeText(string trait, int dir)
        {
            switch (trait)
            {
                case "Brave": return dir > 0 ? "sta[łem|łam] się odważniejsz[y|a]" : "sta[łem|łam] się ostrożniejsz[y|a]";
                case "Social": return dir > 0 ? "bardziej ciągnie mnie do innych" : "wolę teraz trzymać się z boku";
                case "Playful": return dir > 0 ? "mam więcej ochoty na psoty" : "spoważnia[łem|łam]";
                case "Curious": return dir > 0 ? "zrobi[łem|łam] się ciekawsz[y|a] świata" : "mniej mnie wszystko ciekawi";
                case "Greedy": return dir > 0 ? "bardziej pilnuję jedzenia" : "mniej myślę o jedzeniu";
                default: return dir > 0 ? "mam więcej energii" : "zrobi[łem|łam] się spokojniejsz[y|a]";
            }
        }

        static double GetTrait(Traits t, string n) { switch (n) { case "Energy": return t.Energy; case "Social": return t.Social; case "Brave": return t.Brave; case "Playful": return t.Playful; case "Curious": return t.Curious; default: return t.Greedy; } }
        static void SetTrait(Traits t, string n, double v)
        {
            switch (n) { case "Energy": t.Energy = v; break; case "Social": t.Social = v; break; case "Brave": t.Brave = v; break; case "Playful": t.Playful = v; break; case "Curious": t.Curious = v; break; default: t.Greedy = v; break; }
        }

        // ------------------------------------------------- zapominanie
        public static double Strength(Episode ep)
        {
            double days = Math.Max(0, (SoulNow - ep.When).TotalDays);
            double dur = 2 * (1 + 3 * ep.EmoStr) * (1 + Math.Min(ep.Recalls, 5));
            return ep.Importance * Math.Exp(-days / dur);
        }

        void Forget(Mind m)
        {
            foreach (var ep in m.Epi)
                if (!ep.Misty && Strength(ep) < 0.05) { ep.Misty = true; ep.Extra = ""; ep.Whom = ""; }      // zostaje skrot: kto, gdzie, mniej wiecej kiedy, jaka emocja
            var full = m.Epi.Where(x => !x.Misty).ToList();
            if (full.Count > MaxEpi)
                foreach (var ep in full.OrderBy(x => Strength(x)).Take(full.Count - MaxEpi)) { ep.Misty = true; ep.Extra = ""; ep.Whom = ""; }
            var misty = m.Epi.Where(x => x.Misty).OrderBy(x => x.When).ToList();
            for (int i = 0; i < misty.Count - MaxMisty; i++) m.Epi.Remove(misty[i]);
        }

        // ------------------------------------------------- wybor wspomnienia: swiezosc + waznosc + zwiazek z chwila
        Episode Recall(Mind m, string who, string where, string type, int emotion, Func<Episode, bool> filter)
        {
            string tag = TagNow();
            Episode best = null; double bs = -1;
            foreach (var ep in m.Epi)
            {
                if (!PublicEpisode(ep) || ep.Misty || filter != null && !filter(ep)) continue;
                double rec = Math.Exp(-(SoulNow - ep.LastRecall).TotalDays / 3);
                int common = 0;
                if (who != null && (ep.Who == who || ep.Whom == who)) common += 2;
                if (where != null && ep.Where == where) common++;
                if (type != null && ep.Type == type) common++;
                if (emotion >= 0 && ep.Emotion == emotion) common++;
                foreach (var tg in tag.Split(',')) if (ep.Tag.Contains(tg)) common++;
                double s = rec + ep.Importance + common / 6.0 + rnd.NextDouble() * 0.25;
                if (s > bs) { bs = s; best = ep; }
            }
            if (best != null) { best.Recalls++; best.LastRecall = SoulNow; }
            return best;
        }

        // ------------------------------------------------- co sekunde
        void MemoryTick(IPet p, Mind m, int now)
        {
            // pamiec robocza -> epizodyczna (najsilniejsze wpisy), reszta przepada
            if (m.Work.Count > 0 && m.Timers.Due("work",now,6000))
            {
                foreach (var ep in m.Work)
                {
                    if (ep.Importance < 0.2) continue;
                    var same = m.Epi.LastOrDefault(x => PublicEpisode(x) && !x.Misty && x.Type == ep.Type && x.Who == ep.Who && x.Whom == ep.Whom && (ep.When - x.When).TotalMinutes < 30
                                                        && (ep.Type != "znalezisko" || x.Extra == ep.Extra));      // krysztal nie ginie w serii patykow
                    if (same != null) { same.Importance = Math.Min(1, same.Importance + 0.03); same.Repeats++; same.EmoStr = Math.Max(same.EmoStr, ep.EmoStr); }
                    else m.Epi.Add(ep);
                }
                m.Work.Clear();
            }
            if (m.Timers.Due("forget",now,60000)) { Forget(m); for (int i = 0; i < Mind.PlaceN; i++) m.Places[i] *= 0.9995; }     // miejsca bledna przez kilka dni
            if (m.InferAcc > 3 && !p.Sleeping) Infer(p, m);
            Ruminate(p, m, now);

            // sen porzadkuje pamiec
            if (p.Sleeping)
            {
                if (!m.WasAsleep) { m.WasAsleep = true; m.AsleepAt = now; m.Consolidated = false; }
                else if (!m.Consolidated && now - m.AsleepAt > (SoulSpeed > 1 ? 8000 : 25000)) { m.Consolidated = true; Consolidate(p, m); }
                DreamTick(p, m, now);
            }
            else if (m.WasAsleep)
            {
                m.WasAsleep = false;
                Woke(p, m, now);                                                   // humor dnia zalezy od tego, jak sie spalo
                if (m.Consolidated && m.LastDream != "") { QueueSay(p, m, m.DreamBad ? "sen_zly" : "sen_dobry", 0.6, "sen", m.LastDream, false); m.LastDream = ""; }
            }
        }

        // silne wspomnienie co jakis czas wraca samo
        void Ruminate(IPet p, Mind m, int now)
        {
            if (p.Sleeping || !p.Free || (SoulNow - m.LastRumin).TotalMinutes < (SoulSpeed > 1 ? 200 : 12) || rnd.Next(60) != 0) return;
            m.LastRumin = SoulNow;
            var ep = Recall(m, null, PlaceOf(p), null, m.TopEmo, x => (m.LastSpeechMemory==null || !Psy.Same(x,m.LastSpeechMemory)) && x.Importance > 0.45 && (SoulNow - x.When).TotalHours > 2);
            if (ep == null) return;
            if (ep.Emotion >= 0) m.Emo[ep.Emotion] = Math.Max(m.Emo[ep.Emotion], ep.EmoStr * 0.4);
            p.FaceTo(p.Facing);                                                     // przystaje
            SayMemory(p, m, ep, true);
            Social.Log("dusza: " + m.T.Name + " wraca mysla do: " + ep.Type + " (" + ep.When.ToString("MM-dd HH:mm") + ")");
        }

        // ------------------------------------------------- wnioski
        class Rule { public string Type, About, Text, Contra, Opinion; public int Min; public int Emo = -1; }
        static readonly Rule[] rules =
        {
            new Rule { Type = "glaskanie", About = "ty", Min = 4, Text = "często mnie głaszczesz", Contra = "zaniedbanie" },
            new Rule { Type = "drapanie", About = "ty", Min = 3, Text = "wiesz, gdzie lubię być drapan[y|a]" },
            new Rule { Type = "miska_ty", About = "ty", Min = 3, Text = "pilnujesz, żeby miska była pełna", Contra = "glod" },
            new Rule { Type = "prosba_ok", About = "ty", Min = 3, Text = "pomagasz mi, kiedy proszę", Contra = "zaniedbanie" },
            new Rule { Type = "potrzasanie", About = "ty", Min = 2, Text = "czasem obchodzisz się ze mną ostro", Contra = "drapanie" },
            new Rule { Type = "ty_wracasz", About = "ty", Min = 3, Text = "zawsze do nas wracasz" },
            new Rule { Type = "pochwala", About = "ty", Min = 3, Text = "lubisz moje sztuczki" },
            new Rule { Type = "ogien_ty", About = "ty", Min = 3, Text = "dbasz o nasze ognisko" },
            new Rule { Type = "kradziez", About = "inny", Min = 2, Text = "{kto} zabiera cudze rzeczy", Opinion = "zabiera cudze" },
            new Rule { Type = "jablko", About = "inny", Min = 4, Text = "{kto} ciągle coś je", Opinion = "łakomy" },
            new Rule { Type = "klotnia", About = "para", Min = 3, Text = "{kto} i ja nie umiemy się dogadać", Contra = "przytulenie", Opinion = "kłótliwy" },
            new Rule { Type = "przytulenie", About = "para", Min = 3, Text = "{kto} naprawdę mnie lubi", Contra = "klotnia", Opinion = "ciepły" },
            new Rule { Type = "pocieszenie", About = "inny", Min = 2, Text = "{kto} troszczy się o innych", Opinion = "troskliwy" },
            new Rule { Type = "psota", About = "inny", Min = 2, Text = "{kto} lubi psocić", Opinion = "psotny" },
            new Rule { Type = "znalezisko", About = "inny", Min = 3, Text = "{kto} ma nosa do skarbów", Opinion = "zaradny" },
            new Rule { Type = "ptak_sploszony", About = "inny", Min = 2, Text = "{kto} płoszy nam ptaki", Opinion = "niecierpliwy" },
            new Rule { Type = "berek", About = "para", Min = 3, Text = "z {kim} najlepiej mi się bawi", Opinion = "wesoły" },
            new Rule { Type = "znalezisko", About = "ja", Min = 3, Text = "mam nosa do skarbów" },
            new Rule { Type = "pochwala", About = "ja", Min = 3, Text = "umiem zrobić na Tobie wrażenie" },
            new Rule { Type = "domek_krok", About = "ja", Min = 3, Text = "lubię budować" },
            new Rule { Type = "pilka", About = "ja", Min = 5, Text = "piłka to moja ulubiona rzecz" },
            new Rule { Type = "samotnosc", About = "ja", Min = 3, Text = "nie lubię być s[am|ama]" },
            new Rule { Type = "kocyk", About = "ja", Min = 3, Text = "najlepiej śpi mi się pod kocykiem" },
            new Rule { Type = "ognisko", About = "ja", Min = 4, Text = "ogień mnie uspokaja" },
            new Rule { Type = "sadzenie", About = "ja", Min = 2, Text = "lubię patrzeć, jak coś rośnie" },
            new Rule { Type = "pocieszenie", About = "ja", Min = 2, Text = "umiem pocieszać innych" },
            new Rule { Type = "ptak_sploszony", About = "ja", Min = 2, Text = "za szybko podchodzę do ptaków" },
        };

        void Infer(IPet p, Mind m)
        {
            m.InferAcc = 0;
            var recent = m.Epi.Where(x => PublicEpisode(x) && !x.Misty && x.Type != "wniosek").Reverse().Take(60).Reverse().Concat(m.Work).ToList();
            string me = m.T.Name;
            // lek, ktory zwierzak sam u siebie zauwaza
            var fears = recent.Where(x => x.Emotion == EFear).GroupBy(x => FearOf(x.Type)).Where(g => g.Key != null && g.Count() >= 3).ToList();
            foreach (var g in fears)
            {
                string key = "wn:lek:" + g.Key;
                if (!m.Firsts.Add(key)) continue;
                if (!m.Fears.Contains(g.Key) && m.Fears.Count < 3) m.Fears.Add(g.Key);
                m.Self[2] = Math.Max(0, m.Self[2] - 0.1);
                Conclude(p, m, key, "chyba boję się " + FearGen(g.Key), me, null);
                return;
            }
            foreach (var r in rules)
            {
                IEnumerable<IGrouping<string, Episode>> groups;
                if (r.About == "ty") groups = recent.Where(x => x.Type == r.Type && (x.Whom == me || TypeInfo(x.Type).Has('N'))).GroupBy(x => "Ty");
                else if (r.About == "ja") groups = recent.Where(x => x.Type == r.Type && x.Who == me && x.Source == "ja").GroupBy(x => me);
                else if (r.About == "para") groups = recent.Where(x => x.Type == r.Type && (x.Who == me || x.Whom == me)).GroupBy(x => x.Who == me ? x.Whom : x.Who);
                else groups = recent.Where(x => x.Type == r.Type && x.Who != me && x.Who != "" && x.Who != "Ty").GroupBy(x => x.Who);
                foreach (var g in groups)
                {
                    if (g.Key == "" || g.Count() < r.Min) continue;
                    string key = "wn:" + r.Type + ":" + r.About + ":" + g.Key;
                    if (!m.Firsts.Add(key)) continue;
                    if (r.Opinion != null) Opinion(m, g.Key, r.Opinion, 1);
                    if (r.About == "ja") SelfFromDeed(m, r.Type);
                    Conclude(p, m, key, r.Text, g.Key, r.Contra);
                    return;
                }
            }
        }

        static string FearOf(string type)
        {
            switch (type)
            {
                case "fajerwerki": case "pobudka": case "trzesienie": return "huk";
                case "wysokosc": return "wysokość";
                case "kapiel": return "kąpiel";
                case "samotnosc": case "ty_znikasz": return "samotność";
                case "zly_sen": return "ciemność";
                default: return null;
            }
        }
        public static string FearGen(string f) { switch (f) { case "huk": return "huku"; case "wysokość": return "wysokości"; case "kąpiel": return "kąpieli"; case "samotność": return "samotności"; default: return "ciemności"; } }

        void Conclude(IPet p, Mind m, string key, string text, string about, string contra)
        {
            string t = text.Replace("{kto}", about).Replace("{kim}", NameCase(about, 4));
            var ep = new Episode { Type = "wniosek", Who = about, Extra = t, Where = key, Whom = contra ?? "", When = SoulNow, LastRecall = SoulNow, Importance = 0.6, Source = "wniosek", Tag = TagNow() };
            m.Epi.Add(ep);
            Social.Log("dusza: WNIOSEK " + m.T.Name + ": " + t);
            QueueSay(p, m, "wniosek", 0.7, "wniosek", Resolve(m, t, null), about == m.T.Name);
        }

        // wniosek obalony przez pozniejsze zdarzenia
        void CheckRefuted(IPet p, Mind m, Percept pc)
        {
            foreach (var c in m.Epi)
            {
                if (c.Type != "wniosek" || c.Whom == "" || c.Whom != pc.Type || c.Misty) continue;
                bool about = c.Who == "Ty" ? pc.Who == "Ty" || pc.Info.Has('U') || pc.Type == "zaniedbanie" || pc.Type == "glod" : pc.Who == c.Who || pc.Whom == c.Who;
                if (!about) continue;
                c.Against++;
                if (c.Against < 2) continue;
                c.Misty = true;
                m.Firsts.Remove(c.Where);
                Social.Log("dusza: WNIOSEK OBALONY " + m.T.Name + ": " + c.Extra);
                if (c.Who != "Ty") QueueSay(p, m, "wniosek_obalony", 0.7, "wniosek", Resolve(m, c.Extra, null), false);
                return;
            }
        }

        // ------------------------------------------------- sen: watki, wnioski, kandydat do historii zycia, sen, dziennik
        void Consolidate(IPet p, Mind m)
        {
            DateTime day = SoulNow.Date;
            var today = m.Epi.Where(x => PublicEpisode(x) && !x.Misty && x.When.Date == day && x.Type != "wniosek").ToList();
            foreach (var g in today.GroupBy(x => x.Type + "|" + x.Who + "|" + x.Whom).Where(g => g.Count() >= 4).ToList())
            {
                var keep = g.OrderByDescending(x => x.Importance).First();
                foreach (var x in g) if (x != keep) m.Epi.Remove(x);
                keep.Extra = "cały dzień"; keep.Importance = Math.Min(1, keep.Importance + 0.1);
            }
            if (m.InferAcc > 1.2) Infer(p, m);
            var top = today.OrderByDescending(x => x.Importance * (0.5 + x.EmoStr)).FirstOrDefault();
            if (top != null && top.Importance * (0.5 + top.EmoStr) > 0.55) AddAuto(m, top, "");
            MakeDream(p, m, today);
            if (!m.DreamBad) m.Stress = Math.Max(0, m.Stress - 0.2);
            WriteDiary(p, m, today);
            Social.Log("dusza: " + m.T.Name + " porzadkuje pamiec we snie (dzis " + today.Count + " zdarzen, razem " + m.Epi.Count + ", historia " + m.Auto.Count + ")");
        }

        // ------------------------------------------------- zapis
        static string SoulPath(string name)
        {
            if (SavePath == null) return null;
            return Path.Combine(Path.GetDirectoryName(SavePath), name + (SoulSpeed != 1 ? "-test" : "") + ".txt");
        }
        static string Cl(string s) { return (s ?? "").Replace('\t', ' ').Replace('\r', ' ').Replace('\n', ' '); }
        static string Dt(DateTime d) { return d.ToString("yyyy-MM-ddTHH:mm:ss", IC); }
        static DateTime PD(string s) { DateTime d; return DateTime.TryParseExact(s, "yyyy-MM-ddTHH:mm:ss", IC, System.Globalization.DateTimeStyles.None, out d) ? d : DateTime.MinValue; }
        static string J(IEnumerable<string> a) { return string.Join(";", a.Select(x => Cl(x).Replace(';', ',')).ToArray()); }
        static string[] Sp(string s) { return string.IsNullOrEmpty(s) ? new string[0] : s.Split(';'); }
        string soulBackupDay = "";

        internal bool ToggleSoul()
        {
            if (ProfileBlocked || (SoulOn && !SoulSave())) return false;
            SoulOn = !SoulOn;
            if (!SoulOn) { ResetSupport(); ClearPage(); }
            return true;
        }

        public bool SoulSave()
        {
            if (ProfileBlocked) return false;
            if (Host is SheepApp && soulStarted && SoulOn)
            {
                ((SheepApp)Host).SaveAll();
                return !ProfileBlocked;
            }
            return SaveSoulData(null);
        }
        // Limity, zeby pliki dusz nie rosly bez konca (zapis co minute): najstarsze wpisy odpadaja.
        // Nieprzeczytane listy zostaja zawsze.
        static void Przytnij(Mind m)
        {
            if (m.Dreams.Count > 60) m.Dreams.RemoveRange(0, m.Dreams.Count - 60);          // okno pokazuje 30 ostatnich snow
            if (m.Diary.Count > 400) m.Diary.RemoveRange(0, m.Diary.Count - 400);
            int przeczytane = m.Letters.Count(x => x.Read);
            if (przeczytane > 150) { int usun = przeczytane - 150; m.Letters.RemoveAll(x => x.Read && usun-- > 0); }
            var rozdzialy = m.Auto.Where(e => e.Type == "rozdzial").OrderBy(e => e.When).ToList();
            if (rozdzialy.Count > 60) foreach (var e in rozdzialy.Take(rozdzialy.Count - 60)) m.Auto.Remove(e);
        }

        bool SaveSoulData(List<string> main)
        {
            string path = SoulPath("owieczka-dusze");
            if (ProfileBlocked) return false;
            if (path == null || !soulStarted || !SoulOn) return true;
            try
            {
                var L = new List<string> { "v\t3", "# Dusze zwierzakow: pamiec, przekonania, obraz siebie. Plik prywatny, nie wysylac do repozytorium." };
                var N = new List<string> { "v\t2", "# Dzienniki, listy i sny zwierzakow." };
                L.Add("user\tlast\t" + Dt(DateTime.Now));
                if (speechStartDone) L.Add("user\tmowa_start\t1");          // startowe poziomy mowy juz rozdane
                if (WatchApps) foreach (var kv in UserTopics) L.Add("user\ttemat\t" + kv.Key + "\t" + kv.Value);   // przy wylaczonej obserwacji tematy nie sa zapisywane
                foreach (var m in minds.Values.Concat(loadedMinds)) Przytnij(m);
                for (int w = 0; w < 2; w++) L.Add("user\thist\t" + w + "\t" + string.Join(";", arriveHist[w].Select(x => x.ToString()).ToArray()));
                foreach (var m in minds.Values.Concat(loadedMinds))
                {
                    if (m.T != null && m.ArchLine == "") m.LastSeen = DateTime.Now;
                    L.Add(string.Join("\t", new[] { "mind", m.Id, Cl(m.T != null ? m.T.Name : m.Name), S(m.Stress), S(m.Warmth), S(m.Vigor), S(m.Focus), S(m.Trust), m.Petted.ToString(), m.Asked.ToString(),
                        m.Helped.ToString(), m.Rough.ToString(), m.Style, m.Role, J(m.Values), J(m.Fears), J(m.Self.Select(x => S(x))), m.Dream, Dt(m.DreamSince), J(m.DreamsDone),
                        m.Said.ToString(), m.Voice.ToString(), m.Variant.ToString(), Cl(m.FavWord), Cl(m.Keepsake), Cl(m.KeepsakeWhy), Dt(m.LastSeen), Dt(m.LastCore), S(m.InferAcc),
                        J(m.Firsts), J(m.Rituals), m.Consoled.ToString(), m.Pranks.ToString(), m.Led.ToString(), J(m.UserWords), m.EdgeVisits.ToString(), Dt(m.LastReflect), Dt(m.LastLetter), S(m.Suffer) }));
                    L.Add("psy\t" + m.Id + "\t" + m.Psy.Encode(m));
            if (m.ArchLine != "") L.Add("arch\t" + m.Id + "\t" + m.ArchLine);
                    foreach (var ep in m.Epi) L.Add(EpiLine(m, "E", ep));
                    foreach (var ep in m.Auto) L.Add(EpiLine(m, "A", ep));
                    foreach (var c in m.Cores) L.Add(string.Join("\t", new[] { "core", m.Id, Cl(c.Text), c.Trait, S(c.Delta), Dt(c.When) }));
                    foreach (var kv in m.Answers) L.Add("ans\t" + m.Id + "\t" + Cl(kv.Key) + "\t" + Cl(kv.Value));
                    foreach (var kv in m.Opin) foreach (var o in kv.Value) L.Add("opin\t" + m.Id + "\t" + Cl(kv.Key) + "\t" + Cl(o.Key) + "\t" + S(o.Value));
                    foreach (var kv in m.Ways) foreach (var o in kv.Value) L.Add("way\t" + m.Id + "\t" + kv.Key + "\t" + o.Key + "\t" + S(o.Value));
                    foreach (var kv in m.RitualHits) L.Add("rit\t" + m.Id + "\t" + kv.Key + "\t" + kv.Value);
                    L.Add("live\t" + m.Id + "\t" + S(m.DayMood) + "\t" + Dt(m.DayAt) + "\t" + J(m.Places.Select(x => S(x))) + "\t" + m.SpeechLock);
                    foreach (var g in m.Goals) L.Add(string.Join("\t", new[] { "goal", m.Id, g.Kind, Cl(g.Target), S(g.Weight), Dt(g.Created), g.Tries.ToString() }));
                    foreach (var n in m.Diary) N.Add(NoteLine(m, "D", n));
                    foreach (var n in m.Letters) N.Add(NoteLine(m, "L", n));
                    foreach (var n in m.Dreams) N.Add(NoteLine(m, "S", n));
                }
                // kopia z poprzedniego dnia
                string today = DateTime.Today.ToString("yyyy-MM-dd");
                if (soulBackupDay != today && File.Exists(path))
                {
                    CheckSession(ProfileFiles().Select(Fingerprint).ToArray());
                    soulBackupDay = today;
                    if (File.GetLastWriteTime(path).Date < DateTime.Today) File.Copy(path, SoulPath("owieczka-dusze-wczoraj"), true);
                }
                CommitProfile(main, L, N);
                SaveSucceeded();
            }
            catch (Exception ex) { if (!TransientSaveError(ex)) BlockProfile(path, 0, ex); return false; }
            return true;
        }

        // Dziennik wycofania dla trzech dotychczasowych nazw i sum kontrolnych.
        static string[] ProfileFiles()
        {
            return new[] { SavePath, SoulPath("owieczka-dusze"), SoulPath("owieczka-dzienniki"), SavePath + ".sha256" };
        }
        static string Fingerprint(string file)
        {
            if (Directory.Exists(file)) throw new IOException("Folder zamiast pliku profilu");
            if (!File.Exists(file)) return "-";
            using (var stream = File.OpenRead(file))
            using (var hash = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(stream)).Replace("-", "");
        }
        static void Publish(string from, string to)
        {
            if (File.Exists(to)) File.Replace(from,to,null);
            else File.Move(from,to);
        }
        static void Stage(string file, IEnumerable<string> lines)
        {
            using (var stream = new FileStream(file,FileMode.Create,FileAccess.Write,FileShare.None))
            using (var writer = new StreamWriter(stream,new System.Text.UTF8Encoding(false,true)))
            {
                foreach (string line in lines) writer.WriteLine(line);
                writer.Flush();
                stream.Flush(true);
            }
        }
        string[] sessionVersion;

        // UTF-8 z BOM lub bez. Nie zastępuj uszkodzonych bajtów znakiem zastępczym.
        static string[] ReadProfileLines(string path)
        {
            var lines=new List<string>();
            using(var r=new StreamReader(path,new System.Text.UTF8Encoding(true,true),false))
            {
                string line;
                while((line=r.ReadLine())!=null) lines.Add(line);
            }
            return lines.ToArray();
        }
        void CheckSession(string[] actual)
        {
            if (sessionVersion!=null && !sessionVersion.SequenceEqual(actual))
                throw new IOException("Zawartość profilu zmieniła się od wczytania");
        }
        static void CheckVoice(int voice)
        {
            if (voice < -1 || voice >= VoiceNames.Length) throw new InvalidDataException("Nieznany głos");
        }
        static void CheckEmotion(int emotion)
        {
            if (emotion < -1 || emotion >= Mind.NE) throw new InvalidDataException("Nieznana emocja");
        }
        static void VerifyProfile()
        {
            var f=ProfileFiles();
            if (f.Any(Directory.Exists)) throw new IOException("Katalog zamiast pliku profilu");
            if (File.Exists(f[1]) != File.Exists(f[2])) throw new InvalidDataException("Niepełna para dusze/dzienniki");
            if (File.Exists(f[3]) && !File.ReadAllLines(f[3]).SequenceEqual(f.Take(3).Select(Fingerprint)))
                throw new InvalidDataException("Niespójny zestaw profilu");
        }
        static void RecoverProfile()
        {
            string marker=SavePath+".pending";
            if (!File.Exists(marker)) return;
            var files=ProfileFiles();
            string[] info=File.ReadAllLines(marker);
            if (info.Length!=8) throw new InvalidDataException("Niekompletny dziennik zapisu");
            // Najpierw sprawdź wszystkie kopie. Możliwa jest też przerwa w trakcie wycofywania.
            for(int i=0;i<4;i++)
            {
                string cur=Fingerprint(files[i]);
                if (cur!=info[i] && cur!=info[4+i]) throw new InvalidDataException("Plik zmieniony zewnętrznie");
                if (info[i]!="-" && Fingerprint(files[i]+".bak")!=info[i]) throw new InvalidDataException("Niespójna kopia");
            }
            for(int i=0;i<4;i++)
            {
                string p=files[i];
                if (Fingerprint(p)==info[i]) continue;
                if (info[i]=="-") File.Delete(p); // powstał w niezatwierdzonej transakcji i zgadza się jego SHA
                else { File.Copy(p+".bak", p+".restore",true); Publish(p+".restore",p); }
            }
            if (!files.Select(Fingerprint).SequenceEqual(info.Take(4))) throw new IOException("Wycofanie niepełne");
            File.Delete(marker);
        }
        void CommitProfile(List<string> main,List<string> mindsData,List<string> notes)
        {
            RecoverProfile();
            VerifyProfile();
            var files=ProfileFiles();
            string marker=SavePath+".pending";
            var old=files.Select(Fingerprint).ToArray();
            CheckSession(old);
            var next=(string[])old.Clone();
            var data=new List<string>[] { main, mindsData, notes, null };
            for(int i=0;i<4;i++)
            {
                // Bez istniejącego pliku głównego sam eksport dusz zachowuje zgodność ze starszym formatem.
                if (i==3 && next[0]!="-") data[3]=next.Take(3).ToList();
                if (data[i]==null) continue;
                string tmp=files[i]+".tmp";
                Stage(tmp,data[i]);
                if (!File.ReadAllLines(tmp).SequenceEqual(data[i])) throw new InvalidDataException("Weryfikacja zapisu");
                next[i]=Fingerprint(tmp);
            }
            for(int i=0;i<4;i++)
            {
                if (old[i]=="-") continue;
                string p=files[i];
                if (!File.Exists(p+".original")) File.Copy(p,p+".original");
                File.Copy(p,p+".bak",true);
                if (Fingerprint(p+".bak")!=old[i]) throw new IOException("Kopia zmieniona");
            }
            Stage(marker+".tmp",old.Concat(next));
            if (!files.Select(Fingerprint).SequenceEqual(old)) throw new IOException("Profil zmieniony podczas zapisu");
            File.Move(marker+".tmp",marker);
            try
            {
                for(int i=0;i<4;i++)
                    if (data[i]!=null) Publish(files[i]+".tmp",files[i]);
                if (!files.Select(Fingerprint).SequenceEqual(next)) throw new IOException("Zapis niekompletny");
                File.Delete(marker);
                sessionVersion=next;
            }
            catch { RecoverProfile(); throw; }
        }

        static string EpiLine(Mind m, string list, Episode e)
        {
            return string.Join("\t", new[] { "epi", m.Id, list, e.Type, Cl(e.Who), Cl(e.Whom), Cl(e.Where), Cl(e.Extra), Dt(e.When), Dt(e.LastRecall), e.Emotion.ToString(),
                S(e.EmoStr), S(e.Importance), e.Recalls.ToString(), Cl(e.Source), e.Misty ? "1" : "0", e.Chapter ? "1" : "0", e.Tag, e.Against.ToString(), e.EventId });
        }
        static string NoteLine(Mind m, string kind, Note2 n) { return "note\t" + m.Id + "\t" + kind + "\t" + Dt(n.When) + "\t" + (n.Read ? "1" : "0") + "\t" + Cl(n.Text); }

        DateTime userLastSeen = DateTime.MinValue;
        readonly int[][] arriveHist = { new int[24], new int[24] };

        void SoulLoad()
        {
            string path = SoulPath("owieczka-dusze");
            if (path == null || ProfileBlocked) return;
            string currentFile = path;
            int row = 0;
            try
            {
                RecoverProfile();
                VerifyProfile();
                CheckSession(ProfileFiles().Select(Fingerprint).ToArray());
                var by = new Dictionary<string, Mind>();
                var seenPsy = new HashSet<string>();
                foreach (string file in new[] { path, SoulPath("owieczka-dzienniki") })
                {
                    currentFile = file; row = 0;
                    if (!File.Exists(file)) continue;
                    if (new FileInfo(file).Length == 0) throw new InvalidDataException();
                    var rows = ReadProfileLines(file);
                    if (rows.Length == 0 || (rows[0].StartsWith("v\t") && !rows.Skip(1).Any(x => !string.IsNullOrWhiteSpace(x)))) throw new InvalidDataException();
                    foreach (var line in rows)
                    {
                        var f = line.Split('\t');
                        row++;
                        if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                        if (f[0]=="v") { if (f.Length!=2 || (file==path ? !new[]{"1","2","3"}.Contains(f[1]) : !new[]{"1","2"}.Contains(f[1]))) throw new InvalidDataException(); continue; }
                        if ((file==path)==(f[0]=="note")) throw new InvalidDataException();
                        if (f[0]=="psy" && (f.Length!=3 || !seenPsy.Add(f[1]))) throw new InvalidDataException();
                        if ((f[0] == "mind" && (f.Length < 38 || f[1].Length == 0 || by.ContainsKey(f[1]))) ||
                            (f[0] == "note" && (f.Length < 6 || !by.ContainsKey(f[1]))))
                            throw new InvalidDataException();
                        Mind m = null;
                        if (f.Length > 1 && f[0] != "user" && f[0] != "v") by.TryGetValue(f[1], out m);
                        if (f[0] == "user" && f.Length >= 4 && f[1] == "temat") { int tc; if (int.TryParse(f[3], out tc)) UserTopics[f[2]] = tc; }
                        else if (f[0] == "user" && f.Length >= 3 && f[1] == "last") userLastSeen = PD(f[2]);
                        else if (f[0] == "user" && f.Length >= 3 && f[1] == "mowa_start") speechStartDone = true;
                        else if (f[0] == "user" && f.Length >= 4 && f[1] == "hist")
                        {
                            int w = f[2] == "1" ? 1 : 0; var a = Sp(f[3]);
                            for (int i = 0; i < 24 && i < a.Length; i++) int.TryParse(a[i], out arriveHist[w][i]);
                        }
                        else if (f[0] == "mind" && f.Length >= 38)
                        {
                            m = new Mind { Id = f[1], Name = f[2], Stress = D(f[3]), Warmth = D(f[4]), Vigor = D(f[5]), Focus = D(f[6]), Trust = D(f[7]), Petted = int.Parse(f[8]), Asked = int.Parse(f[9]),
                                Helped = int.Parse(f[10]), Rough = int.Parse(f[11]), Style = f[12], Role = f[13], Values = Sp(f[14]), Dream = f[17], DreamSince = PD(f[18]),
                                Said = int.Parse(f[20]), Voice = int.Parse(f[21]), Variant = int.Parse(f[22]), FavWord = f[23], Keepsake = f[24], KeepsakeWhy = f[25], LastSeen = PD(f[26]),
                                LastCore = PD(f[27]), InferAcc = D(f[28]), Consoled = int.Parse(f[31]), Pranks = int.Parse(f[32]), Led = int.Parse(f[33]), EdgeVisits = int.Parse(f[35]),
                                LastReflect = PD(f[36]), LastLetter = PD(f[37]) };
                            CheckVoice(m.Voice);
                            if (f.Length >= 39) m.Suffer = D(f[38]);
                            m.Fears.AddRange(Sp(f[15]));
                            var sf = Sp(f[16]); for (int i = 0; i < 6 && i < sf.Length; i++) m.Self[i] = D(sf[i]);
                            m.DreamsDone.AddRange(Sp(f[19]));
                            foreach (var x in Sp(f[29])) m.Firsts.Add(x);
                            m.Rituals.AddRange(Sp(f[30])); m.UserWords.AddRange(Sp(f[34]));
                            by[m.Id] = m; loadedMinds.Add(m);
                        }
                        else if (m == null) throw new InvalidDataException();
                        else if (f[0]=="psy" && f.Length==3) Psy.Decode(m,f[2]);
                        else if (f[0] == "arch" && f.Length >= 4) m.ArchLine = string.Join("\t", f.Skip(2).ToArray());
                        else if (f[0] == "epi" && f.Length >= 18)
                        {
                            var e = new Episode { Type = f[3], Who = f[4], Whom = f[5], Where = f[6], Extra = f[7], When = PD(f[8]), LastRecall = PD(f[9]), Emotion = int.Parse(f[10]),
                                EmoStr = D(f[11]), Importance = D(f[12]), Recalls = int.Parse(f[13]), Source = f[14], Misty = f[15] == "1", Chapter = f[16] == "1", EventId=f.Length>19?f[19]:"", Tag = f[17], Against = f.Length > 18 ? int.Parse(f[18]) : Math.Max(0,-int.Parse(f[13])) };
                            CheckEmotion(e.Emotion);
                            e.Recalls = Math.Max(0,e.Recalls);
                            if (e.Type != "rozdzial" && e.Type != "wniosek" && TypeInfo(e.Type) == null) continue;
                            (f[2] == "A" ? m.Auto : m.Epi).Add(e);
                        }
                        else if (f[0] == "core" && f.Length >= 6) m.Cores.Add(new Core { Text = f[2], Trait = f[3], Delta = D(f[4]), When = PD(f[5]) });
                        else if (f[0] == "ans" && f.Length >= 4) m.Answers[f[2]] = f[3];
                        else if (f[0] == "opin" && f.Length >= 5) Opinion(m, f[2], f[3], D(f[4]));
                        else if (f[0] == "way" && f.Length >= 5) WayAdd(m, f[2], f[3], D(f[4]));
                        else if (f[0] == "rit" && f.Length >= 4) m.RitualHits[f[2]] = int.Parse(f[3]);
                        else if (f[0] == "live" && f.Length >= 5)
                        {
                            m.DayMood = D(f[2]); m.DayAt = PD(f[3]);
                            var pl = Sp(f[4]); for (int i = 0; i < Mind.PlaceN && i < pl.Length; i++) m.Places[i] = D(pl[i]);
                            int lk; if (f.Length >= 6 && int.TryParse(f[5], out lk)) m.SpeechLock = Math.Max(0, Math.Min(Levels, lk));
                        }
                        else if (f[0] == "goal" && f.Length >= 6) m.Goals.Add(new Goal { Kind = f[2], Target = f[3], Weight = D(f[4]), Created = PD(f[5]), Tries = f.Length > 6 ? int.Parse(f[6]) : 0 });
                        else if (f[0] == "note" && f.Length >= 6)
                        {
                            if (!new[]{"D","L","S"}.Contains(f[2]) || (f[4]!="0" && f[4]!="1")) throw new InvalidDataException();
                            var n = new Note2 { When = PD(f[3]), Read = f[4] == "1", Text = f[5] };
                            (f[2] == "D" ? m.Diary : f[2] == "L" ? m.Letters : m.Dreams).Add(n);
                        }
                        else throw new InvalidDataException();
                    }
                }
                CheckSession(ProfileFiles().Select(Fingerprint).ToArray());
                soulHadMinds = loadedMinds.Count > 0;
                Social.Log("dusza: wczytano " + loadedMinds.Count + " umyslow, ostatnio widziano uzytkownika " + (userLastSeen == DateTime.MinValue ? "nigdy" : Dt(userLastSeen)));
            }
            catch (Exception ex) { loadedMinds.Clear(); BlockProfile(currentFile, row, ex); }
        }
    }
}
