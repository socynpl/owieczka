// Rosliny w doniczkach: gatunki (ulubione zwierzakow), wlasciciel, woda i wiedniecie, plony, doniczki w kolorach i z ozdobami.
// Kazdy zwierzak ma najwyzej jedna wlasna doniczke. Po wylaczeniu programu doniczka trafia do jego ekwipunku,
// a po wlaczeniu zwierzak sam ja stawia (chyba ze schowales ja z menu zwierzaka).
// Grafiki z paczek N31-N32 (doniczka-*, <gatunek>-<n>-<etap>) zastepuja rysunki z kodu, gdy pojawia sie w atlasie.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    class Gatunek
    {
        public string Id, Nazwa, Dop, Ulubiony;     // Dop: dopelniacz ("kocimiętki"); Ulubiony: gatunek zwierzaka, ktory ja kocha
        public int[] Etapy;                         // minuty do etapu 1, 2 i 3 (dojrzala)
        public int PlonCo, PlonMax;                 // co ile minut nowy plon i ile najwyzej naraz (0 = brak plonow)

        public static readonly Gatunek[] Wszystkie =
        {
            new Gatunek { Id = "jablonka",   Nazwa = "jabłonka",   Dop = "jabłonki",   Ulubiony = null,      Etapy = new[] { 360, 1080, 2160 }, PlonCo = 120, PlonMax = 3 },
            new Gatunek { Id = "slonecznik", Nazwa = "słonecznik", Dop = "słonecznika", Ulubiony = null,     Etapy = new[] { 120, 360, 720 },   PlonCo = 360, PlonMax = 1 },
            new Gatunek { Id = "koniczyna",  Nazwa = "koniczyna",  Dop = "koniczyny",  Ulubiony = "bela",    Etapy = new[] { 60, 240, 600 },    PlonCo = 120, PlonMax = 1 },
            new Gatunek { Id = "kocimieta",  Nazwa = "kocimiętka", Dop = "kocimiętki", Ulubiony = "mruczek", Etapy = new[] { 120, 480, 1080 },  PlonCo = 60,  PlonMax = 1 },
            new Gatunek { Id = "borowki",    Nazwa = "borówki",    Dop = "borówek",    Ulubiony = "rudka",   Etapy = new[] { 180, 720, 1440 },  PlonCo = 120, PlonMax = 1 },
            new Gatunek { Id = "grzybek",    Nazwa = "grzybek",    Dop = "grzybka",    Ulubiony = "tuptus",  Etapy = new[] { 60, 240, 480 },    PlonCo = 0,   PlonMax = 0 },
            new Gatunek { Id = "paproc",     Nazwa = "paproć",     Dop = "paproci",    Ulubiony = null,      Etapy = new[] { 360, 1440, 2880 }, PlonCo = 0,   PlonMax = 0 },
        };
        public static Gatunek Po(string id) { return Wszystkie.FirstOrDefault(g => g.Id == id) ?? Wszystkie[0]; }
        public static Gatunek Ulubiona(string species) { return species == null ? null : Wszystkie.FirstOrDefault(g => g.Ulubiony == species); }
    }


    class Plant : Prop
    {
        int planted; double boost; double plonTimer; int wateredAt, drops, lastStage = -1;
        public int Fruit;                           // plon gotowy do zebrania (jablka, nasiona, kepka koniczyny, jagody...)
        public Gatunek Gat = Gatunek.Wszystkie[0];
        public new string Owner = "";               // Id zwierzaka (Traits.Id); "" = niczyja
        public int Kolor = 0, Ozdoba = -1;          // wyglad doniczki: kolor 0..8, ozdoba -1 (brak) albo 0..9
        public double Woda = 1;                     // 0..1; pelna starcza na dobe
        public bool KwiatWidziany;
        public bool Czterolistna;                   // w kepce koniczyny widac czterolistna (owca, ktora ja zje, znajdzie kryształ)
        int swayAt = Environment.TickCount - 3600000, kropleAt = Environment.TickCount - 3600000, iskryAt = Environment.TickCount - 3600000, nextSway, headDir;                  // kwiat paproci juz raz zakwitl (wielkie wydarzenie tylko za pierwszym razem)
        bool wiedla;
        public bool WiltNews;                       // wlasnie zwiedla: wiadomosc dla wlasciciela (RoslinyTick)

        public static readonly string[] Kolory = { "terakota", "kremowa", "mietowa", "rozowa", "blekitna", "zolta", "lawendowa", "turkusowa", "grafitowa" };
        public static readonly string[] KoloryNazwy = { "terakotowa", "kremowa", "miętowa", "różowa", "błękitna", "żółta", "lawendowa", "turkusowa", "grafitowa" };
        static readonly Color[] KolorRgb = { Color.FromArgb(196, 106, 72), Color.FromArgb(238, 226, 200), Color.FromArgb(150, 214, 180), Color.FromArgb(240, 170, 186), Color.FromArgb(150, 196, 236),
                                             Color.FromArgb(240, 200, 110), Color.FromArgb(186, 166, 224), Color.FromArgb(40, 178, 178), Color.FromArgb(92, 96, 108) };
        public static readonly string[] Ozdoby = { "lapki", "kropki", "paski", "serduszka", "gwiazdki", "kwiatki", "fala", "kratka", "kokardka", "naklejka-imie", "lapka" };
        public static readonly string[] OzdobyNazwy = { "w łapki", "w groszki", "w paski", "w serduszka", "w gwiazdki", "w kwiatki", "z falą", "w kratkę", "z kokardką", "z tabliczką", "z łapką" };

        public static int NowMin { get { return (int)(DateTime.Now - new DateTime(2026, 1, 1)).TotalMinutes; } }
        public Plant(int cx, int k) : base("roślina", cx, 44, 60, k) { planted = NowMin; }
        public override bool Unique { get { return false; } }
        public override bool Persist { get { return Owner == ""; } }                  // wlasne doniczki zapisuje ekwipunek
        public override int State { get { return planted - (int)boost; } set { planted = value; boost = 0; } }
        public int AgeMin { get { return NowMin - planted + (int)boost; } }
        public int Growth { get { int a = AgeMin; var e = Gat.Etapy; return a < e[0] ? 0 : a < e[1] ? 1 : a < e[2] ? 2 : 3; } }
        public bool Mature { get { return Growth == 3; } }
        public bool Zwiedla { get { return Woda <= 0; } }
        public static bool Noc { get { int h = DateTime.Now.Hour; return h >= 20 || h < 5; } }
        public bool Kwitnie { get { return Gat.Id == "paproc" && Mature && !Zwiedla && (Noc || TestNoc); } }
        public static bool TestNoc;
        static int Tick { get { return Environment.TickCount; } }
        bool Sway { get { return Tick - swayAt < 1600; } }
        bool Krople { get { return drops > 0 || Tick - kropleAt < 480; } }
        bool Iskry { get { return Tick - iskryAt < 600; } }
        protected override bool Animated { get { return Krople || Iskry || Kwitnie || Sway; } }
        protected override int Interval { get { return 100; } }
        public void Kolysz() { swayAt = Tick; }
        protected override bool Smooth { get { return true; } }
        public static readonly string[] GrowthNames = { "kiełek", "sadzonka", "młoda roślina", "dojrzała" };
        public string StageName { get { return Growth == 3 ? Gat.Nazwa : GrowthNames[Growth]; } }

        // ---- zapis: gatunek, wlasciciel, doniczka, woda, plon
        public string Extra
        {
            get
            {
                return "g=" + Gat.Id + ";o=" + Owner + ";k=" + Kolor + ";d=" + Ozdoba + ";w=" + Woda.ToString("0.###", System.Globalization.CultureInfo.InvariantCulture)
                     + ";p=" + Fruit + ";t=" + ((int)plonTimer) + ";f=" + (KwiatWidziany ? 1 : 0) + ";c=" + (Czterolistna ? 1 : 0);
            }
            set
            {
                foreach (var kv in (value ?? "").Split(';'))
                {
                    int i = kv.IndexOf('='); if (i <= 0) continue;
                    string key = kv.Substring(0, i), v = kv.Substring(i + 1); int n; double d;
                    if (key == "g") Gat = Gatunek.Po(v);
                    else if (key == "o") Owner = v;
                    else if (key == "k" && int.TryParse(v, out n)) Kolor = Math.Max(0, Math.Min(Kolory.Length - 1, n));
                    else if (key == "d" && int.TryParse(v, out n)) Ozdoba = Math.Max(-1, Math.Min(Ozdoby.Length - 1, n));
                    else if (key == "w" && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out d)) Woda = Math.Max(0, Math.Min(1, d));
                    else if (key == "p" && int.TryParse(v, out n)) Fruit = Math.Max(0, n);
                    else if (key == "t" && int.TryParse(v, out n)) plonTimer = n;
                    else if (key == "f") KwiatWidziany = v == "1";
                    else if (key == "c") Czterolistna = v == "1";
                }
                wiedla = Zwiedla; lastStage = -1;
                if (IsHandleCreated) Redraw();
            }
        }

        public string Opis { get { return Gat.Nazwa + " w doniczce " + KoloryNazwy[Kolor] + (Ozdoba >= 0 ? " " + OzdobyNazwy[Ozdoba] : ""); } }

        protected override void Step()
        {
            double mins = 100 / 60000.0 * (Life.NeedsFast ? 1900 : 1);
            // dojrzala roslina czasem kolysze sie na wietrze; slonecznik odwraca glowe za kursorem
            if (nextSway == 0) nextSway = Tick + 15000 + new Random(GetHashCode()).Next(40000);
            if (Mature && !Zwiedla && Tick - nextSway > 0) { swayAt = Tick; nextSway = Tick + 25000 + new Random(Tick).Next(50000); }
            if (Gat.Id == "slonecznik" && Mature)
            {
                int d = 0;
                try { float l = (Cursor.Position.X - CX) / 300f; d = l < -0.5f ? -1 : l > 0.5f ? 1 : 0; } catch { }
                if (d != headDir) { headDir = d; Redraw(); }
            }
            if (Life.NeedsFast) boost += mins;
            if (drops > 0) drops--;
            // woda schnie przez dobe; zwiedla roslina nie rosnie (dopoki ktos jej nie podleje)
            Woda = Math.Max(0, Woda - mins / (24 * 60.0));
            if (Zwiedla) boost -= mins;
            else if (Gat.Id == "grzybek" && Noc) boost += mins;                   // grzybek rosnie nocą dwa razy szybciej
            if (Zwiedla != wiedla) { wiedla = Zwiedla; if (wiedla) WiltNews = true; Redraw(); }
            if (Mature && Gat.PlonMax > 0 && Fruit < Gat.PlonMax && !Zwiedla)
            {
                plonTimer += mins;
                if (plonTimer >= Gat.PlonCo)
                {
                    plonTimer = 0; Fruit++;
                    if (Gat.Id == "koniczyna" && new Random(Tick).Next(100) < (Life.NeedsFast ? 40 : 8)) Czterolistna = true;
                    Redraw();
                }
            }
            int s = Growth;
            if (s != lastStage)
            {
                if (lastStage >= 0) { Social.Log("roslina urosla: " + (s == 3 ? Gat.Nazwa : GrowthNames[s])); iskryAt = Tick; }
                if (lastStage >= 0 && s == 3 && Fruit == 0 && Gat.PlonMax > 0) Fruit = 1;
                lastStage = s; Redraw();
            }
        }

        public void Podlej()
        {
            Woda = 1; wateredAt = NowMin; drops = 5; kropleAt = Tick; Dzwieki.Play("podlewanie");
            if (wiedla) { wiedla = false; Social.Log("roslina odzyla po podlaniu: " + Gat.Nazwa); }
            Redraw();
        }

        protected override void Used()
        {
            if (wateredAt != 0 && NowMin - wateredAt < 60 && !Zwiedla) { drops = 5; kropleAt = Tick; Kolysz(); Dzwieki.Play("podlewanie"); return; }
            bool rosnie = !Mature;
            Podlej();
            if (rosnie) boost += 180;
            Social.Log("czlowiek podlal rosline" + (rosnie ? " (rosnie o 3 godziny szybciej)" : ""));
        }

        // ------------------------------------------------- rysowanie
        static Color Mix(Color a, Color b, float t) { return Color.FromArgb(a.A, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t)); }
        Color C(int r, int g, int b) { var c = Color.FromArgb(r, g, b); return Zwiedla ? Mix(c, Color.FromArgb(150, 118, 70), 0.6f) : c; }

        static void Leaf(Graphics g, float x, float y, float w, float h, float angle, Color c)
        {
            var st = g.Save(); g.TranslateTransform(x, y); g.RotateTransform(angle);
            using (var b = new SolidBrush(c)) g.FillEllipse(b, 0, -h / 2, w, h);
            using (var p = new Pen(Color.FromArgb(90, 10, 60, 20), 0.3f)) g.DrawLine(p, 0, 0, w, 0);
            g.Restore(st);
        }

        const float PotTop = 60 - 15.5f, CXp = 22;            // rant doniczki (jak w obecnej grafice: 23 x 15,5 px)
        static readonly string[] StageArt = { "roslina-01-kielek", "roslina-02-sadzonka", "roslina-03-mlode-drzewko", "roslina-04-jablonka" };
        static readonly string[] EtapArt = { "1-kielek", "2-sadzonka", "3-mloda", "4-dojrzala" };

        // N31 + N32: tyl doniczki, roslina, dodatki, przod, ozdoba, stan ziemi, efekty
        bool RenderArt(Graphics g)
        {
            int s = Growth; string id = Gat.Id;
            if (!Atlas.Ogrod.Has("doniczka-tyl") || !Atlas.Ogrod.Has(id + "-1-kielek")) return false;
            Atlas.Ogrod.Draw(g, "doniczka-tyl");
            string sway = Sway ? id + "-kolysanie-0" + (1 + ((Tick - swayAt) / 200) % 4) : null;
            if (s == 0) Atlas.Ogrod.Draw(g, id + "-1-kielek");
            else if (Zwiedla) Atlas.Ogrod.Draw(g, id + "-" + (s + 1) + "-zwiedla");
            else if (s < 3) Atlas.Ogrod.Draw(g, id + "-" + EtapArt[s]);
            else
            {
                string full = sway != null && Atlas.Ogrod.Has(sway) ? sway : id + "-4-dojrzala";
                switch (id)
                {
                    case "jablonka":
                        Atlas.Ogrod.Draw(g, full);
                        for (int i = 0; i < Fruit && i < 3; i++) Atlas.Ogrod.Draw(g, "jablko-" + (i + 1));
                        break;
                    case "slonecznik":
                        if (Fruit <= 0 && headDir == 0 && sway != null) { Atlas.Ogrod.Draw(g, full); break; }
                        Atlas.Ogrod.Draw(g, "slonecznik-lodyga");
                        Atlas.Ogrod.Draw(g, Fruit > 0 ? "slonecznik-nasiona" : headDir < 0 ? "slonecznik-glowa-lewo" : headDir > 0 ? "slonecznik-glowa-prawo" : "slonecznik-glowa-prosto");
                        break;
                    case "koniczyna":
                        Atlas.Ogrod.Draw(g, Fruit > 0 ? full : "koniczyna-skubana");
                        if (Fruit > 0 && Czterolistna) Atlas.Ogrod.Draw(g, "koniczyna-czterolistna");
                        break;
                    case "kocimieta": Atlas.Ogrod.Draw(g, Fruit > 0 ? full : "kocimieta-zgnieciona"); break;
                    case "borowki": Atlas.Ogrod.Draw(g, Fruit > 0 ? full : "borowki-bez-jagod"); break;
                    case "grzybek": Atlas.Ogrod.Draw(g, full); if (Noc || TestNoc) Atlas.Ogrod.Draw(g, "grzybek-noc"); break;
                    case "paproc":
                        Atlas.Ogrod.Draw(g, full);
                        if (Kwitnie) { if (!Atlas.Ogrod.Draw(g, "paproc-kwiat-blask-0" + (1 + (frame / 2) % 6))) Atlas.Ogrod.Draw(g, "paproc-kwiat"); }
                        break;
                    default: Atlas.Ogrod.Draw(g, full); break;
                }
            }
            Atlas.Ogrod.Draw(g, "doniczka-przod-" + Kolory[Kolor]);
            if (Ozdoba >= 0) Atlas.Ogrod.Draw(g, "doniczka-ozdoba-" + Ozdoby[Ozdoba]);
            if (Zwiedla || Woda < 0.15) Atlas.Ogrod.Draw(g, "doniczka-sucha");
            else if (Krople || wateredAt != 0 && NowMin - wateredAt < 30) Atlas.Ogrod.Draw(g, "doniczka-mokra");
            if (Krople) Atlas.Ogrod.Draw(g, "podlewanie-krople-0" + (1 + Math.Min(5, (Tick - kropleAt) / 80)));
            if (Iskry) Atlas.Ogrod.Draw(g, "rosnie-iskierki-0" + (1 + Math.Min(5, (Tick - iskryAt) / 100)));
            return true;
        }

        protected override void Render(Graphics g)
        {
            if (RenderArt(g)) return;
            int s = Growth;
            var field = new RectangleF(0, 0, 44, 60);
            bool potArt = Przedmioty.Has("doniczka-przod-" + Kolory[Kolor]);
            string plantArt = Gat.Id + "-" + EtapArt[s] + (Zwiedla && s > 0 ? "-zwiedla" : "");
            if (Zwiedla && s > 0 && !Przedmioty.Has(plantArt)) plantArt = Gat.Id + "-" + EtapArt[s];
            if (potArt) Przedmioty.Draw(g, "doniczka-tyl", field);
            else DrawPotBack(g);
            // roslina: nowa grafika gatunku, dla jablonki stara grafika (bez jej doniczki), a w innym wypadku rysunek z kodu
            if (Przedmioty.Has(plantArt)) { Przedmioty.Draw(g, plantArt, field); DrawFruitArt(g); }
            else if (Gat.Id == "jablonka" && !Zwiedla && Przedmioty.Has(StageArt[s]))
            {
                var st = g.Save();
                g.SetClip(new RectangleF(0, 0, 44, PotTop + 1.5f));
                Przedmioty.DrawAt(g, StageArt[s], 22, 60, 0.165f);
                g.Restore(st);
                if (s == 3)
                {
                    var sz = Przedmioty.Size(StageArt[3]);
                    float w = sz.Width * 0.165f, h = sz.Height * 0.165f, x0 = 22 - w / 2, y0 = 60 - h;
                    float[][] at = { new[] { 0.26f, 0.30f }, new[] { 0.70f, 0.22f }, new[] { 0.50f, 0.42f } };
                    for (int i = 0; i < Fruit && i < 3; i++)
                        Przedmioty.Draw(g, "owoc-jablko", new RectangleF(x0 + at[i][0] * w - 2.6f, y0 + at[i][1] * h - 3f, 5.2f, 6f));
                }
            }
            else DrawPlantCode(g, s);
            if (potArt)
            {
                Przedmioty.Draw(g, "doniczka-przod-" + Kolory[Kolor], field);
                if (Ozdoba >= 0) Przedmioty.Draw(g, "doniczka-ozdoba-" + Ozdoby[Ozdoba], field);
                if (Zwiedla) Przedmioty.Draw(g, "doniczka-sucha", field);
                else if (drops > 0) Przedmioty.Draw(g, "doniczka-mokra", field);
            }
            else DrawPotFront(g);
            for (int i = 0; i < 4 && drops > 0; i++)
                using (var b = new SolidBrush(Color.FromArgb(220, 110, 180, 245))) g.FillEllipse(b, 14 + i * 5, PotTop - 6 - ((drops + i * 2) % 5) * 2.2f, 1.2f, 2);
        }

        void DrawFruitArt(Graphics g)
        {
            if (Gat.Id == "jablonka" && Growth == 3)
                for (int i = 0; i < Fruit && i < 3; i++) Przedmioty.Draw(g, "jablonka-jablko", new RectangleF(10 + i * 8, 14 + (i % 2) * 6, 6, 7));
            if (Kwitnie) Przedmioty.Draw(g, "paproc-kwiat", new RectangleF(0, 0, 44, 60));
        }

        void DrawPotBack(Graphics g)
        {
            // ziemia widoczna tylko jako pasek pod rantem
            Color soil = Zwiedla ? Color.FromArgb(170, 140, 100) : drops > 0 || Woda > 0.6 ? Color.FromArgb(70, 46, 30) : Color.FromArgb(110, 78, 50);
            using (var b = new SolidBrush(soil)) g.FillEllipse(b, CXp - 10.5f, PotTop - 0.8f, 21, 2.4f);
        }

        void DrawPotFront(Graphics g)
        {
            Color c = KolorRgb[Kolor], dark = Mix(c, Color.FromArgb(60, 35, 25), 0.35f), line = Color.FromArgb(90, 52, 34);
            var body = new[] { new PointF(CXp - 10.2f, PotTop + 2.4f), new PointF(CXp + 10.2f, PotTop + 2.4f), new PointF(CXp + 8, 60), new PointF(CXp - 8, 60) };
            using (var b = new LinearGradientBrush(new RectangleF(CXp - 11, PotTop, 22, 16), c, dark, 0f)) g.FillPolygon(b, body);
            using (var p = new Pen(line, 0.5f)) g.DrawPolygon(p, body);
            var rim = new RectangleF(CXp - 11.7f, PotTop, 23.4f, 3.2f);
            using (var b = new SolidBrush(Mix(c, Color.White, 0.12f))) g.FillRectangle(b, rim);
            using (var p = new Pen(line, 0.5f)) g.DrawRectangle(p, rim.X, rim.Y, rim.Width, rim.Height);
            if (Zwiedla)
                using (var p = new Pen(Color.FromArgb(120, 90, 60), 0.3f)) { g.DrawLine(p, CXp - 4, PotTop + 0.3f, CXp - 2, PotTop + 1.2f); g.DrawLine(p, CXp + 3, PotTop + 0.2f, CXp + 4.5f, PotTop + 1.1f); }
            if (Ozdoba < 0) return;
            Color o = Color.FromArgb(250, 244, 228); float y0 = PotTop + 4, y1 = 59;
            using (var b = new SolidBrush(o))
            using (var p = new Pen(o, 0.6f))
            {
                switch (Ozdoby[Ozdoba])
                {
                    case "lapki": foreach (var x in new[] { -5f, 4f }) { float yy = x < 0 ? y0 + 5 : y0 + 2.5f; g.FillEllipse(b, CXp + x - 1.4f, yy, 2.8f, 2.4f); for (int i = 0; i < 3; i++) g.FillEllipse(b, CXp + x - 1.7f + i * 1.3f, yy - 1.5f, 0.9f, 0.9f); } break;
                    case "kropki": for (int i = 0; i < 7; i++) g.FillEllipse(b, CXp - 7 + (i % 4) * 4.4f + (i / 4) * 2.2f, y0 + 1.5f + (i / 4) * 4.5f, 1.4f, 1.4f); break;
                    case "paski": g.FillRectangle(b, CXp - 9.6f, y0 + 2, 19.2f, 1.2f); g.FillRectangle(b, CXp - 9f, y0 + 6, 18f, 1.2f); break;
                    case "serduszka": foreach (var x in new[] { -5f, 0f, 5f }) { g.FillEllipse(b, CXp + x - 1.3f, y0 + 3, 1.4f, 1.4f); g.FillEllipse(b, CXp + x - 0.1f, y0 + 3, 1.4f, 1.4f); g.FillPolygon(b, new[] { new PointF(CXp + x - 1.3f, y0 + 3.8f), new PointF(CXp + x + 1.3f, y0 + 3.8f), new PointF(CXp + x, y0 + 5.4f) }); } break;
                    case "gwiazdki": foreach (var x in new[] { -5f, 0.5f, 5.5f }) Star(g, b, CXp + x, y0 + 4 + (x > 0 && x < 1 ? -1.5f : 0), 1.7f); break;
                    case "kwiatki": foreach (var x in new[] { -5f, 1f }) { for (int i = 0; i < 5; i++) { double a = i * Math.PI * 2 / 5; g.FillEllipse(b, CXp + x + (float)Math.Cos(a) * 1.2f - 0.7f, y0 + 4 + (float)Math.Sin(a) * 1.2f - 0.7f, 1.4f, 1.4f); } using (var yb = new SolidBrush(Color.FromArgb(240, 200, 80))) g.FillEllipse(yb, CXp + x - 0.6f, y0 + 3.4f, 1.2f, 1.2f); } break;
                    case "fala": { var pts = new List<PointF>(); for (int i = 0; i <= 16; i++) pts.Add(new PointF(CXp - 9 + i * 18 / 16f, y0 + 4 + (float)Math.Sin(i * 0.9) * 1.1f)); g.DrawLines(p, pts.ToArray()); } break;
                    case "kratka": for (int i = 0; i < 4; i++) { g.DrawLine(p, CXp - 7 + i * 4.6f, y0 + 0.5f, CXp - 6.2f + i * 4.2f, y1 - 1); } g.DrawLine(p, CXp - 9.4f, y0 + 3.5f, CXp + 9.4f, y0 + 3.5f); g.DrawLine(p, CXp - 8.8f, y0 + 8, CXp + 8.8f, y0 + 8); break;
                    case "kokardka": using (var rb = new SolidBrush(Color.FromArgb(225, 80, 100))) { g.FillPolygon(rb, new[] { new PointF(CXp, PotTop + 1.6f), new PointF(CXp - 3.5f, PotTop - 0.4f), new PointF(CXp - 3.5f, PotTop + 3.6f) }); g.FillPolygon(rb, new[] { new PointF(CXp, PotTop + 1.6f), new PointF(CXp + 3.5f, PotTop - 0.4f), new PointF(CXp + 3.5f, PotTop + 3.6f) }); g.FillEllipse(rb, CXp - 1, PotTop + 0.6f, 2, 2); } break;
                    case "naklejka-imie": g.FillEllipse(b, CXp - 5, y0 + 2, 10, 5); using (var lp = new Pen(Color.FromArgb(150, 110, 80), 0.3f)) g.DrawEllipse(lp, CXp - 5, y0 + 2, 10, 5); break;
                }
            }
        }

        static void Star(Graphics g, Brush b, float x, float y, float r)
        {
            var pts = new PointF[10];
            for (int i = 0; i < 10; i++) { double a = -Math.PI / 2 + i * Math.PI / 5; float rr = i % 2 == 0 ? r : r * 0.45f; pts[i] = new PointF(x + (float)Math.Cos(a) * rr, y + (float)Math.Sin(a) * rr); }
            g.FillPolygon(b, pts);
        }

        void DrawPlantCode(Graphics g, int s)
        {
            float cx = CXp, gy = PotTop + 1;
            Color l1 = C(80, 175, 70), l2 = C(45, 135, 55);
            float droop = Zwiedla ? 30 : 0;                       // zwiedle liscie opadaja
            if (s == 0)
            {
                using (var p = new Pen(l2, 0.8f)) g.DrawLine(p, cx, gy, cx, gy - 4);
                Leaf(g, cx, gy - 4, 4, 2.2f, -35 + droop, l1); Leaf(g, cx, gy - 4, 4, 2.2f, 215 - droop, l1);
                return;
            }
            if (s == 1)
            {
                using (var p = new Pen(l2, 1.1f)) g.DrawLine(p, cx, gy, cx, gy - 13);
                for (int i = 0; i < 3; i++) { Leaf(g, cx, gy - 4 - i * 4, 6, 3, -25 + droop, i % 2 == 0 ? l1 : l2); Leaf(g, cx, gy - 4 - i * 4, 6, 3, 205 - droop, i % 2 == 0 ? l2 : l1); }
                Leaf(g, cx, gy - 13, 5, 2.6f, -90 + droop / 2, l1);
                return;
            }
            bool big = s == 3;
            switch (Gat.Id)
            {
                case "slonecznik":
                {
                    float h = big ? 40 : 26;
                    float lean = 0;
                    try { lean = Math.Max(-1, Math.Min(1, (Cursor.Position.X - CX) / 400f)) * (big ? 3.5f : 2); } catch { }
                    if (Zwiedla) lean = 0;
                    float hx = cx + lean, hy = gy - h + (Zwiedla ? 5 : 0);
                    using (var p = new Pen(C(70, 150, 60), big ? 1.6f : 1.2f)) g.DrawBezier(p, cx, gy, cx, gy - h * 0.4f, hx, hy + h * 0.3f, hx, hy);
                    for (int i = 0; i < 2; i++) { Leaf(g, cx, gy - 8 - i * 9, 8, 4, -30 + droop, l1); Leaf(g, cx, gy - 12 - i * 9, 8, 4, 210 - droop, l2); }
                    if (!big) { using (var b = new SolidBrush(C(120, 170, 70))) g.FillEllipse(b, hx - 2.5f, hy - 2.5f, 5, 5); break; }
                    float r = 7;
                    using (var b = new SolidBrush(C(250, 205, 50)))
                        for (int i = 0; i < 14; i++) { double a = i * Math.PI * 2 / 14; g.FillEllipse(b, hx + (float)Math.Cos(a) * r * 0.8f - 2, hy + (float)Math.Sin(a) * r * 0.8f - 2, 4, 4); }
                    using (var b = new SolidBrush(Fruit > 0 ? C(90, 60, 30) : C(130, 90, 40))) g.FillEllipse(b, hx - 3.6f, hy - 3.6f, 7.2f, 7.2f);
                    if (Fruit > 0) using (var b = new SolidBrush(C(200, 180, 140))) for (int i = 0; i < 6; i++) g.FillEllipse(b, hx - 2.4f + (i % 3) * 1.8f, hy - 1.6f + (i / 3) * 2, 0.8f, 1);
                    break;
                }
                case "koniczyna":
                {
                    int n = big ? (Fruit > 0 ? 9 : 5) : 4; float spread = big ? 9 : 6;
                    for (int i = 0; i < n; i++)
                    {
                        float x = cx - spread + i * (spread * 2 / Math.Max(1, n - 1)), h = 4 + (i * 7 % 5) * (big && Fruit > 0 ? 1.6f : 0.8f);
                        using (var p = new Pen(l2, 0.6f)) g.DrawLine(p, x, gy, x, gy - h);
                        using (var b = new SolidBrush(i % 2 == 0 ? l1 : l2)) for (int j = 0; j < 3; j++) { double a = -Math.PI / 2 + j * Math.PI * 2 / 3; g.FillEllipse(b, x + (float)Math.Cos(a) * 1.3f - 1.2f, gy - h + (float)Math.Sin(a) * 1.3f - 1.2f, 2.4f, 2.4f); }
                    }
                    if (big && Fruit > 0) using (var b = new SolidBrush(C(240, 190, 210))) { g.FillEllipse(b, cx - 5, gy - 14, 3, 3.4f); g.FillEllipse(b, cx + 3, gy - 13, 3, 3.4f); }
                    break;
                }
                case "kocimieta":
                {
                    int n = big ? 7 : 4; float h = big ? (Fruit > 0 ? 22 : 12) : 14;
                    for (int i = 0; i < n; i++)
                    {
                        float x = cx - 7 + i * 14f / Math.Max(1, n - 1), hh = h - Math.Abs(i - n / 2f) * 1.6f;
                        using (var p = new Pen(l2, 0.8f)) g.DrawLine(p, cx + (x - cx) * 0.3f, gy, x, gy - hh);
                        Leaf(g, x, gy - hh * 0.5f, 4, 2.4f, x < cx ? 200 - droop : -20 + droop, l1);
                        if (big && Fruit > 0) using (var b = new SolidBrush(C(190, 160, 230))) g.FillEllipse(b, x - 1, gy - hh - 3, 2, 4);
                    }
                    break;
                }
                case "borowki":
                {
                    float r = big ? 9 : 6, cy = gy - r * 0.8f;
                    foreach (var bl in new[] { new[] { -0.5f, 0.1f, 0.6f }, new[] { 0.5f, 0.1f, 0.6f }, new[] { 0, -0.3f, 0.7f } })
                        using (var b = new SolidBrush(bl[1] < 0 ? l1 : l2)) g.FillEllipse(b, cx + bl[0] * r - bl[2] * r, cy + bl[1] * r - bl[2] * r * 0.8f, bl[2] * r * 2, bl[2] * r * 1.6f);
                    if (big && Fruit > 0) using (var b = new SolidBrush(C(60, 70, 150))) foreach (var d in new[] { new[] { -5f, -2f }, new[] { -2f, -6f }, new[] { 3f, -4f }, new[] { 6f, -1f }, new[] { 1f, 0f }, new[] { -6f, 2f } }) g.FillEllipse(b, cx + d[0] - 1.2f, cy + d[1] - 1.2f, 2.4f, 2.4f);
                    break;
                }
                case "grzybek":
                {
                    using (var b = new SolidBrush(C(110, 160, 80))) g.FillEllipse(b, cx - 10, gy - 2.5f, 20, 4);     // mech
                    float sc = big ? 1 : 0.65f;
                    using (var b = new SolidBrush(C(238, 226, 200))) g.FillRectangle(b, cx - 2.2f * sc, gy - 9 * sc, 4.4f * sc, 9 * sc);
                    using (var b = new SolidBrush(C(140, 88, 50))) g.FillPie(b, cx - 7 * sc, gy - 14 * sc, 14 * sc, 11 * sc, 180, 180);
                    if (big)
                    {
                        using (var b = new SolidBrush(C(238, 226, 200))) g.FillRectangle(b, cx + 5, gy - 4, 2, 4);
                        using (var b = new SolidBrush(C(160, 100, 60))) g.FillPie(b, cx + 3.2f, gy - 6.5f, 5.6f, 4.6f, 180, 180);
                        if (Noc && !Zwiedla) using (var b = new SolidBrush(Color.FromArgb(150 + (frame % 8) * 10, 220, 255, 200))) for (int i = 0; i < 5; i++) g.FillEllipse(b, cx - 6 + i * 3, gy - 16 - (i * 7 % 4), 1, 1);
                    }
                    break;
                }
                case "paproc":
                {
                    int n = big ? 7 : 4; float len = big ? 18 : 11;
                    for (int i = 0; i < n; i++)
                    {
                        float ang = -160 + i * (140f / Math.Max(1, n - 1)) + (Zwiedla ? (i < n / 2 ? -20 : 20) : 0);
                        double a = ang * Math.PI / 180; float ex = cx + (float)Math.Cos(a) * len, ey = gy + (float)Math.Sin(a) * len;
                        using (var p = new Pen(l2, 0.7f)) g.DrawBezier(p, cx, gy, cx, gy - len * 0.5f, (cx + ex) / 2, ey - 2, ex, ey);
                        for (int j = 1; j < 6; j++) { float t = j / 6f; Leaf(g, cx + (ex - cx) * t, gy + (ey - gy) * t - 1.5f * (1 - t), 2.6f, 1.2f, ang + 60, l1); Leaf(g, cx + (ex - cx) * t, gy + (ey - gy) * t - 1.5f * (1 - t), 2.6f, 1.2f, ang - 60, l1); }
                    }
                    if (Kwitnie)
                    {
                        float pulse = 0.6f + 0.4f * (float)Math.Sin(frame * 0.5);
                        using (var path = new GraphicsPath())
                        {
                            path.AddEllipse(cx - 9, gy - 26, 18, 18);
                            using (var glow = new PathGradientBrush(path)) { glow.CenterColor = Color.FromArgb((int)(170 * pulse), 255, 230, 120); glow.SurroundColors = new[] { Color.FromArgb(0, 255, 220, 100) }; g.FillPath(glow, path); }
                        }
                        using (var b = new SolidBrush(Color.FromArgb(255, 245, 190, 60))) Star(g, b, cx, gy - 17, 3.2f);
                        using (var b = new SolidBrush(Color.FromArgb(255, 255, 250, 210))) g.FillEllipse(b, cx - 0.9f, gy - 17.9f, 1.8f, 1.8f);
                    }
                    break;
                }
                default:            // jablonka narysowana w kodzie (np. zwiedla)
                {
                    float th = s == 2 ? 16 : 20, cr = s == 2 ? 8 : 11;
                    var bark = C(118, 78, 42);
                    using (var b = new SolidBrush(bark)) g.FillPolygon(b, new[] { new PointF(cx - (s == 2 ? 1.2f : 2.4f), gy), new PointF(cx - (s == 2 ? 0.8f : 1.5f), gy - th), new PointF(cx + (s == 2 ? 0.8f : 1.5f), gy - th), new PointF(cx + (s == 2 ? 1.2f : 2.4f), gy) });
                    float cy = gy - th - cr * 0.45f;
                    foreach (var bl in new[] { new[] { -0.55f, 0.25f, 0.75f }, new[] { 0.55f, 0.25f, 0.75f }, new[] { 0, -0.3f, 0.9f } })
                        using (var b = new SolidBrush(bl[1] < 0 ? C(95, 185, 80) : C(45, 135, 55))) g.FillEllipse(b, cx + bl[0] * cr - bl[2] * cr, cy + bl[1] * cr - bl[2] * cr * 0.85f, bl[2] * cr * 2, bl[2] * cr * 1.7f);
                    if (big && !Zwiedla)
                        for (int i = 0; i < Fruit && i < 3; i++)
                            using (var b = new SolidBrush(Color.FromArgb(215, 35, 45))) g.FillEllipse(b, cx + new[] { -0.5f, 0.45f, 0.05f }[i] * cr - 1.9f, cy + new[] { 0.35f, 0.1f, 0.55f }[i] * cr - 1.9f, 3.8f, 3.8f);
                    break;
                }
            }
        }

        // co ta roslina daje do jedzenia danemu gatunkowi zwierzaka
        public bool FoodFor(string species)
        {
            if (!Mature || Zwiedla || Fruit <= 0) return false;
            return Gat.Id == "jablonka" || Gat.Id == "koniczyna" && species == "bela" || Gat.Id == "borowki" && species == "rudka";
        }
    }

    partial class Life
    {
        // ------------------------------------------------- ekwipunek doniczek: [Id wlasciciela, stan, extra, schowana 0/1]
        readonly List<string[]> doniczki = new List<string[]>();
        int doniczkiOd = Environment.TickCount;          // po starcie zwierzaki chwile odczekaja, zanim postawia swoje doniczki
        readonly Dictionary<IPet, int> roslinaCd = new Dictionary<IPet, int>();

        public static IEnumerable<Plant> Plants { get { return Prop.All.OfType<Plant>().Where(p => !p.IsDisposed); } }
        Plant PlantOf(IPet p) { string id = Of(p).Id; return id == "" ? null : Plants.FirstOrDefault(x => x.Owner == id); }
        string[] StoredPot(IPet p) { string id = Of(p).Id; return id == "" ? null : doniczki.FirstOrDefault(d => d[0] == id); }
        bool HasPot(IPet p) { return PlantOf(p) != null || StoredPot(p) != null; }

        // wczytanie: linia "doniczka" z pamieci
        bool LoadPot(string[] f)
        {
            if (f[0] != "doniczka" || f.Length < 4) return false;
            doniczki.Add(new[] { f[1], f[2], f[3], f.Length > 4 ? f[4] : "0" });
            return true;
        }

        // zapis: postawione wlasne doniczki i te z ekwipunku
        IEnumerable<string> SavePots()
        {
            foreach (var pl in Plants) if (pl.Owner != "") yield return "doniczka\t" + pl.Owner + "\t" + pl.State + "\t" + pl.Extra + "\t0";
            foreach (var d in doniczki) yield return "doniczka\t" + d[0] + "\t" + d[1] + "\t" + d[2] + "\t" + d[3];
        }

        Plant PutPot(IPet p, string[] d, int x)
        {
            var pl = PlaceProp("roślina", x) as Plant;
            if (pl == null) return null;
            int st; if (int.TryParse(d[1], out st)) pl.State = st;
            pl.Extra = d[2];
            pl.Owner = d[0];
            pl.Redraw();
            doniczki.Remove(d);
            return pl;
        }

        // menu zwierzaka: postaw / schowaj doniczke
        public string PotMenuText(IPet p)
        {
            var pl = PlantOf(p); if (pl != null) return "Schowaj doniczkę (" + pl.Gat.Nazwa + ")";
            var d = StoredPot(p); if (d != null) { var tmp = Gatunek.Po(ParseGat(d[2])); return "Postaw doniczkę (" + tmp.Nazwa + ")"; }
            return null;
        }

        static string ExtraKey(string extra, string key)
        {
            foreach (var kv in (extra ?? "").Split(';')) if (kv.StartsWith(key + "=")) return kv.Substring(key.Length + 1);
            return null;
        }
        static string SetExtraKey(string extra, string key, string val)
        {
            var parts = (extra ?? "").Split(';').Where(kv => kv != "" && !kv.StartsWith(key + "=")).ToList();
            parts.Add(key + "=" + val);
            return string.Join(";", parts);
        }
        static string ParseGat(string extra) { foreach (var kv in (extra ?? "").Split(';')) if (kv.StartsWith("g=")) return kv.Substring(2); return "jablonka"; }

        // wyglad doniczki: kolor 0..8, ozdoba -1..10 (dziala dla postawionej i schowanej w ekwipunku)
        public bool PotLook(IPet p, out int kolor, out int ozdoba)
        {
            kolor = 0; ozdoba = -1;
            var pl = PlantOf(p); if (pl != null) { kolor = pl.Kolor; ozdoba = pl.Ozdoba; return true; }
            var d = StoredPot(p); if (d == null) return false;
            int n;
            if (int.TryParse(ExtraKey(d[2], "k"), out n)) kolor = Math.Max(0, Math.Min(Plant.Kolory.Length - 1, n));
            if (int.TryParse(ExtraKey(d[2], "d"), out n)) ozdoba = Math.Max(-1, Math.Min(Plant.Ozdoby.Length - 1, n));
            return true;
        }

        public void SetPotLook(IPet p, int kolor, int ozdoba)
        {
            var pl = PlantOf(p);
            if (pl != null) { if (kolor >= 0) pl.Kolor = kolor; if (ozdoba >= -1) pl.Ozdoba = ozdoba; pl.Kolysz(); pl.Redraw(); }
            else
            {
                var d = StoredPot(p); if (d == null) return;
                if (kolor >= 0) d[2] = SetExtraKey(d[2], "k", kolor.ToString());
                if (ozdoba >= -1) d[2] = SetExtraKey(d[2], "d", ozdoba.ToString());
            }
            Social.Log("nowy wyglad doniczki: " + Of(p).Name + " (kolor " + (kolor >= 0 ? Plant.Kolory[kolor] : "-") + ", ozdoba " + (ozdoba >= 0 ? Plant.Ozdoby[ozdoba] : ozdoba == -1 ? "brak" : "-") + ")");
        }

        public void PotMenuAction(IPet p)
        {
            var pl = PlantOf(p);
            if (pl != null)
            {
                doniczki.Add(new[] { pl.Owner, pl.State.ToString(), pl.Extra, "1" });
                Social.Log("doniczka schowana do ekwipunku: " + Of(p).Name);
                pl.Close();
                return;
            }
            var d = StoredPot(p); if (d == null) return;
            int x; if (!FindPlantSpot(p, out x)) x = p.CX + p.Facing * p.BodyWidth;
            d[3] = "0";
            if (PutPot(p, d, x) != null) { if (!p.Play("plant")) p.Bop(); EmoteBubble.Show(p, "heart"); Social.Log("stawia swoja doniczke: " + Of(p).Name); }
        }

        // ------------------------------------------------- co sekunde (z WorldTick)
        void RoslinyTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            if (!worldTimers.Due("rosliny", now, NeedsFast ? 1000 : 3000)) return;
            // niczyje rosliny (posadzone dawniej albo postawione z menu) dostaja wlasciciela bez doniczki
            foreach (var pl in Plants.Where(x => x.Owner == "").ToList())
            {
                var q = all.FirstOrDefault(p => p.Alive && Of(p).Id != "" && !HasPot(p) && !Of(p).Baby);
                if (q == null) break;
                pl.Owner = Of(q).Id;
                Social.Log("roslina ma wlasciciela: " + Of(q).Name + " (" + pl.Gat.Nazwa + ")");
            }
            // po starcie: kazdy stawia swoja doniczke z ekwipunku (oprocz schowanych przez Ciebie)
            if (now - doniczkiOd > (NeedsFast ? 5000 : 25000))
                foreach (var d in doniczki.Where(x => x[3] != "1").ToList())
                {
                    var p = all.FirstOrDefault(q => Of(q).Id == d[0]);
                    if (p == null || !p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || !OnFloor(p) || rnd.Next(3) != 0) continue;
                    int x; if (!FindPlantSpot(p, out x)) continue;
                    if (!p.Play("plant")) p.Bop();
                    EmoteBubble.Show(p, "seed");
                    var dd = d; var pp = p;
                    doniczki.Remove(d);
                    Later(1200, () => { var pl = PutPot(pp, dd, x); if (pl == null) doniczki.Add(dd); else Social.Log("stawia swoja doniczke: " + Of(pp).Name + " (" + pl.Gat.Nazwa + ")"); });
                }
            // zwiedla roslina martwi jej wlasciciela (a nie wszystkich)
            foreach (var pl in Plants.Where(x => x.WiltNews))
            {
                pl.WiltNews = false;
                var ow = all.FirstOrDefault(q => Of(q).Id == pl.Owner);
                Social.Log("roslina zwiedla: " + (ow != null ? Of(ow).Name + " - " : "") + pl.Gat.Nazwa);
            }
            // pierwsze zakwitniecie paproci: wielka chwila
            foreach (var pl in Plants)
                if (pl.Kwitnie && !pl.KwiatWidziany)
                {
                    pl.KwiatWidziany = true;
                    Social.Log("kwiat paproci zakwitl");
                    Tray("Zakwitł kwiat paproci! Zwierzaki biegną go zobaczyć.");
                    foreach (var q in all.Where(q => q.Free && !q.Sleeping && SameFloor(q, pl)).Take(4)) GoTo(q, pl, now);
                }
            // wizyty: wlasciciel podlewa, ulubiency jedza, tarzaja sie, pilnuja
            foreach (var p in all)
            {
                if (!p.Alive || !p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || Of(p).Baby) continue;
                int cd; if (roslinaCd.TryGetValue(p, out cd) && now - cd < 0) continue;
                string sp = Atlas.Species(p);
                Plant cel = null;
                var own = PlantOf(p);
                if (own != null && own.Woda < 0.35 && SameFloor(p, own) && HasWaterForPlants()) cel = own;
                if (cel == null)
                    cel = Plants.Where(x => SameFloor(p, x) && x.Mature && !x.Zwiedla &&
                                            (x.Gat.Ulubiony == sp && (x.Fruit > 0 || x.Gat.Id == "grzybek") || x.Kwitnie))
                                .OrderBy(x => Math.Abs(x.CX - p.CX)).FirstOrDefault();
                if (cel == null && own != null && SameFloor(p, own) && rnd.Next(100) < 40) cel = own;      // odwiedza swoja rosline: podziwia, wacha, mowi do niej
                if (cel == null) continue;
                roslinaCd[p] = now + (NeedsFast ? 15000 : 4 * 60000 + rnd.Next(4 * 60000));
                GoTo(p, cel, now);
            }
            foreach (var k in roslinaCd.Keys.Where(k => !k.Alive).ToList()) roslinaCd.Remove(k);
        }

        // wlasna roslina: zwierzak sie nia zajmuje, nawet gdy nie trzeba jej podlewac
        void Pielegnuj(IPet p, Traits t, Plant pl)
        {
            p.FaceTo(Math.Sign(pl.CX - p.CX) == 0 ? p.Facing : Math.Sign(pl.CX - p.CX));
            if (pl.Zwiedla || pl.Woda < 0.35)
            {
                if (!p.Play("sad")) p.Play("look");
                EmoteBubble.Show(p, "sweat"); Cheer(p, -0.03);
                Social.Log("martwi sie o swoja rosline: " + t.Name + " (" + pl.Gat.Nazwa + (HasWaterForPlants() ? ")" : ", brak wody w misce)"));
                return;
            }
            int r = rnd.Next(4);
            if (r == 0) { if (!p.Play("gaze")) p.Play("look"); EmoteBubble.Show(p, "heart"); Social.Log("podziwia swoja rosline: " + t.Name + " (" + pl.Gat.Nazwa + ")"); }
            else if (r == 1) { if (!p.Play("sniff")) p.Bop(); EmoteBubble.Show(p, "heart"); Social.Log("wacha swoja rosline: " + t.Name + " (" + pl.Gat.Nazwa + ")"); }
            else if (r == 2) { var xp = p as XmlPet; if (xp == null || !xp.PlayFor("talk", 2500)) p.Play("talk"); EmoteBubble.Show(p, "note"); Social.Log("mowi do swojej rosliny: " + t.Name + " (" + pl.Gat.Nazwa + ")"); }
            else { if (!p.Play("sit")) p.Play("look"); EmoteBubble.Show(p, "heart"); Social.Log("siedzi przy swojej roslinie: " + t.Name + " (" + pl.Gat.Nazwa + ")"); }
            Cheer(p, 0.04);
        }

        bool HasWaterForPlants() { var wb = Find<WaterBowl>(); return wb != null && wb.Water > 0; }

        // zwierzak doszedl do rosliny (z UseWorldProp)
        void UseRoslina(IPet p, Traits t, Plant pl, int now)
        {
            pl.Kolysz();
            string sp = Atlas.Species(p);
            var wb = Find<WaterBowl>();
            if (pl.Woda < 0.35 && pl.Owner == t.Id && wb != null && wb.Water > 0)
            {
                wb.Water--; if (wb.Water == 0) wb.EmptyAt = now; wb.Redraw();
                pl.Podlej();
                if (!p.Play("water")) p.Bop();
                EmoteBubble.Show(p, "heart"); Cheer(p, 0.05);
                Social.Log("podlewa swoja rosline: " + t.Name + " (" + pl.Gat.Nazwa + ")");
                return;
            }
            if (pl.Kwitnie)
            {
                if (!p.Play("look")) p.Bop();
                EmoteBubble.Show(p, "star"); Cheer(p, 0.15);
                Social.Log("podziwia kwiat paproci: " + t.Name);
                return;
            }
            if (pl.Owner == t.Id && (pl.Zwiedla || !pl.Mature || (pl.Fruit <= 0 && pl.Gat.Id != "grzybek") || rnd.Next(2) == 0)) { Pielegnuj(p, t, pl); return; }
            if (!pl.Mature || pl.Zwiedla) { if (!p.Play("sniff")) p.Bop(); return; }
            switch (pl.Gat.Id)
            {
                case "jablonka":
                {
                    // strąca jablko: spada na ziemie i zjada je jak kazde inne (moze sie podzielic, lis moze zakopac)
                    if (pl.Fruit <= 0) break;
                    int idx = Math.Min(2, pl.Fruit - 1);
                    pl.Fruit--; pl.Kolysz(); pl.Redraw();
                    if (!p.Play("jump") && !p.Play("happy")) p.Bop();
                    float[][] at = { new[] { 14f, 27f }, new[] { 22f, 21f }, new[] { 30f, 26f } };
                    int ax = pl.Left + (int)(at[idx][0] * pl.Width / 44f), ay = pl.Top + (int)((at[idx][1] + 5) * pl.Height / 60f);
                    Later(250, () => { var a = new Apple(ax, ay, ScaleK); a.Noticed.Add(p); a.Start(); });
                    EmoteBubble.Show(p, "apple");
                    Social.Log("straca jablko z jablonki: " + t.Name);
                    return;
                }
                case "slonecznik":
                    if (pl.Fruit <= 0) break;
                    pl.Fruit--; pl.Redraw(); Give("nasiono", 1);
                    if (!p.Play("bury")) p.Bop();
                    EmoteBubble.Show(p, "seed"); Cheer(p, 0.05);
                    Social.Log("zbiera nasiona slonecznika: " + t.Name);
                    return;
                case "koniczyna":
                    if (sp != "bela" || pl.Fruit <= 0) break;
                    pl.Fruit = 0; pl.Redraw();
                    p.Eat(); Feed(p, 0.5); Cheer(p, 0.08); Dzwieki.Play("chrupanie", 600);
                    Social.Log("skubie koniczyne: " + t.Name);
                    if (pl.Czterolistna)
                    {
                        pl.Czterolistna = false;
                        Give("kryształ", 1); EmoteBubble.Show(p, "star"); Cheer(p, 0.15);
                        Social.Log("czterolistna koniczyna: " + t.Name);
                    }
                    else EmoteBubble.Show(p, "heart");
                    return;
                case "kocimieta":
                    if (sp != "mruczek" || pl.Fruit <= 0) break;
                    pl.Fruit = 0; pl.Redraw();
                    if (!p.Play("roll") && !p.Play("happy") && !p.Play("dance")) p.Bop();
                    EmoteBubble.Show(p, "heart"); Cheer(p, 0.25); Fun(p, 0.3);
                    Social.Log("tarza sie w kocimiecie: " + t.Name);
                    return;
                case "borowki":
                    if (sp != "rudka" || pl.Fruit <= 0) break;
                    pl.Fruit = 0; pl.Redraw();
                    p.Eat(); Feed(p, 0.5); Cheer(p, 0.08); Dzwieki.Play("chrupanie", 600);
                    EmoteBubble.Show(p, "heart");
                    Social.Log("zbiera borowki: " + t.Name);
                    return;
                case "grzybek":
                    if (sp != "tuptus") break;
                    if (!p.Play("sit")) p.Bop();
                    EmoteBubble.Show(p, "heart"); Cheer(p, 0.1);
                    if (Plant.Noc && t.Tired > 0.5) ZasnijTutaj(p, "przy grzybku");
                    Social.Log("pilnuje grzybka: " + t.Name);
                    return;
            }
            if (!p.Play("sniff")) p.Bop();
        }

        // ------------------------------------------------- test (--rosliny-test): wszystkie gatunki, wizyty, ekwipunek po "restarcie", obrazki
        public void TestRosliny(List<IPet> all)
        {
            string dir = System.IO.Path.GetDirectoryName(SavePath);
            Action<string> L = m => Social.Log("ROSLINY-TEST " + m);
            // obrazki: gatunki x etapy (+ zwiedla i bez plonu), doniczki: kolory x ozdoby
            using (var grid = new Bitmap(44 * ScaleK * 6, 60 * ScaleK * Gatunek.Wszystkie.Length))
            using (var gg = Graphics.FromImage(grid))
            {
                for (int i = 0; i < Gatunek.Wszystkie.Length; i++)
                    for (int c = 0; c < 6; c++)
                    {
                        var pl = new Plant(0, ScaleK); pl.Gat = Gatunek.Wszystkie[i];
                        int st = c < 4 ? c : 3;
                        pl.State = Plant.NowMin - (st == 0 ? 0 : pl.Gat.Etapy[st - 1] + 5);
                        pl.Fruit = c == 3 ? pl.Gat.PlonMax : 0; pl.Woda = c == 5 ? 0 : 1; pl.Kolor = i; pl.Ozdoba = i;
                        if (pl.Gat.Id == "paproc" && c == 3) Plant.TestNoc = true;
                        using (var b = pl.Snapshot()) gg.DrawImage(b, c * 44 * ScaleK, i * 60 * ScaleK);
                        Plant.TestNoc = false; pl.Close(); pl.Dispose();
                    }
                grid.Save(System.IO.Path.Combine(dir, "rosliny-gatunki.png"));
            }
            using (var grid = new Bitmap(44 * ScaleK * (Plant.Ozdoby.Length + 1), 60 * ScaleK * Plant.Kolory.Length))
            using (var gg = Graphics.FromImage(grid))
            {
                for (int c = 0; c < Plant.Kolory.Length; c++)
                    for (int o = -1; o < Plant.Ozdoby.Length; o++)
                    {
                        var pl = new Plant(0, ScaleK); pl.Kolor = c; pl.Ozdoba = o;
                        using (var b = pl.Snapshot()) gg.DrawImage(b, (o + 1) * 44 * ScaleK, c * 60 * ScaleK);
                        pl.Close(); pl.Dispose();
                    }
                grid.Save(System.IO.Path.Combine(dir, "rosliny-doniczki.png"));
            }
            L("obrazki zapisane");
            // na ekranie: kazdy zwierzak dostaje dojrzala rosline innego gatunku; pierwsza jest podsuszona
            if (Find<WaterBowl>() == null) PlaceProp("woda", Screen.PrimaryScreen.WorkingArea.Left + 200);
            Plant.TestNoc = true;
            var wa = Screen.PrimaryScreen.WorkingArea;
            int n = 0;
            foreach (var p in all.Where(q => q.Alive && Of(q).Id != "" && !Of(q).Baby).Take(Gatunek.Wszystkie.Length))
            {
                var g = Gatunek.Ulubiona(Atlas.Species(p));
                if (g == null || Plants.Any(x => x.Gat == g)) g = Gatunek.Wszystkie.First(x => !Plants.Any(y => y.Gat == x));
                var old = PlantOf(p); if (old != null) old.Close();
                var pl = PlaceProp("roślina", wa.Left + 320 + n * 150) as Plant;
                if (pl == null) continue;
                pl.Gat = g; pl.Owner = Of(p).Id; pl.State = Plant.NowMin - g.Etapy[2] - 5; pl.Fruit = Math.Max(1, g.PlonMax); pl.Woda = n == 0 ? 0.2 : 1;
                pl.Kolor = n % Plant.Kolory.Length; pl.Ozdoba = n % Plant.Ozdoby.Length; pl.Redraw();
                L("postawiono: " + Of(p).Name + " (" + Atlas.Species(p) + ") - " + pl.Opis + (n == 0 ? ", podsuszona" : ""));
                n++;
            }
            // po 70 s: "wylaczenie i wlaczenie" - doniczki do ekwipunku, potem zwierzaki stawiaja je same
            Later(70000, () =>
            {
                var lines = SavePots().ToList();
                foreach (var pl in Plants.ToList()) if (pl.Owner != "") pl.Close();
                foreach (var ln in lines) LoadPot(ln.Split('\t'));
                doniczkiOd = Environment.TickCount;
                L("restart: w ekwipunku " + doniczki.Count + " doniczek, na ekranie " + Plants.Count());
                Later(40000, () =>
                {
                    L("po restarcie: na ekranie " + Plants.Count() + ", w ekwipunku " + doniczki.Count);
                    foreach (var pl in Plants) L("  " + pl.Opis + ", etap " + pl.StageName + ", woda " + pl.Woda.ToString("0.00") + ", plon " + pl.Fruit + ", wlasciciel " + (all.Where(q => Of(q).Id == pl.Owner).Select(q => Of(q).Name).FirstOrDefault() ?? "?"));
                    var first = all.FirstOrDefault(q => PlantOf(q) != null);
                    if (first != null)
                    {
                        L("menu: " + PotMenuText(first)); PotMenuAction(first); L("po schowaniu: " + PotMenuText(first) + ", w ekwipunku " + doniczki.Count);
                        PotMenuAction(first); L("po postawieniu: " + PotMenuText(first));
                    }
                });
            });
        }

        // ------------------------------------------------- sadzenie: zwierzak z nasionkiem pyta Ciebie; kazdy ma najwyzej jedna doniczke
        bool PlantSpotFree(int x)
        {
            foreach (var o in Prop.All) if (!o.IsDisposed && Math.Abs(o.CX - x) < o.PixW / 2 + 24 * ScaleK) return false;
            return true;
        }

        bool FindPlantSpot(IPet p, out int x)
        {
            var wa = Screen.FromPoint(new Point(p.CX, Math.Max(0, p.Feet - 1))).WorkingArea;
            x = 0;
            for (int tries = 0; tries < 25; tries++)
            {
                x = tries == 0 ? p.CX + p.Facing * p.BodyWidth / 2 : p.CX + rnd.Next(-40 * tries, 40 * tries + 1);
                x = Math.Max(wa.Left + 30 * ScaleK, Math.Min(wa.Right - 30 * ScaleK, x));
                if (PlantSpotFree(x)) return true;
            }
            return false;
        }

        Gatunek LosujGatunek(IPet p)
        {
            var fav = Gatunek.Ulubiona(Atlas.Species(p));
            int r = rnd.Next(100);
            if (r < 5) return Gatunek.Po("paproc");
            if (fav != null && r < 55) return fav;
            var pool = Gatunek.Wszystkie.Where(g => g.Id != "paproc").ToArray();
            return pool[rnd.Next(pool.Length)];
        }

        bool TryPlant(IPet p, int now, List<IPet> all)
        {
            if (Have("nasiono") <= 0 || now - plantAt < 0 || !p.Free || p.Sleeping || !OnFloor(p) || Of(p).Id == "" || Of(p).Baby || HasPot(p)) return false;
            if (soulAway || Supporting || conv.Count != 0 || all.Any(SpeechBubble.Has) ||
                !AllowRequest(SoulOn, Talk, Quiet(), IsFullNow(), GlobalSpeechFree(now))) return false;
            int x;
            if (!FindPlantSpot(p, out x)) return false;
            var gat = LosujGatunek(p);
            plantAt = now + (NeedsFast ? 15000 : 30 * 60000);                             // pyta najwyzej co pol godziny
            MarkGlobalSpeech(now + 20000);
            p.FaceTo(Math.Sign(Cursor.Position.X - p.CX) == 0 ? p.Facing : Math.Sign(Cursor.Position.X - p.CX));
            if (!p.Play("ask")) p.Play("wait");
            EmoteBubble.Show(p, "seed");
            string text = new[] { "Mam nasionko " + gat.Dop + "! Mogę je tu posadzić?", "Posadzimy nasionko " + gat.Dop + "? To będzie moja roślinka.", "Mam nasionko " + gat.Dop + ". Mogę mieć swoją doniczkę?" }[rnd.Next(3)];
            if (gat.Id == "paproc") text = "Znalazłem rzadkie nasionko paproci! Podobno zakwita nocą… Posadzimy?".Replace("Znalazłem", Sex(p) == 2 ? "Znalazłam" : "Znalazłem");
            Social.Log("prosba: " + Of(p).Name + " pyta o posadzenie nasionka (" + gat.Id + ")");
            SpeechBubble.Show(p, text, false, new[] { "Posadź", "Nie teraz" }, ans =>
            {
                if (!p.Alive) return;
                if (ans == "Posadź")
                {
                    int x2 = x;
                    if (Have("nasiono") <= 0 || HasPot(p) || (!PlantSpotFree(x2) && !FindPlantSpot(p, out x2))) { EmoteBubble.Show(p, "?"); return; }
                    Take("nasiono", 1);
                    if (!p.Play("plant")) p.Bop();
                    EmoteBubble.Show(p, "heart");
                    Cheer(p, 0.1);
                    string owner = Of(p).Id;
                    int kolor = rnd.Next(100) < 30 ? 7 : rnd.Next(Plant.Kolory.Length), ozd = rnd.Next(100) < 25 ? -1 : rnd.Next(Plant.Ozdoby.Length);
                    Later(1500, () =>
                    {
                        var pl = PlaceProp("roślina", x2) as Plant;
                        if (pl == null) return;
                        pl.Gat = gat; pl.Owner = owner; pl.Kolor = kolor; pl.Ozdoba = ozd; pl.Redraw();
                        Social.Log("posadzil nasiono: " + Of(p).Name + " - " + pl.Opis);
                    });
                }
                else if (ans == "Nie teraz") plantAt = Environment.TickCount + (NeedsFast ? 60000 : 2 * 3600000);   // nie pyta przez 2 godziny
            });
            return true;
        }
    }
}
