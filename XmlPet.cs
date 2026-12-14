// Zwierzaki z plikow animations.xml (format eSheep / desktopPet).
// Obslugiwane: header, image (PNG base64, kolor przezroczystosci lub kanal alfa),
// spawns, animations (start/end, sequence, repeat/repeatfrom, flip, border, gravity),
// childs, przeciaganie (animacje "drag" i "fall"). Pomijane: interact, sounds.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Xml;

namespace Owieczka
{
    // ------------------------------------------------------------ definicja
    class NextRef { public int Id, Prob, Trigger = -1; public string Only, Direction; }

    class AnimDef
    {
        public int Id;
        public string Name = "";
        public string X1 = "0", Y1 = "0", Off1 = "0", Op1 = "1", Int1 = "1000";
        public string X2 = "0", Y2 = "0", Off2 = "0", Op2 = "1", Int2 = "1000";
        public List<int> Frames = new List<int>();
        public string Repeat = "0";
        public int RepeatFrom;
        public string Action = "none";
        public List<NextRef> Seq = new List<NextRef>();
        public List<NextRef> Border, Gravity, Interact;   // null = brak wezla
    }

    class SpawnDef { public string X, Y; public int Next, Prob; }
    class ChildDef { public int AnimId, Next; public string X, Y; }

    class PetDef
    {
        public string Path, Title = "", PetName = "", Author = "", Version = "", Info = "";
        public int TilesX = 1, TilesY = 1, CellW, CellH;
        public Bitmap Sheet;
        public readonly Dictionary<int, AnimDef> Anims = new Dictionary<int, AnimDef>();
        public readonly List<AnimDef> AnimList = new List<AnimDef>();
        public readonly List<SpawnDef> Spawns = new List<SpawnDef>();
        public readonly List<ChildDef> Childs = new List<ChildDef>();
        readonly Dictionary<string, Bitmap> frameCache = new Dictionary<string, Bitmap>();

        // ---- kolor szalika: turkusowe piksele (odcien ok. 150-205 stopni) malujemy na wybrany kolor
        public static readonly string[] ScarfNames = { "Turkusowy (oryginalny)", "Czerwony", "Różowy", "Fioletowy", "Niebieski",
            "Zielony", "Żółty", "Pomarańczowy", "Złoty", "Biały", "Czarny" };
        static readonly float[] ScarfHue = { -1, 0, 330, 275, 215, 120, 50, 26, 44, 0, 0 };
        public static readonly Dictionary<string, int> ScarfPrefs = new Dictionary<string, int>();   // tytul zwierzaka -> kolor
        Bitmap origSheet;
        public bool HasScarf;
        public int Scarf;

        static bool IsScarf(byte r, byte g, byte b, out float h, out float s, out float l)
        {
            float R = r / 255f, G = g / 255f, B = b / 255f;
            float mx = Math.Max(R, Math.Max(G, B)), mn = Math.Min(R, Math.Min(G, B));
            l = (mx + mn) / 2; h = 0; s = 0;
            if (mx == mn) return false;
            float d = mx - mn;
            s = l > 0.5f ? d / (2 - mx - mn) : d / (mx + mn);
            if (mx == R) h = (G - B) / d + (G < B ? 6 : 0); else if (mx == G) h = (B - R) / d + 2; else h = (R - G) / d + 4;
            h *= 60;
            return h >= 150 && h <= 205 && s > 0.22f && l > 0.12f && l < 0.92f;
        }

        static float Hue2(float p, float q, float t)
        {
            if (t < 0) t += 1; if (t > 1) t -= 1;
            if (t < 1f / 6) return p + (q - p) * 6 * t;
            if (t < 0.5f) return q;
            if (t < 2f / 3) return p + (q - p) * (2f / 3 - t) * 6;
            return p;
        }

        public void ClearFrames() { frameCache.Clear(); }

        public static Color ScarfColor(int i)
        {
            if (i == 0) return Color.FromArgb(34, 170, 160);
            if (i == 9) return Color.FromArgb(245, 245, 245);
            if (i == 10) return Color.FromArgb(40, 40, 46);
            float h = ScarfHue[i] / 360f, s = i == 8 ? 0.6f : 0.75f, l = 0.5f;
            float q = l < 0.5f ? l * (1 + s) : l + s - l * s, p = 2 * l - q;
            return Color.FromArgb((int)(255 * Hue2(p, q, h + 1f / 3)), (int)(255 * Hue2(p, q, h)), (int)(255 * Hue2(p, q, h - 1f / 3)));
        }

        public void InitScarf()
        {
            int cnt = 0, total = 0;
            var rect = new Rectangle(0, 0, Sheet.Width, Sheet.Height);
            var bd = Sheet.LockBits(rect, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var px = new byte[bd.Stride * bd.Height];
            System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);
            Sheet.UnlockBits(bd);
            float h, s, l;
            for (int i = 0; i < px.Length; i += 4)
            {
                if (px[i + 3] < 20) continue;
                total++;
                if (IsScarf(px[i + 2], px[i + 1], px[i], out h, out s, out l)) cnt++;
            }
            HasScarf = total > 0 && cnt > total / 200;      // co najmniej 0,5% widocznych pikseli
            int pref;
            if (HasScarf && ScarfPrefs.TryGetValue(Title, out pref) && pref > 0) SetScarf(pref);
        }

        public void SetScarf(int idx)
        {
            if (!HasScarf) return;
            if (origSheet == null) origSheet = (Bitmap)Sheet.Clone();
            Scarf = Math.Max(0, Math.Min(ScarfNames.Length - 1, idx));
            ScarfPrefs[Title] = Scarf;
            var nb = (Bitmap)origSheet.Clone();
            if (Scarf > 0)
            {
                var rect = new Rectangle(0, 0, nb.Width, nb.Height);
                var bd = nb.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
                var px = new byte[bd.Stride * bd.Height];
                System.Runtime.InteropServices.Marshal.Copy(bd.Scan0, px, 0, px.Length);
                float h, s, l;
                for (int i = 0; i < px.Length; i += 4)
                {
                    if (px[i + 3] < 8 || !IsScarf(px[i + 2], px[i + 1], px[i], out h, out s, out l)) continue;
                    float nh = ScarfHue[Scarf] / 360f, ns = Math.Min(1, s * 1.05f), nl = l;
                    if (Scarf == 2 || Scarf == 6) nl = Math.Min(0.9f, l + 0.08f);
                    if (Scarf == 8) ns = s * 0.8f;
                    if (Scarf == 9) { ns = s * 0.08f; nl = 0.55f + 0.42f * l; }
                    if (Scarf == 10) { ns = s * 0.15f; nl = l * 0.38f; }
                    float q = nl < 0.5f ? nl * (1 + ns) : nl + ns - nl * ns, p = 2 * nl - q;
                    px[i + 2] = (byte)Math.Round(255 * Hue2(p, q, nh + 1f / 3));
                    px[i + 1] = (byte)Math.Round(255 * Hue2(p, q, nh));
                    px[i] = (byte)Math.Round(255 * Hue2(p, q, nh - 1f / 3));
                }
                System.Runtime.InteropServices.Marshal.Copy(px, 0, bd.Scan0, px.Length);
                nb.UnlockBits(bd);
            }
            Sheet = nb;
            ClearFrames();          // stare klatki zostaja u zwierzakow do najblizszej zmiany klatki
        }
        int topInset = -1;

        // Ile pustych pikseli jest nad grzbietem w pierwszej klatce (do stawania na plecach).
        public int TopInset
        {
            get
            {
                if (topInset >= 0) return topInset;
                topInset = 0;
                var b = GetFrame(AnimList[0].Frames[0], 1, false);
                for (int yy = 0; yy < b.Height && topInset == 0; yy++)
                    for (int xx = 0; xx < b.Width; xx++)
                        if (b.GetPixel(xx, yy).A > 60) { topInset = Math.Max(1, yy); break; }
                return topInset;
            }
        }

        public string DisplayName
        {
            get
            {
                string n = PetName.Trim().Length > 0 ? PetName.Trim() : Title.Trim();
                if (n.Length == 0) n = System.IO.Path.GetFileNameWithoutExtension(Path);
                return n.Length > 16 ? n.Substring(0, 16) : n;
            }
        }

        public AnimDef ByName(string name)
        {
            foreach (var a in AnimList)
                if (string.Equals(a.Name.Trim(), name, StringComparison.OrdinalIgnoreCase)) return a;
            return null;
        }

        // --- odczyt pomocniczy (ignoruje przestrzen nazw)
        static XmlNode Child(XmlNode n, string name)
        {
            if (n == null) return null;
            foreach (XmlNode c in n.ChildNodes)
                if (c.NodeType == XmlNodeType.Element && c.LocalName == name) return c;
            return null;
        }

        static List<XmlNode> Children(XmlNode n, string name)
        {
            var list = new List<XmlNode>();
            if (n == null) return list;
            foreach (XmlNode c in n.ChildNodes)
                if (c.NodeType == XmlNodeType.Element && c.LocalName == name) list.Add(c);
            return list;
        }

        static string Text(XmlNode n, string name, string def)
        {
            var c = Child(n, name);
            return c == null ? def : c.InnerText.Trim();
        }

        static string Attr(XmlNode n, string name, string def)
        {
            var a = n.Attributes == null ? null : n.Attributes[name];
            return a == null ? def : a.Value.Trim();
        }

        static int ToInt(string s, int def)
        {
            int v;
            return int.TryParse(s, NumberStyles.Integer, CultureInfo.InvariantCulture, out v) ? v : def;
        }

        static List<NextRef> Nexts(XmlNode n)
        {
            var list = new List<NextRef>();
            foreach (var x in Children(n, "next"))
                list.Add(new NextRef
                {
                    Id = ToInt(x.InnerText.Trim(), -1),
                    Prob = Math.Max(0, ToInt(Attr(x, "probability", "1"), 1)),
                    Only = Attr(x, "only", "none"),
                    Trigger = ToInt(Attr(x, "trigger", "-1"), -1),
                    Direction = Attr(x, "direction", "")
                });
            return list;
        }

        public static PetDef Load(string path)
        {
            var doc = new XmlDocument();
            doc.Load(path);
            var root = doc.DocumentElement;
            if (root == null || root.LocalName != "animations")
                throw new Exception("To nie jest plik zwierzaka (brak głównego elementu <animations>).");

            var d = new PetDef { Path = path };
            var head = Child(root, "header");
            d.Title = Text(head, "title", "");
            d.PetName = Text(head, "petname", "");
            d.Author = Text(head, "author", "");
            d.Version = Text(head, "version", "");
            d.Info = Text(head, "info", "");

            var img = Child(root, "image");
            if (img == null) throw new Exception("Brak elementu <image>.");
            d.TilesX = Math.Max(1, ToInt(Text(img, "tilesx", "1"), 1));
            d.TilesY = Math.Max(1, ToInt(Text(img, "tilesy", "1"), 1));
            string b64 = Text(img, "png", "");
            if (b64.Length == 0) throw new Exception("Brak grafiki w <png>.");
            using (var ms = new MemoryStream(Convert.FromBase64String(b64)))
            using (var raw = new Bitmap(ms))
            {
                d.Sheet = new Bitmap(raw.Width, raw.Height, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(d.Sheet)) g.DrawImage(raw, 0, 0, raw.Width, raw.Height);
            }
            string key = Text(img, "transparency", "");
            if (key.Length > 0)
            {
                try { ApplyColorKey(d.Sheet, ColorTranslator.FromHtml(key)); }
                catch (Exception) { /* nieznany kolor - zostaje kanal alfa */ }
            }
            d.CellW = d.Sheet.Width / d.TilesX;
            d.CellH = d.Sheet.Height / d.TilesY;
            d.InitScarf();

            foreach (var s in Children(Child(root, "spawns"), "spawn"))
                d.Spawns.Add(new SpawnDef
                {
                    X = Text(s, "x", "0"), Y = Text(s, "y", "0"),
                    Next = ToInt(Text(s, "next", "1"), 1),
                    Prob = Math.Max(0, ToInt(Attr(s, "probability", "1"), 1))
                });

            foreach (var a in Children(Child(root, "animations"), "animation"))
            {
                var an = new AnimDef { Id = ToInt(Attr(a, "id", "-1"), -1), Name = Text(a, "name", "") };
                var st = Child(a, "start");
                var en = Child(a, "end");
                an.X1 = Text(st, "x", "0"); an.Y1 = Text(st, "y", "0"); an.Off1 = Text(st, "offsety", "0");
                an.Op1 = Text(st, "opacity", "1"); an.Int1 = Text(st, "interval", "1000");
                an.X2 = Text(en, "x", "0"); an.Y2 = Text(en, "y", "0"); an.Off2 = Text(en, "offsety", "0");
                an.Op2 = Text(en, "opacity", "1"); an.Int2 = Text(en, "interval", "1000");
                var seq = Child(a, "sequence");
                if (seq != null)
                {
                    foreach (var f in Children(seq, "frame")) an.Frames.Add(ToInt(f.InnerText.Trim(), 0));
                    an.Repeat = Attr(seq, "repeat", "0");
                    an.RepeatFrom = Math.Max(0, ToInt(Attr(seq, "repeatfrom", "0"), 0));
                    an.Action = Text(seq, "action", "none");
                    an.Seq = Nexts(seq);
                }
                if (an.Frames.Count == 0) an.Frames.Add(0);
                if (an.RepeatFrom >= an.Frames.Count) an.RepeatFrom = 0;
                var border = Child(a, "border");
                if (border != null) an.Border = Nexts(border);
                var grav = Child(a, "gravity");
                if (grav != null) an.Gravity = Nexts(grav);
                var inter = Child(a, "interact");
                if (inter != null) an.Interact = Nexts(inter);
                d.Anims[an.Id] = an;
                d.AnimList.Add(an);
            }
            if (d.AnimList.Count == 0) throw new Exception("Plik nie zawiera żadnej animacji.");

            foreach (var c in Children(Child(root, "childs"), "child"))
                d.Childs.Add(new ChildDef
                {
                    AnimId = ToInt(Attr(c, "animationid", "-1"), -1),
                    X = Text(c, "x", "0"), Y = Text(c, "y", "0"),
                    Next = ToInt(Text(c, "next", "1"), 1)
                });
            return d;
        }

        static void ApplyColorKey(Bitmap bmp, Color key)
        {
            var rect = new Rectangle(0, 0, bmp.Width, bmp.Height);
            var data = bmp.LockBits(rect, ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
            int n = data.Stride * bmp.Height;
            var buf = new byte[n];
            Marshal.Copy(data.Scan0, buf, 0, n);
            for (int i = 0; i + 3 < n; i += 4)
                if (buf[i] == key.B && buf[i + 1] == key.G && buf[i + 2] == key.R)
                    buf[i] = buf[i + 1] = buf[i + 2] = buf[i + 3] = 0;
            Marshal.Copy(buf, 0, data.Scan0, n);
            bmp.UnlockBits(data);
        }

        public Bitmap GetFrame(int index, double scale, bool flip)
        {
            int count = TilesX * TilesY;
            if (index < 0 || index >= count) index = 0;
            bool hat = PetLook.HasHat(DisplayName);
            string k = index + "|" + (flip ? 1 : 0) + "|" + scale.ToString(CultureInfo.InvariantCulture) + (hat ? "|h" : "");
            Bitmap b;
            if (frameCache.TryGetValue(k, out b)) return b;
            int w = Math.Max(1, (int)Math.Round(CellW * scale)), h = Math.Max(1, (int)Math.Round(CellH * scale));
            b = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                bool pixel = Math.Abs(scale - Math.Round(scale)) < 0.001 && scale >= 1;
                g.InterpolationMode = pixel ? InterpolationMode.NearestNeighbor : InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = pixel ? PixelOffsetMode.Half : PixelOffsetMode.HighQuality;
                g.CompositingMode = CompositingMode.SourceCopy;
                var src = new Rectangle((index % TilesX) * CellW, (index / TilesX) * CellH, CellW, CellH);
                using (var ia = new ImageAttributes())
                {
                    ia.SetWrapMode(WrapMode.TileFlipXY);   // bez ciemnych obwodek na krawedziach
                    g.DrawImage(Sheet, new Rectangle(0, 0, w, h), src.X, src.Y, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
            }
            if (hat) PetLook.DrawHat(b, DisplayName);
            if (flip) b.RotateFlip(RotateFlipType.RotateNoneFlipX);
            frameCache[k] = b;
            return b;
        }

        public string InfoText()
        {
            string info = Info.Replace("[br]", "\n");
            info = System.Text.RegularExpressions.Regex.Replace(info, @"\[link:([^\]]*)\]", "$1");
            var sb = new StringBuilder();
            sb.AppendLine(Title);
            if (Author.Length > 0) sb.AppendLine("Autor: " + Author);
            if (Version.Length > 0) sb.AppendLine("Wersja: " + Version);
            sb.AppendLine();
            sb.AppendLine(info.Trim());
            sb.AppendLine();
            sb.AppendLine("Plik: " + Path);
            sb.Append("Klatki: " + TilesX + "×" + TilesY + " po " + CellW + "×" + CellH + " px, animacje: " + AnimList.Count);
            return sb.ToString();
        }
    }

    // ------------------------------------------- wyrazenia typu "areaH-imageH"
    class Expr
    {
        readonly string s;
        int p;
        readonly Func<string, double> vars;

        Expr(string s, Func<string, double> vars) { this.s = s; this.vars = vars; }

        public static double Eval(string text, Func<string, double> vars)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            try
            {
                var e = new Expr(text, vars);
                double v = e.Sum();
                return double.IsNaN(v) || double.IsInfinity(v) ? 0 : v;
            }
            catch (Exception) { return 0; }
        }

        void Skip() { while (p < s.Length && char.IsWhiteSpace(s[p])) p++; }
        bool Is(char c) { Skip(); return p < s.Length && s[p] == c; }

        double Sum()
        {
            double v = Product();
            while (true)
            {
                if (Is('+')) { p++; v += Product(); }
                else if (Is('-')) { p++; v -= Product(); }
                else return v;
            }
        }

        double Product()
        {
            double v = Unary();
            while (true)
            {
                if (Is('*')) { p++; v *= Unary(); }
                else if (Is('/')) { p++; v /= Unary(); }
                else if (Is('%')) { p++; v %= Unary(); }
                else return v;
            }
        }

        double Unary()
        {
            if (Is('-')) { p++; return -Unary(); }
            if (Is('+')) { p++; return Unary(); }
            return Primary();
        }

        double Primary()
        {
            Skip();
            if (p >= s.Length) throw new FormatException();
            char c = s[p];
            if (c == '(') { p++; double v = Sum(); if (Is(')')) p++; return v; }
            if (char.IsDigit(c) || c == '.')
            {
                int st = p;
                while (p < s.Length && (char.IsDigit(s[p]) || s[p] == '.')) p++;
                return double.Parse(s.Substring(st, p - st), CultureInfo.InvariantCulture);
            }
            if (char.IsLetter(c) || c == '_')
            {
                int st = p;
                while (p < s.Length && (char.IsLetterOrDigit(s[p]) || s[p] == '_' || s[p] == '.')) p++;
                string name = s.Substring(st, p - st);
                if (Is('('))
                {
                    // funkcja, np. Convert(x, System.Int32) - liczy sie pierwszy argument
                    p++;
                    double v = Sum();
                    int depth = 1;
                    while (p < s.Length && depth > 0)
                    {
                        if (s[p] == '(') depth++;
                        else if (s[p] == ')') depth--;
                        p++;
                    }
                    string n = name.ToLowerInvariant();
                    if (n == "convert" || n.EndsWith("floor") || n.EndsWith("truncate")) return Math.Truncate(v);
                    if (n.EndsWith("round")) return Math.Round(v);
                    if (n.EndsWith("abs")) return Math.Abs(v);
                    return v;
                }
                return vars(name);
            }
            throw new FormatException();
        }
    }

    // ------------------------------------- okno z prawdziwa przezroczystoscia
    class AlphaForm : Form
    {
        [StructLayout(LayoutKind.Sequential)] struct PT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SZ { public int W, H; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        struct BLEND { public byte Op, Flags, Alpha, Format; }

        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll")]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dst, ref PT pos, ref SZ size, IntPtr src, ref PT srcPos, int key, ref BLEND blend, int flags);

        public AlphaForm()
        {
            FormBorderStyle = FormBorderStyle.None;
            ShowInTaskbar = false;
            // zawsze na wierzchu przez styl okna (WS_EX_TOPMOST), nie przez TopMost - TopMost aktywowal okno i zamykal otwarte menu
            StartPosition = FormStartPosition.Manual;
            Size = new Size(1, 1);
        }

        protected override CreateParams CreateParams
        {
            get
            {
                var cp = base.CreateParams;
                cp.ExStyle |= 0x80000 | 0x80 | 0x08000000 | 0x8;   // LAYERED | TOOLWINDOW | NOACTIVATE | TOPMOST
                return cp;
            }
        }

        protected override bool ShowWithoutActivation { get { return true; } }

        // Gdy obrazki sa niezmienne (klatki z pamieci podrecznej, neon), konwersja do HBITMAP
        // jest zapamietywana - kolejne rysowanie tego samego obrazka kosztuje prawie nic.
        protected bool CacheBitmap;
        Bitmap cBmp; IntPtr cMem, cHb, cOld;
        byte lastA; int lastL = int.MinValue, lastT;
        Bitmap lastDrawn;

        void FreeCache()
        {
            if (cMem != IntPtr.Zero) { SelectObject(cMem, cOld); DeleteDC(cMem); cMem = IntPtr.Zero; }
            if (cHb != IntPtr.Zero) { DeleteObject(cHb); cHb = IntPtr.Zero; }
            cBmp = null;
        }

        protected override void OnHandleDestroyed(EventArgs e) { FreeCache(); base.OnHandleDestroyed(e); }

        public void Draw(Bitmap bmp, byte opacity, int left, int top)
        {
            if (!IsHandleCreated) return;
            if (CacheBitmap && bmp == lastDrawn && opacity == lastA && left == lastL && top == lastT) return;   // nic sie nie zmienilo
            IntPtr screen = GetDC(IntPtr.Zero);
            IntPtr mem, hb, old = IntPtr.Zero;
            if (CacheBitmap)
            {
                if (bmp != cBmp)
                {
                    FreeCache();
                    cMem = CreateCompatibleDC(screen);
                    cHb = bmp.GetHbitmap(Color.FromArgb(0));
                    cOld = SelectObject(cMem, cHb);
                    cBmp = bmp;
                }
                mem = cMem; hb = cHb;
            }
            else
            {
                mem = CreateCompatibleDC(screen);
                hb = bmp.GetHbitmap(Color.FromArgb(0));
                old = SelectObject(mem, hb);
            }
            var pos = new PT { X = left, Y = top };
            var size = new SZ { W = bmp.Width, H = bmp.Height };
            var src = new PT();
            var blend = new BLEND { Op = 0, Flags = 0, Alpha = opacity, Format = 1 };
            UpdateLayeredWindow(Handle, screen, ref pos, ref size, mem, ref src, 0, ref blend, 2);
            if (!CacheBitmap)
            {
                SelectObject(mem, old);
                DeleteObject(hb);
                DeleteDC(mem);
            }
            ReleaseDC(IntPtr.Zero, screen);
            lastDrawn = bmp; lastA = opacity; lastL = left; lastT = top;
        }
    }

    // ------------------------------------------------ ziemia: pasek i okna
    static class Ground
    {
        public static int FloorAt(int cx, int feet)
        {
            return Screen.FromPoint(new Point(cx, feet - 1)).WorkingArea.Bottom;
        }

        // Szuka powierzchni przecietej przy ruchu w dol z oldF do newF.
        public static bool FindLanding(int cx, int oldF, int newF, out IntPtr h, out Rectangle r, out int top)
        {
            h = IntPtr.Zero; r = Rectangle.Empty; top = 0;
            int floor = FloorAt(cx, oldF);
            bool found = false;
            if (newF >= floor) { found = true; top = floor; }
            var list = WinScan.Scan();
            for (int i = 0; i < list.Count; i++)
            {
                Rectangle wr = list[i].R;
                if (wr.Top <= oldF || wr.Top > newF) continue;
                if (cx < wr.Left || cx >= wr.Right) continue;
                if (wr.Top > floor) continue;
                if (found && wr.Top >= top) continue;
                if (!WinScan.EdgeVisible(list, i, cx, wr.Top)) continue;
                found = true; top = wr.Top; h = list[i].H; r = wr;
            }
            return found;
        }

        // Czy okno wciaz jest pod zwierzakiem? Zwraca aktualny prostokat.
        public static bool WindowUnder(IntPtr h, int cx, out Rectangle r)
        {
            r = Rectangle.Empty;
            if (!Native.IsWindow(h)) return false;
            var list = WinScan.Scan();
            int idx = list.FindIndex(w => w.H == h);
            if (idx < 0) return false;
            r = list[idx].R;
            if (cx < r.Left || cx >= r.Right) return false;
            return WinScan.EdgeVisible(list, idx, cx, r.Top);
        }
    }

    // ------------------------------------------------------- zwierzak z XML
    class XmlPet : AlphaForm, IPet
    {
        const int ON_NONE = 0, ON_FLOOR = 1, ON_WINDOW = 2;
        const int CTX_TASKBAR = 1, CTX_WINDOW = 2, CTX_VERTICAL = 4, CTX_HORIZONTAL = 8, CTX_ANY = 0xFF;

        static readonly Random rnd = new Random();

        public readonly PetDef Def;
        readonly SheepApp app;
        readonly bool isChild;
        double scale;
        int x, y;                 // lewy gorny rog obrazka (ekran)
        bool flipped;
        AnimDef anim;
        int step, repeat;
        readonly int randS;
        Support sup;              // na czym stoi (null = w powietrzu)
        bool dragging, dragMoved;
        Point lastMove; long lastMoveT; double throwVx, throwVy;
        Point dragOff, downPos;
        Bitmap frame;
        double opacity = 1, offY;
        readonly Timer timer;
        bool dead;

        public XmlPet(PetDef def, SheepApp app, double scale, bool isChild)
        {
            Def = def; this.app = app; this.scale = scale; this.isChild = isChild;
            randS = rnd.Next(100);
            Text = def.DisplayName;
            CacheBitmap = true;          // klatki pochodza z pamieci podrecznej PetDef i sie nie zmieniaja
            ContextMenuStrip = app.BuildPetMenu(this);
            timer = new Timer { Interval = 100 };
            timer.Tick += (s, e) => Step();
        }

        int W { get { return Math.Max(1, (int)Math.Round(Def.CellW * scale)); } }
        int H { get { return Math.Max(1, (int)Math.Round(Def.CellH * scale)); } }
        int CX { get { return x + W / 2; } }
        static Rectangle Scr { get { return Screen.PrimaryScreen.Bounds; } }
        static Rectangle Area { get { return Screen.PrimaryScreen.WorkingArea; } }

        public void SetScale(double s)
        {
            int feet = y + H;
            scale = s;
            y = feet - H;
            Render();
        }

        double Var(string n)
        {
            switch (n)
            {
                case "screenW": return Scr.Width;
                case "screenH": return Scr.Height;
                case "areaW": return Area.Width;
                case "areaH": return Area.Bottom - Scr.Top;
                case "imageW": return W;
                case "imageH": return H;
                case "imageX": return x - Scr.Left;
                case "imageY": return y - Scr.Top;
                case "random": return rnd.NextDouble() * 100;
                case "randS": return randS;
            }
            return 0;
        }

        double E(string expr) { return Expr.Eval(expr, Var); }

        // Ruch z XML jest w pikselach arkusza - skalujemy go razem z obrazkiem.
        double EM(string expr) { return E(expr) * scale; }

        // ------------------------------------------------------- start
        public void StartSpawn()
        {
            if (!SpawnOnFloor()) Spawn();
            Render();
            timer.Start();
        }

        // przy uruchomieniu i dodaniu: zwierzak od razu stoi na dole ekranu (na pasku zadan), zamiast spadac z gory
        bool SpawnOnFloor()
        {
            var a = Def.ByName("idle") ?? Def.ByName("walk");
            if (a == null) return false;
            var wa = Screen.PrimaryScreen.WorkingArea;
            opacity = 1;
            flipped = rnd.Next(2) == 0;
            x = wa.Left + rnd.Next(Math.Max(1, wa.Width - W));
            y = wa.Bottom - H;
            sup = Ground2.FloorSupport(wa.Bottom);
            phys = false; dropped = gentle = skyFall = false;
            return StartAnim(a.Id, true);
        }

        public void StartAsChild(int px, int py, int next, bool flip)
        {
            x = px; y = py; flipped = flip;
            if (!StartAnim(next, false)) { Kill(); return; }
            Render();
            timer.Start();
        }

        void Spawn()
        {
            sup = null;
            flipped = false;
            opacity = 1;
            SpawnDef sp = null;
            int total = 0;
            foreach (var s in Def.Spawns) total += s.Prob;
            if (Def.Spawns.Count > 0)
            {
                int r = rnd.Next(Math.Max(1, total));
                int acc = 0;
                foreach (var s in Def.Spawns)
                {
                    acc += s.Prob;
                    if (r < acc) { sp = s; break; }
                }
                if (sp == null) sp = Def.Spawns[Def.Spawns.Count - 1];
            }
            if (sp != null)
            {
                x = Scr.Left + (int)E(sp.X);
                y = Scr.Top + (int)E(sp.Y);
                if (StartAnim(sp.Next, true)) return;
            }
            x = Scr.Left + rnd.Next(Math.Max(1, Scr.Width - W));
            y = Scr.Top - H; skyFall = true;
            var fall = Def.ByName("fall");
            StartAnim(fall != null ? fall.Id : Def.AnimList[0].Id, true);
        }

        bool StartAnim(int id, bool spawnChilds)
        {
            AnimDef a;
            if (!Def.Anims.TryGetValue(id, out a)) return false;
            anim = a;
            step = 0;
            repeat = Math.Max(0, (int)E(a.Repeat));
            if (spawnChilds)
                foreach (var c in Def.Childs)
                    if (c.AnimId == id) app.SpawnChild(this, Def, scale,
                        Scr.Left + (int)E(c.X), Scr.Top + (int)E(c.Y), c.Next, flipped);
            // "fall" z XML przesuwa zwierzaka liniowo i bardzo wolno (Tuptus: 12 s na wysokosc ekranu).
            // Zamiast tego spada z prawdziwa grawitacja - jak owieczka i jak przy skokach - z klatkami tej animacji.
            if (!isChild && !dragging && a.Name.Trim().ToLowerInvariant() == "fall") StartFallPhysics(a);
            return true;
        }

        void StartFallPhysics(AnimDef fall)
        {
            AnimDef after = null;
            if (fall.Border != null)
                foreach (var n in fall.Border)
                {
                    AnimDef t;
                    if (Def.Anims.TryGetValue(n.Id, out t) && t != fall) { after = t; break; }
                }
            if (after == null) after = Def.ByName("land");
            PhysJump(0, 0, after, fall.Frames);
        }

        static bool Matches(string only, int ctx)
        {
            if (ctx == CTX_ANY) return true;
            string o = (only ?? "none").Trim().ToLowerInvariant().Replace("+", "");
            if (o.Length == 0 || o == "none") return true;
            foreach (var part in o.Split(',', '|', ' '))
            {
                switch (part)
                {
                    case "taskbar": if ((ctx & CTX_TASKBAR) != 0) return true; break;
                    case "window": if ((ctx & CTX_WINDOW) != 0) return true; break;
                    case "vertical": if ((ctx & CTX_VERTICAL) != 0) return true; break;
                    case "horizontal": if ((ctx & CTX_HORIZONTAL) != 0) return true; break;
                }
            }
            return false;
        }

        // Losuje nastepna animacje sposrod pasujacych do sytuacji.
        bool GoNext(List<NextRef> list, int ctx)
        {
            var cand = new List<NextRef>();
            int total = 0;
            foreach (var n in list)
                if (Matches(n.Only, ctx) && n.Prob > 0 && Def.Anims.ContainsKey(n.Id)) { cand.Add(n); total += n.Prob; }
            if (cand.Count == 0) return false;
            int r = rnd.Next(total), acc = 0;
            foreach (var n in cand)
            {
                acc += n.Prob;
                if (r < acc) return StartAnim(n.Id, true);
            }
            return StartAnim(cand[cand.Count - 1].Id, true);
        }

        int GroundCtx()
        {
            return sup == null ? 0 : sup.Kind == Support.Floor ? CTX_TASKBAR : CTX_WINDOW;
        }

        void EndOfChain()
        {
            if (isChild) Kill();
            else Spawn();
        }

        void Kill()
        {
            if (dead) return;
            dead = true;
            timer.Stop();
            BeginInvoke(new Action(Close));
        }

        protected override void OnFormClosed(FormClosedEventArgs e) { dead = true; timer.Stop(); base.OnFormClosed(e); }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        // ------------------------------------------------------- krok
        void Step() { long _t = Perf.Start(); StepCore(); Perf.Stop("zwierzaki-xml", _t); }
        void StepCore()
        {
            if (dead || anim == null) return;
            if (phys) { PhysStep(); return; }
            var cur = anim;
            int nf = cur.Frames.Count;
            int loopLen = Math.Max(1, nf - cur.RepeatFrom);
            int steps = nf + loopLen * repeat;
            int idx;
            if (step < nf) idx = cur.Frames[step];
            else idx = cur.Frames[cur.RepeatFrom + (step - cur.RepeatFrom) % loopLen];
            double frac = steps > 0 ? (double)step / steps : 0;

            offY = EM(cur.Off1) + (EM(cur.Off2) - EM(cur.Off1)) * frac;
            double op1 = E(cur.Op1), op2 = E(cur.Op2);
            opacity = Math.Max(0, Math.Min(1, op1 + (op2 - op1) * frac));
            double d1 = E(cur.Int1), d2 = E(cur.Int2);
            frameIdx = idx; frame = Def.GetFrame(idx, scale, flipped);

            if (dragging)
            {
                Point c = Cursor.Position;
                x = c.X - dragOff.X; y = c.Y - dragOff.Y;
                if (Math.Abs(c.X - downPos.X) + Math.Abs(c.Y - downPos.Y) > 5) dragMoved = true;
                step++;
                if (step >= steps) step = 0;
                timer.Interval = 50;
                Render();
                return;
            }

            // jedzie razem z przesuwanym oknem / kolega
            if (sup != null && sup.Kind != Support.Floor)
            {
                int rdx, rnf;
                if (Ground2.Validate(sup, CX, y + H, out rdx, out rnf)) { x += rdx; y = rnf - H; }
                else sup = null;
            }

            double x1 = EM(cur.X1), y1 = EM(cur.Y1), x2 = EM(cur.X2), y2 = EM(cur.Y2);
            if (flipped) { x1 = -x1; x2 = -x2; }

            // krawedz okna: zawroc, zeskocz albo zejdz
            int eL, eR;
            if (cur.Gravity != null && (x1 != 0 || x2 != 0) && !isChild && Ground2.Extent(sup, out eL, out eR))
            {
                int mdir = (x1 + x2) > 0 ? 1 : -1;
                int edge = mdir > 0 ? eR : eL;
                bool near = Math.Abs(edge - CX) < Math.Max(6, (int)Math.Max(Math.Abs(x1), Math.Abs(x2)) * 3);
                if (near && !edgeDecided)
                {
                    edgeDecided = true;
                    int r = rnd.Next(100);
                    if (r < 30) { flipped = !flipped; x1 = -x1; x2 = -x2; }
                    else if (r < 65) { PhysJump(mdir * 4.5 * scale, -7 * scale, null); return; }
                }
                else if (!near) edgeDecided = false;
            }
            int oldFeet = y + H;
            int mvx = step == 0 ? (int)x1 : (int)x1 + (int)((x2 - x1) * frac);
            if (!SpeechBubble.Asking(this)) x += (int)Math.Round(mvx * speedMul);      // pyta czlowieka: stoi
            if (step == 0) y += (int)y1; else y += (int)y1 + (int)((y2 - y1) * frac);

            step++;
            if (step >= steps)
            {
                if (cur.Action.Trim().ToLowerInvariant() == "flip") flipped = !flipped;
                string labNext = Lab.NextFor(this, cur.Name);      // wstrzymany w laboratorium: stoi albo powtarza animacje
                var labA = labNext != null ? Def.ByName(labNext) : null;
                if (cur.Gravity != null && sup != null && !isChild && labA == null)
                {
                    if (sup.Kind == Support.Pet && rnd.Next(100) < 40) { PhysJump(Facing * 3 * scale, -6 * scale, null); return; }
                    double hgt = Ground2.Height01(CX, y + H);
                    if (sup.Kind != Support.Floor && hgt > 0.45 && rnd.Next(100) < (int)(hgt * 45)) { PhysJump(Facing * 3.5 * scale, -6 * scale, null); return; }
                    if (rnd.Next(100) < (hgt > 0.6 ? 8 : 30) && TryLedgeJump()) return;
                }
                if (labA != null && sup != null) StartAnim(labA.Id, true);
                else if (cur.Seq.Count == 0) { EndOfChain(); Render(); Schedule(d1, d2, 1); return; }
                else if (!GoNext(cur.Seq, GroundCtx()) && !GoNext(cur.Seq, CTX_ANY)) { EndOfChain(); Render(); Schedule(d1, d2, 1); return; }
            }

            bool setNext = false;
            Rectangle vs = SystemInformation.VirtualScreen;
            if (cur.Border != null)
            {
                int ctx = 0;
                if (x2 < 0 && x < vs.Left) { x = vs.Left; ctx = CTX_VERTICAL; }
                else if (x2 > 0 && x > vs.Right - W) { x = vs.Right - W; ctx = CTX_VERTICAL; }
                else if (y2 < 0 && y < Scr.Top) { y = Scr.Top; ctx = CTX_HORIZONTAL; }
                else if (y2 > 0)
                {
                    var l = Ground2.FindLanding(this, CX, oldFeet, y + H);
                    if (l != null)
                    {
                        y = l.Y - H;
                        sup = l;
                        ctx = CTX_HORIZONTAL | (l.Kind == Support.Floor ? CTX_TASKBAR : CTX_WINDOW);
                    }
                }
                if (ctx != 0) setNext = GoNext(cur.Border, ctx);
            }
            else if (y2 > 0 || y1 > 0)
            {
                // bez <border> nie przenika przez pasek zadan
                int floor = Ground2.FloorAt(CX, oldFeet);
                if (y + H > floor && oldFeet <= floor) { y = floor - H; sup = Ground2.FloorSupport(floor); }
            }

            if (!setNext && cur.Gravity != null && !Supported())
            {
                sup = null;
                setNext = GoNext(cur.Gravity, 0);
            }

            if (!setNext)
            {
                if ((x < vs.Left - W && x2 < 0) || (x > vs.Right && x2 > 0) ||
                    (y < Scr.Top - H && y1 < 0) || (y > vs.Bottom && y2 > 0))
                {
                    if (isChild) { Kill(); return; }
                    Spawn();
                }
            }

            frameIdx = idx; frame = Def.GetFrame(idx, scale, flipped);
            Render();
            Schedule(d1, d2, steps > 0 ? (double)step / steps : 1);
        }


        void Schedule(double d1, double d2, double frac)
        {
            int ms = (int)(d1 + (d2 - d1) * Math.Min(1, frac));
            timer.Interval = Math.Max(15, Math.Min(5000, ms));
        }

        bool Supported()
        {
            int feet = y + H;
            if (sup != null)
            {
                int dx, nf;
                if (Ground2.Validate(sup, CX, feet, out dx, out nf)) { x += dx; y = nf - H; return true; }
                sup = null;
            }
            int floor = Ground2.FloorAt(CX, feet);
            if (feet >= floor - 2)
            {
                y = floor - H;
                sup = Ground2.FloorSupport(floor);
                return true;
            }
            return false;
        }

        int frameIdx = -1;

        // po zmianie grafiki (np. koloru szalika) - przerysuj biezaca klatke
        public void Repaint()
        {
            if (frameIdx >= 0) frame = Def.GetFrame(frameIdx, scale, flipped);
            Render();
        }

        void Render()
        {
            if (frame == null) frame = Def.GetFrame(anim != null ? anim.Frames[0] : 0, scale, flipped);
            Draw(frame, (byte)Math.Round(opacity * 255), x, y + (int)Math.Round(offY));
        }

        // ------------------------------------------------------- fizyka skoku
        bool phys, edgeDecided;
        double pvx, pvy, fx, fy;   // predkosc i dokladna pozycja w locie
        long physT;
        int physStep;
        AnimDef physAfter;

        double G { get { return 0.9 * scale; } }   // grawitacja na 30 ms

        List<int> physFrames;     // klatki do lotu (null = klatki skoku)

        List<int> LeapFrames()
        {
            if (physFrames != null && physFrames.Count > 0) return physFrames;
            var a = Def.ByName("leap") ?? Def.ByName("fall");
            return a != null ? a.Frames : anim.Frames;
        }

        void PhysJump(double vx0, double vy0, AnimDef after) { PhysJump(vx0, vy0, after, null); }

        bool dropped, gentle, skyFall;                    // wypuszczony z reki / schodzi powoli / spada z nieba przy pojawieniu sie
        public bool Dropped { get { return dropped; } }

        void PhysJump(double vx0, double vy0, AnimDef after, List<int> frames)
        {
            if (SpeechBubble.Asking(this)) return;          // pyta czlowieka: nie skacze
            gentle = false;
            physFrames = frames;
            phys = true;
            pvx = vx0; pvy = vy0;
            fx = x; fy = y; physT = 0;
            if (Math.Abs(vx0) > 0.1) flipped = vx0 > 0;
            physStep = 0;
            physAfter = after;
            sup = null;
            timer.Interval = 30;
            frame = Def.GetFrame(LeapFrames()[0], scale, flipped);
            Render();
        }

        void PhysStep()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            int oldFeet = y + H;
            double dt = Perf.PhysDt(ref physT, 30);
            pvy = Math.Min(pvy + G * dt, 48 * scale);   // ~1000 px/s^2, maks. ~1600 px/s (przy 100%)
            // z wysokosci zwierzak nie skacze, tylko powoli schodzi (chyba ze wypuscil go czlowiek albo dopiero spada z nieba)
            if (!dropped && !skyFall && !isChild && pvy > 0)
            {
                if (!gentle)
                {
                    int far = (int)(130 * scale), ft = y + H;
                    if (Ground2.FloorAt(CX, ft) - ft > far && Ground2.FindLanding(this, CX, ft, ft + far) == null)
                    {
                        gentle = true; physAfter = null;
                        var wk = Def.ByName("walk"); if (wk != null) physFrames = wk.Frames;
                        Social.Log("schodzi powoli: " + this);
                    }
                }
                if (gentle) { pvy = Math.Min(pvy, 2.8 * scale); pvx *= 0.8; }
            }
            fx += pvx * dt; fy += pvy * dt;
            x = (int)Math.Round(fx); y = (int)Math.Round(fy);
            if (x < vs.Left) { x = vs.Left; fx = x; pvx = -pvx * 0.5; flipped = !flipped; }
            if (x > vs.Right - W) { x = vs.Right - W; fx = x; pvx = -pvx * 0.5; flipped = !flipped; }
            if (pvy > 0)
            {
                var l = Ground2.FindLanding(this, CX, oldFeet, y + H);
                if (l != null)
                {
                    y = l.Y - H;
                    sup = l;
                    phys = false; dropped = gentle = skyFall = false;
                    AnimDef next = physAfter ?? Def.ByName("walk") ?? Def.ByName("idle");
                    if (next == null || !StartAnim(next.Id, true)) Spawn();
                    timer.Interval = 30;
                    frame = Def.GetFrame(anim.Frames[0], scale, flipped);
                    Render();
                    return;
                }
            }
            var fr = LeapFrames();
            int fi;
            if (physFrames == null && fr.Count >= 5 && Def.ByName("leap") != null)
            {
                // pelna sekwencja skoku: klatka zalezy od fazy lotu
                int mid = fr.Count / 2;
                fi = pvy < -2.5 * scale ? mid - 1 : pvy <= 2.5 * scale ? mid : mid + 1;
                physStep++;
            }
            else fi = (physStep++ / 3) % fr.Count;
            frameIdx = fr[fi]; frame = Def.GetFrame(fr[fi], scale, flipped);
            Render();
        }

        bool TryLedgeJump()
        {
            int tx, top; string label;
            int facing = flipped ? 1 : -1;
            if (!Ground2.FindJumpTarget(CX, y + H, facing, (int)(300 * scale), (int)(260 * scale), W / 3, H, out tx, out top, out label)) return false;
            double g = G, hgt = (y + H) - top, extra = 12 * scale;
            double v = Math.Sqrt(2 * g * (hgt + extra)) + g;
            double T = v / g + Math.Sqrt(2 * extra / g);
            PhysJump((tx - CX) / T, -v, null);
            Social.Log("skok na polke: " + this + " -> " + label + " y=" + top);
            return true;
        }

        // ------------------------------------------------------- IPet
        int IPet.CX { get { return CX; } }
        public int Feet { get { return y + H; } }
        public int BodyWidth { get { return W; } }
        public int Facing { get { return flipped ? 1 : -1; } }
        public bool IsSheep { get { return Def.DisplayName == "Bela"; } }     // rysunkowa Bela: welna (mniej marznie, daje klebki), pasie sie trawa
        public bool Eating { get { return anim != null && anim.Name.Trim().ToLowerInvariant() == "eat"; } }
        public bool Sleeping { get { return anim != null && anim.Name.ToLowerInvariant().Contains("sleep"); } }
        public bool Free
        {
            get { return !dead && !dragging && !phys && !isChild && sup != null && anim != null && anim.Gravity != null; }
        }

        public int TopY { get { return y + (int)Math.Round(Def.TopInset * scale); } }
        public bool Grounded { get { return sup != null && !phys && !dragging && !dead; } }
        public bool Alive { get { return !dead && !IsDisposed; } }
        public bool Dragged { get { return dragging; } }
        public IPet SupportMount { get { return sup != null && sup.Kind == Support.Pet ? sup.Mount : null; } }

        public void RunTowards(int d)
        {
            FaceTo(d);
            var a = Def.ByName("run") ?? Def.ByName("walk");
            if (a != null && anim != a) StartAnim(a.Id, true);
        }

        public void Cuddle()
        {
            var a = Def.ByName("greet") ?? Def.ByName("idle") ?? Def.ByName("sit");
            if (a != null) { StartAnim(a.Id, true); repeat = Math.Max(repeat, 3); timer.Interval = 30; }
        }

        public bool JumpOnto(IPet other)
        {
            if (!Ground2.PetsCanStack) return false;         // wskakiwanie na innych zwierzakow wylaczone
            int feet = y + H, top = other.TopY;
            if (sup == null || top >= feet - 4 || feet - top > 300 * scale) return false;
            double g = G, hgt = feet - top, extra = 10 * scale;
            double v = Math.Sqrt(2 * g * (hgt + extra)) + g;
            double T = v / g + Math.Sqrt(2 * extra / g);
            PhysJump((other.CX - CX) / T, -v, Def.ByName("idle"));
            return true;
        }

        public void FaceTo(int d) { if (d != 0) flipped = d > 0; }

        public void Greet()
        {
            var g = Def.ByName("greet");
            var a = (g != null && rnd.Next(100) < 65) ? g : (Def.ByName("wave") ?? g);
            if (a != null) { StartAnim(a.Id, true); timer.Interval = 30; }
            else PhysJump(0, -6 * scale, null);
        }

        public void TurnAround()
        {
            var t = Def.ByName("turn");
            if (t != null && t.Frames.Count > 1 && t.Action.Trim().ToLowerInvariant() == "flip")
            { StartAnim(t.Id, true); timer.Interval = 30; return; }   // plynny obrot, odbicie na koncu animacji
            flipped = !flipped;
            var w = Def.ByName("walk");
            if (w != null && anim != null && anim.X1.Trim() == "0" && anim.X2.Trim() == "0") StartAnim(w.Id, true);
        }

        public void HopOver(int d, int distance)
        {
            FaceTo(d);
            double v = 9 * scale, T = 2 * v / G;
            PhysJump(d * distance / T, -v, null);
        }

        public void Startle(int away)
        {
            var c = Def.ByName("curl");
            if (c != null && sup != null) { FaceTo(away); StartAnim(c.Id, true); timer.Interval = 30; return; }   // zwija sie w kulke, potem ucieka
            PhysJump(away * 3 * scale, -6 * scale, Def.ByName("run") ?? Def.ByName("walk"));
        }

        public void WalkTowards(int d)
        {
            var w = Def.ByName("walk");
            if (w == null) return;
            FaceTo(d);
            StartAnim(w.Id, true);
        }

        double speedMul = 1;
        public void SetSpeed(double m) { speedMul = m; }
        public void BreakFree()
        {
            if (!dragging) return;
            dragging = false; throwVx = throwVy = 0; lastMoveT = 0;
            PhysJump((rnd.Next(2) * 2 - 1) * 6 * scale, -8 * scale, Def.ByName("land"));
            timer.Interval = 15;
        }
        public double SizeMul = 1;
        public bool IsChild { get { return isChild; } }

        public void Bop()
        {
            if (sup == null || phys || dragging || isChild) return;
            var d = Def.ByName("dance");
            if (d != null)
            {
                // wlasna animacja tanca: nie przerywamy jej co uderzenie, tylko przedluzamy
                if (anim != d) { StartAnim(d.Id, true); timer.Interval = 30; }
                else repeat = Math.Max(repeat, 1);
                return;
            }
            PhysJump(0, -4.5 * scale, anim);
        }

        public Support Standing { get { return sup; } }

        // test: przenosi na gore ekranu i puszcza - spada tak jak po upuszczeniu myszka
        public void TestDrop() { TestDrop(false); }
        // test: zrzut dokladnie nad innym zwierzakiem (sprawdza, czy nie stanie mu na plecach)
        public void TestDropOn(IPet other) { x = other.CX - W / 2; TestDrop(false); }
        public void TestDropAt(int cx) { x = cx - W / 2; TestDrop(false); }
        public string AnimName { get { return anim == null ? "" : anim.Name; } }
        public int FrameIndex { get { return frameIdx >= 0 ? frameIdx : (anim != null && anim.Frames.Count > 0 ? anim.Frames[0] : 0); } }
        public bool Flipped { get { return flipped; } }
        public string SupportName { get { return sup == null ? "(w powietrzu)" : sup.Label; } }
        public void TestDrop(bool own)
        {
            phys = false; sup = null; dropped = !own; skyFall = false;
            y = Screen.PrimaryScreen.Bounds.Top + 5;
            var f = Def.ByName("fall");
            if (f != null) StartAnim(f.Id, false); else PhysJump(0, 0, null);
        }

        public bool Play(string name)
        {
            if (sup == null || phys || dragging || isChild) return false;
            var a = Def.ByName(name);
            if (a == null) return false;
            StartAnim(a.Id, true); timer.Interval = 30;
            return true;
        }

        public bool LeapTo(int cx, int top)
        {
            int feet = y + H;
            if (sup == null || phys || dragging || top >= feet - 4 || feet - top > 300 * scale) return false;
            double g = G, hgt = feet - top, extra = 12 * scale;
            double v = Math.Sqrt(2 * g * (hgt + extra)) + g;
            double T = v / g + Math.Sqrt(2 * extra / g);
            FaceTo(Math.Sign(cx - CX));
            PhysJump((cx - CX) / T, -v, Def.ByName("look") ?? Def.ByName("idle"));
            return true;
        }

        public void KickMove()
        {
            if (sup == null || phys || dragging) return;
            var k = Def.ByName("kick");
            if (k != null) { StartAnim(k.Id, true); timer.Interval = 30; }
        }

        // nowy zwierzak (np. mlode) pojawia sie w danym miejscu z podskokiem
        public void PlaceAt(int cx, int feet)
        {
            x = cx - W / 2; y = feet - H - 1;
            flipped = rnd.Next(2) == 0;
            var first = Def.ByName("idle") ?? Def.ByName("walk") ?? Def.AnimList[0];
            StartAnim(first.Id, false);              // bez animacji krok fizyki bylby pomijany
            timer.Start();
            PhysJump(0, -5 * scale, first);
        }

        public void WakeUp()
        {
            if (!Sleeping) return;
            var a = Def.ByName("look") ?? Def.ByName("idle") ?? Def.ByName("walk");
            if (a != null) { StartAnim(a.Id, true); timer.Interval = 30; }
        }

        public void Eat()
        {
            if (sup == null || phys || dragging) return;
            var a = Def.ByName("eat") ?? Def.ByName("eat1") ?? Def.ByName("idle");
            if (a != null && anim != a) { StartAnim(a.Id, true); repeat = Math.Max(repeat, 2); timer.Interval = 30; }
        }

        public void Dizzy()
        {
            if (sup == null || phys || dragging) return;
            var a = Def.ByName("dizzy") ?? Def.ByName("land");
            if (a != null) { StartAnim(a.Id, true); repeat = Math.Max(repeat, 1); timer.Interval = 30; }
        }

        public void Doze()
        {
            var a = Def.ByName("sleep") ?? Def.ByName("sleep1a") ?? Def.AnimList.FirstOrDefault(n => n.Name.ToLowerInvariant().StartsWith("sleep"));
            if (a != null) StartAnim(a.Id, true);
        }

        public override string ToString() { return Def.DisplayName + "@" + CX; }

        public int AnimId { get { return anim == null ? -1 : anim.Id; } }

        // <interact> z pliku: reaguje na konkretna animacje drugiego zwierzaka tego samego typu.
        public bool TryInteract(IPet other)
        {
            var o = other as XmlPet;
            if (o == null || o.Def != Def || anim == null || anim.Interact == null) return false;
            int toO = Math.Sign(o.CX - CX);
            var cand = new List<NextRef>();
            int total = 0;
            foreach (var n in anim.Interact)
            {
                if (n.Trigger != o.AnimId || !Def.Anims.ContainsKey(n.Id)) continue;
                string dir = (n.Direction ?? "").ToLowerInvariant();
                if (dir == "infront" && toO != Facing) continue;
                if (dir == "behind" && toO == Facing) continue;
                cand.Add(n); total += n.Prob;
            }
            if (cand.Count == 0 || rnd.Next(100) >= Math.Min(100, total)) return false;
            int r = rnd.Next(total), acc = 0;
            foreach (var n in cand)
            {
                acc += n.Prob;
                if (r < acc) return StartAnim(n.Id, true);
            }
            return false;
        }

        // ------------------------------------------------------- myszka
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            Point c = Cursor.Position;
            dragOff = new Point(c.X - x, c.Y - y);
            downPos = c;
            dragging = true; dropped = gentle = skyFall = false;
            dragMoved = false;
            phys = false;
            sup = null;
            var d = Def.ByName("drag");
            if (d != null) StartAnim(d.Id, false);
            timer.Interval = 15;
        }

        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (!dragging) return;
            Point c = Cursor.Position;
            long nowT = System.Diagnostics.Stopwatch.GetTimestamp();
            if (lastMoveT != 0)
            {
                double ms = (nowT - lastMoveT) * 1000.0 / System.Diagnostics.Stopwatch.Frequency;
                if (ms > 2) { double f = 30 / ms; throwVx = throwVx * 0.4 + (c.X - lastMove.X) * f * 0.6; throwVy = throwVy * 0.4 + (c.Y - lastMove.Y) * f * 0.6; }
            }
            lastMove = c; lastMoveT = nowT;
            x = c.X - dragOff.X; y = c.Y - dragOff.Y;
            Render();
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (e.Button != MouseButtons.Left || !dragging) return;
            dragging = false;
            if (!dragMoved) Social.Clicked(this);
            bool fresh = lastMoveT != 0 && (System.Diagnostics.Stopwatch.GetTimestamp() - lastMoveT) * 1000.0 / System.Diagnostics.Stopwatch.Frequency < 80;
            double sp = Math.Sqrt(throwVx * throwVx + throwVy * throwVy);
            lastMoveT = 0;
            if (dragMoved && fresh && sp > 7 * scale && !isChild)
            {
                // rzut: leci z predkoscia kursora
                double max = 26 * scale;
                double vx0 = Math.Max(-max, Math.Min(max, throwVx)), vy0 = Math.Max(-max, Math.Min(max, throwVy));
                FaceTo(Math.Sign(vx0));
                dropped = true;
                PhysJump(vx0, vy0, Def.ByName("land"));
                Social.Thrown(this, sp / scale);
                throwVx = throwVy = 0;
                timer.Interval = 15;
                return;
            }
            throwVx = throwVy = 0;
            dropped = true;
            var f = Def.ByName("fall");
            if (f != null) StartAnim(f.Id, false);
            else PhysJump(0, 0, null);
            timer.Interval = 15;
        }
    }
}
