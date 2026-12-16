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
        public const string Version = Owieczka.Wersja.Nr;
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
            if (args.Length > 1 && args[0].Equals("/aktualizacja", StringComparison.OrdinalIgnoreCase))
            {
                // aktualizacja uruchomiona z programu: ten sam folder, autostart i skroty bez zmian, potem start Owieczki
                var f = new SetupForm();
                f.Aktualizuj(args[1]);
                Application.Run(f);
                return;
            }
            Application.Run(new SetupForm());
        }

        public static string DefaultDir { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", AppName); } }
        public static string StartMenuLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Programs), AppName + ".lnk"); } }
        public static string DesktopLnk { get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), AppName + ".lnk"); } }

        // Dokad prowadzi istniejacy skrot (null, gdy brak albo nie da sie odczytac).
        public static string ShortcutTarget(string lnk)
        {
            try
            {
                if (!File.Exists(lnk)) return null;
                var t = Type.GetTypeFromProgID("WScript.Shell");
                object sh = Activator.CreateInstance(t);
                object sc = t.InvokeMember("CreateShortcut", BindingFlags.InvokeMethod, null, sh, new object[] { lnk });
                return sc.GetType().InvokeMember("TargetPath", BindingFlags.GetProperty, null, sc, null) as string;
            }
            catch (Exception) { return null; }
        }
        // Czy plik (skrot, wpis autostartu) nalezy do tej instalacji: pusty/nieistniejacy albo wskazuje do jej folderu.
        public static bool Ours(string path, string dir)
        {
            if (string.IsNullOrEmpty(path)) return true;
            try { return Path.GetFullPath(path.Trim().Trim('"')).StartsWith(Path.GetFullPath(dir).TrimEnd('\\') + "\\", StringComparison.OrdinalIgnoreCase); }
            catch (Exception) { return false; }
        }
        public static void DeleteShortcutIfOurs(string lnk, string dir) { if (File.Exists(lnk) && ShortcutTarget(lnk) != null && Ours(ShortcutTarget(lnk), dir)) try { File.Delete(lnk); } catch (Exception) { } }
        public static void RemoveRunIfOurs(string dir)
        {
            using (var k = Registry.CurrentUser.OpenSubKey(RunKey, true))
                if (k != null && k.GetValue("Owieczka") is string && Ours((string)k.GetValue("Owieczka"), dir)) k.DeleteValue("Owieczka", false);
        }

        public static void Shortcut(string lnk, string target, string dir)
        {
            if (!Ours(ShortcutTarget(lnk), dir)) return;          // skrot do innej kopii Owieczki zostaje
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

        internal static bool Same(string a, string b)
        {
            return !string.IsNullOrWhiteSpace(a) && !string.IsNullOrWhiteSpace(b) &&
                string.Equals(Path.GetFullPath(a).TrimEnd('\\'), Path.GetFullPath(b).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase);
        }
        internal static string Installed()
        {
            using (var k = Registry.CurrentUser.OpenSubKey(UninstKey))
                return k == null ? null : k.GetValue("InstallLocation") as string;
        }
        internal static string SafeFile(string dir, string relative)
        {
            string root = Path.GetFullPath(dir).TrimEnd('\\') + "\\";
            string file = Path.GetFullPath(Path.Combine(root, relative));
            if (Path.IsPathRooted(relative) || relative.Contains(":") ||
                !file.StartsWith(root, StringComparison.OrdinalIgnoreCase) || Same(root, Path.GetPathRoot(root)))
                throw new IOException("Nieprawidłowa ścieżka pakietu.");
            for (string p = file; p != null; p = Path.GetDirectoryName(p))
            {
                if ((File.Exists(p) || Directory.Exists(p)) && (File.GetAttributes(p) & FileAttributes.ReparsePoint) != 0)
                    throw new IOException("Wybierz folder bez łączy.");
            }
            return file;
        }
        static bool EqualContents(Stream src, string file)
        {
            using (var h = System.Security.Cryptography.SHA256.Create())
            using (var disk = File.OpenRead(file))
                return h.ComputeHash(src).SequenceEqual(h.ComputeHash(disk));
        }
        internal static void RemovePackaged(string dir, Assembly asm)
        {
            using (var rd = new StreamReader(asm.GetManifestResourceStream("manifest.txt")))
            {
                string line;
                while ((line = rd.ReadLine()) != null)
                {
                    var pair = line.Split('\t');
                    if (pair.Length != 2) throw new InvalidDataException();
                    string file = SafeFile(dir, pair[1]);
                    if (!File.Exists(file)) continue;
                    using (var src = asm.GetManifestResourceStream(pair[0]))
                        if (src != null && EqualContents(src, file)) File.Delete(file);
                }
            }
        }
        internal static string ContentHash(string path)
        {
            using (var stream=File.OpenRead(path))
            using (var hash=System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(hash.ComputeHash(stream));
        }
        internal static string PutFile(string dir,string rel,Stream src,string previous)
        {
            string target=SafeFile(dir,rel);
            Directory.CreateDirectory(Path.GetDirectoryName(target));
            string tmp=target+"."+Guid.NewGuid().ToString("N")+".tmp";
            try
            {
                using (var f=new FileStream(tmp,FileMode.CreateNew,FileAccess.Write)) { src.CopyTo(f); f.Flush(true); }
                string hash=ContentHash(tmp);
                if (File.Exists(target))
                {
                    string actual=ContentHash(target);
                    if (actual==hash) return hash;
                    string root=rel.Replace('\\','/').Split('/')[0].ToLowerInvariant();
                    if ((root=="muzyka" || root=="dzwieki" || root=="brzmienia") && actual!=previous)
                    {
                        string side=SafeFile(dir,rel+".nowa-"+hash.Replace("-","").Substring(0,12));
                        if (!File.Exists(side)) File.Move(tmp,side);
                        else if (ContentHash(side)!=hash) throw new IOException("Konflikt kopii nowego utworu.");
                        return null;
                    }
                    File.Replace(tmp,target,null);
                }
                else File.Move(tmp,target);
                return hash;
            }
            finally { if (File.Exists(tmp)) File.Delete(tmp); }
        }
        internal static void CopyProfile(string from, string to)
        {
            if (Same(from, to)) return;
            if (File.Exists(SafeFile(from,"owieczka-pamiec.txt.pending")) || File.Exists(SafeFile(to,"owieczka-pamiec.txt.pending")))
                throw new IOException("Dokończ odzyskiwanie profilu w Owieczce przed migracją.");
            var files = new[] { "owieczka-pamiec.txt", "owieczka-dusze.txt", "owieczka-dzienniki.txt", "owieczka-pamiec.txt.sha256", "owieczka-wypowiedzi.txt" };
            if (files.Any(n => File.Exists(SafeFile(to,n)))) throw new IOException("W miejscu docelowym istnieje już profil.");
            if (!File.Exists(SafeFile(from,files[0]))) throw new IOException("Brak pamięci źródłowej.");
            var stage = SafeFile(to, ".profil-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(stage);
            var ready = new List<string>();
            var moved = new List<string>();
            try
            {
                foreach (var name in files)
                {
                    var src = SafeFile(from, name);
                    if (!File.Exists(src)) continue;
                    var tmp = SafeFile(stage,name);
                    File.Copy(src,tmp);
                    ready.Add(name);
                    using (var stream = File.OpenRead(src))
                        if (!EqualContents(stream,tmp)) throw new IOException("Błąd weryfikacji kopii.");
                }
                foreach (var name in ready)
                {
                    File.Move(SafeFile(stage,name), SafeFile(to,name));
                    moved.Add(name);
                }
            }
            catch
            {
                foreach (var name in moved) File.Move(SafeFile(to,name), SafeFile(stage,name));
                throw;
            }
            finally
            {
                foreach (var name in ready) File.Delete(SafeFile(stage,name));
                Directory.Delete(stage, false);
            }
        }
        static void Uninstall(bool quiet)
        {
            string dir = Installed();
            if (!Same(dir, Path.GetDirectoryName(Application.ExecutablePath)) ||
                !Same(Application.ExecutablePath, Path.Combine(dir, "Odinstaluj.exe")) || Running().Count != 0)
            {
                Environment.ExitCode = 1;
                if (!quiet) MessageBox.Show("Zamknij Owieczkę z menu i użyj deinstalatora z folderu instalacji.");
                return;
            }
            if (!quiet && MessageBox.Show("Usunąć niezmienione pliki programu z " + dir +
                "?\nProfil, własne pliki i sam deinstalator pozostaną.", "Owieczka", MessageBoxButtons.YesNo) != DialogResult.Yes) return;
            try { RemovePackaged(dir, Assembly.GetExecutingAssembly()); }
            catch (Exception ex) { Environment.ExitCode = 1; if (!quiet) MessageBox.Show(ex.Message); return; }
            DeleteShortcutIfOurs(StartMenuLnk, dir);              // skroty i autostart innej kopii zostaja
            DeleteShortcutIfOurs(DesktopLnk, dir);
            RemoveRunIfOurs(dir);
            try { File.Delete(Path.Combine(dir, ".owieczka-instalacja")); } catch (Exception) { }
            Registry.CurrentUser.DeleteSubKeyTree(UninstKey, false);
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
                if (File.Exists(mem)) { oldMemory = mem; break; }
            }
            cbMove = new CheckBox { Text = "Kopiuj zwierzaki, ustawienia, dusze i dzienniki", Checked = oldMemory != null, Enabled = oldMemory != null, Visible = oldMemory != null, AutoSize = true, Location = new Point(22, 252) };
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
        bool quiet, update;

        public void Aktualizuj(string dir)
        {
            dirBox.Text = dir; update = true;
            cbStart.Checked = true; cbDesk.Checked = File.Exists(Program.DesktopLnk); cbRun.Checked = true;
            Text = "Owieczka – aktualizacja do wersji " + Program.Version;
            Shown += (s, e) =>
            {
                status.Text = "Czekam, aż Owieczka się zamknie…";
                var t = new Timer { Interval = 500 }; int waited = 0;
                t.Tick += (s2, e2) =>
                {
                    waited += 500;
                    if (Program.Running().Count != 0 && waited < 30000) return;
                    t.Stop(); t.Dispose();
                    Install();
                    if (done) { var c = new Timer { Interval = 2500 }; c.Tick += (s3, e3) => { c.Stop(); Close(); }; c.Start(); }
                };
                t.Start();
            };
        }

        void Install()
        {
            string dir = dirBox.Text.Trim();
            if (dir.Length == 0) return;
            go.Enabled = browse.Enabled = dirBox.Enabled = false;
            bar.Visible = true;
            try
            {
                if (Program.Running().Count != 0)
                    throw new IOException("Zamknij Owieczkę z menu w zasobniku, potem ponów instalację.");
                dir = Path.GetFullPath(dir);
                Program.SafeFile(dir, "Owieczka.exe");
                // znacznik ".owieczka-instalacja": folder zaczety przez ten instalator (np. przerwana pierwsza instalacja) mozna dokonczyc
                if (Directory.Exists(dir) && Directory.EnumerateFileSystemEntries(dir).Any() &&
                    !(Program.Same(dir, Program.Installed()) && File.Exists(Program.SafeFile(dir,"Odinstaluj.exe"))) &&
                    !File.Exists(Path.Combine(dir, ".owieczka-instalacja")))
                    throw new IOException("Wybierz nowy, pusty podfolder dla Owieczki.");
                Directory.CreateDirectory(dir);
                File.WriteAllText(Path.Combine(dir, ".owieczka-instalacja"), Program.Version);
                Program.SafeFile(dir, "Odinstaluj.exe");
                if (cbMove.Checked && oldMemory != null) Program.CopyProfile(Path.GetDirectoryName(oldMemory), dir);

                // 2. files from resources ("files/<relative path>")
                var asm = Assembly.GetExecutingAssembly();
                var list = new List<string[]>();     // manifest: "<resource>\t<relative path>"
                using (var ms = asm.GetManifestResourceStream("manifest.txt"))
                using (var rd = new StreamReader(ms, System.Text.Encoding.UTF8))
                {
                    string line;
                    while ((line = rd.ReadLine()) != null) { var f = line.Split('\t'); if (f.Length == 2) list.Add(f); }
                }
                string ownership=Program.SafeFile(dir,".owieczka-pakiet.sha256");
                var previous=new Dictionary<string,string>(StringComparer.OrdinalIgnoreCase);
                if (File.Exists(ownership))
                    foreach(string line in File.ReadAllLines(ownership))
                    {
                        var pair=line.Split('\t');
                        if(pair.Length==2) previous[pair[1]]=pair[0];
                    }
                var current=new List<string>();
                int conflicts=0;
                bar.Maximum = list.Count + 3;
                foreach (var it in list)
                {
                    string n = it[0], rel = it[1].Replace('/', Path.DirectorySeparatorChar);
                    status.Text = "Kopiuję: " + rel; status.Refresh();
                    string before; previous.TryGetValue(rel,out before);
                    using (var src = asm.GetManifestResourceStream(n))
                    {
                        string h=Program.PutFile(dir,rel,src,before);
                        if(h==null) conflicts++;
                        else current.Add(h+"\t"+rel);
                    }
                    bar.Value++;
                }
                using (var data=new MemoryStream(System.Text.Encoding.UTF8.GetBytes(string.Join("\r\n",current.ToArray()))))
                    Program.PutFile(dir,".owieczka-pakiet.sha256",data,null);
                if (conflicts>0 && !quiet)
                    MessageBox.Show("Zachowano własne pliki audio ("+conflicts+"). Wersje z pakietu mają dopisek .nowa-…");
                // 4. uninstaller = this exe
                string uninst = Path.Combine(dir, "Odinstaluj.exe");
                if (!string.Equals(Application.ExecutablePath, uninst, StringComparison.OrdinalIgnoreCase)) File.Copy(Application.ExecutablePath, uninst, true);
                bar.Value++;

                string exe = Path.Combine(dir, "Owieczka.exe");
                if (cbStart.Checked) Program.Shortcut(Program.StartMenuLnk, exe, dir);
                if (cbDesk.Checked) Program.Shortcut(Program.DesktopLnk, exe, dir);
                using (var k = Registry.CurrentUser.CreateSubKey(Program.RunKey))
                {
                    object cur = k.GetValue("Owieczka");
                    bool ours = Program.Ours(cur as string, dir);                  // wpis innej kopii (np. przenosnej) zostaje
                    if (update) { }                                              // aktualizacja: autostart zostaje taki, jaki byl
                    else if (cbAuto.Checked) { if (ours) k.SetValue("Owieczka", "\"" + exe + "\""); }
                    else if (ours && cur != null) k.DeleteValue("Owieczka", false);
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
