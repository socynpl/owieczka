// Warstwy lap (przytulanie, masaz): rysowane w osobnym oknie nad partnerem, zgrane z klatka zwierzaka.
// Arkusz: grafika/nakladki.png + nakladki.txt (tools/paczki_n.py): zwierzak klatka x y w h ox oy
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Windows.Forms;

namespace Owieczka
{
    static class Nakladki
    {
        static Bitmap atlas; static readonly Dictionary<string, int[]> map = new Dictionary<string, int[]>(); static bool tried;
        static readonly Dictionary<XmlPet, Okno> okna = new Dictionary<XmlPet, Okno>();
        static readonly Dictionary<string, Bitmap> cache = new Dictionary<string, Bitmap>();
        static readonly Dictionary<XmlPet, string> files = new Dictionary<XmlPet, string>();

        // obrazek z zasobow jako niezalezna kopia 32bpp (nie trzyma strumienia; GDI+ przy zamknietym zrodle zglasza "Brak pamieci")
        public static Bitmap Res(string name)
        {
            using (var rs = typeof(Nakladki).Assembly.GetManifestResourceStream(name))
            {
                if (rs == null) return null;
                using (var src = new Bitmap(rs))
                {
                    var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppPArgb);
                    using (var g = Graphics.FromImage(b)) { g.CompositingMode = CompositingMode.SourceCopy; g.DrawImage(src, 0, 0, src.Width, src.Height); }
                    return b;
                }
            }
        }

        static void Load()
        {
            if (tried) return; tried = true;
            try
            {
                var asm = typeof(Nakladki).Assembly;
                atlas = Res("nakladki.png");
                using (var rs = asm.GetManifestResourceStream("nakladki.txt"))
                    if (rs != null) using (var rd = new System.IO.StreamReader(rs))
                    {
                        string line;
                        while ((line = rd.ReadLine()) != null)
                        {
                            var t = line.Split(' ');
                            if (t.Length != 8) continue;
                            var v = new int[6]; for (int i = 0; i < 6; i++) v[i] = int.Parse(t[i + 2]);
                            map[t[0] + "|" + t[1]] = v;
                        }
                    }
            }
            catch { atlas = null; }
        }

        class Okno : AlphaForm
        {
            public Okno() { CacheBitmap = true; Text = "łapki"; }
            protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }   // przepuszcza klikniecia
            protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
            public void Put(Bitmap b, int x, int y) { if (!Visible) { if (PelnyEkran.Ukrywa(new Rectangle(x, y, b.Width, b.Height))) return; Show(); } Draw(b, 255, x, y); }
            public int Ticks;
        }

        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        public static void Update(XmlPet p, int frameIdx, bool flip, int x, int y, double scale)
        {
            try { UpdateCore(p, frameIdx, flip, x, y, scale); }
            catch (Exception ex)
            {
                // lapki sa tylko ozdoba: blad rysowania nie moze zatrzymac programu
                Okno o; if (okna.TryGetValue(p, out o)) Hide(o);
                if (!reported) { reported = true; Social.Log("nakladki: blad rysowania lapek: " + ex.Message); }
            }
        }
        static bool reported;
        static void UpdateCore(XmlPet p, int frameIdx, bool flip, int x, int y, double scale)
        {
            Load();
            Okno o;
            okna.TryGetValue(p, out o);
            if (atlas == null || frameIdx < 0) { Hide(o); return; }
            string file;
            if (!files.TryGetValue(p, out file))
            {
                Rectangle c; int fi; bool fl;
                p.CellInfo(out c, out fi, out fl, out file);
                files[p] = file;
                p.FormClosed += (s, e) => { Okno w; if (okna.TryGetValue(p, out w)) { okna.Remove(p); w.Close(); } files.Remove(p); };
            }
            int[] v;
            if (!map.TryGetValue(file + "|" + frameIdx, out v)) { Hide(o); return; }
            string key = file + "|" + frameIdx + "|" + scale.ToString(System.Globalization.CultureInfo.InvariantCulture) + "|" + (flip ? 1 : 0);
            Bitmap b;
            if (!cache.TryGetValue(key, out b))
            {
                int w = Math.Max(1, (int)Math.Round(v[2] * scale)), h = Math.Max(1, (int)Math.Round(v[3] * scale));
                b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    if (flip) { g.TranslateTransform(w, 0); g.ScaleTransform(-1, 1); }
                    g.DrawImage(atlas, new Rectangle(0, 0, w, h), new Rectangle(v[0], v[1], v[2], v[3]), GraphicsUnit.Pixel);
                }
                cache[key] = b;
            }
            int cw = (int)Math.Round(88 * scale);
            int ox = (int)Math.Round(v[4] * scale), oy = (int)Math.Round(v[5] * scale);
            int px = flip ? x + cw - ox - b.Width : x + ox;
            if (o == null || o.IsDisposed) { o = new Okno(); okna[p] = o; }
            o.Put(b, px, y + oy);
            if (o.Ticks++ % 8 == 0) SetWindowPos(o.Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);      // nad wszystkimi zwierzakami
        }

        static void Hide(Okno o) { if (o != null && !o.IsDisposed && o.Visible) o.Hide(); }
    }
}
