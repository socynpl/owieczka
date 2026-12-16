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
        // na razie niewidoczne (miejsca w pyszczku/lapce sa poprawiane w narzedzia/pyszczki.html); zwierzaki i tak nosza, upuszczaja i podnosza rzeczy
        public static bool Widoczne = false;
        readonly IPet p; readonly Func<bool> trwa; readonly int k; readonly bool lapka;
        readonly Timer timer; readonly Bitmap bmp;
        [System.Runtime.InteropServices.DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int w, int hgt, uint flags);

        public Niesione(IPet p, string item, int k, Func<bool> trwa)
        {
            this.p = p; this.trwa = trwa; this.k = k; lapka = PetDef.WLapce(item);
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
            if (xp != null) { var m = xp.MouthScreen(lapka); x = m.X; y = m.Y; }                      // za pyszczkiem w kazdej klatce (kiwanie glowa, weszenie)
            Draw(bmp, (byte)(hidden || !Widoczne ? 0 : 255), x - 4 * k, y - 4 * k);
            SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x13);
        }
    }


    // rzecz upuszczona z pyszczka: spada i lezy, dopoki zwierzak po nia nie wroci
    class Upuszczone : AlphaForm
    {
        public readonly string Item; public readonly IPet Wlasciciel; public readonly int At = Environment.TickCount;
        public int CX, Y; public bool Landed;
        Support sup; double vy, fy; readonly int k; readonly Timer timer; readonly Bitmap bmp;
        public Upuszczone(string item, string art, IPet owner, int cx, int y, int k)
        {
            Item = item; Wlasciciel = owner; this.k = k; CX = cx; Y = y; fy = y; Text = "upuszczone";
            bmp = new Bitmap(8 * k, 8 * k, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp)) ItemArt.Draw(g, art, new RectangleF(0, 0, 8 * k, 8 * k));
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Step();
            FormClosed += (s, e) => { timer.Stop(); bmp.Dispose(); };
        }
        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }
        public void Start() { Show(); Redraw(); timer.Start(); }
        void Redraw() { if (!IsDisposed) Draw(bmp, (byte)(Niesione.Widoczne ? 255 : 0), CX - 4 * k, Y - 7 * k); }
        void Step()
        {
            if (!Landed)
            {
                int old = Y;
                vy = Math.Min(vy + 0.8 * k / 3.0, 9 * k); fy += vy; Y = (int)fy;
                var l = Ground2.FindLanding(null, CX, old, Y, true);
                if (l != null) { Y = l.Y; fy = Y; sup = l; Landed = true; timer.Interval = 250; }
                else if (Y > SystemInformation.VirtualScreen.Bottom + 50) { Y = Screen.FromPoint(new Point(CX, 0)).WorkingArea.Bottom; fy = Y; Landed = true; timer.Interval = 250; }
            }
            else
            {
                int dx, nf;
                if (sup != null && !Ground2.Validate(sup, CX, Y, out dx, out nf)) { Landed = false; sup = null; vy = 0; timer.Interval = 30; }
            }
            Redraw();
        }
    }
    partial class Life
    {
        public const int WoreczekMax = 3;
        readonly List<Upuszczone> upuszczone = new List<Upuszczone>();
        public bool Upuscil(IPet p) { return upuszczone.Any(u => u.Wlasciciel == p && !u.IsDisposed); }

        // czynnosci, przy ktorych niesiona rzecz wypada z pyszczka (spanie, jedzenie, przytulanie, rozmowa, prace...)
        static readonly string[] OdkladaPrzy = { "sleep", "curl", "lie", "sit_lie", "eat", "drink", "bath", "hug", "kiss", "cuddle", "nuzzle", "talk", "whisper",
            "serenade", "lullaby", "yawn", "dance", "play", "kick", "throw", "bury", "plant", "water", "knit", "hammer", "write", "gift_", "feed", "hang_ornament",
            "groom", "pee", "poop", "tickle", "massage", "dizzy", "hurt", "hit", "chair", "sofa", "table", "pet_", "scratch", "shiver", "warm_paws", "sit_lean", "apologize", "headshake" };
        bool MusiOdlozyc(IPet p)
        {
            if (p.Sleeping) return true;
            if (p.Dragged) return false;
            foreach (var o in Prop.All)
            {
                if (o.IsDisposed) continue;
                var b = o as Bunk; if (b != null && b.Holds(p)) return true;
                var m = o as Mebel; if (m != null && m.ActOf(p) != null) return true;
                var tb = o as Tub; if (tb != null && tb.Bather != null && (IPet)tb.Bather == p) return true;
                var bl = o as Blanket; if (bl != null && bl.Sleeper == p) return true;
            }
            var xp = p as XmlPet; if (xp == null) return false;
            string a = (xp.AnimName ?? "").Trim().ToLowerInvariant();
            bool w; var _ = PetDef.Poprawki;                     // wczytuje tez wybor niesie/odklada
            if (PetDef.NiesieWybor.TryGetValue(a, out w)) return !w;
            if (a.StartsWith("baby_")) a = a.Substring(5);
            if (PetDef.NiesieWybor.TryGetValue(a, out w)) return !w;
            foreach (var pre in OdkladaPrzy) if (a.StartsWith(pre)) return true;
            return false;
        }

        void Upusc(IPet p, string item)
        {
            carry.Remove(p);
            Errand e; if (errands.TryGetValue(p, out e) && e.Target is Chest) errands.Remove(p);
            string art = item.StartsWith(PamiatkaPrefix) ? item.Substring(PamiatkaPrefix.Length) : item;
            var xp = p as XmlPet; var m = xp != null ? xp.MouthScreen(PetDef.WLapce(art)) : new Point(p.CX + p.Facing * p.BodyWidth / 3, p.TopY + (p.Feet - p.TopY) / 5);
            var u = new Upuszczone(item, art, p, m.X, m.Y, ScaleK);
            u.FormClosed += (s, ev) => upuszczone.Remove(u);
            upuszczone.Add(u); u.Start();
            Social.Log("upuszcza niesiona rzecz: " + Of(p).Name + " - " + art + " (" + (xp != null ? xp.AnimName : "") + (p.Sleeping ? ", spi" : "") + ")");
        }

        void OddajUpuszczone(Upuszczone u)
        {
            if (u.Item.StartsWith(PamiatkaPrefix)) { if (u.Wlasciciel.Alive) PamiatkaOdlozona(u.Wlasciciel); } else Give(u.Item, 1);
            Social.Log("upuszczona rzecz trafia do skrzyni: " + u.Item);
            u.Close();
        }

        readonly HashSet<Upuszczone> podnoszone = new HashSet<Upuszczone>();
        void IdzPodniesc(IPet p, Upuszczone u, Func<IPet, bool> busy)
        {
            podnoszone.Add(u);
            var t = new Timer { Interval = 200 }; int n = 0;
            t.Tick += (s, e) =>
            {
                n++;
                bool stop = u.IsDisposed || !p.Alive || !p.Free || p.Sleeping || p.Dragged || n > 100 || MusiOdlozyc(p) || errands.ContainsKey(p) || carry.ContainsKey(p);
                if (!stop)
                {
                    int dx = u.CX - p.CX;
                    if (Math.Abs(dx) <= Math.Max(6 * ScaleK, p.BodyWidth / 4))
                    {
                        stop = true;
                        u.Close();
                        var chest = Find<Chest>();
                        if (!p.Play("sniff")) p.Bop();
                        Social.Log("podnosi upuszczona rzecz: " + Of(p).Name + " - " + u.Item);
                        if (chest != null && SameFloor(p, chest)) { carry[p] = u.Item; Later(900, () => { if (p.Alive && carry.ContainsKey(p)) GoTo(p, chest, Environment.TickCount); }); }
                        else if (u.Item.StartsWith(PamiatkaPrefix)) PamiatkaOdlozona(p); else Give(u.Item, 1);
                    }
                    else if (n % 5 == 1) p.WalkTowards(Math.Sign(dx));
                }
                if (stop) { t.Stop(); t.Dispose(); podnoszone.Remove(u); }
            };
            t.Start();
        }

        // test (--upusc-test): dwa zwierzaki niosa kamien do skrzyni; jeden zasypia, drugi je - powinny upuscic i potem wrocic po rzecz
        public void TestUpusc(List<IPet> all)
        {
            Action<string> L = m => Social.Log("UPUSC-TEST " + m);
            var wa = Screen.PrimaryScreen.WorkingArea;
            var chest = Find<Chest>() ?? PlaceProp("skrzynia", wa.Left + 120) as Chest;
            var ps = all.Where(q => q.Alive && !Of(q).Baby && !q.Sleeping).Take(2).ToList(); L("zwierzakow: " + ps.Count);
            foreach (var p in ps) { carry[p] = "kamień"; GoTo(p, chest, Environment.TickCount); L("niesie: " + Of(p).Name); }
            Later(2500, () => { if (ps.Count > 0) { ps[0].Doze(); L("usypiam: " + Of(ps[0]).Name); } if (ps.Count > 1) { ps[1].Eat(); L("je: " + Of(ps[1]).Name); } });
            Later(5000, () => L("lezy upuszczonych: " + upuszczone.Count + ", niesie: " + carry.Count));
            Later(20000, () => { if (ps.Count > 0) { ps[0].WakeUp(); L("budze: " + Of(ps[0]).Name); } });
            Later(60000, () => L("po minucie: lezy " + upuszczone.Count + ", niesie " + carry.Count + " (" + string.Join(", ", carry.Select(kv => Of(kv.Key).Name)) + ")"));
        }

        void UpuszczoneTick(int now, Func<IPet, bool> busy)
        {
            foreach (var kv in carry.ToList()) if (kv.Key.Alive && MusiOdlozyc(kv.Key)) Upusc(kv.Key, kv.Value);
            var chest = Find<Chest>();
            foreach (var u in upuszczone.ToList())
            {
                if (u.IsDisposed) continue;
                var p = u.Wlasciciel;
                if (!p.Alive || chest == null || now - u.At > 240000) { OddajUpuszczone(u); continue; }
                if (!u.Landed || podnoszone.Contains(u) || now - u.At < 4000) continue;
                if (!p.Free || p.Sleeping || p.Dragged || busy(p) || errands.ContainsKey(p) || carry.ContainsKey(p) || MusiOdlozyc(p)) continue;
                if (Math.Abs(p.Feet - u.Y) > 14 * ScaleK) continue;          // inne pietro - poczeka (albo trafi do skrzyni po czasie)
                IdzPodniesc(p, u, busy);
            }
        }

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
            UpuszczoneTick(now, busy);
            // niesione rzeczy: pojawiaja sie w pyszczku, gdy zwierzak idzie z nimi do skrzyni
            foreach (var kv in carry)
            {
                string art = kv.Value.StartsWith(PamiatkaPrefix) ? kv.Value.Substring(PamiatkaPrefix.Length) : kv.Value;
                if (niesione.ContainsKey(kv.Key) || !(FindAcc.ContainsKey(art) || art == "piłka" || art == "bączek")) continue;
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

    // ------------------------------------------------- dymek nad zwierzakiem: co teraz robi i jaki ma humor
    partial class Life
    {
        static string Rodz(Traits t, string on, string ona) { return t.Gender == 2 ? ona : on; }
        static readonly Dictionary<string, string> DoCzego = new Dictionary<string, string>
        {
            { "miska", "miski" }, { "woda", "miski z wodą" }, { "balia", "balii" }, { "ognisko", "ogniska" }, { "skrzynia", "skrzyni" }, { "choinka", "choinki" },
            { "domek", "domku" }, { "roślina", "rośliny" }, { "kocyk", "kocyka" }, { "lozko", "łóżka" }, { "lozko1", "łóżka" }, { "lozko3", "łóżka" },
            { "krzeslo", "krzesła" }, { "stol", "stołu" }, { "kanapa", "kanapy" }, { "handlarz", "handlarza" }, { "bączek", "bączka" }, { "pamiątka", "pamiątki" }, { "list", "listu" }
        };
        static readonly Dictionary<string, string> MebloweCzynnosci = new Dictionary<string, string>
        {
            { "chair_sit", "siedzi na krześle" }, { "chair_sit_side", "siedzi na krześle" }, { "table_eat", "je przy stole" }, { "table_chat", "rozmawia przy stole" },
            { "sofa_sit", "siedzi na kanapie" }, { "sofa_nap", "drzemie na kanapie" }, { "sofa_cuddle_left", "przytula się na kanapie" }, { "sofa_cuddle_right", "przytula się na kanapie" },
            { "sofa_bounce", "skacze po kanapie" }, { "table_hide", "chowa się pod stołem" }, { "table_peek", "bawi się w chowanego" }
        };

        public string CoRobi(IPet p)
        {
            if (!p.Alive) return null;
            var t = Of(p);
            if (p.Dragged) return "wisi w powietrzu";
            foreach (var o in Prop.All)
            {
                if (o.IsDisposed) continue;
                var b = o as Bunk; if (b != null && b.Holds(p)) return p.Sleeping ? "śpi w łóżku" : "wspina się po drabince";
                var m = o as Mebel; if (m != null) { string a = m.ActOf(p); string s; if (a != null) return MebloweCzynnosci.TryGetValue(a, out s) ? s : "siedzi na meblu"; }
                var tb = o as Tub; if (tb != null) { if (tb.Bather == p as XmlPet && p is XmlPet) return "kąpie się w balii"; if (tb.IsWet(p)) return "otrzepuje się po kąpieli"; }
                var r = o as Blanket; if (r != null && r.Sleeper == p) return "śpi pod kocykiem";
            }
            if (p.Sleeping) return InHut(p) ? "śpi w domku" : "śpi";
            string item;
            if (carry.TryGetValue(p, out item)) return "niesie " + (item.StartsWith(PamiatkaPrefix) ? "pamiątkę" : item) + " do skrzyni";
            Prezent pr; if (prezenty.TryGetValue(p, out pr) && pr.To.Alive) return "niesie prezent dla " + NameCase(Of(pr.To).Name, 1);
            Errand e;
            if (errands.TryGetValue(p, out e) && e.Target != null && !e.Target.IsDisposed)
            {
                string k; if (!DoCzego.TryGetValue(e.Target.Kind, out k)) k = e.Target.Kind;
                return (e.Run ? "biegnie do " : "idzie do ") + k;
            }
            Lenie l;
            if (lenie.TryGetValue(p, out l))
            {
                if (l.Pose == null) return "idzie odpocząć";
                if (l.Pose.StartsWith("lie")) return "leży i odpoczywa";
                if (l.Pose.StartsWith("sit")) return "siedzi i odpoczywa";
                return "odpoczywa";
            }
            var xp = p as XmlPet;
            return xp != null ? Czynnosc(xp.AnimName, t) : null;
        }

        static string Czynnosc(string anim, Traits t)
        {
            string a = (anim ?? "").Trim().ToLowerInvariant();
            if (a.StartsWith("baby_")) a = a.Substring(5);
            if (a.StartsWith("n24_") || a.StartsWith("walk") || a == "turn" || a == "turn_reverse") return "spaceruje";
            if (a.StartsWith("expect")) return "czeka";
            if (a.StartsWith("hug") || a == "cuddle" || a == "nuzzle_give" || a == "nuzzle_get") return "przytula się";
            if (a.StartsWith("tickle")) return "łaskocze się z kimś";
            if (a.StartsWith("massage")) return "masuje kogoś";
            if (a.StartsWith("kiss")) return "całuje się";
            if (a.StartsWith("sit") || a == "side_sit" || a == "lie_sit") return "siedzi";
            if (a.StartsWith("lie") || a == "curl" || a == "sit_lie") return "leży";
            if (a.StartsWith("sleep")) return "zasypia";
            if (a.StartsWith("bath")) return "kąpie się";
            switch (a)
            {
                case "run": return "biega";
                case "dance": return "tańczy";
                case "eat": case "drink": return "je";
                case "talk": case "whisper": return "rozmawia";
                case "listen": return "słucha";
                case "ask": return "o coś prosi";
                case "think": return Rodz(t, "zamyślił się", "zamyśliła się");
                case "gaze": return Rodz(t, "rozmarzył się", "rozmarzyła się");
                case "sad": case "idle_sad": return "smuci się";
                case "sulk": case "huff": return "fochuje";
                case "proud": return "jest z siebie dumny".Replace("dumny", Rodz(t, "dumny", "dumna"));
                case "shy": return "wstydzi się";
                case "bury": return "kopie w ziemi";
                case "plant": return "coś sadzi";
                case "water": return "podlewa roślinę";
                case "knit": return "dzierga na drutach";
                case "hammer": return "majsterkuje";
                case "sniff": return "węszy";
                case "jump": case "leap": case "hop": case "land": return "skacze";
                case "climb": return "wspina się";
                case "climb_down": return "schodzi";
                case "fall": return "spada";
                case "drag": return "wisi w powietrzu";
                case "greet": case "wave": return "macha";
                case "serenade": return "śpiewa";
                case "lullaby": return "śpiewa kołysankę";
                case "write": return "pisze list";
                case "throw": return "rzuca";
                case "kick": return "kopie piłkę";
                case "scratch_get": return "drapie się";
                case "groom_self": return "myje się";
                case "shiver": return "trzęsie się z zimna";
                case "warm_paws": return "grzeje łapki";
                case "tailwag": return "merda ogonem";
                case "yawn": return "ziewa";
                case "stretch": return "przeciąga się";
                case "hit": case "hurt": return "coś go boli".Replace("go", Rodz(t, "go", "ją"));
                case "dizzy": return "kręci mu się w głowie".Replace("mu", Rodz(t, "mu", "jej"));
                case "gift_give": return "daje prezent";
                case "gift_get": return "dostaje prezent";
                case "feed_give": return "kogoś karmi";
                case "hang_ornament": return "ubiera choinkę";
                case "pee": case "poop": return "załatwia się";
                case "play": return "bawi się";
                case "nod": return "kiwa głową";
                case "headshake": return "kręci głową";
                case "apologize": return "przeprasza";
                case "protect": return "kogoś chroni";
                default: return "rozgląda się";
            }
        }

        public string HumorOpis(IPet p)
        {
            if (!p.Alive) return null;
            var t = Of(p);
            double h = t.Happy;
            string hum = h < 0.2 ? Rodz(t, "smutny", "smutna") : h < 0.4 ? "nie w humorze" : h < 0.6 ? Rodz(t, "spokojny", "spokojna")
                       : h < 0.8 ? Rodz(t, "zadowolony", "zadowolona") : Rodz(t, "szczęśliwy", "szczęśliwa");
            var potrzeby = new List<KeyValuePair<double, string>>
            {
                new KeyValuePair<double, string>(t.Hunger, Rodz(t, "głodny", "głodna")), new KeyValuePair<double, string>(t.Bored, Rodz(t, "znudzony", "znudzona")),
                new KeyValuePair<double, string>(t.Cold, Rodz(t, "zmarznięty", "zmarznięta")), new KeyValuePair<double, string>(t.Dirty, Rodz(t, "brudny", "brudna")),
                new KeyValuePair<double, string>(p.Sleeping ? 0 : t.Tired, Rodz(t, "zmęczony", "zmęczona"))
            };
            var naj = potrzeby.OrderByDescending(x => x.Key).First();
            if (NeedsOn && naj.Key >= 0.6) hum += naj.Key >= 0.85 ? ", bardzo " + naj.Value : ", trochę " + naj.Value;
            return hum;
        }
    }
}
