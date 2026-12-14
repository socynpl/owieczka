// Lista utworow z folderu "muzyka": dwuklik (albo Enter, albo "Graj") wlacza wybrany utwor.
// Grany utwor jest pogrubiony z nutka; dlugosci utworow licza sie w tle.

using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Threading;
using System.Windows.Forms;

namespace Owieczka
{
    class MusicList : Form
    {
        static MusicList inst;
        public static bool IsOpen { get { return inst != null && !inst.IsDisposed; } }

        static Action save;

        public static void Toggle(Action saveAll)
        {
            save = saveAll;
            if (IsOpen) { inst.Close(); return; }
            inst = new MusicList();
            inst.Show();
        }

        // test: zaznacza utwor i wlacza go tak samo jak dwuklik
        public static void TestPick(int i)
        {
            if (!IsOpen || i >= inst.lv.Items.Count) return;
            inst.lv.SelectedIndices.Clear();
            inst.lv.Items[i].Selected = true;
            inst.PlaySelected();
        }

        readonly ListView lv;
        readonly Button play, stop, folder;
        readonly Label hint;
        readonly MenuStrip menu;
        readonly ToolStripMenuItem soundMenu;
        readonly System.Windows.Forms.Timer refresh;
        int shownTrack = -2, shownCount = -1;
        bool shownPlaying;
        Font bold;

        MusicList()
        {
            float u = Lights.Scale;
            Text = "Lista utworów";
            FormBorderStyle = FormBorderStyle.SizableToolWindow;
            ShowInTaskbar = false;
            TopMost = true;
            StartPosition = FormStartPosition.Manual;
            ClientSize = new Size((int)(420 * u), (int)(520 * u));
            MinimumSize = new Size((int)(300 * u), (int)(240 * u));
            // obok sterownika lampek, jesli jest otwarty
            var c = Lights.Controller;
            var wa = Screen.PrimaryScreen.WorkingArea;
            Point p = new Point(wa.Right - Width - 24, wa.Bottom - Height - 24);
            if (c != null && !c.IsDisposed)
            {
                var ca = Screen.FromControl(c).WorkingArea;
                int y = Math.Max(ca.Top, c.Bottom - Height);
                p = c.Left - Width - 8 >= ca.Left ? new Point(c.Left - Width - 8, y) : new Point(c.Right + 8, y);    // z lewej, a gdy brak miejsca - z prawej
            }
            var area = Screen.FromPoint(new Point(p.X + Width / 2, p.Y + 20)).WorkingArea;
            Location = new Point(Math.Max(area.Left, Math.Min(area.Right - Width, p.X)), Math.Max(area.Top, Math.Min(area.Bottom - Height, p.Y)));

            lv = new ListView { View = View.Details, FullRowSelect = true, HideSelection = false, MultiSelect = false, HeaderStyle = ColumnHeaderStyle.Nonclickable, Dock = DockStyle.Fill, BorderStyle = BorderStyle.None };
            lv.Columns.Add("", (int)(34 * u), HorizontalAlignment.Right);
            lv.Columns.Add("Utwór", (int)(300 * u));
            lv.Columns.Add("Czas", (int)(56 * u), HorizontalAlignment.Right);
            lv.DoubleClick += (s, e) => PlaySelected();
            lv.KeyDown += (s, e) => { if (e.KeyCode == Keys.Enter) { PlaySelected(); e.Handled = true; } };
            lv.Resize += (s, e) => FitColumns();

            var bar = new Panel { Dock = DockStyle.Bottom, Height = (int)(40 * u), Padding = new Padding((int)(8 * u)) };
            play = new Button { Text = "▶  Graj", Width = (int)(84 * u), Dock = DockStyle.Left };
            stop = new Button { Text = "■  Stop", Width = (int)(84 * u), Dock = DockStyle.Left };
            folder = new Button { Text = "Folder…", Width = (int)(84 * u), Dock = DockStyle.Right };
            hint = new Label { Text = "dwuklik = zagraj", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleCenter };
            play.Click += (s, e) => PlaySelected();
            stop.Click += (s, e) => { XmasMusic.Set(false); Changed(); };
            folder.Click += (s, e) => { Directory.CreateDirectory(XmasMusic.Folder); Process.Start("explorer.exe", "\"" + XmasMusic.Folder + "\""); };
            var gap = new Panel { Width = (int)(6 * u), Dock = DockStyle.Left };
            bar.Controls.Add(hint); bar.Controls.Add(folder); bar.Controls.Add(stop); bar.Controls.Add(gap); bar.Controls.Add(play);
            // menu "Brzmienie": ten sam wybor co w menu ikony (Lampki choinkowe -> Brzmienia muzyki)
            menu = new MenuStrip { Dock = DockStyle.Top };
            soundMenu = new ToolStripMenuItem("Brzmienie");
            soundMenu.DropDownItems.Add("-");      // wypelniane przy otwarciu
            soundMenu.DropDownOpening += (s, e) => FillSoundMenu();
            menu.Items.Add(soundMenu);
            MainMenuStrip = menu;
            Controls.Add(lv);
            Controls.Add(bar);
            Controls.Add(menu);

            ApplyTheme();
            Theme.Changed += ApplyTheme;
            Fill();
            refresh = new System.Windows.Forms.Timer { Interval = 700 };
            refresh.Tick += (s, e) => Mark();
            refresh.Start();
        }

        protected override void OnHandleCreated(EventArgs e) { base.OnHandleCreated(e); LedgeMap.ExcludeFromCapture(Handle); }

        protected override void OnFormClosed(FormClosedEventArgs e)
        {
            refresh.Stop();
            Theme.Changed -= ApplyTheme;
            if (bold != null) bold.Dispose();
            base.OnFormClosed(e);
        }

        void FillSoundMenu()
        {
            soundMenu.DropDownItems.Clear();
            string sfn = XmasMusic.SoundFontName;
            int cur = XmasMusic.Sound;
            if (sfn == null && cur <= 1) cur = 3;
            for (int m = 0; m < 4; m++)
            {
                int mode = m;
                string label = m == 0 ? (sfn != null ? "Obecne (SoundFont: " + sfn + ")" : "Obecne (brak pliku .sf2)") : XmasMusic.SoundNames[m];
                soundMenu.DropDownItems.Add(new ToolStripMenuItem(label, null, (s, e) => { XmasMusic.SetSound(mode); Changed(); })
                { Checked = cur == m, Enabled = m >= 2 || sfn != null });
            }
            UpdateSoundTitle();
        }

        // w pasku menu widac, jakie brzmienie jest wybrane
        void UpdateSoundTitle()
        {
            int cur = XmasMusic.Sound;
            if (XmasMusic.SoundFontName == null && cur <= 1) cur = 3;
            string t = "Brzmienie: " + (cur == 0 ? "obecne" : XmasMusic.SoundNames[cur].ToLowerInvariant());
            if (soundMenu.Text != t) soundMenu.Text = t;
        }

        void FitColumns()
        {
            int w = lv.ClientSize.Width - lv.Columns[0].Width - lv.Columns[2].Width - 2;
            if (w > 60) lv.Columns[1].Width = w;
        }

        void ApplyTheme()
        {
            if (IsDisposed) return;
            bool xp = Theme.XP;
            Font = xp ? new Font("Tahoma", 8.25f) : new Font("Segoe UI", 9f);
            if (bold != null) bold.Dispose();
            bold = new Font(Font, FontStyle.Bold);
            BackColor = xp ? Theme.Face : Color.FromArgb(34, 26, 40);
            lv.BackColor = xp ? Color.White : Color.FromArgb(24, 18, 30);
            lv.ForeColor = xp ? Color.Black : Color.FromArgb(245, 236, 250);
            hint.ForeColor = xp ? Theme.Dim : Color.FromArgb(170, 155, 185);
            menu.BackColor = xp ? Theme.Face : Color.FromArgb(44, 34, 52);
            soundMenu.ForeColor = xp ? Color.Black : Color.FromArgb(245, 236, 250);
            menu.Font = Font;
            foreach (var b in new[] { play, stop, folder })
            {
                if (xp) { b.FlatStyle = FlatStyle.System; b.UseVisualStyleBackColor = true; }
                else
                {
                    b.FlatStyle = FlatStyle.Flat; b.BackColor = Color.FromArgb(62, 50, 72); b.ForeColor = Color.FromArgb(245, 236, 250);
                    b.FlatAppearance.BorderColor = Color.FromArgb(110, 95, 125);
                }
            }
            shownTrack = -2; Mark();
        }

        void Fill()
        {
            XmasMusic.Scan();
            var files = XmasMusic.Files.ToArray();
            lv.BeginUpdate();
            lv.Items.Clear();
            lv.Groups.Clear();
            bool grouped = Array.Exists(files, f => XmasMusic.CategoryOf(f) != "");     // podfoldery = grupy na liscie (Kolędy, Piosenki świąteczne)
            for (int i = 0; i < files.Length; i++)
            {
                var it = new ListViewItem(new[] { (i + 1).ToString(), XmasMusic.TitleOf(files[i]), "" });
                if (grouped)
                {
                    string cat = XmasMusic.CategoryOf(files[i]);
                    if (cat == "") cat = "Pozostałe";
                    var g = lv.Groups[cat] ?? lv.Groups.Add(cat, cat);
                    it.Group = g;
                }
                lv.Items.Add(it);
            }
            lv.EndUpdate();
            FitColumns();
            shownCount = files.Length; shownTrack = -2;
            Mark();
            if (files.Length > 0 && XmasMusic.Track < lv.Items.Count) lv.Items[XmasMusic.Track].EnsureVisible();
            lengthFiles = files;
            if (IsHandleCreated) StartLengths();
        }

        string[] lengthFiles;

        protected override void OnShown(EventArgs e) { base.OnShown(e); StartLengths(); }

        // dlugosci w tle (kazdy plik czyta sie kilka milisekund); okno musi juz istniec
        void StartLengths()
        {
            var files = lengthFiles;
            if (files == null) return;
            lengthFiles = null;
            var t = new Thread(() =>
            {
                for (int i = 0; i < files.Length; i++)
                {
                    int ms = XmasMusic.LengthOf(files[i]), ii = i;
                    if (IsDisposed) return;
                    try { BeginInvoke((Action)(() => { if (ii < lv.Items.Count) lv.Items[ii].SubItems[2].Text = ms < 0 ? "błąd" : XmasMusic.Fmt(ms); })); }
                    catch (InvalidOperationException) { return; }
                }
            }) { IsBackground = true, Name = "dlugosci utworow", Priority = ThreadPriority.BelowNormal };
            t.Start();
        }

        // wyroznienie granego utworu
        void Mark()
        {
            XmasMusic.Scan();
            UpdateSoundTitle();
            if (XmasMusic.Count != shownCount) { Fill(); return; }
            int tr = XmasMusic.Track; bool pl = XmasMusic.Playing;
            if (tr == shownTrack && pl == shownPlaying) return;
            shownTrack = tr; shownPlaying = pl;
            var dimC = Theme.XP ? Color.Black : Color.FromArgb(245, 236, 250);
            var hot = Theme.XP ? Color.FromArgb(0, 70, 213) : Color.FromArgb(255, 120, 210);
            lv.BeginUpdate();
            for (int i = 0; i < lv.Items.Count; i++)
            {
                bool cur = i == tr && pl;
                var it = lv.Items[i];
                it.Font = cur ? bold : Font;
                it.ForeColor = cur ? hot : dimC;
                it.Text = cur ? "♪" : (i + 1).ToString();
            }
            lv.EndUpdate();
            play.Enabled = XmasMusic.Count > 0;
            stop.Enabled = pl;
        }

        void PlaySelected()
        {
            if (lv.SelectedIndices.Count == 0) { if (!XmasMusic.Playing) XmasMusic.Set(true); Changed(); return; }
            XmasMusic.PlayIndex(lv.SelectedIndices[0]);
            Changed();
        }

        void Changed()
        {
            shownTrack = -2; Mark();
            var c = Lights.Controller;
            if (c != null && !c.IsDisposed) c.Invalidate();
            if (save != null) save();
        }
    }
}
