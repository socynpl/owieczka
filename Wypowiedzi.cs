// Historia wypowiedzi: co zwierzaki mowily (dymki i mysli) i co im odpowiedziano, z ostatnich 24 godzin.
// Prywatny plik owieczka-wypowiedzi.txt obok pamieci (nigdy do repozytorium); w oknie duszy zakladka "Wypowiedzi".

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Owieczka
{
    class Wypowiedz { public DateTime When; public string Id, Name, Kind, Text; }      // Kind: mowi, mysli, pyta, ty

    partial class Life
    {
        const int WypowiedziGodzin = 24;
        readonly List<Wypowiedz> wypowiedzi = new List<Wypowiedz>();
        bool wypowiedziWczytane;

        string WypowiedziPath { get { return SoulPath("owieczka-wypowiedzi"); } }

        void WypowiedziLoad()
        {
            if (wypowiedziWczytane) return;
            wypowiedziWczytane = true;
            var path = WypowiedziPath;
            if (path == null || !File.Exists(path)) return;
            var od = DateTime.Now.AddHours(-WypowiedziGodzin);
            int all = 0;
            try
            {
                foreach (var line in File.ReadAllLines(path, Encoding.UTF8))
                {
                    var f = line.Split('\t');
                    if (f.Length < 5) continue;
                    all++;
                    var w = new Wypowiedz { When = PD(f[0]), Id = f[1], Name = f[2], Kind = f[3], Text = f[4] };
                    if (w.When >= od) wypowiedzi.Add(w);
                }
                if (all > wypowiedzi.Count) WypowiedziRewrite();        // starsze niz doba: usuwane z pliku
            }
            catch (Exception e) { Social.Log("wypowiedzi: nie wczytano (" + e.Message + ")"); }
        }

        void WypowiedziRewrite()
        {
            var path = WypowiedziPath;
            if (path == null || ProfileBlocked) return;
            try { File.WriteAllLines(path, wypowiedzi.Select(Line).ToArray(), new UTF8Encoding(false)); }
            catch (Exception e) { Social.Log("wypowiedzi: nie zapisano (" + e.Message + ")"); }
        }

        static string Line(Wypowiedz w) { return Dt(w.When) + "\t" + Cl(w.Id) + "\t" + Cl(w.Name) + "\t" + w.Kind + "\t" + Cl(w.Text); }

        // zapis jednej wypowiedzi (z dymka) - dopisywany na koniec pliku
        public void Wypowiedzial(IPet p, string kind, string text)
        {
            if (p == null || string.IsNullOrEmpty(text)) return;
            WypowiedziLoad();
            var t = Of(p);
            var w = new Wypowiedz { When = DateTime.Now, Id = t.Id ?? "", Name = t.Name ?? "", Kind = kind, Text = text.Replace("\r\n", " ").Replace('\n', ' ') };
            wypowiedzi.Add(w);
            var od = DateTime.Now.AddHours(-WypowiedziGodzin);
            if (wypowiedzi.Count > 0 && wypowiedzi[0].When < od && wypowiedzi.Count % 50 == 0)
            {
                wypowiedzi.RemoveAll(x => x.When < od);
                WypowiedziRewrite();
                return;
            }
            var path = WypowiedziPath;
            if (path == null || ProfileBlocked) return;
            try { File.AppendAllText(path, Line(w) + "\r\n", new UTF8Encoding(false)); }
            catch (Exception) { }
        }

        // zakladka w oknie duszy
        void WypowiedziText(IPet p, Action<string> L)
        {
            WypowiedziLoad();
            var t = Of(p);
            var od = DateTime.Now.AddHours(-WypowiedziGodzin);
            var moje = wypowiedzi.Where(w => w.When >= od && (w.Id != "" && w.Id == t.Id || w.Id == "" && w.Name == t.Name)).OrderByDescending(w => w.When).ToList();
            L("Co " + t.Name + " " + (t.Gender == 2 ? "mówiła" : "mówił") + " w ciągu ostatniej doby (najnowsze na górze):");
            L("");
            if (moje.Count == 0) { L("  (jeszcze nic nie " + (t.Gender == 2 ? "powiedziała" : "powiedział") + ")"); return; }
            DateTime? dzien = null;
            foreach (var w in moje)
            {
                if (dzien != w.When.Date) { if (dzien != null) L(""); dzien = w.When.Date; L(w.When.Date == DateTime.Today ? "Dziś" : "Wczoraj"); }
                string co = w.Kind == "mysli" ? "(myśli) " : w.Kind == "pyta" ? "(pyta) " : w.Kind == "ty" ? "Ty: " : "";
                L("  " + w.When.ToString("HH:mm") + "  " + co + w.Text);
            }
        }
    }
}
