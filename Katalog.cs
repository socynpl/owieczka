// Test: zapisuje do katalogu wszystkie grafiki rysowane w kodzie (przedmioty, lampki, ikonki, drobiazgi),
// zeby zlozyc z nich katalog grafik (tools\katalog.py). Uruchomienie: Owieczka.exe --katalog KATALOG
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;

namespace Owieczka
{
    static class Katalog
    {
        static string dir;
        static StringBuilder list, errors;
        const BindingFlags Any = BindingFlags.Instance | BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic;

        // wpis do listy: dzial|nazwa|opis|plik1,plik2,...|odstep klatek w ms
        static void Add(string section, string name, string about, IList<Bitmap> frames, int ms)
        {
            var files = new List<string>();
            string baseName = section + "-" + new string(name.Select(c => char.IsLetterOrDigit(c) ? c : '-').ToArray());
            for (int i = 0; i < frames.Count; i++)
            {
                string f = baseName + (frames.Count > 1 ? "-" + i : "") + ".png";
                frames[i].Save(Path.Combine(dir, f), ImageFormat.Png); files.Add(f); frames[i].Dispose();
            }
            list.AppendLine(section + "|" + name + "|" + about + "|" + string.Join(",", files) + "|" + ms);
        }
        static void Add(string section, string name, string about, Bitmap one) { Add(section, name, about, new[] { one }, 0); }

        static void Try(string what, Action a)
        {
            try { a(); } catch (Exception e) { errors.AppendLine(what + ": " + (e.InnerException ?? e).Message); }
        }

        static Bitmap Clear(Bitmap src)
        {
            var b = new Bitmap(src.Width, src.Height, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(b)) g.DrawImage(src, 0, 0, src.Width, src.Height);
            b.MakeTransparent(Color.Magenta);
            return b;
        }

        static object Make(Type t, params object[] args)
        {
            foreach (var c in t.GetConstructors(Any))
                if (c.GetParameters().Length == args.Length) return c.Invoke(args);
            throw new Exception("brak konstruktora " + t.Name);
        }
        static void Call(object o, string method)
        {
            var m = o.GetType().GetMethod(method, Any, null, Type.EmptyTypes, null);
            if (m != null) m.Invoke(m.IsStatic ? null : o, null);
        }
        static Bitmap FirstBitmap(object o)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType)
                foreach (var f in t.GetFields(Any))
                    if (f.FieldType == typeof(Bitmap) && !f.IsStatic)
                    {
                        var b = f.GetValue(o) as Bitmap;
                        if (b != null) return new Bitmap(b);
                    }
            return null;
        }
        static void Set(object o, string field, object v)
        {
            for (var t = o.GetType(); t != null; t = t.BaseType)
            {
                var f = t.GetField(field, Any);
                if (f != null) { f.SetValue(o, v); return; }
            }
        }
        static void Close(object o) { var f = o as System.Windows.Forms.Form; if (f != null) { try { f.Close(); f.Dispose(); } catch (Exception) { } } }

        static List<Bitmap> PropFrames(Prop p, int n) { return PropFrames(p, n, 0); }
        // steps > 0: przedmiot liczy swoj stan krok po kroku (ogien), wiec najpierw sie "rozgrzewa", a miedzy klatkami robi kroki
        static List<Bitmap> PropFrames(Prop p, int n, int steps)
        {
            var o = new List<Bitmap>();
            for (int i = 0; i < steps * 10; i++) { Set(p, "frame", i); Call(p, "Step"); }
            for (int i = 0; i < n; i++)
            {
                for (int j = 0; j < steps; j++) Call(p, "Step");
                Set(p, "frame", i); o.Add(p.Snapshot());
            }
            return o;
        }

        public static void Dump(string target)
        {
            dir = target; Directory.CreateDirectory(dir);
            list = new StringBuilder(); errors = new StringBuilder();
            const int K = 4;

            // ---- przedmioty na pulpicie
            Try("woda", () => { for (int s = 0; s <= WaterBowl.Full; s++) { var p = new WaterBowl(0, K); p.State = s; Add("przedmioty", "miska z wodą " + s, s == 0 ? "pusta" : "woda " + s + "/" + WaterBowl.Full, p.Snapshot()); Close(p); } });
            Try("lozko", () => { var p = new Bunk(0, K); Add("przedmioty", "łóżko piętrowe", "puste", p.Snapshot()); Close(p); });
            Try("lozko1", () => { var p = new Bunk(0, K, 1); Add("przedmioty", "łóżko", "puste", p.Snapshot()); Close(p); });
            Try("lozko3", () => { var p = new Bunk(0, K, 3); Add("przedmioty", "łóżko trzypiętrowe", "puste", p.Snapshot()); Close(p); });
            Try("miska", () => { for (int s = 0; s <= Bowl.Full; s++) { var p = new Bowl(0, K); p.State = s; Add("przedmioty", "miska " + s, s == 0 ? "pusta" : "jedzenie " + s + "/" + Bowl.Full, p.Snapshot()); Close(p); } });
            Try("balia", () => { for (int s = 0; s <= Tub.Full; s++) { var p = new Tub(0, K); p.State = s; Add("przedmioty", "balia " + s, s == 0 ? "pusta" : "woda " + s + "/" + Tub.Full, p.Snapshot()); Close(p); } });
            Try("kocyk", () => { var p = new Blanket(0, K); Add("przedmioty", "kocyk", "", p.Snapshot()); Close(p); });
            Try("ognisko", () =>
            {
                foreach (int f in new[] { 100, 40, 0 })
                {
                    var p = new Fire(0, K); p.State = f;
                    Add("przedmioty", "ognisko " + f, f == 0 ? "wygasłe" : "opał " + f + "%", PropFrames(p, f == 0 ? 1 : 10, f == 0 ? 0 : 3), 120); Close(p);
                }
            });
            // klatki do GIF-ow: kazdy styl ogniska x opal 100 / 40 / 0, krok co klatke jak w grze (60 ms)
            Try("ognisko-gif", () =>
            {
                int old = Fire.Style;
                string gd = Path.Combine(dir, "ognisko-gif"); Directory.CreateDirectory(gd);
                for (int st = 0; st < Fire.StyleNames.Length; st++)
                    foreach (int f in new[] { 100, 40, 0 })
                    {
                        Fire.Style = st;
                        var p = new Fire(0, K); p.State = f;
                        for (int i = 0; i < 60; i++) { Set(p, "frame", i); Call(p, "Step"); }
                        int n = f == 0 ? 84 : 48;
                        for (int i = 0; i < n; i++)
                        {
                            Set(p, "frame", 60 + i); Call(p, "Step");
                            if (f > 0) p.State = f;
                            using (var b = p.Snapshot()) b.Save(Path.Combine(gd, "s" + st + "-f" + f + "-" + i.ToString("000") + ".png"), ImageFormat.Png);
                        }
                        Close(p);
                    }
                Fire.Style = old;
            });
            Try("choinka", () =>
            {
                int T = Tree.Total;
                foreach (int s in new[] { 0, T / 4, T / 2, 3 * T / 4, T })
                {
                    var p = new Tree(0, K); p.State = s;
                    Add("przedmioty", "choinka " + s, "ozdoby " + s + "/" + T, PropFrames(p, 6), 300); Close(p);
                }
            });
            Try("domek", () => { for (int s = 0; s <= Hut.Steps.Length; s++) { var p = new Hut(0, K); p.State = s; Add("przedmioty", "domek " + s, s == 0 ? "plac budowy" : Hut.Steps[s - 1], p.Snapshot()); Close(p); } });
            Try("skrzynia", () => { var p = new Chest(0, K); Add("przedmioty", "skrzynia", "", p.Snapshot()); Close(p); });
            Try("krzeslo", () => { var p = new Krzeslo(0, K); Add("przedmioty", "krzeslo", "", p.Snapshot()); Close(p); });
            Try("stol", () => { var p = new Stol(0, K); Add("przedmioty", "stol", "", p.Snapshot()); Close(p); });
            Try("kanapa", () => { var p = new Kanapa(0, K); Add("przedmioty", "kanapa", "", p.Snapshot()); Close(p); });
            Try("roslina", () =>
            {
                int[] age = { 10, 600, 1500, 2600, 2600, 2600 }; int[] fruit = { 0, 0, 0, 1, 2, 3 };
                for (int i = 0; i < age.Length; i++)
                {
                    var p = new Plant(0, K); p.State = Plant.NowMin - age[i]; p.Fruit = fruit[i];
                    Add("przedmioty", "roslina " + i, Plant.GrowthNames[p.Growth] + (fruit[i] > 0 ? ", jabłka: " + fruit[i] : ""), p.Snapshot()); Close(p);
                }
            });
            Try("baczek", () =>
            {
                var p = new SpinTop(0, K); Add("przedmioty", "baczek lezy", "leży", p.Snapshot());
                p.Spin = 100; Add("przedmioty", "baczek kreci", "kręci się", PropFrames(p, 8), 60); Close(p);
            });
            Try("handlarz", () =>
            {
                string[] hats = { "słomkowy kapelusz", "czapka Mikołaja", "cylinder i monokl", "jarmułka i pejsy", "sztrajmł i pejsy" };
                for (int h = 0; h < hats.Length; h++)
                {
                    var p = new Mole(0, K, "nasiona", 3); p.Hat = h;
                    var fr = new List<Bitmap>();
                    int life = 1500;
                    Set(p, "life", life);
                    // wynurza sie, czeka (mruga, zerka), pokazuje towar, sprzedaje i dziekuje, chowa sie
                    int[] ages = { 0, 1, 2, 3, 4, 5, 6, 8, 9, 10, 11, 17, 19, 25, 27, 73, 75, 77, 79, 81 };
                    foreach (int ag in ages) { Set(p, "age", ag); fr.Add(p.Snapshot()); }
                    p.Sold = true; Set(p, "soldAt", 200);
                    for (int ag = 200; ag < 216; ag += 2) { Set(p, "age", ag); fr.Add(p.Snapshot()); }
                    for (int ag = life - 7; ag < life; ag++) { Set(p, "age", ag); fr.Add(p.Snapshot()); }
                    Add("przedmioty", "handlarz – " + hats[h], "kret handlarz: przychodzi, czeka, pokazuje towar, dziękuje, chowa się", fr, 160); Close(p);
                }
            });
            Try("list", () => { var p = new Envelope(new Note2 { When = DateTime.Now, Text = "" }, "Rudka", 0, K); Add("przedmioty", "list", "list od zwierzaka", p.Snapshot()); Close(p); });

            // ---- skarby i pamiatki
            foreach (var kind in Life.StockKinds)
            {
                string kk = kind;
                Try("skarb " + kk, () =>
                {
                    var b = new Bitmap(16 * K, 16 * K, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; ItemArt.Draw(g, kk, new RectangleF(K, K, 14 * K, 14 * K)); }
                    Add("skarby", kk, "", b);
                });
            }

            // ---- ikonki nad glowa (emocje, rzeczy)
            var icons = typeof(EmoteBubble).GetField("icons", Any).GetValue(null) as Dictionary<string, string[]>;
            foreach (var kv in icons)
            {
                var rows = kv.Value; string key = kv.Key;
                Try("ikonka " + key, () =>
                {
                    int w = rows.Max(r => r.Length), h = rows.Length;
                    var b = new Bitmap((w + 2) * 6, (h + 2) * 6, PixelFormat.Format32bppArgb);
                    using (var g = Graphics.FromImage(b)) EmoteBubble.PaintIcon(g, key, 6, 6, 6);
                    Add("ikonki", key, "", b);
                });
            }

            // ---- lampki: rodzaje zarowek i kabli
            Color[] cols = { Color.FromArgb(255, 60, 60), Color.FromArgb(255, 200, 40), Color.FromArgb(60, 220, 90), Color.FromArgb(70, 140, 255), Color.FromArgb(230, 90, 230) };
            for (int t = 0; t < LightStyles.BulbNames.Length; t++)
            {
                int tt = t;
                Try("lampka " + t, () =>
                {
                    var frames = new List<Bitmap>();
                    for (int f = 0; f < 2; f++)
                    {
                        var b = new Bitmap(300, 70, PixelFormat.Format32bppArgb);
                        using (var g = Graphics.FromImage(b))
                        {
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            for (int i = 0; i < cols.Length; i++)
                                LightStyles.DrawLight(g, tt, 30 + i * 60, 22, cols[i], (i + f) % 2 == 0 ? 1f : 0.25f, 2.5f, i, Color.FromArgb(40, 60, 40));
                        }
                        frames.Add(b);
                    }
                    Add("lampki", LightStyles.BulbNames[tt], "", frames, 600);
                });
            }
            for (int w = 0; w < LightStyles.WireNames.Length; w++)
            {
                int ww = w;
                Try("kabel " + w, () =>
                {
                    var b = new Bitmap(300, 50, PixelFormat.Format32bppArgb);
                    var pts = new List<PointF>();
                    for (int i = 0; i <= 30; i++) { float x = i * 10; pts.Add(new PointF(x, 10 + 24 * (float)Math.Sin(Math.PI * i / 15.0) * (float)Math.Sin(Math.PI * i / 15.0))); }
                    using (var g = Graphics.FromImage(b)) { g.SmoothingMode = SmoothingMode.AntiAlias; LightStyles.DrawWire(g, ww, pts, null, 2.5f); }
                    Add("kable", LightStyles.WireNames[ww], "", b);
                });
            }

            // ---- drobiazgi w ruchu (okna z wlasna bitmapa)
            Func<object, string, Bitmap> grab = (o, m) => { if (m != null) Call(o, m); var b = FirstBitmap(o); Close(o); return b; };
            Try("pilka", () =>
            {
                var o = Make(typeof(Ball), 0, 0, K); var fr = new List<Bitmap>();
                for (int i = 0; i < 24; i++) { Set(o, "rot", Math.PI * 2 * (i + 0.5) / 24); Call(o, "Redraw"); fr.Add(FirstBitmap(o)); }
                Close(o); Add("drobiazgi", "piłka", "toczy się w prawo", fr, 60);
            });
            Try("jablko", () => Add("drobiazgi", "jabłko", "spada z deszczu jabłek", grab(Make(typeof(Apple), 0, 0, K), "Redraw")));
            Try("ptak", () =>
            {
                var o = Make(typeof(Bird), K, new Random(1)); var fr = new List<Bitmap>();
                for (int i = 0; i < 8; i++) { Set(o, "frame", i); Call(o, "PaintBird"); var b = FirstBitmap(o); if (b != null) fr.Add(b); }
                Add("drobiazgi", "ptaszek leci", "rudzik", fr, 50);
                fr = new List<Bitmap>(); Set(o, "state", 1);
                for (int i = 0; i < 18; i++) { Set(o, "peck", i); Call(o, "PaintBird"); var b = FirstBitmap(o); if (b != null) fr.Add(b); }
                Close(o); Add("drobiazgi", "ptaszek dziobie", "na ziemi", fr, 50);
            });
            Try("kupka", () => Add("drobiazgi", "kupka", "", grab(Make(typeof(Dropping), null, true, 0, 0, K), "Render")));
            Try("kaluza", () => Add("drobiazgi", "kałuża", "", grab(Make(typeof(Dropping), null, false, 0, 0, K), "Render")));
            Try("kopczyk", () => Add("drobiazgi", "kopczyk ziemi", "po zakopaniu skarbu", grab(Make(typeof(DirtMound), 0, 0, K), null)));
            Try("pazury", () => Add("drobiazgi", "ślady pazurów", "kot drapie krawędź okna", grab(Make(typeof(ScratchMark), 0, 0, K), null)));
            Try("serca", () => Add("drobiazgi", "serduszka", "przy przytulaniu", grab(Make(typeof(HeartPuff), 0, 0, 5, false, K), null)));
            Try("buziaki", () => Add("drobiazgi", "buziaki", "przy całusie", grab(Make(typeof(HeartPuff), 0, 0, 5, true, K), null)));
            Try("rakietka", () =>
            {
                var o = Make(typeof(PetRocket), 0, 0, K); var fr = new List<Bitmap>();
                Call(o, "Render"); fr.Add(FirstBitmap(o));
                Add("drobiazgi", "rakietka", "przed podpaleniem", fr, 0);
                fr = new List<Bitmap>();
                for (int i = 0; i < 12; i++) { Set(o, "fuse", PetRocket.FuseMs * i / 12.0); Call(o, "Render"); fr.Add(FirstBitmap(o)); }
                Close(o); Add("drobiazgi", "rakietka – lont", "zwierzak podpalił lont", fr, 120);
            });
            Try("platki", () => { for (int s = 0; s < SnowOverlay.StyleNames.Length; s++) Add("pogoda", "płatki: " + SnowOverlay.StyleNames[s], "6 rozmiarów, powiększone ×3", SnowOverlay.StylePreview(s, 3)); });
            Try("pogoda", () =>
            {
                string[] nm = { "parasolka otwarta (stara)", "parasolka złożona", "kropla", "rozprysk", "kałuża mała", "kałuża duża", "parasolka – tył i rączka (pod zwierzakiem)", "parasolka – przód (nad zwierzakiem)" };
                int[] w = { 160, 64, 26, 60, 120, 180, 240, 240 };
                for (int i = 0; i < nm.Length; i++) Add("pogoda", nm[i], "deszcz z parasolkami", new Bitmap(Rain.Part(i, w[i])));
            });
            Try("laser", () => Add("drobiazgi", "kropka lasera", "", grab(Make(typeof(LaserDot)), null)));

            File.WriteAllText(Path.Combine(dir, "lista.txt"), list.ToString(), Encoding.UTF8);
            File.WriteAllText(Path.Combine(dir, "bledy.txt"), errors.ToString(), Encoding.UTF8);
        }
    }
}
