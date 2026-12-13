// Wyglad zwierzakow: czapki Mikolaja (dla kazdego gatunku osobno) i ustawienia sterownika zwierzakow.
// Czapka dla zwierzakow z XML jest dorysowywana na kazdej klatce: szukamy czubka glowy po kanale alfa.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Owieczka
{
    static class PetLook
    {
        public static readonly HashSet<string> Hats = new HashSet<string>();
        public static bool ControllerShown;
        public static Point ControllerPos = new Point(int.MinValue, 0);

        public static bool HasHat(string kind) { return Hats.Contains(kind); }

        // gatunki, ktore NIE pojawiaja sie same przy uruchomieniu (mozna je dodac recznie)
        public static readonly HashSet<string> Temporary = new HashSet<string>();
        public static bool IsPermanent(string kind) { return !Temporary.Contains(kind); }
        public static void SetPermanent(string kind, bool on) { if (on) Temporary.Remove(kind); else Temporary.Add(kind); }

        public static void SetHat(string kind, bool on) { if (on) Hats.Add(kind); else Hats.Remove(kind); }

        // dorysuj czapke na klatce (obrazek w orientacji z atlasu, przed ewentualnym odbiciem)
        public static void DrawHat(Bitmap b)
        {
            int w = b.Width, h = b.Height;
            if (w < 12 || h < 12) return;
            var bd = b.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new byte[bd.Stride * h];
            Marshal.Copy(bd.Scan0, px, 0, px.Length);
            int stride = bd.Stride;
            b.UnlockBits(bd);
            Func<int, int, bool> solid = (x, y) => px[y * stride + x * 4 + 3] > 110;

            int top = -1;
            for (int y = 0; y < h && top < 0; y++)
            {
                int n = 0;
                for (int x = 0; x < w; x++) if (solid(x, y)) n++;
                if (n >= 2) top = y;
            }
            if (top < 0 || top > h * 0.6) return;
            int band = Math.Max(2, (int)(h * 0.12));
            int minX = w, maxX = -1;
            for (int y = top; y < Math.Min(h, top + band); y++)
                for (int x = 0; x < w; x++) if (solid(x, y)) { if (x < minX) minX = x; if (x > maxX) maxX = x; }
            if (maxX < 0) return;
            int ry = Math.Min(h - 1, top + (int)(h * 0.2)), m2 = w, M2 = -1;
            for (int x = 0; x < w; x++) if (solid(x, ry)) { if (x < m2) m2 = x; if (x > M2) M2 = x; }
            float span = maxX - minX, head = M2 > m2 ? M2 - m2 : span;
            float cx = (minX + maxX) / 2f;
            float hatW = Math.Max(w * 0.22f, Math.Min(w * 0.5f, Math.Max(span, head * 0.8f) * 0.9f));
            float brimY = top + h * 0.10f;
            float hatH = Math.Min(hatW * 0.95f, brimY - 1);
            if (hatH < hatW * 0.6f) { brimY = top + h * 0.15f; hatH = Math.Min(hatW * 0.95f, brimY - 1); }
            if (hatH < 4) return;

            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.CompositingMode = CompositingMode.SourceOver;
                float lw = Math.Max(1f, w / 80f);
                var tip = new PointF(cx - hatW * 0.55f, brimY - hatH * 0.78f);
                using (var cone = new GraphicsPath())
                {
                    cone.AddBezier(new PointF(cx - hatW * 0.48f, brimY), new PointF(cx - hatW * 0.45f, brimY - hatH * 0.6f),
                        new PointF(cx - hatW * 0.35f, brimY - hatH * 0.95f), tip);
                    cone.AddBezier(tip, new PointF(cx - hatW * 0.05f, brimY - hatH * 1.1f),
                        new PointF(cx + hatW * 0.45f, brimY - hatH * 0.7f), new PointF(cx + hatW * 0.5f, brimY));
                    cone.CloseFigure();
                    using (var br = new LinearGradientBrush(new PointF(cx - hatW / 2, 0), new PointF(cx + hatW / 2, 0),
                        Color.FromArgb(255, 236, 46, 52), Color.FromArgb(255, 168, 18, 34)))
                        g.FillPath(br, cone);
                    using (var pen = new Pen(Color.FromArgb(255, 90, 16, 26), lw)) g.DrawPath(pen, cone);
                }
                var brim = new RectangleF(cx - hatW * 0.6f, brimY - hatW * 0.13f, hatW * 1.2f, hatW * 0.27f);
                using (var path = new GraphicsPath())
                {
                    float r = brim.Height / 2;
                    path.AddArc(brim.Left, brim.Top, r * 2, r * 2, 90, 180);
                    path.AddArc(brim.Right - r * 2, brim.Top, r * 2, r * 2, 270, 180);
                    path.CloseFigure();
                    using (var br = new LinearGradientBrush(brim, Color.White, Color.FromArgb(255, 214, 218, 228), 90f)) g.FillPath(br, path);
                    using (var pen = new Pen(Color.FromArgb(255, 120, 120, 136), lw)) g.DrawPath(pen, path);
                }
                float pr = Math.Max(2f, hatW * 0.13f);
                using (var br = new SolidBrush(Color.White)) g.FillEllipse(br, tip.X - pr, tip.Y - pr, pr * 2, pr * 2);
                using (var pen = new Pen(Color.FromArgb(255, 120, 120, 136), lw)) g.DrawEllipse(pen, tip.X - pr, tip.Y - pr, pr * 2, pr * 2);
            }
        }
    }
}
