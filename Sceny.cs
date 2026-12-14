// Sceny testowe: od razu ustawiaja sytuacje, zeby ukryty test trwal kilkanascie sekund zamiast kilku minut.
//   Owieczka.exe --ukryty --log --scena <nazwa> --koniec <sekundy>
// Sceny: lozko, woda, miska, dotyk, zaloty, rodzina (para -> chwila we dwoje -> oczekiwanie -> narodziny).
// --koniec N zapisuje pamiec i zamyka program po N sekundach.
// Czas: lozko, woda, miska, dotyk, zaloty - wystarczy --koniec 18; rodzina - --koniec 30 (bocian leci kilka sekund).
using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    partial class Life
    {
        public static readonly string[] SceneNames = { "lozko", "woda", "miska", "dotyk", "zaloty", "rodzina" };

        // ustawia zwierzaka na podlodze w danym miejscu (tylko gdy stoi na ziemi)
        static void Put(IPet p, int cx) { var xp = p as XmlPet; if (xp != null) xp.SnapTo(cx); }

        public void StartScene(string name, List<IPet> all)
        {
            var wa = Screen.PrimaryScreen.WorkingArea;
            int mid = wa.Left + wa.Width / 2;
            var adults = all.Where(p => p.Alive && !Of(p).Baby).ToList();
            Social.Log("scena testowa: " + name + " (zwierzakow: " + all.Count + ")");
            if (adults.Count == 0) { Social.Log("scena: brak zwierzakow"); return; }
            switch (name)
            {
                case "lozko":
                {
                    var bunk = Find<Bunk>() ?? PlaceProp("lozko", mid) as Bunk;
                    var two = adults.Where(p => Lozkowe.Species(p) != null).Take(2).ToList();
                    if (bunk == null || two.Count == 0) { Social.Log("scena: nie da sie postawic lozka"); return; }
                    foreach (var p in two) { Of(p).Tired = 1; Put(p, bunk.BedCX); }
                    bunk.Take(two[0]);
                    if (two.Count > 1) Later(800, () => bunk.Take(two[1]));
                    Later(9000, () => { foreach (var p in two) { Of(p).Tired = 0; p.WakeUp(); } Social.Log("scena: pobudka w lozku"); });
                    break;
                }
                case "woda":
                {
                    var wb = Find<WaterBowl>() ?? PlaceProp("woda", mid) as WaterBowl;
                    if (wb == null) return;
                    int i = 0;
                    foreach (var p in adults) { thirst[p] = 1; Put(p, wb.CX + (i++ % 2 == 0 ? -1 : 1) * (150 + i * 60)); GoTo(p, wb, Environment.TickCount); }
                    break;
                }
                case "miska":
                {
                    var bowl = Find<Bowl>() ?? PlaceProp("miska", mid) as Bowl;
                    if (bowl == null) return;
                    int i = 0;
                    foreach (var p in adults) { Of(p).Hunger = 1; Put(p, bowl.CX + (i++ % 2 == 0 ? -1 : 1) * (150 + i * 60)); GoTo(p, bowl, Environment.TickCount); }
                    break;
                }
                case "dotyk":
                {
                    if (adults.Count < 2) { Social.Log("scena: potrzeba dwoch zwierzakow"); return; }
                    IPet a = adults[0], b = adults[1];
                    Put(a, mid - a.BodyWidth / 3); Put(b, mid + b.BodyWidth / 3);
                    Bond(a, b, 0.8 - Affinity(a, b));
                    for (int i = 0; i < 4; i++) Later(500 + i * 3000, () => { if (a.Alive && b.Alive) Social.Log("scena dotyk: " + Touch(a, b)); });
                    break;
                }
                case "zaloty":
                case "rodzina":
                {
                    // para tego samego gatunku: drugi zwierzak dochodzi, jesli go brakuje
                    var a = adults[0];
                    var b = adults.Skip(1).FirstOrDefault(o => Kind(o) == Kind(a));
                    if (b == null)
                    {
                        if (Host == null) return;
                        Host.SpawnKind(Kind(a));
                        Later(2500, () => StartScene(name, World.Pets()));
                        Social.Log("scena: dodaje drugiego zwierzaka gatunku " + Kind(a));
                        return;
                    }
                    Of(a).Gender = 1; Of(b).Gender = 2; Of(a).Happy = Of(b).Happy = 0.9;
                    Put(a, mid - a.BodyWidth / 3); Put(b, mid + b.BodyWidth / 3);
                    Bond(a, b, 0.95 - Affinity(a, b));
                    Fast = true;                                    // pewne przyjecie zalotow i pewne mlode
                    if (name == "zaloty")
                    {
                        for (int i = 0; i < 3; i++) Later(500 + i * 3000, () => { if (a.Alive && b.Alive && !IsCouple(a, b)) Social.Log("scena zaloty: " + Woo(a, b)); });
                    }
                    else
                    {
                        couples.Add(PairKey(a, b));
                        WaitTestMs = 4000;
                        Moment(a, b);
                    }
                    break;
                }
                default:
                    Social.Log("scena: nie znam sceny \"" + name + "\" (sa: " + string.Join(", ", SceneNames) + ")");
                    break;
            }
        }
    }
}
