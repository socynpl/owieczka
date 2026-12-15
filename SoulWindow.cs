// "Dusza" 8/9: okno "Dusza" - historia zycia, wspomnienia, obraz siebie, co mysli o Tobie i innych,
// dziennik, listy, sny oraz rozmowa na zyczenie.
// Projekt: projekt-dusza.md, rozdzialy 6.6 i 6.7.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Windows.Forms;

namespace Owieczka
{
    class SoulWindow : Form
    {
        readonly Life life; readonly IPet pet;
        readonly TabControl tabs = new TabControl();
        readonly CheckBox numbers = new CheckBox { Text = "Pokaż, jak to działa (liczby)", AutoSize = true };
        readonly string[] names = { "Życie", "Wspomnienia", "Ja", "Ty i inni", "Dziennik", "Listy i sny", "Co i dlaczego", "Wypowiedzi" };
        static readonly Dictionary<IPet, SoulWindow> open = new Dictionary<IPet, SoulWindow>();

        public static void Open(Life life, IPet p)
        {
            SoulWindow w;
            if (open.TryGetValue(p, out w) && !w.IsDisposed) { w.Activate(); return; }
            w = new SoulWindow(life, p); open[p] = w; w.Show();
        }

        SoulWindow(Life life, IPet p)
        {
            this.life = life; pet = p;
            var t = life.Of(p);
            Text = "Dusza: " + t.Name + " (" + Life.Kind(p) + ")";
            ClientSize = new Size(600, 640); MinimumSize = new Size(480, 420); StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.5f);
            var top = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 68, Padding = new Padding(6, 6, 6, 0) };
            foreach (var it in Life.AskItems)
            {
                string key = it[0];
                var b = new Button { Text = it[1], AutoSize = true, Margin = new Padding(2) };
                b.Click += (s, e) => { life.AskPet(pet, key); };
                top.Controls.Add(b);
            }
            var bottom = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 36, Padding = new Padding(6, 4, 6, 0) };
            var gender = new Button { Text = "Zmień: on / ona", AutoSize = true };
            gender.Click += (s, e) => { t.Gender = t.Gender == 2 ? 1 : 2; Fill(); };
            var refresh = new Button { Text = "Odśwież", AutoSize = true };
            refresh.Click += (s, e) => Fill();
            numbers.CheckedChanged += (s, e) => Fill();
            bottom.Controls.Add(numbers); bottom.Controls.Add(gender); bottom.Controls.Add(refresh);
            tabs.Dock = DockStyle.Fill;
            foreach (var n in names)
            {
                var page = new TabPage(n);
                page.Controls.Add(new TextBox { Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Dock = DockStyle.Fill, BackColor = Color.FromArgb(252, 250, 244), BorderStyle = BorderStyle.None, Font = new Font("Segoe UI", 10f) });
                tabs.TabPages.Add(page);
            }
            var inbox = new FlowLayoutPanel { Dock=DockStyle.Top, AutoSize=true, WrapContents=true };
            var letters = new ComboBox { DropDownStyle=ComboBoxStyle.DropDownList, Width=220 };
            var mark = new Button { Text="Oznacz jako przeczytany", AutoSize=true };
            var unread = new List<Note2>();
            Action update = () => {
                letters.Items.Clear(); unread.Clear();
                if (pet.Alive)
                    foreach (var n in life.Unread(pet)) {
                        unread.Add(n);
                        letters.Items.Add(n.When.ToString("dd.MM HH:mm")+"  "+new string(n.Text.Take(28).ToArray()));
                    }
                mark.Enabled=unread.Count>0 && Life.SoulOn && !life.ProfileBlocked;
                if (unread.Count>0) letters.SelectedIndex=0;
            };
            mark.Click += (s,e) => {
                int i=letters.SelectedIndex;
                if(i>=0 && pet.Alive) { life.MarkLetter(life.MindOf(pet),unread[i]); Fill(); update(); }
            };
            inbox.Controls.Add(letters); inbox.Controls.Add(mark);
            tabs.TabPages[5].Controls.Add(inbox);
            tabs.SelectedIndexChanged += (s,e) => { if(tabs.SelectedIndex==5) { Fill(); update(); } };
            refresh.Click += (s,e) => update();
            Controls.Add(tabs); Controls.Add(top); Controls.Add(bottom);
            Fill();
        }

        void Fill()
        {
            if (!pet.Alive) { Close(); return; }
            for (int i = 0; i < names.Length; i++)
            {
                var tb = (TextBox)tabs.TabPages[i].Controls[0];
                tb.Text = life.SoulText(pet, i, numbers.Checked);
                tb.SelectionStart = 0; tb.SelectionLength = 0;
            }
        }
    }

    partial class Life
    {
        internal IEnumerable<Note2> Unread(IPet p)
        {
            return MindOf(p).Letters.Where(n=>!n.Read).OrderByDescending(n=>n.When);
        }
        internal bool MarkLetter(Mind m, Note2 n)
        {
            if (!SoulOn || !soulStarted || ProfileBlocked || n.Read || !m.Letters.Contains(n)) return false;
            n.Read=true;
            if (SoulSave()) return true;
            n.Read=false;
            return false;
        }
        static string Bar10(double v) { int n = Math.Max(0, Math.Min(10, (int)Math.Round(v * 10))); return new string('█', n) + new string('░', 10 - n); }
        static string SourceText(Mind m, Episode e)
        {
            bool f = m.T.Gender == 2;
            if (e.Source == "ja") return f ? "przeżyłam" : "przeżyłem";
            if (e.Source == "widz") return f ? "widziałam" : "widziałem";
            if (e.Source.StartsWith("slysz:")) return "słyszane od: " + e.Source.Substring(6);
            if (e.Source == "wniosek") return "mój wniosek";
            if (e.Source == "dawno") return "z dawnych czasów";
            return e.Source;
        }
        static readonly string[] traitNames = { "Energia", "Towarzyskość", "Odwaga", "Psotność", "Ciekawość", "Łakomstwo" };

        public string SoulText(IPet p, int tab, bool num)
        {
            var m = MindOf(p); var t = m.T;
            var sb = new StringBuilder();
            Action<string> L = s => sb.Append(s).Append("\r\n");
            bool fem = t.Gender == 2;
            switch (tab)
            {
                case 0:
                    L("Historia życia: " + t.Name + ", " + (fem ? "ona" : "on") + ", z nami od " + t.Adopted);
                    L("");
                    foreach (var e in m.Auto.OrderBy(x => x.When))
                    {
                        if (e.Chapter) { L(e.When.ToString("yyyy-MM") + "  —  rozdział: " + e.Extra.Split(':')[0]); continue; }
                        string note = e.Extra == "pierwszy raz" || e.Extra == "to mnie zmieniło" ? "  (" + e.Extra + ")" : e.Type == "marzenie" && e.Extra != "" ? ": " + e.Extra : "";
                        L(e.When.ToString("d MMM yyyy") + "  —  " + Cap(PhraseOf(m, e)) + note);
                    }
                    if (m.Cores.Count > 0)
                    {
                        L(""); L("Wspomnienia, które mnie zmieniły:");
                        foreach (var c in m.Cores) L("  • " + c.When.ToString("d MMM yyyy") + ": " + Cap(Resolve(m, c.Text, null)) + (num ? "  [" + c.Trait + " " + c.Delta.ToString("+0.00;-0.00", IC) + "]" : ""));
                    }
                    if (m.Keepsake != "") { L(""); L("Pamiątka: " + KeepsakeNom(m.Keepsake)); }
                    break;
                case 1:
                {
                    var list = m.Epi.Where(x => !x.Misty).OrderByDescending(x => Strength(x)).Take(18).ToList();
                    L("Najsilniejsze wspomnienia (pamięta " + m.Epi.Count(x => !x.Misty) + ", mgliście " + m.Epi.Count(x => x.Misty) + "):");
                    L("");
                    foreach (var e in list)
                    {
                        string txt = e.Type == "wniosek" ? Resolve(m, e.Extra, null) : PhraseOf(m, e);
                        L(WhenText(e.When) + ": " + Cap(txt));
                        L("      " + SourceText(m, e) + (e.Emotion >= 0 ? ", " + Mind.EmoNames[e.Emotion] : "") + (e.Tag.Contains("~") ? "" : "")
                          + (num ? "   siła " + Strength(e).ToString("0.00", IC) + ", ważność " + e.Importance.ToString("0.00", IC) + ", przywołań " + Math.Max(0, e.Recalls) : ""));
                    }
                    var misty = m.Epi.Where(x => x.Misty).OrderByDescending(x => x.When).Take(4).ToList();
                    if (misty.Count > 0) { L(""); L("Mgliste:"); foreach (var e in misty) L("  " + WhenText(e.When) + " coś się stało " + (e.Where == "" ? "gdzieś tutaj" : e.Where) + ", ale już nie pamiętam co."); }
                    break;
                }
                case 2:
                {
                    double[] tr = { t.Energy, t.Social, t.Brave, t.Playful, t.Curious, t.Greedy };
                    L("Mowa: poziom " + StageToLevel(Stage(m)) + " z " + Levels + " (" + StageName(Stage(m)) + (m.SpeechLock > 0 ? ", zablokowany w sterowniku zwierzaków" : "") + "), głos: " + VoiceNames[Math.Max(0, m.Voice)] + (num ? " " + (m.Variant == 0 ? "A" : "B") + ", wypowiedzi: " + m.Said : ""));
                    L("");
                    L("Co myślę o sobie            a jak jest naprawdę");
                    for (int i = 0; i < 6; i++) L((traitNames[i] + "               ").Substring(0, 14) + Bar10(m.Self[i]) + "   " + Bar10(tr[i]) + (num ? "   " + m.Self[i].ToString("0.00", IC) + " / " + tr[i].ToString("0.00", IC) : ""));
                    L("");
                    L("Co jest dla mnie ważne: " + string.Join(", ", m.Values));
                    L("Czego się boję: " + (m.Fears.Count == 0 ? "niczego" : string.Join(", ", m.Fears.ToArray())));
                    L("Marzenie: " + (m.Dream == "" ? "szukam nowego" : DreamText(m.Dream)) + (m.DreamsDone.Count > 0 ? "   (spełnione: " + string.Join(", ", m.DreamsDone.Select(d => DreamText(d)).ToArray()) + ")" : ""));
                    if (m.Role != "") L("Moje miejsce w stadzie: " + Resolve(m, RoleText(m.Role), null));
                    L("");
                    L("Ciało dzisiaj:");
                    L("  stres:        " + (num ? m.Stress.ToString("0.00", IC) : BodyWord(m.Stress, "spokój", "lekkie napięcie", "duże napięcie")));
                    L("  ciepło więzi: " + (num ? m.Warmth.ToString("0.00", IC) : BodyWord(m.Warmth, "chłodno", "ciepło", "bardzo ciepło")));
                    L("  wigor:        " + (num ? m.Vigor.ToString("0.00", IC) : BodyWord(m.Vigor, "bez sił", "w normie", "pełnia sił")));
                    L("  skupienie:    " + (num ? m.Focus.ToString("0.00", IC) : BodyWord(m.Focus, "rozkojarzenie", "w normie", "pełne skupienie")));
                    L("  cierpienie:   " + (num ? m.Suffer.ToString("0.00", IC) : BodyWord(m.Suffer, "nie cierpię", "jest mi ciężko", "bardzo cierpię")));
                    int te = m.TopEmo;
                    L("  teraz czuję:  " + (te < 0 ? "nic szczególnego" : Mind.EmoNames[te]));
                    if (m.Ways.Count > 0)
                    {
                        L(""); L("Moje sposoby:");
                        foreach (var kv in m.Ways) { var b = kv.Value.OrderByDescending(x => x.Value).First(); L("  na " + NeedAcc(kv.Key) + ": " + WayText(b.Key) + (num ? "  (" + b.Value.ToString("0", IC) + " razy)" : "")); }
                    }
                    if (m.Rituals.Count > 0) L("Rytuały: " + string.Join(", ", m.Rituals.Select(r => RitualText(r.Substring(4))).ToArray()));
                    if (m.Goals.Count > 0) { L(""); L("Co mam do zrobienia: " + string.Join("; ", m.Goals.Select(g => GoalText(m, g)).ToArray())); }
                    break;
                }
                case 3:
                {
                    L("Co myślę o Tobie:");
                    L("  zaufanie: " + (num ? m.Trust.ToString("0.00", IC) : BodyWord(m.Trust, "jeszcze Ci nie ufam", "ufam Ci", "ufam Ci całkowicie")));
                    if (m.Style != "") L("  więź: " + (m.Style == "ufny" ? "spokojna i ufna" : m.Style == "lękowy" ? "mocna, ale boję się rozstań" : "trzymam dystans, ale pamiętam"));
                    int usual = UsualHour();
                    if (usual >= 0) L("  zwykle widzimy się " + (num ? "około " + usual + ":00" : usual < 12 ? "rano" : usual < 18 ? "po południu" : "wieczorem"));
                    if (num) L("  głaskań: " + m.Petted + (m.Asked > 0 ? ",  prośby: " + m.Asked + ", spełnione: " + m.Helped : "") + (m.Rough > 0 ? ",  ostre traktowanie: " + m.Rough : ""));
                    else L("  " + (m.Petted > 20 ? "często mnie głaszczesz" : m.Petted > 0 ? "czasem mnie głaszczesz" : "jeszcze się poznajemy") + (m.Rough > 2 ? ", czasem bywa szorstko" : ""));
                    foreach (var e in m.Epi.Where(x => x.Type == "wniosek" && x.Who == "Ty" && !x.Misty)) L("  • " + Cap(Resolve(m, e.Extra, null)));
                    if (m.Answers.Count > 0) { L(""); L("Twoje odpowiedzi, które pamiętam:"); foreach (var kv in m.Answers) L("  " + Resolve(m, QuestionTitle(kv.Key), null) + "  →  " + kv.Value); }
                    if (WatchApps && UserTopics.Count > 0) { L(""); L("Rzeczy z Twojego ekranu, które mnie zaciekawiły: " + string.Join(", ", UserTopics.Where(x => x.Key != "poczta" && x.Key != "zakupy" && x.Key != "smutne" && x.Key != "zdrowie").OrderByDescending(x => x.Value).Take(5).Select(x => TopicAbout(x.Key)).ToArray())); }
                    L(""); L("Co myślę o innych:");
                    bool any = false;
                    foreach (var o in soulAll)
                    {
                        if (o == p) continue;
                        string on = Of(o).Name; double a = Affinity(p, o);
                        Dictionary<string, double> op; m.Opin.TryGetValue(on, out op);
                        string ops = op == null ? "" : string.Join(", ", op.Where(x => x.Value >= 1).OrderByDescending(x => x.Value).Take(3).Select(x => x.Key).ToArray());
                        if (Math.Abs(a) < 0.1 && ops == "") continue;
                        any = true;
                        L("  " + on + ": " + (a > 0.6 ? Resolve(m, "<przyjaciel|przyjaciółka>", on) : a > 0.25 ? "lubię" : a > -0.2 ? Resolve(m, "<znajomy|znajoma>", on) : "nie przepadam") + (ops != "" ? "  (" + ops + ")" : "") + (num ? "  [" + a.ToString("0.00", IC) + "]" : ""));
                    }
                    if (!any) L("  jeszcze nikogo dobrze nie znam");
                    foreach (var e in m.Epi.Where(x => x.Type == "wniosek" && x.Who != "Ty" && x.Who != t.Name && !x.Misty)) L("  • " + Cap(Resolve(m, e.Extra, null)));
                    var arch = Archived();
                    if (arch.Count > 0) { L(""); L("Ci, którzy odeszli (można ich przywrócić z menu „Dusza” w ustawieniach): " + string.Join(", ", arch.ToArray())); }
                    break;
                }
                case 4:
                    if (m.Diary.Count == 0) L("Dziennik jest jeszcze pusty. Pierwszy wpis pojawi się po pierwszym śnie po pełnym dniu.");
                    foreach (var n in m.Diary.OrderByDescending(x => x.When)) { L(n.When.ToString("dddd, d MMMM yyyy")); L(n.Text); L(""); }
                    break;
                case 6: Explain(m,L,num); break;
                case 7: WypowiedziText(p, L); break;
            case 5:
                    L("Listy:");
                    if (m.Letters.Count == 0) L("  (żadnego jeszcze nie napisano)");
                    foreach (var n in m.Letters.OrderByDescending(x => x.When)) { L("  " + n.When.ToString("d MMM yyyy, HH:mm") + (n.Read ? "" : "  (nieprzeczytany)")); L("  " + n.Text.Replace("\r\n", "\r\n  ")); L(""); }
                    L(""); L("Sny:");
                    if (m.Dreams.Count == 0) L("  (jeszcze nic się nie przyśniło)");
                    foreach (var n in m.Dreams.OrderByDescending(x => x.When).Take(30)) L("  " + n.When.ToString("d MMM") + ": " + n.Text);
                    break;
            }
            return sb.ToString();
        }

        static string RoleText(string r)
        {
            switch (r)
            {
                case "opiekun": return "[opiekun|opiekunka]";
                case "psotnik": return "[psotnik|psotnica]";
                case "samotnik": return "[samotnik|samotniczka]";
                case "przywódca": return "[przywódca|przywódczyni]";
                default: return r;
            }
        }
        static string KeepsakeNom(string k)
        {
            if (k.StartsWith("ten ")) return k.Substring(4);
            if (k.StartsWith("tę łupinkę")) return "łupinka" + k.Substring(10);
            if (k.StartsWith("tę pamiątkę")) return "pamiątka" + k.Substring(11);
            if (k.StartsWith("tę ")) return k.Substring(3);
            return k;
        }
        static string NeedAcc(string need)
        {
            switch (need) { case "nuda": return "nudę"; case "glod": case "głód": return "głód"; default: return need; }
        }
        static string QuestionTitle(string key)
        {
            switch (key)
            {
                case "snieg": return "Lubisz śnieg?"; case "praca": return "Dużo dziś pracy?"; case "odwazny": return "Czy jestem odważn[y|a]?";
                case "mysli": return "Myślisz o mnie czasem?"; case "smutek": return "Czy Tobie też bywa smutno?"; case "zapomnisz": return "Lubisz do nas zaglądać?"; case "sen": return "Śni Ci się coś czasem?"; case "wolisz": return "Wolisz dzień czy noc?"; case "zmeczenie": return "Masz dziś siłę?"; case "muzyka": return "Lubisz, kiedy gra muzyka?"; case "dobry": return "Czy jestem dobr[ym przyjacielem|ą przyjaciółką]?"; case "boli": return "Posiedzisz ze mną?"; case "ekran": return "To, co czytasz, jest ciekawe?"; case "krawedz": return "Co jest za krawędzią ekranu?"; case "ulubieniec": return "Kogo lubisz najbardziej?";
                default: return key;
            }
        }
    }
}
