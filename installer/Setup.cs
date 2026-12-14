// Owieczka installer: a single exe with the program files embedded as resources.
// Installs per user (no admin): %LOCALAPPDATA%\Programs\Owieczka, Start menu and desktop shortcuts,
// optional autostart, an entry in "Apps & features" and an uninstaller (the same exe with /uninstall).
// Build: installer\build-installer.ps1

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Windows.Forms;
using Microsoft.Win32;

namespace OwieczkaSetup
{
    static class Program
    {
        public const string AppName = "Owieczka";
        public const string Version = "1.4";
        public const string UninstKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\Owieczka";
        public const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

        [STAThread]
        static void Main(string[] args)
        {
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length > 0 && args[0].Equals("/uninstall", StringComparison.OrdinalIgnoreCase)) { Uninstall(args.Length > 1 && args[1] == "/quiet"); return; }
            if (args.Length > 1 && args[0].Equals("/quiet", StringComparison.OrdinalIgnoreCase))
            {
                // cicha instalacja do podanego folderu: bez skrotu na pulpicie, bez autostartu, bez uruchamiania
                var f = new SetupForm();
                f.Quiet(args[1]);
                return;
            }
            Application.Run(new SetupForm());
        }

        public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName); } }
        public static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
        public static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

        public static void Shortcut(string lnk, string target, string dir)
        {
            var t = Type.GetTypeFromProgID("WScript.Shell");
            object sh = Activator.CreateInstance(t);
            object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
            var st = sc.GetType();
            st.InvokeMember("TargetPath", BindingFlags.SetProperty, null, sc, new object[] { target });
            st.InvokeMember("WorkingDirectory", BindingFlags.SetProperty, null, sc, new object[] { dir });
            st.InvokeMember("Description", BindingFlags.SetProperty, null, sc, new object[] { "Zwierzaki na pulpit" });
            st.InvokeMember("IconLocation", BindingFlags.SetProperty, null, sc, new object[] { target + ",0" });
            st.InvokeMember("Save", BindingFlags.InvokeMethod, null, sc, null);
        }

        // running Owieczka processes (to close them before copying files)
        public static List<Process> Running()
        {
            var l = new List<Process>();
            foreach (var p in Process.GetProcessesByName("Owieczka")) l.Add(p);
            return l;
        }

        public static string PathOf(Process p) { try { return p.MainModule.FileName; } catch (Exception) { return null; } }

        static void Uninstall(bool quiet)
        {
            string dir = null;
            using (var k = Registry.CurrentUser.OpenSubKey(UninstKey)) if (k != null) dir = k.GetValue("InstallLocation") as string;
            if (string.IsNullOrEmpty(dir)) dir = Path.GetDirectoryName(Application.ExecutablePath);
            if (!quiet && MessageBox.Show("Odinstalować Owieczkę?\n\nZostanie usunięty folder:\n" + dir + "\n(razem z pamięcią zwierzaków).", "Owieczka", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            foreach (var p in Running()) { try { p.Kill(); p.WaitForExit(3000); } catch (Exception) { } }
            try { File.Delete(StartMenuLnk); } catch (Exception) { }
            try { File.Delete(DesktopLnk); } catch (Exception) { }
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true)) if (k != null) k.DeleteValue("Owieczka", false);
            Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false);
            // the uninstaller lives in that folder - delete it after this process exits
            string self = Application.ExecutablePath;
            bool inside = self.StartsWith(dir, StringComparison.OrdinalIgnoreCase);
            foreach (var f in Directory.Exists(dir) ? Directory.GetFiles(dir, "*", SearchOption.AllDirectories) : new string[0])
                if (!string.Equals(f, self, StringComparison.OrdinalIgnoreCase)) { try { File.Delete(f); } catch (Exception) { } }
            if (inside)
                Process.Start(new ProcessStartInfo("cmd.exe", "/c ping 127.0.0.1 -n 3 > nul & rmdir /s /q \"" + dir + "\"") { WindowStyle = ProcessWindowStyle.Hidden, CreateNoWindow = true });
            else { try { Directory.Delete(dir, true); } catch (Exception) { } }
            if (!quiet) MessageBox.Show("Owieczka została odinstalowana. Do zobaczenia!", "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Information);
        }
    }

    class SetupForm : Form
    {
        readonly TextBox dirBox;
        readonly CheckBox cbStart, cbDesk, cbAuto, cbRun, cbMove;
        readonly Button go, browse;
        readonly ProgressBar bar;
        readonly Label status;
        readonly string oldMemory;
        bool done;

        public SetupForm()
        {
            Text = "Instalator Owieczki " + Program.Version;
            FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = false;
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(500, 360);
            Font = new Font("Segoe UI", 9.5f);
            BackColor = Color.White;
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch (Exception) { }

            var head = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Color.FromArgb(28, 36, 58) };
            try
            {
                // baner z zwierzakami pod lampkami (prawa strona), lewa strona ciemna pod napisy
                var bs = System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream("baner.png");
                if (bs != null) { head.BackgroundImage = Image.FromStream(bs); head.BackgroundImageLayout = ImageLayout.Stretch; }
            }
            catch (Exception) { }
            var pic = new PictureBox { Image = Icon != null ? Icon.ToBitmap() : null, SizeMode = PictureBoxSizeMode.Zoom, Bounds = new Rectangle(18, 15, 48, 48), BackColor = Color.Transparent };
            var t1 = new Label { Text = "Owieczka", ForeColor = Color.White, Font = new Font("Segoe UI Semibold", 16f), AutoSize = true, Location = new Point(78, 12), BackColor = Color.Transparent };
            var t2 = new Label { Text = "Zwierzaki na pulpit", ForeColor = Color.FromArgb(190, 205, 235), AutoSize = true, Location = new Point(80, 46), BackColor = Color.Transparent };
            head.Controls.Add(pic); head.Controls.Add(t1); head.Controls.Add(t2);
            Controls.Add(head);

            Controls.Add(new Label { Text = "Folder instalacji:", AutoSize = true, Location = new Point(20, 94) });
            dirBox = new TextBox { Text = Program.DefaultDir, Bounds = new Rectangle(20, 116, 370, 26) };
            browse = new Button { Text = "Zmień…", Bounds = new Rectangle(398, 114, 82, 28) };
            browse.Click += (s, e) =>
            {
                using (var d = new FolderBrowserDialog { Description = "Wybierz folder dla Owieczki", SelectedPath = dirBox.Text })
                    if (d.ShowDialog(this) == DialogResult.OK) dirBox.Text = Path.Combine(d.SelectedPath, "Owieczka");
            };
            Controls.Add(dirBox); Controls.Add(browse);

            cbStart = new CheckBox { Text = "Skrót w menu Start", Checked = true, AutoSize = true, Location = new Point(22, 156) };
            cbDesk = new CheckBox { Text = "Skrót na pulpicie", Checked = true, AutoSize = true, Location = new Point(22, 180) };
            cbAuto = new CheckBox { Text = "Uruchamiaj razem z Windows", Checked = true, AutoSize = true, Location = new Point(22, 204) };
            cbRun = new CheckBox { Text = "Uruchom Owieczkę po instalacji", Checked = true, AutoSize = true, Location = new Point(22, 228) };
            Controls.AddRange(new Control[] { cbStart, cbDesk, cbAuto, cbRun });

            // an already running copy elsewhere: offer to move its pets' memory
            foreach (var p in Program.Running())
            {
                string exe = Program.PathOf(p);
                if (exe == null) continue;
                string mem = Path.Combine(Path.GetDirectoryName(exe), "owieczka-pamiec.txt");
                if (File.Exists(mem) && !string.Equals(Path.GetDirectoryName(exe), Program.DefaultDir, StringComparison.OrdinalIgnoreCase)) { oldMemory = mem; break; }
            }
            cbMove = new CheckBox { Text = "Przenieś zwierzaki i ustawienia z działającej Owieczki", Checked = oldMemory != null, Enabled = oldMemory != null, Visible = oldMemory != null, AutoSize = true, Location = new Point(22, 252) };
            Controls.Add(cbMove);

            bar = new ProgressBar { Bounds = new Rectangle(20, 286, 460, 14), Visible = false };
            status = new Label { Text = "", AutoSize = false, Bounds = new Rectangle(20, 304, 300, 40), ForeColor = Color.DimGray };
            go = new Button { Text = "Zainstaluj", Bounds = new Rectangle(370, 314, 110, 32), BackColor = Color.FromArgb(60, 140, 90), ForeColor = Color.White, FlatStyle = FlatStyle.Flat };
            go.FlatAppearance.BorderSize = 0;
            go.Click += (s, e) => { if (done) Close(); else Install(); };
            AcceptButton = go;
            Controls.Add(bar); Controls.Add(status); Controls.Add(go);
        }

        public void Quiet(string dir)
        {
            dirBox.Text = dir; cbDesk.Checked = false; cbAuto.Checked = false; cbRun.Checked = false; cbStart.Checked = true;
            quiet = true;
            Install();
        }
        bool quiet;

        void Install()
        {
            string dir = dirBox.Text.Trim();
            if (dir.Length == 0) return;
            go.Enabled = browse.Enabled = dirBox.Enabled = false;
            bar.Visible = true;
            try
            {
                // 1. close running copies (files may be in use; the memory is saved every few seconds)
                var running = Program.Running();
                if (running.Count > 0)
                {
                    status.Text = "Zamykam działającą Owieczkę…"; Refresh();
                    foreach (var p in running) { try { p.Kill(); p.WaitForExit(4000); } catch (Exception) { } }
                }
                Directory.CreateDirectory(dir);

                // 2. files from resources ("files/<relative path>")
                var asm = Assembly.GetExecutingAssembly();
                var list = new List<string[]>();     // manifest: "<resource>\t<relative path>"
                using (var ms = asm.GetManifestResourceStream("manifest.txt"))
                using (var rd = new StreamReader(ms, System.Text.Encoding.UTF8))
                {
                    string line;
                    while ((line = rd.ReadLine()) != null) { var f = line.Split('\t'); if (f.Length == 2) list.Add(f); }
                }
                bar.Maximum = list.Count + 3;
                foreach (var it in list)
                {
                    string n = it[0], rel = it[1].Replace('/', Path.DirectorySeparatorChar);
                    string dst = Path.Combine(dir, rel);
                    status.Text = "Kopiuję: " + rel; status.Refresh();
                    Directory.CreateDirectory(Path.GetDirectoryName(dst));
                    using (var src = asm.GetManifestResourceStream(n))
                    using (var f = File.Create(dst)) src.CopyTo(f);
                    bar.Value++;
                }
                // 3. pets' memory from the old copy (only if the new folder has none)
                string mem = Path.Combine(dir, "owieczka-pamiec.txt");
                if (cbMove.Checked && oldMemory != null && !File.Exists(mem)) File.Copy(oldMemory, mem);

                // 4. uninstaller = this exe
                string uninst = Path.Combine(dir, "Odinstaluj.exe");
                if (!string.Equals(Application.ExecutablePath, uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(Application.ExecutablePath, uninst, true);
                bar.Value++;

                string exe = Path.Combine(dir, "Owieczka.exe");
                if (cbStart.Checked) Program.Shortcut(Program.StartMenuLnk, exe, dir);
                if (cbDesk.Checked) Program.Shortcut(Program.DesktopLnk, exe, dir);
                using (var k = Registry.CurrentUser.CreateSubKey(Program.RunKey))
                {
                    if (cbAuto.Checked) k.SetValue("Owieczka", "\"" + exe + "\""); else k.DeleteValue("Owieczka", false);
                }
                using (var k = Registry.CurrentUser.CreateSubKey(Program.UninstKey))
                {
                    k.SetValue("DisplayName", "Owieczka");
                    k.SetValue("DisplayVersion", Program.Version);
                    k.SetValue("Publisher", "socynpl");
                    k.SetValue("DisplayIcon", exe + ",0");
                    k.SetValue("InstallLocation", dir);
                    k.SetValue("UninstallString", "\"" + uninst + "\" /uninstall");
                    k.SetValue("QuietUninstallString", "\"" + uninst + "\" /uninstall /quiet");
                    k.SetValue("NoModify", 1, RegistryValueKind.DWord);
                    k.SetValue("NoRepair", 1, RegistryValueKind.DWord);
                    long size = Directory.GetFiles(dir, "*", SearchOption.AllDirectories).Sum(f => new FileInfo(f).Length) / 1024;
                    k.SetValue("EstimatedSize", (int)size, RegistryValueKind.DWord);
                }
                bar.Value = bar.Maximum;
                status.Text = "Gotowe! Owieczka jest zainstalowana.";
                if (cbRun.Checked) Process.Start(new ProcessStartInfo(exe) { WorkingDirectory = dir });
                go.Text = "Zamknij"; go.Enabled = true; done = true;
                foreach (var c in new Control[] { cbStart, cbDesk, cbAuto, cbRun, cbMove }) c.Enabled = false;
            }
            catch (Exception ex)
            {
                status.Text = "";
                if (quiet) { Environment.ExitCode = 1; Console.Error.WriteLine(ex); return; }
                MessageBox.Show(this, "Instalacja nie powiodła się:\n" + ex.Message, "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Error);
                go.Enabled = browse.Enabled = dirBox.Enabled = true;
            }
        }
    }
}
