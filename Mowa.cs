using System;
using System.Collections.Generic;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        readonly Queue<string> recentLines = new Queue<string>();
        bool lastWasQuestion;
        DateTime recentAt;

        static bool PublicEpisode(Episode ep)
        {
            return ep != null && !(ep.Source ?? "").StartsWith("sekret:", StringComparison.Ordinal);
        }

        static string ReplyKind(string key, string ans)
        {
            if (key == "smutek") return ans == "Tak" ? "odp_smutek" : "odp_neutralna";
            if (key == "zmeczenie" && ans == "Nie bardzo") return "odp_sily";
            if (key == "boli" && ans == "Nie teraz") return "odp_potem";
            if (key == "praca") return ans == "Tak" ? "odp_praca" : "odp_neutralna";
            if (ans == "Nie wiem" || key == "wolisz" || key == "sen" || key == "muzyka"
                || key == "snieg" || key == "ekran" || key == "krawedz") return "odp_neutralna";
            return "odp_user";
        }

        static bool PlainSpeech(string id)
        {
            return id.StartsWith("odmowa") || id.StartsWith("odp_") || id.StartsWith("plan_")
                || id.StartsWith("figiel") || id.StartsWith("tesknota") || id == "sekret"
                || id == "przeprosiny" || id == "dasy_jeszcze" || id == "po_huku"
                || id == "dzien_zly" || id == "niewyspany" || id == "miejsce_zle"
                || id == "deszcz" || id == "pauza_mowa" || id == "glaskanie_dosc"
                || id == "odejscie_pyta" || id == "skarga_na" || id == "sprostowanie";
        }

        static bool CriticalSpeech(string id)
        {
            return id == "bol" || id == "cierpienie" || id == "glaskanie_dosc" ||
                id == "odmowa_reka" || id == "strach" || id.StartsWith("prosba");
        }

        // Jedna pula na poziom widoczny. Etapy 2 i 3 należą do tego samego poziomu.
        static List<string> LevelPool(string id, int stage, int mood, Dictionary<string,string> slots)
        {
            var pool = new List<string>();
            List<string> variants;
            for (int s = stage; s >= (stage == 3 ? 2 : stage); --s)
            {
                if (mood != 0 && templates.TryGetValue(id+"|"+s+"|"+mood, out variants)) pool.AddRange(variants);
                if (templates.TryGetValue(id+"|"+s+"|0", out variants)) pool.AddRange(variants);
            }
            pool.RemoveAll(x => !Fillable(x, slots));
            return pool;
        }

        static bool Fresh(Mind m, string line, DateTime now)
        {
            DateTime t;
            return !m.Used.TryGetValue(line, out t) || t>now || (now-t).TotalHours >= 24;
        }

        string PickLine(Mind m, string id, int stage, int mood, Dictionary<string,string> slots, bool direct)
        {
            var all = new List<string>();
            var now = DateTime.Now;
            if ((now-recentAt).TotalMinutes >= 10) recentLines.Clear();
            var personal = mood == 2 || stage < 3 || m.Voice < 0
                ? new List<string>() : LevelPool("glos"+m.Voice+"_"+id, 3, 0, slots);
            for (int s=stage; s >= (stage==1 ? 1 : 2); s--)
            {
                var pool = LevelPool(id,s,mood,slots);
                if (s==stage) pool.AddRange(personal);
                all.AddRange(pool);
                var fresh = pool.Where(x => Fresh(m,x,now) && !recentLines.Contains(x)).ToList();
                if (fresh.Count != 0)
                {
                    var own = fresh.Where(personal.Contains).ToList();
                    if (own.Count > 0 && rnd.Next(3)==0) fresh = own;
                    else if (mood != 0 && rnd.Next(2)==0)
                    {
                        List<string> marked;
                        if (templates.TryGetValue(id+"|"+s+"|"+mood,out marked))
                        {
                            var match = fresh.Where(marked.Contains).ToList();
                            if (match.Count > 0) fresh = match;
                        }
                    }
                    var pick = fresh[rnd.Next(fresh.Count)];
                    if (fresh.Count > 2)
                    {
                        var alt = fresh[rnd.Next(fresh.Count)];
                        if (m.Stress > .7 && alt.Length < pick.Length) pick=alt;
                        else if (m.Vigor > .75 && stage >= 4 && alt.Length > pick.Length) pick=alt;
                    }
                    return pick;
                }
                if (s==3) break;
            }
            if (all.Count==0) return null;
            bool urgent = direct || CriticalSpeech(id);
            if (!urgent) all.RemoveAll(x => {
                DateTime t;
                return recentLines.Contains(x) || (m.Used.TryGetValue(x,out t) && now>=t && (now-t).TotalMinutes<10);
            });
            // Po dłuższej ciszy sama kolejka stada nie może zablokować mowy na stałe.
            if (all.Count==0) return null;
            string oldest = all.OrderBy(x => recentLines.Contains(x))
                .ThenBy(x => m.Used.ContainsKey(x) ? m.Used[x] : DateTime.MinValue).First();
            return oldest;
        }

        void Spoken(Mind m, string line, bool question, bool thought)
        {
            m.Used[line] = DateTime.Now;
            if (m.Used.Count > 600)
                foreach (var k in m.Used.OrderBy(x=>x.Value).Take(200).Select(x=>x.Key).ToList()) m.Used.Remove(k);
            recentAt = DateTime.Now;
            recentLines.Enqueue(line);
            if (recentLines.Count>3) recentLines.Dequeue();
            if (!thought) lastWasQuestion=question;
        }

        void LocalRemark(IPet p, Mind m, string id, int now)
        {
            if (Stage(m)>=3 && m.Timers.Due("localRemark",now,240000))
                QueueSay(p,m,id,.45,null,null,true);
        }
    }
}
