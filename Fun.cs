// Zabawki i bodzce: pilka do kopania i rzucania myszka, miernik dzwieku systemu (do tanca).

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Owieczka
{
    // To, czego "zycie" potrzebuje od aplikacji: tworzenie nowych zwierzakow i zmiana rozmiaru.
    interface IPetHost
    {
        IPet SpawnLike(IPet parent, int cx, int feet, bool baby);
        void SetBaby(IPet p, bool baby);
        void SpawnKind(string kind);
    }

    // ------------------------------------------------------- pilka
    class Ball : AlphaForm
    {
        public static readonly List<Ball> All = new List<Ball>();
        readonly int k, R;               // R - promien w pikselach ekranu
        double x, y, vx, vy, rot;        // x,y - srodek pilki
        Support sup;
        bool held;
        Point grab, lastCursor;
        readonly Timer timer;
        Bitmap bmp;
        public int Kicks;

        public int CX { get { return (int)x; } }
        public new int Bottom { get { return (int)y + R; } }
        public bool Grounded { get { return sup != null && !held; } }
        public bool Held { get { return held; } }
        public double Speed { get { return Math.Abs(vx) + Math.Abs(vy); } }
        public double VX { get { return vx; } }
        public int Radius { get { return R; } }

        public Ball(int cx, int top, int k)
        {
            this.k = k; R = 8 * k;
            x = cx; y = top;
            Text = "piłka";
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Step();
            All.Add(this);
            FormClosed += (s, e) => { timer.Stop(); All.Remove(this); };
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Start(double vx0, double vy0) { vx = vx0; vy = vy0; Show(); Redraw(); timer.Start(); }

        public void Kick(int dir, double power, double up)
        {
            if (held) return;
            vx = dir * power; vy = -up; sup = null;
            Kicks++;
            Dzwieki.Play("kopniecie", 150);
        }

        public void Bounce(double fx) { vx = vx * fx; vy = Math.Min(vy, -2 * k); sup = null; }

        static readonly Color[] stripes =
        {
            Color.FromArgb(225, 45, 50), Color.White, Color.FromArgb(40, 110, 220),
            Color.White, Color.FromArgb(250, 200, 30), Color.White
        };

        // ---- 24 klatki pelnego obrotu (grafika\pilka-klatki.png wkompilowana do programu, atlas 6 x 4):
        // wzor obraca sie z toczeniem, swiatlo i polysk zostaja w miejscu; rosnacy numer klatki = toczenie w prawo
        static Bitmap atlas; static bool atlasTried;
        static readonly Dictionary<string, Bitmap> frames = new Dictionary<string, Bitmap>();
        static Bitmap Frame(int i, int size)
        {
            if (!atlasTried)
            {
                atlasTried = true;
                try { using (var st = typeof(Ball).Assembly.GetManifestResourceStream("pilka-klatki.png")) if (st != null) atlas = new Bitmap(st); }
                catch (Exception) { atlas = null; }
            }
            if (atlas == null) return null;
            string key = i + "/" + size;
            Bitmap b;
            if (frames.TryGetValue(key, out b)) return b;
            int cw = atlas.Width / 6, ch = atlas.Height / 4;
            b = new Bitmap(size, size, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = System.Drawing.Drawing2D.PixelOffsetMode.HighQuality;
                g.DrawImage(atlas, new Rectangle(0, 0, size, size), new Rectangle((i % 6) * cw, (i / 6) * ch, cw, ch), GraphicsUnit.Pixel);
            }
            frames[key] = b;
            return b;
        }

        void Redraw()
        {
            const int n = 16;                      // siatka 16x16 "duzych pikseli"
            if (bmp == null) bmp = new Bitmap(n * k, n * k, PixelFormat.Format32bppArgb);
            int fi = ((int)Math.Floor(rot / (2 * Math.PI) * 24) % 24 + 24) % 24;
            var art = Frame(fi, n * k);
            if (art != null)
            {
                using (var g = Graphics.FromImage(bmp)) { g.Clear(Color.Transparent); g.DrawImageUnscaled(art, 0, 0); }
                Draw(bmp, 255, (int)x - bmp.Width / 2, (int)y - bmp.Height / 2);
                return;
            }
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Transparent);
                double c = (n - 1) / 2.0;
                for (int yy = 0; yy < n; yy++)
                    for (int xx = 0; xx < n; xx++)
                    {
                        double dx = xx - c, dy = yy - c, d = Math.Sqrt(dx * dx + dy * dy);
                        if (d > c + 0.3) continue;
                        Color col;
                        if (d > c - 0.7) col = Color.FromArgb(50, 40, 60);           // obrys
                        else if (d < 1.2) col = Color.White;                          // srodek
                        else
                        {
                            double a = Math.Atan2(dy, dx) + rot;
                            int seg = (int)Math.Floor((a / (2 * Math.PI)) * 6);
                            seg = ((seg % 6) + 6) % 6;
                            col = stripes[seg];
                            if (dx + dy < -c * 0.9) col = ControlPaint.Light(col, 0.4f);   // odblask
                        }
                        using (var br = new SolidBrush(col)) g.FillRectangle(br, xx * k, yy * k, k, k);
                    }
            }
            Draw(bmp, 255, (int)x - bmp.Width / 2, (int)y - bmp.Height / 2);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button == MouseButtons.Right) { Close(); return; }
            if (e.Button != MouseButtons.Left) return;
            held = true; sup = null;
            Point c = Cursor.Position;
            grab = new Point(c.X - (int)x, c.Y - (int)y);
            lastCursor = c;
            vx = vy = 0;
        }

        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (!held) return;
            held = false;
            double max = 14 * k;
            vx = Math.Max(-max, Math.Min(max, vx));
            vy = Math.Max(-max, Math.Min(max, vy));
        }

        void Step()
        {
            Rectangle vs = SystemInformation.VirtualScreen;
            double g = 0.35 * k;
            if (held)
            {
                Point c = Cursor.Position;
                vx = vx * 0.4 + (c.X - lastCursor.X) * 0.6;
                vy = vy * 0.4 + (c.Y - lastCursor.Y) * 0.6;
                lastCursor = c;
                x = c.X - grab.X; y = c.Y - grab.Y;
            }
            else if (sup == null)
            {
                int oldB = Bottom;
                vy = Math.Min(vy + g, 16 * k);
                x += vx; y += vy;
                rot += vx / R;
                if (x - R < vs.Left) { x = vs.Left + R; vx = -vx * 0.7; }
                if (x + R > vs.Right) { x = vs.Right - R; vx = -vx * 0.7; }
                if (y - R < vs.Top) { y = vs.Top + R; vy = Math.Abs(vy) * 0.5; }
                if (vy > 0)
                {
                    var l = Ground2.FindLanding(null, CX, oldB, Bottom, true);
                    if (l != null)
                    {
                        y = l.Y - R;
                        if (vy > 2.2 * k) { if (vy > 4 * k) Dzwieki.Play("pilka", 90); vy = -vy * 0.55; vx *= 0.9; }      // odbicie
                        else { vy = 0; sup = l; }
                    }
                    else if (y > vs.Bottom + 100) { Close(); return; }
                }
            }
            else
            {
                x += vx;
                rot += vx / R;
                vx *= 0.975;
                if (Math.Abs(vx) < 0.08) vx = 0;
                if (x - R < vs.Left) { x = vs.Left + R; vx = -vx * 0.7; }
                if (x + R > vs.Right) { x = vs.Right - R; vx = -vx * 0.7; }
                int dx, nf;
                if (Ground2.Validate(sup, CX, Bottom, out dx, out nf)) { x += dx; y = nf - R; }
                else { sup = null; vy = 0; }                                      // stoczyla sie z krawedzi
            }
            Collide();
            Redraw();
        }

        public static int Collisions;
        static readonly Random jitter = new Random();

        // zderzenia z innymi pilkami: rozsun nakladajace sie i wymien pedy (rowne masy, sprezystosc 0.85);
        // trzymana myszka pilka dziala jak sciana o nieskonczonej masie
        void Collide()
        {
            foreach (var o in All.ToArray())
            {
                if (o == this || o.IsDisposed) continue;
                double dx = o.x - x, dy = o.y - y, min = R + o.R;
                double d2 = dx * dx + dy * dy;
                if (d2 >= min * min) continue;
                double d = Math.Sqrt(d2);
                if (d < 0.01) { dx = jitter.NextDouble() - 0.5; dy = -1; d = Math.Sqrt(dx * dx + dy * dy); }
                if (Math.Abs(dx) < 0.5 && dy < 0) dx += jitter.NextDouble() < 0.5 ? -0.6 : 0.6;   // nie balansuj idealnie na czubku
                double nx = dx / d, ny = dy / d, overlap = min - d;
                if (held && o.held) continue;
                double wa = held ? 0 : o.held ? 1 : 0.5, wb = 1 - wa;
                x -= nx * overlap * wa; y -= ny * overlap * wa;
                o.x += nx * overlap * wb; o.y += ny * overlap * wb;
                double rv = (o.vx - vx) * nx + (o.vy - vy) * ny;
                if (rv < 0)
                {
                    const double e = 0.85;
                    double j = -(1 + e) * rv;
                    if (!held && !o.held) j /= 2;
                    if (!held) { vx -= j * nx; vy -= j * ny; }
                    if (!o.held) { o.vx += j * nx; o.vy += j * ny; }
                    if (-rv > 1.5 * k) { Collisions++; if (Collisions % 10 == 1) Social.Log("zderzenie pilek (" + Collisions + ")"); }
                }
                if (!held) sup = null;
                if (!o.held) o.sup = null;
            }
        }
    }

    // ------------------------------------------------------- glosnosc dzwieku systemu (Core Audio)
    static class AudioMeter
    {
        [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")] class MMDeviceEnumeratorCom { }

        [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDeviceEnumerator
        {
            [PreserveSig] int EnumAudioEndpoints(int dataFlow, int stateMask, out IntPtr devices);
            [PreserveSig] int GetDefaultAudioEndpoint(int dataFlow, int role, out IMMDevice endpoint);
        }

        [Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IMMDevice
        {
            [PreserveSig] int Activate(ref Guid iid, int clsCtx, IntPtr activationParams, [MarshalAs(UnmanagedType.IUnknown)] out object iface);
        }

        [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        interface IAudioMeterInformation
        {
            [PreserveSig] int GetPeakValue(out float peak);
        }

        static IAudioMeterInformation meter;
        static int nextTry;
        static bool broken;

        // 0..1, albo -1 gdy nie da sie odczytac
        public static float Peak()
        {
            if (broken) return -1;
            try
            {
                if (meter == null)
                {
                    if (Environment.TickCount - nextTry < 0) return -1;
                    nextTry = Environment.TickCount + 10000;
                    var en = (IMMDeviceEnumerator)new MMDeviceEnumeratorCom();
                    IMMDevice dev;
                    if (en.GetDefaultAudioEndpoint(0, 1, out dev) != 0 || dev == null) return -1;   // eRender, eMultimedia
                    Guid iid = typeof(IAudioMeterInformation).GUID;
                    object o;
                    if (dev.Activate(ref iid, 23, IntPtr.Zero, out o) != 0) return -1;
                    meter = (IAudioMeterInformation)o;
                }
                float p;
                if (meter.GetPeakValue(out p) != 0) { meter = null; return -1; }
                return p;
            }
            catch (InvalidCastException) { broken = true; return -1; }
            catch (Exception) { meter = null; return -1; }
        }
    }
}
