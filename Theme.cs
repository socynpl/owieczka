// Wyglad okien programu: obecny (ciemny, nowoczesny) albo stylizowany na Windows XP
// (Luna: niebieski, oliwkowy, srebrny). Sterowniki pytaja tu o kolory i rysowanie przyciskow.

using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace Owieczka
{
    static class Theme
    {
        public static int Style;            // 0 obecny, 1 XP niebieski, 2 XP oliwkowy, 3 XP srebrny
        public static readonly string[] Names = { "Obecny (ciemny)", "Windows XP – niebieski", "Windows XP – oliwkowy", "Windows XP – srebrny" };
        public static event Action Changed;
        public static bool XP { get { return Style > 0; } }

        public static void Set(int s)
        {
            Style = Math.Max(0, Math.Min(Names.Length - 1, s));
            // menu (w zasobniku i po kliknieciu zwierzaka) rysuje wspolny renderer
            ToolStripManager.Renderer = XP ? (ToolStripRenderer)new XpMenuRenderer() : new ToolStripProfessionalRenderer();
            if (Changed != null) Changed();
        }

        static Color C(int rgb) { return Color.FromArgb(255, (rgb >> 16) & 255, (rgb >> 8) & 255, rgb & 255); }

        // ------------------------------------------------- kolory XP
        public static Color Face { get { return Style == 3 ? C(0xE0DFE3) : C(0xECE9D8); } }
        public static Color Text { get { return C(0x000000); } }
        public static Color Dim { get { return Style == 1 ? C(0x0046D5) : Style == 2 ? C(0x5A6E2E) : C(0x3E3D57); } }   // jak napisy ramek grup w XP
        public static Color Disabled { get { return C(0xACA899); } }
        static Color Frame { get { return Style == 1 ? C(0x0831D9) : Style == 2 ? C(0x8BA169) : C(0xA7A6BA); } }
        static Color BtnBorder { get { return Style == 2 ? C(0x37481E) : C(0x003C74); } }
        static Color[] TitleStops
        {
            get
            {
                if (Style == 2) return new[] { C(0xCCD9AD), C(0xA8BE83), C(0x94AB6F), C(0x8BA169), C(0x7E9658) };
                if (Style == 3) return new[] { C(0xFFFFFF), C(0xE3E3EB), C(0xCFCFDC), C(0xBDBDCE), C(0xA9A9BE) };
                return new[] { C(0x3D95FF), C(0x0A61F4), C(0x0058EE), C(0x0661F6), C(0x0047D0) };
            }
        }
        static Color TitleText { get { return Style == 3 ? C(0x1C1C2A) : Color.White; } }

        public static string FontName { get { return XP ? "Tahoma" : "Segoe UI"; } }

        public const float TitleH = 30;     // wysokosc paska tytulu (w jednostkach sterownika)

        // ksztalt okna: XP ma zaokraglone tylko gorne rogi
        public static Region WindowRegion(int w, int h, float u)
        {
            using (var p = new GraphicsPath())
            {
                float d = 16 * u;
                p.AddArc(0, 0, d, d, 180, 90);
                p.AddArc(w - d, 0, d, d, 270, 90);
                p.AddLine(w, d / 2, w, h);
                p.AddLine(w, h, 0, h);
                p.CloseFigure();
                return new Region(p);
            }
        }

        // ramka i pasek tytulu okna XP; ikona rysuje sie sama (wolajacy rysuje ja potem)
        public static void DrawWindow(Graphics g, int w, int h, float u, string title, float titleX, RectangleF close, bool closeHover, bool closePressed)
        {
            float th = TitleH * u, bw = 3 * u;
            var stops = TitleStops;
            var tr = new RectangleF(0, 0, w, th + 1);
            using (var br = new LinearGradientBrush(tr, stops[0], stops[4], 90f))
            {
                var cb = new ColorBlend { Colors = stops, Positions = new[] { 0f, 0.12f, 0.45f, 0.85f, 1f } };
                br.InterpolationColors = cb;
                g.FillRectangle(br, tr);
            }
            // jasna linia u gory paska
            using (var pen = new Pen(Color.FromArgb(110, 255, 255, 255), 1)) g.DrawLine(pen, 6 * u, 1, w - 6 * u, 1);
            // ramka po bokach i na dole w kolorze paska
            using (var br = new SolidBrush(stops[3]))
            {
                g.FillRectangle(br, 0, th, bw, h - th);
                g.FillRectangle(br, w - bw, th, bw, h - th);
                g.FillRectangle(br, 0, h - bw, w, bw);
            }
            using (var pen = new Pen(Frame, 1)) { g.DrawLine(pen, 0, th, 0, h - 1); g.DrawLine(pen, w - 1, th, w - 1, h - 1); g.DrawLine(pen, 0, h - 1, w - 1, h - 1); }
            using (var pen = new Pen(Color.FromArgb(90, 0, 0, 0), 1)) g.DrawRectangle(pen, bw, th, w - 2 * bw - 1, h - th - bw - 1);

            // tytul z cieniem
            using (var f = new Font("Trebuchet MS", 10f * u, FontStyle.Bold))
            using (var sf = new StringFormat { LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                var r = new RectangleF(titleX, 0, w - titleX - 40 * u, th);
                if (Style != 3) using (var sh = new SolidBrush(Color.FromArgb(150, 0, 0, 40))) g.DrawString(title, f, sh, new RectangleF(r.X + 1.2f * u, r.Y + 1.2f * u, r.Width, r.Height), sf);
                using (var br = new SolidBrush(TitleText)) g.DrawString(title, f, br, r, sf);
            }

            // czerwony przycisk zamykania
            float s = 21 * u;
            var cr = new RectangleF(close.Left + (close.Width - s) / 2, (th - s) / 2, s, s);
            Color c1 = closePressed ? C(0xC0391E) : closeHover ? C(0xF59A84) : C(0xE6826A), c2 = closePressed ? C(0xD7633F) : closeHover ? C(0xE4512C) : C(0xC9401E);
            using (var path = Round(cr, 3 * u))
            {
                using (var br = new LinearGradientBrush(cr, c1, c2, 45f)) g.FillPath(br, path);
                using (var pen = new Pen(Color.White, 1.1f * u)) g.DrawPath(pen, path);
            }
            using (var pen = new Pen(Color.White, 2f * u))
            {
                float m = 6 * u;
                g.DrawLine(pen, cr.Left + m, cr.Top + m, cr.Right - m, cr.Bottom - m);
                g.DrawLine(pen, cr.Right - m, cr.Top + m, cr.Left + m, cr.Bottom - m);
            }
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath();
            float d = Math.Max(1, rad * 2);
            p.AddArc(r.Left, r.Top, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Top, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.Left, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        static Color Mix(Color a, Color b, float t)
        {
            return Color.FromArgb(255, (int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        // przycisk XP: jasny gradient, granatowa ramka, pomaranczowa poswiata pod myszka;
        // wlaczony przelacznik = wcisniety, lekko zabarwiony swoim kolorem
        public static void Button(Graphics g, RectangleF r, float u, bool on, Color onColor, bool enabled, bool hover, bool pressed)
        {
            Color top = Color.White, bot = Style == 3 ? C(0xDCDBE2) : C(0xE3E1D6);
            if (on && onColor != Color.Empty) { top = Mix(onColor, Color.White, 0.72f); bot = Mix(onColor, Color.White, 0.5f); }
            if (pressed && enabled) { var t = top; top = Mix(bot, Color.Black, 0.08f); bot = t; }
            if (!enabled) { top = Face; bot = Face; }
            using (var path = Round(r, 3 * u))
            {
                using (var br = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), top, bot, 90f)) g.FillPath(br, path);
                if (hover && enabled && !pressed)
                {
                    var hr = RectangleF.Inflate(r, -1.5f * u, -1.5f * u);
                    using (var hp = Round(hr, 2 * u))
                    using (var pen = new Pen(Style == 2 ? C(0xE5A01A) : C(0xF8B330), 2f * u)) g.DrawPath(pen, hp);
                }
                else if (on && enabled)
                {
                    var hr = RectangleF.Inflate(r, -1.5f * u, -1.5f * u);
                    using (var hp = Round(hr, 2 * u))
                    using (var pen = new Pen(Mix(onColor, Color.Black, 0.1f), 1.6f * u)) g.DrawPath(pen, hp);
                }
                using (var pen = new Pen(enabled ? BtnBorder : Disabled, 1)) g.DrawPath(pen, path);
            }
        }

        // pasek postepu XP: zielone kafelki w bialym korytku
        public static void Bar(Graphics g, RectangleF r, float v, float u)
        {
            var old = g.SmoothingMode;
            g.SmoothingMode = SmoothingMode.None;
            var box = RectangleF.Inflate(r, 1 * u, 1.5f * u);
            using (var br = new SolidBrush(Color.White)) g.FillRectangle(br, box);
            using (var pen = new Pen(C(0x7F9DB9), 1)) g.DrawRectangle(pen, box.X, box.Y, box.Width, box.Height);
            float fill = r.Width * Math.Max(0, Math.Min(1, v)), bw = Math.Max(3, 6 * u), gap = Math.Max(1, 1.5f * u);
            using (var br = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), C(0x7CE590), C(0x1DB43C), 90f))
                for (float x = r.Left + gap; x + 1 < r.Left + fill; x += bw + gap)
                    g.FillRectangle(br, x, r.Top + 0.5f * u, Math.Min(bw, r.Left + fill - x), r.Height - 1 * u);
            g.SmoothingMode = old;
        }

        // wyzlobiona linia oddzielajaca sekcje
        public static void Separator(Graphics g, float x1, float x2, float y)
        {
            using (var pen = new Pen(C(0xACA899), 1)) g.DrawLine(pen, x1, y, x2, y);
            using (var pen = new Pen(Color.White, 1)) g.DrawLine(pen, x1, y + 1, x2, y + 1);
        }

        // ramka wyswietlacza (wpuszczona jak pole tekstowe XP)
        public static void Inset(Graphics g, RectangleF r)
        {
            using (var pen = new Pen(C(0x7F9DB9), 1)) g.DrawRectangle(pen, r.X, r.Y, r.Width, r.Height);
        }

        // ------------------------------------------------- menu w zasobniku
        public static ToolStripRenderer MenuRenderer() { return XP ? new XpMenuRenderer() : null; }

        class XpColors : ProfessionalColorTable
        {
            public override Color ToolStripDropDownBackground { get { return Color.White; } }
            public override Color ImageMarginGradientBegin { get { return Color.White; } }
            public override Color ImageMarginGradientMiddle { get { return Color.White; } }
            public override Color ImageMarginGradientEnd { get { return Color.White; } }
            public override Color MenuBorder { get { return C(0xACA899); } }
            public override Color MenuItemBorder { get { return Highlight; } }
            public override Color MenuItemSelected { get { return Highlight; } }
            public override Color MenuItemSelectedGradientBegin { get { return Highlight; } }
            public override Color MenuItemSelectedGradientEnd { get { return Highlight; } }
            public override Color SeparatorDark { get { return C(0xACA899); } }
            public override Color SeparatorLight { get { return Color.White; } }
            public override Color CheckBackground { get { return Color.White; } }
            public override Color CheckSelectedBackground { get { return Highlight; } }
            public override Color CheckPressedBackground { get { return Highlight; } }
            public static Color Highlight { get { return Style == 2 ? C(0x93A070) : Style == 3 ? C(0xB2B4BF) : C(0x316AC5); } }
        }

        class XpMenuRenderer : ToolStripProfessionalRenderer
        {
            public XpMenuRenderer() : base(new XpColors()) { RoundedEdges = false; }
            protected override void OnRenderItemText(ToolStripItemTextRenderEventArgs e)
            {
                if (e.Item.Selected && e.Item.Enabled && Style != 3) e.TextColor = Color.White;
                else if (!e.Item.Enabled) e.TextColor = C(0xACA899);
                else e.TextColor = Color.Black;
                base.OnRenderItemText(e);
            }
            protected override void OnRenderArrow(ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = e.Item != null && e.Item.Selected && Style != 3 ? Color.White : Color.Black;
                base.OnRenderArrow(e);
            }
        }
    }
}
