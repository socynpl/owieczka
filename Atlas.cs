// Wspolny arkusz grafik: obrazek X.png i opis X.txt w zasobach, linia "nazwa x y w h ox oy".
// Wycinki sa w skali 2x, a (ox, oy) to polozenie wycinka w polu 1x. Jedna klasa dla wszystkich arkuszy tego formatu:
// lozka (N26, N33), balia i kapiel (N27, N28), meble i pozy przy meblach (N29, N30), doniczki i rosliny (N31, N32).
// Nowy arkusz = jedna linijka ponizej + wpis /resource w tools/build.ps1.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Owieczka
{
    class Atlas
    {
        public static readonly Atlas Lozko = new Atlas("lozko", true), Balia = new Atlas("balia", false), Meble = new Atlas("meble", true), Ogrod = new Atlas("ogrod", false);

        readonly string res; readonly bool hats;          // hats: pozy w czapce (w kapieli zwierzak ja zdejmuje)
        Bitmap bm; readonly Dictionary<string, float[]> c = new Dictionary<string, float[]>(); bool tried;
        readonly Dictionary<string, Bitmap> petCache = new Dictionary<string, Bitmap>();

        Atlas(string res, bool hats) { this.res = res; this.hats = hats; }

        void Load()
        {
            if (tried) return; tried = true;
            try
            {
                bm = Nakladki.Res(res + ".png");
                using (var rs = typeof(Atlas).Assembly.GetManifestResourceStream(res + ".txt"))
                    if (rs != null) using (var rd = new System.IO.StreamReader(rs))
                    {
                        string line;
                        while ((line = rd.ReadLine()) != null)
                        {
                            var s = line.Split(' ');
                            if (s.Length != 7) continue;
                            var v = new float[6];
                            for (int i = 0; i < 6; i++) v[i] = float.Parse(s[i + 1], System.Globalization.CultureInfo.InvariantCulture);
                            c[s[0]] = v;
                        }
                    }
            }
            catch { bm = null; }
        }

        public bool Has(string n) { Load(); return bm != null && c.ContainsKey(n); }
        public List<string> Names() { Load(); return new List<string>(c.Keys); }

        // rysunek w polu 1x rysowanym w skali 1
        public bool Draw(Graphics g, string n) { return Draw(g, n, 0, 0, 1); }

        // (fx, fy) = lewy gorny rog pola 1x w jednostkach rysowania, f = jednostki na piksel pola; flipW > 0: odbicie w poziomie w polu tej szerokosci
        public bool Draw(Graphics g, string n, float fx, float fy, float f, float flipW = 0)
        {
            if (!Has(n)) return false;
            var v = c[n];
            var st = g.Save();
            if (flipW > 0) { g.TranslateTransform(2 * fx + flipW * f, 0); g.ScaleTransform(-1, 1); }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(bm, new RectangleF(fx + v[4] * f, fy + v[5] * f, v[2] / 2f * f, v[3] / 2f * f), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
            g.Restore(st);
            return true;
        }

        // poza zwierzaka z arkusza, wyglad jak w zwyklej animacji: szalik w jego kolorze (rysunki maja turkusowy) i czapka, jesli ja nosi.
        // Maluch jest mniejszy, stopy w tym samym miejscu (oprocz poz juz narysowanych w skali malucha: babyArt).
        // flip: odbicie w poziomie w polu zwierzaka (88 x 101)
        public bool DrawPet(Graphics g, string n, IPet p, float fx, float fy, float f, bool flip = false, bool babyArt = false)
        {
            if (!Has(n)) return false;
            var xp = p as XmlPet;
            int sc = xp != null && xp.Def.HasScarf ? xp.Def.Scarf : 0;
            string kind = xp != null ? xp.Def.DisplayName : null;
            bool hat = hats && kind != null && PetLook.HasHat(kind);
            var v = c[n]; Bitmap im; string key = n + "|" + sc + (hat ? "|h|" + kind : "");
            int pad = hat ? HatPad : 0;                       // miejsce na czapke nad przycieta poza
            if (!petCache.TryGetValue(key, out im))
            {
                im = new Bitmap((int)v[2], (int)v[3] + pad, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var gg = Graphics.FromImage(im)) gg.DrawImage(bm, new Rectangle(0, pad, (int)v[2], (int)v[3]), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
                if (sc > 0) PetDef.RecolorScarf(im, sc);
                if (hat) PetLook.DrawHat(im, kind, PetFieldH);
                petCache[key] = im;
            }
            float s = !babyArt && xp != null && (xp.SizeMul < 1 || xp.Mode == "baby") ? 0.62f : 1f;
            var st = g.Save();
            if (flip) { g.TranslateTransform(2 * fx + 88 * f, 0); g.ScaleTransform(-1, 1); }
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float w = v[2] / 2f * f, h = v[3] / 2f * f, ph = pad / 2f * f;
            g.DrawImage(im, new RectangleF(fx + v[4] * f + w * (1 - s) / 2, fy + v[5] * f + h * (1 - s) - ph * s, w * s, (h + ph) * s));
            g.Restore(st);
            return true;
        }
        const int PetFieldH = 202, HatPad = 90;               // pole zwierzaka 101 px w skali 2x arkusza; zapas na czapke (2x)

        // test (--atlas-zrzut <folder>): pozy kazdego zwierzaka z arkuszy lozek, kapieli i mebli, bez czapki i w czapce
        public static void ZrzutPoz(string dir, List<IPet> pets)
        {
            System.IO.Directory.CreateDirectory(dir);
            foreach (var p in pets)
            {
                var xp = p as XmlPet; string sp = Species(p); if (xp == null || sp == null) continue;
                string kind = xp.Def.DisplayName; bool had = PetLook.HasHat(kind);
                var rows = new List<KeyValuePair<Atlas, string>>();
                foreach (var a in new[] { Lozko, Balia, Meble })
                {
                    int k = 0;
                    foreach (var n in a.Names()) if ((n.Contains("-" + sp + "-") || n.EndsWith("-" + sp)) && k < 6) { rows.Add(new KeyValuePair<Atlas, string>(a, n)); k++; }
                }
                using (var b = new Bitmap(130 * rows.Count, 260))
                using (var g = Graphics.FromImage(b))
                {
                    g.Clear(Color.White);
                    for (int h = 0; h < 2; h++)
                    {
                        PetLook.SetHat(kind, h == 1);
                        for (int i = 0; i < rows.Count; i++) rows[i].Key.DrawPet(g, rows[i].Value, p, i * 130 + 20, h * 130 + 10, 1);
                    }
                    b.Save(System.IO.Path.Combine(dir, sp + ".png"), System.Drawing.Imaging.ImageFormat.Png);
                }
                PetLook.SetHat(kind, had);
                Social.Log("atlas-zrzut: " + sp + " pozy " + rows.Count);
            }
        }

        // ktory zestaw rysunkow (rudka, mruczek, bela, tuptus) pasuje do zwierzaka; null = obcy zwierzak bez rysunkow
        public static string Species(IPet p)
        {
            string k = Life.Kind(p);
            if (k.IndexOf("Rudka", StringComparison.OrdinalIgnoreCase) >= 0) return "rudka";
            if (k.IndexOf("Mruczek", StringComparison.OrdinalIgnoreCase) >= 0) return "mruczek";
            if (k.IndexOf("Bela", StringComparison.OrdinalIgnoreCase) >= 0) return "bela";
            if (k.IndexOf("Tuptu", StringComparison.OrdinalIgnoreCase) >= 0) return "tuptus";
            return null;
        }
    }
}
