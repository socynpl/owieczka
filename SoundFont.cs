// Wlasny syntezator SoundFont (SF2): program sam sklada dzwiek z probek pliku .sf2 (np. GeneralUser GS),
// tak jak robi to VLC (FluidSynth). Obsluguje banki brzmien GS, perkusje, obwiednie, filtr, vibrato,
// modulatory z pliku, sustain, pitch bend i pogłos. Dzwiek idzie na karte przez waveOut.

using System;
using System.Collections.Generic;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace Owieczka
{
    // ------------------------------------------------------------------ plik SF2
    class SoundFont
    {
        public short[] Data;
        public string Name = "";

        public class Sample { public string Name; public int Start, End, LoopStart, LoopEnd, Rate, Pitch, Correction; }
        public class Mod { public int Src, Dst, AmtSrc, Trans, Amount; }
        public class Zone
        {
            public int KeyLo = 0, KeyHi = 127, VelLo = 0, VelHi = 127, Index = -1;
            public short[] Gen = new short[61];
            public bool[] Has = new bool[61];
            public List<Mod> Mods = new List<Mod>();
            public bool Fits(int key, int vel) { return key >= KeyLo && key <= KeyHi && vel >= VelLo && vel <= VelHi; }
        }
        public class Instrument { public string Name; public Zone Global; public List<Zone> Zones = new List<Zone>(); }
        public class Preset { public string Name; public int Bank, Program; public Zone Global; public List<Zone> Zones = new List<Zone>(); }

        public List<Sample> Samples = new List<Sample>();
        public List<Instrument> Instruments = new List<Instrument>();
        public Dictionary<int, Preset> Presets = new Dictionary<int, Preset>();

        public Preset Find(int bank, int program)
        {
            Preset p;
            return Presets.TryGetValue(bank * 128 + program, out p) ? p : null;
        }

        static string Str(byte[] d, int o, int n)
        {
            int e = o; while (e < o + n && d[e] != 0) e++;
            return Encoding.GetEncoding(1252).GetString(d, o, e - o).Trim();
        }

        public static SoundFont Load(string path)
        {
            byte[] d = File.ReadAllBytes(path);
            if (d.Length < 12 || Encoding.ASCII.GetString(d, 0, 4) != "RIFF" || Encoding.ASCII.GetString(d, 8, 4) != "sfbk") throw new Exception("to nie jest plik SoundFont");
            var sf = new SoundFont();
            var chunks = new Dictionary<string, int[]>();      // nazwa -> {poczatek danych, dlugosc}
            int i = 12;
            while (i + 8 <= d.Length)
            {
                string id = Encoding.ASCII.GetString(d, i, 4);
                int len = BitConverter.ToInt32(d, i + 4);
                if (id == "LIST")
                {
                    int j = i + 12, end = Math.Min(d.Length, i + 8 + len);
                    while (j + 8 <= end)
                    {
                        string sid = Encoding.ASCII.GetString(d, j, 4);
                        int sl = BitConverter.ToInt32(d, j + 4);
                        chunks[sid] = new[] { j + 8, sl };
                        if (sid == "INAM") sf.Name = Str(d, j + 8, sl);
                        j += 8 + sl + (sl & 1);
                    }
                }
                i += 8 + len + (len & 1);
            }
            foreach (var need in new[] { "smpl", "phdr", "pbag", "pmod", "pgen", "inst", "ibag", "imod", "igen", "shdr" })
                if (!chunks.ContainsKey(need)) throw new Exception("brak czesci " + need + " w pliku SoundFont");

            var sm = chunks["smpl"];
            sf.Data = new short[sm[1] / 2 + 64];
            Buffer.BlockCopy(d, sm[0], sf.Data, 0, sm[1] & ~1);

            var sh = chunks["shdr"];
            for (int r = 0; r + 1 < sh[1] / 46; r++)
            {
                int o = sh[0] + r * 46;
                sf.Samples.Add(new Sample
                {
                    Name = Str(d, o, 20),
                    Start = BitConverter.ToInt32(d, o + 20), End = BitConverter.ToInt32(d, o + 24),
                    LoopStart = BitConverter.ToInt32(d, o + 28), LoopEnd = BitConverter.ToInt32(d, o + 32),
                    Rate = Math.Max(1, BitConverter.ToInt32(d, o + 36)), Pitch = d[o + 40], Correction = (sbyte)d[o + 41]
                });
            }

            // wspolne czytanie stref (bag -> gen/mod) dla presetow i instrumentow
            Func<int, int, int[], int[], int[], int, List<Zone>> readZones = (bagFrom, bagTo, bag, gen, mod, indexGen) =>
            {
                var list = new List<Zone>();
                for (int b = bagFrom; b < bagTo; b++)
                {
                    int bo = bag[0] + b * 4;
                    int g0 = BitConverter.ToUInt16(d, bo), g1 = BitConverter.ToUInt16(d, bo + 4);
                    int m0 = BitConverter.ToUInt16(d, bo + 2), m1 = BitConverter.ToUInt16(d, bo + 6);
                    var z = new Zone();
                    for (int g = g0; g < g1; g++)
                    {
                        int go = gen[0] + g * 4;
                        if (go + 4 > gen[0] + gen[1]) break;
                        int op = BitConverter.ToUInt16(d, go);
                        short amt = BitConverter.ToInt16(d, go + 2);
                        if (op == 43) { z.KeyLo = d[go + 2]; z.KeyHi = d[go + 3]; }
                        else if (op == 44) { z.VelLo = d[go + 2]; z.VelHi = d[go + 3]; }
                        else if (op == indexGen) z.Index = BitConverter.ToUInt16(d, go + 2);
                        else if (op < 61) { z.Gen[op] = amt; z.Has[op] = true; }
                    }
                    for (int m = m0; m < m1; m++)
                    {
                        int mo = mod[0] + m * 10;
                        if (mo + 10 > mod[0] + mod[1]) break;
                        z.Mods.Add(new Mod { Src = BitConverter.ToUInt16(d, mo), Dst = BitConverter.ToUInt16(d, mo + 2), Amount = BitConverter.ToInt16(d, mo + 4), AmtSrc = BitConverter.ToUInt16(d, mo + 6), Trans = BitConverter.ToUInt16(d, mo + 8) });
                    }
                    list.Add(z);
                }
                return list;
            };

            var ih = chunks["inst"];
            int ni = ih[1] / 22;
            for (int r = 0; r + 1 < ni; r++)
            {
                int o = ih[0] + r * 22;
                var ins = new Instrument { Name = Str(d, o, 20) };
                var zs = readZones(BitConverter.ToUInt16(d, o + 20), BitConverter.ToUInt16(d, o + 42), chunks["ibag"], chunks["igen"], chunks["imod"], 53);
                for (int k = 0; k < zs.Count; k++)
                {
                    if (zs[k].Index < 0) { if (k == 0) ins.Global = zs[k]; continue; }
                    if (zs[k].Index < sf.Samples.Count) ins.Zones.Add(zs[k]);
                }
                sf.Instruments.Add(ins);
            }

            var ph = chunks["phdr"];
            int np = ph[1] / 38;
            for (int r = 0; r + 1 < np; r++)
            {
                int o = ph[0] + r * 38;
                var p = new Preset { Name = Str(d, o, 20), Program = BitConverter.ToUInt16(d, o + 20), Bank = BitConverter.ToUInt16(d, o + 22) };
                var zs = readZones(BitConverter.ToUInt16(d, o + 24), BitConverter.ToUInt16(d, o + 38 + 24), chunks["pbag"], chunks["pgen"], chunks["pmod"], 41);
                for (int k = 0; k < zs.Count; k++)
                {
                    if (zs[k].Index < 0) { if (k == 0) p.Global = zs[k]; continue; }
                    if (zs[k].Index < sf.Instruments.Count) p.Zones.Add(zs[k]);
                }
                int key = p.Bank * 128 + p.Program;
                if (!sf.Presets.ContainsKey(key)) sf.Presets[key] = p;
            }
            return sf;
        }
    }

    // ------------------------------------------------------------------ syntezator
    class Synth
    {
        public const int SR = 44100;
        const int Block = 64;                 // co tyle probek przeliczamy obwiednie, filtr i wysokosc
        const int MaxVoices = 256;          // jak polifonia w VLC

        readonly SoundFont sf;
        readonly Channel[] ch = new Channel[16];
        readonly List<Voice> voices = new List<Voice>();
        readonly Reverb reverb = new Reverb();
        readonly Chorus chorus = new Chorus();
        readonly float[] revIn = new float[Block], choIn = new float[Block];
        long noteCounter;
        public int PeakVoices;
        public float Gain = 0.68f;          // dobrane tak, by glosnosc byla jak w VLC (wzmocnienie 0,5)

        static readonly SoundFont.Mod[] DefaultMods =
        {
            new SoundFont.Mod { Src = 0x0502, Dst = 48, Amount = 960 },                     // sila uderzenia -> glosnosc
            new SoundFont.Mod { Src = 0x0102, Dst = 8, Amount = -2400, AmtSrc = 0x0C02 },  // sila uderzenia -> barwa (filtr)
            new SoundFont.Mod { Src = 0x0081, Dst = 6, Amount = 50 },                       // kolko modulacji -> vibrato
            new SoundFont.Mod { Src = 0x000D, Dst = 6, Amount = 50 },                       // nacisk -> vibrato
            new SoundFont.Mod { Src = 0x0587, Dst = 48, Amount = 960 },                     // CC7 glosnosc
            new SoundFont.Mod { Src = 0x028A, Dst = 17, Amount = 1000 },                    // CC10 panorama
            new SoundFont.Mod { Src = 0x058B, Dst = 48, Amount = 960 },                     // CC11 ekspresja
            new SoundFont.Mod { Src = 0x00DB, Dst = 16, Amount = 200 },                     // CC91 poglos
            new SoundFont.Mod { Src = 0x00DD, Dst = 15, Amount = 200 },                     // CC93 chorus
        };

        class Channel
        {
            public int Program, Bank, Bend = 8192, RpnMsb = 127, RpnLsb = 127, Pressure;
            public bool Drum, Sustain;
            public double BendRange = 2;
            public int[] CC = new int[128];
            public void Reset(int n)
            {
                Program = 0; Bank = 0; Bend = 8192; RpnMsb = RpnLsb = 127; Pressure = 0; Sustain = false; BendRange = 2;
                Drum = n == 9;
                Array.Clear(CC, 0, 128);
                CC[7] = 100; CC[10] = 64; CC[11] = 127; CC[91] = 40;
            }
        }

        // tryb brzmienia: 0 = normalnie (SoundFont), 1 = pozytywka, 2 = stary komputer (jednoglosowy brzeczyk)
        public int Mode;
        readonly List<int> held = new List<int>();        // [brzeczyk] trzymane nuty: kanal*128+klawisz
        double beepPhase;
        float beepAmp;
        public int MelodyChannel = -1;                    // [brzeczyk] kanal z melodia (wybierany przy wczytaniu utworu)
        long melodyQuiet = long.MaxValue / 2;             // ile probek melodia milczy

        public Synth(SoundFont sf)
        {
            this.sf = sf;
            for (int i = 0; i < 16; i++) { ch[i] = new Channel(); ch[i].Reset(i); }
        }

        public int ActiveVoices { get { return voices.Count; } }

        public void Reset()
        {
            voices.Clear(); held.Clear();
            for (int i = 0; i < 16; i++) ch[i].Reset(i);
            reverb.Clear();
            chorus.Clear();
        }

        public void AllNotesOff(bool hard)
        {
            held.Clear();
            if (hard) { voices.Clear(); return; }
            foreach (var v in voices) v.Release(true);
        }

        // ---------------- komunikaty MIDI
        public void Short(int msg)
        {
            int st = msg & 0xF0, c = msg & 15, d1 = (msg >> 8) & 127, d2 = (msg >> 16) & 127;
            var C = ch[c];
            switch (st)
            {
                case 0x80: NoteOff(c, d1); break;
                case 0x90: if (d2 == 0) NoteOff(c, d1); else NoteOn(c, d1, d2); break;
                case 0xC0: C.Program = d1; break;
                case 0xD0: C.Pressure = d1; break;
                case 0xE0: C.Bend = d1 | (d2 << 7); break;
                case 0xB0:
                    C.CC[d1] = d2;
                    switch (d1)
                    {
                        case 0: if (!C.Drum) C.Bank = d2; break;
                        case 6: if (C.RpnMsb == 0 && C.RpnLsb == 0) C.BendRange = d2 + C.CC[38] / 100.0; break;
                        case 38: if (C.RpnMsb == 0 && C.RpnLsb == 0) C.BendRange = C.CC[6] + d2 / 100.0; break;
                        case 64:
                            C.Sustain = d2 >= 64;
                            if (!C.Sustain) foreach (var v in voices) if (v.Ch == c && v.Held) { v.Held = false; v.Release(false); }
                            break;
                        case 98: case 99: C.RpnMsb = C.RpnLsb = 127; break;     // NRPN - wpisy danych pomijamy
                        case 100: C.RpnLsb = d2; break;
                        case 101: C.RpnMsb = d2; break;
                        case 120: voices.RemoveAll(v => v.Ch == c); held.RemoveAll(h => h >> 7 == c); break;
                        case 121:
                            C.Bend = 8192; C.Pressure = 0; C.Sustain = false; C.CC[1] = 0; C.CC[11] = 127; C.CC[64] = 0; C.RpnMsb = C.RpnLsb = 127;
                            foreach (var v in voices) if (v.Ch == c && v.Held) { v.Held = false; v.Release(false); }
                            break;
                        case 123: case 124: case 125: case 126: case 127:
                            held.RemoveAll(h => h >> 7 == c);
                            foreach (var v in voices) if (v.Ch == c) { v.Held = false; v.Release(false); }
                            break;
                    }
                    break;
            }
        }

        public void SysEx(byte[] s)
        {
            int o = s.Length > 0 && s[0] == 0xF0 ? 1 : 0;
            if (s.Length >= o + 4 && s[o] == 0x7E && s[o + 2] == 0x09 && (s[o + 3] == 0x01 || s[o + 3] == 0x03)) { ResetControllers(); return; }   // GM reset
            if (s.Length >= o + 8 && s[o] == 0x41 && s[o + 2] == 0x42 && s[o + 3] == 0x12)
            {
                int a1 = s[o + 4], a2 = s[o + 5], a3 = s[o + 6], val = s[o + 7];
                if (a1 == 0x40 && a2 == 0x00 && a3 == 0x7F) { ResetControllers(); return; }                                   // GS reset
                if (a1 == 0x40 && (a2 & 0xF0) == 0x10 && a3 == 0x15)                                                           // GS: kanal jako perkusja
                {
                    int part = a2 & 15, c = part == 0 ? 9 : part <= 9 ? part - 1 : part;
                    ch[c].Drum = val != 0;
                }
            }
        }

        void ResetControllers()
        {
            voices.Clear(); held.Clear();
            for (int i = 0; i < 16; i++) ch[i].Reset(i);
        }

        void NoteOff(int c, int key)
        {
            held.Remove(c * 128 + key);
            foreach (var v in voices)
                if (v.Ch == c && v.Key == key && !v.Released && !v.Held)
                {
                    if (ch[c].Sustain) v.Held = true; else v.Release(false);
                }
        }

        void NoteOn(int c, int key, int vel)
        {
            var C = ch[c];
            if (Mode == 2)
            {
                // stary komputer: bez perkusji, pamietamy tylko ktore nuty sa wcisniete
                if (C.Drum) return;
                held.Remove(c * 128 + key); held.Add(c * 128 + key);
                return;
            }
            if (sf == null) return;
            int pitchKey = key;
            SoundFont.Preset p;
            if (Mode == 1)
            {
                // pozytywka: wszystko gra grzebien pozytywki (GM 11), wysoko; bez perkusji i basu
                if (C.Drum || (C.Program >= 32 && C.Program <= 39)) return;
                p = sf.Find(0, 10);
                while (pitchKey < 60) pitchKey += 12;
                while (pitchKey > 108) pitchKey -= 12;
            }
            else if (C.Drum)
            {
                p = sf.Find(128, C.Program) ?? sf.Find(128, 0);
            }
            else
            {
                p = sf.Find(C.Bank, C.Program) ?? sf.Find(0, C.Program) ?? sf.Find(0, 0);      // brak wariantu GS -> podstawowe brzmienie
            }
            if (p == null) return;
            // ta sama nuta na tym kanale - poprzednia wybrzmiewa
            foreach (var v in voices) if (v.Ch == c && v.Key == key && !v.Released) { v.Held = false; v.Release(false); }

            long id = ++noteCounter;
            var started = new List<Voice>();
            foreach (var pz in p.Zones)
            {
                if (!pz.Fits(pitchKey, vel)) continue;
                if (p.Global != null && !p.Global.Fits(pitchKey, vel)) continue;
                var ins = sf.Instruments[pz.Index];
                foreach (var iz in ins.Zones)
                {
                    if (!iz.Fits(pitchKey, vel)) continue;
                    if (ins.Global != null && !ins.Global.Fits(pitchKey, vel)) continue;
                    var v = MakeVoice(c, pitchKey, vel, p, pz, ins, iz);
                    if (v == null) continue;
                    v.Key = key;
                    v.NoteId = id;
                    started.Add(v);
                }
            }
            // klasa wykluczajaca (np. hi-hat otwarty/zamkniety): nowa nuta ucisza poprzednie z tej klasy
            foreach (var nv in started)
                if (nv.Exclusive != 0)
                    foreach (var v in voices) if (v.Ch == c && v.Exclusive == nv.Exclusive && v.NoteId != id) v.Kill();
            foreach (var nv in started)
            {
                while (voices.Count >= (Mode == 1 ? 40 : MaxVoices)) Steal();      // pozytywka: dlugie wybrzmienia, wystarczy 40 glosow
                voices.Add(nv);
            }
            if (voices.Count > PeakVoices) PeakVoices = voices.Count;
        }

        void Steal()
        {
            Voice worst = null; double score = double.MaxValue;
            foreach (var v in voices)
            {
                double s = v.Level + (v.Released ? 0 : 10) + v.NoteId * 1e-9;
                if (s < score) { score = s; worst = v; }
            }
            if (worst != null) voices.Remove(worst);
        }

        static bool SameMod(SoundFont.Mod a, SoundFont.Mod b) { return a.Src == b.Src && a.Dst == b.Dst && a.AmtSrc == b.AmtSrc && a.Trans == b.Trans; }

        static void AddMods(List<SoundFont.Mod> into, List<SoundFont.Mod> from, bool replace)
        {
            foreach (var m in from)
            {
                int k = replace ? into.FindIndex(x => SameMod(x, m)) : -1;
                if (k >= 0) into[k] = m; else into.Add(m);
            }
        }

        Voice MakeVoice(int c, int key, int vel, SoundFont.Preset p, SoundFont.Zone pz, SoundFont.Instrument ins, SoundFont.Zone iz)
        {
            var g = new int[61];
            g[8] = 13500; g[21] = g[23] = g[25] = g[26] = g[27] = g[28] = g[30] = -12000;
            g[33] = g[34] = g[35] = g[36] = g[38] = -12000;
            g[56] = 100; g[58] = -1; g[46] = -1; g[47] = -1;
            for (int k = 0; k < 61; k++)
            {
                if (ins.Global != null && ins.Global.Has[k]) g[k] = ins.Global.Gen[k];
                if (iz.Has[k]) g[k] = iz.Gen[k];
            }
            // preset dodaje swoje wartosci (bez adresow probek, klawisza, trybu petli itp.)
            for (int k = 0; k < 61; k++)
            {
                if (k <= 4 || k == 12 || k == 45 || k == 46 || k == 47 || k == 50 || k == 54 || k == 57 || k == 58) continue;
                int add = pz.Has[k] ? pz.Gen[k] : (p.Global != null && p.Global.Has[k] ? p.Global.Gen[k] : 0);
                g[k] += add;
            }
            // modulatory: domyslne, potem instrumentu (zastepuja identyczne), potem presetu (dodawane)
            var mods = new List<SoundFont.Mod>(DefaultMods);
            if (ins.Global != null) AddMods(mods, ins.Global.Mods, true);
            AddMods(mods, iz.Mods, true);
            var pmods = new List<SoundFont.Mod>();
            if (p.Global != null) AddMods(pmods, p.Global.Mods, true);
            AddMods(pmods, pz.Mods, true);
            mods.AddRange(pmods);

            var s = sf.Samples[iz.Index];
            var v = new Voice();
            v.Ch = c; v.Key = key; v.Vel = g[47] >= 0 ? g[47] : vel; v.G = g; v.Mods = mods.ToArray();
            v.Data = sf.Data;
            v.Start = s.Start + g[0] + 32768 * g[4];
            v.End = s.End + g[1] + 32768 * g[12];
            v.LoopStart = s.LoopStart + g[2] + 32768 * g[45];
            v.LoopEnd = s.LoopEnd + g[3] + 32768 * g[50];
            v.Start = Math.Max(0, Math.Min(sf.Data.Length - 8, v.Start));
            v.End = Math.Max(v.Start + 1, Math.Min(sf.Data.Length - 8, v.End));
            v.LoopMode = g[54] & 3;
            if (v.LoopEnd <= v.LoopStart + 2 || v.LoopStart < v.Start || v.LoopEnd > v.End) v.LoopMode = 0;
            v.Exclusive = g[57];
            int root = g[58] >= 0 ? g[58] : s.Pitch;
            int pk = g[46] >= 0 ? g[46] : key;
            v.BaseCents = (pk - root) * g[56] + g[51] * 100.0 + g[52] + s.Correction;
            v.RateRatio = s.Rate / (double)SR;
            v.Pos = v.Start;
            v.Owner = this;
            v.Init();
            return v;
        }

        // wartosc zrodla modulatora 0..1 (albo -1..1), wg specyfikacji SF2
        internal double Source(int src, Voice v)
        {
            int idx = src & 127;
            double x;
            var C = ch[v.Ch];
            if ((src & 0x80) != 0) x = C.CC[idx] / 128.0;
            else
            {
                switch (idx)
                {
                    case 0: return 1;
                    case 2: x = v.Vel / 128.0; break;
                    case 3: x = v.Key / 128.0; break;
                    case 10: x = 0; break;
                    case 13: x = C.Pressure / 128.0; break;
                    case 14: x = C.Bend / 16384.0; break;
                    case 16: x = C.BendRange / 128.0; break;
                    default: return 0;
                }
            }
            if ((src & 0x100) != 0) x = 1 - x;
            bool bip = (src & 0x200) != 0;
            int type = (src >> 10) & 63;
            if (!bip) return Curve(type, x);
            double y = 2 * x - 1;
            if (type == 0) return y;
            if (type == 3) return y >= 0 ? 1 : -1;
            return y >= 0 ? Curve(type, y) : -Curve(type, -y);
        }

        static double Concave(double x) { if (x <= 0) return 0; if (x >= 1) return 1; return Math.Min(1, -(20.0 / 96.0) * Math.Log10((1 - x) * (1 - x))); }

        static double Curve(int type, double x)
        {
            switch (type)
            {
                case 1: return Concave(x);
                case 2: return 1 - Concave(1 - x);
                case 3: return x >= 0.5 ? 1 : 0;
                default: return x;
            }
        }

        internal double BendCents(int c) { var C = ch[c]; return (C.Bend - 8192) / 8192.0 * C.BendRange * 100; }

        // ---------------- renderowanie (n musi byc wielokrotnoscia Block)
        public void Render(float[] L, float[] R, int offset, int n)
        {
            if (Mode == 2) Beeper(L, R, offset, n);
            else for (int b = 0; b < n; b += Block)
            {
                Array.Clear(revIn, 0, Block); Array.Clear(choIn, 0, Block);
                for (int k = voices.Count - 1; k >= 0; k--)
                {
                    var v = voices[k];
                    if (!v.Render(L, R, offset + b, Block, revIn, choIn)) voices.RemoveAt(k);
                }
                chorus.Process(choIn, L, R, offset + b, Block);
                reverb.Process(revIn, L, R, offset + b, Block);
            }
            // ogranicznik: przy glosnych aranzacjach plynnie scisza (szybko w dol, powoli w gore), zeby nie trzeszczalo
            for (int b = 0; b < n; b += Block)
            {
                float peak = 0;
                for (int i = offset + b; i < offset + b + Block; i++) { float x = Math.Abs(L[i]); if (x > peak) peak = x; x = Math.Abs(R[i]); if (x > peak) peak = x; }
                float target = peak * Gain > 0.8f ? 0.8f / (peak * Gain) : 1f;
                float next = target < limit ? target : limit + (target - limit) * 0.004f;
                float step = (next - limit) / Block, g = limit;
                for (int i = offset + b; i < offset + b + Block; i++) { g += step; L[i] = Soft(L[i] * Gain * g); R[i] = Soft(R[i] * Gain * g); }
                limit = next;
            }
        }
        float limit = 1f;

        // stary komputer: jeden glosniczek, fala prostokatna; gra melodie, a gdy ta dluzej milczy - najwyzsza inna nute
        void Beeper(float[] L, float[] R, int offset, int n)
        {
            int best = -1, bk = -1;
            foreach (int h in held) { int k = h & 127; if (h >> 7 == MelodyChannel && k > bk) { bk = k; best = h; } }
            if (best >= 0) melodyQuiet = 0; else melodyQuiet += n;
            if (best < 0 && (MelodyChannel < 0 || melodyQuiet > SR * 3 / 2))
                foreach (int h in held) { int k = h & 127; if (k > bk) { bk = k; best = h; } }
            float target = best < 0 ? 0f : 0.1f;
            double inc = 0;
            if (best >= 0) inc = 440.0 * Math.Pow(2, (bk - 69 + BendCents(best >> 7) / 100.0) / 12.0) / SR;
            for (int i = offset; i < offset + n; i++)
            {
                beepAmp += (target - beepAmp) * 0.02f;      // bez trzaskow przy wlaczaniu/wylaczaniu
                if (inc > 0) { beepPhase += inc; if (beepPhase >= 1) beepPhase -= 1; }
                float s = (beepPhase < 0.5 ? 1f : -1f) * beepAmp;
                L[i] += s; R[i] += s;
            }
        }

        static float Soft(float x)
        {
            float a = x < 0 ? -x : x;
            if (a <= 0.85f) return x;
            float y = 0.85f + 0.15f * (float)Math.Tanh((a - 0.85f) / 0.15f);
            return x < 0 ? -y : y;
        }

        // ------------------------------------------------------------------ glos (jedna probka grana dla jednej nuty)
        internal class Voice
        {
            public Synth Owner;
            public int Ch, Key, Vel, Exclusive, LoopMode;
            public long NoteId;
            public int[] G;
            public SoundFont.Mod[] Mods;
            public short[] Data;
            public int Start, End, LoopStart, LoopEnd;
            public double Pos, BaseCents, RateRatio;
            public bool Released, Held;
            public double Level;              // przyblizona glosnosc (do podbierania glosow)

            readonly double[] mod = new double[61];
            // obwiednia glosnosci
            int vStage; double vTime, vDelay, vAttack, vHold, vDecay, vSustainCb, vRelease, vCb, vLin = 0;
            // obwiednia modulacji
            int mStage; double mTime, mDelay, mAttack, mHold, mDecay, mSustain, mRelease, mVal, mRelFrom;
            // LFO
            double modLfoPhase, vibLfoPhase, modLfoDelay, vibLfoDelay, modLfoInc, vibLfoInc, age;
            // filtr
            double fx1, fx2, fy1, fy2, b0 = 1, b1, b2, a1, a2;
            bool filterOn;
            float ampPrev, panLPrev, panRPrev;
            bool first = true;

            static double Tc(double tc) { return tc <= -12000 ? 0 : Math.Pow(2, tc / 1200.0) * SR; }      // timecents -> probki

            void ComputeMods()
            {
                Array.Clear(mod, 0, 61);
                foreach (var m in Mods)
                {
                    if (m.Dst >= 61 || (m.Dst & 0x8000) != 0) continue;
                    double val = m.Amount * Owner.Source(m.Src, this);
                    if (m.AmtSrc != 0) val *= Owner.Source(m.AmtSrc, this);
                    if (m.Trans == 2) val = Math.Abs(val);
                    mod[m.Dst] += val;
                }
            }

            double E(int gen) { return G[gen] + mod[gen]; }

            public void Init()
            {
                ComputeMods();
                vDelay = Tc(E(33)); vAttack = Tc(E(34));
                vHold = Tc(E(35) + G[39] * (60 - Key)); vDecay = Tc(E(36) + G[40] * (60 - Key));
                vSustainCb = 0.96 * Math.Max(0, Math.Min(1000, E(37)));      // skala jak w FluidSynth (960 cB = cisza)
                mDelay = Tc(E(25)); mAttack = Tc(E(26));
                mHold = Tc(E(27) + G[31] * (60 - Key)); mDecay = Tc(E(28) + G[32] * (60 - Key));
                mSustain = 1 - Math.Max(0, Math.Min(1000, E(29))) / 1000.0;
                modLfoDelay = Tc(E(21)); vibLfoDelay = Tc(E(23));
                modLfoInc = 8.176 * Math.Pow(2, E(22) / 1200.0) / SR;
                vibLfoInc = 8.176 * Math.Pow(2, E(24) / 1200.0) / SR;
                vStage = 0; mStage = 0; vCb = 0;
            }

            public void Release(bool quick)
            {
                if (Released) return;
                Released = true;
                ComputeMods();
                vRelease = quick ? 0.03 * SR : Math.Max(0.004 * SR, Tc(E(38)));
                mRelease = Math.Max(0.004 * SR, Tc(E(30)));
                if (vStage <= 1) { vCb = vLin <= 0.00001 ? 1000 : -200 * Math.Log10(vLin); }
                vStage = 5; vTime = 0;
                mRelFrom = mVal; mStage = 5; mTime = 0;
            }

            public void Kill()
            {
                if (vStage <= 1) vCb = vLin <= 0.00001 ? 1000 : -200 * Math.Log10(vLin);
                Released = true; vStage = 5; vRelease = 0.005 * SR;
            }

            // obwiednie za n probek; zwraca false gdy glos wybrzmial
            bool Envelopes(int n)
            {
                // glosnosc
                switch (vStage)
                {
                    case 0: vTime += n; vLin = 0; if (vTime >= vDelay) { vStage = 1; vTime = 0; } break;
                    case 1: vTime += n; vLin = vAttack <= 0 ? 1 : Math.Min(1, vTime / vAttack); if (vTime >= vAttack) { vStage = 2; vTime = 0; vLin = 1; vCb = 0; } break;
                    case 2: vTime += n; vCb = 0; if (vTime >= vHold) { vStage = 3; vTime = 0; } break;
                    case 3:
                        vCb += vDecay <= 0 ? 1440 : 960.0 * n / vDecay;
                        if (vCb >= vSustainCb) { vCb = vSustainCb; vStage = 4; }
                        break;
                    case 4: vCb = vSustainCb; break;
                    case 5: vCb += vRelease <= 0 ? 1000 : 960.0 * n / vRelease; break;
                }
                if (vStage >= 3 && vCb >= 960) return false;            // -96 dB: cisza
                // modulacja
                switch (mStage)
                {
                    case 0: mTime += n; mVal = 0; if (mTime >= mDelay) { mStage = 1; mTime = 0; } break;
                    case 1: mTime += n; mVal = mAttack <= 0 ? 1 : Math.Min(1, mTime / mAttack); if (mTime >= mAttack) { mStage = 2; mTime = 0; } break;
                    case 2: mTime += n; mVal = 1; if (mTime >= mHold) { mStage = 3; mTime = 0; } break;
                    case 3: mVal -= mDecay <= 0 ? 1 : (double)n / mDecay; if (mVal <= mSustain) { mVal = mSustain; mStage = 4; } break;
                    case 4: mVal = mSustain; break;
                    case 5: mVal -= mRelease <= 0 ? 1 : mRelFrom * n / mRelease; if (mVal < 0) mVal = 0; break;
                }
                return true;
            }

            static double Tri(double ph) { ph -= Math.Floor(ph); return ph < 0.25 ? 4 * ph : ph < 0.75 ? 2 - 4 * ph : 4 * ph - 4; }

            int Wrap(int i)
            {
                if (LoopMode == 1 || (LoopMode == 3 && !Released))
                {
                    int len = LoopEnd - LoopStart;
                    while (i >= LoopEnd) i -= len;
                }
                return i;
            }

            public bool Render(float[] L, float[] R, int off, int n, float[] rev, float[] cho)
            {
                ComputeMods();
                if (!Envelopes(n)) return false;
                age += n;
                double modLfo = age < modLfoDelay ? 0 : Tri(modLfoPhase += modLfoInc * n);
                double vibLfo = age < vibLfoDelay ? 0 : Tri(vibLfoPhase += vibLfoInc * n);

                // glosnosc (centybele): 0.4 jak w syntezatorach E-mu/FluidSynth dla tlumienia z pliku
                double cb = G[48] * 0.4 + mod[48] - modLfo * E(13);       // tremolo: znak jak w FluidSynth
                double amp = Math.Pow(10, -(cb + (vStage <= 1 ? 0 : vCb)) / 200.0) * (vStage <= 1 ? vLin : 1);
                if (vStage == 0) amp = 0;
                Level = amp;
                double pan = Math.Max(-500, Math.Min(500, E(17)));
                double pa = (pan + 500) / 1000.0 * Math.PI / 2;
                float pl = (float)Math.Cos(pa), pr = (float)Math.Sin(pa);
                float a1f = (float)amp;
                if (first) { ampPrev = 0; panLPrev = pl; panRPrev = pr; first = false; }

                // wysokosc
                double cents = BaseCents + Owner.BendCents(Ch) + mVal * E(7) + vibLfo * E(6) + modLfo * E(5);
                double inc = RateRatio * Math.Pow(2, cents / 1200.0);

                // filtr dolnoprzepustowy
                double fc = E(8) + mVal * E(11) + modLfo * E(10);
                double qdb = Math.Max(0, E(9)) / 10.0;
                if (fc >= 13490 && qdb <= 0.01) filterOn = false;
                else
                {
                    filterOn = true;
                    double hz = 8.176 * Math.Pow(2, Math.Min(13500, Math.Max(1500, fc)) / 1200.0);
                    hz = Math.Min(hz, SR * 0.45);
                    double q = Math.Pow(10, (qdb - 3.01) / 20.0);
                    double w = 2 * Math.PI * hz / SR, cw = Math.Cos(w), alpha = Math.Sin(w) / (2 * Math.Max(0.3, q));
                    double norm = 1 / (1 + alpha), gainC = 1 / Math.Sqrt(Math.Max(1, q));
                    b0 = (1 - cw) / 2 * norm * gainC; b1 = (1 - cw) * norm * gainC; b2 = b0;
                    a1 = -2 * cw * norm; a2 = (1 - alpha) * norm;
                }
                double send = Math.Max(0, Math.Min(1000, E(16))) / 1000.0;
                float csend = (float)(Math.Max(0, Math.Min(1000, E(15))) / 1000.0);

                var data = Data;
                double pos = Pos;
                bool looping = LoopMode == 1 || (LoopMode == 3 && !Released);
                int loopLen = LoopEnd - LoopStart;
                float ampStep = (a1f - ampPrev) / n, plStep = (pl - panLPrev) / n, prStep = (pr - panRPrev) / n;
                float am = ampPrev, gl = panLPrev, gr = panRPrev;
                for (int i = 0; i < n; i++)
                {
                    if (looping) { while (pos >= LoopEnd) pos -= loopLen; }
                    else if (pos >= End - 1) { Pos = pos; return false; }
                    int ip = (int)pos;
                    double fr = pos - ip;
                    // interpolacja 4-punktowa (Hermite)
                    int i0 = ip - 1 < Start ? ip : ip - 1, i2 = ip + 1, i3 = ip + 2;
                    if (looping) { i2 = Wrap(i2); i3 = Wrap(i3); }
                    double y0 = data[i0], y1 = data[ip], y2 = data[i2], y3 = data[i3];
                    double c1 = 0.5 * (y2 - y0), c2 = y0 - 2.5 * y1 + 2 * y2 - 0.5 * y3, c3 = 0.5 * (y3 - y0) + 1.5 * (y1 - y2);
                    double x = ((c3 * fr + c2) * fr + c1) * fr + y1;
                    x *= 1.0 / 32768;
                    if (filterOn)
                    {
                        double y = b0 * x + b1 * fx1 + b2 * fx2 - a1 * fy1 - a2 * fy2;
                        fx2 = fx1; fx1 = x; fy2 = fy1; fy1 = y; x = y;
                    }
                    float s = (float)x * am;
                    L[off + i] += s * gl; R[off + i] += s * gr;
                    rev[i] += (float)(s * send);
                    cho[i] += s * csend;
                    am += ampStep; gl += plStep; gr += prStep;
                    pos += inc;
                }
                Pos = pos;
                ampPrev = a1f; panLPrev = pl; panRPrev = pr;
                return true;
            }
        }

        // ------------------------------------------------------------------ poglos (Freeverb)
        class Reverb
        {
            static readonly int[] CombT = { 1116, 1188, 1277, 1356, 1422, 1491, 1557, 1617 };
            static readonly int[] AllT = { 556, 441, 341, 225 };
            readonly float[][] combL = new float[8][], combR = new float[8][], allL = new float[4][], allR = new float[4][];
            readonly int[] ciL = new int[8], ciR = new int[8], aiL = new int[4], aiR = new int[4];
            readonly float[] stL = new float[8], stR = new float[8];
            // ustawienia domyslne FluidSynth (VLC): rozmiar 0.2, tlumienie 0, szerokosc 0.5, poziom 0.9
            const float Feedback = 0.2f * 0.28f + 0.7f, Damp = 0f, Wet1 = 0.9f * 3 * 0.9f, Wet2 = 0.9f * 3 * 0.1f;

            public Reverb()
            {
                for (int i = 0; i < 8; i++) { combL[i] = new float[CombT[i]]; combR[i] = new float[CombT[i] + 23]; }
                for (int i = 0; i < 4; i++) { allL[i] = new float[AllT[i]]; allR[i] = new float[AllT[i] + 23]; }
            }

            public void Clear()
            {
                foreach (var a in combL) Array.Clear(a, 0, a.Length);
                foreach (var a in combR) Array.Clear(a, 0, a.Length);
                foreach (var a in allL) Array.Clear(a, 0, a.Length);
                foreach (var a in allR) Array.Clear(a, 0, a.Length);
                Array.Clear(stL, 0, 8); Array.Clear(stR, 0, 8);
            }

            public void Process(float[] input, float[] L, float[] R, int off, int n)
            {
                for (int i = 0; i < n; i++)
                {
                    float inp = input[i] * 0.024f, ol = 0, or = 0;
                    for (int c = 0; c < 8; c++)
                    {
                        var bl = combL[c]; int j = ciL[c]; float y = bl[j];
                        stL[c] = y * (1 - Damp) + stL[c] * Damp; bl[j] = inp + stL[c] * Feedback; ciL[c] = ++j >= bl.Length ? 0 : j; ol += y;
                        var br = combR[c]; j = ciR[c]; y = br[j];
                        stR[c] = y * (1 - Damp) + stR[c] * Damp; br[j] = inp + stR[c] * Feedback; ciR[c] = ++j >= br.Length ? 0 : j; or += y;
                    }
                    for (int a = 0; a < 4; a++)
                    {
                        var bl = allL[a]; int j = aiL[a]; float b = bl[j]; float o2 = -ol + b; bl[j] = ol + b * 0.5f; aiL[a] = ++j >= bl.Length ? 0 : j; ol = o2;
                        var br = allR[a]; j = aiR[a]; b = br[j]; o2 = -or + b; br[j] = or + b * 0.5f; aiR[a] = ++j >= br.Length ? 0 : j; or = o2;
                    }
                    L[off + i] += ol * Wet1 + or * Wet2; R[off + i] += or * Wet1 + ol * Wet2;
                }
            }
        }
    }

    // ------------------------------------------------------------------ chorus (jak domyslny w FluidSynth: 3 glosy, 0.3 Hz, 8 ms)
    class Chorus
    {
        const int Size = 4096;
        readonly float[] buf = new float[Size];
        int w;
        double phase;
        const double Speed = 0.3, DepthMs = 8, BaseMs = 12, Level = 2.0;

        public void Clear() { Array.Clear(buf, 0, Size); }

        public void Process(float[] input, float[] L, float[] R, int off, int n)
        {
            double inc = Speed / Synth.SR;
            for (int i = 0; i < n; i++)
            {
                buf[w] = input[i];
                float l = 0, r = 0;
                for (int v = 0; v < 3; v++)
                {
                    double d = (BaseMs + DepthMs / 2 * (1 + Math.Sin(2 * Math.PI * (phase + v / 3.0)))) * Synth.SR / 1000;
                    double rp = w - d; if (rp < 0) rp += Size;
                    int i0 = (int)rp; double f = rp - i0; int i1 = i0 + 1 >= Size ? 0 : i0 + 1;
                    float s = (float)(buf[i0] * (1 - f) + buf[i1] * f);
                    // jak w FluidSynth: glosy chorusa ida prawie jednakowo na oba kanaly
                    if (v == 0) { l += s; r += s * 0.7f; } else if (v == 1) { l += s * 0.85f; r += s * 0.85f; } else { l += s * 0.7f; r += s; }
                }
                L[off + i] += (float)(l * Level); R[off + i] += (float)(r * Level);
                phase += inc; if (phase >= 1) phase -= 1;
                if (++w >= Size) w = 0;
            }
        }
    }

    // ------------------------------------------------------------------ wyjscie dzwieku (waveOut)
    class WaveOut : IDisposable
    {
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEFORMATEX { public short wFormatTag, nChannels; public int nSamplesPerSec, nAvgBytesPerSec; public short nBlockAlign, wBitsPerSample, cbSize; }
        [StructLayout(LayoutKind.Sequential)]
        struct WAVEHDR { public IntPtr lpData; public int dwBufferLength, dwBytesRecorded; public IntPtr dwUser; public int dwFlags, dwLoops; public IntPtr lpNext, reserved; }

        [DllImport("winmm.dll")] static extern int waveOutOpen(out IntPtr h, int dev, ref WAVEFORMATEX f, IntPtr cb, IntPtr inst, int flags);
        [DllImport("winmm.dll")] static extern int waveOutPrepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutUnprepareHeader(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutWrite(IntPtr h, IntPtr hdr, int size);
        [DllImport("winmm.dll")] static extern int waveOutReset(IntPtr h);
        [DllImport("winmm.dll")] static extern int waveOutClose(IntPtr h);

        public const int Frames = 1024;         // ~23 ms na bufor
        public const int Count = 6;             // ~140 ms w kolejce
        IntPtr h;
        readonly IntPtr[] hdr = new IntPtr[Count], buf = new IntPtr[Count];
        readonly bool[] queued = new bool[Count];
        readonly short[] pcm = new short[Frames * 2];
        static readonly int HdrSize = Marshal.SizeOf(typeof(WAVEHDR));
        static readonly int FlagsOff = (int)Marshal.OffsetOf(typeof(WAVEHDR), "dwFlags");

        public static WaveOut Open()
        {
            var f = new WAVEFORMATEX { wFormatTag = 1, nChannels = 2, nSamplesPerSec = Synth.SR, nAvgBytesPerSec = Synth.SR * 4, nBlockAlign = 4, wBitsPerSample = 16 };
            IntPtr h;
            int err = waveOutOpen(out h, -1, ref f, IntPtr.Zero, IntPtr.Zero, 0);
            if (err != 0) throw new Exception("nie da sie otworzyc karty dzwiekowej (blad " + err + ")");
            var w = new WaveOut { h = h };
            for (int i = 0; i < Count; i++)
            {
                w.buf[i] = Marshal.AllocHGlobal(Frames * 4);
                w.hdr[i] = Marshal.AllocHGlobal(HdrSize);
                var hd = new WAVEHDR { lpData = w.buf[i], dwBufferLength = Frames * 4 };
                Marshal.StructureToPtr(hd, w.hdr[i], false);
                waveOutPrepareHeader(h, w.hdr[i], HdrSize);
            }
            return w;
        }

        bool Done(int i) { return !queued[i] || (Marshal.ReadInt32(hdr[i], FlagsOff) & 1) != 0; }

        public int Free() { for (int i = 0; i < Count; i++) if (Done(i)) return i; return -1; }

        public int Queued { get { int n = 0; for (int i = 0; i < Count; i++) if (!Done(i)) n++; return n; } }

        public void Write(int i, float[] L, float[] R)
        {
            for (int k = 0; k < Frames; k++)
            {
                pcm[2 * k] = (short)Math.Max(-32767, Math.Min(32767, L[k] * 32767));
                pcm[2 * k + 1] = (short)Math.Max(-32767, Math.Min(32767, R[k] * 32767));
            }
            Marshal.Copy(pcm, 0, buf[i], pcm.Length);
            int flags = Marshal.ReadInt32(hdr[i], FlagsOff);
            Marshal.WriteInt32(hdr[i], FlagsOff, flags & ~1);
            queued[i] = true;
            waveOutWrite(h, hdr[i], HdrSize);
        }

        public void Flush() { waveOutReset(h); for (int i = 0; i < Count; i++) queued[i] = false; }

        public void Dispose()
        {
            if (h == IntPtr.Zero) return;
            waveOutReset(h);
            for (int i = 0; i < Count; i++) { waveOutUnprepareHeader(h, hdr[i], HdrSize); Marshal.FreeHGlobal(buf[i]); Marshal.FreeHGlobal(hdr[i]); }
            waveOutClose(h);
            h = IntPtr.Zero;
        }
    }
}
