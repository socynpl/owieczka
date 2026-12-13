// Swiateczna muzyka w tle: odtwarza po kolei pliki .mid z folderu "muzyka" obok programu
// (systemowy syntezator MIDI przez MCI), w petli.

using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;

namespace Owieczka
{
    static class XmasMusic
    {
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern int mciSendString(string cmd, StringBuilder ret, int retLen, IntPtr cb);
        [DllImport("winmm.dll", CharSet = CharSet.Unicode)]
        static extern bool mciGetErrorString(int err, StringBuilder buf, int len);

        public static bool Playing;
        public static int LengthMs, PositionMs;     // dlugosc biezacego utworu i ile juz zagralo

        static int StatusMs(string what)
        {
            if (!open) return 0;
            var sb = new StringBuilder(32);
            if (mciSendString("status xmas " + what, sb, sb.Capacity, IntPtr.Zero) != 0) return 0;
            int v; return int.TryParse(sb.ToString(), out v) ? v : 0;
        }

        public static string Fmt(int ms) { int s = Math.Max(0, ms) / 1000; return (s / 60) + ":" + (s % 60).ToString("00"); }
        public static int Track;
        static List<string> files = new List<string>();
        static Timer poll;
        static bool open;

        public static string Folder { get { return Path.Combine(Application.StartupPath, "muzyka"); } }

        public static void Scan()
        {
            try
            {
                files = Directory.Exists(Folder)
                    ? Directory.GetFiles(Folder).Where(f => f.EndsWith(".mid", StringComparison.OrdinalIgnoreCase) || f.EndsWith(".midi", StringComparison.OrdinalIgnoreCase))
                        .OrderBy(f => f, StringComparer.OrdinalIgnoreCase).ToList()
                    : new List<string>();
            }
            catch { files = new List<string>(); }
            if (Track >= files.Count) Track = 0;
        }

        public static int Count { get { return files.Count; } }

        public static string Title
        {
            get
            {
                if (files.Count == 0) return "brak plików w folderze „muzyka”";
                string n = Path.GetFileNameWithoutExtension(files[Track]);
                if (n.Length > 3 && char.IsDigit(n[0]) && char.IsDigit(n[1]) && (n[2] == ' ' || n[2] == '-' || n[2] == '_')) n = n.Substring(3);   // "01 Cicha noc"
                return n.Replace('_', ' ').Trim();
            }
        }

        static void Close()
        {
            if (open) { mciSendString("close xmas", null, 0, IntPtr.Zero); open = false; }
            PositionMs = 0;
        }

        static void Start()
        {
            Close();
            if (files.Count == 0) return;
            string f = files[Track];
            // MCI nie radzi sobie z dlugimi sciezkami - gramy kopie z krotkiej sciezki w folderze tymczasowym
            string tmp = Path.Combine(Path.GetTempPath(), "owieczka-muzyka" + (Track % 2) + ".mid");
            try { File.Copy(f, tmp, true); } catch { tmp = f; }
            int err = mciSendString("open \"" + tmp + "\" type sequencer alias xmas", null, 0, IntPtr.Zero);
            if (err != 0)
            {
                var sb = new StringBuilder(256);
                mciGetErrorString(err, sb, sb.Capacity);
                Social.Log("muzyka: nie da sie otworzyc " + Path.GetFileName(f) + ": " + err + " " + sb);
                return;
            }
            open = true;
            mciSendString("set xmas time format milliseconds", null, 0, IntPtr.Zero);
            LengthMs = StatusMs("length");
            PositionMs = 0;
            mciSendString("play xmas", null, 0, IntPtr.Zero);
            Social.Log("muzyka: gra " + Title);
        }

        public static void Set(bool on)
        {
            Scan();
            Playing = on && files.Count > 0;
            if (poll == null)
            {
                poll = new Timer { Interval = 1000 };
                poll.Tick += (s, e) => Check();
            }
            if (Playing) { Start(); poll.Start(); }
            else { poll.Stop(); Close(); }
        }

        public static void Next(int d)
        {
            Scan();
            if (files.Count == 0) return;
            Track = ((Track + d) % files.Count + files.Count) % files.Count;
            if (Playing) Start();
        }

        // utwor sie skonczyl -> nastepny
        static void Check()
        {
            if (!Playing || !open) return;
            var sb = new StringBuilder(64);
            mciSendString("status xmas mode", sb, sb.Capacity, IntPtr.Zero);
            PositionMs = StatusMs("position");
            if (sb.ToString() == "stopped") Next(1);
            if (Lights.Controller != null && !Lights.Controller.IsDisposed) Lights.Controller.Invalidate();
        }

        public static void Shutdown() { Playing = false; if (poll != null) poll.Stop(); Close(); }
    }
}
