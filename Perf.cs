// Pomiar czasu (tylko z --log): ile milisekund zajmuje kazda czesc programu.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Linq;

namespace Owieczka
{
    static class Perf
    {
        static readonly Dictionary<string, long> ticks = new Dictionary<string, long>();
        static readonly Dictionary<string, int> calls = new Dictionary<string, int>();
        static int nextReport = Environment.TickCount + 15000;

        public static long Start() { return Stopwatch.GetTimestamp(); }

        // Krok fizyki w czasie rzeczywistym: ile "nominalnych krokow" (nominalMs) uplynelo od poprzedniego.
        // Timery Windows tykaja co ~15,6 ms, wiec 30/40 ms to w praktyce 31/47 ms - bez tego predkosc
        // spadania zalezalaby od timera. last = 0 oznacza pierwszy krok lotu.
        public static double PhysDt(ref long last, double nominalMs)
        {
            long now = Stopwatch.GetTimestamp();
            double dt = last == 0 ? 1 : (now - last) * 1000.0 / Stopwatch.Frequency / nominalMs;
            last = now;
            return Math.Max(0.25, Math.Min(3, dt));
        }

        public static void Stop(string what, long t0)
        {
            if (Social.LogPath == null) return;
            long d = Stopwatch.GetTimestamp() - t0;
            lock (ticks)
            {
                long v; ticks.TryGetValue(what, out v); ticks[what] = v + d;
                int c; calls.TryGetValue(what, out c); calls[what] = c + 1;
            }
            int now = Environment.TickCount;
            if (now - nextReport < 0) return;
            nextReport = now + 15000;
            string line;
            lock (ticks)
            {
                line = string.Join("  ", ticks.OrderByDescending(kv => kv.Value)
                    .Select(kv => kv.Key + "=" + (kv.Value * 1000 / Stopwatch.Frequency) + "ms/" + calls[kv.Key]));
                ticks.Clear(); calls.Clear();
            }
            Social.Log("PERF 15s: " + line);
        }

        [DllImport("kernel32.dll")] static extern IntPtr GetCurrentThread();
        [DllImport("kernel32.dll")] static extern bool GetThreadTimes(IntPtr h, out long c, out long e, out long k, out long u);

        // czas procesora biezacego watku w ms
        public static long ThreadCpuMs()
        {
            long c, e, k, u;
            GetThreadTimes(GetCurrentThread(), out c, out e, out k, out u);
            return (k + u) / 10000;
        }
    }
}
