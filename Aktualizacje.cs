// Aktualizacje z GitHuba: program raz dziennie pyta o najnowsze wydanie (socynpl/owieczka),
// a gdy jest nowsze, zwierzak o tym mowi. Na zyczenie uzytkownika pobiera instalator, sprawdza jego
// sume SHA-256 podana przez GitHuba i uruchamia go w trybie aktualizacji; sam program sie zamyka.
// Do GitHuba idzie wylacznie zapytanie o wydanie - zadnych danych o zwierzakach ani o uzytkowniku.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Security.Cryptography;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

namespace Owieczka
{
    static class Aktualizacje
    {
        const string Api = "https://api.github.com/repos/socynpl/owieczka/releases/latest";
        const string Strona = "https://github.com/socynpl/owieczka/releases/";
        const string Plik = "OwieczkaSetup.exe";

        public static bool Auto = true;                 // sprawdzaj automatycznie (ustawienie, domyslnie wlaczone)
        public static string PozniejWersja = "";        // "Pozniej": nie przypominaj o tej wersji do PozniejDo
        public static DateTime PozniejDo = DateTime.MinValue;

        class Wydanie { public string Nr, Url, Sha, Strona; public long Rozmiar; }

        static SheepApp app;
        static Control ui;
        static System.Windows.Forms.Timer timer;
        static DateTime ostatnio = DateTime.MinValue;
        static volatile bool trwa;
        static Wydanie znane;

        public static void Start(SheepApp a, bool wylaczone)
        {
            app = a;
            ui = new Control(); ui.CreateControl();
            if (wylaczone) return;                     // testy i uruchomienia ukryte nie lacza sie z siecia
            timer = new System.Windows.Forms.Timer { Interval = 120000 };     // pierwsze sprawdzenie 2 min po starcie
            timer.Tick += (s, e) =>
            {
                timer.Interval = 3600000;              // potem co godzine sprawdza, czy minela doba
                if (Auto && (DateTime.Now - ostatnio).TotalHours >= 24) Sprawdz(false);
            };
            timer.Start();
        }

        // test: udaje stara wersje, sprawdza GitHuba, pobiera i weryfikuje instalator, ale go nie uruchamia
        public static bool TylkoTest;
        public static void Test()
        {
            TylkoTest = true;
            new Thread(() =>
            {
                try
                {
                    var w = Pobierz();
                    Social.Log("aktualizacje-test: najnowsza " + w.Nr + ", nowsza niz 0.1: " + Nowsza(w.Nr, "0.1") + ", niz " + Wersja.Nr + ": " + Nowsza(w.Nr, Wersja.Nr) + ", plik: " + (w.Url != null) + ", suma: " + (w.Sha != null) + ", rozmiar " + w.Rozmiar);
                    ui.BeginInvoke((Action)(() => new Pobieranie(w).Show()));
                }
                catch (Exception ex) { Social.Log("aktualizacje-test: blad " + ex.Message); }
            }) { IsBackground = true }.Start();
        }

        public static string Opis { get { return znane != null ? "Zaktualizuj do wersji " + znane.Nr + "…" : "Sprawdź teraz"; } }

        // reczne "Sprawdz teraz" z menu (albo aktualizacja, gdy nowa wersja jest juz znana)
        public static void Menu()
        {
            if (znane != null) { Zapytaj(znane, true); return; }
            Sprawdz(true);
        }

        static void Sprawdz(bool reczne)
        {
            if (trwa || ui == null) return;
            trwa = true; ostatnio = DateTime.Now;
            new Thread(() =>
            {
                Wydanie w = null; string blad = null;
                try { w = Pobierz(); } catch (Exception ex) { blad = ex.Message; }
                try
                {
                    ui.BeginInvoke((Action)(() =>
                    {
                        trwa = false;
                        if (w == null)
                        {
                            Social.Log("aktualizacje: nie udalo sie sprawdzic (" + blad + ")");
                            if (reczne) MessageBox.Show("Nie udało się sprawdzić aktualizacji. Sprawdź połączenie z internetem.\r\n\r\n" + blad, "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        if (!Nowsza(w.Nr, Wersja.Nr))
                        {
                            znane = null;
                            Social.Log("aktualizacje: masz najnowsza wersje (" + Wersja.Nr + ")");
                            if (reczne) MessageBox.Show("Masz najnowszą wersję Owieczki (" + Wersja.Nr + ").", "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            return;
                        }
                        znane = w;
                        Social.Log("aktualizacje: jest nowa wersja " + w.Nr);
                        if (!reczne && PozniejWersja == w.Nr && DateTime.Now < PozniejDo) return;
                        Zapytaj(w, reczne);
                    }));
                }
                catch (Exception) { trwa = false; }
            }) { IsBackground = true, Name = "aktualizacje" }.Start();
        }

        static HttpWebRequest Zadanie(string url)
        {
            ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;     // TLS 1.2
            var r = (HttpWebRequest)WebRequest.Create(url);
            r.UserAgent = "Owieczka-aktualizacje";
            r.Timeout = 20000; r.ReadWriteTimeout = 30000;
            r.AllowAutoRedirect = true;
            return r;
        }

        static Wydanie Pobierz()
        {
            var r = Zadanie(Api);
            r.Accept = "application/vnd.github+json";
            string json;
            using (var resp = r.GetResponse())
            using (var sr = new StreamReader(resp.GetResponseStream()))
            {
                var buf = new char[512 * 1024]; int n = sr.ReadBlock(buf, 0, buf.Length);    // odpowiedz z GitHuba ma kilka KB
                json = new string(buf, 0, n);
            }
            var d = new JavaScriptSerializer().DeserializeObject(json) as Dictionary<string, object>;
            if (d == null) throw new InvalidDataException("nieczytelna odpowiedz");
            string tag = d.ContainsKey("tag_name") ? d["tag_name"] as string : null;
            if (tag == null) throw new InvalidDataException("brak numeru wersji");
            var w = new Wydanie { Nr = tag.TrimStart('v', 'V'), Strona = Strona };
            string html = d.ContainsKey("html_url") ? d["html_url"] as string : null;
            if (html != null && html.StartsWith(Strona, StringComparison.Ordinal)) w.Strona = html;
            var assets = d.ContainsKey("assets") ? d["assets"] as IEnumerable : null;
            if (assets != null)
                foreach (var o in assets)
                {
                    var a = o as Dictionary<string, object>;
                    if (a == null || (a["name"] as string) != Plik) continue;
                    w.Url = a["browser_download_url"] as string;
                    w.Rozmiar = Convert.ToInt64(a["size"]);
                    string dg = a.ContainsKey("digest") ? a["digest"] as string : null;
                    if (dg != null && dg.StartsWith("sha256:")) w.Sha = dg.Substring(7).ToLowerInvariant();
                }
            if (w.Url != null && !w.Url.StartsWith("https://github.com/socynpl/owieczka/releases/download/", StringComparison.Ordinal)) w.Url = null;
            return w;
        }

        static bool Nowsza(string a, string b)
        {
            Version va, vb;
            if (!Version.TryParse(Norm(a), out va) || !Version.TryParse(Norm(b), out vb)) return false;
            return va > vb;
        }
        static string Norm(string s) { s = new string((s ?? "").TakeWhile(c => char.IsDigit(c) || c == '.').ToArray()); return s.Contains('.') ? s : s + ".0"; }

        // Czy ten program jest zainstalowana kopia (tylko ja instalator moze zaktualizowac w miejscu)?
        static bool Zainstalowany()
        {
            try
            {
                using (var k = Registry.CurrentUser.OpenSubKey(@"Software\Microsoft\Windows\CurrentVersion\Uninstall\Owieczka"))
                {
                    string dir = k == null ? null : k.GetValue("InstallLocation") as string;
                    return dir != null && string.Equals(Path.GetFullPath(dir).TrimEnd('\\'), Path.GetFullPath(Application.StartupPath).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)
                        && File.Exists(Path.Combine(Application.StartupPath, "Odinstaluj.exe"));
                }
            }
            catch (Exception) { return false; }
        }

        static void Zapytaj(Wydanie w, bool reczne)
        {
            string tekst = "Jest nowa Owieczka " + w.Nr + "! Zaktualizować?";
            var pet = World.Pets().FirstOrDefault(p => p.Alive && !p.Sleeping && !p.Dragged && !(p is XmlPet && ((XmlPet)p).Veil) && !SpeechBubble.Has(p));
            Action<string> odp = ans =>
            {
                if (ans == "Aktualizuj") Aktualizuj(w);
                else if (ans == "Później") { PozniejWersja = w.Nr; PozniejDo = DateTime.Now.AddDays(1); Zapisz(); }
            };
            if (pet != null && !reczne) { SpeechBubble.Show(pet, tekst, false, new[] { "Aktualizuj", "Później" }, odp); return; }
            var r = MessageBox.Show("Jest nowa wersja Owieczki: " + w.Nr + " (masz " + Wersja.Nr + ").\r\n\r\nPobrać i zainstalować ją teraz? Zwierzaki i ustawienia zostaną zachowane.",
                "Owieczka – aktualizacja", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            odp(r == DialogResult.Yes ? "Aktualizuj" : "Później");
        }

        static void Zapisz() { try { app.SaveSettings(); } catch (Exception) { } }

        static void Aktualizuj(Wydanie w)
        {
            if (!Zainstalowany() || w.Url == null)
            {
                // kopia spoza instalatora (np. rozpakowana recznie): pokazujemy strone wydania
                if (MessageBox.Show("Ta kopia Owieczki nie była zainstalowana instalatorem, więc nie zaktualizuje się sama.\r\n\r\nOtworzyć stronę z nową wersją?",
                    "Owieczka – aktualizacja", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                    try { Process.Start(w.Strona); } catch (Exception) { }
                return;
            }
            if (Application.OpenForms.OfType<Pobieranie>().Any(f => !f.IsDisposed)) { var f0 = Application.OpenForms.OfType<Pobieranie>().First(); f0.Activate(); return; }     // jedno pobieranie naraz
            new Pobieranie(w).Show();
        }

        // okienko pobierania z paskiem postepu; po pobraniu i sprawdzeniu sumy uruchamia instalator
        class Pobieranie : Form
        {
            readonly Wydanie w; readonly ProgressBar bar; readonly Label info; volatile bool anuluj;
            public Pobieranie(Wydanie w)
            {
                this.w = w;
                Text = "Owieczka – aktualizacja"; FormBorderStyle = FormBorderStyle.FixedDialog; MaximizeBox = MinimizeBox = false;
                StartPosition = FormStartPosition.CenterScreen; ClientSize = new Size(380, 110); TopMost = true;
                info = new Label { Text = "Pobieram Owieczkę " + w.Nr + "…", Left = 14, Top = 12, Width = 352 };
                bar = new ProgressBar { Left = 14, Top = 38, Width = 352, Height = 20, Maximum = 1000 };
                var stop = new Button { Text = "Anuluj", Left = 286, Top = 70, Width = 80 };
                stop.Click += (s, e) => { anuluj = true; Close(); };
                Controls.Add(info); Controls.Add(bar); Controls.Add(stop);
                Shown += (s, e) => new Thread(Watek) { IsBackground = true, Name = "aktualizacje-pobieranie" }.Start();
                FormClosed += (s, e) => anuluj = true;
            }

            void Na(Action a) { try { if (!IsDisposed) BeginInvoke(a); } catch (Exception) { } }

            void Watek()
            {
                string dir = Path.Combine(Path.GetTempPath(), "Owieczka-aktualizacja-" + Guid.NewGuid().ToString("N"));
                string plik = Path.Combine(dir, Plik);
                try
                {
                    Directory.CreateDirectory(dir);
                    using (var resp = Zadanie(w.Url).GetResponse())
                    using (var src = resp.GetResponseStream())
                    using (var dst = File.Create(plik))
                    using (var sha = SHA256.Create())
                    {
                        var buf = new byte[81920]; long got = 0; int n;
                        while ((n = src.Read(buf, 0, buf.Length)) > 0)
                        {
                            if (anuluj) throw new OperationCanceledException();
                            dst.Write(buf, 0, n); sha.TransformBlock(buf, 0, n, null, 0); got += n;
                            if (got > w.Rozmiar + 1024) throw new InvalidDataException("plik jest większy, niż podaje GitHub");
                            long g = got; Na(() => { bar.Value = (int)Math.Min(1000, g * 1000 / Math.Max(1, w.Rozmiar)); });
                        }
                        sha.TransformFinalBlock(buf, 0, 0);
                        if (got != w.Rozmiar) throw new InvalidDataException("pobrano niepełny plik");
                        string hex = BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
                        if (w.Sha == null) throw new InvalidDataException("GitHub nie podał sumy kontrolnej pliku");
                        if (hex != w.Sha) throw new InvalidDataException("suma kontrolna się nie zgadza");
                    }
                    if (TylkoTest) { Social.Log("aktualizacje-test: pobrano i suma SHA-256 zgodna (" + new FileInfo(plik).Length + " B)"); try { Directory.Delete(dir, true); } catch (Exception) { } Na(Close); return; }
                    Na(() =>
                    {
                        info.Text = "Pobrano i sprawdzono. Uruchamiam instalator…";
                        Social.Log("aktualizacje: pobrano " + w.Nr + ", suma SHA-256 zgodna; uruchamiam instalator");
                        try
                        {
                            Process.Start(new ProcessStartInfo(plik, "/aktualizacja \"" + Application.StartupPath.TrimEnd('\\') + "\"") { UseShellExecute = true, WorkingDirectory = dir });
                        }
                        catch (Exception ex)
                        {
                            MessageBox.Show("Nie udało się uruchomić instalatora: " + ex.Message, "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            Close(); return;
                        }
                        Close();
                        app.Quit();                     // zapisuje zwierzaki i zamyka program; instalator czeka na zamkniecie
                    });
                }
                catch (Exception ex)
                {
                    try { Directory.Delete(dir, true); } catch (Exception) { }
                    if (ex is OperationCanceledException) return;
                    Social.Log("aktualizacje: pobieranie nieudane (" + ex.Message + ")");
                    Na(() => { MessageBox.Show("Nie udało się pobrać aktualizacji: " + ex.Message, "Owieczka", MessageBoxButtons.OK, MessageBoxIcon.Warning); Close(); });
                }
            }
        }
    }
}
