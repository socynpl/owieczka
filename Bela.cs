// Bela - nowy wyglad owieczki (pikselowy chibi, siatka 44x36).
// Te same nazwy poz co w starej grafice (Sprites.Names), wiec zachowanie owieczki sie nie zmienia.
// Obrazek ma ten sam rozmiar co stary (28k x 24k px), a linia kopytek lezy na dolnej krawedzi.
using System;
using System.Drawing;
using System.Drawing.Imaging;

namespace Owieczka
{
    static class Bela
    {
        const int W = 44, H = 36, BottomRow = 34;   // BottomRow = obrys pod kopytkami

        static void Px(char[,] g, int x, int y, char c)
        {
            if (x >= 0 && y >= 0 && x < W && y < H) g[x, y] = c;
        }

        static void Disc(char[,] g, double cx, double cy, double rx, double ry, char c, string only)
        {
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    double a = (x + 0.5 - cx) / rx, b = (y + 0.5 - cy) / ry;
                    if (a * a + b * b > 1) continue;
                    if (only != null && only.IndexOf(g[x, y]) < 0) continue;
                    g[x, y] = c;
                }
        }

        static void Stamp(char[,] g, int ox, int oy, string[] rows, bool onlyEmpty)
        {
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                {
                    char c = rows[y][x];
                    if (c == '.' || c == ' ') continue;
                    int px = ox + x, py = oy + y;
                    if (px < 0 || py < 0 || px >= W || py >= H) continue;
                    if (onlyEmpty && g[px, py] != '.') continue;
                    g[px, py] = c;
                }
        }

        static char[,] Build(string name)
        {
            // parametry pozy
            int bodyDy = 0, headY = 14;
            char legs = 'S', eyes = 'o';
            bool mouth = false;
            string over = "";
            switch (name)
            {
                case "blink": eyes = 'c'; break;
                case "walkA": legs = 'A'; break;
                case "walkB": legs = 'B'; headY = 15; break;
                case "runA": legs = 'R'; break;
                case "runB": legs = 'Q'; bodyDy = -1; headY = 12; break;
                case "grazeA": headY = 23; eyes = 'c'; over = "grass"; break;
                case "grazeB": headY = 23; eyes = 'c'; mouth = true; over = "grass"; break;
                case "lie": bodyDy = 4; headY = 19; legs = 'N'; break;
                case "lieBlink": bodyDy = 4; headY = 19; legs = 'N'; eyes = 'c'; break;
                case "sleep1": bodyDy = 4; headY = 20; legs = 'N'; eyes = 'c'; over = "z1"; break;
                case "sleep2": bodyDy = 4; headY = 20; legs = 'N'; eyes = 'c'; over = "z2"; break;
                case "fall": legs = 'F'; eyes = 'w'; headY = 12; break;
                case "jump": legs = 'T'; headY = 12; break;
                case "happy": legs = 'T'; headY = 12; eyes = 'h'; over = "heart"; break;
                case "dragA": legs = 'D'; eyes = 'w'; break;
                case "dragB": legs = 'E'; eyes = 'w'; break;
            }

            var g = new char[W, H];
            for (int y = 0; y < H; y++) for (int x = 0; x < W; x++) g[x, y] = '.';

            // nozki (za welna)
            if (legs != 'N')
            {
                int[] xs = { 10, 15, 24, 29 };
                int bottom = legs == 'R' || legs == 'F' ? 32 : legs == 'Q' ? 31 : legs == 'T' ? 30 : 33;
                for (int i = 0; i < 4; i++)
                {
                    bool back = i < 2;
                    for (int y = 25 + bodyDy; y <= bottom; y++)
                    {
                        int dx = 0;
                        switch (legs)
                        {
                            case 'A': if (y > 29) dx = (i == 0 || i == 3) ? 1 : -1; break;
                            case 'B': if (y > 29) dx = (i == 0 || i == 3) ? -1 : 1; break;
                            case 'R':
                            case 'F': if (y >= 29) dx = back ? -(y - 28) : (y - 28); break;
                            case 'Q':
                            case 'T': if (y >= 29) dx = back ? 1 : -1; break;
                            case 'D': if (y >= 31) dx = 1; break;
                            case 'E': if (y >= 31) dx = -1; break;
                        }
                        for (int k = 0; k < 3; k++) Px(g, xs[i] + k + dx, y, y == bottom ? 'h' : 'L');
                    }
                }
            }

            // welna: chmurka z kolek
            double[][] puffs = {
                new[] { 13.0, 19, 7, 6.5 }, new[] { 20.0, 16, 7, 6.5 }, new[] { 27.0, 17, 7, 6.5 }, new[] { 32.0, 21, 5.5, 5.5 },
                new[] { 10.0, 23, 5.5, 5 }, new[] { 17.0, 24, 7, 5 }, new[] { 26.0, 24, 7, 5 }, new[] { 31.0, 25, 5, 4 } };
            foreach (var p in puffs) Disc(g, p[0], p[1] + bodyDy, p[2], p[3], 'W', null);
            // cien od spodu
            var s = (char[,])g.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (g[x, y] != 'W' || y <= 18 + bodyDy) continue;
                    int below = 0;
                    for (int d = 1; d <= 3; d++) if (y + d < H && g[x, y + d] == 'W') below++;
                    if (below < 2) s[x, y] = 'S';
                }
            g = s;
            for (int i = 0; i < 4; i++)                       // polysk na gornych kolkach
                Disc(g, puffs[i][0] - 2, puffs[i][1] - 3 + bodyDy, puffs[i][2] * 0.35, puffs[i][3] * 0.25, 'w', "W");
            int[,] curls = { { 11, 21 }, { 16, 19 }, { 22, 20 }, { 19, 26 }, { 25, 22 }, { 14, 25 }, { 28, 26 }, { 30, 22 } };
            for (int i = 0; i < curls.GetLength(0); i++)
            {
                int cx = curls[i, 0], cy = curls[i, 1] + bodyDy;
                if (cy >= 0 && cy < H && g[cx, cy] == 'W') { Px(g, cx, cy, 'S'); Px(g, cx + 1, cy - 1, 'S'); }
            }

            // glowa
            int hx = 33, hy = headY;
            Disc(g, hx, hy, 7, 6.5, 'F', null);
            Disc(g, hx - 1, hy - 6, 4, 2.6, 'W', null);       // welniana grzywka
            Disc(g, hx + 2, hy - 6, 3, 2.3, 'W', null);
            Disc(g, hx - 1, hy - 6.5, 1.6, 0.9, 'w', "W");
            foreach (int ex in new[] { hx - 7, hx + 6 })       // uszy
            {
                Disc(g, ex, hy, 2.4, 1.6, 'F', null);
                Disc(g, ex, hy, 1.2, 0.8, 'P', null);
            }

            // oczy (na ciemnym pyszczku jasne obwodki)
            foreach (int ex in new[] { hx - 3, hx + 3 })
            {
                switch (eyes)
                {
                    case 'o':
                    case 'w':
                        for (int y = hy - 2; y <= hy + 2; y++)
                            for (int x = ex - 2; x <= ex + 1; x++) Px(g, x, y, 'e');
                        if (eyes == 'o')
                        {
                            Px(g, ex - 2, hy - 2, 'F'); Px(g, ex + 1, hy - 2, 'F'); Px(g, ex - 2, hy + 2, 'F'); Px(g, ex + 1, hy + 2, 'F');
                            for (int y = hy - 1; y <= hy + 1; y++) { Px(g, ex - 1, y, 'K'); Px(g, ex, y, 'K'); }
                            Px(g, ex - 1, hy - 1, 'E');
                        }
                        else { Px(g, ex - 1, hy, 'K'); Px(g, ex - 1, hy + 1, 'K'); }   // wystraszona: mala zrenica
                        break;
                    case 'c':
                        Px(g, ex - 2, hy, 'e'); Px(g, ex - 1, hy + 1, 'e'); Px(g, ex, hy + 1, 'e'); Px(g, ex + 1, hy, 'e');
                        break;
                    case 'h':
                        Px(g, ex - 2, hy + 1, 'e'); Px(g, ex - 1, hy, 'e'); Px(g, ex, hy, 'e'); Px(g, ex + 1, hy + 1, 'e');
                        break;
                }
            }
            Px(g, hx - 5, hy + 2, 'P'); Px(g, hx - 6, hy + 2, 'P');   // policzki
            Px(g, hx + 5, hy + 2, 'P'); Px(g, hx + 6, hy + 2, 'P');
            Px(g, hx, hy + 2, 'N');                                   // nosek i pyszczek
            Px(g, hx - 1, hy + 3, 'm'); Px(g, hx + 1, hy + 3, 'm');
            if (mouth) Px(g, hx, hy + 4, 'P');                        // przezuwa

            // obrozka z dzwoneczkiem
            for (int x = hx - 5; x < hx + 5; x++) Px(g, x, hy + 6, 'R');
            Disc(g, hx, hy + 8, 1.6, 1.6, 'Y', null);
            Px(g, hx, hy + 9, 'K');

            // czapka Mikolaja (z obrysem)
            if (PetLook.HasHat("Owieczka"))
                Stamp(g, hx - 6, hy - 11, new[] {
                    "II.........",
                    "IIXX.......",
                    "..XXXX.....",
                    "...XXXXXX..",
                    "..XXXXXXXX.",
                    "IIIIIIIIIII",
                    ".IIIIIIIII." }, false);

            // obrys
            s = (char[,])g.Clone();
            for (int y = 0; y < H; y++)
                for (int x = 0; x < W; x++)
                {
                    if (g[x, y] != '.') continue;
                    if ((x > 0 && g[x - 1, y] != '.') || (x < W - 1 && g[x + 1, y] != '.') ||
                        (y > 0 && g[x, y - 1] != '.') || (y < H - 1 && g[x, y + 1] != '.'))
                        s[x, y] = 'O';
                }
            g = s;

            // dodatki (bez obrysu)
            string[] z = { "ZZZZ", "..Z.", ".Z..", "ZZZZ" };
            switch (over)
            {
                case "z1": Stamp(g, 37, 2, z, false); break;
                case "z2": Stamp(g, 39, 0, z, false); break;
                case "heart": Stamp(g, 38, 0, new[] { ".H.H.", "HHHHH", "HHHHH", ".HHH.", "..H.." }, false); break;
                case "grass": Stamp(g, 38, 30, new[] { "..V.V.", ".V.VV.", "VV.VVV", "VVVVVV", "VVVVVV" }, true); break;
            }
            return g;
        }

        static Color ColorOf(char c)
        {
            switch (c)
            {
                case 'W': return Color.FromArgb(250, 248, 244);   // welna
                case 'w': return Color.FromArgb(255, 255, 255);   // polysk
                case 'S': return Color.FromArgb(212, 206, 214);   // cien welny
                case 'F':
                case 'L': return Color.FromArgb(70, 58, 72);      // pyszczek, nozki
                case 'h': return Color.FromArgb(52, 40, 48);      // kopytka
                case 'P': return Color.FromArgb(244, 150, 170);   // uszy, policzki
                case 'K': return Color.FromArgb(30, 24, 36);
                case 'E': return Color.FromArgb(255, 255, 255);
                case 'e': return Color.FromArgb(236, 232, 236);   // bialka / jasne kreski
                case 'N': return Color.FromArgb(150, 96, 110);    // nosek
                case 'm': return Color.FromArgb(200, 150, 165);   // pyszczek
                case 'R': return Color.FromArgb(214, 48, 72);     // obrozka
                case 'Y': return Color.FromArgb(250, 200, 60);    // dzwoneczek
                case 'X': return Color.FromArgb(214, 34, 46);     // czapka
                case 'I': return Color.FromArgb(255, 255, 255);   // futerko czapki
                case 'O': return Color.FromArgb(44, 34, 52);      // obrys
                case 'Z': return Color.FromArgb(90, 130, 230);
                case 'H': return Color.FromArgb(232, 52, 78);
                case 'V': return Color.FromArgb(76, 175, 80);
            }
            return Color.Empty;
        }

        // Obrazek o rozmiarze starej owieczki (28k x 24k), piksele siatki 44x36 skalowane ulamkowo.
        public static Bitmap Render(string name, int k, bool mirror, Color bg)
        {
            var g = Build(name);
            int bw = Sprites.W * k, bh = Sprites.H * k;
            double sc = k * (double)Sprites.W / W;
            var bmp = new Bitmap(bw, bh, PixelFormat.Format32bppArgb);
            using (var gr = Graphics.FromImage(bmp))
            {
                gr.Clear(bg);
                for (int y = 0; y <= BottomRow; y++)
                {
                    int y0 = bh - (int)Math.Round((BottomRow + 1 - y) * sc), y1 = bh - (int)Math.Round((BottomRow - y) * sc);
                    if (y1 <= 0) continue;
                    y0 = Math.Max(0, y0);
                    for (int x = 0; x < W; x++)
                    {
                        char c = g[x, y];
                        if (c == '.') continue;
                        int gx = mirror ? W - 1 - x : x;
                        int x0 = (int)Math.Round(gx * sc), x1 = (int)Math.Round((gx + 1) * sc);
                        using (var br = new SolidBrush(ColorOf(c)))
                            gr.FillRectangle(br, x0, y0, x1 - x0, y1 - y0);
                    }
                }
            }
            return bmp;
        }
    }
}
