// Kreator animacji Owieczki: przenoszenie ruchow z modelowego zwierzatka (model-przod / model-profil) na postacie.
// Ruch = zwykly projekt Kreatora na szkielecie model-*. Mapowanie: czesci/kreator/mapowanie.json (opis w pliku i w README).
// C# 5, bez dodatkowych zaleznosci.
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Kreator
{
    static class Przenoszenie
    {
        public static Dictionary<string, object> Mapowanie(string plik)
        {
            if (!File.Exists(plik)) throw new Exception("Nie ma pliku mapowania " + plik);
            return J.Obj(J.Ser().DeserializeObject(File.ReadAllText(plik, Encoding.UTF8)));
        }

        // Szkielety postaci, na ktore da sie przeniesc ruch zrobiony na danym modelu
        public static List<string> Cele(Dictionary<string, object> map, string modelId)
        {
            var l = new List<string>(); var sz = J.Obj(J.Get(map, "szkielety"));
            if (sz != null) foreach (var q in sz) if (J.Str(J.Get(J.Obj(q.Value), "model"), "") == modelId) l.Add(q.Key);
            return l;
        }

        // czas/amplituda: null = mnozniki charakteru postaci z mapowania
        public static Projekt Przenies(Projekt ruch, string celId, Func<string, Szkielet> szkielety, Dictionary<string, object> map,
                                       double? czasK, double? ampK, StringBuilder raport)
        {
            var mm = J.Obj(J.Get(J.Obj(J.Get(map, "szkielety")), celId));
            if (mm == null) throw new Exception("Mapowanie nie zna szkieletu \"" + celId + "\".");
            string modelId = J.Str(J.Get(mm, "model"), "");
            if (modelId != ruch.SzkieletId) throw new Exception("Ruch jest na szkielecie \"" + ruch.SzkieletId + "\", a \"" + celId + "\" przyjmuje ruchy z \"" + modelId + "\".");
            var cel = szkielety(celId);
            double hM = J.Num(J.Get(J.Obj(J.Get(J.Obj(J.Get(map, "modele")), modelId)), "glowa_h"), 0);
            double hC = J.Num(J.Get(mm, "glowa_h"), 0);
            double skala = hM > 0 && hC > 0 ? hC / hM : 1;
            var ch = J.Obj(J.Get(J.Obj(J.Get(map, "postacie")), cel.Postac));
            double czas = czasK ?? J.Num(J.Get(ch, "czas"), 1), amp = ampK ?? J.Num(J.Get(ch, "amplituda"), 1);

            var p = new Projekt(); p.Sz = cel; p.SzkieletId = cel.Id; p.Nazwa = ruch.Nazwa; p.Next = ruch.Next;
            p.Powtorz = ruch.Powtorz; p.Petla = ruch.Petla;
            p.Interwal = Math.Max(20, (int)Math.Round(ruch.Interwal * czas / 10.0) * 10);
            var czesci = J.Obj(J.Get(mm, "czesci")) ?? new Dictionary<string, object>();
            foreach (var q in czesci)
            {
                if (cel.Daj(q.Key) == null) throw new Exception("Mapowanie " + celId + ": szkielet nie ma czesci \"" + q.Key + "\".");
                string z = J.Str(J.Get(J.Obj(q.Value), "z"), q.Key);
                if (ruch.Sz.Daj(z) == null) throw new Exception("Mapowanie " + celId + ": model nie ma kosci \"" + z + "\".");
                double op; if (ruch.Opoznienia.TryGetValue(z, out op) && op != 0) p.Opoznienia[q.Key] = op;
            }
            foreach (var k in ruch.Klatki)
            {
                var nk = new Klatka(); nk.Kluczowa = k.Kluczowa; nk.Przejscie = k.Przejscie;
                if (k.Kluczowa)
                    foreach (var q in czesci)
                        nk.Stany[q.Key] = StanCzesci(ruch, k, cel.Daj(q.Key), J.Obj(q.Value), skala, amp);
                p.Klatki.Add(nk);
            }
            p.UzupelnijKolejnosc(); foreach (var k in p.Klatki) p.UzupelnijStany(k);

            if (raport != null)
            {
                raport.AppendLine(celId + ": " + p.Klatki.Count + " klatek, interwal " + ruch.Interwal + " -> " + p.Interwal + " ms (czas x" + czas.ToString(J.C) +
                                  "), amplituda x" + amp.ToString(J.C) + ", przesuniecia x" + Math.Round(skala, 3).ToString(J.C) + " (glowa " + hC + "/" + hM + ")");
                var miny = new HashSet<string>();
                var uzyte = new HashSet<string>(czesci.Values.Select(v => J.Str(J.Get(J.Obj(v), "z"), "")));
                foreach (var q in czesci)
                {
                    var pl = J.Arr(J.Get(J.Obj(q.Value), "plus")); if (pl != null) foreach (var o in pl) uzyte.Add(J.Str(o, ""));
                    var rg = J.Arr(J.Get(J.Obj(q.Value), "warianty"));   // kosci, z ktorych bierze sie tylko wariant (oczy/pyszczek -> mina glowy)
                    if (rg != null) foreach (var o in rg) { var r = J.Arr(o); string w = r != null && r.Count > 0 ? J.Str(r[0], "") : ""; int i = w.IndexOf('='); if (i > 0) miny.Add(w.Substring(0, i)); }
                }
                var ruszane = new HashSet<string>();
                foreach (var k in ruch.Klatki) if (k.Kluczowa) foreach (var s in k.Stany) if (Ruszona(ruch, s.Key, s.Value)) ruszane.Add(s.Key);
                var pomin = ruszane.Where(n => !uzyte.Contains(n)).ToList();
                var tylkoMina = pomin.Where(n => miny.Contains(n)).ToList(); pomin = pomin.Where(n => !miny.Contains(n)).ToList();
                if (tylkoMina.Count > 0) raport.AppendLine("  tylko jako mina (wariant) innej czesci, bez ruchu: " + string.Join(", ", tylkoMina));
                if (pomin.Count > 0) raport.AppendLine("  pominiete kosci modelu (postac ich nie ma): " + string.Join(", ", pomin));
                if (ruch.Pivoty.Count > 0) raport.AppendLine("  UWAGA: ruch ma poprawione punkty obrotu (" + string.Join(", ", ruch.Pivoty.Keys) + "); nie sa przenoszone.");
            }
            return p;
        }

        // czy ruch zmienia kosc wzgledem pozy zerowej (do raportu)
        static bool Ruszona(Projekt ruch, string n, Stan s)
        {
            var c = ruch.Sz.Daj(n); if (c == null) return false;
            string w0 = c.Warianty.Count > 0 ? c.Warianty[0].Nazwa : null;
            return s.Dx != 0 || s.Dy != 0 || s.Kat != 0 || s.Sx != 1 || s.Sy != 1 || s.Odbicie || s.Widoczna == c.Ukryta || (s.Wariant != null && s.Wariant != w0);
        }

        static Stan Kanon(Projekt ruch, Klatka k, string kosc)
        {
            Stan s; if (k.Stany.TryGetValue(kosc, out s)) return s;
            var c = ruch.Sz.Daj(kosc); s = new Stan(); if (c != null) { s.Widoczna = !c.Ukryta; s.Wariant = c.Warianty.Count > 0 ? c.Warianty[0].Nazwa : null; }
            return s;
        }

        static Stan StanCzesci(Projekt ruch, Klatka k, Czesc cz, Dictionary<string, object> e, double skala, double amp)
        {
            string z = J.Str(J.Get(e, "z"), cz.Nazwa);
            var A = Kanon(ruch, k, z); var s = A.Kopia();
            // kosci-rodzice z modelu, ktorych postac nie ma w lancuchu (np. szalik nad glowa): zlozenie wokol wspolnego punktu
            var plus = J.Arr(J.Get(e, "plus"));
            if (plus != null) foreach (var o in plus)
                {
                    var P = Kanon(ruch, k, J.Str(o, "")); double r = P.Kat * Math.PI / 180;
                    double dx = s.Dx * Math.Cos(r) - s.Dy * Math.Sin(r), dy = s.Dx * Math.Sin(r) + s.Dy * Math.Cos(r);
                    s.Dx = dx + P.Dx; s.Dy = dy + P.Dy; s.Kat += P.Kat; s.Sx *= P.Sx; s.Sy *= P.Sy;
                }
            double a = amp * J.Num(J.Get(e, "amplituda"), 1);
            s.Dx *= skala * a; s.Dy *= skala * a; s.Kat *= a; s.Sx = 1 + (s.Sx - 1) * a; s.Sy = 1 + (s.Sy - 1) * a;
            // widocznosc: domyslna w ruchu -> domyslna u postaci
            var cm = ruch.Sz.Daj(z); bool domM = cm == null || !cm.Ukryta;
            s.Widoczna = A.Widoczna == domM ? !cz.Ukryta : A.Widoczna;
            s.Wariant = Wariant(ruch, k, cz, z, e);
            return s;
        }

        static string Wariant(Projekt ruch, Klatka k, Czesc cz, string z, Dictionary<string, object> e)
        {
            if (cz.Warianty.Count == 0) return null;
            var reg = J.Arr(J.Get(e, "warianty"));
            if (reg != null) foreach (var o in reg)
                {
                    var r = J.Arr(o); if (r == null || r.Count < 2) continue;
                    string war = J.Str(r[0], ""), kosc = z; int i = war.IndexOf('=');
                    if (i >= 0) { kosc = war.Substring(0, i); war = war.Substring(i + 1); }
                    if (Kanon(ruch, k, kosc).Wariant == war) { string na = J.Str(r[1], ""); if (cz.Warianty.Any(w => w.Nazwa == na)) return na; }
                }
            string wz = Kanon(ruch, k, z).Wariant;
            if (wz != null && cz.Warianty.Any(w => w.Nazwa == wz)) return wz;
            string d = J.Str(J.Get(e, "domyslny"), null);
            if (d != null && cz.Warianty.Any(w => w.Nazwa == d)) return d;
            return cz.Warianty[0].Nazwa;
        }

        // Wiersz polecen: --przenies ruch.json --na ID[,ID...|wszystkie] [--zapisz PLIK|KATALOG] [--eksport] [--wyjscie KATALOG]
        //                 [--czas K] [--amplituda K] [--mapowanie PLIK]
        public static int Cli(string[] a, Func<string, Szkielet> szkielety, string korzen)
        {
            Func<string, string> arg = n => { int i = Array.IndexOf(a, n); return i >= 0 && i + 1 < a.Length ? a[i + 1] : null; };
            string mapPlik = arg("--mapowanie") ?? Path.Combine(korzen, @"czesci\kreator\mapowanie.json");
            var map = Mapowanie(mapPlik);
            var ruch = Projekt.Wczytaj(arg("--przenies"), szkielety);
            string na = arg("--na") ?? "wszystkie";
            var cele = na == "wszystkie" ? Cele(map, ruch.SzkieletId) : na.Split(',').Select(x => x.Trim()).Where(x => x.Length > 0).ToList();
            if (cele.Count == 0) throw new Exception("Brak szkieletow docelowych dla " + ruch.SzkieletId + " w " + mapPlik);
            double? czas = null, amp = null;
            if (arg("--czas") != null) czas = double.Parse(arg("--czas"), J.C);
            if (arg("--amplituda") != null) amp = double.Parse(arg("--amplituda"), J.C);
            string zapisz = arg("--zapisz"); bool eks = Array.IndexOf(a, "--eksport") >= 0; string wyj = arg("--wyjscie");
            string projekty = Path.Combine(korzen, @"czesci\animacje-projekty");
            foreach (var c in cele)
            {
                var sb = new StringBuilder(); var p = Przenies(ruch, c, szkielety, map, czas, amp, sb);
                Console.Write(sb.ToString());
                string plik = null;
                if (zapisz != null)
                    plik = cele.Count == 1 && zapisz.EndsWith(".json", StringComparison.OrdinalIgnoreCase) ? zapisz : Path.Combine(zapisz, c + "-" + p.Nazwa + ".json");
                if (plik != null) { p.Zapisz(plik); Console.WriteLine("  projekt: " + plik); }
                if (eks)
                {
                    string kat = wyj != null ? (cele.Count == 1 ? wyj : Path.Combine(wyj, c + "-" + p.Nazwa)) : Path.Combine(projekty, "eksport", c + "-" + p.Nazwa);
                    Console.WriteLine("  " + Eksport.Wszystko(p, kat).Replace("\r\n", "\r\n  "));
                }
            }
            return 0;
        }
    }
}
