// Kreator animacji Owieczki: model (szkielet, projekt, interpolacja, renderowanie, eksport).
// C# 5, .NET Framework 4.x. Bez zaleznosci poza System.Drawing i System.Web.Extensions (JSON).
using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

namespace Kreator
{
    static class J
    {
        public static readonly CultureInfo C = CultureInfo.InvariantCulture;
        public static JavaScriptSerializer Ser() { var s = new JavaScriptSerializer(); s.MaxJsonLength = int.MaxValue; return s; }
        public static Dictionary<string, object> Obj(object o) { return o as Dictionary<string, object>; }
        public static IList Arr(object o) { return o as IList; }
        public static double Num(object o, double d) { if (o == null) return d; try { return Convert.ToDouble(o, C); } catch { return d; } }
        public static string Str(object o, string d) { return o == null ? d : Convert.ToString(o, C); }
        public static bool Bool(object o, bool d) { if (o is bool) return (bool)o; return d; }
        public static object Get(Dictionary<string, object> d, string k) { object v; return d != null && d.TryGetValue(k, out v) ? v : null; }
        public static string F(double v) { return Math.Round(v, 3).ToString(C); }

        // czytelny zapis JSON (JavaScriptSerializer pisze w jednej linii)
        public static string Ladnie(string json)
        {
            var sb = new StringBuilder(); int ind = 0; bool q = false;
            for (int i = 0; i < json.Length; i++)
            {
                char c = json[i];
                if (q) { sb.Append(c); if (c == '\\') { sb.Append(json[++i]); } else if (c == '"') q = false; continue; }
                switch (c)
                {
                    case '"': q = true; sb.Append(c); break;
                    case '{': case '[':
                        // krotkie tablice liczb w jednej linii
                        if (c == '[') { int e = json.IndexOf(']', i); if (e > 0 && e - i < 40 && json.IndexOfAny(new[] { '{', '[', '"' }, i + 1, e - i - 1) < 0) { sb.Append(json, i, e - i + 1); i = e; break; } }
                        sb.Append(c); ind++; sb.Append('\n').Append(' ', ind); break;
                    case '}': case ']': ind--; sb.Append('\n').Append(' ', ind).Append(c); break;
                    case ',': sb.Append(c).Append('\n').Append(' ', ind); break;
                    case ':': sb.Append(": "); break;
                    default: sb.Append(c); break;
                }
            }
            return sb.ToString();
        }
    }

    // ---------------- szkielet ----------------
    class Wariant { public string Nazwa, Plik; public int X, Y; public Bitmap Obraz; }

    class Czesc
    {
        public string Nazwa, Opis, Rodzic; public int Z; public float PivotX, PivotY; public bool Ukryta;
        public List<Wariant> Warianty = new List<Wariant>();
        public Wariant Daj(string n) { foreach (var w in Warianty) if (w.Nazwa == n) return w; return Warianty.Count > 0 ? Warianty[0] : null; }
    }

    class Szkielet
    {
        public string Id, Postac, Widok, Katalog; public int W = 384, H = 416, Podloze = 400;
        public double SkalaMala = 87.0 / 340, SrodekX = 192;
        public List<Czesc> Czesci = new List<Czesc>();
        public Czesc Daj(string n) { foreach (var c in Czesci) if (c.Nazwa == n) return c; return null; }

        public static Szkielet Wczytaj(string plik)
        {
            var d = J.Obj(J.Ser().DeserializeObject(File.ReadAllText(plik, Encoding.UTF8)));
            var s = new Szkielet(); s.Katalog = Path.GetDirectoryName(plik);
            s.Id = J.Str(J.Get(d, "id"), Path.GetFileNameWithoutExtension(plik));
            s.Postac = J.Str(J.Get(d, "postac"), ""); s.Widok = J.Str(J.Get(d, "widok"), "");
            var k = J.Arr(J.Get(d, "komorka")); if (k != null) { s.W = (int)J.Num(k[0], 384); s.H = (int)J.Num(k[1], 416); }
            s.Podloze = (int)J.Num(J.Get(d, "podloze"), 400);
            s.SkalaMala = J.Num(J.Get(d, "skala_mala"), 87.0 / 340); s.SrodekX = J.Num(J.Get(d, "srodek_x"), s.W / 2.0);
            foreach (var o in J.Arr(J.Get(d, "czesci"))) s.Czesci.Add(CzescZJson(J.Obj(o), s.Katalog));
            s.WczytajDodatki(Path.Combine(Path.GetDirectoryName(s.Katalog), "rigi-dodatki", s.Id + ".json"));
            return s;
        }

        static Czesc CzescZJson(Dictionary<string, object> c, string katalog)
        {
            var cz = new Czesc();
            cz.Nazwa = J.Str(J.Get(c, "nazwa"), "?"); cz.Opis = J.Str(J.Get(c, "opis"), ""); cz.Rodzic = J.Str(J.Get(c, "rodzic"), null);
            cz.Z = (int)J.Num(J.Get(c, "z"), 50); cz.Ukryta = J.Bool(J.Get(c, "ukryta"), false);
            var p = J.Arr(J.Get(c, "pivot")); if (p == null || p.Count < 2) throw new Exception("Czesc \"" + cz.Nazwa + "\": brak pola pivot [x, y].");
            cz.PivotX = (float)J.Num(p[0], 0); cz.PivotY = (float)J.Num(p[1], 0);
            var ws = J.Arr(J.Get(c, "warianty")); if (ws == null || ws.Count == 0) throw new Exception("Czesc \"" + cz.Nazwa + "\": brak wariantow.");
            foreach (var wo in ws) cz.Warianty.Add(WariantZJson(J.Obj(wo), katalog, cz.Nazwa));
            return cz;
        }

        static Wariant WariantZJson(Dictionary<string, object> w, string katalog, string czesc)
        {
            var wa = new Wariant();
            wa.Nazwa = J.Str(J.Get(w, "nazwa"), "zwykly"); wa.Plik = J.Str(J.Get(w, "plik"), "");
            wa.X = (int)J.Num(J.Get(w, "x"), 0); wa.Y = (int)J.Num(J.Get(w, "y"), 0);
            string pl = Path.Combine(katalog, wa.Plik.Replace('/', Path.DirectorySeparatorChar));
            if (!File.Exists(pl)) throw new Exception("Czesc \"" + czesc + "\", wariant \"" + wa.Nazwa + "\": nie ma pliku " + pl);
            wa.Obraz = Grafika.Wczytaj(pl);
            return wa;
        }

        // Dodatki spoza generatora: czesci/kreator/rigi-dodatki/<id>.json (+ PNG w rigi-dodatki/<id>/, sciezki wzgledem rigi-dodatki).
        // Nowe czesci sa dolaczane; "warianty" dopisuja warianty do istniejacych czesci. Powtorzona nazwa czesci albo
        // wariantu jest BLEDEM (nic nie jest po cichu zastepowane), tak samo nieznany rodzic albo brak pliku PNG.
        void WczytajDodatki(string plik)
        {
            if (!File.Exists(plik)) return;
            string kat = Path.GetDirectoryName(plik), zrodlo = "rigi-dodatki\\" + Path.GetFileName(plik) + ": ";
            try
            {
                var d = J.Obj(J.Ser().DeserializeObject(File.ReadAllText(plik, Encoding.UTF8)));
                string rig = J.Str(J.Get(d, "rig"), Id);
                if (rig != Id) throw new Exception("pole \"rig\" = \"" + rig + "\", a szkielet to \"" + Id + "\".");
                var nowe = J.Arr(J.Get(d, "czesci"));
                if (nowe != null) foreach (var o in nowe)
                    {
                        var cz = CzescZJson(J.Obj(o), kat);
                        if (Daj(cz.Nazwa) != null) throw new Exception("czesc \"" + cz.Nazwa + "\" juz jest w szkielecie. Nadaj inna nazwe albo dodaj ja jako wariant (pole \"warianty\").");
                        Czesci.Add(cz);
                    }
                var wd = J.Obj(J.Get(d, "warianty"));
                if (wd != null) foreach (var q in wd)
                    {
                        var cz = Daj(q.Key); if (cz == null) throw new Exception("\"warianty\": nie ma czesci \"" + q.Key + "\".");
                        foreach (var wo in J.Arr(q.Value))
                        {
                            var wa = WariantZJson(J.Obj(wo), kat, cz.Nazwa);
                            if (cz.Warianty.Any(x => x.Nazwa == wa.Nazwa)) throw new Exception("czesc \"" + cz.Nazwa + "\" ma juz wariant \"" + wa.Nazwa + "\".");
                            cz.Warianty.Add(wa);
                        }
                    }
                foreach (var c in Czesci)
                    if (!string.IsNullOrEmpty(c.Rodzic) && Daj(c.Rodzic) == null) throw new Exception("czesc \"" + c.Nazwa + "\": nieznany rodzic \"" + c.Rodzic + "\".");
            }
            catch (Exception e) { throw new Exception(zrodlo + e.Message, e); }
        }
    }

    static class Grafika
    {
        public static Bitmap Wczytaj(string plik)
        {
            // kopia w pamieci, zeby nie blokowac pliku
            using (var fs = new FileStream(plik, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            using (var b = new Bitmap(fs))
            {
                var r = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(r)) g.DrawImage(b, 0, 0, b.Width, b.Height);
                return r;
            }
        }
        public static Bitmap WczytajStrumien(Stream st)
        {
            using (var b = new Bitmap(st))
            {
                var r = new Bitmap(b.Width, b.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(r)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(b, 0, 0, b.Width, b.Height); }
                return r;
            }
        }
        // srednia z blokow NxN (na wartosciach z alfa przemnozona), wynik w zwyklym ARGB
        public static Bitmap Zmniejsz(Bitmap src, int N)
        {
            int w = src.Width / N, h = src.Height / N;
            var dst = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            var a = src.LockBits(new Rectangle(0, 0, src.Width, src.Height), ImageLockMode.ReadOnly, PixelFormat.Format32bppPArgb);
            var b = dst.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
            var sp = new byte[a.Stride * src.Height]; System.Runtime.InteropServices.Marshal.Copy(a.Scan0, sp, 0, sp.Length);
            var dp = new byte[b.Stride * h]; int nn = N * N;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int sb = 0, sg = 0, sr = 0, sa = 0;
                    for (int yy = 0; yy < N; yy++)
                    {
                        int o = (y * N + yy) * a.Stride + x * N * 4;
                        for (int xx = 0; xx < N; xx++, o += 4) { sb += sp[o]; sg += sp[o + 1]; sr += sp[o + 2]; sa += sp[o + 3]; }
                    }
                    int q = y * b.Stride + x * 4; int al = (sa + nn / 2) / nn;
                    if (al > 0)
                    {
                        dp[q] = (byte)Math.Min(255, (sb * 255 + sa / 2) / sa); dp[q + 1] = (byte)Math.Min(255, (sg * 255 + sa / 2) / sa);
                        dp[q + 2] = (byte)Math.Min(255, (sr * 255 + sa / 2) / sa); dp[q + 3] = (byte)al;
                    }
                }
            System.Runtime.InteropServices.Marshal.Copy(dp, 0, b.Scan0, dp.Length);
            src.UnlockBits(a); dst.UnlockBits(b);
            return dst;
        }

        public static void Jakosc(Graphics g)
        {
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.SmoothingMode = SmoothingMode.HighQuality; g.CompositingQuality = CompositingQuality.HighQuality;
        }
    }

    // ---------------- projekt ----------------
    class Stan
    {
        public double Dx, Dy, Kat, Sx = 1, Sy = 1; public bool Odbicie, Widoczna = true; public string Wariant; public int Zplus;
        public Stan Kopia() { return (Stan)MemberwiseClone(); }
        public Dictionary<string, object> DoJson()
        {
            var d = new Dictionary<string, object>();
            d["dx"] = Math.Round(Dx, 2); d["dy"] = Math.Round(Dy, 2); d["kat"] = Math.Round(Kat, 2);
            if (Sx != 1) d["sx"] = Math.Round(Sx, 3); if (Sy != 1) d["sy"] = Math.Round(Sy, 3);
            if (Odbicie) d["odbicie"] = true; d["widoczna"] = Widoczna;
            if (Wariant != null) d["wariant"] = Wariant; if (Zplus != 0) d["z"] = Zplus;
            return d;
        }
        public static Stan ZJson(Dictionary<string, object> d)
        {
            var s = new Stan();
            s.Dx = J.Num(J.Get(d, "dx"), 0); s.Dy = J.Num(J.Get(d, "dy"), 0); s.Kat = J.Num(J.Get(d, "kat"), 0);
            s.Sx = J.Num(J.Get(d, "sx"), 1); s.Sy = J.Num(J.Get(d, "sy"), 1); s.Odbicie = J.Bool(J.Get(d, "odbicie"), false);
            s.Widoczna = J.Bool(J.Get(d, "widoczna"), true); s.Wariant = J.Str(J.Get(d, "wariant"), null); s.Zplus = (int)J.Num(J.Get(d, "z"), 0);
            return s;
        }
    }

    // sposob przejscia od klatki kluczowej do nastepnej
    enum Wygladzanie { Liniowo, Lagodnie, Rozpedzanie, Hamowanie, Skok }

    class Klatka
    {
        public bool Kluczowa; public Wygladzanie Przejscie = Wygladzanie.Lagodnie;
        public int Trzymaj = 1;      // ile interwalow trwa klatka (w XML: ten sam numer klatki powtorzony)
        public Dictionary<string, Stan> Stany = new Dictionary<string, Stan>();
        public Klatka Kopia()
        {
            var k = new Klatka(); k.Kluczowa = Kluczowa; k.Przejscie = Przejscie; k.Trzymaj = Trzymaj;
            foreach (var p in Stany) k.Stany[p.Key] = p.Value.Kopia();
            return k;
        }
    }

    class Projekt
    {
        public string Nazwa = "nowa", SzkieletId = "rudka-przod", Next = "idle", Plik;
        public int Interwal = 120, Powtorz = 1; public bool Petla = true;
        public List<string> Kolejnosc = new List<string>();                 // kolejnosc rysowania (od tylu)
        public Dictionary<string, double> Opoznienia = new Dictionary<string, double>();   // podazanie w klatkach (ogon, uszy)
        public Dictionary<string, PointF> Pivoty = new Dictionary<string, PointF>();       // poprawione punkty obrotu
        public List<Klatka> Klatki = new List<Klatka>();
        public Szkielet Sz;

        public string Referencja; public int RefPrzesuniecie;     // animacja z pets/<postac>.xml do porownania w edytorze
        public int Czas() { return Klatki.Sum(k => Math.Max(1, k.Trzymaj)) * Interwal; }
        // klatka projektu wyswietlana w chwili t (ms) z uwzglednieniem "trzymaj"
        public int KlatkaW(int t)
        {
            int c = Math.Max(1, Czas()); t = ((t % c) + c) % c; int acc = 0;
            for (int i = 0; i < Klatki.Count; i++) { acc += Math.Max(1, Klatki[i].Trzymaj) * Interwal; if (t < acc) return i; }
            return Klatki.Count - 1;
        }
        public int Poczatek(int i) { int acc = 0; for (int j = 0; j < i && j < Klatki.Count; j++) acc += Math.Max(1, Klatki[j].Trzymaj) * Interwal; return acc; }

        public static Projekt Nowy(Szkielet sz, string nazwa)
        {
            var p = new Projekt(); p.Sz = sz; p.SzkieletId = sz.Id; p.Nazwa = nazwa;
            p.UzupelnijKolejnosc();
            var k = new Klatka(); k.Kluczowa = true; p.Klatki.Add(k); p.UzupelnijStany(k);
            return p;
        }

        public void UzupelnijKolejnosc()
        {
            Kolejnosc.RemoveAll(n => Sz.Daj(n) == null);
            // brakujaca czesc (np. nowy dodatek) wchodzi przed pierwsza czesc o wiekszym z, a nie zawsze na wierzch
            foreach (var c in Sz.Czesci.OrderBy(c => c.Z))
                if (!Kolejnosc.Contains(c.Nazwa))
                {
                    int i = Kolejnosc.FindIndex(n => Sz.Daj(n).Z > c.Z);
                    if (i < 0) Kolejnosc.Add(c.Nazwa); else Kolejnosc.Insert(i, c.Nazwa);
                }
        }

        public void UzupelnijStany(Klatka k)
        {
            if (!k.Kluczowa) return;
            foreach (var c in Sz.Czesci)
                if (!k.Stany.ContainsKey(c.Nazwa)) { var s = new Stan(); s.Widoczna = !c.Ukryta; s.Wariant = c.Warianty.Count > 0 ? c.Warianty[0].Nazwa : null; k.Stany[c.Nazwa] = s; }
        }

        public PointF Pivot(Czesc c) { PointF p; return Pivoty.TryGetValue(c.Nazwa, out p) ? p : new PointF(c.PivotX, c.PivotY); }

        public List<int> Klucze() { var l = new List<int>(); for (int i = 0; i < Klatki.Count; i++) if (Klatki[i].Kluczowa) l.Add(i); return l; }

        static double Krzywa(Wygladzanie w, double t)
        {
            switch (w)
            {
                case Wygladzanie.Liniowo: return t;
                case Wygladzanie.Rozpedzanie: return t * t;
                case Wygladzanie.Hamowanie: return 1 - (1 - t) * (1 - t);
                case Wygladzanie.Skok: return t < 1 ? 0 : 1;
                default: return t * t * (3 - 2 * t);
            }
        }

        // Stan czesci w czasie ciaglym t (w klatkach). Klatki pomiedzy kluczami sa liczone; po ostatnim kluczu
        // przy petli ruch wraca do pierwszego klucza.
        public Stan StanW(string czesc, double t)
        {
            var K = Klucze(); int n = Klatki.Count;
            if (K.Count == 0) return new Stan();
            if (Petla && n > 0) { t = t % n; if (t < 0) t += n; }
            else t = Math.Max(0, Math.Min(n - 1, t));
            int a = -1, b = -1; double ta = 0, tb = 0;
            for (int i = K.Count - 1; i >= 0; i--) if (K[i] <= t + 1e-9) { a = K[i]; break; }
            for (int i = 0; i < K.Count; i++) if (K[i] > t + 1e-9) { b = K[i]; break; }
            if (a < 0) { if (Petla) { a = K[K.Count - 1]; ta = a - n; } else return Wez(K[0], czesc); } else ta = a;
            if (b < 0) { if (Petla) { b = K[0]; tb = b + n; } else return Wez(a, czesc); } else tb = b;
            if (Math.Abs(t - ta) < 1e-9 || tb - ta < 1e-9) return Wez(a, czesc);
            double u = Krzywa(Klatki[a].Przejscie, (t - ta) / (tb - ta));
            Stan A = Wez(a, czesc), B = Wez(b, czesc), S = A.Kopia();
            S.Dx = A.Dx + (B.Dx - A.Dx) * u; S.Dy = A.Dy + (B.Dy - A.Dy) * u;
            double dk = ((B.Kat - A.Kat) % 360 + 360) % 360; if (dk > 180) dk -= 360;   // najkrotsza droga
            S.Kat = A.Kat + dk * u;
            S.Sx = A.Sx + (B.Sx - A.Sx) * u; S.Sy = A.Sy + (B.Sy - A.Sy) * u;
            return S;   // wariant, odbicie, widocznosc i warstwa: skokowo z poprzedniego klucza
        }

        Stan Wez(int i, string czesc)
        {
            Stan s; if (Klatki[i].Stany.TryGetValue(czesc, out s)) return s;
            var c = Sz.Daj(czesc); s = new Stan(); if (c != null) { s.Widoczna = !c.Ukryta; s.Wariant = c.Warianty.Count > 0 ? c.Warianty[0].Nazwa : null; }
            return s;
        }

        // Pelny stan klatki (z uwzglednieniem opoznien)
        public Dictionary<string, Stan> Stany(int i)
        {
            var d = new Dictionary<string, Stan>();
            foreach (var c in Sz.Czesci)
            {
                double op; Opoznienia.TryGetValue(c.Nazwa, out op);
                var s = StanW(c.Nazwa, i - op);
                if (op != 0) { var bez = StanW(c.Nazwa, i); s.Wariant = bez.Wariant; s.Widoczna = bez.Widoczna; s.Odbicie = bez.Odbicie; s.Zplus = bez.Zplus; }
                d[c.Nazwa] = s;
            }
            return d;
        }

        // ---------- renderowanie ----------
        public Matrix Swiat(string nazwa, Dictionary<string, Stan> st, int glebokosc)
        {
            var c = Sz.Daj(nazwa); var m = new Matrix();
            if (c == null || glebokosc > 20) return m;
            Stan s = st[nazwa]; var pv = Pivot(c);
            m.Translate(-pv.X, -pv.Y, MatrixOrder.Append);
            m.Scale((float)(s.Sx * (s.Odbicie ? -1 : 1)), (float)s.Sy, MatrixOrder.Append);
            m.Rotate((float)s.Kat, MatrixOrder.Append);
            m.Translate(pv.X + (float)s.Dx, pv.Y + (float)s.Dy, MatrixOrder.Append);
            if (!string.IsNullOrEmpty(c.Rodzic) && Sz.Daj(c.Rodzic) != null)
            {
                using (var r = Swiat(c.Rodzic, st, glebokosc + 1)) m.Multiply(r, MatrixOrder.Append);
            }
            return m;
        }

        public List<string> PorzadekRysowania(Dictionary<string, Stan> st)
        {
            var l = Kolejnosc.Where(n => Sz.Daj(n) != null).ToList();
            return l.Select((n, i) => new { n, k = i + st[n].Zplus * 1.5 }).OrderBy(x => x.k).Select(x => x.n).ToList();
        }

        public void Rysuj(Graphics g, int i, Matrix widok, float alfa)
        {
            var st = Stany(i);
            ImageAttributes ia = null;
            if (alfa < 1) { ia = new ImageAttributes(); var cm = new ColorMatrix(); cm.Matrix33 = alfa; ia.SetColorMatrix(cm); }
            foreach (var n in PorzadekRysowania(st))
            {
                var s = st[n]; if (!s.Widoczna) continue;
                var w = Sz.Daj(n).Daj(s.Wariant); if (w == null || w.Obraz == null) continue;
                using (var m = Swiat(n, st, 0))
                {
                    if (widok != null) m.Multiply(widok, MatrixOrder.Append);
                    g.Transform = m;
                    if (ia == null) g.DrawImage(w.Obraz, w.X, w.Y, w.Obraz.Width, w.Obraz.Height);
                    else g.DrawImage(w.Obraz, new Rectangle(w.X, w.Y, w.Obraz.Width, w.Obraz.Height), 0, 0, w.Obraz.Width, w.Obraz.Height, GraphicsUnit.Pixel, ia);
                }
            }
            g.ResetTransform();
            if (ia != null) ia.Dispose();
        }

        // klatka w pelnej komorce roboczej (384x416)
        public Bitmap Komorka(int i)
        {
            var b = new Bitmap(Sz.W, Sz.H, PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b)) { Grafika.Jakosc(g); Rysuj(g, i, null, 1); }
            return b;
        }

        // klatka w polu docelowym (88x101 albo 192x208): ta sama skala i ta sama linia podloza co w animacje2.to_cell.
        // Rysuje N razy wieksza i usrednia bloki NxN (jak przy zmniejszaniu pikselowej grafiki) - ostrzej niz dwuszescienny
        // filtr GDI; szkielet z oryginalnej klatki (skala 1/4) daje w pozie zerowej dokladnie oryginal.
        public const int Nadprobkowanie = 4;
        public Bitmap Pole(int i, int w, int h)
        {
            int N = Nadprobkowanie;
            double s = Sz.SkalaMala * h / 101.0;
            double ox = Math.Round(w / 2.0 - Sz.SrodekX * s), oy = Math.Round(h - Sz.Podloze * s);
            using (var big = new Bitmap(w * N, h * N, PixelFormat.Format32bppPArgb))
            {
                using (var g = Graphics.FromImage(big))
                using (var m = new Matrix())
                {
                    Grafika.Jakosc(g);
                    m.Scale((float)(s * N), (float)(s * N), MatrixOrder.Append);
                    m.Translate((float)(ox * N), (float)(oy * N), MatrixOrder.Append);
                    Rysuj(g, i, m, 1);
                }
                return Grafika.Zmniejsz(big, N);
            }
        }

        // prostokat pola 88x101 we wspolrzednych komorki roboczej
        public RectangleF RamkaPola()
        {
            double s = Sz.SkalaMala; double ox = Math.Round(44 - Sz.SrodekX * s), oy = Math.Round(101 - Sz.Podloze * s);
            return new RectangleF((float)(-ox / s), (float)(-oy / s), (float)(88 / s), (float)(101 / s));
        }

        // ---------- zapis / odczyt ----------
        public void Zapisz(string plik)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(plik)));
            File.WriteAllText(plik, Tekst(), new UTF8Encoding(false));
            Plik = plik;
        }

        // caly projekt jako JSON (zapis do pliku, cofanie/ponawianie)
        public string Tekst()
        {
            var d = new Dictionary<string, object>();
            d["wersja"] = 1; d["nazwa"] = Nazwa; d["szkielet"] = SzkieletId; d["interwal"] = Interwal; d["next"] = Next;
            d["powtorz"] = Powtorz; d["petla"] = Petla; d["kolejnosc"] = Kolejnosc.ToArray();
            var op = new Dictionary<string, object>(); foreach (var p in Opoznienia) if (p.Value != 0) op[p.Key] = p.Value; d["opoznienia"] = op;
            var pv = new Dictionary<string, object>(); foreach (var p in Pivoty) pv[p.Key] = new object[] { Math.Round(p.Value.X, 1), Math.Round(p.Value.Y, 1) }; d["pivoty"] = pv;
            var kl = new List<object>();
            foreach (var k in Klatki)
            {
                var kd = new Dictionary<string, object>(); kd["klucz"] = k.Kluczowa; if (k.Trzymaj > 1) kd["trzymaj"] = k.Trzymaj;
                if (k.Kluczowa)
                {
                    kd["przejscie"] = k.Przejscie.ToString().ToLowerInvariant();
                    var sd = new Dictionary<string, object>(); foreach (var p in k.Stany) sd[p.Key] = p.Value.DoJson(); kd["stany"] = sd;
                }
                kl.Add(kd);
            }
            d["klatki"] = kl;
            if (!string.IsNullOrEmpty(Referencja)) { var r = new Dictionary<string, object>(); r["animacja"] = Referencja; r["przesuniecie"] = RefPrzesuniecie; d["referencja"] = r; }
            return J.Ladnie(J.Ser().Serialize(d));
        }

        public static Projekt Wczytaj(string plik, Func<string, Szkielet> szkielety)
        {
            var p = ZTekstu(File.ReadAllText(plik, Encoding.UTF8), szkielety); p.Plik = plik; return p;
        }

        public static Projekt ZTekstu(string tekst, Func<string, Szkielet> szkielety)
        {
            var d = J.Obj(J.Ser().DeserializeObject(tekst));
            var p = new Projekt();
            p.Nazwa = J.Str(J.Get(d, "nazwa"), "nowa"); p.SzkieletId = J.Str(J.Get(d, "szkielet"), "rudka-przod");
            p.Interwal = (int)J.Num(J.Get(d, "interwal"), 120); p.Next = J.Str(J.Get(d, "next"), "idle");
            p.Powtorz = (int)J.Num(J.Get(d, "powtorz"), 1); p.Petla = J.Bool(J.Get(d, "petla"), true);
            p.Sz = szkielety(p.SzkieletId);
            var ko = J.Arr(J.Get(d, "kolejnosc")); if (ko != null) foreach (var o in ko) p.Kolejnosc.Add(J.Str(o, ""));
            var op = J.Obj(J.Get(d, "opoznienia")); if (op != null) foreach (var q in op) p.Opoznienia[q.Key] = J.Num(q.Value, 0);
            var pv = J.Obj(J.Get(d, "pivoty")); if (pv != null) foreach (var q in pv) { var a = J.Arr(q.Value); p.Pivoty[q.Key] = new PointF((float)J.Num(a[0], 0), (float)J.Num(a[1], 0)); }
            foreach (var o in J.Arr(J.Get(d, "klatki")))
            {
                var kd = J.Obj(o); var k = new Klatka(); k.Kluczowa = J.Bool(J.Get(kd, "klucz"), false); k.Trzymaj = Math.Max(1, (int)J.Num(J.Get(kd, "trzymaj"), 1));
                Wygladzanie w; if (Enum.TryParse(J.Str(J.Get(kd, "przejscie"), "lagodnie"), true, out w)) k.Przejscie = w;
                var sd = J.Obj(J.Get(kd, "stany")); if (sd != null) foreach (var q in sd) k.Stany[q.Key] = Stan.ZJson(J.Obj(q.Value));
                p.Klatki.Add(k);
            }
            var rf = J.Obj(J.Get(d, "referencja")); if (rf != null) { p.Referencja = J.Str(J.Get(rf, "animacja"), null); p.RefPrzesuniecie = (int)J.Num(J.Get(rf, "przesuniecie"), 0); }
            if (p.Klatki.Count == 0) { var k = new Klatka(); k.Kluczowa = true; p.Klatki.Add(k); }
            if (!p.Klatki[0].Kluczowa && p.Klucze().Count == 0) p.Klatki[0].Kluczowa = true;
            p.UzupelnijKolejnosc(); foreach (var k in p.Klatki) p.UzupelnijStany(k);
            return p;
        }
    }

    // ---------------- animacje z pets/<postac>.xml (referencja w edytorze) ----------------
    class AnimacjePets
    {
        public Bitmap Arkusz; public Dictionary<string, List<int>> Klatki = new Dictionary<string, List<int>>();
        public Dictionary<string, int> Interwaly = new Dictionary<string, int>(); public List<string> Nazwy = new List<string>();
        static readonly Dictionary<string, AnimacjePets> pamiec = new Dictionary<string, AnimacjePets>();
        public static AnimacjePets Wczytaj(string plik)
        {
            AnimacjePets a; if (pamiec.TryGetValue(plik, out a)) return a;
            a = new AnimacjePets(); string s = File.ReadAllText(plik, Encoding.UTF8);
            var m = Regex.Match(s, @"<png>\s*(?:<!\[CDATA\[)?([A-Za-z0-9+/=\s]+?)(?:\]\]>)?\s*</png>");
            using (var ms = new MemoryStream(Convert.FromBase64String(Regex.Replace(m.Groups[1].Value, @"\s", "")))) a.Arkusz = Grafika.WczytajStrumien(ms);
            foreach (Match b in Regex.Matches(s, @"<animation id=""\d+"">(.*?)</animation>", RegexOptions.Singleline))
            {
                string n = Regex.Match(b.Groups[1].Value, "<name>([^<]+)</name>").Groups[1].Value.Trim();
                var sq = Regex.Match(b.Groups[1].Value, "<sequence[^>]*>(.*?)</sequence>", RegexOptions.Singleline);
                var fr = new List<int>(); foreach (Match f in Regex.Matches(sq.Groups[1].Value, @"<frame>(\d+)</frame>")) fr.Add(int.Parse(f.Groups[1].Value));
                if (fr.Count == 0 || a.Klatki.ContainsKey(n)) continue;
                double iv; var mi = Regex.Match(b.Groups[1].Value, "<interval>([^<]+)</interval>");
                if (!double.TryParse(mi.Groups[1].Value, NumberStyles.Float, J.C, out iv)) iv = 120;
                a.Klatki[n] = fr; a.Interwaly[n] = (int)Math.Max(20, iv); a.Nazwy.Add(n);
            }
            pamiec[plik] = a; return a;
        }
        public Bitmap Klatka(int nr)
        {
            var b = new Bitmap(Eksport.TW, Eksport.TH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) g.DrawImage(Arkusz, new Rectangle(0, 0, Eksport.TW, Eksport.TH), new Rectangle((nr % 8) * Eksport.TW, (nr / 8) * Eksport.TH, Eksport.TW, Eksport.TH), GraphicsUnit.Pixel);
            return b;
        }
        // numer klatki arkusza animacji 'n' w chwili t (ms)
        public int NrW(string n, int t)
        {
            var fr = Klatki[n]; int iv = Interwaly[n]; int c = fr.Count * iv; t = ((t % c) + c) % c; return fr[Math.Min(fr.Count - 1, t / iv)];
        }
    }

    // ---------------- eksport ----------------
    static class Eksport
    {
        public const int TW = 88, TH = 101, KOL = 8;

        public static Bitmap Pasek(Projekt p, int w, int h)
        {
            int n = p.Klatki.Count, rz = (n + KOL - 1) / KOL;
            var b = new Bitmap(w * KOL, h * Math.Max(1, rz), PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
                for (int i = 0; i < n; i++) using (var c = p.Pole(i, w, h)) g.DrawImageUnscaled(c, (i % KOL) * w, (i / KOL) * h);
            return b;
        }

        public static string Xml(Projekt p, int id, int pierwsza, int nextId, int spadekId, string nl)
        {
            var sb = new StringBuilder();
            sb.Append("    <animation id=\"" + id + "\">" + nl);
            sb.Append("      <name>" + p.Nazwa + "</name>" + nl);
            foreach (var t in new[] { "start", "end" })
            {
                sb.Append("      <" + t + ">" + nl + "        <x>0</x>" + nl + "        <y>0</y>" + nl + "        <offsety>0</offsety>" + nl);
                sb.Append("        <opacity>1</opacity>" + nl + "        <interval>" + p.Interwal + "</interval>" + nl + "      </" + t + ">" + nl);
            }
            sb.Append("      <sequence repeat=\"" + p.Powtorz + "\" repeatfrom=\"0\">" + nl);
            for (int i = 0; i < p.Klatki.Count; i++)
                for (int t = 0; t < Math.Max(1, p.Klatki[i].Trzymaj); t++) sb.Append("        <frame>" + (pierwsza + i) + "</frame>" + nl);
            sb.Append("        <action>none</action>" + nl);
            sb.Append("        <next probability=\"100\" only=\"none\">" + nextId + "</next>" + nl + "      </sequence>" + nl);
            sb.Append("      <gravity>" + nl + "        <next probability=\"100\" only=\"none\">" + spadekId + "</next>" + nl + "      </gravity>" + nl);
            sb.Append("    </animation>" + nl);
            return sb.ToString();
        }

        // Podglad do obejrzenia: pasek 88x101 powiekszony 3x na tle, z linia podloza
        public static Bitmap Podglad(Projekt p, int zoom)
        {
            int n = p.Klatki.Count; int kol = Math.Min(KOL, n), rz = (n + KOL - 1) / KOL;
            var b = new Bitmap(kol * (TW * zoom + 6) + 6, rz * (TH * zoom + 6) + 6, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.Clear(Color.FromArgb(52, 58, 70));
                g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                for (int i = 0; i < n; i++)
                {
                    int x = 6 + (i % KOL) * (TW * zoom + 6), y = 6 + (i / KOL) * (TH * zoom + 6);
                    using (var br = new SolidBrush(Color.FromArgb(120, 150, 180))) g.FillRectangle(br, x, y, TW * zoom, TH * zoom);
                    using (var c = p.Pole(i, TW, TH)) g.DrawImage(c, x, y, TW * zoom, TH * zoom);
                    using (var pen = new Pen(Color.FromArgb(90, 255, 255, 255))) g.DrawLine(pen, x, y + TH * zoom - 1, x + TW * zoom, y + TH * zoom - 1);
                    if (p.Klatki[i].Kluczowa) using (var br = new SolidBrush(Color.Gold)) g.FillPolygon(br, new[] { new Point(x + 8, y + 2), new Point(x + 14, y + 8), new Point(x + 8, y + 14), new Point(x + 2, y + 8) });
                }
            }
            return b;
        }

        // najnizszy nieprzezroczysty wiersz w kazdej klatce 88x101 (kontrola wspolnej linii podloza)
        public static List<int> Podloza(Projekt p)
        {
            var l = new List<int>();
            for (int i = 0; i < p.Klatki.Count; i++)
                using (var c = p.Pole(i, TW, TH))
                {
                    int dol = -1;
                    for (int y = TH - 1; y >= 0 && dol < 0; y--) for (int x = 0; x < TW; x++) if (c.GetPixel(x, y).A > 100) { dol = y; break; }
                    l.Add(dol);
                }
            return l;
        }

        // Kontrole jakosci przed wdrozeniem: uciete brzegi, identyczne klatki po sobie, drgania stop.
        public static List<string> Kontrole(Projekt p)
        {
            var uw = new List<string>(); var kl = new List<int[]>(); var stopy = new List<double>();
            for (int i = 0; i < p.Klatki.Count; i++)
                using (var c = p.Pole(i, TW, TH))
                {
                    var px = new int[TW * TH]; int brzeg = 0;
                    for (int y = 0; y < TH; y++) for (int x = 0; x < TW; x++)
                        {
                            var col = c.GetPixel(x, y); px[y * TW + x] = col.A == 0 ? 0 : col.ToArgb();
                            if (col.A > 100 && (x == 0 || x == TW - 1 || y == 0)) brzeg++;
                        }
                    if (brzeg > 0) uw.Add("klatka " + (i + 1) + ": postac dotyka brzegu pola 88x101 (" + brzeg + " px) - moze byc ucieta");
                    kl.Add(px);
                    int dol = -1; for (int y = TH - 1; y >= 0 && dol < 0; y--) for (int x = 0; x < TW; x++) if (px[y * TW + x] != 0 && (px[y * TW + x] >> 24 & 255) > 100) { dol = y; break; }
                    double sx = 0, n = 0;
                    if (dol >= 0) for (int y = Math.Max(0, dol - 6); y <= dol; y++) for (int x = 0; x < TW; x++) if ((px[y * TW + x] >> 24 & 255) > 100) { sx += x; n++; }
                    stopy.Add(n > 0 ? sx / n : 0);
                }
            for (int i = 0; i + 1 < kl.Count; i++)
                if (kl[i].SequenceEqual(kl[i + 1])) uw.Add("klatki " + (i + 1) + " i " + (i + 2) + " sa identyczne - zamiast tego ustaw \"trzymaj\" na jednej klatce");
            if (p.Petla && kl.Count > 2 && kl[0].SequenceEqual(kl[kl.Count - 1])) uw.Add("ostatnia klatka = pierwsza: w petli ta poza trwa podwojnie");
            if (stopy.Count > 1)
            {
                double r = stopy.Max() - stopy.Min();
                if (r >= 1) uw.Add(string.Format(J.C, "stopy przesuwaja sie miedzy klatkami o {0:0.0} px (w staniu w miejscu to drganie postaci)", r));
            }
            return uw;
        }

        // Zapis wszystkich plikow eksportu; zwraca opis
        public static string Wszystko(Projekt p, string katalog)
        {
            Directory.CreateDirectory(katalog);
            string baza = Path.Combine(katalog, p.Nazwa);
            using (var a = Pasek(p, TW, TH)) a.Save(baza + "-88x101.png", ImageFormat.Png);
            using (var a = Pasek(p, 192, 208)) a.Save(baza + "-192x208.png", ImageFormat.Png);
            using (var a = Podglad(p, 3)) a.Save(baza + "-podglad.png", ImageFormat.Png);
            string x = "<!-- Animacja \"" + p.Nazwa + "\" z Kreatora animacji (" + p.SzkieletId + ", " + p.Klatki.Count + " klatek).\r\n" +
                       "     ID, numery klatek (od 0) i odnosniki next/gravity trzeba dopasowac do pliku postaci:\r\n" +
                       "     pierwsza klatka = 8 x numer nowego rzedu arkusza; next 2 = idle, gravity 10 = fall (Rudka, Mruczek). -->\r\n" +
                       Xml(p, 999, 0, 2, 10, "\r\n");
            File.WriteAllText(baza + "-animacja.xml", x, new UTF8Encoding(false));
            var pod = Podloza(p);
            string info = "Zapisano: " + baza + "-88x101.png, -192x208.png, -podglad.png, -animacja.xml";
            if (pod.Distinct().Count() > 1) info += "\r\nUWAGA: rozne linie podloza w klatkach: " + string.Join(",", pod);
            else info += "\r\nLinia podloza we wszystkich klatkach: y=" + (pod.Count > 0 ? pod[0] : -1);
            info += "\r\nCzas: " + p.Czas() + " ms (" + p.Klatki.Count + " klatek, " + p.Klatki.Sum(k => Math.Max(1, k.Trzymaj)) + " krokow po " + p.Interwal + " ms)";
            var uw = Kontrole(p);
            info += uw.Count == 0 ? "\r\nKontrole: bez uwag" : "\r\nKontrole:\r\n  - " + string.Join("\r\n  - ", uw);
            return info;
        }

        // Dopisuje animacje do KOPII pliku postaci (nigdy do pets/*.xml). Zwraca opis.
        public static string DoKopii(Projekt p, string petsXml, string kopia)
        {
            if (!File.Exists(kopia)) { Directory.CreateDirectory(Path.GetDirectoryName(kopia)); File.Copy(petsXml, kopia); }
            string s = File.ReadAllText(kopia, Encoding.UTF8);
            string nl = s.Contains("\r\n") ? "\r\n" : "\n";
            var m = Regex.Match(s, @"(<png>\s*(?:<!\[CDATA\[)?)([A-Za-z0-9+/=\s]+?)((?:\]\]>)?\s*</png>)");
            if (!m.Success) throw new Exception("Nie znaleziono <png> w " + kopia);
            Bitmap arkusz; using (var ms = new MemoryStream(Convert.FromBase64String(Regex.Replace(m.Groups[2].Value, @"\s", "")))) arkusz = Grafika.WczytajStrumien(ms);
            var ids = new Dictionary<string, int>(); int maxId = 0;
            foreach (Match a in Regex.Matches(s, @"<animation id=""(\d+)"">\s*<name>([^<]+)</name>"))
            { int id = int.Parse(a.Groups[1].Value); ids[a.Groups[2].Value] = id; maxId = Math.Max(maxId, id); }
            int nextId = ids.ContainsKey(p.Next) ? ids[p.Next] : (ids.ContainsKey("idle") ? ids["idle"] : 1);
            int spadek = ids.ContainsKey("fall") ? ids["fall"] : nextId;
            if (ids.ContainsKey(p.Nazwa)) throw new Exception("Animacja \"" + p.Nazwa + "\" juz jest w " + Path.GetFileName(kopia) + ". Zmien nazwe.");
            int rz = (p.Klatki.Count + KOL - 1) / KOL; int rzad = arkusz.Height / TH;
            var nowy = new Bitmap(arkusz.Width, arkusz.Height + rz * TH, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(nowy))
            {
                g.CompositingMode = CompositingMode.SourceCopy; g.DrawImageUnscaled(arkusz, 0, 0);
                using (var pas = Pasek(p, TW, TH)) g.DrawImageUnscaled(pas, 0, arkusz.Height);
            }
            string b64; using (var ms = new MemoryStream()) { nowy.Save(ms, ImageFormat.Png); b64 = Convert.ToBase64String(ms.ToArray()); }
            s = s.Substring(0, m.Groups[2].Index) + b64 + s.Substring(m.Groups[2].Index + m.Groups[2].Length);
            s = Regex.Replace(s, @"<tilesy>\d+</tilesy>", "<tilesy>" + (nowy.Height / TH) + "</tilesy>");
            int k = s.LastIndexOf("</animation>") + "</animation>".Length; k = s.IndexOf('\n', k) + 1;
            s = s.Substring(0, k) + Xml(p, maxId + 1, rzad * KOL, nextId, spadek, nl) + s.Substring(k);
            File.WriteAllText(kopia, s, new UTF8Encoding(false));
            return "Dopisano \"" + p.Nazwa + "\" (id " + (maxId + 1) + ", klatki od " + (rzad * KOL) + ") do kopii: " + kopia;
        }
    }

}
