// Sprzatanie zabawek: pilka, ktora dlugo lezy nieruszana, i nieuzywany baczek trafiaja do skrzyni na skarby.
// Zwierzak podchodzi, bierze zabawke i odnosi ja do skrzyni; z okna skrzyni mozna ja znow wyjac.

using System;
using System.Collections.Generic;
using System.Linq;

namespace Owieczka
{
    partial class Life
    {
        public static readonly string[] ToyKinds = { "piłka", "bączek" };
        static int BallIdleMs { get { return Fast ? 15000 : 120000; } }
        static int TopIdleMs { get { return Fast ? 30000 : 300000; } }
        const int FetchMs = 30000;

        sealed class Fetch { public Ball Ball; public int Until, StepAt; }
        readonly Dictionary<IPet, Fetch> fetching = new Dictionary<IPet, Fetch>();
        readonly Dictionary<Ball, int> ballStill = new Dictionary<Ball, int>();
        readonly Dictionary<SpinTop, int> topIdle = new Dictionary<SpinTop, int>();
        readonly Dictionary<SpinTop, int> topLastX = new Dictionary<SpinTop, int>();
        readonly HashSet<IPet> tidyTops = new HashSet<IPet>();
        int tidyCd;

        // co sekunde (z WorldTick)
        void ToysTick(List<IPet> all, int now, Func<IPet, bool> busy)
        {
            var chest = Find<Chest>();
            if (chest == null || FootballOn) { fetching.Clear(); ballStill.Clear(); topIdle.Clear(); return; }

            // jak dlugo kazda pilka lezy bez ruchu
            foreach (var b in Ball.All.ToList())
            {
                if (b.IsDisposed) continue;
                if (b.Grounded && !b.Held && b.Speed < 0.5) { if (!ballStill.ContainsKey(b)) ballStill[b] = now; }
                else ballStill.Remove(b);
            }
            foreach (var b in ballStill.Keys.ToList()) if (b.IsDisposed || !Ball.All.Contains(b)) ballStill.Remove(b);

            // jak dlugo kazdy baczek nikogo nie interesuje
            foreach (var o in Prop.All)
            {
                var top = o as SpinTop;
                if (top == null || top.IsDisposed) continue;
                int lx;
                bool moved = topLastX.TryGetValue(top, out lx) && Math.Abs(lx - top.CX) > 2;
                topLastX[top] = top.CX;
                if (top.Spin > 0 || moved || !topIdle.ContainsKey(top)) topIdle[top] = now;
            }
            foreach (var top in topIdle.Keys.ToList()) if (top.IsDisposed) { topIdle.Remove(top); topLastX.Remove(top); }

            if (now - tidyCd < 0) return;
            // pilka lezaca od dawna
            var ball = ballStill.Where(kv => now - kv.Value > BallIdleMs && !fetching.Values.Any(f => f.Ball == kv.Key))
                                .Select(kv => kv.Key).FirstOrDefault();
            if (ball != null)
            {
                var p = FreePet(all, busy, ball.CX);
                if (p != null && !p.Sleeping && Math.Abs(p.Feet - ball.Bottom) < 12 * ScaleK && Math.Abs(p.CX - ball.CX) < 1500)
                {
                    fetching[p] = new Fetch { Ball = ball, Until = now + FetchMs };
                    tidyCd = now + 20000;
                    EmoteBubble.Show(p, "ball");
                    Social.Log("idzie sprzatnac pilke: " + Of(p).Name);
                    return;
                }
            }
            // baczek nieuzywany od dawna
            var idleTop = topIdle.Where(kv => now - kv.Value > TopIdleMs).Select(kv => kv.Key).FirstOrDefault();
            if (idleTop != null)
            {
                var p = FreePet(all, busy, idleTop.CX);
                if (p != null && !p.Sleeping && SameFloor(p, idleTop) && SameFloor(p, chest))
                {
                    tidyTops.Add(p);
                    topIdle[idleTop] = now;
                    GoTo(p, idleTop, now);
                    tidyCd = now + 20000;
                    Social.Log("idzie sprzatnac baczka: " + Of(p).Name);
                }
            }
            foreach (var p in tidyTops.ToList()) if (!errands.ContainsKey(p) || !p.Alive) tidyTops.Remove(p);
        }

        // co tick koordynatora (z Balls): zwierzaki, ktore ida po pilke, by ja odniesc
        void FetchTick(int now)
        {
            if (fetching.Count == 0) return;
            var chest = Find<Chest>();
            foreach (var kv in fetching.ToList())
            {
                var p = kv.Key; var f = kv.Value; var b = f.Ball;
                if (chest == null || !p.Alive || p.Sleeping || p.Dragged || b.IsDisposed || b.Held || now - f.Until > 0 || errands.ContainsKey(p))
                {
                    if (now - f.Until > 0) Social.Log("nie doszedl do pilki: " + Of(p).Name);
                    fetching.Remove(p); continue;
                }
                if (!b.Grounded) continue;                       // ktos ja kopnal - poczeka, az spadnie
                int dx = b.CX - p.CX, sign = Math.Sign(dx);
                if (Math.Abs(dx) <= p.BodyWidth / 2 + b.Radius && Math.Abs(p.Feet - b.Bottom) < 14 * ScaleK)
                {
                    fetching.Remove(p); ballStill.Remove(b);
                    b.Close();
                    if (sign != 0) p.FaceTo(sign);
                    p.Bop(); EmoteBubble.Show(p, "ball");
                    Social.Log("sprzata pilke: " + Of(p).Name);
                    if (SameFloor(p, chest)) { carry[p] = "piłka"; GoTo(p, chest, now); }
                    else Give("piłka", 1);
                    continue;
                }
                if (!p.Free || now - f.StepAt < 0) continue;
                f.StepAt = now + 500;
                if (Math.Abs(dx) > 300) p.RunTowards(sign); else p.WalkTowards(sign);
            }
        }

        // zwierzak doszedl do baczka, ktory mial sprzatnac
        void PutTopAway(IPet p, SpinTop top)
        {
            topIdle.Remove(top); topLastX.Remove(top);
            top.Close();
            p.Bop(); EmoteBubble.Show(p, "star");
            Social.Log("sprzata baczka: " + Of(p).Name);
            var chest = Find<Chest>();
            if (chest != null && SameFloor(p, chest)) { carry[p] = "bączek"; GoTo(p, chest, Environment.TickCount); }
            else Give("bączek", 1);
        }

        // wyjecie zabawki ze skrzyni (okno skrzyni albo znudzony zwierzak)
        public bool TakeToyOut(string kind)
        {
            var chest = Find<Chest>();
            if (chest == null || !Take(kind, 1)) return false;
            if (kind == "piłka")
            {
                if (Ball.All.Count >= MaxBalls) Ball.All[0].Close();
                var b = new Ball(chest.CX, chest.Bottom - 40 * ScaleK, ScaleK);
                b.Start((rnd.Next(2) == 0 ? -1 : 1) * (2 + rnd.NextDouble() * 2) * ScaleK, -3 * ScaleK);
            }
            else PlaceProp("bączek", chest.CX + (rnd.Next(2) == 0 ? -1 : 1) * 45 * ScaleK);
            Dzwieki.Play("skrzynia");
            chest.Flash = 6; chest.Redraw();
            Social.Log("wyjeto ze skrzyni: " + kind);
            return true;
        }
    }
}
