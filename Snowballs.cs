// Snowball throwing: when snow is falling pets throw snowballs at each other on their own.
// Also a "snowball fight" mode from the menu / controller. Hit pets react according to their traits.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    class Snowball : AlphaForm
    {
        public static readonly List<Snowball> All = new List<Snowball>();
        public const int Max = 10;
        public readonly IPet From, Target;
        public Action<Snowball, IPet> OnHit;
        double x, y, vx, vy;
        readonly double g;
        readonly int r, k, floor;
        int splat = -1, age;
        readonly Timer timer;
        static Bitmap ballBmp, splatBmp; static int bmpK;

        public Snowball(IPet from, IPet target, int k)
        {
            From = from; Target = target; this.k = Math.Max(1, k);
            r = 4 * this.k;
            g = 0.45 * this.k;
            Text = "śnieżka";
            CacheBitmap = true;
            x = from.CX + from.Facing * from.BodyWidth * 0.3;
            y = from.TopY + (from.Feet - from.TopY) * 0.25;
            floor = Screen.FromPoint(new Point(from.CX, Math.Max(0, from.Feet - 1))).WorkingArea.Bottom;
            // aim at the middle of the target, with a bit of error
            var rnd = new Random(GetHashCode() ^ Environment.TickCount);
            double tx = target.CX + rnd.Next(-target.BodyWidth / 2, target.BodyWidth / 2 + 1);
            double ty = target.TopY + (target.Feet - target.TopY) * 0.45;
            double dx = tx - x, dy = ty - y;
            double speed = 7.5 * this.k + rnd.NextDouble() * 2 * this.k;
            double T = Math.Max(10, Math.Abs(dx) / speed);
            vx = dx / T;
            vy = (dy - 0.5 * g * T * T) / T;
            MakeBitmaps(this.k);
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Step();
            All.Add(this);
            FormClosed += (s, e) => { timer.Stop(); All.Remove(this); };
        }

        protected override CreateParams CreateParams { get { var cp = base.CreateParams; cp.ExStyle |= 0x20; return cp; } }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        public void Launch() { Show(); Redraw(); timer.Start(); }

        static void MakeBitmaps(int k)
        {
            if (ballBmp != null && bmpK == k) return;
            bmpK = k;
            int R = 4 * k, S = 2 * R + 4;
            ballBmp = new Bitmap(S, S, PixelFormat.Format32bppArgb);
            using (var gr = Graphics.FromImage(ballBmp))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                var rc = new RectangleF(2, 2, 2 * R, 2 * R);
                using (var path = new GraphicsPath())
                {
                    path.AddEllipse(rc);
                    using (var br = new PathGradientBrush(path) { CenterColor = Color.White, SurroundColors = new[] { Color.FromArgb(255, 196, 216, 236) }, CenterPoint = new PointF(2 + R * 0.7f, 2 + R * 0.7f) })
                        gr.FillPath(br, path);
                }
                using (var pen = new Pen(Color.FromArgb(150, 120, 150, 185), Math.Max(1, k / 2f))) gr.DrawEllipse(pen, rc);
            }
            int W = 12 * k;
            splatBmp = new Bitmap(W, W, PixelFormat.Format32bppArgb);
            using (var gr = Graphics.FromImage(splatBmp))
            {
                gr.SmoothingMode = SmoothingMode.AntiAlias;
                var rnd = new Random(7);
                using (var br = new SolidBrush(Color.FromArgb(235, 255, 255, 255)))
                {
                    gr.FillEllipse(br, W / 2 - 2.5f * k, W / 2 - 2.5f * k, 5 * k, 5 * k);
                    for (int i = 0; i < 9; i++)
                    {
                        double a = i * Math.PI * 2 / 9 + rnd.NextDouble() * 0.4, d = (3 + rnd.NextDouble() * 2.5) * k;
                        float s = (float)((0.8 + rnd.NextDouble() * 1.2) * k);
                        gr.FillEllipse(br, (float)(W / 2 + Math.Cos(a) * d - s), (float)(W / 2 + Math.Sin(a) * d - s), 2 * s, 2 * s);
                    }
                }
            }
        }

        void Redraw()
        {
            if (splat >= 0)
            {
                byte a = (byte)Math.Max(0, 255 - splat * 30);
                Draw(splatBmp, a, (int)x - splatBmp.Width / 2, (int)y - splatBmp.Height / 2);
            }
            else Draw(ballBmp, 255, (int)x - ballBmp.Width / 2, (int)y - ballBmp.Height / 2);
        }

        void Step()
        {
            if (splat >= 0)
            {
                if (++splat > 8) Close(); else Redraw();
                return;
            }
            age++;
            x += vx; vy += g; y += vy;
            // hit any pet (other than the thrower)
            foreach (var p in World.Pets())
            {
                if (p == From || !p.Alive || p.Dragged) continue;
                if (Math.Abs(x - p.CX) < p.BodyWidth * 0.4 + r && y > p.TopY - r && y < p.Feet)
                {
                    splat = 0; Redraw();
                    Dzwieki.Play("sniezka-traf");
                    var h = OnHit; if (h != null) h(this, p);
                    return;
                }
            }
            if (y + r >= floor || age > 140 || (Target != null && y > Target.Feet + 60 && vy > 0))
            {
                if (y + r > floor) y = floor - r;
                splat = 0; Redraw();
                Dzwieki.Play("sniezka-traf", 200);
                return;
            }
            Redraw();
        }
    }

    partial class Life
    {
        public static bool SnowballsAuto = true;        // pets throw snowballs on their own when it snows
        readonly Dictionary<IPet, int> snowHits = new Dictionary<IPet, int>();
        int snowFightUntil, snowFightNext;

        public bool Throw(IPet from, IPet target)
        {
            if (Snowball.All.Count >= Snowball.Max || !from.Alive || !target.Alive || from == target || !from.Grounded || from.Dragged) return false;
            from.FaceTo(Math.Sign(target.CX - from.CX));
            if (!from.Play("throw") && !from.Play("stomp")) from.Bop();
            var b = new Snowball(from, target, ScaleK);
            b.OnHit = SnowHit;
            b.Launch();
            Dzwieki.Play("sniezka-rzut");
            Note(from, "snieg");
            Excite();
            return true;
        }

        void SnowHit(Snowball b, IPet p)
        {
            int n; snowHits.TryGetValue(b.From, out n); snowHits[b.From] = n + 1;
            var t = Of(p);
            if (b.From.Alive) { if (rnd.Next(100) < 50) EmoteBubble.Show(b.From, "star"); }
            Note(p, "hit");
            if (p.Sleeping)
            {
                p.WakeUp(); EmoteBubble.Show(p, "anger"); Bond(p, b.From, -0.04);
                Social.Log("snowball woke up " + t.Name);
                return;
            }
            if (t.Playful > 0.55 || snowFightUntil != 0)
            {
                EmoteBubble.Show(p, "snow");
                if (p.Play("hit")) Later(450, () => { if (p.Alive && !p.Sleeping) p.Play("shake"); });    // otrzepuje sie ze sniegu
                Bond(p, b.From, 0.02);
                IPet from = b.From;
                if (rnd.Next(100) < (snowFightUntil != 0 ? 45 : 35) && Cd(p, "odwet", Environment.TickCount, snowFightUntil != 0 ? 2500 : 15000)) Later(700 + rnd.Next(700), () => { if (p.Alive && from.Alive && !p.Sleeping) Throw(p, from); });   // throws back!
            }
            else if (t.Brave < 0.35)
            {
                p.Startle(Math.Sign(p.CX - b.From.CX) == 0 ? 1 : Math.Sign(p.CX - b.From.CX));
                EmoteBubble.Show(p, "sweat"); Cheer(p, -0.04);
            }
            else
            {
                if (rnd.Next(100) < 35) { p.Dizzy(); EmoteBubble.Show(p, "spiral"); }
                else { EmoteBubble.Show(p, Of(p).Happy < 0.35 ? "anger" : "snow"); if (p.Play("hit")) Later(450, () => { if (p.Alive && !p.Sleeping) p.Play("shake"); }); }
                Bond(p, b.From, Of(p).Happy < 0.35 ? -0.03 : 0.01);
            }
            Social.Log("snowball: " + Of(b.From).Name + " hit " + t.Name);
        }

        // called while thinking: playful pets throw snowballs when it snows
        bool MaybeSnowball(IPet p, List<IPet> all, int now)
        {
            if (!SnowballsAuto || SnowOverlay.Level == 0 || Of(p).Playful < 0.5) return false;
            if (rnd.Next(100) >= 6 + SnowOverlay.Level * 3 || !Cd(p, "sniezka", now, 12000)) return false;
            var targets = all.Where(o => o != p && o.Alive && !o.Dragged && Math.Abs(o.CX - p.CX) > 60 && Math.Abs(o.CX - p.CX) < 900 && Math.Abs(o.Feet - p.Feet) < 400).ToList();
            if (targets.Count == 0) return false;
            // mostly friends (for fun), sometimes a sleeper (prank)
            targets.RemoveAll(o => o.Sleeping);                 // spiacych sie nie budzi sniezka
            if (targets.Count == 0) return false;
            var tgt = targets.OrderByDescending(o => Affinity(p, o) + rnd.NextDouble() * 0.6).First();
            return Throw(p, tgt);
        }

        public void StartSnowFight(List<IPet> all)
        {
            snowFightUntil = Environment.TickCount + 45000;
            snowHits.Clear();
            foreach (var p in all) { if (p.Sleeping) p.WakeUp(); EmoteBubble.Show(p, "snow"); }
            Tray("Bitwa na śnieżki! 45 sekund.");
        }

        public bool SnowFightOn { get { return snowFightUntil != 0; } }

        void SnowFightTick(List<IPet> all, int now)
        {
            if (snowFightUntil == 0) return;
            Excite();
            if (now - snowFightUntil >= 0)
            {
                snowFightUntil = 0;
                if (snowHits.Count == 0) { Tray("Koniec bitwy na śnieżki – nikt nie trafił!"); return; }
                int best = snowHits.Values.Max();
                var champs = snowHits.Where(kv => kv.Value == best && kv.Key.Alive).Select(kv => kv.Key).ToList();
                foreach (var c in champs) { EmoteBubble.Show(c, "star"); c.Greet(); Cheer(c, 0.15); }
                Tray("Koniec bitwy! Najcelniej: " + string.Join(", ", champs.Select(c => Of(c).Name)) + " (" + best + " trafień)");
                return;
            }
            if (now - snowFightNext < 0) return;
            snowFightNext = now + 1100 + rnd.Next(1200);
            var ready = all.Where(p => p.Alive && p.Grounded && !p.Dragged && !p.Sleeping).ToList();
            if (ready.Count < 2) return;
            var a = ready[rnd.Next(ready.Count)];
            var others = ready.Where(o => o != a && Math.Abs(o.CX - a.CX) > 40).ToList();
            if (others.Count == 0) return;
            Throw(a, others.OrderBy(o => Math.Abs(o.CX - a.CX) + rnd.Next(500)).First());
        }
    }
}
