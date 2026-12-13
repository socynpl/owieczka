// Rodzaje lampek i sznurow (kabli, girland) - rysowanie.
// Kazda lampka dostaje: punkt na kablu (x, y), kolor z zestawu, jasnosc 0..1 i skale s.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace Owieczka
{
    static class LightStyles
    {
        public static readonly string[] BulbNames = {
            "Klasyczne żaróweczki", "Retro duże (C9)", "Mini ledy", "Kulki", "Gwiazdki", "Serduszka", "Śnieżynki",
            "Sople", "Lampiony", "Bombki", "Świeczki", "Dzwoneczki", "Kryształki", "Kurtyna świetlna", "Cukierki" };

        public static readonly string[] WireNames = {
            "Zielony kabel", "Biały kabel", "Czarny kabel", "Miedziany drucik", "Girlanda świerkowa",
            "Lameta srebrna", "Lameta złota", "Koraliki", "Sznur pleciony", "Bez kabla" };

        public static readonly string[] GlowNames = { "Brak", "Słaba", "Delikatna", "Normalna", "Mocna", "Bardzo mocna" };
        static readonly float[] GlowMul = { 0, 0.4f, 0.7f, 1, 1.45f, 2 };
        public static int GlowIdx = 3;                 // sila poswiaty (wspolna dla wszystkich lampek)

        public static readonly string[] DensityNames = { "Bardzo rzadko", "Rzadko", "Normalnie", "Gęsto", "Bardzo gęsto" };
        public static readonly float[] Density = { 0.5f, 0.7f, 1, 1.4f, 2 };

        // Gotowe obrazki lampek ("naklejki"): rysowane raz dla danego rodzaju, koloru, jasnosci i skali,
        // potem tylko kopiowane. Punkt zaczepienia na kablu lezy w (Width/2, OriginY).
        public class Sprite { public Bitmap B; public int Ox, Oy; }
        static readonly Dictionary<string, Sprite> sprites = new Dictionary<string, Sprite>();

        public static int Variant(int type, int idx) { return type == 7 || type == 13 ? idx % 8 : 0; }

        public static Sprite GetSprite(int type, Color c, int q, float s, int variant, Color socket)
        {
            string key = type + "|" + c.ToArgb() + "|" + q + "|" + s.ToString("0.00") + "|" + variant + "|" + socket.ToArgb() + "|" + GlowIdx;
            Sprite sp;
            if (sprites.TryGetValue(key, out sp)) return sp;
            if (sprites.Count > 3000) { foreach (var v in sprites.Values) v.B.Dispose(); sprites.Clear(); }
            float gm = 0.7f + 0.3f * GlowMul[GlowIdx];
            int w = (int)Math.Ceiling(2 * 26 * s * gm) + 4, oy = (int)Math.Ceiling(24 * s * gm) + 2;
            int h = oy + (int)Math.Ceiling((Below(type) + 22 * gm) * s) + 2;
            var b = new Bitmap(w, h, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.Clear(Color.Transparent);
                DrawLight(g, type, w / 2f, oy, c, q / 6f, s, variant, socket);
            }
            sp = new Sprite { B = b, Ox = w / 2, Oy = oy };
            sprites[key] = sp;
            return sp;
        }

        // odstep lampek wzdluz kabla (px przy skali 1)
        public static float Spacing(int t)
        {
            switch (t)
            {
                case 1: return 34;
                case 2: return 11;
                case 4: case 5: case 6: case 9: case 11: return 28;
                case 7: return 14;
                case 8: return 30;
                case 13: return 16;
                case 14: return 30;
            }
            return 22;
        }

        // ile miejsca ponizej kabla zajmuje lampka (do wielkosci okna)
        public static float Below(int t)
        {
            switch (t)
            {
                case 1: return 34;
                case 7: return 42;
                case 13: return 64;
                case 8: case 10: return 30;
            }
            return 26;
        }

        static uint Hash(int a, int b)
        {
            uint h = (uint)(a * 73856093) ^ (uint)(b * 19349663);
            h ^= h >> 13; h *= 0x5bd1e995; h ^= h >> 15;
            return h;
        }

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        static readonly Color Night = Color.FromArgb(20, 20, 28);
        static Color Body(Color c, float level) { return Mix(Mix(c, Night, 0.62f), Mix(c, Color.White, 0.25f), level); }

        static void Glow(Graphics g, float cx, float cy, float rx, float ry, Color c, float level, int alpha)
        {
            if (level <= 0.15f || GlowIdx == 0) return;
            float m = GlowMul[GlowIdx], rm = 0.7f + 0.3f * m;
            rx *= rm; ry *= rm;
            alpha = (int)Math.Min(255, alpha * Math.Min(1.7f, m));
            using (var path = new GraphicsPath())
            {
                path.AddEllipse(cx - rx, cy - ry, 2 * rx, 2 * ry);
                using (var br = new PathGradientBrush(path))
                {
                    br.CenterColor = Color.FromArgb((int)(alpha * level), c);
                    br.SurroundColors = new[] { Color.FromArgb(0, c) };
                    g.FillPath(br, path);
                }
            }
        }

        static void Fill(Graphics g, Color c, GraphicsPath p) { using (var br = new SolidBrush(c)) g.FillPath(br, p); }
        static void Ell(Graphics g, Color c, float x, float y, float w, float h) { using (var br = new SolidBrush(c)) g.FillEllipse(br, x, y, w, h); }
        static void Rect(Graphics g, Color c, float x, float y, float w, float h) { using (var br = new SolidBrush(c)) g.FillRectangle(br, x, y, w, h); }
        static Color Shine(float level) { return Color.FromArgb((int)(70 + 140 * level), 255, 255, 255); }

        static GraphicsPath Star(float cx, float cy, float r, float ri, int n)
        {
            var pts = new PointF[n * 2];
            for (int i = 0; i < n * 2; i++)
            {
                double a = -Math.PI / 2 + i * Math.PI / n;
                float rr = i % 2 == 0 ? r : ri;
                pts[i] = new PointF(cx + (float)Math.Cos(a) * rr, cy + (float)Math.Sin(a) * rr);
            }
            var p = new GraphicsPath(); p.AddPolygon(pts); return p;
        }

        public static void DrawLight(Graphics g, int type, float x, float y, Color c, float level, float s, int idx, Color socket)
        {
            Color body = Body(c, level);
            switch (type)
            {
                default:   // klasyczne
                    {
                        float bw = 7 * s, bh = 10 * s, by = y + 3.5f * s;
                        Glow(g, x, by + bh / 2, 13 * s, 13 * s, c, level, 150);
                        Ell(g, body, x - bw / 2, by, bw, bh);
                        Ell(g, Shine(level), x - bw * 0.3f, by + bh * 0.18f, bw * 0.28f, bh * 0.3f);
                        Rect(g, socket, x - 2.2f * s, y, 4.4f * s, 4.5f * s);
                        break;
                    }
                case 1:   // retro C9: duza lza
                    {
                        float bw = 11 * s, by = y + 6 * s;
                        Glow(g, x, by + 9 * s, 22 * s, 22 * s, c, level, 170);
                        using (var p = new GraphicsPath())
                        {
                            p.AddArc(x - bw / 2, by, bw, bw, 180, 180);
                            p.AddBezier(x + bw / 2, by + bw / 2, x + bw / 2, by + bw, x + 2 * s, by + 17 * s, x, by + 20 * s);
                            p.AddBezier(x, by + 20 * s, x - 2 * s, by + 17 * s, x - bw / 2, by + bw, x - bw / 2, by + bw / 2);
                            Fill(g, body, p);
                        }
                        Ell(g, Shine(level), x - bw * 0.32f, by + 2 * s, bw * 0.25f, 7 * s);
                        Rect(g, socket, x - 3.6f * s, y, 7.2f * s, 7 * s);
                        using (var pen = new Pen(Color.FromArgb(70, 0, 0, 0), 1 * s))
                            for (int i = 1; i <= 2; i++) g.DrawLine(pen, x - 3.6f * s, y + i * 2.3f * s, x + 3.6f * s, y + i * 2.3f * s);
                        break;
                    }
                case 2:   // mini ledy: kropka na kablu
                    {
                        Glow(g, x, y + 1.5f * s, 8 * s, 8 * s, c, level, 190);
                        Ell(g, Mix(body, Color.White, level * 0.4f), x - 2.2f * s, y - 0.7f * s, 4.4f * s, 4.4f * s);
                        break;
                    }
                case 3:   // kulki
                    {
                        float r = 6 * s, cy = y + 4 * s + r;
                        Glow(g, x, cy, 16 * s, 16 * s, c, level, 160);
                        Ell(g, body, x - r, cy - r, 2 * r, 2 * r);
                        Ell(g, Shine(level), x - r * 0.55f, cy - r * 0.6f, r * 0.6f, r * 0.5f);
                        Rect(g, socket, x - 2 * s, y, 4 * s, 4.5f * s);
                        break;
                    }
                case 4:   // gwiazdki
                    {
                        float cy = y + 10 * s;
                        Glow(g, x, cy, 17 * s, 17 * s, c, level, 160);
                        using (var p = Star(x, cy, 8 * s, 3.4f * s, 5)) Fill(g, body, p);
                        using (var p = Star(x, cy, 3.2f * s, 1.4f * s, 5)) Fill(g, Shine(level), p);
                        using (var pen = new Pen(socket, 1 * s)) g.DrawLine(pen, x, y, x, cy - 7 * s);
                        break;
                    }
                case 5:   // serduszka
                    {
                        float w = 12 * s, top = y + 4 * s;
                        Glow(g, x, top + 6 * s, 16 * s, 16 * s, c, level, 160);
                        using (var p = new GraphicsPath())
                        {
                            p.AddArc(x - w / 2, top, w / 2, w / 2, 135, 225);
                            p.AddArc(x, top, w / 2, w / 2, 180, 225);
                            p.AddLine(x + w / 2 - 0.6f * s, top + w * 0.4f, x, top + w * 0.95f);
                            p.CloseFigure();
                            Fill(g, body, p);
                        }
                        Ell(g, Shine(level), x - w * 0.35f, top + 1.6f * s, 2.6f * s, 2.2f * s);
                        using (var pen = new Pen(socket, 1 * s)) g.DrawLine(pen, x, y, x, top + 2 * s);
                        break;
                    }
                case 6:   // snieyzynki
                    {
                        float cy = y + 10 * s, r = 8 * s;
                        Glow(g, x, cy, 16 * s, 16 * s, c, level, 130);
                        using (var pen = new Pen(Mix(body, Color.White, 0.3f), 1.6f * s) { StartCap = LineCap.Round, EndCap = LineCap.Round })
                            for (int i = 0; i < 6; i++)
                            {
                                double a = i * Math.PI / 3;
                                float ex = x + (float)Math.Cos(a) * r, ey = cy + (float)Math.Sin(a) * r;
                                g.DrawLine(pen, x, cy, ex, ey);
                                float mx = x + (float)Math.Cos(a) * r * 0.6f, my = cy + (float)Math.Sin(a) * r * 0.6f;
                                for (int k = -1; k <= 1; k += 2)
                                {
                                    double b = a + k * 0.7;
                                    g.DrawLine(pen, mx, my, mx + (float)Math.Cos(b) * 2.6f * s, my + (float)Math.Sin(b) * 2.6f * s);
                                }
                            }
                        using (var pen = new Pen(socket, 1 * s)) g.DrawLine(pen, x, y, x, cy - r);
                        break;
                    }
                case 7:   // sople
                    {
                        float len = (16 + Hash(idx, 7) % 20) * s, w = 4.2f * s;
                        Glow(g, x, y + len * 0.5f, 9 * s, len * 0.7f, c, level, 150);
                        using (var p = new GraphicsPath())
                        {
                            p.AddPolygon(new[] { new PointF(x - w / 2, y), new PointF(x + w / 2, y), new PointF(x + 0.4f * s, y + len), new PointF(x - 0.4f * s, y + len) });
                            Fill(g, Color.FromArgb(235, Mix(body, Color.White, 0.35f)), p);
                        }
                        using (var pen = new Pen(Shine(level), 1 * s)) g.DrawLine(pen, x - w / 4, y + 1 * s, x - 0.2f * s, y + len * 0.8f);
                        break;
                    }
                case 8:   // lampiony
                    {
                        float w = 11 * s, h = 14 * s, top = y + 5 * s;
                        Glow(g, x, top + h / 2, 19 * s, 19 * s, c, level, 160);
                        using (var p = new GraphicsPath()) { p.AddEllipse(x - w / 2, top, w, h); Fill(g, body, p); }
                        using (var pen = new Pen(Color.FromArgb(90, 0, 0, 0), 0.9f * s))
                        {
                            g.DrawArc(pen, x - w / 4, top, w / 2, h, 90, 180);
                            g.DrawArc(pen, x - w / 4, top, w / 2, h, -90, 180);
                        }
                        Rect(g, Color.FromArgb(255, 60, 30, 30), x - 3.5f * s, top - 1.2f * s, 7 * s, 2.4f * s);
                        Rect(g, Color.FromArgb(255, 60, 30, 30), x - 3.5f * s, top + h - 1.2f * s, 7 * s, 2.4f * s);
                        using (var pen = new Pen(Color.FromArgb(255, 200, 60, 50), 1 * s)) g.DrawLine(pen, x, top + h + 1, x, top + h + 6 * s);   // fredzel
                        using (var pen = new Pen(socket, 1 * s)) g.DrawLine(pen, x, y, x, top - 1);
                        break;
                    }
                case 9:   // bombki
                    {
                        float r = 7 * s, cy = y + 6 * s + r;
                        Glow(g, x, cy, 15 * s, 15 * s, c, level, 110);
                        Color b = Mix(Mix(c, Night, 0.35f), Mix(c, Color.White, 0.15f), level);
                        Ell(g, b, x - r, cy - r, 2 * r, 2 * r);
                        using (var pen = new Pen(Color.FromArgb(120, 255, 255, 255), 1 * s)) g.DrawArc(pen, x - r * 0.8f, cy - r * 0.2f, r * 1.6f, r * 0.7f, 0, 180);
                        Ell(g, Shine(level), x - r * 0.6f, cy - r * 0.65f, r * 0.55f, r * 0.45f);
                        Rect(g, Color.FromArgb(255, 220, 180, 70), x - 2.4f * s, y + 3.2f * s, 4.8f * s, 3.4f * s);
                        using (var pen = new Pen(Color.FromArgb(255, 200, 170, 80), 1 * s)) g.DrawLine(pen, x, y, x, y + 3.2f * s);
                        break;
                    }
                case 10:  // swieczki: stale kolory, plomyk drzy
                    {
                        float top = y + 9 * s, flick = 0.7f + 0.3f * level;
                        Glow(g, x, top - 3 * s, 14 * s, 16 * s, Color.FromArgb(255, 170, 60), level, 170);
                        Rect(g, Color.FromArgb(255, 245, 240, 228), x - 2.4f * s, top, 4.8f * s, 12 * s);
                        Rect(g, Color.FromArgb(255, 215, 205, 190), x + 0.8f * s, top, 1.6f * s, 12 * s);
                        Rect(g, Color.FromArgb(255, 200, 40, 50), x - 3.4f * s, top + 11 * s, 6.8f * s, 2.4f * s);
                        using (var p = new GraphicsPath())
                        {
                            float fh = 7 * s * flick;
                            p.AddBezier(x, top - fh - 1 * s, x + 3 * s, top - fh * 0.4f, x + 2.4f * s, top - 0.5f * s, x, top - 0.5f * s);
                            p.AddBezier(x, top - 0.5f * s, x - 2.4f * s, top - 0.5f * s, x - 3 * s, top - fh * 0.4f, x, top - fh - 1 * s);
                            Fill(g, Color.FromArgb(255, 255, (int)(150 + 80 * level), 60), p);
                        }
                        Ell(g, Color.FromArgb(255, 255, 250, 210), x - 1 * s, top - 3.5f * s, 2 * s, 3 * s);
                        using (var pen = new Pen(socket, 1.2f * s)) g.DrawLine(pen, x, y, x, top - 8 * s);
                        break;
                    }
                case 11:  // dzwoneczki: zlote, poswiata w kolorze zestawu
                    {
                        float top = y + 4 * s, w = 12 * s, h = 12 * s;
                        Glow(g, x, top + h / 2, 16 * s, 16 * s, c, level, 150);
                        Color gold = Mix(Color.FromArgb(150, 110, 30), Color.FromArgb(255, 220, 110), 0.4f + 0.6f * level);
                        using (var p = new GraphicsPath())
                        {
                            p.AddArc(x - w * 0.3f, top, w * 0.6f, w * 0.6f, 180, 180);
                            p.AddBezier(x + w * 0.3f, top + w * 0.3f, x + w * 0.3f, top + h * 0.7f, x + w / 2, top + h * 0.8f, x + w / 2, top + h);
                            p.AddLine(x + w / 2, top + h, x - w / 2, top + h);
                            p.AddBezier(x - w / 2, top + h, x - w / 2, top + h * 0.8f, x - w * 0.3f, top + h * 0.7f, x - w * 0.3f, top + w * 0.3f);
                            Fill(g, gold, p);
                        }
                        Ell(g, Mix(gold, Color.FromArgb(90, 60, 10), 0.6f), x - 1.8f * s, top + h - 1.2f * s, 3.6f * s, 3.6f * s);
                        Ell(g, Shine(level), x - w * 0.22f, top + 2 * s, 2.2f * s, 4 * s);
                        Rect(g, Color.FromArgb(255, 190, 30, 40), x - 3 * s, y, 6 * s, 2.6f * s);   // kokardka
                        break;
                    }
                case 12:  // krysztalki
                    {
                        float top = y + 3 * s, w = 9 * s, h = 16 * s;
                        Glow(g, x, top + h / 2, 14 * s, 18 * s, c, level, 150);
                        var pts = new[] { new PointF(x, top), new PointF(x + w / 2, top + h * 0.35f), new PointF(x, top + h), new PointF(x - w / 2, top + h * 0.35f) };
                        using (var p = new GraphicsPath()) { p.AddPolygon(pts); Fill(g, Mix(body, Color.White, 0.2f), p); }
                        using (var pen = new Pen(Color.FromArgb((int)(80 + 120 * level), 255, 255, 255), 0.8f * s))
                        {
                            g.DrawLine(pen, pts[1], pts[3]);
                            g.DrawLine(pen, pts[0], new PointF(x, top + h));
                        }
                        break;
                    }
                case 13:  // kurtyna: pionowy sznureczek z mini ledami
                    {
                        float len = (26 + Hash(idx, 13) % 34) * s;
                        using (var pen = new Pen(socket, 0.9f * s)) g.DrawLine(pen, x, y, x, y + len);
                        int n = Math.Max(2, (int)(len / (9 * s)));
                        for (int i = 1; i <= n; i++)
                        {
                            float yy = y + len * i / n;
                            Glow(g, x, yy, 6 * s, 6 * s, c, level, 190);
                            Ell(g, Mix(body, Color.White, level * 0.4f), x - 1.8f * s, yy - 1.8f * s, 3.6f * s, 3.6f * s);
                        }
                        break;
                    }
                case 14:  // cukierki
                    {
                        float cy = y + 8 * s, w = 10 * s, h = 7 * s;
                        Glow(g, x, cy, 16 * s, 12 * s, c, level, 140);
                        using (var p = new GraphicsPath())
                        {
                            p.AddPolygon(new[] { new PointF(x - w / 2, cy), new PointF(x - w / 2 - 4 * s, cy - 3.5f * s), new PointF(x - w / 2 - 4 * s, cy + 3.5f * s) });
                            p.AddPolygon(new[] { new PointF(x + w / 2, cy), new PointF(x + w / 2 + 4 * s, cy - 3.5f * s), new PointF(x + w / 2 + 4 * s, cy + 3.5f * s) });
                            Fill(g, Mix(body, Color.White, 0.25f), p);
                        }
                        Ell(g, body, x - w / 2, cy - h / 2, w, h);
                        using (var pen = new Pen(Color.FromArgb((int)(120 + 100 * level), 255, 255, 255), 1.4f * s))
                            for (int i = -1; i <= 1; i++) g.DrawLine(pen, x + i * 3 * s - 1.5f * s, cy + h / 2 - 1, x + i * 3 * s + 1.5f * s, cy - h / 2 + 1);
                        using (var pen = new Pen(socket, 1 * s)) g.DrawLine(pen, x, y, x, cy - h / 2);
                        break;
                    }
            }
        }

        public static Color SocketColor(int wire)
        {
            switch (wire)
            {
                case 1: return Color.FromArgb(255, 225, 225, 220);
                case 2: return Color.FromArgb(255, 30, 30, 34);
                case 3: return Color.FromArgb(255, 190, 120, 70);
                case 5: return Color.FromArgb(255, 200, 205, 215);
                case 6: return Color.FromArgb(255, 210, 170, 70);
                case 8: return Color.FromArgb(255, 200, 40, 50);
            }
            return Color.FromArgb(255, 34, 74, 44);
        }

        // Sznur wzdluz punktow pts (widoczne odcinki: vis[i] && vis[i-1]).
        public static void DrawWire(Graphics g, int wire, IList<PointF> pts, IList<bool> vis, float s)
        {
            if (wire == 9) return;
            Func<int, bool> seg = i => vis == null || (vis[i] && vis[i - 1]);
            Action<Pen> line = pen => { for (int i = 1; i < pts.Count; i++) if (seg(i)) g.DrawLine(pen, pts[i - 1], pts[i]); };
            switch (wire)
            {
                case 0: case 1: case 2:
                    using (var pen = new Pen(SocketColor(wire), Math.Max(1.2f, 1.7f * s))) line(pen);
                    break;
                case 3:
                    using (var pen = new Pen(Color.FromArgb(255, 190, 120, 70), Math.Max(0.8f, 0.9f * s))) line(pen);
                    break;
                case 4:   // girlanda swierkowa
                    {
                        using (var pen = new Pen(Color.FromArgb(255, 22, 64, 32), 7 * s) { StartCap = LineCap.Round, EndCap = LineCap.Round, LineJoin = LineJoin.Round }) line(pen);
                        var greens = new[] { Color.FromArgb(255, 30, 110, 50), Color.FromArgb(255, 46, 140, 62), Color.FromArgb(255, 20, 84, 40), Color.FromArgb(255, 70, 160, 84), Color.FromArgb(255, 36, 96, 54) };
                        Needles(g, pts, seg, s, greens, 7, 4.5f, 8.5f, 1.3f, 255, 4);
                        break;
                    }
                case 5: case 6:   // lameta
                    {
                        var cols = wire == 5
                            ? new[] { Color.FromArgb(255, 235, 238, 245), Color.FromArgb(255, 170, 180, 198), Color.FromArgb(255, 255, 255, 255), Color.FromArgb(255, 140, 150, 170) }
                            : new[] { Color.FromArgb(255, 255, 220, 110), Color.FromArgb(255, 210, 160, 50), Color.FromArgb(255, 255, 245, 190), Color.FromArgb(255, 170, 120, 30) };
                        using (var pen = new Pen(Color.FromArgb(160, cols[1]), 3 * s)) line(pen);
                        Needles(g, pts, seg, s, cols, 7, 3.5f, 8, 1.1f, 220, 5);
                        break;
                    }
                case 7:   // koraliki
                    {
                        var cols = new[] { Color.FromArgb(255, 200, 40, 50), Color.FromArgb(255, 240, 200, 80), Color.FromArgb(255, 250, 250, 250) };
                        using (var pen = new Pen(Color.FromArgb(255, 120, 100, 80), 0.8f * s)) line(pen);
                        float step = 6 * s, acc = 0; int n = 0;
                        for (int i = 1; i < pts.Count; i++)
                        {
                            float dx = pts[i].X - pts[i - 1].X, dy = pts[i].Y - pts[i - 1].Y, d = (float)Math.Sqrt(dx * dx + dy * dy);
                            while (acc <= d && d > 0)
                            {
                                float t = acc / d, bx = pts[i - 1].X + dx * t, by = pts[i - 1].Y + dy * t;
                                if (seg(i))
                                {
                                    Ell(g, cols[n % 3], bx - 2.4f * s, by - 2.4f * s, 4.8f * s, 4.8f * s);
                                    Ell(g, Color.FromArgb(170, 255, 255, 255), bx - 1.4f * s, by - 1.6f * s, 1.4f * s, 1.2f * s);
                                }
                                n++; acc += step;
                            }
                            acc -= d;
                        }
                        break;
                    }
                case 8:   // sznur pleciony czerwono-bialy
                    using (var pen = new Pen(Color.FromArgb(255, 200, 36, 48), 3.4f * s)) line(pen);
                    using (var pen = new Pen(Color.FromArgb(255, 250, 248, 240), 3.4f * s) { DashPattern = new[] { 0.9f, 0.9f } }) line(pen);
                    break;
            }
        }

        // krotkie "igielki" wzdluz sznura (girlanda, lameta)
        static void Needles(Graphics g, IList<PointF> pts, Func<int, bool> seg, float s, Color[] cols, int per, float lmin, float lmax, float width, int alpha, int salt)
        {
            for (int i = 1; i < pts.Count; i++)
            {
                if (!seg(i)) continue;
                for (int k = 0; k < per; k++)
                {
                    uint h = Hash(i * 31 + k, salt);
                    float t = (h & 0xFF) / 255f;
                    float bx = pts[i - 1].X + (pts[i].X - pts[i - 1].X) * t, by = pts[i - 1].Y + (pts[i].Y - pts[i - 1].Y) * t;
                    double a = ((h >> 8) & 0x3FF) / 1023.0 * Math.PI * 2;
                    float len = (lmin + ((h >> 18) & 0x3F) / 63f * (lmax - lmin)) * s;
                    using (var pen = new Pen(Color.FromArgb(alpha, cols[(int)((h >> 24) % (uint)cols.Length)]), width * s))
                        g.DrawLine(pen, bx, by, bx + (float)Math.Cos(a) * len, by + (float)Math.Sin(a) * len);
                }
            }
        }
    }
}
