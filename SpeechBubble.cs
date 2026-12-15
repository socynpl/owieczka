// "Dusza" 7/9: dymki - mowa (z ogonkiem), mysl (chmurka, kursywa), pytanie (z przyciskami), sen (ikonki).
// Projekt: projekt-dusza.md, rozdzial 4.1.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Windows.Forms;

namespace Owieczka
{
    class SpeechBubble : AlphaForm
    {
        static readonly Dictionary<IPet, SpeechBubble> active = new Dictionary<IPet, SpeechBubble>();
        // zwierzak czeka na odpowiedz czlowieka: stoi w miejscu, zeby dalo sie trafic w przycisk
        public static bool Asking(IPet p) { SpeechBubble b; return p != null && active.TryGetValue(p, out b) && !b.IsDisposed && b.onAnswer != null && !b.answered; }
        public static bool Has(IPet p) { SpeechBubble b; return p != null && active.TryGetValue(p, out b) && !b.IsDisposed; }

        readonly IPet pet; readonly Bitmap bmp; readonly Timer timer;
        readonly List<KeyValuePair<Rectangle, string>> buttons = new List<KeyValuePair<Rectangle, string>>();
        readonly Action<string> onAnswer;
        readonly int life; int age; bool answered;
        int left, top;

        static GraphicsPath Round(RectangleF r, float rad)
        {
            var p = new GraphicsPath(); float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90); p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90); p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure(); return p;
        }

        readonly bool supportOnly;
        Action onDismiss;
        public static void DismissAction(IPet p,Action fn)
        {
            SpeechBubble b;
            if (active.TryGetValue(p,out b) && b.supportOnly && !b.IsDisposed) b.onDismiss=fn;
        }
        SpeechBubble(IPet pet, string text, bool thought, string[] btn, Action<string> onAnswer,bool support)
        {
            this.pet = pet; this.onAnswer = onAnswer; supportOnly=support;
            Text = "dymek";
            CacheBitmap = true;
            var ink = Color.FromArgb(40, 36, 50);
            using (var font = new Font("Segoe UI", 10f, thought ? FontStyle.Italic : FontStyle.Regular))
            using (var bfont = new Font("Segoe UI", 9f, FontStyle.Bold))
            using (var probe = new Bitmap(1, 1))
            using (var pg = Graphics.FromImage(probe))
            {
                pg.TextRenderingHint = TextRenderingHint.AntiAlias;
                var ts = pg.MeasureString(text, font, 250);
                int tw = (int)Math.Ceiling(ts.Width) + 2, th = (int)Math.Ceiling(ts.Height);
                int bw = 0, bh = 0;
                var bsz = new List<Size>();
                if (btn != null)
                {
                    foreach (var b in btn) { var s = pg.MeasureString(b, bfont); var z = new Size((int)s.Width + 16, (int)s.Height + 8); bsz.Add(z); bw += z.Width + 6; bh = Math.Max(bh, z.Height); }
                    bw -= 6;
                }
                int pad = 10, tail = 12;
                int w = Math.Max(Math.Max(tw, bw), 40) + pad * 2, h = th + pad * 2 + (btn != null ? bh + 8 : 0);
                bmp = new Bitmap(w + 2, h + tail + 2, PixelFormat.Format32bppArgb);
                using (var g = Graphics.FromImage(bmp))
                {
                    g.SmoothingMode = SmoothingMode.AntiAlias; g.TextRenderingHint = TextRenderingHint.AntiAlias;
                    var body = new RectangleF(1, 1, w - 1, h - 1);
                    var fill = thought ? Color.FromArgb(244, 244, 250) : Color.White;
                    using (var path = Round(body, thought ? 16 : 9))
                    using (var fb = new SolidBrush(fill))
                    using (var pen = new Pen(ink, 2f))
                    {
                        if (thought)
                        {
                            // chmurka: dwa babelki zamiast ogonka
                            g.FillEllipse(fb, w / 2 - 5, h - 1, 9, 7); g.DrawEllipse(pen, w / 2 - 5, h - 1, 9, 7);
                            g.FillEllipse(fb, w / 2 - 1, h + 7, 5, 4); g.DrawEllipse(pen, w / 2 - 1, h + 7, 5, 4);
                            g.FillPath(fb, path); g.DrawPath(pen, path);
                        }
                        else
                        {
                            var tp = new[] { new PointF(w / 2f - 7, h - 2), new PointF(w / 2f + 7, h - 2), new PointF(w / 2f, h + tail - 2) };
                            g.FillPath(fb, path); g.DrawPath(pen, path);
                            g.FillPolygon(fb, tp);
                            g.DrawLine(pen, tp[0], tp[2]); g.DrawLine(pen, tp[1], tp[2]);
                            using (var cover = new Pen(fill, 3f)) g.DrawLine(cover, tp[0].X + 2, h - 1, tp[1].X - 2, h - 1);
                        }
                    }
                    using (var tb = new SolidBrush(thought ? Color.FromArgb(95, 92, 110) : ink))
                        g.DrawString(text, font, tb, new RectangleF(pad, pad, tw + 2, th + 2));
                    if (btn != null)
                    {
                        int x = (w - bw) / 2, y = pad + th + 6;
                        for (int i = 0; i < btn.Length; i++)
                        {
                            var r = new Rectangle(x, y, bsz[i].Width, bsz[i].Height);
                            using (var path = Round(r, 6))
                            using (var fb = new SolidBrush(Color.FromArgb(70, 120, 225)))
                                g.FillPath(fb, path);
                            using (var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                                g.DrawString(btn[i], bfont, Brushes.White, r, sf);
                            buttons.Add(new KeyValuePair<Rectangle, string>(r, btn[i]));
                            x += r.Width + 6;
                        }
                    }
                }
            }
            string dump = Environment.GetEnvironmentVariable("OWIECZKA_DYMEK");        // tylko do testow wygladu
            if (!support && !string.IsNullOrEmpty(dump)) try { bmp.Save(dump + (thought ? "-mysl" : btn != null ? "-pytanie" : "-mowa") + ".png"); } catch (Exception) { }
            life = btn != null ? 25000 : Math.Min(9000, 2600 + text.Length * 60);
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Follow();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (timer!=null) { timer.Stop(); timer.Dispose(); }
                if (bmp!=null) bmp.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        void Follow()
        {
            age += 30;
            if (age > life || !pet.Alive)
            {
                timer.Stop();
                if (onAnswer != null && !answered) { answered = true; try { onAnswer(null); } catch (Exception) { } }
                Close(); return;
            }
            byte a = (byte)(age > life - 300 ? 255 * (life - age) / 300 : age < 150 ? 255 * age / 150 : 255);
            var scr = Screen.FromPoint(new Point(pet.CX, pet.TopY)).Bounds;
            left = Math.Max(scr.Left + 2, Math.Min(scr.Right - bmp.Width - 2, pet.CX - bmp.Width / 2));
            top = Math.Max(scr.Top + 2, pet.TopY - bmp.Height - 4);
            Draw(bmp, a, left, top);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (onAnswer == null) {
                if (supportOnly) { var h=onDismiss; if(h!=null) h(); else age=life-300; }
                else age=life-300;
                return;
            }             // klikniecie zamyka zwykly dymek
            foreach (var b in buttons)
                if (b.Key.Contains(e.Location))
                {
                    answered = true; timer.Stop(); Close();
                    var life = Social.Instance != null ? Social.Instance.Life : null;
                    if (life != null) life.Wypowiedzial(pet, "ty", b.Value);
                    try { onAnswer(b.Value); } catch (Exception) { }
                    return;
                }
        }

        public static void Show(IPet p, string text, bool thought, string[] buttons, Action<string> onAnswer)
        {
            OpenBubble(p,text,thought,buttons,onAnswer,false);
        }
        public static void CloseSupport(IPet p)
        {
            SpeechBubble b;
            if (active.TryGetValue(p,out b) && !b.IsDisposed && b.supportOnly)
            { b.answered=true; b.timer.Stop(); b.Close(); }
        }
        public static void ShowSupport(IPet p,string text,string[] buttons,Action<string> answer)
        {
            OpenBubble(p,text,false,buttons,answer,true);
        }
        static void OpenBubble(IPet p,string text,bool thought,string[] buttons,Action<string> onAnswer,bool support)
        {
            if (p == null || !p.Alive || Life.IsFullNow()) return;
            SpeechBubble old;
            if (active.TryGetValue(p, out old) && !old.IsDisposed)
            {
                if (old.onAnswer != null && !old.answered) return;           // pytanie czeka na odpowiedz - nie przykrywaj go
                old.timer.Stop(); old.Close();
            }
            EmoteBubble.Hide(p);
            var b = new SpeechBubble(p, text, thought, buttons, onAnswer,support);
            active[p] = b;
            b.FormClosed += (s, a) => { SpeechBubble cur; if (active.TryGetValue(p, out cur) && cur == b) active.Remove(p); };
            b.Show();
            b.Follow();
            if (!b.IsDisposed) b.timer.Start();
            var life = Social.Instance != null ? Social.Instance.Life : null;
            if (life != null) life.Wypowiedzial(p, onAnswer != null && buttons != null && buttons.Length > 0 ? "pyta" : thought ? "mysli" : "mowi", text);
        }
    }

    // sen: chmurka z dwiema-trzema ikonkami nad spiacym zwierzakiem
    class DreamBubble : AlphaForm
    {
        readonly IPet pet; readonly Bitmap bmp; readonly Timer timer; int age;
        DreamBubble(IPet pet, string[] icons)
        {
            this.pet = pet;
            Text = "sen"; CacheBitmap = true;
            int k = EmoteBubble.K, gap = 2 * k, w = gap, h = 0;
            var sizes = new List<Size>();
            foreach (var ic in icons) { var s = EmoteBubble.IconSize(ic); sizes.Add(s); w += s.Width * k + gap; h = Math.Max(h, s.Height * k); }
            h += gap * 2;
            bmp = new Bitmap(w + 4, h + 16, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                using (var fb = new SolidBrush(Color.FromArgb(235, 236, 240, 255)))
                using (var pen = new Pen(Color.FromArgb(150, 150, 190), 2f))
                {
                    g.FillEllipse(fb, 2, 2, w, h); g.DrawEllipse(pen, 2, 2, w, h);
                    g.FillEllipse(fb, w / 2 - 4, h + 2, 8, 6); g.DrawEllipse(pen, w / 2 - 4, h + 2, 8, 6);
                    g.FillEllipse(fb, w / 2, h + 10, 4, 4); g.DrawEllipse(pen, w / 2, h + 10, 4, 4);
                }
                g.SmoothingMode = SmoothingMode.None;
                int x = gap + 2;
                for (int i = 0; i < icons.Length; i++) { EmoteBubble.PaintIcon(g, icons[i], x, 2 + (h - sizes[i].Height * k) / 2, k); x += sizes[i].Width * k + gap; }
            }
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) =>
            {
                age += 40;
                if (age > 5000 || !pet.Alive || !pet.Sleeping) { timer.Stop(); Close(); return; }
                byte a = (byte)(age > 4400 ? 230 * (5000 - age) / 600 : age < 600 ? 230 * age / 600 : 230);
                Draw(bmp, a, pet.CX - bmp.Width / 2, pet.TopY - bmp.Height - 6 * k - (int)(Math.Sin(age / 600.0) * 3));
            };
        }
        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                if (timer!=null) { timer.Stop(); timer.Dispose(); }
                if (bmp!=null) bmp.Dispose();
            }
            base.Dispose(disposing);
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public static void Show(IPet p, string[] icons)
        {
            if (p == null || !p.Alive || icons == null || icons.Length == 0) return;
            var b = new DreamBubble(p, icons);
            b.Show(); b.timer.Start();
        }
    }
}
