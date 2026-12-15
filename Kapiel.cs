// Arkusz balii (N27) i kapieli zwierzakow (N28): grafika/balia.png + balia.txt z tools/paczki_n27.py.
// Ten sam format co arkusz lozka: nazwa x y w h ox oy (arkusz 2x, przesuniecia w polu 1x).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Owieczka
{
    static class Baliowe
    {
        static Bitmap bm; static readonly Dictionary<string, float[]> c = new Dictionary<string, float[]>(); static bool tried;
        static void Load()
        {
            if (tried) return; tried = true;
            try
            {
                bm = Nakladki.Res("balia.png");
                using (var rs = typeof(Baliowe).Assembly.GetManifestResourceStream("balia.txt"))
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
        public static bool Has(string n) { Load(); return bm != null && c.ContainsKey(n); }
        static readonly Dictionary<string, Bitmap> scarfCache = new Dictionary<string, Bitmap>();
        // poza zwierzaka w kolorze jego szalika (rysunki kapieli maja szalik turkusowy)
        public static bool DrawPet(Graphics g, string n, IPet p, float fx, float fy, float f)
        {
            var xp = p as XmlPet; int sc = xp != null && xp.Def.HasScarf ? xp.Def.Scarf : 0;
            if (!Has(n)) return false;
            var v = c[n]; Bitmap im; string key = n + "|" + sc;
            float s = xp != null && (xp.SizeMul < 1 || xp.Mode == "baby") ? 0.62f : 1f;     // maluch: mniejsza poza, stopy w tym samym miejscu
            if (!scarfCache.TryGetValue(key, out im))
            {
                im = new Bitmap((int)v[2], (int)v[3], System.Drawing.Imaging.PixelFormat.Format32bppArgb);
                using (var gg = Graphics.FromImage(im)) gg.DrawImage(bm, new Rectangle(0, 0, im.Width, im.Height), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
                if (sc > 0) PetDef.RecolorScarf(im, sc);
                scarfCache[key] = im;
            }
            var ip = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            float w = v[2] / 2f * f, h = v[3] / 2f * f;
            g.DrawImage(im, new RectangleF(fx + v[4] * f + w * (1 - s) / 2, fy + v[5] * f + h * (1 - s), w * s, h * s));
            g.InterpolationMode = ip; g.PixelOffsetMode = po;
            return true;
        }
        // f = jednostki rysowania na piksel pola 1x; (fx, fy) = lewy gorny rog pola
        public static bool Draw(Graphics g, string n, float fx, float fy, float f)
        {
            if (!Has(n)) return false;
            var v = c[n];
            var im = g.InterpolationMode; var po = g.PixelOffsetMode;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(bm, new RectangleF(fx + v[4] * f, fy + v[5] * f, v[2] / 2f * f, v[3] / 2f * f), new RectangleF(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
            g.InterpolationMode = im; g.PixelOffsetMode = po;
            return true;
        }
    }
}
