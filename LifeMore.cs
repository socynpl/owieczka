// Druga czesc "zycia": dzieci i dorastanie, pamiec miedzy uruchomieniami,
// gra w pilke, taniec do muzyki z komputera, wspolne spanie noca.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        public static IPetHost Host;
        public static string SavePath;
        internal bool ProfileBlocked { get; private set; }
        internal static bool IsDiagnostic(string[] args)
        {
            string[] switches = { "--scena", "--prosby", "--koniec", "--ukryty", "--dusza-bol",
                "--dusza-okno", "--dusza-etap", "--fast", "--droptest", "--zrzut-okien", "--na-plecy",
                "--lab-zakladka", "--przejscia", "--pilki", "--deszcz-parasol", "--siku", "--apples",
                "--katalog", "--czapki-arkusz", "--lab-pasek", "--animacje", "--wydarzenia", "--rakietka" };
            return args.Any(x => switches.Contains(x) || x.EndsWith("-test", StringComparison.Ordinal));
        }
        internal static string ProfilePath(string root, string[] args)
        {
            int pt = Array.IndexOf(args, "--profil-test");               // staly folder testowy: kilka uruchomien na tym samym profilu
            if (pt >= 0 && pt + 1 < args.Length) return Path.Combine(Path.GetFullPath(args[pt + 1]), "owieczka-pamiec.txt");
            if (IsDiagnostic(args)) root = Path.Combine(root, "profil-test", Guid.NewGuid().ToString("N"));
            return Path.Combine(root, "owieczka-pamiec.txt");
        }
        // Chwilowa blokada pliku przy zapisie (antywirus, OneDrive, kopia zapasowa) nie blokuje profilu na cala sesje:
        // zapis jest wycofany i ponowiony przy nastepnym autozapisie. Blokada dopiero po 5 nieudanych zapisach z rzedu
        // albo przy bledzie spojnosci danych (InvalidDataException nie jest IOException).
        int saveFailures;
        bool TransientSaveError(Exception ex)
        {
            if (!(ex is IOException) || ex is FileNotFoundException || ex is DirectoryNotFoundException) return false;
            saveFailures++;
            Social.Log("zapis: chwilowy blad (" + saveFailures + "/5), ponowie przy nastepnym zapisie: " + ex.GetType().Name);
            return saveFailures < 5;
        }
        void SaveSucceeded() { saveFailures = 0; }

        void BlockProfile(string file, int row, Exception ex)
        {
            if (ProfileBlocked) return;
            ProfileBlocked = true;
            WatchApps = false;
            ClearPage();
            string msg = "Zapis profilu zablokowany do ponownego uruchomienia. Plik " +
                Path.GetFileName(file) + ", wiersz " + row + " (" + ex.GetType().Name +
                "). Zamknij program i sprawdź kopie profilu. Zmiany tej sesji nie zostaną zapisane.";
            Social.Log(msg);
            if (Host != null) System.Windows.Forms.MessageBox.Show(msg, "Owieczka");
        }
        public static int GrowMs = 10 * 60 * 1000;     // tryb testowy (--fast): mlode dorasta po GrowMs czasu dzialania
        public static int GrowDays = 7;                  // normalnie: od narodzin do doroslosci mija tydzien (kalendarzowo)
        public static bool Fast;                         // test: szybkie narodziny i dorastanie

        // ------------------------------------------------- pamiec
        class Saved { public Traits T; public bool Assigned; }
        readonly List<Saved> saved = new List<Saved>();
        readonly List<Tuple<string, string, double>> pendingBonds = new List<Tuple<string, string, double>>();
        int nextSave = Environment.TickCount + 60000;
        static readonly CultureInfo IC = CultureInfo.InvariantCulture;

        public void Load()
        {
            if (SavePath == null || ProfileBlocked) return;
            int row = 0;
            try
            {
                RecoverProfile();
                var version=ProfileFiles().Select(Fingerprint).ToArray();
                VerifyProfile();
                sessionVersion=version;
                if (!File.Exists(SavePath))
                {
                    if (File.Exists(SoulPath("owieczka-dusze"))) throw new InvalidDataException();
                    return;
                }
                var seenIds = new HashSet<string>();
                string[] tags = { "set", "prop", "stock", "bond", "pet", "para", "zaloty", "oczekuje", "lampki", "sznur", "doniczka", "woreczek" };
                if (new FileInfo(SavePath).Length == 0) throw new InvalidDataException();
                foreach (var line in ReadProfileLines(SavePath))
                {
                    var f = line.Split('\t');
                    row++;
                    if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;
                    if (!tags.Contains(f[0]) || f.Length < 3) throw new InvalidDataException();
                    if (f[0] == "pet" && !new[]{15,16,17,25,27}.Contains(f.Length)) throw new InvalidDataException();
                    if (f[0] == "pet" && f.Length >= 15)
                    {
                        var t = ParsePet(f);
                        if (string.IsNullOrWhiteSpace(t.Name) || string.IsNullOrWhiteSpace(t.Kind)) throw new InvalidDataException();
                        if (string.IsNullOrWhiteSpace(t.Id)) t.Id = Guid.NewGuid().ToString("N").Substring(0,10);
                        if (!seenIds.Add(t.Id)) throw new InvalidDataException();
                        Traits.Reserve(t.Name);
                        saved.Add(new Saved { T = t });
                    }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "dusza") SoulOn = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "aktualizacje") Aktualizacje.Auto = f[2] != "0";
                    else if (f[0] == "set" && f.Length >= 4 && f[1] == "aktualizacje-pozniej") { long tk; Aktualizacje.PozniejWersja = f[2]; if (long.TryParse(f[3], System.Globalization.NumberStyles.Integer, IC, out tk) && tk > 0 && tk < DateTime.MaxValue.Ticks) Aktualizacje.PozniejDo = new DateTime(tk); }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "mysli") { int tk; if (int.TryParse(f[2], out tk) && tk >= 0 && tk <= 2) Thoughts = tk; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "rozmownosc") { int tk; if (int.TryParse(f[2], out tk) && tk >= 0 && tk <= 3) Talk = tk; }
                    else if(f.Length>=3 && f[0]=="set" && f[1]=="wsparcie") SupportMode=ReadSupportMode(f[2]);
                    else if(f.Length>=3 && f[0]=="set" && f[1]=="wsparcie-trudne") ReadHardDays(f[2]);
                    else if(f.Length>=3 && f[0]=="set" && f[1]=="wsparcie-pomoc") { long tk; if (long.TryParse(f[2], System.Globalization.NumberStyles.Integer, IC, out tk) && tk > 0 && tk < DateTime.MaxValue.Ticks) CrisisOffered = new DateTime(tk); }
                    else if(f.Length>=3 && f[0]=="set" && f[1]=="autoTalk") AutoTalk=f[2]=="1";
            else if(f.Length>=3 && f[0]=="set" && f[1]=="offline") OfflineStories=f[2]=="1";
            else if (f[0] == "set" && f.Length >= 3 && f[1] == "obserwacja") WatchApps = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "tuptus_foto") TuptusFoto = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "tupanie_nozki") TupanieAlt = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "duszainfo") SoulInfoShown = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "neon") Neon.Set(f[2] == "1");
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "leds") Leds.Set(f[2] == "1");
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "czapka") PetLook.SetHat(f[2], true);
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "chwilowy") PetLook.SetPermanent(f[2], false);
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "rano") morningDone = f[2];
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "sniezki") SnowballsAuto = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "potrzeby") PottyOn = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "potrzeby2") NeedsOn = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "opieka") CareParse(f[2]);
                    else if (LoadFamily(f)) { }
                    else if (f[0] == "prop" && f.Length >= 4) pendingProps.Add(f);
                    else if (f[0] == "doniczka") LoadPot(f);
                    else if (f[0] == "woreczek") LoadWoreczek(f);
                    else if (f[0] == "stock" && f.Length >= 3) { int sn; if (int.TryParse(f[2], out sn)) Stock[f[1]] = sn; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "hukfw") Fireworks.SoundOn = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "dzwieki") Dzwieki.On = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "pelny") PelnyEkran.On = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "rakietki") Life.PetsLaunch = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "brzmienia") XmasMusic.Sound = f[2] == "0" ? 3 : 0;          // stary zapis
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "brzmienie") { int sm; if (int.TryParse(f[2], out sm) && sm >= 0 && sm <= 3) XmasMusic.Sound = sm; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "styl") { int st; if (int.TryParse(f[2], out st)) Theme.Set(st); }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "lampkizabawa") Lights.PetsPlay = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "kabel") Lights.CableWalk = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "swieta") holidayDone = f[2];
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "snieg") { int sl; if (int.TryParse(f[2], out sl)) SnowOverlay.Level = sl; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "ognisko") { int fs; if (int.TryParse(f[2], out fs) && fs >= 0 && fs < Fire.StyleNames.Length) Fire.Style = fs; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "kretczapka") { int mh; if (int.TryParse(f[2], out mh) && mh >= -1 && mh < Mole.HatNames.Length) Mole.HatChoice = mh; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "choinka") { int cl; if (int.TryParse(f[2], out cl) && cl >= 0 && cl < Tree.LookNames.Length) Tree.Look = cl; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "ozdoby") { int oz; if (int.TryParse(f[2], out oz) && oz >= 0 && oz < Tree.OrnamentNames.Length) Tree.Ornaments = oz; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "miska") { int bc; if (int.TryParse(f[2], out bc) && bc >= 0 && bc < Bowl.ContentNames.Length) Bowl.Content = bc; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "ikony") { int ic; if (int.TryParse(f[2], out ic)) EmoteBubble.IconStyle = ic; }
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "platki") { int st; if (int.TryParse(f[2], out st) && st >= 0 && st < SnowOverlay.StyleNames.Length) SnowOverlay.Style = st; }
                    else if (f[0] == "set" && f.Length >= 5 && f[1] == "sterzw")
                    {
                        PetLook.ControllerShown = f[2] == "1";
                        int cx2, cy2;
                        if (int.TryParse(f[3], out cx2) && int.TryParse(f[4], out cy2) && cx2 != int.MinValue) PetLook.ControllerPos = new System.Drawing.Point(cx2, cy2);
                    }
                    else if (f[0] == "set" && f.Length >= 4 && f[1] == "szalik") { int sc; if (int.TryParse(f[3], out sc)) PetDef.ScarfPrefs[f[2]] = sc; }
                    else if (f[0] == "lampki" || f[0] == "sznur") Lights.LoadLine(f);
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "okna") LedgeMap.UseWindows = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "elementy") LedgeMap.UseElements = f[2] == "1";
                    else if (f[0] == "set" && f.Length >= 3 && f[1] == "obraz") LedgeMap.SetVisual(f[2] == "1");
                    else if (f[0] == "bond" && f.Length >= 4)
                        pendingBonds.Add(Tuple.Create(f[1], f[2], D(f[3])));
                }
                CheckSession(ProfileFiles().Select(Fingerprint).ToArray());
                Social.Log("pamiec: wczytano " + saved.Count + " zwierzakow, " + pendingBonds.Count + " znajomosci");
            }
            catch (Exception ex) { saved.Clear(); pendingBonds.Clear(); BlockProfile(SavePath, row, ex); }
        }

        public static bool SoulInfoShown;

        static Traits ParsePet(string[] f)
        {
            var t = new Traits
            {
                Kind = f[1], Name = f[2],
                Energy = D(f[3]), Social = D(f[4]), Brave = D(f[5]), Playful = D(f[6]),
                Curious = D(f[7]), Greedy = D(f[8]), Happy = D(f[9]), Tired = D(f[10]),
                PetsGiven = int.Parse(f[11]), ApplesEaten = int.Parse(f[12]),
                Baby = f[13] == "1", AgeMs = int.Parse(f[14]),
                Parents = f.Length > 15 ? f[15] : "",
                Adopted = f.Length > 16 && f[16].Length == 10 ? f[16] : DateTime.Today.ToString("yyyy-MM-dd")
            };
            if (f.Length >= 25)
            {
                t.Hunger = D(f[17]); t.Bored = D(f[18]); t.Dirty = D(f[19]); t.UserBond = D(f[20]);
                t.Trick = f[21]; t.TrickSkill = D(f[22]); t.FavSong = f[23]; t.FavSpot = D(f[24]);
            }
            if (f.Length >= 27) { t.Id = f[25]; int g; if (int.TryParse(f[26], out g)) t.Gender = g; }
            return t;
        }

        static string PetLine(string kind, Traits t)
        {
            return string.Join("\t", new[] { kind, t.Name, S(t.Energy), S(t.Social), S(t.Brave), S(t.Playful),
                S(t.Curious), S(t.Greedy), S(t.Happy), S(t.Tired), t.PetsGiven.ToString(), t.ApplesEaten.ToString(),
                t.Baby ? "1" : "0", t.Age.ToString(), t.Parents ?? "", t.Adopted ?? "",
                S(t.Hunger), S(t.Bored), S(t.Dirty), S(t.UserBond), t.Trick ?? "", S(t.TrickSkill), (t.FavSong ?? "").Replace('\t', ' '), S(t.FavSpot), t.Id ?? "", t.Gender.ToString() });
        }

        static double D(string s) { double v = double.Parse(s, IC); if (double.IsNaN(v) || double.IsInfinity(v)) throw new FormatException(); return v; }
        static string S(double v) { return v.ToString("0.###", IC); }

        // Ile zwierzakow danego gatunku czeka w pamieci na powrot (ponad te juz zyjace).
        public void SpawnRemembered(List<IPet> live)
        {
            if (Host == null) return;
            foreach (var g in saved.GroupBy(s => s.T.Kind))
            {
                if (!PetLook.IsPermanent(g.Key)) continue;     // nie na stale: czeka w pamieci, az ktos go doda
                int have = live.Count(q => Kind(q) == g.Key);
                for (int i = have; i < g.Count(); i++) Host.SpawnKind(g.Key);
            }
        }

        // Przydziela charakter z pamieci (jesli jest wolny dla tego gatunku).
        Traits FromMemory(IPet p)
        {
            string kind = Kind(p);
            var s = saved.FirstOrDefault(e => !e.Assigned && e.T.Kind == kind);
            if (s == null) return null;
            s.Assigned = true;
            s.T.LoadedAt = Environment.TickCount;
            return s.T;
        }

        void ApplyPendingBonds()
        {
            if (pendingBonds.Count == 0) return;
            foreach (var b in pendingBonds.ToList())
            {
                IPet a = null, c = null;
                foreach (var kv in traits)
                {
                    if (kv.Value.Name == b.Item1) a = kv.Key;
                    if (kv.Value.Name == b.Item2) c = kv.Key;
                }
                if (a != null && c != null) { affinity[Key(a, c)] = b.Item3; pendingBonds.Remove(b); }
            }
        }

        public void Save(List<IPet> all)
        {
            if (SavePath == null || ProfileBlocked) return;
            try
            {
                var lines = new List<string> { "# Pamiec zwierzakow: charaktery i znajomosci (zapisywane co minute)" };
                lines.Add("set\tneon\t" + (Neon.Enabled ? "1" : "0"));
                lines.Add("set\tleds\t" + (Leds.Enabled ? "1" : "0"));
                foreach (var kv in PetDef.ScarfPrefs) lines.Add("set\tszalik\t" + kv.Key + "\t" + kv.Value);
                foreach (var h in PetLook.Hats) lines.Add("set\tczapka\t" + h);
                foreach (var h in PetLook.Temporary) lines.Add("set\tchwilowy\t" + h);
                lines.Add("set\tsnieg\t" + SnowOverlay.Level);
                lines.Add("set\tplatki\t" + SnowOverlay.Style);
                lines.Add("set\tkretczapka\t" + Mole.HatChoice);
                lines.Add("set\tognisko\t" + Fire.Style);
                lines.Add("set\tchoinka\t" + Tree.Look);
                lines.Add("set\tozdoby\t" + Tree.Ornaments);
                lines.Add("set\tmiska\t" + Bowl.Content);
                lines.Add("set\tikony\t" + EmoteBubble.IconStyle);
                lines.Add("set\trano\t" + morningDone);
                lines.Add("set\tsniezki\t" + (SnowballsAuto ? "1" : "0"));
                lines.Add("set\tpotrzeby\t" + (PottyOn ? "1" : "0"));
                lines.Add("set\tpotrzeby2\t" + (NeedsOn ? "1" : "0"));
                lines.Add("set\topieka\t" + CareText());
                lines.Add("set\tdusza\t" + (SoulOn ? "1" : "0"));
                lines.Add("set\trozmownosc\t" + Talk);
                lines.Add("set\tmysli\t" + Thoughts);
                lines.Add("set\taktualizacje\t" + (Aktualizacje.Auto ? "1" : "0"));
                if (Aktualizacje.PozniejWersja != "") lines.Add("set\taktualizacje-pozniej\t" + Aktualizacje.PozniejWersja.Replace('\t', ' ') + "\t" + Aktualizacje.PozniejDo.Ticks.ToString(IC));
                lines.Add("set\twsparcie\t"+SupportMode);
                if (HardDays.Count > 0) lines.Add("set\twsparcie-trudne\t"+HardDaysText());
                if (CrisisOffered != DateTime.MinValue) lines.Add("set\twsparcie-pomoc\t"+CrisisOffered.Ticks.ToString(IC));
                lines.Add("set\tautoTalk\t"+(AutoTalk?"1":"0"));
            lines.Add("set\toffline\t"+(OfflineStories?"1":"0"));
            lines.Add("set\tobserwacja\t" + (WatchApps ? "1" : "0"));
                lines.Add("set\ttuptus_foto\t" + (TuptusFoto ? "1" : "0"));
                lines.Add("set\ttupanie_nozki\t" + (TupanieAlt ? "1" : "0"));
                lines.Add("set\tduszainfo\t" + (SoulInfoShown ? "1" : "0"));
                lines.AddRange(PropLines());
                lines.AddRange(FamilyLines());
                lines.AddRange(StockLines());
                lines.Add("set\thukfw\t" + (Fireworks.SoundOn ? "1" : "0"));
                lines.Add("set\tdzwieki\t" + (Dzwieki.On ? "1" : "0"));
                lines.Add("set\tpelny\t" + (PelnyEkran.On ? "1" : "0"));
                lines.Add("set\trakietki\t" + (Life.PetsLaunch ? "1" : "0"));
                lines.Add("set\tstyl\t" + Theme.Style);
                lines.Add("set\tbrzmienie\t" + XmasMusic.Sound);
                lines.Add("set\tswieta\t" + holidayDone);
                lines.Add("set\tlampkizabawa\t" + (Lights.PetsPlay ? "1" : "0"));
                lines.Add("set\tkabel\t" + (Lights.CableWalk ? "1" : "0"));
                lines.Add("set\tsterzw\t" + (PetLook.ControllerShown ? "1" : "0") + "\t" + PetLook.ControllerPos.X + "\t" + PetLook.ControllerPos.Y);
                Lights.SaveLines(lines);
                lines.Add("set\tokna\t" + (LedgeMap.UseWindows ? "1" : "0"));
                lines.Add("set\telementy\t" + (LedgeMap.UseElements ? "1" : "0"));
                lines.Add("set\tobraz\t" + (LedgeMap.UseVisual ? "1" : "0"));
                var written = new HashSet<Traits>();
                Action<string, Traits> petLine = (kind, t) =>
                {
                    if (string.IsNullOrWhiteSpace(t.Id)) t.Id = Guid.NewGuid().ToString("N").Substring(0,10);
                    written.Add(t);
                    lines.Add("pet\t" + PetLine(kind, t));
                };
                foreach (var p in all)
                {
                    Traits t; if (!traits.TryGetValue(p, out t)) continue;
                    petLine(Kind(p), t);
                }
                // charaktery z pamieci, ktore jeszcze nie trafily do zadnego zwierzaka (np. zapis tuz po starcie
                // albo zwierzak nie na stale, ktorego teraz nie ma) - nie gub ich
                var names = new HashSet<string>();
                foreach (var p in all) { Traits t; if (traits.TryGetValue(p, out t)) names.Add(t.Name); }
                foreach (var sv in saved) if (!sv.Assigned && !written.Contains(sv.T) && !names.Contains(sv.T.Name)) petLine(sv.T.Kind, sv.T);
                for (int i = 0; i < all.Count; i++)
                    for (int j = i + 1; j < all.Count; j++)
                    {
                        double a = Affinity(all[i], all[j]);
                        if (Math.Abs(a) >= 0.05) lines.Add(string.Join("\t", new[] { "bond", Of(all[i]).Name, Of(all[j]).Name, S(a) }));
                    }
                foreach (var b in pendingBonds)                  // znajomosci, ktore jeszcze czekaja na swoich zwierzakow
                    lines.Add(string.Join("\t", new[] { "bond", b.Item1, b.Item2, S(b.Item3) }));
                if (soulStarted && SoulOn) SaveSoulData(lines);
                else { CommitProfile(lines, null, null); SaveSucceeded(); }
            }
            catch (Exception ex) { if (!TransientSaveError(ex)) BlockProfile(SavePath, 0, ex); }
        }

        void AutoSave(List<IPet> all, int now)
        {
            if (now - nextSave < 0) return;
            nextSave = now + 60000;
            Save(all);
        }

        // ------------------------------------------------- dzieci
        int babyCd = Environment.TickCount + 120000;

        public void MaybeBaby(IPet a, IPet b, List<IPet> all)
        {
            int now = Environment.TickCount;
            if (LoveOn || !BabiesOn) return;            // z zakochiwaniem mlode rodza sie po chwili we dwoje (Rodzina.cs)
            if (Fast && babyCd - now > 30000) babyCd = now;
            if (Host == null || now - babyCd < 0) return;
            Traits ta = Of(a), tb = Of(b);
            if (Kind(a) != Kind(b) || ta.Baby || tb.Baby) return;
            if (!Fast && (Affinity(a, b) < 0.7 || ta.Happy < 0.6 || tb.Happy < 0.6)) return;
            if (all.Count >= 20 || traits.Values.Count(x => x.Baby) >= 3) return;
            if (!Fast && rnd.Next(100) >= 35) return;
            babyCd = now + (Fast ? 30000 : 8 * 60000);
            SpawnBaby(a, b, (a.CX + b.CX) / 2, Math.Min(a.Feet, b.Feet));
        }

        void Growing(List<IPet> all)
        {
            foreach (var p in all)
            {
                Traits t; if (!traits.TryGetValue(p, out t) || !t.Baby) continue;
                if (!t.Grown || !p.Grounded) continue;
                t.Baby = false;
                var xg = p as XmlPet;
                if (xg != null && xg.Mode == "baby" && xg.Has("baby_grow"))
                {
                    xg.Play("baby_grow");                                   // rosnie z iskierkami; ostatnia klatka to dorosly
                    var pp = p; Later(1500, () => { if (Host != null && pp.Alive) Host.SetBaby(pp, false); });
                }
                else if (Host != null) Host.SetBaby(p, false);
                following.Remove(p);
                EmoteBubble.Show(p, "star");
                Social.Log("doroslo: " + t.Name);
            }
        }

        // ------------------------------------------------- pilka
        public const int MaxBalls = 6;

        public void ThrowBall()
        {
            if (Ball.All.Count >= MaxBalls) Ball.All[0].Close();
            var vs = SystemInformation.VirtualScreen;
            var c = Cursor.Position;
            int cx = Math.Max(vs.Left + 50, Math.Min(vs.Right - 50, c.X));
            var b = new Ball(cx, Screen.FromPoint(c).WorkingArea.Top + 20, ScaleK);
            b.Start((rnd.Next(2) == 0 ? -1 : 1) * (2 + rnd.NextDouble() * 4) * ScaleK, 0);
            Social.Log("pilka w grze");
        }

        public void HideBalls() { bool chest = Find<Chest>() != null; foreach (var b in Ball.All.ToList()) { if (chest) Give("piłka", 1); b.Close(); } }

        readonly Dictionary<IPet, int> ballHitCd = new Dictionary<IPet, int>();

        void Balls(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            FetchTick(now);
            foreach (var b in Ball.All.ToList())
            {
                if (b.IsDisposed || b.Held) continue;
                foreach (var p in all)
                {
                    if (!p.Alive || p.Dragged || fetching.ContainsKey(p)) continue;
                    var t = Of(p);
                    int dx = b.CX - p.CX;
                    bool touch = Math.Abs(dx) < p.BodyWidth / 2 + b.Radius / 2 && b.Bottom > p.TopY && b.Bottom - 2 * b.Radius < p.Feet;
                    int cd; ballHitCd.TryGetValue(p, out cd);
                    // szybka pilka w locie trafia zwierzaka
                    if (!b.Grounded && b.Speed > 7 * ScaleK && touch && now - cd >= 0)
                    {
                        ballHitCd[p] = now + 1500;
                        b.Bounce(-0.4);
                        if (p.Sleeping) p.WakeUp();
                        if (p.Grounded) p.Startle(b.VX > 0 ? 1 : -1);
                        EmoteBubble.Show(p, t.Happy < 0.5 || t.Playful < 0.4 ? "anger" : "!");
                        Cheer(p, t.Playful > 0.6 ? 0.02 : -0.06);
                        Social.Log("oberwal pilka: " + t.Name);
                        Note(p, "hit");
                        continue;
                    }
                    if (!p.Grounded || p.Sleeping || busy(p) || !p.Free || errands.ContainsKey(p)) continue;     // zajety czyms innym: pilka go nie przestawia
                    if (Math.Abs(p.Feet - b.Bottom) > 8 && !(touch && b.Bottom >= p.Feet - 10)) continue;
                    double interest = t.Playful * 0.7 + t.Energy * 0.3 + (t.Baby ? 0.2 : 0);
                    if (interest < 0.4 || t.Tired > 0.85) continue;
                    // kopniecie
                    if (Math.Abs(dx) < p.BodyWidth / 2 && now - cd >= 0)
                    {
                        ballHitCd[p] = now + 1200;
                        int dir = dx != 0 ? Math.Sign(dx) : p.Facing;
                        if (rnd.Next(100) < 25) dir = -dir;                     // podanie do tylu
                        dir = FootballDir(p, dir);
                        Excite();
                        b.Kick(dir, (4 + t.Playful * 5 + rnd.NextDouble() * 2) * ScaleK, (2 + rnd.NextDouble() * 5) * ScaleK);
                        p.FaceTo(dir);
                        p.KickMove();
                        if (rnd.Next(100) < 35) EmoteBubble.Show(p, "star");
                        t.Tired = Math.Min(1, t.Tired + 0.02);
                        Cheer(p, 0.03); Fun(p, 0.25);
                        Social.Log("kopie pilke: " + t.Name + " (kopniec razem: " + b.Kicks + ")");
                        continue;
                    }
                    // gonienie pilki
                    if (!b.Grounded || Math.Abs(dx) > 900) continue;
                    int nd; nudge.TryGetValue(p, out nd);
                    if (now - nd < 0) continue;
                    nudge[p] = now + 800;
                    if (Math.Abs(dx) > 250 || interest > 0.7) p.RunTowards(Math.Sign(dx)); else p.WalkTowards(Math.Sign(dx));
                }
            }
        }

        // ------------------------------------------------- taniec do muzyki
        double avgPeak;
        int lastBeat, loudSince, musicSince, quietSince, beatNo;
        bool dancing;

        void Music(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            LightsDisco(all, now, busy);
            float pk = AudioMeter.Peak();
            if (pk < 0) return;
            if (dancing) Excite();
            avgPeak = avgPeak * 0.93 + pk * 0.07;
            if (pk > 0.04) { quietSince = 0; if (musicSince == 0) musicSince = now; }
            else if (quietSince == 0) quietSince = now;
            bool music = musicSince != 0 && now - musicSince > 3000;
            if (quietSince != 0 && now - quietSince > (XmasMusic.Playing ? 15000 : 2500)) { musicSince = 0; music = false; }     // przerwa miedzy koledami nie konczy tanca

            if (music && !dancing) { dancing = true; Social.Log("muzyka! zwierzaki tancza"); }
            if (!music && dancing)
            {
                dancing = false;
                MuzykaKoniec();
                foreach (var p in all) if (p.Free && rnd.Next(100) < 15) EmoteBubble.Show(p, "star");
                Social.Log("muzyka ucichla");
            }
            if (!dancing) return;
            MuzykaSesje(all, now, busy);

            // glosna muzyka budzi spiochy
            if (pk > 0.6) { if (loudSince == 0) loudSince = now; } else loudSince = 0;
            if (loudSince != 0 && now - loudSince > 2000)
            {
                loudSince = 0;
                foreach (var p in all)
                    if (p.Sleeping && rnd.Next(100) < 50)
                    {
                        p.WakeUp();
                        EmoteBubble.Show(p, Of(p).Energy < 0.4 ? "anger" : "note");
                        Social.Log("glosna muzyka obudzila: " + Of(p).Name);
                    }
            }

            // uderzenie rytmu: wyrazny skok glosnosci
            bool beat = pk > 0.08 && pk > avgPeak * 1.35 && now - lastBeat > 320;
            if (!beat) return;
            lastBeat = now;
            beatNo++;
            MuzykaRytm(all);                                     // tylko tanczacy w sesji (Lenistwo.cs)
        }

        // ------------------------------------------------- wspolne spanie noca
        readonly Dictionary<IPet, int> pileTries = new Dictionary<IPet, int>();

        // true = zwierzak idzie jeszcze do przyjaciela, zeby spac obok niego
        bool GoToSleepNearFriend(IPet p, List<IPet> all, int now)
        {
            if (!Night) return false;
            var home = Find<Hut>();
            if (home != null && home.Done && SameFloor(p, home)) return false;      // jest domek: wszyscy spia w nim razem (GoToFavSpot)
            IPet best = null; double ba = 0.2;
            foreach (var o in all)
            {
                if (o == p || !SameLevel(o, p)) continue;
                double a = Affinity(p, o) + (o.Sleeping ? 0.2 : 0);
                if (a > ba) { ba = a; best = o; }
            }
            if (best == null) return SleepUnderLights(p, now);
            int dx = best.CX - p.CX;
            int tries; pileTries.TryGetValue(p, out tries);
            if (Math.Abs(dx) < p.BodyWidth * 1.3 || tries >= 5) { pileTries.Remove(p); return false; }
            int nd; nudge.TryGetValue(p, out nd);
            if (now - nd < 0) return true;
            nudge[p] = now + 2500;
            pileTries[p] = tries + 1;
            p.WalkTowards(Math.Sign(dx));
            if (tries == 0) { EmoteBubble.Show(p, "zzz"); Social.Log("idzie spac obok przyjaciela: " + Of(p).Name + " -> " + Of(best).Name); }
            return true;
        }

        // ------------------------------------------------- jablko pietro nizej
        void ApplesBelow(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            foreach (var a in Apple.All.ToList())
            {
                if (a.IsDisposed || !a.Landed || a.EatenBy != null) continue;
                foreach (var p in all)
                {
                    if (!p.Free || busy(p) || p.Sleeping) continue;
                    var t = Of(p);
                    int dx = a.CX - p.CX;
                    if (t.Greedy < 0.45 || a.Y <= p.Feet + 6 || Math.Abs(dx) > 350) continue;
                    int nd; nudge.TryGetValue(p, out nd);
                    if (now - nd < 0) continue;
                    nudge[p] = now + 3000;
                    p.HopOver(Math.Sign(dx) == 0 ? p.Facing : Math.Sign(dx), Math.Max(Math.Abs(dx), p.BodyWidth / 2));
                    if (!a.Noticed.Contains(p)) { a.Noticed.Add(p); EmoteBubble.Show(p, "!"); }
                    Social.Log("skacze pietro nizej po jablko: " + t.Name);
                }
            }
        }
    }
}
