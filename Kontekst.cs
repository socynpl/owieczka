using System;
using System.Linq;

namespace Owieczka
{
    // Wykorzystuje istniejący odczyt WatchScreen. Nie przechowuje tytułu ani strony.
    enum Activity { Unknown, Private, Meeting, Sensitive, Difficult, Errors, Code, Work,
                    Study, Music, Film, Game, Food, Shopping, Animals, Reading, Travel, Sport, Creative }
    sealed class ScreenContext
    {
        public Activity Current;
        public DateTime Since, Last;
        public bool Offered, Corrected;
        public int Samples;
        public void Clear()
        {
            Current=Activity.Unknown; Since=Last=DateTime.MinValue; Samples=0; Offered=Corrected=false;
        }
        public void See(Activity a,DateTime now)
        {
            if (Current!=a || now<Last || (now-Last).TotalSeconds>40)
            {
                Current=a; Since=now; Samples=0; Offered=Corrected=false;
            }
            Last=now; Samples++;
        }
        public Activity Stable(DateTime now)
        {
            return !Corrected && Samples>=2 && now>=Last && (now-Last).TotalSeconds<=35 ? Current : Activity.Unknown;
        }
        public static bool Block(Activity a)
        {
            return a==Activity.Private || a==Activity.Meeting || a==Activity.Sensitive ||
                a==Activity.Game || a==Activity.Film;
        }
        public bool Invite(DateTime now)
        {
            if (Offered || Samples<3) return false;
            double seconds=(now-Since).TotalSeconds;
            switch(Stable(now))
            {
                case Activity.Errors: return seconds>=90;
                case Activity.Difficult: return seconds>=120;
                case Activity.Study: return seconds>=1200;
                case Activity.Creative: case Activity.Code: case Activity.Work: return seconds>=1800;
                default: return false;
            }
        }
        public static string Describe(Activity a)
        {
            switch(a)
            {
                case Activity.Errors: return "Może próbujesz rozwiązać problem z kodem?";
                case Activity.Code: return "Chyba zajmujesz się kodem?";
                case Activity.Work: return "Wygląda na pracę nad dokumentem lub zadaniem.";
                case Activity.Study: return "Może uczysz się czegoś nowego?";
                case Activity.Music: return "Może słuchasz muzyki?";
                case Activity.Film: return "Chyba oglądasz coś ciekawego?";
                case Activity.Game: return "Czy to coś związanego z grami?";
                case Activity.Food: return "Może szukasz pomysłu na coś dobrego?";
                case Activity.Shopping: return "Może porównujesz oferty?";
                case Activity.Animals: return "Chyba coś o zwierzakach?";
                case Activity.Reading: return "Może czytasz wiadomości?";
                case Activity.Travel: return "Planujesz podróż?";
                case Activity.Sport: return "Może śledzisz sport?";
                case Activity.Creative: return "Chyba coś tworzysz?";
                default: return "";
            }
        }
    }

    partial class Life
    {
        readonly ScreenContext context=new ScreenContext();
        static bool ContainsAny(string text,params string[] words)
        { return words.Any(w=>text.Contains(w)); }

        static Activity InferActivity(string exe,string cat,string title,string page,string topic)
        {
            string t=" "+title.ToLowerInvariant()+" ";
            string all=t+page.ToLowerInvariant()+" ";
            if (privateMarks.Any(x=>t.Contains(x)) || ContainsAny(all,"hasło","password","pesel","kod blik","gmail","odebrane","wiadomość od","outlook","whatsapp","messenger") ||
                topic=="poczta" || ContainsAny(exe,"outlook","thunderbird","telegram","signal","keepass","bitwarden"))
                return Activity.Private;
            if (ContainsAny(exe,"teams","zoom","slack","discord") || ContainsAny(t,"meet.google","google meet","zoom meeting","spotkanie w","webex","microsoft teams"))
                return Activity.Meeting;
            if (topics.First(x=>x.Key=="zdrowie").Words.Any(w=>all.Contains(w))) return Activity.Sensitive;
            if (topic=="smutne" || SensitivePage(all)) return Activity.Difficult;
            if (cat=="gra") return Activity.Game;
            bool editor=exe=="code" || exe=="devenv" || exe=="rider" || exe=="idea" || exe=="pycharm";
            if ((editor || topic=="programowanie" || ContainsAny(all,"compiler","kompilac","python","debug","stack overflow","github")) &&
                ContainsAny(all,"traceback (","error cs","build failed","compilation failed","syntaxerror","błąd kompilacji","test failed","exception:","niepowodzenie kompilacji"))
                return Activity.Errors;
            if (ContainsAny(t,"wykład","lekcja","kurs ","tutorial","samouczek","ćwiczenia z matematyki") || topic=="nauka") return Activity.Study;
            if (editor || topic=="programowanie") return Activity.Code;
            if (ContainsAny(exe,"photoshop","blender","krita","inkscape","gimp") || ContainsAny(t,"canva","figma","photoshop","blender")) return Activity.Creative;
            if (cat=="film") return Activity.Film;
            if (cat=="praca") return Activity.Work;
            if (exe=="spotify") return Activity.Music;
            switch(topic)
            {
                case "muzyka": return Activity.Music;
                case "filmy": return Activity.Film;
                case "gry": return Activity.Game;
                case "jedzenie": return Activity.Food;
                case "zakupy": return Activity.Shopping;
                case "zwierzeta": return Activity.Animals;
                case "wiadomosci": return Activity.Reading;
                case "podroze": return Activity.Travel;
                case "sport": return Activity.Sport;
                default: return Activity.Unknown;
            }
        }
        string ActivityHint()
        {
            return WatchApps ? ScreenContext.Describe(context.Stable(DateTime.Now)) : "";
        }
    }
}
