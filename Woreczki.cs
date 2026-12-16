// Woreczki zwierzakow (najwyzej 3 rzeczy), prezenty dla przyjaciol i dla Ciebie,
// rzecz niesiona w pyszczku do skrzyni (widoczna nad zwierzakiem).
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // rzecz w pyszczku: male okienko podazajace za zwierzakiem, dopoki ten ja niesie
    class Niesione : AlphaForm
    {
        readonly IPet p; readonly Func<bool> trwa; readonly int k;
        readonly Timer timer; readonly Bitmap bmp;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        public Niesione(IPet p, string item, int k, Func<bool> trwa)
        {
            this.p = p; this.trwa = trwa; this.k = k;
            Text = "niesione";
            bmp = new Bitmap(8 * k, 8 * k, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) ItemArt.Draw(g, item, new RectangleF(0, 0, 8 * k, 8 * k));
            timer = new Timer { Interval = 40 };
            timer.Tick += (s, e) => Follow();
            FormClosed += (s, e) => { timer.Stop(); bmp.Dispose(); };
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public void Start() { Show(); Follow(); timer.Start(); }
        void Follow()
        {
            if (IsDisposed) return;
            if (!p.Alive || !trwa()) { Close(); return; }
            var xp = p as XmlPet;
            bool hidden = xp != null && (xp.Veil || !xp.Visible);
            int x = p.CX + p.Facing * (int)(p.BodyWidth * 0.40), y = p.TopY + (p.Feet - p.TopY) / 5;
            Draw(bmp, (byte)(hidden ? 0 : 255), x - 4 * k, y - 4 * k);
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
    }

    partial class Life
    {
        public const int WoreczekMax = 3;
        readonly Dictionary<string, List<string>> woreczki = new Dictionary<string, List<string>>();
        readonly Dictionary<IPet, Niesione> niesione = new Dictionary<IPet, Niesione>();

        class Prezent { public IPet To; public string Item; public int Until; }
        readonly Dictionary<IPet, Prezent> prezenty = new Dictionary<IPet, Prezent>();
        int prezentAt;

        public List<string> Woreczek(IPet p)
        {
            string id = Of(p).Id; if (id == "") return null;
            List<string> l; if (!woreczki.TryGetValue(id, out l)) woreczki[id] = l = new List<string>();
            return l;
        }

        bool LoadWoreczek(string[] f)
        {
            if (f[0] != "woreczek" || f.Length < 3) return false;
            woreczki[f[1]] = f[2].Split(',').Where(s => s != "").Take(WoreczekMax).ToList();
            return true;
        }

        IEnumerable<string> SaveWoreczki()
        {
            foreach (var kv in woreczki) if (kv.Value.Count > 0) yield return "woreczek\t" + kv.Key + "\t" + string.Join(",", kv.Value);
        }

        static string Bier(string item) { string a; return FindAcc.TryGetValue(item, out a) ? a : item; }

        // znalezisko: czasem zwierzak chowa je do swojego woreczka zamiast do skrzyni
        bool DoWoreczka(IPet p, string item)
        {
            var w = Woreczek(p);
            if (w == null || w.Count >= WoreczekMax || Of(p).Baby) return false;
            int chance = item == "patyk" || item == "nasiono" ? 10 : 35;
            if (NeedsFast) chance *= 2;
            if (rnd.Next(100) >= chance) return false;
            w.Add(item);
            EmoteBubble.Show(p, "gem");
            Social.Log("chowa do woreczka: " + Of(p).Name + " - " + item + " (" + w.Count + "/" + WoreczekMax + ")");
            return true;
        }

        public string WoreczekOpis(IPet p)
        {
            var w = Woreczek(p); if (w == null) return null;
            return "Woreczek (" + w.Count + "/" + WoreczekMax + "): " + (w.Count == 0 ? "pusty" : string.Join(", ", w));
        }

        public void WoreczekDoSkrzyni(IPet p)
        {
            var w = Woreczek(p); if (w == null || w.Count == 0) return;
            foreach (var i in w) Give(i, 1);
            Social.Log("woreczek oprozniony do skrzyni: " + Of(p).Name + " - " + string.Join(", ", w));
            w.Clear();
        }

        // co sekunde (z WorldTick)
        void WoreczkiTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            // niesione rzeczy: pojawiaja sie w pyszczku, gdy zwierzak idzie z nimi do skrzyni
            foreach (var kv in carry)
            {
                string art = kv.Value.StartsWith(PamiatkaPrefix) ? kv.Value.Substring(PamiatkaPrefix.Length) : kv.Value;
                if (niesione.ContainsKey(kv.Key) || !FindAcc.ContainsKey(art)) continue;
                var pp = kv.Key; var it = kv.Value;
                var n = new Niesione(pp, art, ScaleK, () => { string c; return carry.TryGetValue(pp, out c) && c == it; });
                n.FormClosed += (s, e) => { Niesione x; if (niesione.TryGetValue(pp, out x) && x == s) niesione.Remove(pp); };
                niesione[pp] = n; n.Start();
            }
            // w drodze z prezentem do przyjaciela
            foreach (var kv in prezenty.ToList())
            {
                var p = kv.Key; var g = kv.Value; var w = Woreczek(p);
                if (!p.Alive || !g.To.Alive || g.To.Sleeping || now - g.Until >= 0 || w == null || !w.Contains(g.Item) || !SameFloorPets(p, g.To)) { prezenty.Remove(p); continue; }
                if (!p.Free || busy(p)) continue;
                int dx = g.To.CX - p.CX;
                if (Math.Abs(dx) <= (p.BodyWidth + g.To.BodyWidth) / 2 + 6 * ScaleK)
                {
                    prezenty.Remove(p);
                    w.Remove(g.Item);
                    var wt = Woreczek(g.To);
                    if (wt != null && wt.Count < WoreczekMax) wt.Add(g.Item); else Give(g.Item, 1);
                    if (dx != 0) p.FaceTo(Math.Sign(dx));
                    if (dx != 0) g.To.FaceTo(-Math.Sign(dx));
                    if (!p.Play("gift_give")) p.Bop();
                    g.To.Play("gift_get");
                    EmoteBubble.Show(p, "gift"); EmoteBubble.Show(g.To, "heart");
                    Bond(p, g.To, 0.12); Cheer(g.To, 0.15); Cheer(p, 0.1);
                    Social.Log("podarowal prezent: " + Of(p).Name + " -> " + Of(g.To).Name + " (" + g.Item + ")");
                    continue;
                }
                int nd; nudge.TryGetValue(p, out nd);
                if (now - nd >= 0) { nudge[p] = now + 1200; p.WalkTowards(Math.Sign(dx)); }
            }
            if (!worldTimers.Due("woreczki", now, NeedsFast ? 3000 : 20000) || now - prezentAt < 0) return;
            foreach (var p in all.OrderBy(x => rnd.Next()))
            {
                var w = Woreczek(p);
                if (w == null || w.Count == 0 || !p.Alive || !p.Free || p.Sleeping || busy(p) || errands.ContainsKey(p) || prezenty.ContainsKey(p) || !OnFloor(p) || Of(p).Baby) continue;
                if (rnd.Next(NeedsFast ? 2 : 4) != 0) continue;
                string item = w[rnd.Next(w.Count)];
                // przyjaciel na tym samym poziomie albo Ty
                var friend = all.Where(o => o != p && o.Alive && !o.Sleeping && SameFloorPets(p, o) && Affinity(p, o) >= 0.3 && Math.Abs(o.CX - p.CX) < 1500)
                                .OrderByDescending(o => Affinity(p, o)).FirstOrDefault();
                bool toYou = friend == null || rnd.Next(100) < 40;
                if (toYou) { if (!PrezentDlaCiebie(p, item, now, all)) { if (friend == null) continue; toYou = false; } }
                if (!toYou)
                {
                    prezenty[p] = new Prezent { To = friend, Item = item, Until = now + 25000 };
                    EmoteBubble.Show(p, "gift");
                    Social.Log("niesie prezent: " + Of(p).Name + " -> " + Of(friend).Name + " (" + item + ")");
                }
                prezentAt = now + (NeedsFast ? 15000 : 15 * 60000 + rnd.Next(15 * 60000));
                break;
            }
        }

        bool SameFloorPets(IPet a, IPet b) { return Math.Abs(a.Feet - b.Feet) < 12 * ScaleK; }

        bool PrezentDlaCiebie(IPet p, string item, int now, List<IPet> all)
        {
            if (soulAway || Supporting || conv.Count != 0 || all.Any(SpeechBubble.Has) ||
                !AllowRequest(SoulOn, Talk, Quiet(), IsFullNow(), GlobalSpeechFree(now))) return false;
            MarkGlobalSpeech(now + 20000);
            int cs = Math.Sign(Cursor.Position.X - p.CX); if (cs != 0) p.FaceTo(cs);
            if (!p.Play("gift_give")) if (!p.Play("ask")) p.Bop();
            EmoteBubble.Show(p, "gift");
            bool she = Sex(p) == 2;
            string text = new[] { "Mam dla Ciebie " + Bier(item) + "! Trzymał" + (she ? "am" : "em") + " " + (item == "moneta" || item == "kość" || item == "wełna" ? "ją" : item == "nasiono" ? "je" : "go") + " w woreczku.",
                                  "To dla Ciebie: " + Bier(item) + " z mojego woreczka.",
                                  "Proszę, " + Bier(item) + " dla Ciebie!" }[rnd.Next(3)];
            Social.Log("prosba: " + Of(p).Name + " chce dac ci prezent (" + item + ")");
            SpeechBubble.Show(p, text, false, new[] { "Dziękuję!", "Zatrzymaj" }, ans =>
            {
                if (!p.Alive) return;
                var w = Woreczek(p);
                if (ans == "Dziękuję!")
                {
                    if (w == null || !w.Remove(item)) return;
                    Give(item, 1);
                    EmoteBubble.Show(p, "heart"); Cheer(p, 0.2);
                    if (!p.Play("happy")) p.Bop();
                    Social.Log("dal ci prezent: " + Of(p).Name + " (" + item + ")");
                }
                else if (ans == "Zatrzymaj")
                {
                    EmoteBubble.Show(p, "heart"); Cheer(p, 0.1);
                    Social.Log("zatrzymal prezent na pamiatke: " + Of(p).Name + " (" + item + ")");
                }
            });
            return true;
        }

        // test zapisu (--ustaw-test, potem --stan-test na tym samym --profil-test): rzeczy z dzisiejszych zmian przezywaja restart
        public void UstawTest(List<IPet> all)
        {
            var ps = all.Where(q => q.Alive && Of(q).Id != "").ToList();
            if (ps.Count < 3) { Social.Log("STAN-TEST za malo zwierzakow"); return; }
            Social.Log("STAN-TEST zmiana imienia: " + (RenamePet(ps[0], "Testowy") ?? "ok"));
            var wa = Screen.PrimaryScreen.WorkingArea;
            PlaceProp("lozko1", wa.Left + 300); PlaceProp("lozko3", wa.Left + 600); PlaceProp("skrzynia", wa.Left + 900);
            var pl = PlaceProp("roślina", wa.Left + 1100) as Plant;
            if (pl != null) { pl.Gat = Gatunek.Po("kocimieta"); pl.Owner = Of(ps[1]).Id; pl.Kolor = 5; pl.Ozdoba = 10; pl.Woda = 0.5; pl.State = Plant.NowMin - 500; pl.Redraw(); }
            doniczki.Add(new[] { Of(ps[2]).Id, (Plant.NowMin - 2000).ToString(), "g=paproc;o=" + Of(ps[2]).Id + ";k=7;d=4;w=0.8;p=0;t=0;f=1;c=0", "1" });
            var w = Woreczek(ps[0]); w.Clear(); w.Add("kryształ"); w.Add("moneta");
            Fire.Style = 1; PelnyEkran.On = false;
        }

        public string StanTest(List<IPet> all)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("imiona=" + string.Join(",", all.Select(p => Of(p).Name).OrderBy(x => x)));
            sb.Append(" | rzeczy=" + string.Join(",", Prop.All.Where(o => !o.IsDisposed).Select(o => o.Kind).OrderBy(x => x)));
            sb.Append(" | rosliny=" + string.Join(",", Plants.Select(p => p.Gat.Id + "/" + (all.Where(q => Of(q).Id == p.Owner).Select(q => Of(q).Name).FirstOrDefault() ?? "-") + "/k" + p.Kolor + "/d" + p.Ozdoba + "/etap" + p.Growth)));
            sb.Append(" | ekwipunek=" + string.Join(",", doniczki.Select(d => ParseGat(d[2]) + "/schowana" + d[3])));
            sb.Append(" | woreczki=" + string.Join(";", all.Where(p => Woreczek(p) != null && Woreczek(p).Count > 0).Select(p => Of(p).Name + ":" + string.Join(",", Woreczek(p)))));
            sb.Append(" | ognisko=" + Fire.Style + " pelny=" + PelnyEkran.On + " dzwieki=" + Dzwieki.On);
            return sb.ToString();
        }

        // test (--woreczki-test): wypelnione woreczki, prezenty, niesienie do skrzyni, jablko z jablonki
        public void TestWoreczki(List<IPet> all)
        {
            Action<string> L = m => Social.Log("WORECZKI-TEST " + m);
            var wa = Screen.PrimaryScreen.WorkingArea;
            if (Find<Chest>() == null) PlaceProp("skrzynia", wa.Left + 150);
            var ps = all.Where(q => q.Alive && Of(q).Id != "" && !Of(q).Baby).ToList();
            foreach (var p in ps) { var w = Woreczek(p); w.Clear(); w.Add("kamień"); w.Add("moneta"); L(WoreczekOpis(p)); }
            if (ps.Count > 1) { Bond(ps[0], ps[1], 0.8); Bond(ps[1], ps[0], 0.8); }
            prezentAt = 0;
            // niesienie: kazdy wykopuje cos i niesie do skrzyni
            int i = 0;
            foreach (var p in ps.Take(2)) { var pp = p; Later(2000 + 3000 * i++, () => { forcedFind = "kryształ"; Dig(pp, Environment.TickCount); forcedFind = null; }); }
            Later(8000, () => L("niesie w pyszczku: " + niesione.Count + " (" + string.Join(", ", carry.Select(kv => Of(kv.Key).Name + ":" + kv.Value)) + ")"));
            // jablko z jablonki
            var tree = PlaceProp("roślina", wa.Left + wa.Width / 2) as Plant;
            if (tree != null)
            {
                tree.Gat = Gatunek.Po("jablonka"); tree.State = Plant.NowMin - 2200; tree.Fruit = 3; tree.Redraw();
                if (ps.Count > 2) { Of(ps[2]).Hunger = 1; L("glodny: " + Of(ps[2]).Name); }
            }
            Later(60000, () =>
            {
                foreach (var p in ps) L(WoreczekOpis(p));
                L("jablonka: plon " + (tree != null && !tree.IsDisposed ? tree.Fruit : -1) + ", jablek na ziemi " + Apple.All.Count);
                var save = SaveWoreczki().ToList(); L("zapis: " + save.Count + " linii");
                woreczki.Clear(); foreach (var ln in save) LoadWoreczek(ln.Split('\t'));
                L("po wczytaniu: " + string.Join(" | ", ps.Select(p => WoreczekOpis(p))));
                WoreczekDoSkrzyni(ps[0]); L("po oproznieniu: " + WoreczekOpis(ps[0]) + ", w skrzyni kamien " + Have("kamień"));
            });
        }
    }
}
