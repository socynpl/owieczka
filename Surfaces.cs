// Po czym zwierzaki moga chodzic: pasek zadan, okna, elementy interfejsu programow
// (UI Automation), poziome krawedzie wykryte na obrazie ekranu i plecy innych zwierzakow.

using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Automation;
using System.Windows.Forms;

namespace Owieczka
{
    static class World
    {
        public static Func<List<IPet>> Pets = () => new List<IPet>();
    }

    // Podloze, na ktorym stoi zwierzak.
    class Support
    {
        public const int Floor = 1, Window = 2, Element = 3, Visual = 4, Pet = 5, Cable = 6;
        public LightString Wire;      // Cable: sznur lampek, po ktorym idzie
        public int Kind;
        public IntPtr Owner;          // okno (Window / Element)
        public Rectangle OwnerRect;   // ostatnio znany prostokat okna
        public int RelY, RelL, RelR;  // Element: krawedz wzgledem lewego gornego rogu okna
        public int Y, L, R;           // polozenie bezwzgledne (Visual / ostatnie znane)
        public IPet Mount;
        public int MountCX;
        public int Stamp;             // Environment.TickCount przy ladowaniu / ostatnim potwierdzeniu
        public string Label = "";

        public bool IsOnWindowLike { get { return Kind != Floor; } }
    }

    class Ledge
    {
        public int L, R, Y;
        public IntPtr Owner;
        public Rectangle OwnerRect;
        public string Label;
    }

    // ------------------------------------------------------- mapa polek
    static class LedgeMap
    {
        public static volatile bool UseElements = false, UseVisual = false, UseWindows = true;   // domyslnie: pasek zadan + okna
        static volatile List<Ledge> elements = new List<Ledge>();
        static volatile List<Ledge> visual = new List<Ledge>();
        static readonly Dictionary<IntPtr, int> ownerScan = new Dictionary<IntPtr, int>();
        static readonly Dictionary<IntPtr, int> slowUntil = new Dictionary<IntPtr, int>();
        public static volatile int VisualTick;
        static int scanNo, uiaReports;

        public static List<Ledge> Elements { get { return elements; } }
        public static List<Ledge> Visual { get { return visual; } }

        public static void Start()
        {
            var t1 = new Thread(ElementsLoop) { IsBackground = true, Name = "polki-uia" };
            t1.SetApartmentState(ApartmentState.MTA);
            t1.Start();
            var t2 = new Thread(VisualLoop) { IsBackground = true, Name = "polki-obraz" };
            t2.Start();
        }

        public static int OwnerScanTick(IntPtr h)
        {
            lock (ownerScan) { int t; return ownerScan.TryGetValue(h, out t) ? t : 0; }
        }

        // ---------------------------------------------- UI Automation
        static readonly Condition cond = BuildCondition();

        static Condition BuildCondition()
        {
            var types = new[] {
                ControlType.Button, ControlType.ToolBar, ControlType.Tab, ControlType.TabItem,
                ControlType.Edit, ControlType.ComboBox, ControlType.MenuBar, ControlType.StatusBar,
                ControlType.Group, ControlType.Header, ControlType.List, ControlType.Tree,
                ControlType.DataGrid, ControlType.Document, ControlType.Image, ControlType.Pane,
                ControlType.CheckBox, ControlType.RadioButton, ControlType.Slider, ControlType.ProgressBar,
                ControlType.SplitButton, ControlType.Table, ControlType.TitleBar
            };
            var conds = new Condition[types.Length];
            for (int i = 0; i < types.Length; i++)
                conds[i] = new PropertyCondition(AutomationElement.ControlTypeProperty, types[i]);
            return new OrCondition(conds);
        }

        static string LabelOf(ControlType t)
        {
            if (t == ControlType.Button || t == ControlType.SplitButton) return "przycisk";
            if (t == ControlType.ToolBar) return "pasek narzędzi";
            if (t == ControlType.Tab || t == ControlType.TabItem) return "zakładka";
            if (t == ControlType.Edit || t == ControlType.ComboBox) return "pole tekstowe";
            if (t == ControlType.MenuBar) return "menu";
            if (t == ControlType.StatusBar) return "pasek stanu";
            if (t == ControlType.Document) return "dokument";
            if (t == ControlType.Image) return "obrazek";
            if (t == ControlType.List || t == ControlType.Tree || t == ControlType.DataGrid || t == ControlType.Table) return "lista";
            if (t == ControlType.Header) return "nagłówek";
            if (t == ControlType.TitleBar) return "pasek tytułu";
            return "panel";
        }

        static bool PartlyVisible(List<Win> wins, int i)
        {
            Rectangle r = wins[i].R;
            for (int gy = 1; gy <= 5; gy++)
                for (int gx = 1; gx <= 5; gx++)
                {
                    int px = r.Left + r.Width * gx / 6, py = r.Top + r.Height * gy / 6;
                    bool covered = false;
                    for (int j = 0; j < i && !covered; j++) if (wins[j].R.Contains(px, py)) covered = true;
                    if (!covered && Screen.FromPoint(new Point(px, py)).Bounds.Contains(px, py)) return true;
                }
            return false;
        }

        static void ElementsLoop()
        {
            while (true)
            {
                Thread.Sleep(1500);
                if (!UseElements) { elements = new List<Ledge>(); continue; }
                try
                {
                    var wins = WinScan.Scan();
                    var found = new List<Ledge>();
                    int scanned = 0, now = Environment.TickCount;
                    for (int i = 0; i < wins.Count && scanned < 6; i++)
                    {
                        var w = wins[i];
                        int until;
                        lock (slowUntil) if (slowUntil.TryGetValue(w.H, out until) && now - until < 0) continue;
                        if (!PartlyVisible(wins, i)) continue;
                        scanned++;
                        var sw = Stopwatch.StartNew();
                        try { ScanWindow(w, found); } catch (Exception) { }
                        if (sw.ElapsedMilliseconds > 1200) lock (slowUntil) slowUntil[w.H] = Environment.TickCount + 60000;
                        lock (ownerScan) ownerScan[w.H] = Environment.TickCount;
                    }
                    elements = Merge(found);
                    if (++uiaReports % 10 == 0) Social.Log("PERF watek UIA: " + Perf.ThreadCpuMs() + " ms CPU lacznie");
                    if (++scanNo % 8 == 1) Social.Log("mapa polek: " + elements.Count + " elementow z " + scanned + " okien");
                }
                catch (Exception) { }
            }
        }

        static void ScanWindow(Win w, List<Ledge> outList)
        {
            var root = AutomationElement.FromHandle(w.H);
            var cr = new CacheRequest();
            cr.Add(AutomationElement.BoundingRectangleProperty);
            cr.Add(AutomationElement.ControlTypeProperty);
            cr.Add(AutomationElement.IsOffscreenProperty);
            cr.AutomationElementMode = AutomationElementMode.None;
            cr.TreeFilter = Automation.ControlViewCondition;
            AutomationElementCollection all;
            using (cr.Activate()) all = root.FindAll(TreeScope.Descendants, cond);
            int minW = 44, n = 0;
            foreach (AutomationElement e in all)
            {
                if (++n > 2500) break;
                bool off = (bool)e.GetCachedPropertyValue(AutomationElement.IsOffscreenProperty);
                if (off) continue;
                var br = (System.Windows.Rect)e.GetCachedPropertyValue(AutomationElement.BoundingRectangleProperty);
                if (br.IsEmpty || double.IsInfinity(br.Width) || br.Width < minW || br.Height < 12) continue;
                int top = (int)Math.Round(br.Top);
                if (top <= w.R.Top + 6 || top >= w.R.Bottom - 4) continue;
                int l = Math.Max(w.R.Left, (int)br.Left), r = Math.Min(w.R.Right, (int)br.Right);
                if (r - l < minW) continue;
                var ct = (ControlType)e.GetCachedPropertyValue(AutomationElement.ControlTypeProperty);
                outList.Add(new Ledge { L = l, R = r, Y = top, Owner = w.H, OwnerRect = w.R, Label = LabelOf(ct) });
            }
        }

        static List<Ledge> Merge(List<Ledge> list)
        {
            list.Sort((a, b) => a.Owner != b.Owner ? a.Owner.ToInt64().CompareTo(b.Owner.ToInt64()) : a.Y != b.Y ? a.Y.CompareTo(b.Y) : a.L.CompareTo(b.L));
            var res = new List<Ledge>();
            foreach (var l in list)
            {
                var last = res.Count > 0 ? res[res.Count - 1] : null;
                if (last != null && last.Owner == l.Owner && Math.Abs(last.Y - l.Y) <= 1 && l.L <= last.R + 2)
                {
                    last.R = Math.Max(last.R, l.R);
                    continue;
                }
                res.Add(l);
                if (res.Count > 4000) break;
            }
            return res;
        }

        public static bool HasElement(IntPtr owner, Rectangle ownerNow, int relY, int relX)
        {
            foreach (var l in elements)
            {
                if (l.Owner != owner) continue;
                int ry = l.Y - l.OwnerRect.Top;
                if (Math.Abs(ry - relY) > 2) continue;
                if (relX >= l.L - l.OwnerRect.Left - 2 && relX <= l.R - l.OwnerRect.Left + 2) return true;
            }
            return false;
        }

        // ---------------------------------------------- analiza obrazu
        [DllImport("user32.dll")] static extern bool SetWindowDisplayAffinity(IntPtr h, uint affinity);

        // Przy analizie obrazu zwierzaki nie moga widziec samych siebie, wiec chowamy je
        // przed przechwytywaniem ekranu - tylko wtedy, bo inaczej znikalyby z Twoich zrzutow.
        static readonly List<IntPtr> ownWindows = new List<IntPtr>();

        public static void ExcludeFromCapture(IntPtr h)
        {
            lock (ownWindows) { ownWindows.RemoveAll(x => !Native.IsWindow(x)); ownWindows.Add(h); }
            if (UseVisual) Affinity(h, true);
        }

        static void Affinity(IntPtr h, bool hide)
        {
            try { SetWindowDisplayAffinity(h, hide ? 0x11u : 0u); } catch (Exception) { }   // WDA_EXCLUDEFROMCAPTURE
        }

        public static void SetVisual(bool on)
        {
            UseVisual = on;
            lock (ownWindows)
            {
                ownWindows.RemoveAll(x => !Native.IsWindow(x));
                foreach (var h in ownWindows) Affinity(h, on);
            }
        }

        static void VisualLoop()
        {
            while (true)
            {
                Thread.Sleep(1000);
                if (!UseVisual) { visual = new List<Ledge>(); continue; }
                try
                {
                    visual = Detect();
                    VisualTick = Environment.TickCount;
                }
                catch (Exception) { }
            }
        }

        static List<Ledge> Detect()
        {
            Rectangle b = Screen.PrimaryScreen.Bounds;
            Rectangle wa = Screen.PrimaryScreen.WorkingArea;
            int W = b.Width, H = b.Height;
            var lum = new byte[W * H];
            using (var bmp = new Bitmap(W, H, PixelFormat.Format32bppArgb))
            {
                using (var g = Graphics.FromImage(bmp)) g.CopyFromScreen(b.Location, Point.Empty, b.Size);
                var data = bmp.LockBits(new Rectangle(0, 0, W, H), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
                var buf = new byte[data.Stride * H];
                Marshal.Copy(data.Scan0, buf, 0, buf.Length);
                bmp.UnlockBits(data);
                for (int y = 0; y < H; y++)
                {
                    int row = y * data.Stride, o = y * W;
                    for (int x = 0; x < W; x++)
                    {
                        int i = row + x * 4;
                        lum[o + x] = (byte)((buf[i] * 29 + buf[i + 1] * 150 + buf[i + 2] * 77) >> 8);
                    }
                }
            }
            var res = new List<Ledge>();
            int minLen = 70, yEnd = Math.Min(H - 1, wa.Bottom - b.Top - 2);
            int[] lastY = new int[W];           // ostatnia linia nad danym x (tlumienie duplikatow)
            for (int x = 0; x < W; x++) lastY[x] = -100;
            for (int y = 12; y <= yEnd; y++)
            {
                int start = -1, gap = 0;
                for (int x = 0; x <= W; x++)
                {
                    bool edge = false;
                    if (x < W)
                    {
                        int a = lum[y * W + x], up1 = lum[(y - 1) * W + x], up3 = lum[(y - 3) * W + x], up6 = lum[(y - 6) * W + x];
                        edge = Math.Abs(a - up1) >= 28 && Math.Abs(up1 - up3) <= 10 && Math.Abs(up1 - up6) <= 14;
                    }
                    if (edge) { if (start < 0) start = x; gap = 0; }
                    else if (start >= 0)
                    {
                        if (++gap <= 2 && x < W) continue;
                        int end = x - gap;
                        if (end - start >= minLen)
                        {
                            int mid = (start + end) / 2;
                            if (y - lastY[mid] > 4)
                            {
                                res.Add(new Ledge { L = b.Left + start, R = b.Left + end, Y = b.Top + y, Label = "krawędź na ekranie" });
                                for (int k = start; k <= end; k++) lastY[k] = y;
                            }
                        }
                        start = -1; gap = 0;
                    }
                }
                if (res.Count > 1500) break;
            }
            return res;
        }

        public static Ledge VisualAt(int cx, int y, int tol)
        {
            foreach (var l in visual)
                if (Math.Abs(l.Y - y) <= tol && cx >= l.L && cx <= l.R) return l;
            return null;
        }
    }

    // ------------------------------------------------------- ladowanie i chodzenie
    static class Ground2
    {
        public static int FloorAt(int cx, int feet)
        {
            return Screen.FromPoint(new Point(cx, feet - 1)).WorkingArea.Bottom;
        }

        public static readonly bool PetsCanStack = false;
        public static Support FloorSupport(int y) { return new Support { Kind = Support.Floor, Y = y, Stamp = Environment.TickCount, Label = "pasek zadań" }; }

        // Wszystkie widoczne odcinki krawedzi, na ktore zwierzak moglby wejsc (do ledow).
        // Klucz jest wzgledny wobec okna, wiec przy przesuwaniu okna odcinek zachowuje tozsamosc.
        public static List<Tuple<string, int, int, int>> Candidates()
        {
            var res = new List<Tuple<string, int, int, int>>();
            var wins = WinScan.Scan();
            const int minLen = 24;
            // Widoczne fragmenty krawedzi [l, r) na wysokosci y okna idx: od przedzialu odejmujemy
            // okna lezace wyzej w kolejnosci (j < idx), ktore zaslaniaja te wysokosc. Bez probkowania.
            Action<string, int, int, int, int, int> runs = (prefix, idx, l, r, y, originX) =>
            {
                if (r - l < minLen) return;
                Rectangle scr = Screen.FromPoint(new Point((l + r) / 2, y)).Bounds;
                if (y <= scr.Top + 2) return;
                var parts = new List<int[]> { new[] { l, r } };
                for (int j = 0; j < idx && parts.Count > 0; j++)
                {
                    Rectangle o = wins[j].R;
                    if (y + 2 < o.Top || y + 2 >= o.Bottom) continue;
                    var next = new List<int[]>();
                    foreach (var pr in parts)
                    {
                        if (o.Right <= pr[0] || o.Left >= pr[1]) { next.Add(pr); continue; }
                        if (o.Left > pr[0]) next.Add(new[] { pr[0], o.Left });
                        if (o.Right < pr[1]) next.Add(new[] { o.Right, pr[1] });
                    }
                    parts = next;
                }
                foreach (var pr in parts)
                    if (pr[1] - pr[0] >= minLen) res.Add(Tuple.Create(prefix + ":" + (pr[0] - originX), pr[0], pr[1], y));
            };
            for (int i = 0; i < wins.Count && LedgeMap.UseWindows; i++)
            {
                Rectangle r = wins[i].R;
                runs("w:" + wins[i].H, i, r.Left, r.Right, r.Top, r.Left);
            }
            foreach (var l in LedgeMap.Elements)
            {
                int idx = IndexOf(wins, l.Owner);
                if (idx < 0) continue;
                Rectangle now = wins[idx].R;
                if (now.Size != l.OwnerRect.Size) continue;
                int dx = now.Left - l.OwnerRect.Left, dy = now.Top - l.OwnerRect.Top;
                runs("e:" + l.Owner + ":" + (l.Y - l.OwnerRect.Top) + ":" + (l.L - l.OwnerRect.Left), idx, l.L + dx, l.R + dx, l.Y + dy, now.Left);
            }
            foreach (var l in LedgeMap.Visual)
                res.Add(Tuple.Create("v:" + l.Y + ":" + l.L, l.L, l.R, l.Y));
            return res;
        }

        static int IndexOf(List<Win> wins, IntPtr h)
        {
            for (int i = 0; i < wins.Count; i++) if (wins[i].H == h) return i;
            return -1;
        }

        // Pierwsza powierzchnia przecieta przy ruchu w dol z oldF do newF.
        // solidOnly: tylko podloga i okna (dla przedmiotow - pilki, jablek)
        public static Support FindLanding(IPet self, int cx, int oldF, int newF) { return FindLanding(self, cx, oldF, newF, false); }

        public static Support FindLanding(IPet self, int cx, int oldF, int newF, bool solidOnly)
        {
            int floor = FloorAt(cx, oldF);
            Support best = null;
            int bestY = int.MaxValue;
            if (newF >= floor) { best = FloorSupport(floor); bestY = floor; }
            var wins = WinScan.Scan();

            for (int i = 0; i < wins.Count && LedgeMap.UseWindows; i++)
            {
                Rectangle r = wins[i].R;
                if (r.Top <= oldF || r.Top > newF || r.Top >= bestY || r.Top > floor) continue;
                if (cx < r.Left || cx >= r.Right) continue;
                if (!WinScan.EdgeVisible(wins, i, cx, r.Top)) continue;
                best = new Support { Kind = Support.Window, Owner = wins[i].H, OwnerRect = r, Y = r.Top, Label = "okno" };
                bestY = r.Top;
            }

            foreach (var l in LedgeMap.Elements)
            {
                if (solidOnly) break;
                int idx = IndexOf(wins, l.Owner);
                if (idx < 0) continue;
                Rectangle now = wins[idx].R;
                if (now.Size != l.OwnerRect.Size) continue;
                int dx = now.Left - l.OwnerRect.Left, dy = now.Top - l.OwnerRect.Top;
                int y = l.Y + dy;
                if (y <= oldF || y > newF || y >= bestY || y > floor) continue;
                if (cx < l.L + dx || cx > l.R + dx) continue;
                if (!WinScan.EdgeVisible(wins, idx, cx, y)) continue;
                best = new Support
                {
                    Kind = Support.Element, Owner = l.Owner, OwnerRect = now,
                    RelY = y - now.Top, RelL = l.L + dx - now.Left, RelR = l.R + dx - now.Left,
                    Y = y, Label = l.Label
                };
                bestY = y;
            }

            // kabel lampek choinkowych jako linka
            if (!solidOnly && Lights.CableWalk && Lights.Shown)
                foreach (var ls in Lights.Strings)
                {
                    int cy;
                    if (!Lights.CableY(ls, cx, out cy)) continue;
                    if (cy <= oldF || cy > newF || cy >= bestY || cy > floor) continue;
                    best = new Support { Kind = Support.Cable, Wire = ls, Y = cy, Label = "kabel lampek" };
                    bestY = cy;
                }

            foreach (var l in LedgeMap.Visual)
            {
                if (solidOnly) break;
                if (l.Y <= oldF || l.Y > newF || l.Y >= bestY || l.Y > floor) continue;
                if (cx < l.L || cx > l.R) continue;
                best = new Support { Kind = Support.Visual, Y = l.Y, L = l.L, R = l.R, Label = l.Label };
                bestY = l.Y;
            }

            // zwierzaki nie staja na sobie nawzajem (ani nie spia na koledze): przelatuja obok i laduja nizej
            if (PetsCanStack) foreach (var p in World.Pets())
            {
                if (p == self || !p.Grounded || p.SupportMount == self) continue;
                int top = p.TopY, hw = PlatformHalf(p);
                if (top <= oldF || top > newF || top >= bestY) continue;
                if (Math.Abs(cx - p.CX) > hw) continue;
                best = new Support { Kind = Support.Pet, Mount = p, MountCX = p.CX, Y = top, Label = "plecy kolegi" };
                bestY = top;
            }

            if (best != null) best.Stamp = Environment.TickCount;
            return best;
        }

        // 0 = na dole ekranu, 1 = na samej gorze
        public static double Height01(int cx, int feet)
        {
            var wa = Screen.FromPoint(new Point(cx, Math.Max(feet - 1, 0))).WorkingArea;
            return Math.Max(0, Math.Min(1, (wa.Bottom - feet) / (double)Math.Max(1, wa.Height)));
        }

        public static int PlatformHalf(IPet p) { return Math.Max(6, (int)(p.BodyWidth * 0.3)); }

        // Sprawdza, czy podloze dalej jest pod stopami; zwraca przesuniecie (jazda z oknem / kolega).
        public static bool Validate(Support s, int cx, int feet, out int dx, out int newFeet)
        {
            dx = 0; newFeet = feet;
            if (s == null) return false;
            // wylaczony rodzaj polki: zwierzak z niej spada
            if (s.Kind == Support.Window && !LedgeMap.UseWindows) return false;
            if (s.Kind == Support.Element && !LedgeMap.UseElements) return false;
            if (s.Kind == Support.Visual && !LedgeMap.UseVisual) return false;
            switch (s.Kind)
            {
                case Support.Floor:
                    {
                        int fl = FloorAt(cx, feet);
                        if (fl > feet + 1) return false;
                        newFeet = fl;
                        return true;
                    }
                case Support.Window:
                    {
                        if (!Native.IsWindow(s.Owner)) return false;
                        var wins = WinScan.Scan();
                        int idx = IndexOf(wins, s.Owner);
                        if (idx < 0) return false;
                        Rectangle r = wins[idx].R;
                        if (r != s.OwnerRect)
                        {
                            if (r.Width == s.OwnerRect.Width) dx = r.Left - s.OwnerRect.Left;
                            s.OwnerRect = r;
                        }
                        newFeet = r.Top;
                        int ncx = cx + dx;
                        if (ncx < r.Left || ncx >= r.Right) return false;
                        if (!WinScan.EdgeVisible(wins, idx, ncx, r.Top)) return false;
                        return r.Top <= FloorAt(ncx, r.Top);
                    }
                case Support.Element:
                    {
                        if (!Native.IsWindow(s.Owner)) return false;
                        var wins = WinScan.Scan();
                        int idx = IndexOf(wins, s.Owner);
                        if (idx < 0) return false;
                        Rectangle r = wins[idx].R;
                        if (r != s.OwnerRect)
                        {
                            if (r.Size != s.OwnerRect.Size) return false;   // zmiana rozmiaru = inny uklad
                            dx = r.Left - s.OwnerRect.Left;
                            s.OwnerRect = r;
                        }
                        int y = r.Top + s.RelY, ncx = cx + dx;
                        newFeet = y;
                        if (ncx < r.Left + s.RelL || ncx > r.Left + s.RelR) return false;
                        if (!WinScan.EdgeVisible(wins, idx, ncx, y)) return false;
                        int scanned = LedgeMap.OwnerScanTick(s.Owner);
                        if (scanned - s.Stamp > 0)
                        {
                            if (!LedgeMap.HasElement(s.Owner, r, s.RelY, ncx - r.Left)) return false;
                            s.Stamp = scanned;
                        }
                        return true;
                    }
                case Support.Visual:
                    {
                        if (cx < s.L || cx > s.R) return false;
                        if (LedgeMap.VisualTick - s.Stamp > 0)
                        {
                            var l = LedgeMap.VisualAt(cx, s.Y, 2);
                            if (l == null) return false;
                            s.Y = l.Y; s.L = l.L; s.R = l.R; s.Stamp = LedgeMap.VisualTick;
                        }
                        newFeet = s.Y;
                        return true;
                    }
                case Support.Cable:
                    {
                        if (!Lights.CableWalk || !Lights.Shown || s.Wire == null || s.Wire.IsDisposed || !Lights.Strings.Contains(s.Wire)) return false;
                        int cy;
                        if (!Lights.CableY(s.Wire, cx, out cy)) return false;
                        if (Math.Abs(cy - feet) > 24) return false;          // za stromo - zsuwa sie
                        newFeet = cy; s.Y = cy;
                        return true;
                    }
                case Support.Pet:
                    {
                        var m = s.Mount;
                        if (m == null || !m.Alive || !m.Grounded) return false;
                        dx = m.CX - s.MountCX;
                        s.MountCX = m.CX;
                        newFeet = m.TopY;
                        return Math.Abs(cx + dx - m.CX) <= PlatformHalf(m);
                    }
            }
            return false;
        }

        // Zasieg podloza w poziomie (do decyzji na krawedzi).
        public static bool Extent(Support s, out int l, out int r)
        {
            l = r = 0;
            if (s == null) return false;
            switch (s.Kind)
            {
                case Support.Window: l = s.OwnerRect.Left; r = s.OwnerRect.Right; return true;
                case Support.Element: l = s.OwnerRect.Left + s.RelL; r = s.OwnerRect.Left + s.RelR; return true;
                case Support.Visual: l = s.L; r = s.R; return true;
                case Support.Cable:
                    if (s.Wire == null || s.Wire.Samples.Count < 2) return false;
                    l = (int)s.Wire.Samples.Min(q => q.X); r = (int)s.Wire.Samples.Max(q => q.X); return true;
                case Support.Pet:
                    if (s.Mount == null) return false;
                    int hw = PlatformHalf(s.Mount);
                    l = s.Mount.CX - hw; r = s.Mount.CX + hw; return true;
            }
            return false;
        }

        // Cel skoku: pozioma krawedz powyzej (okno, element programu lub krawedz z obrazu).
        public static bool FindJumpTarget(int cx, int feet, int facing, int maxUp, int maxDx, int halfW, int petH, out int tx, out int ty, out string label)
        {
            tx = ty = 0; label = "";
            var wins = WinScan.Scan();
            var cands = new List<Tuple<int, int, string, int>>();   // x, y, opis, waga
            Action<int, int, int, string, Func<int, bool>> consider = (l, r, y, lab, visible) =>
            {
                if (y >= feet - 20 || y < feet - maxUp) return;
                int lo = l + halfW, hi = r - halfW;
                if (lo >= hi) return;
                int want = cx + facing * maxDx / 2;
                int x = Math.Max(lo, Math.Min(hi, want));
                if (Math.Abs(x - cx) > maxDx) return;
                if (y - petH <= Screen.FromPoint(new Point(x, y)).Bounds.Top) return;   // musi sie zmiescic nad krawedzia
                if (!visible(x)) return;
                int weight = Math.Sign(x - cx) == facing ? 3 : 1;
                cands.Add(Tuple.Create(x, y, lab, weight));
            };
            for (int i = 0; i < wins.Count && LedgeMap.UseWindows; i++)
            {
                int ii = i;
                Rectangle r = wins[i].R;
                consider(r.Left, r.Right, r.Top, "okno", x => WinScan.EdgeVisible(wins, ii, x, r.Top));
            }
            foreach (var l in LedgeMap.Elements)
            {
                int idx = IndexOf(wins, l.Owner);
                if (idx < 0) continue;
                Rectangle now = wins[idx].R;
                if (now.Size != l.OwnerRect.Size) continue;
                int dx = now.Left - l.OwnerRect.Left, y = l.Y + now.Top - l.OwnerRect.Top;
                consider(l.L + dx, l.R + dx, y, l.Label, x => WinScan.EdgeVisible(wins, idx, x, y));
            }
            foreach (var l in LedgeMap.Visual) consider(l.L, l.R, l.Y, l.Label, x => true);
            if (cands.Count == 0) return false;
            int total = 0;
            foreach (var c in cands) total += c.Item4;
            int pick = Ledges.Rnd.Next(total);
            foreach (var c in cands)
            {
                pick -= c.Item4;
                if (pick < 0) { tx = c.Item1; ty = c.Item2; label = c.Item3; return true; }
            }
            return false;
        }
    }
}
