using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // Prosby o przedmioty: gdy zwierzakowi czegos brakuje (zimno, glod, pragnienie, senność, brud),
    // a takiej rzeczy nie ma na ekranie, prosi uzytkownika, zeby ja postawil. "Postaw" stawia ja obok.
    partial class Life
    {
        int prosbaNext = Environment.TickCount;                                                         // najblizsza mozliwa prosba (wszystkie zwierzaki)
        readonly Dictionary<string, int> prosbaCd = new Dictionary<string, int>();   // przerwa dla danej rzeczy
        public static bool ProsbyTest;                                          // test: prosby od razu i czesto

        class Prosba { public string Kind, Text; public double Need; }

        List<Prosba> Brakuje(IPet p)
        {
            var t = Of(p); var r = new List<Prosba>();
            double th; thirst.TryGetValue(p, out th);
            if (t.Cold > 0.5 && !HasProp("ognisko")) r.Add(new Prosba { Kind = "ognisko", Need = t.Cold, Text = "Zimno mi… Rozpalisz nam ognisko?" });
            if (t.Hunger > 0.6 && !HasProp("miska")) r.Add(new Prosba { Kind = "miska", Need = t.Hunger, Text = "Burczy mi w brzuchu. Postawisz miskę z jedzeniem?" });
            if (th > 0.6 && !HasProp("woda")) r.Add(new Prosba { Kind = "woda", Need = th, Text = "Chce mi się pić. Postawisz miskę z wodą?" });
            if (t.Tired > 0.75 && !HasProp("lozko") && !HasProp("lozko1") && !HasProp("lozko3") && !HasProp("domek")) r.Add(new Prosba { Kind = "lozko", Need = t.Tired, Text = "Chce mi się spać. Zrobisz nam łóżko?" });
            if (t.Dirty > 0.7 && !HasProp("balia")) r.Add(new Prosba { Kind = "balia", Need = t.Dirty, Text = "Przydałaby się kąpiel. Postawisz balię?" });
            if (t.Cold > 0.6 && p.Sleeping == false && !HasProp("kocyk") && HasProp("ognisko")) r.Add(new Prosba { Kind = "kocyk", Need = t.Cold * 0.8, Text = "Wciąż mi zimno. Dasz mi kocyk?" });
            return r;
        }

        internal static bool AllowRequest(bool soul, int talk, bool quiet, bool full, bool free)
        {
            return soul && talk>0 && !quiet && !full && free;
        }

        void ProsbyTick(List<IPet> all, int now)
        {
            if (all.Count == 0 || now - prosbaNext < 0) return;
            if (Supporting || soulAway || conv.Count!=0 || all.Any(SpeechBubble.Has) ||
                !AllowRequest(SoulOn,Talk,Quiet(),IsFullNow(),GlobalSpeechFree(now))) return;
            prosbaNext = now + (ProsbyTest ? 3000 : 20000);
            Prosba best = null; IPet kto = null;
            foreach (var p in all)
            {
                if (!p.Alive || p.Sleeping || p.Dragged || !p.Free || SpeechBubble.Has(p)) continue;
                foreach (var b in Brakuje(p))
                {
                    int cd; if (prosbaCd.TryGetValue(b.Kind, out cd) && now - cd < 0) continue;
                    if (best == null || b.Need > best.Need) { best = b; kto = p; }
                }
            }
            if (best == null) return;
            if (!ProsbyTest && rnd.Next(100) >= 35) return;                     // nie od razu, gdy tylko czegos brakuje
            string kind = best.Kind; var pet = kto;
            if (HasProp(kind) || IsFullNow()) return;
            MarkGlobalSpeech(now+20000);
            prosbaCd[kind] = now + (ProsbyTest ? 60000 : 30 * 60000);
            prosbaNext = now + (ProsbyTest ? 5000 : 8 * 60000);                  // kolejna prosba (o cos innego) najwczesniej za 8 minut
            pet.FaceTo(Math.Sign(Cursor.Position.X - pet.CX) == 0 ? pet.Facing : Math.Sign(Cursor.Position.X - pet.CX));
            Social.Log("prosba: " + Of(pet).Name + " prosi o: " + kind);
            if (!pet.Play("ask")) pet.Play("wait");
            SpeechBubble.Show(pet, best.Text, false, new[] { "Postaw", "Nie teraz" }, ans =>
            {
                if (!pet.Alive) return;
                if (ans == "Postaw")
                {
                    if (!HasProp(kind))
                    {
                        var scr = Screen.FromPoint(new System.Drawing.Point(pet.CX, Math.Max(0, pet.Feet - 1))).WorkingArea;
                        int side = pet.CX + 120 < scr.Right ? 1 : -1;
                        PlaceProp(kind, pet.CX + side * (60 + pet.BodyWidth / 2));
                        Social.Log("prosba: postawiono " + kind + " dla " + Of(pet).Name);
                    }
                    if (pet.Alive) { Cheer(pet, 0.1); EmoteBubble.Show(pet, "heart"); }
                }
                else if (ans == "Nie teraz") prosbaCd[kind] = Environment.TickCount + (ProsbyTest ? 60000 : 2 * 3600000);   // nie meczy przez 2 godziny
            });
        }
    }
}
