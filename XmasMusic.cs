// Swiateczna muzyka w tle: odtwarza po kolei pliki .mid z folderu "muzyka" obok programu, w petli.
// Wlasny odtwarzacz: program sam czyta plik MIDI i wysyla nuty do syntezatora Windows (midiOut),
// w osobnym watku. Dzieki temu zmiana melodii jest natychmiastowa (systemowy MCI potrzebowal kilku
// sekund na otwarcie pliku i blokowal program), a brzmienia z bankow nieobecnych w syntezatorze
// Windows (ktore graly cisza) zamieniamy na podstawowe.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;

namespace Owieczka
{
    static class XmasMusic
    {
        public static volatile bool Playing;
        public static volatile bool Loading;                 // trwa czytanie pliku (zwykle kilka milisekund)
        public static volatile int LengthMs, PositionMs;     // dlugosc biezacego utworu i ile juz zagralo
        public static volatile int Track;

        public static string Fmt(int ms) { int s = Math.Max(0, ms) / 1000; return (s / 60) + ":" + (s % 60).ToString("00"); }
        static List<string> files = new List<string>();
        static System.Windows.Forms.Timer poll;

        public static string Folder { get { return Path.Combine(System.Windows.Forms.Application.StartupPath, "muzyka"); } }

        public static void Scan()
        {
            try
            {
                // takze podfoldery (Kolędy, Piosenki świąteczne...); folder "nieuzywane" pomijany
                string skip = Path.DirectorySeparatorChar + "nieuzywane" + Path.DirectorySeparatorChar;
                files = Directory.Exists(Folder)
                    ? Directory.GetFiles(Folder, "*", SearchOption.AllDirectories)
                        .Where(f => f.EndsWith(".mid", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".midi", StringComparison.OrdinalIgnoreCase))
                        .Where(f => f.Substring(Folder.Length).IndexOf(skip, StringComparison.OrdinalIgnoreCase) < 0)
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList()
                    : new List<string>();
            }
            catch { files = new List<string>(); }
            if (Track >= files.Count) Track = 0;
        }

        public static int Count { get { return files.Count; } }
        public static List<string> Files { get { return files; } }

        // nazwa do wyswietlenia z nazwy pliku ("01 Cicha noc" -> "Cicha noc")
        public static string TitleOf(string path)
        {
            string n = Path.GetFileNameWithoutExtension(path);
            if (n.Length > 3 && char.IsDigit(n[0]) && char.IsDigit(n[1]) && (n[2] == ' ' || n[2] == '-' || n[2] == '_')) n = n.Substring(3);
            return n.Replace('_', ' ').Trim();
        }

        // rodzaj utworu = nazwa podfolderu w "muzyka" ("Kolędy", "Piosenki świąteczne"); "" gdy plik lezy wprost w "muzyka"
        public static string CategoryOf(string path)
        {
            string d = Path.GetDirectoryName(path) ?? "";
            if (string.Equals(d.TrimEnd(Path.DirectorySeparatorChar), Folder.TrimEnd(Path.DirectorySeparatorChar), StringComparison.OrdinalIgnoreCase)) return "";
            return d.Length > Folder.Length ? d.Substring(Folder.Length).Trim(Path.DirectorySeparatorChar) : "";
        }

        // dlugosc utworu bez grania (do listy utworow); -1 gdy plik zly
        public static int LengthOf(string path)
        {
            try { return (int)Song.Load(File.ReadAllBytes(path)).LengthMs; } catch { return -1; }
        }

        // zagraj wybrany utwor z listy
        public static void PlayIndex(int i)
        {
            Scan();
            if (i < 0 || i >= files.Count) return;
            Track = i;
            if (!Playing) Set(true); else Command(files[Track]);
        }

        // przewiniecie biezacego utworu (klikniecie w pasek odtwarzania)
        public static void Seek(int ms)
        {
            if (!Playing || files.Count == 0 || LengthMs <= 0) return;
            ms = Math.Max(0, Math.Min(LengthMs - 500, ms));
            int len = LengthMs;
            Command(files[Track], ms);
            LengthMs = len; Loading = false; PositionMs = ms;
        }

        public static string Title
        {
            get
            {
                var fl = files;
                int t = Track;
                if (fl.Count == 0) return "brak plików w folderze „muzyka”";
                if (t >= fl.Count) t = 0;
                return TitleOf(fl[t]);
            }
        }

        // ------------------------------------------------- sterowanie (watek okien)
        public static void Set(bool on)
        {
            Scan();
            Playing = on && files.Count > 0;
            if (poll == null)
            {
                poll = new System.Windows.Forms.Timer { Interval = 1000 };
                poll.Tick += (s, e) => Check();
            }
            if (Playing) { Command(files[Track]); poll.Start(); }
            else { poll.Stop(); Command(null); PositionMs = 0; }
        }

        public static void Next(int d)
        {
            Scan();
            if (files.Count == 0) return;
            Track = ((Track + d) % files.Count + files.Count) % files.Count;
            if (Playing) Command(files[Track]);
        }

        static void Check()
        {
            if (finished) { finished = false; if (Playing) Next(1); }
            var c = Lights.Controller;
            if (c != null && !c.IsDisposed) c.Invalidate();
        }

        public static void Shutdown()
        {
            Playing = false;
            if (poll != null) poll.Stop();
            if (thread == null) return;
            Command(null);
            stoppedEv.WaitOne(800);      // daj watkowi chwile na wyciszenie i zamkniecie syntezatora
        }

        // ------------------------------------------------- watek odtwarzania
        class Cmd { public string Path; public int StartMs; }
        static Cmd pending;                                     // ostatnie polecenie (Path == null: stop)
        static readonly AutoResetEvent wake = new AutoResetEvent(false);
        static readonly ManualResetEvent stoppedEv = new ManualResetEvent(true);
        static Thread thread;
        static volatile bool finished;                          // utwor dobiegl konca -> watek okien wlaczy nastepny

        static void Command(string path, int startMs = 0)
        {
            Interlocked.Exchange(ref pending, new Cmd { Path = path, StartMs = startMs });
            if (path != null) { Loading = true; PositionMs = 0; LengthMs = 0; }
            stoppedEv.Reset();
            finished = false;
            if (thread == null)
            {
                thread = new Thread(Loop) { IsBackground = true, Name = "muzyka", Priority = ThreadPriority.AboveNormal };
                thread.Start();
            }
            wake.Set();
        }

        [DllImport("winmm.dll")] static extern int midiOutOpen(out IntPtr h, int id, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int midiOutClose(IntPtr h);
        [DllImport("winmm.dll")] static extern int midiOutShortMsg(IntPtr h, int msg);
        [DllImport("winmm.dll")] static extern int midiOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int midiOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int midiOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int midiOutLongMsg(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int timeBeginPeriod(int ms);
        [DllImport("winmm.dll")] static extern int timeEndPeriod(int ms);

        [StructLayout(LayoutKind.Sequential)]
        struct MIDIHDR
        {
            public IntPtr lpData; public int dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public int dwFlags;
            public IntPtr lpNext, reserved; public int dwOffset;
            public IntPtr r0, r1, r2, r3, r4, r5, r6, r7;
        }

        static IntPtr dev = IntPtr.Zero;

        static void Loop()
        {
            while (true)
            {
                wake.WaitOne();
                var cmd = Interlocked.Exchange(ref pending, null);
                try
                {
                    while (cmd != null)
                    {
                        if (cmd.Path == null) { CloseDevice(); stoppedEv.Set(); break; }
                        cmd = PlayFile(cmd.Path, cmd.StartMs);       // zwraca nowe polecenie, jesli przerwano granie
                    }
                }
                catch (Exception ex)
                {
                    // zepsuty plik muzyki czy brzmienia nie moze zamknac calego programu: cisza i wpis w pliku bledow
                    Bledy.Zapisz("muzyka", ex);
                    try { CloseDevice(); } catch (Exception) { }
                    try { stoppedEv.Set(); } catch (Exception) { }
                }
            }
        }

        static void CloseDevice()
        {
            current = null;
            if (wave != null) { wave.Dispose(); wave = null; }
            if (synth != null) synth.Reset();
            if (dev == IntPtr.Zero) return;
            AllOff();
            midiOutReset(dev);
            midiOutClose(dev);
            dev = IntPtr.Zero;
            timeEndPeriod(1);
        }

        static void AllOff()
        {
            if (dev == IntPtr.Zero) return;
            for (int ch = 0; ch < 16; ch++)
            {
                midiOutShortMsg(dev, 0xB0 | ch | (123 << 8));     // all notes off
                midiOutShortMsg(dev, 0xB0 | ch | (120 << 8));     // all sound off
                midiOutShortMsg(dev, 0xB0 | ch | (121 << 8));     // reset controllerow
            }
        }

        // gra plik; zwraca polecenie, ktore je przerwalo (albo null, gdy utwor sie skonczyl)
        static Cmd PlayFile(string path, int startMs)
        {
            Song song = null;
            var sw = Stopwatch.StartNew();
            try { song = Song.Load(File.ReadAllBytes(path)); }
            catch (Exception ex) { Social.Log("muzyka: nie da sie przeczytac " + Path.GetFileName(path) + ": " + ex.Message); }
            Loading = false;
            if (song == null || song.Events.Length == 0) { finished = true; return Interlocked.Exchange(ref pending, null); }
            LengthMs = (int)song.LengthMs;
            currentDrums = DrumMask(song);
            current = song;
            if (Sound != 3 && EnsureSynth()) return PlaySf(song, path, startMs, sw);
            if (wave != null) { wave.Dispose(); wave = null; }
            if (dev == IntPtr.Zero)
            {
                int err = midiOutOpen(out dev, -1, IntPtr.Zero, IntPtr.Zero, 0);      // -1 = domyslne urzadzenie MIDI
                if (err != 0) { dev = IntPtr.Zero; Social.Log("muzyka: nie da sie otworzyc syntezatora MIDI (blad " + err + ")"); return Interlocked.Exchange(ref pending, null); }
                timeBeginPeriod(1);
            }
            AllOff();
            for (int ch = 0; ch < 16; ch++)       // czysty start: bank 0, pianino, glosnosc 100 (utwor ustawi swoje)
            {
                midiOutShortMsg(dev, 0xB0 | ch);
                midiOutShortMsg(dev, 0xC0 | ch);
                midiOutShortMsg(dev, 0xB0 | ch | (7 << 8) | (100 << 16));
            }
            Social.Log("muzyka: gra " + Path.GetFileNameWithoutExtension(path) + " (wczytane w " + sw.ElapsedMilliseconds + " ms" + (song.FixedBanks > 0 ? ", poprawione banki: " + song.FixedBanks : "")
                + (song.TrimStart > 0 || song.TrimEnd > 500 ? ", pominieta cisza: " + (song.TrimStart / 1000).ToString("0.0") + " s na poczatku, " + (song.TrimEnd / 1000).ToString("0.0") + " s na koncu" : "") + ")");
            double lateMax = 0, lateSum = 0; int lateN = 0, late10 = 0;

            var ev = song.Events;
            int i0 = 0;
            if (startMs > 0)
            {
                // przewiniecie: ustawienia (instrumenty, glosnosc, sysex) sprzed tego miejsca wysylamy od razu, nuty pomijamy
                for (; i0 < ev.Length && ev[i0].Ms < startMs; i0++)
                {
                    if (ev[i0].Sysex != null) { SendSysex(ev[i0].Sysex); continue; }
                    int st0 = ev[i0].Msg & 0xF0;
                    if (st0 != 0x80 && st0 != 0x90) midiOutShortMsg(dev, ForWindows(ev[i0].Msg));
                }
                PositionMs = startMs;
            }
            var clock = Stopwatch.StartNew();
            for (int i = i0; i < ev.Length; i++)
            {
                double target = ev[i].Ms;
                while (true)
                {
                    if (pending != null) { AllOff(); LogTiming(lateN, lateSum, lateMax, late10); return Interlocked.Exchange(ref pending, null); }
                    double now = clock.Elapsed.TotalMilliseconds + startMs;
                    PositionMs = (int)now;
                    double wait = target - now;
                    if (wait <= 0.5) break;
                    Thread.Sleep(wait > 20 ? 15 : Math.Max(1, (int)wait - 1));
                }
                if (ev[i].Sysex == null && (ev[i].Msg & 0xF0) == 0x90 && ((ev[i].Msg >> 16) & 127) > 0)
                {
                    double late = clock.Elapsed.TotalMilliseconds + startMs - target;       // pomiar rytmu: tylko poczatki nut
                    lateN++; lateSum += late; if (late > lateMax) lateMax = late; if (late > 10) late10++;
                }
                if (ev[i].Sysex != null) SendSysex(ev[i].Sysex);
                else midiOutShortMsg(dev, ForWindows(ev[i].Msg));
            }
            LogTiming(lateN, lateSum, lateMax, late10);
            // dogranie wybrzmiewajacych nut
            long end = clock.ElapsedMilliseconds + Tail;
            while (clock.ElapsedMilliseconds < end) { if (pending != null) break; PositionMs = Math.Min(LengthMs, (int)clock.ElapsedMilliseconds + startMs); Thread.Sleep(30); }
            AllOff();
            if (pending != null) return Interlocked.Exchange(ref pending, null);
            finished = true;
            return null;
        }

        // bank GS (CC0) dla syntezatora Windows zerujemy - nie ma tych brzmien i gralby cisze
        static int ForWindows(int m)
        {
            if ((m & 0xF0) == 0xB0 && ((m >> 8) & 127) == 0 && (m & 15) != 9 && ((m >> 16) & 127) != 0) return m & 0xFFFF;
            return m;
        }

        // ------------------------------------------------- brzmienia SoundFont (plik .sf2 w folderze "brzmienia")
        // brzmienie: 0 = SoundFont, 1 = pozytywka, 2 = stary komputer (brzeczyk), 3 = syntezator Windows
        public static int Sound = 0;
        public static readonly string[] SoundNames = { "SoundFont", "Pozytywka", "Stary komputer (brzęczyk)", "Syntezator Windows" };
        static string ModeName { get { return Sound == 1 ? "pozytywka" : Sound == 2 ? "stary komputer" : sfont != null ? sfont.Name : "?"; } }
        static SoundFont sfont;
        static Synth synth;
        static WaveOut wave;
        static string sfFailed;

        public static string SoundFontFolder { get { return Path.Combine(System.Windows.Forms.Application.StartupPath, "brzmienia"); } }

        public static string SoundFontFile
        {
            get
            {
                try
                {
                    if (!Directory.Exists(SoundFontFolder)) return null;
                    return Directory.GetFiles(SoundFontFolder, "*.sf2").OrderBy(f => f, StringComparer.OrdinalIgnoreCase).FirstOrDefault();
                }
                catch { return null; }
            }
        }

        public static string SoundFontName { get { var f = SoundFontFile; return f == null ? null : Path.GetFileNameWithoutExtension(f); } }

        // zmiana brzmien w trakcie grania: ten sam utwor gra dalej od tego samego miejsca
        public static void SetSound(int mode)
        {
            Sound = mode;
            if (Playing && files.Count > 0) { int at = PositionMs; Command(files[Track], at); PositionMs = at; }
        }

        // [watek muzyki] wczytuje plik .sf2 przy pierwszym uzyciu (~0,5 s)
        static bool EnsureSynth()
        {
            if (synth != null && (sfont != null || Sound == 2)) { synth.Mode = Sound; return true; }
            string f = SoundFontFile;
            if (f == null || sfFailed == f)
            {
                // brzeczyk nie potrzebuje pliku z brzmieniami
                if (Sound != 2) return false;
                synth = new Synth(null) { Mode = 2 };
                return true;
            }
            try
            {
                Loading = true;
                var sw = Stopwatch.StartNew();
                sfont = SoundFont.Load(f);
                synth = new Synth(sfont) { Mode = Sound };
                Social.Log("muzyka: wczytano brzmienia " + sfont.Name + " (" + sfont.Presets.Count + " brzmien, " + sfont.Samples.Count + " probek) w " + sw.ElapsedMilliseconds + " ms");
                return true;
            }
            catch (Exception ex)
            {
                sfFailed = f; synth = null; sfont = null;
                Social.Log("muzyka: nie da sie wczytac brzmien " + Path.GetFileName(f) + ": " + ex.Message + " - gra syntezator Windows");
                return false;
            }
            finally { Loading = false; }
        }

        // [watek muzyki] granie przez wlasny syntezator; czas liczony w probkach dzwieku, wiec rytm jest dokladny
        static Cmd PlaySf(Song song, string path, int startMs, Stopwatch loadSw)
        {
            if (dev != IntPtr.Zero) { AllOff(); midiOutReset(dev); midiOutClose(dev); dev = IntPtr.Zero; timeEndPeriod(1); }
            if (wave == null)
            {
                try { wave = WaveOut.Open(); }
                catch (Exception ex) { Social.Log("muzyka: " + ex.Message); finished = true; return Interlocked.Exchange(ref pending, null); }
            }
            synth.Reset();
            synth.PeakVoices = 0;
            synth.MelodyChannel = PickMelody(song);
            Social.Log("muzyka: gra " + Path.GetFileNameWithoutExtension(path) + " (brzmienie: " + ModeName + ", wczytane w " + loadSw.ElapsedMilliseconds + " ms"
                + (song.TrimStart > 0 || song.TrimEnd > 500 ? ", pominieta cisza: " + (song.TrimStart / 1000).ToString("0.0") + " s na poczatku, " + (song.TrimEnd / 1000).ToString("0.0") + " s na koncu" : "") + ")");
            var ev = song.Events;
            int i = 0;
            if (startMs > 0)
            {
                for (; i < ev.Length && ev[i].Ms < startMs; i++)
                {
                    if (ev[i].Sysex != null) { synth.SysEx(ev[i].Sysex); continue; }
                    int st0 = ev[i].Msg & 0xF0;
                    if (st0 != 0x80 && st0 != 0x90) synth.Short(ev[i].Msg);
                }
            }
            long pos = (long)startMs * Synth.SR / 1000;
            long endPos = (long)(song.LengthMs * Synth.SR / 1000);
            var L = new float[WaveOut.Frames]; var R = new float[WaveOut.Frames];
            var cpu = new Stopwatch(); long rendered = 0;
            PositionMs = startMs;
            while (true)
            {
                if (pending != null) { wave.Flush(); synth.AllNotesOff(true); LogSynth(cpu, rendered); return Interlocked.Exchange(ref pending, null); }
                int b = wave.Free();
                if (b < 0) { Thread.Sleep(4); PositionMs = Math.Max(0, (int)((pos - (long)wave.Queued * WaveOut.Frames) * 1000 / Synth.SR)); continue; }
                if (pos >= endPos && i >= ev.Length)
                {
                    if (wave.Queued == 0) break;
                    Thread.Sleep(5); PositionMs = Math.Min(LengthMs, Math.Max(0, (int)((pos - (long)wave.Queued * WaveOut.Frames) * 1000 / Synth.SR)));
                    continue;
                }
                Array.Clear(L, 0, L.Length); Array.Clear(R, 0, R.Length);
                cpu.Start();
                for (int sub = 0; sub < WaveOut.Frames; sub += 64)
                {
                    long at = pos + sub;
                    while (i < ev.Length && (long)(ev[i].Ms * Synth.SR / 1000) <= at)
                    {
                        if (ev[i].Sysex != null) synth.SysEx(ev[i].Sysex); else synth.Short(ev[i].Msg);
                        i++;
                    }
                    synth.Render(L, R, sub, 64);
                }
                cpu.Stop(); rendered += WaveOut.Frames;
                wave.Write(b, L, R);
                pos += WaveOut.Frames;
                PositionMs = Math.Max(0, (int)((pos - (long)wave.Queued * WaveOut.Frames) * 1000 / Synth.SR));
            }
            LogSynth(cpu, rendered);
            finished = true;
            return null;
        }

        // ------------------------------------------------- rytm dla lampek
        static volatile Song current;
        static volatile bool[] currentDrums;

        // ktore kanaly sa perkusja (kanal 10 oraz kanaly ustawione komunikatem GS)
        static bool[] DrumMask(Song song)
        {
            var drum = new bool[16]; drum[9] = true;
            foreach (var e in song.Events)
            {
                var sx = e.Sysex;
                if (sx == null) continue;
                int o = sx.Length > 0 && sx[0] == 0xF0 ? 1 : 0;
                if (sx.Length >= o + 8 && sx[o] == 0x41 && sx[o + 3] == 0x12 && sx[o + 4] == 0x40 && (sx[o + 5] & 0xF0) == 0x10 && sx[o + 6] == 0x15)
                {
                    int part = sx[o + 5] & 15, c0 = part == 0 ? 9 : part <= 9 ? part - 1 : part;
                    drum[c0] = sx[o + 7] != 0;
                }
            }
            return drum;
        }

        // [watek okien] co teraz slychac: sila kazdej z 12 nut (C, C#, ... H) i perkusji, wygasajaca w ~0,2 s.
        // Liczone od miejsca, ktore wlasnie wychodzi z glosnikow, wiec lampki nie wyprzedzaja dzwieku.
        public static bool Energy(float[] pc, out float drum)
        {
            drum = 0;
            Array.Clear(pc, 0, 12);
            var s = current; var dm = currentDrums;
            if (s == null || dm == null || !Playing || Loading) return false;
            double pos = PositionMs;
            var ev = s.Events;
            int lo = 0, hi = ev.Length;
            while (lo < hi) { int mid = (lo + hi) / 2; if (ev[mid].Ms <= pos) lo = mid + 1; else hi = mid; }
            for (int i = lo - 1; i >= 0; i--)
            {
                double age = pos - ev[i].Ms;
                if (age > 700) break;
                if (ev[i].Sysex != null) continue;
                int m = ev[i].Msg;
                if ((m & 0xF0) != 0x90) continue;
                int v = (m >> 16) & 127;
                if (v == 0) continue;
                int c = m & 15, k = (m >> 8) & 127;
                float e = (float)(v / 127.0 * Math.Exp(-age / 220.0));
                if (dm[c]) { if (e > drum) drum = e; }
                else pc[k % 12] = Math.Min(1.5f, pc[k % 12] + e);
            }
            return true;
        }

        // ktory kanal niesie melodie: duzo nut, gra pojedynczymi dzwiekami, srodkowy rejestr; nie bas, nie perkusja, nie podklad
        static int PickMelody(Song song)
        {
            var notes = new int[16]; var mono = new int[16]; var pitch = new long[16]; var prog = new int[16];
            var drum = new bool[16]; drum[9] = true;
            var held = new int[16];
            var on = new bool[16, 128];
            foreach (var e in song.Events)
            {
                var sx = e.Sysex;
                if (sx != null)
                {
                    int o = sx.Length > 0 && sx[0] == 0xF0 ? 1 : 0;
                    if (sx.Length >= o + 8 && sx[o] == 0x41 && sx[o + 3] == 0x12 && sx[o + 4] == 0x40 && (sx[o + 5] & 0xF0) == 0x10 && sx[o + 6] == 0x15)
                    {
                        int part = sx[o + 5] & 15, c0 = part == 0 ? 9 : part <= 9 ? part - 1 : part;
                        drum[c0] = sx[o + 7] != 0;
                    }
                    continue;
                }
                int st = e.Msg & 0xF0, c = e.Msg & 15, k = (e.Msg >> 8) & 127, v = (e.Msg >> 16) & 127;
                if (st == 0xC0) prog[c] = k;
                else if (st == 0x90 && v > 0)
                {
                    notes[c]++; if (held[c] == 0) mono[c]++; pitch[c] += k;
                    if (!on[c, k]) { on[c, k] = true; held[c]++; }
                }
                else if (st == 0x80 || st == 0x90) { if (on[c, k]) { on[c, k] = false; held[c]--; } }
            }
            int best = -1; double bestScore = 0;
            for (int c = 0; c < 16; c++)
            {
                if (drum[c] || notes[c] < 16) continue;
                double m = mono[c] / (double)notes[c], avg = pitch[c] / (double)notes[c];
                double score = notes[c] * m * m;
                if ((prog[c] >= 32 && prog[c] <= 39) || avg < 48) score *= 0.02;     // bas
                if ((prog[c] >= 88 && prog[c] <= 103) || prog[c] >= 112) score *= 0.3; // podklady, efekty
                if (avg > 84) score *= 0.5;
                if (score > bestScore) { bestScore = score; best = c; }
            }
            return best;
        }

        static void LogSynth(Stopwatch cpu, long frames)
        {
            if (frames <= 0) return;
            double realMs = frames * 1000.0 / Synth.SR;
            Social.Log("muzyka: syntezator - najwiecej glosow naraz " + synth.PeakVoices + ", liczenie dzwieku zajelo " + (cpu.Elapsed.TotalMilliseconds / realMs * 100).ToString("0.0") + "% czasu grania");
        }

        static void LogTiming(int n, double sum, double max, int over10)
        {
            if (n > 0) Social.Log("muzyka: rytm - nut " + n + ", srednie opoznienie " + (sum / n).ToString("0.00") + " ms, najwieksze " + max.ToString("0.0") + " ms, ponad 10 ms: " + over10);
        }

        static void SendSysex(byte[] data)
        {
            int size = Marshal.SizeOf(typeof(MIDIHDR));
            IntPtr buf = Marshal.AllocHGlobal(data.Length), hdr = Marshal.AllocHGlobal(size);
            try
            {
                Marshal.Copy(data, 0, buf, data.Length);
                var h = new MIDIHDR { lpData = buf, dwBufferLength = data.Length, dwBytesRecorded = data.Length };
                Marshal.StructureToPtr(h, hdr, false);
                if (midiOutPrepareHeader(dev, hdr, size) != 0) return;
                midiOutLongMsg(dev, hdr, size);
                for (int i = 0; i < 50; i++)                    // czekamy na MHDR_DONE (1)
                {
                    var hh = (MIDIHDR)Marshal.PtrToStructure(hdr, typeof(MIDIHDR));
                    if ((hh.dwFlags & 1) != 0) break;
                    Thread.Sleep(1);
                }
                midiOutUnprepareHeader(dev, hdr, size);
            }
            finally { Marshal.FreeHGlobal(buf); Marshal.FreeHGlobal(hdr); }
        }

        // ------------------------------------------------- czytanie pliku MIDI
        struct Ev { public double Ms; public int Msg; public byte[] Sysex; }
        const int Tail = 1500;          // dogrywanie wybrzmiewajacych nut po ostatniej

        class Song
        {
            public Ev[] Events;
            public double LengthMs;
            public int FixedBanks;
            public double TrimStart, TrimEnd;

            struct Raw { public long Tick; public int Seq; public int Msg; public byte[] Sysex; public int Tempo; }

            static int Vlq(byte[] d, ref int i)
            {
                int v = 0;
                while (i < d.Length) { int b = d[i++]; v = (v << 7) | (b & 0x7F); if (b < 0x80) break; }
                return v;
            }

            public static Song Load(byte[] d)
            {
                if (d.Length < 14 || d[0] != 'M' || d[1] != 'T' || d[2] != 'h' || d[3] != 'd') throw new Exception("to nie jest plik MIDI");
                int hl = (d[4] << 24) | (d[5] << 16) | (d[6] << 8) | d[7];
                int div = (d[12] << 8) | d[13];
                var song = new Song();
                var raw = new List<Raw>();
                int seq = 0, i = 8 + hl;
                while (i + 8 <= d.Length)
                {
                    int ln = (d[i + 4] << 24) | (d[i + 5] << 16) | (d[i + 6] << 8) | d[i + 7];
                    bool trk = d[i] == 'M' && d[i + 1] == 'T' && d[i + 2] == 'r' && d[i + 3] == 'k';
                    int j = i + 8, end = Math.Min(d.Length, i + 8 + ln);
                    i = i + 8 + ln;
                    if (!trk) continue;
                    long tick = 0; int st = 0;
                    while (j < end)
                    {
                        tick += Vlq(d, ref j);
                        if (j >= end) break;
                        int b = d[j];
                        if (b == 0xFF)
                        {
                            if (j + 1 >= end) break;
                            int type = d[j + 1]; j += 2;
                            int l = Vlq(d, ref j);
                            if (type == 0x51 && l == 3 && j + 3 <= end) raw.Add(new Raw { Tick = tick, Seq = seq++, Tempo = (d[j] << 16) | (d[j + 1] << 8) | d[j + 2] });
                            if (type == 0x2F) break;
                            j += l; continue;
                        }
                        if (b == 0xF0 || b == 0xF7)
                        {
                            j++;
                            int l = Vlq(d, ref j);
                            if (j + l > end) break;
                            byte[] sx;
                            if (b == 0xF0) { sx = new byte[l + 1]; sx[0] = 0xF0; Array.Copy(d, j, sx, 1, l); }
                            else { sx = new byte[l]; Array.Copy(d, j, sx, 0, l); }
                            if (sx.Length > 0) raw.Add(new Raw { Tick = tick, Seq = seq++, Sysex = sx });
                            j += l; st = 0; continue;
                        }
                        if ((b & 0x80) != 0) { st = b; j++; }
                        if (st == 0) { j++; continue; }               // uszkodzony plik - pomijamy bajt
                        int ev = st & 0xF0, ch = st & 0x0F;
                        int a1 = j < end ? d[j] : 0, a2 = 0;
                        if (ev == 0xC0 || ev == 0xD0) j += 1;
                        else { a2 = j + 1 < end ? d[j + 1] : 0; j += 2; }
                        // bank brzmien GS: syntezator Windows go nie ma (gralby cisze) - liczymy, zerujemy dopiero przy wysylaniu do niego
                        if (ev == 0xB0 && a1 == 0 && a2 != 0 && ch != 9) song.FixedBanks++;
                        raw.Add(new Raw { Tick = tick, Seq = seq++, Msg = st | (a1 << 8) | (a2 << 16) });
                    }
                }
                // scalenie sciezek (stabilnie: przy rownym czasie zostaje kolejnosc z pliku) i zamiana tickow na milisekundy
                var sorted = raw.OrderBy(r => r.Tick).ThenBy(r => r.Seq).ToList();
                var evs = new List<Ev>(sorted.Count);
                double msPerTick;
                bool smpte = (div & 0x8000) != 0;
                if (smpte) { int fps = 256 - (div >> 8); int tpf = div & 0xFF; msPerTick = 1000.0 / (fps * Math.Max(1, tpf)); }
                else msPerTick = 500000 / 1000.0 / Math.Max(1, div);
                long lastTick = 0; double ms = 0;
                foreach (var r in sorted)
                {
                    ms += (r.Tick - lastTick) * msPerTick; lastTick = r.Tick;
                    if (r.Tempo > 0) { if (!smpte) msPerTick = r.Tempo / 1000.0 / Math.Max(1, div); continue; }
                    evs.Add(new Ev { Ms = ms, Msg = r.Msg, Sysex = r.Sysex });
                }
                // cisza z pliku: przed pierwsza nuta zostawiamy najwyzej pol sekundy, a utwor konczy sie
                // na ostatniej nucie (pozniejsze zdarzenia to zwykle tylko ustawienia i reset)
                double first = -1, lastNote = 0;
                foreach (var e in evs)
                {
                    if (e.Sysex != null) continue;
                    int st2 = e.Msg & 0xF0;
                    if (st2 == 0x90 && ((e.Msg >> 16) & 127) > 0 && first < 0) first = e.Ms;
                    if (st2 == 0x90 || st2 == 0x80) lastNote = e.Ms;
                }
                if (first < 0) first = 0;
                double shift = first > 1000 ? first - 500 : 0;
                var kept = new List<Ev>(evs.Count);
                foreach (var e in evs)
                {
                    if (e.Ms > lastNote + 1) continue;
                    var e2 = e; e2.Ms = Math.Max(0, e.Ms - shift); kept.Add(e2);
                }
                song.TrimStart = shift; song.TrimEnd = ms - lastNote;
                song.Events = kept.ToArray();
                song.LengthMs = Math.Max(0, lastNote - shift) + Tail;
                return song;
            }
        }
    }
}
