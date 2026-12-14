// Laboratorium (akwarium): okno do testowania zwierzakow i rzeczy bez restartu programu.
// Wstrzymany zwierzak jest odciety od zycia (potrzeby, spotkania, zachowania) i po kazdej animacji wraca do stania
// albo powtarza wybrana animacje. Mozna mu ustawic potrzeby i charakter, wydac polecenie, zagrac dowolna animacje,
// a obok widac jego stan i dziennik zdarzen. Drugie zakladki uruchamiaja dowolne polecenie z menu programu i zwierzaka.
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    static class Lab
    {
        static readonly HashSet<IPet> held = new HashSet<IPet>();
        static readonly Dictionary<IPet, string> loops = new Dictionary<IPet, string>();
        public static bool Holds(IPet p) { return held.Contains(p); }
        public static void Hold(IPet p, bool on) { if (on) held.Add(p); else { held.Remove(p); loops.Remove(p); } }
        public static void Loop(IPet p, string anim) { if (anim == null) loops.Remove(p); else loops[p] = anim; }
        // wywolywane, gdy animacja wstrzymanego zwierzaka sie konczy: co grac dalej (null = normalnie)
        public static string NextFor(IPet p, string cur)
        {
            if (!held.Contains(p)) return null;
            string l;
            if (loops.TryGetValue(p, out l)) return l;
            return "idle";
        }
        public static event Action<string> Logged;
        public static void Log(string line) { var h = Logged; if (h != null) try { h(line); } catch (Exception) { } }
    }

    class LabWindow : Form
    {
        readonly SheepApp app;
        readonly Func<List<IPet>> pets;
        readonly ListBox list;
        readonly Label state;
        readonly ComboBox anims, emotes;
        readonly CheckBox loop, onlyThis;
        readonly ListBox log;
        readonly TreeView appTree, petTree;
        readonly Timer refresh;
        readonly List<Tuple<string, TrackBar, Label, Func<Traits, double>, Action<Traits, double>>> bars = new List<Tuple<string, TrackBar, Label, Func<Traits, double>, Action<Traits, double>>>();
        readonly Button holdBtn;
        IPet sel;
        public TabControl Tabs;
        LabPreview preview;
        string listSig = "";
        readonly Queue<string> pending = new Queue<string>();

        Life L { get { return Social.Instance.Life; } }

        public LabWindow(SheepApp app, Func<List<IPet>> pets)
        {
            this.app = app; this.pets = pets;
            Text = "Laboratorium – testy zwierzaków i rzeczy";
            Font = new Font("Segoe UI", 9f);
            ClientSize = new Size(1200, 700);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(760, 480);
            TopMost = true;

            // ---- lewa kolumna: zwierzaki
            var left = new Panel { Dock = DockStyle.Left, Width = 210, Padding = new Padding(8) };
            list = new ListBox { Dock = DockStyle.Fill, IntegralHeight = false };
            list.SelectedIndexChanged += (s, e) => { var w = list.SelectedItem as PetItem; sel = w == null ? null : w.P; FillAnims(); FillPetTree(); RefreshState(true); preview.SetPet(sel as XmlPet); };
            var lb = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 136, FlowDirection = FlowDirection.TopDown, WrapContents = false };
            holdBtn = Btn(lb, "Wstrzymaj życie", 190, () => { if (sel == null) return; Lab.Hold(sel, !Lab.Holds(sel)); Note((Lab.Holds(sel) ? "wstrzymany: " : "puszczony: ") + PetName(sel)); FillList(); });
            Btn(lb, "Wstrzymaj wszystkie", 190, () => { foreach (var p in pets()) Lab.Hold(p, true); Note("wstrzymane wszystkie"); FillList(); });
            Btn(lb, "Puść wszystkie", 190, () => { foreach (var p in pets()) Lab.Hold(p, false); Note("puszczone wszystkie"); FillList(); });
            var top = new CheckBox { Text = "Okno zawsze na wierzchu", Checked = true, AutoSize = true };
            top.CheckedChanged += (s, e) => TopMost = top.Checked;
            lb.Controls.Add(top);
            left.Controls.Add(list); left.Controls.Add(lb);
            left.Controls.Add(new Label { Text = "Zwierzaki (◆ = wstrzymany):", Dock = DockStyle.Top, Height = 22 });

            var tabs = new TabControl { Dock = DockStyle.Fill };
            Tabs = tabs;

            // ---- zakladka: zwierzak
            var tp = new TabPage("Zwierzak") { Padding = new Padding(8), AutoScroll = true };
            state = new Label { Font = new Font("Consolas", 9f), AutoSize = false, Bounds = new Rectangle(8, 8, 310, 250), BorderStyle = BorderStyle.FixedSingle, Padding = new Padding(4) };
            tp.Controls.Add(state);

            int bx = 330;
            tp.Controls.Add(new Label { Text = "Animacja:", Location = new Point(bx, 10), AutoSize = true });
            anims = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(bx + 70, 6, 170, 24) };
            tp.Controls.Add(anims);
            var play = new Button { Text = "Zagraj", Bounds = new Rectangle(bx + 246, 5, 70, 26) };
            play.Click += (s, e) => PlaySel();
            tp.Controls.Add(play);
            loop = new CheckBox { Text = "zapętl (wstrzymany)", AutoSize = true, Location = new Point(bx + 322, 9) };
            loop.CheckedChanged += (s, e) => { if (sel != null) Lab.Loop(sel, loop.Checked && anims.SelectedItem != null ? anims.SelectedItem.ToString() : null); };
            tp.Controls.Add(loop);

            var cmds = new FlowLayoutPanel { Bounds = new Rectangle(bx, 40, 640, 150), AutoScroll = true };
            Cmd(cmds, "Przywitaj", p => p.Greet());
            Cmd(cmds, "Obróć", p => p.TurnAround());
            Cmd(cmds, "Podskok", p => p.Bop());
            Cmd(cmds, "Idź ←", p => p.WalkTowards(-1));
            Cmd(cmds, "Idź →", p => p.WalkTowards(1));
            Cmd(cmds, "Biegnij ←", p => p.RunTowards(-1));
            Cmd(cmds, "Biegnij →", p => p.RunTowards(1));
            Cmd(cmds, "Przestrasz", p => p.Startle(p.Facing));
            Cmd(cmds, "Zawroty", p => p.Dizzy());
            Cmd(cmds, "Jedz", p => p.Eat());
            Cmd(cmds, "Zaśnij", p => p.Doze());
            Cmd(cmds, "Obudź", p => p.WakeUp());
            Cmd(cmds, "Przytul się", p => p.Cuddle());
            Cmd(cmds, "Kopnij", p => p.KickMove());
            Cmd(cmds, "Zwiń się", p => p.Play("curl"));
            Cmd(cmds, "Połóż się", p => p.Play("lie"));
            Cmd(cmds, "Usiądź", p => p.Play("sit"));
            Cmd(cmds, "Usiądź przodem", p => p.Play("sit_front"));
            Cmd(cmds, "Upuść z góry", p => { var x = p as XmlPet; if (x != null) x.TestDrop(); });
            Cmd(cmds, "Upuść na środek", p => { var x = p as XmlPet; if (x != null) x.TestDropAt(Screen.PrimaryScreen.WorkingArea.Left + Screen.PrimaryScreen.WorkingArea.Width / 2); });
            Cmd(cmds, "Upuść na innego", p =>
            {
                var x = p as XmlPet; var o = pets().FirstOrDefault(q => q != p);
                if (x != null && o != null) { x.TestDropOn(o); Note("upuszczony na: " + PetName(o)); }
            });
            Cmd(cmds, "Odpal rakietkę", p => { if (!L.LaunchBy(p)) Note("rakietka: nie teraz (zajęty albo już stoi rakietka)"); });
            Cmd(cmds, "Deszcz wł./wył.", p => Rain.Toggle());
            Cmd(cmds, "Potrzeby → 0", p => { var t = L.Of(p); t.Hunger = t.Bored = t.Cold = t.Dirty = t.Tired = 0; });
            Cmd(cmds, "Potrzeby → max", p => { var t = L.Of(p); t.Hunger = t.Bored = t.Cold = t.Dirty = t.Tired = 1; });
            tp.Controls.Add(cmds);

            tp.Controls.Add(new Label { Text = "Emotka:", Location = new Point(bx, 200), AutoSize = true });
            emotes = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Bounds = new Rectangle(bx + 70, 196, 120, 24) };
            foreach (var k in EmoteBubble.Kinds.OrderBy(k => k)) emotes.Items.Add(k);
            if (emotes.Items.Count > 0) emotes.SelectedIndex = 0;
            tp.Controls.Add(emotes);
            var eb = new Button { Text = "Pokaż", Bounds = new Rectangle(bx + 196, 195, 60, 26) };
            eb.Click += (s, e) => { if (sel != null && emotes.SelectedItem != null) EmoteBubble.Show(sel, emotes.SelectedItem.ToString()); };
            tp.Controls.Add(eb);
            var say = new TextBox { Bounds = new Rectangle(bx + 270, 196, 240, 24), Text = "Cześć! To tylko test." };
            tp.Controls.Add(say);
            var sb = new Button { Text = "Powiedz", Bounds = new Rectangle(bx + 516, 195, 70, 26) };
            sb.Click += (s, e) => { if (sel != null && say.Text.Trim() != "") SpeechBubble.Show(sel, say.Text.Trim(), false, null, null); };
            tp.Controls.Add(sb);

            // suwaki: potrzeby i charakter
            var grid = new TableLayoutPanel { Bounds = new Rectangle(8, 268, 960, 210), ColumnCount = 6, AutoSize = false };
            for (int i = 0; i < 6; i++) grid.ColumnStyles.Add(i % 3 == 1 ? new ColumnStyle(SizeType.Percent, 50) : new ColumnStyle(SizeType.Absolute, i % 3 == 0 ? 120 : 50));
            Bar(grid, "Głód", t => t.Hunger, (t, v) => t.Hunger = v);
            Bar(grid, "Energia (stała)", t => t.Energy, (t, v) => t.Energy = v);
            Bar(grid, "Nuda", t => t.Bored, (t, v) => t.Bored = v);
            Bar(grid, "Towarzyskość", t => t.Social, (t, v) => t.Social = v);
            Bar(grid, "Zimno", t => t.Cold, (t, v) => t.Cold = v);
            Bar(grid, "Odwaga", t => t.Brave, (t, v) => t.Brave = v);
            Bar(grid, "Brud", t => t.Dirty, (t, v) => t.Dirty = v);
            Bar(grid, "Zabawowość", t => t.Playful, (t, v) => t.Playful = v);
            Bar(grid, "Zmęczenie", t => t.Tired, (t, v) => t.Tired = v);
            Bar(grid, "Ciekawość", t => t.Curious, (t, v) => t.Curious = v);
            Bar(grid, "Szczęście", t => t.Happy, (t, v) => t.Happy = v);
            Bar(grid, "Przywiązanie", t => t.UserBond, (t, v) => t.UserBond = v);
            tp.Controls.Add(grid);
            tp.Controls.Add(new Label
            {
                Text = "Wskazówka: wstrzymany zwierzak nie reaguje na innych i jego potrzeby nie rosną, więc ustawiony stan zostaje. " +
                       "Puść go, żeby zobaczyć, jak sam zareaguje na ustawione potrzeby.",
                Bounds = new Rectangle(8, 486, 940, 40), ForeColor = Color.DimGray
            });
            tabs.TabPages.Add(tp);
            // szerokosci paneli za kazdym razem z rozmiaru zakladki (kotwice liczyly sie od poczatkowego, za malego rozmiaru)
            tp.Resize += (s, e) =>
            {
                int w = Math.Max(300, tp.ClientSize.Width);
                cmds.Width = Math.Max(200, w - bx - 12);
                grid.Width = Math.Max(400, w - 20);
            };

            // ---- zakladka: podglad grafik (animacje klatka po klatce albo na zywo, zapis do PNG)
            var tg = new TabPage("Podgląd grafik");
            preview = new LabPreview();
            tg.Controls.Add(preview);
            tabs.TabPages.Add(tg);

            // ---- zakladka: polecenia z menu programu i zwierzaka
            var tm = new TabPage("Polecenia z menu");
            var split = new SplitContainer { Dock = DockStyle.Fill, SplitterDistance = 360 };
            appTree = new TreeView { Dock = DockStyle.Fill };
            petTree = new TreeView { Dock = DockStyle.Fill };
            appTree.NodeMouseDoubleClick += (s, e) => RunNode(e.Node, true);
            petTree.NodeMouseDoubleClick += (s, e) => RunNode(e.Node, false);
            split.Panel1.Controls.Add(appTree); split.Panel1.Controls.Add(new Label { Text = "Menu programu (dwuklik = wykonaj):", Dock = DockStyle.Top, Height = 20 });
            split.Panel2.Controls.Add(petTree); split.Panel2.Controls.Add(new Label { Text = "Menu wybranego zwierzaka (dwuklik = wykonaj):", Dock = DockStyle.Top, Height = 20 });
            tm.Controls.Add(split);
            tabs.TabPages.Add(tm);

            // ---- zakladka: dziennik
            var tl = new TabPage("Dziennik");
            log = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9f), IntegralHeight = false, HorizontalScrollbar = true };
            var lbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 32 };
            onlyThis = new CheckBox { Text = "tylko wybrany zwierzak", AutoSize = true, Margin = new Padding(4, 7, 12, 0) };
            lbar.Controls.Add(onlyThis);
            Btn(lbar, "Wyczyść", 90, () => log.Items.Clear());
            Btn(lbar, "Kopiuj", 90, () => { var all = string.Join("\r\n", log.Items.Cast<object>().Select(o => o.ToString())); if (all != "") Clipboard.SetText(all); });
            tl.Controls.Add(log); tl.Controls.Add(lbar);
            tabs.TabPages.Add(tl);

            Controls.Add(tabs); Controls.Add(left);

            Action<string> onLog = line => { lock (pending) { pending.Enqueue(line); if (pending.Count > 500) pending.Dequeue(); } };
            Lab.Logged += onLog;
            FormClosed += (s, e) => { Lab.Logged -= onLog; refresh.Stop(); };

            refresh = new Timer { Interval = 300 };
            refresh.Tick += (s, e) =>
            {
                RefreshState(false); DrainLog();
                string sig = string.Join("|", pets().Select(p => PetName(p) + (Lab.Holds(p) ? "+" : "")));
                if (sig != listSig) { listSig = sig; FillList(); }
            };
            Shown += (s, e) => { FillList(); FillAppTree(); refresh.Start(); };
        }

        class PetItem
        {
            public IPet P; public string Text;
            public override string ToString() { return Text; }
        }

        string PetName(IPet p) { return L.Of(p).Name; }

        void FillList()
        {
            var cur = sel;
            list.BeginUpdate();
            list.Items.Clear();
            foreach (var p in pets())
            {
                var xp = p as XmlPet;
                list.Items.Add(new PetItem { P = p, Text = (Lab.Holds(p) ? "◆ " : "   ") + PetName(p) + (xp != null ? " (" + xp.Def.DisplayName + ")" : "") });
            }
            list.EndUpdate();
            for (int i = 0; i < list.Items.Count; i++) if (((PetItem)list.Items[i]).P == cur) { list.SelectedIndex = i; break; }
            if (list.SelectedIndex < 0 && list.Items.Count > 0) list.SelectedIndex = 0;
        }

        void FillAnims()
        {
            anims.Items.Clear();
            var xp = sel as XmlPet;
            if (xp != null) foreach (var n in xp.Def.AnimList.Select(a => a.Name).Distinct().OrderBy(n => n)) anims.Items.Add(n);
            if (anims.Items.Count > 0) anims.SelectedIndex = 0;
            loop.Checked = false;
            if (sel != null) holdBtn.Text = Lab.Holds(sel) ? "Puść (wróć do życia)" : "Wstrzymaj życie";
        }

        void PlaySel()
        {
            if (sel == null || anims.SelectedItem == null) return;
            string n = anims.SelectedItem.ToString();
            bool ok = sel.Play(n);
            if (loop.Checked) Lab.Loop(sel, n);
            Note("animacja " + n + ": " + (ok ? "gra" : "nie teraz (zajęty, w powietrzu albo w ręce)"));
        }

        void RefreshState(bool force)
        {
            if (sel == null || !sel.Alive) { state.Text = "Wybierz zwierzaka z listy."; return; }
            var t = L.Of(sel); var xp = sel as XmlPet;
            holdBtn.Text = Lab.Holds(sel) ? "Puść (wróć do życia)" : "Wstrzymaj życie";
            state.Text =
                t.Name + (xp != null ? " – " + xp.Def.DisplayName : "") + (Lab.Holds(sel) ? "   [wstrzymany]" : "") + "\r\n" +
                "animacja:  " + (xp != null ? xp.AnimName : "?") + "\r\n" +
                "stoi na:   " + (xp != null ? xp.SupportName : "?") + "\r\n" +
                "pozycja:   x=" + sel.CX + "  stopy=" + sel.Feet + "  patrzy " + (sel.Facing > 0 ? "w prawo" : "w lewo") + "\r\n" +
                "wolny:     " + (sel.Free ? "tak" : "nie") + "   śpi: " + (sel.Sleeping ? "tak" : "nie") + "   w ręce: " + (sel.Dragged ? "tak" : "nie") + "\r\n" +
                "nastrój:   " + t.Mood + "\r\n" +
                "opis:      " + t.Label + "\r\n\r\n" +
                "Głód " + P(t.Hunger) + "  Nuda " + P(t.Bored) + "  Zimno " + P(t.Cold) + "\r\n" +
                "Brud " + P(t.Dirty) + "  Zmęcz. " + P(t.Tired) + "  Szczęś. " + P(t.Happy) + "\r\n" +
                (t.Trick != "" ? "sztuczka:  " + t.Trick + " (" + P(t.TrickSkill) + ")\r\n" : "");
            foreach (var b in bars)
            {
                if (b.Item2.Focused && !force) continue;
                int v = (int)Math.Round(Math.Max(0, Math.Min(1, b.Item4(t))) * 100);
                if (b.Item2.Value != v) b.Item2.Value = v;
                b.Item3.Text = v + "%";
            }
        }

        static string P(double v) { return ((int)Math.Round(v * 100)).ToString().PadLeft(3) + "%"; }

        void DrainLog()
        {
            List<string> lines;
            lock (pending) { if (pending.Count == 0) return; lines = pending.ToList(); pending.Clear(); }
            string who = sel != null ? PetName(sel) : null;
            log.BeginUpdate();
            foreach (var l in lines)
            {
                if (onlyThis.Checked && who != null && l.IndexOf(who, StringComparison.OrdinalIgnoreCase) < 0) continue;
                log.Items.Add(DateTime.Now.ToString("HH:mm:ss") + "  " + l);
            }
            while (log.Items.Count > 2000) log.Items.RemoveAt(0);
            log.EndUpdate();
            log.TopIndex = Math.Max(0, log.Items.Count - 1);
        }

        void Note(string what) { Social.Log("laboratorium: " + what); }

        // ---- drzewa polecen z menu
        void FillAppTree()
        {
            appTree.Nodes.Clear();
            var m = app.MenuForLab();
            AddItems(appTree.Nodes, m.Items);
        }

        void FillPetTree()
        {
            petTree.Nodes.Clear();
            var xp = sel as XmlPet;
            if (xp == null) return;
            var m = app.BuildPetMenu(xp);
            AddItems(petTree.Nodes, m.Items);
        }

        static void AddItems(TreeNodeCollection nodes, ToolStripItemCollection items)
        {
            foreach (ToolStripItem it in items)
            {
                var mi = it as ToolStripMenuItem;
                if (mi == null || string.IsNullOrEmpty(mi.Text)) continue;
                var n = nodes.Add(mi.Text.Replace("&", "") + (mi.CheckOnClick || mi.Checked ? (mi.Checked ? "  [✓]" : "  [ ]") : ""));
                n.Tag = mi;
                if (mi.DropDownItems.Count > 0) AddItems(n.Nodes, mi.DropDownItems);
            }
        }

        void RunNode(TreeNode n, bool appMenu)
        {
            var mi = n.Tag as ToolStripMenuItem;
            if (mi == null || mi.DropDownItems.Count > 0) return;
            Note("polecenie z menu: " + mi.Text);
            try { mi.PerformClick(); } catch (Exception ex) { Note("błąd: " + ex.Message); }
            if (appMenu) FillAppTree(); else FillPetTree();
            FillList();
        }

        // ---- pomocnicze
        Button Btn(Control parent, string text, int w, Action a)
        {
            var b = new Button { Text = text, Width = w, Height = 28 };
            b.Click += (s, e) => a();
            parent.Controls.Add(b);
            return b;
        }

        void Cmd(FlowLayoutPanel parent, string text, Action<IPet> a)
        {
            var b = new Button { Text = text, AutoSize = true, Height = 28 };
            b.Click += (s, e) =>
            {
                if (sel == null || !sel.Alive) return;
                try { a(sel); Note(text + ": " + PetName(sel)); } catch (Exception ex) { Note("błąd (" + text + "): " + ex.Message); }
            };
            parent.Controls.Add(b);
        }

        void Bar(TableLayoutPanel g, string text, Func<Traits, double> get, Action<Traits, double> set)
        {
            var tb = new TrackBar { Minimum = 0, Maximum = 100, TickFrequency = 10, Dock = DockStyle.Fill, AutoSize = false, Height = 28 };
            var val = new Label { Text = "", AutoSize = true, Anchor = AnchorStyles.Left };
            tb.Scroll += (s, e) => { if (sel != null) { set(L.Of(sel), tb.Value / 100.0); val.Text = tb.Value + "%"; } };
            g.Controls.Add(new Label { Text = text, AutoSize = true, Anchor = AnchorStyles.Left });
            g.Controls.Add(tb);
            g.Controls.Add(val);
            bars.Add(Tuple.Create(text, tb, val, get, set));
        }
    }

    // podglad grafik: powiekszona animacja wybranego zwierzaka, pasek klatek, linia stop i ramka komorki
    class LabPreview : Panel
    {
        readonly ComboBox anims, bg;
        readonly CheckBox live, frameBox, flip;
        readonly NumericUpDown zoom;
        readonly Button playBtn;
        readonly Label info;
        readonly Canvas canvas;
        readonly Timer timer;
        XmlPet pet;
        AnimDef anim;
        int pos;               // pozycja w liscie klatek animacji
        bool playing = true;
        int lastStep;

        public static string Folder { get { return System.IO.Path.Combine(Application.StartupPath, "laboratorium"); } }

        class Canvas : Panel { public Canvas() { DoubleBuffered = true; ResizeRedraw = true; } }

        public LabPreview()
        {
            Dock = DockStyle.Fill;
            var bar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 66, Padding = new Padding(4) };
            live = new CheckBox { Text = "na żywo (to, co robi teraz)", AutoSize = true, Margin = new Padding(4, 8, 10, 0) };
            bar.Controls.Add(live);
            bar.Controls.Add(new Label { Text = "Animacja:", AutoSize = true, Margin = new Padding(4, 8, 2, 0) });
            anims = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 150 };
            anims.SelectedIndexChanged += (s, e) => { anim = pet == null || anims.SelectedItem == null ? null : pet.Def.ByName(anims.SelectedItem.ToString()); pos = 0; canvas.Invalidate(); };
            bar.Controls.Add(anims);
            playBtn = B(bar, "⏸", 36, () => { playing = !playing; playBtn.Text = playing ? "⏸" : "▶"; });
            B(bar, "◀", 32, () => { playing = false; playBtn.Text = "▶"; Step(-1); });
            B(bar, "▶|", 36, () => { playing = false; playBtn.Text = "▶"; Step(1); });
            bar.Controls.Add(new Label { Text = "Powiększenie:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
            zoom = new NumericUpDown { Minimum = 1, Maximum = 8, Value = 3, Width = 46, DecimalPlaces = 0 };
            zoom.ValueChanged += (s, e) => canvas.Invalidate();
            bar.Controls.Add(zoom);
            bar.Controls.Add(new Label { Text = "Tło:", AutoSize = true, Margin = new Padding(10, 8, 2, 0) });
            bg = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            bg.Items.AddRange(new object[] { "szachownica", "ciemne", "jasne", "niebieskie" });
            bg.SelectedIndex = 0; bg.SelectedIndexChanged += (s, e) => canvas.Invalidate();
            bar.Controls.Add(bg);
            frameBox = new CheckBox { Text = "ramka komórki i linia stóp", Checked = true, AutoSize = true, Margin = new Padding(10, 8, 6, 0) };
            frameBox.CheckedChanged += (s, e) => canvas.Invalidate();
            bar.Controls.Add(frameBox);
            flip = new CheckBox { Text = "odbij (patrzy w prawo)", AutoSize = true, Margin = new Padding(6, 8, 6, 0) };
            flip.CheckedChanged += (s, e) => canvas.Invalidate();
            bar.Controls.Add(flip);
            B(bar, "Zapisz klatkę", 100, () => SaveFrame());
            B(bar, "Zapisz pasek animacji", 150, () => SaveStripNow());
            B(bar, "Otwórz folder", 100, () => { System.IO.Directory.CreateDirectory(Folder); System.Diagnostics.Process.Start("explorer.exe", "\"" + Folder + "\""); });
            info = new Label { Dock = DockStyle.Bottom, Height = 22, Padding = new Padding(6, 3, 0, 0), ForeColor = Color.DimGray };
            canvas = new Canvas { Dock = DockStyle.Fill };
            canvas.Paint += (s, e) => Draw(e.Graphics);
            Controls.Add(canvas); Controls.Add(info); Controls.Add(bar);
            timer = new Timer { Interval = 30 };
            timer.Tick += (s, e) => Tick();
            timer.Start();
            Disposed += (s, e) => timer.Stop();
        }

        Button B(Control parent, string text, int w, Action a)
        {
            var b = new Button { Text = text, Width = w, Height = 26 };
            b.Click += (s, e) => a();
            parent.Controls.Add(b);
            return b;
        }

        public void SetPet(XmlPet p)
        {
            pet = p;
            anims.Items.Clear();
            if (p != null) foreach (var n in p.Def.AnimList.Select(a => a.Name).Distinct().OrderBy(n => n)) anims.Items.Add(n);
            int i = anims.Items.IndexOf("idle");
            if (anims.Items.Count > 0) anims.SelectedIndex = i >= 0 ? i : 0;
            canvas.Invalidate();
        }

        static int Interval(AnimDef a)
        {
            int v; if (a != null && int.TryParse(a.Int1.Trim(), out v) && v > 10) return Math.Min(v, 2000);
            return 150;
        }

        void Step(int d)
        {
            if (anim == null || anim.Frames.Count == 0) return;
            pos = ((pos + d) % anim.Frames.Count + anim.Frames.Count) % anim.Frames.Count;
            canvas.Invalidate();
        }

        void Tick()
        {
            if (!Visible) return;
            if (live.Checked) { canvas.Invalidate(); return; }
            int now = Environment.TickCount;
            if (playing && anim != null && now - lastStep >= Interval(anim)) { lastStep = now; Step(1); }
        }

        void Background(Graphics g, Rectangle r)
        {
            switch (bg.SelectedIndex)
            {
                case 1: g.Clear(Color.FromArgb(30, 32, 40)); break;
                case 2: g.Clear(Color.FromArgb(245, 243, 236)); break;
                case 3: g.Clear(Color.FromArgb(40, 70, 130)); break;
                default:
                    g.Clear(Color.White);
                    using (var b = new SolidBrush(Color.FromArgb(225, 225, 225)))
                        for (int y = 0; y < r.Height; y += 12) for (int x = (y / 12) % 2 * 12; x < r.Width; x += 24) g.FillRectangle(b, x, y, 12, 12);
                    break;
            }
        }

        void Draw(Graphics g)
        {
            var r = canvas.ClientRectangle;
            Background(g, r);
            if (pet == null) { info.Text = "Wybierz zwierzaka z listy po lewej."; return; }
            var d = pet.Def;
            int z = (int)zoom.Value;
            int idx; string what;
            bool fl = flip.Checked;
            if (live.Checked) { idx = pet.FrameIndex; fl = pet.Flipped; what = "na żywo: " + pet.AnimName; }
            else
            {
                if (anim == null || anim.Frames.Count == 0) { info.Text = "Ta animacja nie ma klatek."; return; }
                if (pos >= anim.Frames.Count) pos = 0;
                idx = anim.Frames[pos];
                what = anim.Name + " – klatka " + (pos + 1) + "/" + anim.Frames.Count + ", co " + Interval(anim) + " ms";
            }
            int cw = d.CellW * z, ch = d.CellH * z;
            int ox = Math.Max(10, (r.Width - cw) / 2), oy = 14;
            g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
            var fr = d.GetFrame(idx, z, fl);
            g.DrawImage(fr, ox, oy, cw, ch);
            if (frameBox.Checked)
            {
                using (var p = new Pen(Color.FromArgb(150, 90, 120, 200)) { DashStyle = System.Drawing.Drawing2D.DashStyle.Dash }) g.DrawRectangle(p, ox, oy, cw - 1, ch - 1);
                using (var p = new Pen(Color.FromArgb(220, 230, 60, 60), 2)) g.DrawLine(p, ox - 30, oy + ch - 1, ox + cw + 30, oy + ch - 1);
            }
            // pasek wszystkich klatek animacji pod spodem
            if (!live.Checked && anim != null)
            {
                int n = anim.Frames.Count;
                double ts = Math.Min(1.0, Math.Max(0.35, (r.Width - 20) / (double)(n * d.CellW)));
                int tw = (int)(d.CellW * ts), th = (int)(d.CellH * ts);
                int ty = oy + ch + 16, tx0 = Math.Max(10, (r.Width - n * tw) / 2);
                for (int i = 0; i < n; i++)
                {
                    int tx = tx0 + i * tw;
                    if (tx + tw > r.Width) break;
                    g.DrawImage(d.GetFrame(anim.Frames[i], 1, fl), tx, ty, tw, th);
                    if (i == pos) using (var p = new Pen(Color.FromArgb(230, 230, 120, 30), 2)) g.DrawRectangle(p, tx + 1, ty + 1, tw - 3, th - 3);
                }
            }
            info.Text = d.DisplayName + " – " + what + "   (indeks w arkuszu " + idx + ", komórka " + d.CellW + "×" + d.CellH + ")";
        }

        // ---- zapis do plikow (dla czlowieka i do sprawdzania przez Claude'a)
        void SaveFrame()
        {
            if (pet == null) return;
            int idx = live.Checked ? pet.FrameIndex : (anim != null && anim.Frames.Count > 0 ? anim.Frames[pos] : 0);
            System.IO.Directory.CreateDirectory(Folder);
            string path = System.IO.Path.Combine(Folder, Safe(pet.Def.DisplayName) + "-" + Safe(live.Checked ? pet.AnimName : anim.Name) + "-" + idx + ".png");
            using (var b = pet.Def.GetFrame(idx, (int)zoom.Value, flip.Checked).Clone() as Bitmap) b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
            Social.Log("laboratorium: zapisano klatkę " + path);
        }

        void SaveStripNow()
        {
            if (pet == null || anim == null) return;
            string path = SaveStrip(pet.Def, anim, (int)zoom.Value);
            Social.Log("laboratorium: zapisano pasek " + path);
        }

        static string Safe(string s) { foreach (var c in System.IO.Path.GetInvalidFileNameChars()) s = s.Replace(c, '_'); return s.Replace(' ', '_'); }

        // pasek wszystkich klatek animacji z ramkami komorek, linia stop i numerami klatek
        public static string SaveStrip(PetDef d, AnimDef a, int z)
        {
            int n = Math.Max(1, a.Frames.Count), cw = d.CellW * z, ch = d.CellH * z, lab = 18;
            using (var b = new Bitmap(n * cw, ch + lab, System.Drawing.Imaging.PixelFormat.Format32bppArgb))
            using (var g = Graphics.FromImage(b))
            using (var f = new Font("Segoe UI", 9f))
            {
                g.Clear(Color.FromArgb(245, 243, 236));
                for (int i = 0; i < a.Frames.Count; i++)
                {
                    g.DrawImage(d.GetFrame(a.Frames[i], z, false), i * cw, 0, cw, ch);
                    using (var p = new Pen(Color.FromArgb(120, 90, 120, 200))) g.DrawRectangle(p, i * cw, 0, cw - 1, ch - 1);
                    g.DrawString((i + 1) + " (" + a.Frames[i] + ")", f, Brushes.DimGray, i * cw + 3, ch + 1);
                }
                using (var p = new Pen(Color.FromArgb(200, 230, 60, 60))) g.DrawLine(p, 0, ch - 1, n * cw, ch - 1);
                System.IO.Directory.CreateDirectory(Folder);
                string path = System.IO.Path.Combine(Folder, Safe(d.DisplayName) + "-" + Safe(a.Name) + ".png");
                b.Save(path, System.Drawing.Imaging.ImageFormat.Png);
                return path;
            }
        }
    }
}
