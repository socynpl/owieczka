// "Dusza" 5/9: sny, dziennik i listy.
// Projekt: projekt-dusza.md, rozdzialy 6.2, 6.4, 6.5.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // koperta z listem: lezy na ziemi, klikniecie otwiera kartke
    class Envelope : Prop
    {
        public static readonly List<Envelope> Open = new List<Envelope>();
        readonly Note2 note; readonly string from;
        public Envelope(Note2 note, string from, int cx, int k) : base("list", cx, 14, 10, k)
        {
            this.note = note; this.from = from;
            Open.Add(this);
            FormClosed += (s, e) => Open.Remove(this);
        }
        public override int State { get { return 0; } set { } }
        public override bool Persist { get { return false; } }
        public override bool Unique { get { return false; } }
        protected override void Render(Graphics g)
        {
            if (Przedmioty.DrawAt(g, "koperta", LW / 2f, LH, LW / 200f)) return;      // rysunkowa koperta z pieczecia
            F(g, Color.FromArgb(40, 36, 50), 0, 1, 14, 9);
            F(g, Color.FromArgb(250, 246, 232), 1, 2, 12, 7);
            using (var pen = new Pen(Color.FromArgb(170, 150, 120), 1)) { g.DrawLine(pen, 1, 2, 7, 6); g.DrawLine(pen, 13, 2, 7, 6); }
            F(g, Color.FromArgb(215, 50, 60), 6, 5, 2, 2);
        }
        protected override void Used()
        {
            note.Read = true;
            LetterForm.ShowLetter(from, note);
            Dzwieki.Play("papier");
            Close();
        }
    }

    class LetterForm : Form
    {
        public static void ShowLetter(string from, Note2 n)
        {
            var f = new LetterForm(from, n);
            f.Show();
        }
        LetterForm(string from, Note2 n)
        {
            Text = "List od: " + from; StartPosition = FormStartPosition.CenterScreen; FormBorderStyle = FormBorderStyle.FixedToolWindow;
            ClientSize = new Size(400, 300); BackColor = Color.FromArgb(214, 196, 160); TopMost = true; DoubleBuffered = true;
            text = n.Text + "\r\n\r\n" + n.When.ToString("d MMMM, HH:mm");
            paper = Przedmioty.Has("kartka");
            if (!paper)
            {
                BackColor = Color.FromArgb(250, 246, 232); ClientSize = new Size(380, 230);
                var l = new Label { Text = text, Font = new Font("Segoe UI", 11f), ForeColor = Color.FromArgb(60, 50, 40), Dock = DockStyle.Fill, Padding = new Padding(22) };
                Controls.Add(l);
            }
        }
        readonly string text; readonly bool paper;
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            if (!paper) return;
            var g = e.Graphics; g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            var r = new RectangleF(10, 8, ClientSize.Width - 20, ClientSize.Height - 16);
            Przedmioty.Draw(g, "kartka", r);                                   // kartka listu
            Przedmioty.Draw(g, "koperta", new RectangleF(ClientSize.Width - 92, ClientSize.Height - 66, 72, 45), 200);   // koperta w rogu kartki
            using (var f = new Font("Segoe UI", 11f))
            using (var b = new SolidBrush(Color.FromArgb(60, 50, 40)))
                g.DrawString(text, f, b, new RectangleF(r.X + 26, r.Y + 24, r.Width - 52, r.Height - 70));
        }
    }

    partial class Life
    {
        class DreamNoun { public string Nom, Acc; public int G; }
        static DreamNoun DN(string nom, string acc, int g) { return new DreamNoun { Nom = nom, Acc = acc, G = g }; }

        DreamNoun NounOf(Mind m, Episode ep)
        {
            switch (ep.Type)
            {
                case "jablko": case "jablonka": case "jablko_z_nieba": case "dzielenie": return DN("wielkie jabłko", "wielkie jabłko", 3);
                case "ptak": case "ptak_sploszony": case "ptak_nasionko": return DN("ptak", "ptaka", 1);
                case "choinka": case "choinka_gotowa": case "choinka_ty": return DN("choinka", "choinkę", 2);
                case "ognisko": case "drewno": case "ogien_ty": return DN("ognisko", "ognisko", 3);
                case "snieg": return DN("śnieg", "śnieg", 1);
                case "pilka": case "pilka_cios": return DN("piłka", "piłkę", 2);
                case "domek_krok": case "domek_gotowy": case "domek_ty": return DN("domek", "domek", 1);
                case "kocyk": case "kocyk_grzanie": case "szycie": return DN("kocyk", "kocyk", 1);
                case "kapiel": return DN("balia", "balię", 2);
                case "muzyka": case "ulubiony_utwor": case "kolysanka": return DN("muzyka", "muzykę", 2);
                case "fajerwerki": return DN("spadająca gwiazda", "spadającą gwiazdę", 2);
                case "kret": return DN("kret", "kreta", 1);
                case "roslina": case "sadzenie": case "drzewo": case "podlanie": return DN("drzewo", "drzewo", 3);
                case "znalezisko": return DN("skarb", "skarb", 1);
                case "glaskanie": case "drapanie": case "pochwala": case "prosba_ok": return DN("Twoja ręka", "Twoją rękę", 2);
            }
            string o = ep.Who == m.T.Name ? ep.Whom : ep.Who;
            if (!string.IsNullOrEmpty(o) && o != "Ty") return DN(o, NameCase(o, 3), GenderOf(o));
            return null;
        }

        static readonly string[][] dreamVerbs =
        {
            new[] { "niósł", "niosła", "niosło" }, new[] { "gonił", "goniła", "goniło" }, new[] { "chował", "chowała", "chowało" },
            new[] { "ogrzewał", "ogrzewała", "ogrzewało" }, new[] { "tulił", "tuliła", "tuliło" }, new[] { "wołał", "wołała", "wołało" }, new[] { "malował", "malowała", "malowało" }
        };
        static readonly string[] dreamTails = { "", "", ", a wszystko było z waty", ", a ekran nie miał końca", ", a ja umia[łem|łam] latać", ", i nikt się nie dziwił" };

        void MakeDream(IPet p, Mind m, List<Episode> today)
        {
            m.LastDream = ""; m.DreamBad = false; m.DreamIcons = new string[0];
            var pool = today.OrderByDescending(x => x.Importance).Take(5).ToList();
            if (pool.Count < 2) pool.AddRange(m.Epi.Where(x => PublicEpisode(x) && !x.Misty && x.Type != "wniosek").OrderByDescending(x => Strength(x)).Take(3));
            bool bad = m.Stress > 0.6 || today.Any(x => x.Emotion == EFear && x.EmoStr > 0.6) && rnd.Next(2) == 0;
            if (bad && m.Fears.Count > 0)
            {
                string f = m.Fears[rnd.Next(m.Fears.Count)];
                m.DreamBad = true;
                m.LastDream = f == "huk" ? "wielki huk gonił mnie po całym ekranie" : f == "wysokość" ? "spada[łem|łam] z bardzo wysoka" : f == "samotność" ? "wszyscy gdzieś zniknęli"
                            : f == "kąpiel" ? "balia rosła i rosła" : "zgasły wszystkie lampki";
                m.DreamIcons = new[] { "moon", "!" };
                m.Stress = Math.Min(1, m.Stress + 0.05);
            }
            else
            {
                DreamNoun a = null, b = null; Episode ea = null, eb = null;
                foreach (var ep in pool.OrderBy(x => rnd.Next()))
                {
                    var n = NounOf(m, ep); if (n == null) continue;
                    if (a == null) { a = n; ea = ep; } else if (n.Nom != a.Nom) { b = n; eb = ep; break; }
                }
                if (a == null || b == null) return;
                var v = dreamVerbs[rnd.Next(dreamVerbs.Length)];
                m.LastDream = a.Nom + " " + v[Math.Max(0, a.G - 1)] + " " + b.Acc + dreamTails[rnd.Next(dreamTails.Length)];
                m.DreamIcons = new[] { TypeInfo(ea.Type).Icon, TypeInfo(eb.Type).Icon };
            }
            m.LastDream = Resolve(m, m.LastDream, null);
            m.Dreams.Add(new Note2 { When = SoulNow, Text = (m.DreamBad ? "Zły sen: " + m.LastDream : Cap(m.LastDream)) + "." });
            m.DreamShowAt = Environment.TickCount + 3000;
            Social.Log("dusza: SEN " + m.T.Name + (m.DreamBad ? " (zly)" : "") + ": " + m.LastDream);
        }

        void DreamTick(IPet p, Mind m, int now)
        {
            if (!m.Consolidated || m.DreamIcons.Length == 0 || now - m.DreamShowAt < 0) return;
            m.DreamShowAt = now + 22000 + rnd.Next(10000);
            DreamBubble.Show(p, m.DreamIcons);
        }

        public static string Cap(string s) { return string.IsNullOrEmpty(s) ? s : char.ToUpper(s[0]) + s.Substring(1); }

        // ------------------------------------------------- dziennik: kilka zdan o dniu, z wlasnej perspektywy
        void WriteDiary(IPet p, Mind m, List<Episode> today)
        {
            DateTime day = SoulNow.Date;
            if (m.Diary.Any(d => d.When.Date == day) || today.Count < 3) return;
            int st = Stage(m);
            var pick = today.OrderByDescending(x => x.Importance * (0.6 + x.EmoStr)).Take(st <= 2 ? 2 : st == 3 ? 3 : 5).OrderBy(x => x.When).ToList();
            var parts = new List<string>();
            foreach (var ep in pick)
            {
                string fr = PhraseOf(m, ep);
                if (ep.Source == "widz") fr = "widzia[łem|łam], jak " + fr;
                else if (ep.Source.StartsWith("slysz")) fr = "podobno " + fr;
                if (st >= 4 && ep.Emotion == ESad || st >= 4 && ep.Emotion == EAnger) fr += " i było mi z tym źle";
                else if (st >= 3 && ep.Emotion == EPain) fr += ", bardzo bolało";
                else if (st >= 4 && ep.Emotion == EPride) fr += ", jestem z siebie dumn[y|a]";
                string sent = Cap(Resolve(m, fr, null)) + ".";
                if (!parts.Contains(sent)) parts.Add(sent);
            }
            double v = m.T.Happy;
            if (st >= 3 && m.Suffer > 0.5) parts.Add(st >= 4 ? "Było mi dziś bardzo ciężko i nie umiem tego lepiej napisać." : "Było mi ciężko.");
            else if (st >= 3) parts.Add(v > 0.65 ? "To był dobry dzień." : v < 0.35 ? "Jutro będzie lepiej." : "Zwykły dzień.");
            m.Diary.Add(new Note2 { When = SoulNow, Text = string.Join(" ", parts.ToArray()) });
            if (p.Alive && p.Free && !p.Sleeping) p.Play("write");
            Social.Log("dusza: DZIENNIK " + m.T.Name + ": " + m.Diary[m.Diary.Count - 1].Text);
        }

        // ------------------------------------------------- listy: gdy program dzialal, a Ciebie dlugo nie bylo
        void LetterTick(List<IPet> all, int now)
        {
            if (now - soulAwaySince < 20 * 60000 || !worldTimers.Due("letters", now, 30000) || Envelope.Open.Count >= 2) return;
            foreach (var p in all)
            {
                var m = MindOf(p);
                if (Stage(m) < 2 || (DateTime.Now - m.LastLetter).TotalHours < 12) continue;
                DateTime since = SoulNow.AddMilliseconds(-(now - soulAwaySince) * SoulSpeed);
                var ep = m.Epi.Concat(m.Work).Where(x => PublicEpisode(x) && !x.Misty && x.When >= since && x.Importance > 0.6 && x.Type != "wniosek" && x.Type != "ty_znikasz" && x.Type != "odejscie" && x.Who != "Ty" && (TypeInfo(x.Type) == null || !TypeInfo(x.Type).Has('U'))).OrderByDescending(x => x.Importance).FirstOrDefault();
                if (ep == null) continue;
                m.LastLetter = DateTime.Now;
                int st = Stage(m);
                string body = st <= 2 ? Cap(PhraseOf(m, ep)) + "!" : "Kiedy Cię nie było, " + PhraseOf(m, ep) + ". " + (m.T.Happy > 0.5 ? "Opowiem Ci więcej, kiedy będziesz." : "Chcę Ci o tym opowiedzieć.");
                var n = new Note2 { When = DateTime.Now, Text = Resolve(m, body, null) + "\r\n\r\n— " + m.T.Name };
                m.Letters.Add(n);
                var env = new Envelope(n, m.T.Name, p.CX + p.Facing * p.BodyWidth, ScaleK);
                env.Start();
                Social.Log("dusza: LIST " + m.T.Name + ": " + n.Text.Replace("\r\n", " "));
                return;
            }
        }

        void ShowLetters(List<IPet> all)
        {
            foreach (var e in Envelope.Open) { var p = all.Where(q => q.Free).OrderBy(q => Math.Abs(q.CX - e.CX)).FirstOrDefault(); if (p != null) p.FaceTo(Math.Sign(e.CX - p.CX)); }
        }
    }
}
