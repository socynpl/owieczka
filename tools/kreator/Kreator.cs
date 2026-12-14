// Kreator animacji Owieczki: okno edytora i tryb wiersza polecen.
// Uzycie:
//   Kreator.exe [projekt.json]                      okno
//   Kreator.exe --eksport projekt.json [--wyjscie KATALOG]   eksport bez okna
//   Kreator.exe --eksport projekt.json --dopisz-do-kopii KOPIA.xml   dodatkowo dopisuje do kopii pliku postaci
//   Kreator.exe --przenies ruch.json --na rudka-przod[,...|wszystkie] [--zapisz PLIK|KATALOG] [--eksport] [--wyjscie KAT] [--czas K] [--amplituda K]
//                                                   przeniesienie ruchu z modelowego zwierzatka na postacie (Przenies.cs)
//   Kreator.exe --zrzut plik.png [projekt.json]     zrzut okna bez pokazywania go (DrawToBitmap)
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Kreator
{
    static class Program
    {
        public static string Korzen;   // C:\Owieczka

        public static string Rigi { get { return Path.Combine(Korzen, @"czesci\kreator\rigi"); } }
        public static string Projekty { get { return Path.Combine(Korzen, @"czesci\animacje-projekty"); } }

        static string ZnajdzKorzen()
        {
            foreach (var start in new[] { AppDomain.CurrentDomain.BaseDirectory, Environment.CurrentDirectory })
            {
                var d = new DirectoryInfo(start);
                while (d != null) { if (Directory.Exists(Path.Combine(d.FullName, @"czesci\kreator\rigi"))) return d.FullName; d = d.Parent; }
            }
            return @"C:\Owieczka";
        }

        public static Szkielet Szkielet(string id) { return Kreator.Szkielet.Wczytaj(Path.Combine(Rigi, id + ".json")); }

        public static List<string> ListaSzkieletow()
        {
            return Directory.Exists(Rigi) ? Directory.GetFiles(Rigi, "*.json").Select(f => Path.GetFileNameWithoutExtension(f)).OrderBy(x => x).ToList() : new List<string>();
        }

        [STAThread]
        static int Main(string[] a)
        {
            Korzen = ZnajdzKorzen();
            int i = Array.IndexOf(a, "--korzen"); if (i >= 0 && i + 1 < a.Length) Korzen = a[i + 1];
            try
            {
                if (Array.IndexOf(a, "--przenies") >= 0) return Przenoszenie.Cli(a, Szkielet, Korzen);
                i = Array.IndexOf(a, "--eksport");
                if (i >= 0)
                {
                    var p = Projekt.Wczytaj(a[i + 1], Szkielet);
                    int w = Array.IndexOf(a, "--wyjscie");
                    string kat = w >= 0 ? a[w + 1] : Path.Combine(Projekty, "eksport", p.Sz.Postac + "-" + p.Nazwa);
                    Console.WriteLine(Eksport.Wszystko(p, kat));
                    int k = Array.IndexOf(a, "--dopisz-do-kopii");   // sciezka KOPII pliku postaci; pets\*.xml tylko czytany
                    if (k >= 0)
                    {
                        string kopia = Path.GetFullPath(a[k + 1]);
                        if (kopia.StartsWith(Path.Combine(Korzen, "pets"), StringComparison.OrdinalIgnoreCase)) throw new Exception("Nie dopisuje do pets\\*.xml — podaj kopie.");
                        Console.WriteLine(Eksport.DoKopii(p, Path.Combine(Korzen, "pets", p.Sz.Postac + ".xml"), kopia));
                    }
                    return 0;
                }
                Application.EnableVisualStyles(); Application.SetCompatibleTextRenderingDefault(false);
                i = Array.IndexOf(a, "--zrzut");
                if (i >= 0)
                {
                    string proj = a.FirstOrDefault(x => x.EndsWith(".json", StringComparison.OrdinalIgnoreCase));
                    var f = new Okno(proj);
                    // okno niewidoczne: przezroczyste, poza ekranem, bez paska zadan
                    f.StartPosition = FormStartPosition.Manual; f.Location = new Point(-30000, -30000); f.Opacity = 0; f.ShowInTaskbar = false;
                    string cel = a[i + 1];
                    f.Shown += (s, e) =>
                    {
                        Application.DoEvents(); f.Odswiez(); Application.DoEvents();
                        using (var b = new Bitmap(f.Width, f.Height)) { f.DrawToBitmap(b, new Rectangle(0, 0, f.Width, f.Height)); b.Save(cel, ImageFormat.Png); }
                        f.Close();
                    };
                    Application.Run(f);
                    return 0;
                }
                Application.Run(new Okno(a.FirstOrDefault(x => x.EndsWith(".json", StringComparison.OrdinalIgnoreCase))));
                return 0;
            }
            catch (Exception e) { Console.Error.WriteLine(e); if (Array.IndexOf(a, "--eksport") < 0 && Array.IndexOf(a, "--zrzut") < 0 && Array.IndexOf(a, "--przenies") < 0) MessageBox.Show(e.ToString(), "Kreator animacji"); return 1; }
        }
    }

    class Plotno : Panel { public Plotno() { DoubleBuffered = true; ResizeRedraw = true; } }

    class Okno : Form
    {
        Projekt P; int Biezaca; string Wybrana;
        bool Laduje;   // blokuje zdarzenia kontrolek przy wypelnianiu

        ComboBox cbSzkielet, cbWariant, cbPrzejscie;
        TextBox tbNazwa, tbNext;
        NumericUpDown nInterwal, nPowtorz, nDx, nDy, nKat, nSx, nSy, nZ, nOpozn, nPx, nPy, nZoom, nIleMiedzy;
        CheckBox chPetla, chCebulka, chPrawo, chOdbicie, chWidoczna, chKlucz;
        CheckedListBox lbCzesci;
        Plotno plotno, os, maly;
        Label lInfo, lKlatka;
        Timer zegar; bool Gra; int GraKlatka, GraT0, GraT;
        ComboBox cbRef; CheckBox chRef; NumericUpDown nRefAlfa, nRefPrz, nTrzymaj;
        List<string> Historia = new List<string>(); int HistPoz = -1; bool Cofa;     // cofnij / ponow: migawki projektu
        Dictionary<string, Stan> Schowek;                                            // skopiowana poza
        Point mysz0; Stan stan0; bool ciagnie, obraca;

        public Okno(string plik)
        {
            Text = "Kreator animacji — Owieczka"; Width = 1360; Height = 900; Font = new Font("Segoe UI", 9f);
            KeyPreview = true;
            Buduj();
            if (plik != null && File.Exists(plik)) Otworz(plik);
            else
            {
                var l = Program.ListaSzkieletow(); string id = l.Contains("rudka-przod") ? "rudka-przod" : (l.Count > 0 ? l[0] : null);
                if (id == null) throw new Exception("Brak szkieletow w " + Program.Rigi + ". Uruchom czesci/_skrypty/kreator_rigi.py.");
                P = Projekt.Nowy(Program.Szkielet(id), "nowa");
            }
            Wypelnij();
        }

        // ---------- budowa okna ----------
        Label L(string t) { return new Label { Text = t, AutoSize = true, Margin = new Padding(6, 7, 2, 0) }; }
        Button B(string t, EventHandler h, string tip = null) { var b = new Button { Text = t, AutoSize = true, Margin = new Padding(2) }; b.Click += h; return b; }
        NumericUpDown N(decimal min, decimal max, int dec, decimal inc, int w = 64)
        {
            var n = new NumericUpDown { Minimum = min, Maximum = max, DecimalPlaces = dec, Increment = inc, Width = w, Margin = new Padding(2, 3, 2, 2) };
            n.ValueChanged += (s, e) => { if (!Laduje) ZmianaWlasciwosci(); }; return n;
        }

        void Buduj()
        {
            var gora = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, Padding = new Padding(4), WrapContents = true };
            cbSzkielet = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140 };
            foreach (var s in Program.ListaSzkieletow()) cbSzkielet.Items.Add(s);
            cbSzkielet.SelectedIndexChanged += (s, e) => { if (!Laduje && P != null && (string)cbSzkielet.SelectedItem != P.SzkieletId) ZmienSzkielet((string)cbSzkielet.SelectedItem); };
            tbNazwa = new TextBox { Width = 110 }; tbNazwa.TextChanged += (s, e) => { if (!Laduje) P.Nazwa = tbNazwa.Text.Trim(); };
            tbNext = new TextBox { Width = 60 }; tbNext.TextChanged += (s, e) => { if (!Laduje) P.Next = tbNext.Text.Trim(); };
            nInterwal = new NumericUpDown { Minimum = 20, Maximum = 2000, Increment = 10, Width = 60 }; nInterwal.ValueChanged += (s, e) => { if (!Laduje) { P.Interwal = (int)nInterwal.Value; zegar.Interval = P.Interwal; } };
            nPowtorz = new NumericUpDown { Minimum = 0, Maximum = 99, Width = 44 }; nPowtorz.ValueChanged += (s, e) => { if (!Laduje) P.Powtorz = (int)nPowtorz.Value; };
            chPetla = new CheckBox { Text = "Pętla (ostatnia → pierwsza)", AutoSize = true, Margin = new Padding(8, 6, 2, 0) }; chPetla.CheckedChanged += (s, e) => { if (!Laduje) { P.Petla = chPetla.Checked; Odswiez(); } };
            chCebulka = new CheckBox { Text = "Onion skin", AutoSize = true, Checked = true, Margin = new Padding(8, 6, 2, 0) }; chCebulka.CheckedChanged += (s, e) => plotno.Invalidate();
            chPrawo = new CheckBox { Text = "Podgląd w prawo", AutoSize = true, Margin = new Padding(8, 6, 2, 0) }; chPrawo.CheckedChanged += (s, e) => { plotno.Invalidate(); maly.Invalidate(); };
            nZoom = new NumericUpDown { Minimum = 0.5m, Maximum = 4, DecimalPlaces = 1, Increment = 0.1m, Value = 1, Width = 50 }; nZoom.ValueChanged += (s, e) => plotno.Invalidate();
            cbRef = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 120 };
            cbRef.SelectedIndexChanged += (s, e) => { if (Laduje) return; P.Referencja = cbRef.SelectedIndex <= 0 ? null : (string)cbRef.SelectedItem; chRef.Checked = P.Referencja != null; Odswiez(); };
            chRef = new CheckBox { Text = "nakładka", AutoSize = true, Margin = new Padding(4, 6, 2, 0) }; chRef.CheckedChanged += (s, e) => { plotno.Invalidate(); maly.Invalidate(); };
            nRefAlfa = new NumericUpDown { Minimum = 5, Maximum = 100, Increment = 5, Value = 40, Width = 46 }; nRefAlfa.ValueChanged += (s, e) => plotno.Invalidate();
            nRefPrz = new NumericUpDown { Minimum = -5000, Maximum = 5000, Increment = 20, Width = 60 }; nRefPrz.ValueChanged += (s, e) => { if (!Laduje) { P.RefPrzesuniecie = (int)nRefPrz.Value; Odswiez(); } };
            gora.Controls.AddRange(new Control[] {
                B("Nowy", (s, e) => NowyProjekt()), B("Otwórz…", (s, e) => OtworzDialog()), B("Zapisz", (s, e) => Zapisz(false)), B("Zapisz jako…", (s, e) => Zapisz(true)),
                B("Eksport", (s, e) => Eksportuj()), B("Dopisz do kopii postaci…", (s, e) => DopiszKopie()), B("Przenieś na postać…", (s, e) => PrzeniesNaPostac()),
                L("Postać/widok:"), cbSzkielet, L("Nazwa:"), tbNazwa, L("Interwał ms:"), nInterwal, L("Powtórz:"), nPowtorz, L("Next:"), tbNext,
                chPetla, chCebulka, chPrawo, L("Powiększenie (1 = dopasuj):"), nZoom,
                L("Wzór z pets:"), cbRef, chRef, L("krycie %:"), nRefAlfa, L("przesunięcie ms:"), nRefPrz });

            // lewa: czesci
            var lewa = new Panel { Dock = DockStyle.Left, Width = 230, Padding = new Padding(4) };
            lbCzesci = new CheckedListBox { Dock = DockStyle.Fill, CheckOnClick = false, IntegralHeight = false };
            lbCzesci.SelectedIndexChanged += (s, e) => { if (!Laduje && lbCzesci.SelectedItem != null) { Wybrana = (string)lbCzesci.SelectedItem; WypelnijWlasciwosci(); plotno.Invalidate(); } };
            lbCzesci.ItemCheck += (s, e) => { if (Laduje) return; var n = (string)lbCzesci.Items[e.Index]; var st = KluczDoEdycji(); st[n].Widoczna = e.NewValue == CheckState.Checked; BeginInvoke((Action)Odswiez); };
            var lpk = new FlowLayoutPanel { Dock = DockStyle.Bottom, AutoSize = true };
            lpk.Controls.AddRange(new Control[] { B("▲ wyżej", (s, e) => Przesun(1)), B("▼ niżej", (s, e) => Przesun(-1)) });
            var lt = new Label { Dock = DockStyle.Top, Text = "Warstwy (od wierzchu). ✔ = widoczna w klatce", AutoSize = false, Height = 20 };
            lewa.Controls.Add(lbCzesci); lewa.Controls.Add(lpk); lewa.Controls.Add(lt);

            // prawa: wlasciwosci
            var prawa = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 250, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(4) };
            nDx = N(-400, 400, 1, 1); nDy = N(-400, 400, 1, 1); nKat = N(-720, 720, 1, 1); nSx = N(-3, 3, 2, 0.02m); nSy = N(-3, 3, 2, 0.02m);
            nZ = N(-20, 20, 0, 1); nOpozn = N(-4, 4, 2, 0.25m); nPx = N(-200, 600, 1, 1); nPy = N(-200, 600, 1, 1);
            chOdbicie = new CheckBox { Text = "Odbicie (lustro w poziomie)", AutoSize = true }; chOdbicie.CheckedChanged += (s, e) => { if (!Laduje) ZmianaWlasciwosci(); };
            chWidoczna = new CheckBox { Text = "Widoczna", AutoSize = true }; chWidoczna.CheckedChanged += (s, e) => { if (!Laduje) ZmianaWlasciwosci(); };
            cbWariant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200 }; cbWariant.SelectedIndexChanged += (s, e) => { if (!Laduje) ZmianaWlasciwosci(); };
            Func<string, Control, Control> R = (t, c) => { var f = new FlowLayoutPanel { AutoSize = true, WrapContents = false, Margin = new Padding(0) }; var l = new Label { Text = t, Width = 108, Margin = new Padding(0, 6, 0, 0) }; f.Controls.Add(l); f.Controls.Add(c); return f; };
            lKlatka = new Label { AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 4, 0, 6) };
            prawa.Controls.AddRange(new Control[] {
                lKlatka,
                new Label { Text = "Część w tej klatce", AutoSize = true, Font = new Font(Font, FontStyle.Bold) },
                R("Przesunięcie X:", nDx), R("Przesunięcie Y:", nDy), R("Obrót (°):", nKat), R("Skala X:", nSx), R("Skala Y:", nSy),
                chOdbicie, chWidoczna, R("Wariant:", new Panel { Width = 1, Height = 1 }), cbWariant, R("Warstwa +/−:", nZ),
                B("Wyzeruj część", (s, e) => Wyzeruj(false)), B("Wyzeruj całą klatkę", (s, e) => Wyzeruj(true)),
                new Label { Text = "Część w całej animacji", AutoSize = true, Font = new Font(Font, FontStyle.Bold), Margin = new Padding(0, 12, 0, 2) },
                R("Opóźnienie (klatki):", nOpozn),
                new Label { Text = "ogon/uszy podążają za ruchem z opóźnieniem", AutoSize = true, ForeColor = Color.DimGray },
                R("Punkt obrotu X:", nPx), R("Punkt obrotu Y:", nPy),
                new Label { Text = "Mysz: ciągnij = przesuń,\nShift+ciągnij lub prawy = obróć,\nCtrl+klik = ustaw punkt obrotu,\nklik = wybierz część.\nStrzałki ←/→ = klatki, spacja = odtwarzaj.", AutoSize = true, ForeColor = Color.DimGray, Margin = new Padding(0, 12, 0, 0) },
            });

            // dol: os klatek
            var dol = new Panel { Dock = DockStyle.Bottom, Height = 236 };
            var dpk = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true, WrapContents = true };
            chKlucz = new CheckBox { Text = "Klatka kluczowa", AutoSize = true, Margin = new Padding(8, 6, 2, 0) };
            chKlucz.CheckedChanged += (s, e) => { if (!Laduje) UstawKlucz(chKlucz.Checked); };
            cbPrzejscie = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110 };
            cbPrzejscie.Items.AddRange(new object[] { "liniowo", "łagodnie", "rozpędzanie", "hamowanie", "skok" });
            cbPrzejscie.SelectedIndexChanged += (s, e) => { if (!Laduje && P.Klatki[Biezaca].Kluczowa) { P.Klatki[Biezaca].Przejscie = (Wygladzanie)cbPrzejscie.SelectedIndex; Odswiez(); } };
            nIleMiedzy = new NumericUpDown { Minimum = 0, Maximum = 12, Value = 2, Width = 44 };
            nTrzymaj = new NumericUpDown { Minimum = 1, Maximum = 20, Value = 1, Width = 44 };
            nTrzymaj.ValueChanged += (s, e) => { if (!Laduje) { P.Klatki[Biezaca].Trzymaj = (int)nTrzymaj.Value; Odswiez(); } };
            dpk.Controls.AddRange(new Control[] {
                B("▶ Odtwórz", (s, e) => Odtwarzaj()), B("+ Klucz (kopia bieżącej)", (s, e) => DodajKlucz()), B("+ Pośrednia", (s, e) => DodajPosrednia()),
                B("Kopiuj klatkę", (s, e) => Kopiuj()), B("Usuń klatkę", (s, e) => Usun()), B("◀ Przesuń", (s, e) => PrzesunKlatke(-1)), B("Przesuń ▶", (s, e) => PrzesunKlatke(1)),
                chKlucz, L("Przejście do następnego klucza:"), cbPrzejscie, L("Pośrednich między kluczami:"), nIleMiedzy, B("Rozłóż", (s, e) => Rozloz()),
                L("Trzymaj klatkę (× interwał):"), nTrzymaj,
                B("↶ Cofnij", (s, e) => Cofnij(-1)), B("↷ Ponów", (s, e) => Cofnij(1)),
                B("Kopiuj pozę", (s, e) => KopiujPoze()), B("Wklej pozę", (s, e) => WklejPoze(false)), B("Wklej tylko część", (s, e) => WklejPoze(true)),
                B("Lustro L↔P", (s, e) => Lustro()), B("Zapisz pozę…", (s, e) => ZapiszPoze()), B("Wstaw pozę…", (s, e) => WstawPoze()),
            });
            os = new Plotno { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(40, 44, 52) };
            os.Paint += RysujOs; os.MouseDown += (s, e) => { int i = (e.X - os.AutoScrollPosition.X - 6) / 100; if (i >= 0 && i < P.Klatki.Count) { Biezaca = i; Odswiez(); } };
            lInfo = new Label { Dock = DockStyle.Bottom, Height = 20, ForeColor = Color.DimGray };
            dol.Controls.Add(os); dol.Controls.Add(dpk); dol.Controls.Add(lInfo);

            // srodek: plotno + maly podglad
            var srodek = new Panel { Dock = DockStyle.Fill };
            maly = new Plotno { Dock = DockStyle.Right, Width = 200, BackColor = Color.FromArgb(52, 58, 70) };
            maly.Paint += RysujMaly;
            plotno = new Plotno { Dock = DockStyle.Fill, BackColor = Color.FromArgb(70, 78, 92) };
            plotno.Paint += RysujPlotno; plotno.MouseDown += MyszDol; plotno.MouseMove += MyszRuch; plotno.MouseUp += (s, e) => { if (ciagnie || obraca) { ciagnie = obraca = false; Odswiez(); } };
            srodek.Controls.Add(plotno); srodek.Controls.Add(maly);

            Controls.Add(srodek); Controls.Add(prawa); Controls.Add(lewa); Controls.Add(dol); Controls.Add(gora);
            zegar = new Timer { Interval = 20 }; zegar.Tick += (s, e) => { GraT = Environment.TickCount - GraT0; GraKlatka = P.KlatkaW(GraT); maly.Invalidate(); };
            KeyDown += (s, e) =>
            {
                if (ActiveControl is TextBox || ActiveControl is NumericUpDown) return;
                if (e.Control && e.KeyCode == Keys.Z) { Cofnij(-1); e.Handled = true; return; }
                if (e.Control && e.KeyCode == Keys.Y) { Cofnij(1); e.Handled = true; return; }
                if (e.Control && e.KeyCode == Keys.C) { KopiujPoze(); e.Handled = true; return; }
                if (e.Control && e.KeyCode == Keys.V) { WklejPoze(e.Shift); e.Handled = true; return; }
                if (e.KeyCode == Keys.Left) { Biezaca = Math.Max(0, Biezaca - 1); Odswiez(); e.Handled = true; }
                if (e.KeyCode == Keys.Right) { Biezaca = Math.Min(P.Klatki.Count - 1, Biezaca + 1); Odswiez(); e.Handled = true; }
                if (e.KeyCode == Keys.Space) { Odtwarzaj(); e.Handled = true; }
            };
        }

        // ---------- stan i wypelnianie ----------
        void Wypelnij()
        {
            Laduje = true;
            cbSzkielet.SelectedItem = P.SzkieletId; tbNazwa.Text = P.Nazwa; tbNext.Text = P.Next;
            nInterwal.Value = Math.Max(20, Math.Min(2000, P.Interwal)); nPowtorz.Value = Math.Max(0, Math.Min(99, P.Powtorz)); chPetla.Checked = P.Petla;
            cbRef.Items.Clear(); cbRef.Items.Add("(brak)");
            var ap = Pets(); if (ap != null) foreach (var n in ap.Nazwy) cbRef.Items.Add(n);
            cbRef.SelectedItem = P.Referencja; if (cbRef.SelectedIndex < 0) cbRef.SelectedIndex = 0; chRef.Checked = P.Referencja != null && cbRef.SelectedIndex > 0;
            nRefPrz.Value = Math.Max(nRefPrz.Minimum, Math.Min(nRefPrz.Maximum, P.RefPrzesuniecie));
            Laduje = false;
            Historia.Clear(); HistPoz = -1;
            if (Wybrana == null || P.Sz.Daj(Wybrana) == null) Wybrana = P.Kolejnosc.LastOrDefault(n => n.StartsWith("glowa")) ?? P.Kolejnosc.Last();
            Biezaca = Math.Min(Biezaca, P.Klatki.Count - 1);
            Odswiez();
        }

        public void Odswiez()
        {
            Laduje = true;
            var st = P.Stany(Biezaca);
            lbCzesci.Items.Clear();
            foreach (var n in Enumerable.Reverse(P.Kolejnosc)) lbCzesci.Items.Add(n, st[n].Widoczna);
            lbCzesci.SelectedItem = Wybrana;
            var k = P.Klatki[Biezaca];
            chKlucz.Checked = k.Kluczowa; cbPrzejscie.Enabled = k.Kluczowa; cbPrzejscie.SelectedIndex = (int)k.Przejscie;
            nTrzymaj.Value = Math.Max(1, Math.Min(20, k.Trzymaj));
            lKlatka.Text = "Klatka " + (Biezaca + 1) + " / " + P.Klatki.Count + (k.Kluczowa ? "  (kluczowa)" : "  (pośrednia, liczona)");
            Laduje = false;
            WypelnijWlasciwosci();
            plotno.Invalidate(); os.Invalidate(); maly.Invalidate();
            os.AutoScrollMinSize = new Size(P.Klatki.Count * 100 + 12, 0);
            lInfo.Text = (P.Plik != null ? P.Plik : "(projekt niezapisany)") + "   •   szkielet: " + P.SzkieletId + "   •   " + P.Klucze().Count + " kluczy, " + P.Klatki.Count + " klatek, " + P.Czas() + " ms" + (P.Referencja != null && Pets() != null && Pets().Klatki.ContainsKey(P.Referencja) ? "   •   wzór " + P.Referencja + ": " + Pets().Klatki[P.Referencja].Count * Pets().Interwaly[P.Referencja] + " ms" : "");
            Migawka();
        }

        void WypelnijWlasciwosci()
        {
            if (Wybrana == null) return;
            Laduje = true;
            var c = P.Sz.Daj(Wybrana); var s = P.Stany(Biezaca)[Wybrana];
            nDx.Value = Ogr(nDx, s.Dx); nDy.Value = Ogr(nDy, s.Dy); nKat.Value = Ogr(nKat, s.Kat); nSx.Value = Ogr(nSx, s.Sx); nSy.Value = Ogr(nSy, s.Sy);
            chOdbicie.Checked = s.Odbicie; chWidoczna.Checked = s.Widoczna; nZ.Value = Ogr(nZ, s.Zplus);
            cbWariant.Items.Clear(); foreach (var w in c.Warianty) cbWariant.Items.Add(w.Nazwa);
            cbWariant.SelectedItem = s.Wariant; if (cbWariant.SelectedIndex < 0 && cbWariant.Items.Count > 0) cbWariant.SelectedIndex = 0;
            double op; P.Opoznienia.TryGetValue(Wybrana, out op); nOpozn.Value = Ogr(nOpozn, op);
            var pv = P.Pivot(c); nPx.Value = Ogr(nPx, pv.X); nPy.Value = Ogr(nPy, pv.Y);
            Laduje = false;
        }

        static decimal Ogr(NumericUpDown n, double v) { var d = (decimal)Math.Round(v, n.DecimalPlaces); return Math.Max(n.Minimum, Math.Min(n.Maximum, d)); }

        // Edycja zawsze dotyczy klatki kluczowej: na klatce posredniej zamienia ja w kluczowa (z wyliczonymi stanami)
        Dictionary<string, Stan> KluczDoEdycji()
        {
            var k = P.Klatki[Biezaca];
            if (!k.Kluczowa)
            {
                var st = P.Stany(Biezaca); k.Stany.Clear();
                foreach (var c in P.Sz.Czesci) k.Stany[c.Nazwa] = P.StanW(c.Nazwa, Biezaca).Kopia();
                k.Kluczowa = true;
            }
            P.UzupelnijStany(k);
            return k.Stany;
        }

        void ZmianaWlasciwosci()
        {
            if (Wybrana == null) return;
            var s = KluczDoEdycji()[Wybrana];
            s.Dx = (double)nDx.Value; s.Dy = (double)nDy.Value; s.Kat = (double)nKat.Value; s.Sx = (double)nSx.Value; s.Sy = (double)nSy.Value;
            s.Odbicie = chOdbicie.Checked; s.Widoczna = chWidoczna.Checked; s.Zplus = (int)nZ.Value;
            if (cbWariant.SelectedItem != null) s.Wariant = (string)cbWariant.SelectedItem;
            P.Opoznienia[Wybrana] = (double)nOpozn.Value;
            var c = P.Sz.Daj(Wybrana); var pv = new PointF((float)nPx.Value, (float)nPy.Value);
            if (Math.Abs(pv.X - c.PivotX) > 0.01 || Math.Abs(pv.Y - c.PivotY) > 0.01) P.Pivoty[Wybrana] = pv; else P.Pivoty.Remove(Wybrana);
            Odswiez();
        }

        void Wyzeruj(bool cala)
        {
            var st = KluczDoEdycji();
            foreach (var c in P.Sz.Czesci)
                if (cala || c.Nazwa == Wybrana) { var s = new Stan(); s.Widoczna = !c.Ukryta; s.Wariant = c.Warianty.Count > 0 ? c.Warianty[0].Nazwa : null; st[c.Nazwa] = s; }
            Odswiez();
        }

        void Przesun(int kier)
        {
            if (Wybrana == null) return;
            int i = P.Kolejnosc.IndexOf(Wybrana), j = i + kier;
            if (j < 0 || j >= P.Kolejnosc.Count) return;
            P.Kolejnosc[i] = P.Kolejnosc[j]; P.Kolejnosc[j] = Wybrana; Odswiez();
        }

        // ---------- os klatek ----------
        void DodajKlucz()
        {
            var k = new Klatka { Kluczowa = true, Przejscie = P.Klatki[Biezaca].Przejscie };
            foreach (var c in P.Sz.Czesci) k.Stany[c.Nazwa] = P.StanW(c.Nazwa, Biezaca).Kopia();
            P.Klatki.Insert(Biezaca + 1, k); Biezaca++; Odswiez();
        }
        void DodajPosrednia() { P.Klatki.Insert(Biezaca + 1, new Klatka { Kluczowa = false }); Biezaca++; Odswiez(); }
        void Kopiuj() { var k = P.Klatki[Biezaca].Kopia(); P.Klatki.Insert(Biezaca + 1, k); Biezaca++; Odswiez(); }
        void Usun()
        {
            if (P.Klatki.Count <= 1) return;
            P.Klatki.RemoveAt(Biezaca); if (P.Klucze().Count == 0) { P.Klatki[0].Kluczowa = true; P.UzupelnijStany(P.Klatki[0]); }
            Biezaca = Math.Min(Biezaca, P.Klatki.Count - 1); Odswiez();
        }
        void PrzesunKlatke(int d)
        {
            int j = Biezaca + d; if (j < 0 || j >= P.Klatki.Count) return;
            var k = P.Klatki[Biezaca]; P.Klatki[Biezaca] = P.Klatki[j]; P.Klatki[j] = k; Biezaca = j; Odswiez();
        }
        void UstawKlucz(bool tak)
        {
            if (tak) KluczDoEdycji();
            else
            {
                if (P.Klucze().Count <= 1) { Odswiez(); return; }
                P.Klatki[Biezaca].Kluczowa = false; P.Klatki[Biezaca].Stany.Clear();
            }
            Odswiez();
        }
        // Ustawia dokladnie N klatek posrednich miedzy kazda para kluczy (i po ostatnim przy petli)
        void Rozloz()
        {
            int n = (int)nIleMiedzy.Value; var nowe = new List<Klatka>();
            var klucze = P.Klatki.Where(k => k.Kluczowa).ToList();
            for (int i = 0; i < klucze.Count; i++)
            {
                nowe.Add(klucze[i]);
                if (i < klucze.Count - 1 || P.Petla) for (int j = 0; j < n; j++) nowe.Add(new Klatka { Kluczowa = false });
            }
            P.Klatki = nowe; Biezaca = 0; Odswiez();
        }

        void Odtwarzaj()
        {
            Gra = !Gra; GraKlatka = Biezaca; GraT0 = Environment.TickCount - P.Poczatek(Biezaca); GraT = P.Poczatek(Biezaca); zegar.Enabled = Gra; maly.Invalidate();
        }

        // ---------- rysowanie ----------
        float Skala { get { float fit = Math.Min((plotno.Width - 20f) / P.Sz.W, (plotno.Height - 20f) / P.Sz.H); return Math.Max(0.2f, fit) * (float)nZoom.Value; } }
        PointF Poczatek { get { return new PointF(Math.Max(10, (plotno.Width - P.Sz.W * Skala) / 2), 10); } }
        Matrix Widok()
        {
            var m = new Matrix();
            if (chPrawo.Checked) { m.Translate(P.Sz.W, 0, MatrixOrder.Append); m.Scale(-1, 1, MatrixOrder.Prepend); }
            m.Scale(Skala, Skala, MatrixOrder.Append); var o = Poczatek; m.Translate(o.X, o.Y, MatrixOrder.Append);
            return m;
        }

        void RysujPlotno(object sender, PaintEventArgs e)
        {
            var g = e.Graphics; Grafika.Jakosc(g);
            var o = Poczatek; float s = Skala;
            var kom = new RectangleF(o.X, o.Y, P.Sz.W * s, P.Sz.H * s);
            using (var br = new SolidBrush(Color.FromArgb(120, 150, 180))) g.FillRectangle(br, kom);
            using (var w = Widok())
            {
                if (chCebulka.Checked && P.Klatki.Count > 1)
                {
                    int pop = Biezaca - 1, nast = Biezaca + 1;
                    if (pop < 0 && P.Petla) pop = P.Klatki.Count - 1; if (nast >= P.Klatki.Count && P.Petla) nast = 0;
                    if (nast >= 0 && nast < P.Klatki.Count && nast != Biezaca) P.Rysuj(g, nast, w, 0.18f);
                    if (pop >= 0 && pop != Biezaca) P.Rysuj(g, pop, w, 0.35f);
                }
                P.Rysuj(g, Biezaca, w, 1f);
                // nakladka: klatka wzoru z pets w tej samej chwili, wpasowana w pole 88x101
                if (chRef.Checked) using (var rb = KlatkaWzoru(P.Poczatek(Biezaca)))
                    if (rb != null)
                    {
                        var rr = P.RamkaPola(); var st0 = g.Transform; g.Transform = w;
                        var ia = new ImageAttributes(); var cm = new ColorMatrix(); cm.Matrix33 = (float)nRefAlfa.Value / 100f; ia.SetColorMatrix(cm);
                        g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
                        g.DrawImage(rb, new[] { new PointF(rr.Left, rr.Top), new PointF(rr.Right, rr.Top), new PointF(rr.Left, rr.Bottom) }, new RectangleF(0, 0, rb.Width, rb.Height), GraphicsUnit.Pixel, ia);
                        Grafika.Jakosc(g); g.Transform = st0; ia.Dispose();
                    }
                // ramka pola 88x101 i linia podloza
                var r = P.RamkaPola(); var pts = new[] { new PointF(r.Left, r.Top), new PointF(r.Right, r.Bottom), new PointF(0, P.Sz.Podloze), new PointF(P.Sz.W, P.Sz.Podloze) };
                w.TransformPoints(pts);
                using (var pen = new Pen(Color.Yellow, 1) { DashStyle = DashStyle.Dash })
                    g.DrawRectangle(pen, Math.Min(pts[0].X, pts[1].X), pts[0].Y, Math.Abs(pts[1].X - pts[0].X), pts[1].Y - pts[0].Y);
                using (var pen = new Pen(Color.FromArgb(220, 60, 200, 90), 2)) g.DrawLine(pen, pts[2], pts[3]);
                g.DrawString("pole 88×101", Font, Brushes.Yellow, Math.Min(pts[0].X, pts[1].X) + 2, pts[0].Y + 2);
                g.DrawString("linia podłoża", Font, Brushes.LightGreen, kom.Left + 4, pts[2].Y + 3);
                // punkt obrotu wybranej czesci
                if (Wybrana != null)
                {
                    var st = P.Stany(Biezaca); var c = P.Sz.Daj(Wybrana); var pv = P.Pivot(c);
                    using (var m = P.Swiat(Wybrana, st, 0))
                    {
                        m.Multiply(w, MatrixOrder.Append); var q = new[] { pv }; m.TransformPoints(q);
                        using (var pen = new Pen(Color.Magenta, 2)) { g.DrawEllipse(pen, q[0].X - 5, q[0].Y - 5, 10, 10); g.DrawLine(pen, q[0].X - 9, q[0].Y, q[0].X + 9, q[0].Y); g.DrawLine(pen, q[0].X, q[0].Y - 9, q[0].X, q[0].Y + 9); }
                        g.DrawString(Wybrana, Font, Brushes.Magenta, q[0].X + 8, q[0].Y + 4);
                    }
                }
            }
        }

        void RysujMaly(object sender, PaintEventArgs e)
        {
            var g = e.Graphics; int i = Gra ? GraKlatka : Biezaca; if (i >= P.Klatki.Count) i = 0;
            int t = Gra ? GraT : P.Poczatek(i);
            g.DrawString(Gra ? "Odtwarzanie (" + P.Czas() + " ms)" : "Pole 88×101 (2× i 1:1)", Font, Brushes.White, 6, 6);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            using (var c = P.Pole(i, 88, 101))
            {
                if (chPrawo.Checked) c.RotateFlip(RotateFlipType.RotateNoneFlipX);
                using (var br = new SolidBrush(Color.FromArgb(120, 150, 180))) { g.FillRectangle(br, 12, 28, 176, 202); g.FillRectangle(br, 8, 250, 88, 101); }
                g.DrawImage(c, 12, 28, 176, 202); g.DrawImageUnscaled(c, 8, 250);
            }
            g.DrawString("klatka " + (i + 1), Font, Brushes.White, 6, 354);
            using (var rb = KlatkaWzoru(t))
                if (rb != null)
                {
                    if (chPrawo.Checked) rb.RotateFlip(RotateFlipType.RotateNoneFlipX);
                    using (var br = new SolidBrush(Color.FromArgb(120, 150, 180))) g.FillRectangle(br, 104, 250, 88, 101);
                    g.DrawImageUnscaled(rb, 104, 250); g.DrawString("wzór: " + P.Referencja, Font, Brushes.LightSkyBlue, 102, 354);
                }
        }

        void RysujOs(object sender, PaintEventArgs e)
        {
            var g = e.Graphics; g.TranslateTransform(os.AutoScrollPosition.X, 0);
            g.InterpolationMode = InterpolationMode.NearestNeighbor; g.PixelOffsetMode = PixelOffsetMode.Half;
            int x0 = (-os.AutoScrollPosition.X) / 100 - 1, x1 = x0 + os.Width / 100 + 3;
            for (int i = Math.Max(0, x0); i < Math.Min(P.Klatki.Count, x1); i++)
            {
                int x = 6 + i * 100; var k = P.Klatki[i];
                using (var br = new SolidBrush(i == Biezaca ? Color.FromArgb(90, 110, 150) : Color.FromArgb(60, 66, 78))) g.FillRectangle(br, x - 3, 3, 96, 130);
                using (var br = new SolidBrush(Color.FromArgb(120, 150, 180))) g.FillRectangle(br, x + 1, 8, 88, 101);
                using (var c = P.Pole(i, 88, 101)) g.DrawImageUnscaled(c, x + 1, 8);
                g.DrawString((i + 1) + (k.Kluczowa ? "  klucz" : "  pośr.") + (k.Trzymaj > 1 ? "  ×" + k.Trzymaj : ""), Font, k.Kluczowa ? Brushes.Gold : Brushes.Silver, x + 2, 112);
                if (k.Kluczowa) g.FillPolygon(Brushes.Gold, new[] { new Point(x + 80, 10), new Point(x + 86, 16), new Point(x + 80, 22), new Point(x + 74, 16) });
            }
        }

        // ---------- mysz ----------
        PointF DoKomorki(Point p)
        {
            using (var w = Widok()) { w.Invert(); var q = new[] { new PointF(p.X, p.Y) }; w.TransformPoints(q); return q[0]; }
        }

        string Trafiona(Point p)
        {
            var st = P.Stany(Biezaca);
            foreach (var n in Enumerable.Reverse(P.PorzadekRysowania(st)))
            {
                var s = st[n]; if (!s.Widoczna) continue;
                var w = P.Sz.Daj(n).Daj(s.Wariant); if (w == null) continue;
                using (var m = P.Swiat(n, st, 0))
                using (var v = Widok())
                {
                    m.Multiply(v, MatrixOrder.Append); m.Invert(); var q = new[] { new PointF(p.X, p.Y) }; m.TransformPoints(q);
                    int x = (int)(q[0].X - w.X), y = (int)(q[0].Y - w.Y);
                    if (x >= 0 && y >= 0 && x < w.Obraz.Width && y < w.Obraz.Height && w.Obraz.GetPixel(x, y).A > 60) return n;
                }
            }
            return null;
        }

        void MyszDol(object sender, MouseEventArgs e)
        {
            plotno.Focus();
            if ((ModifierKeys & Keys.Control) != 0 && Wybrana != null)
            {
                // punkt obrotu w pozie spoczynkowej: odwracamy tylko widok i transformacje rodzica
                var st = P.Stany(Biezaca); var c = P.Sz.Daj(Wybrana);
                using (var m = string.IsNullOrEmpty(c.Rodzic) ? new Matrix() : P.Swiat(c.Rodzic, st, 0))
                using (var v = Widok())
                {
                    var s = st[Wybrana]; m.Multiply(v, MatrixOrder.Append); m.Invert(); var q = new[] { new PointF(e.X, e.Y) }; m.TransformPoints(q);
                    P.Pivoty[Wybrana] = new PointF((float)Math.Round(q[0].X - s.Dx), (float)Math.Round(q[0].Y - s.Dy));
                }
                WypelnijWlasciwosci(); plotno.Invalidate(); return;
            }
            var t = Trafiona(e.Location);
            if (t != null && t != Wybrana && e.Button == MouseButtons.Left && (ModifierKeys & Keys.Shift) == 0) { Wybrana = t; Odswiez(); }
            if (Wybrana == null) return;
            mysz0 = e.Location; stan0 = KluczDoEdycji()[Wybrana].Kopia();
            obraca = e.Button == MouseButtons.Right || (ModifierKeys & Keys.Shift) != 0; ciagnie = !obraca;
        }

        void MyszRuch(object sender, MouseEventArgs e)
        {
            if (!ciagnie && !obraca) return;
            var s = KluczDoEdycji()[Wybrana];
            if (ciagnie)
            {
                // przesuniecie w ukladzie rodzica
                var c = P.Sz.Daj(Wybrana); var st = P.Stany(Biezaca);
                using (var m = string.IsNullOrEmpty(c.Rodzic) ? new Matrix() : P.Swiat(c.Rodzic, st, 0))
                using (var v = Widok())
                {
                    m.Multiply(v, MatrixOrder.Append); m.Invert();
                    var q = new[] { new PointF(mysz0.X, mysz0.Y), new PointF(e.X, e.Y) }; m.TransformPoints(q);
                    s.Dx = Math.Round(stan0.Dx + q[1].X - q[0].X); s.Dy = Math.Round(stan0.Dy + q[1].Y - q[0].Y);
                }
            }
            else
            {
                var st = P.Stany(Biezaca); var c = P.Sz.Daj(Wybrana);
                using (var m = P.Swiat(Wybrana, st, 0))
                using (var v = Widok())
                {
                    m.Multiply(v, MatrixOrder.Append); var q = new[] { P.Pivot(c) }; m.TransformPoints(q);
                    double a0 = Math.Atan2(mysz0.Y - q[0].Y, mysz0.X - q[0].X), a1 = Math.Atan2(e.Y - q[0].Y, e.X - q[0].X);
                    double d = (a1 - a0) * 180 / Math.PI; if (chPrawo.Checked) d = -d;
                    s.Kat = Math.Round(stan0.Kat + d);
                }
            }
            WypelnijWlasciwosci(); plotno.Invalidate(); maly.Invalidate();
        }

        // ---------- wzor z pets ----------
        AnimacjePets Pets()
        {
            try { string f = Path.Combine(Program.Korzen, "pets", P.Sz.Postac + ".xml"); return File.Exists(f) ? AnimacjePets.Wczytaj(f) : null; }
            catch { return null; }
        }
        Bitmap KlatkaWzoru(int t)
        {
            if (P.Referencja == null || !chRef.Checked) return null;
            var a = Pets(); if (a == null || !a.Klatki.ContainsKey(P.Referencja)) return null;
            return a.Klatka(a.NrW(P.Referencja, t + P.RefPrzesuniecie));
        }

        // ---------- cofnij / ponow ----------
        void Migawka()
        {
            if (Cofa || P == null) return;
            string t = P.Tekst();
            if (HistPoz >= 0 && Historia[HistPoz] == t) return;
            if (HistPoz < Historia.Count - 1) Historia.RemoveRange(HistPoz + 1, Historia.Count - HistPoz - 1);
            Historia.Add(t); if (Historia.Count > 200) Historia.RemoveAt(0); HistPoz = Historia.Count - 1;
        }
        void Cofnij(int kier)
        {
            int j = HistPoz + kier; if (j < 0 || j >= Historia.Count) return;
            var plik = P.Plik; var nowy = Projekt.ZTekstu(Historia[j], Program.Szkielet); nowy.Plik = plik;
            P = nowy; HistPoz = j; Cofa = true;
            try { Biezaca = Math.Min(Biezaca, P.Klatki.Count - 1); Odswiez(); } finally { Cofa = false; }
        }

        // ---------- pozy ----------
        void KopiujPoze()
        {
            Schowek = new Dictionary<string, Stan>();
            foreach (var p in P.Stany(Biezaca)) Schowek[p.Key] = p.Value.Kopia();
            lInfo.Text = "Skopiowano pozę klatki " + (Biezaca + 1) + " (Ctrl+V wkleja całą, Ctrl+Shift+V tylko wybraną część).";
        }
        void WklejPoze(bool tylkoCzesc)
        {
            if (Schowek == null) return;
            var st = KluczDoEdycji();
            foreach (var p in Schowek) if (st.ContainsKey(p.Key) && (!tylkoCzesc || p.Key == Wybrana)) st[p.Key] = p.Value.Kopia();
            Odswiez();
        }
        // zamiana stron: czesci -L/-P (i lewa/prawa) wymieniaja stany, katy i przesuniecia w poziomie z odwrotnym znakiem
        static string Para(string n)
        {
            foreach (var pr in new[] { new[] { "-L", "-P" }, new[] { "-lewa", "-prawa" }, new[] { "-dalsza", "-blizsza" }, new[] { "-dalsze", "-blizsze" } })
            {
                if (n.EndsWith(pr[0])) return n.Substring(0, n.Length - pr[0].Length) + pr[1];
                if (n.EndsWith(pr[1])) return n.Substring(0, n.Length - pr[1].Length) + pr[0];
            }
            return null;
        }
        void Lustro()
        {
            var st = KluczDoEdycji(); var stare = st.ToDictionary(p => p.Key, p => p.Value.Kopia());
            foreach (var n in stare.Keys)
            {
                var para = Para(n); bool profil = P.Sz.Widok == "profil";
                if (profil) continue;                                   // w profilu strony to dalsza/blizsza - bez lustra
                var zr = para != null && stare.ContainsKey(para) ? stare[para] : stare[n];
                var s = zr.Kopia(); s.Kat = -zr.Kat; s.Dx = -zr.Dx;
                if (para != null && stare.ContainsKey(para)) { s.Wariant = stare[n].Wariant; s.Widoczna = zr.Widoczna; }
                st[n] = s;
            }
            Odswiez();
        }
        string KatalogPoz { get { return Path.Combine(Program.Korzen, @"czesci\kreator\pozy", P.SzkieletId); } }
        void ZapiszPoze()
        {
            Directory.CreateDirectory(KatalogPoz);
            using (var d = new SaveFileDialog { InitialDirectory = KatalogPoz, FileName = "poza.json", Filter = "Poza (*.json)|*.json" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var sd = new Dictionary<string, object>(); foreach (var p in P.Stany(Biezaca)) sd[p.Key] = p.Value.DoJson();
                var o = new Dictionary<string, object>(); o["szkielet"] = P.SzkieletId; o["stany"] = sd;
                File.WriteAllText(d.FileName, J.Ladnie(J.Ser().Serialize(o)), new System.Text.UTF8Encoding(false));
            }
        }
        void WstawPoze()
        {
            Directory.CreateDirectory(KatalogPoz);
            using (var d = new OpenFileDialog { InitialDirectory = KatalogPoz, Filter = "Poza (*.json)|*.json" })
            {
                if (d.ShowDialog(this) != DialogResult.OK) return;
                var o = J.Obj(J.Ser().DeserializeObject(File.ReadAllText(d.FileName))); var sd = J.Obj(J.Get(o, "stany")); if (sd == null) return;
                var st = KluczDoEdycji();
                foreach (var q in sd) if (st.ContainsKey(q.Key)) st[q.Key] = Stan.ZJson(J.Obj(q.Value));
                Odswiez();
            }
        }

        // ---------- pliki ----------
        void NowyProjekt()
        {
            var id = (string)cbSzkielet.SelectedItem ?? P.SzkieletId;
            P = Projekt.Nowy(Program.Szkielet(id), "nowa"); Biezaca = 0; Wybrana = null; Wypelnij();
        }

        void ZmienSzkielet(string id)
        {
            if (MessageBox.Show("Zmienić postać/widok na " + id + "? Klatki zostaną, ale części o innych nazwach wrócą do pozy zerowej.", "Kreator", MessageBoxButtons.OKCancel) != DialogResult.OK) { Laduje = true; cbSzkielet.SelectedItem = P.SzkieletId; Laduje = false; return; }
            P.Sz = Program.Szkielet(id); P.SzkieletId = id; P.Pivoty.Clear(); P.UzupelnijKolejnosc();
            foreach (var k in P.Klatki) { if (k.Kluczowa) { foreach (var n in k.Stany.Keys.ToList()) if (P.Sz.Daj(n) == null) k.Stany.Remove(n); P.UzupelnijStany(k); } }
            Wybrana = null; Wypelnij();
        }

        void Otworz(string plik) { P = Projekt.Wczytaj(plik, Program.Szkielet); Biezaca = 0; Wybrana = null; }

        void OtworzDialog()
        {
            using (var d = new OpenFileDialog { InitialDirectory = Program.Projekty, Filter = "Projekt animacji (*.json)|*.json" })
                if (d.ShowDialog(this) == DialogResult.OK) { Otworz(d.FileName); Wypelnij(); }
        }

        void Zapisz(bool jako)
        {
            string plik = P.Plik;
            if (jako || plik == null)
            {
                Directory.CreateDirectory(Program.Projekty);
                using (var d = new SaveFileDialog { InitialDirectory = Program.Projekty, FileName = P.Sz.Postac + "-" + P.Nazwa + ".json", Filter = "Projekt animacji (*.json)|*.json" })
                { if (d.ShowDialog(this) != DialogResult.OK) return; plik = d.FileName; }
            }
            P.Zapisz(plik); Odswiez();
        }

        void Eksportuj()
        {
            try
            {
                string kat = Path.Combine(Program.Projekty, "eksport", P.Sz.Postac + "-" + P.Nazwa);
                string info = Eksport.Wszystko(P, kat);
                MessageBox.Show(this, info + "\r\n\r\nFragment XML (do wklejenia) skopiowano do schowka.", "Eksport");
                try { Clipboard.SetText(File.ReadAllText(Path.Combine(kat, P.Nazwa + "-animacja.xml"))); } catch { }
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Eksport — błąd"); }
        }

        // Ruch zrobiony na modelowym zwierzatku (model-*) -> nowy projekt dla wybranej postaci (Przenies.cs, mapowanie.json)
        void PrzeniesNaPostac()
        {
            try
            {
                var map = Przenoszenie.Mapowanie(Path.Combine(Program.Korzen, @"czesci\kreator\mapowanie.json"));
                var cele = Przenoszenie.Cele(map, P.SzkieletId);
                if (cele.Count == 0) { MessageBox.Show(this, "Przenosić można ruch zrobiony na modelowym zwierzątku (model-przod albo model-profil).\r\nTen projekt jest na szkielecie " + P.SzkieletId + ".", "Przenieś na postać"); return; }
                string wybor = null;
                using (var f = new Form { Text = "Przenieś na postać", Width = 340, Height = 150, FormBorderStyle = FormBorderStyle.FixedDialog, StartPosition = FormStartPosition.CenterParent, MinimizeBox = false, MaximizeBox = false })
                {
                    var cb = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Left = 12, Top = 30, Width = 200 }; foreach (var c in cele) cb.Items.Add(c); cb.SelectedIndex = 0;
                    var ok = new Button { Text = "Przenieś", Left = 222, Top = 28, Width = 90, DialogResult = DialogResult.OK };
                    f.Controls.Add(new Label { Text = "Szkielet postaci (mnożniki charakteru z mapowania):", Left = 12, Top = 8, AutoSize = true });
                    f.Controls.Add(cb); f.Controls.Add(ok); f.AcceptButton = ok;
                    if (f.ShowDialog(this) != DialogResult.OK) return; wybor = (string)cb.SelectedItem;
                }
                var sb = new System.Text.StringBuilder();
                var nowy = Przenoszenie.Przenies(P, wybor, Program.Szkielet, map, null, null, sb);
                P = nowy; Biezaca = 0; Wybrana = null; Wypelnij();
                MessageBox.Show(this, sb.ToString() + "\r\nTo nowy, niezapisany projekt (Zapisz jako…). Ruch na modelu został bez zmian w pliku.", "Przenieś na postać");
            }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Przenieś na postać — błąd"); }
        }

        void DopiszKopie()
        {
            string pets = Path.Combine(Program.Korzen, "pets", P.Sz.Postac + ".xml");
            string kopia = Path.Combine(Program.Projekty, "kopie-postaci", P.Sz.Postac + ".xml");
            if (!File.Exists(pets) && !File.Exists(kopia)) { MessageBox.Show(this, "Nie ma pliku " + pets); return; }
            if (MessageBox.Show(this, "Dopisać animację \"" + P.Nazwa + "\" do KOPII:\r\n" + kopia + "\r\n\r\n(pets\\" + P.Sz.Postac + ".xml zostaje bez zmian; kopia powstanie przy pierwszym dopisaniu)", "Dopisz do kopii", MessageBoxButtons.OKCancel) != DialogResult.OK) return;
            try { MessageBox.Show(this, Eksport.DoKopii(P, pets, kopia), "Dopisz do kopii"); }
            catch (Exception ex) { MessageBox.Show(this, ex.Message, "Dopisz do kopii — błąd"); }
        }
    }
}
