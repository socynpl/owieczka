using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace Owieczka
{
    // Jedna sesja na stado. Nie wchodzi do Mind ani do serializacji Duszy.
    sealed class SupportSession
    {
        public IPet Actor;
        public int Generation, Part = -1;
        public bool Automatic;
        public DateTime Until, NextOffer, OfferEnd, LastOffer, Day, SilentDay, SoftUntil;
        public int Count;
        public readonly int[] Previous = { -1, -1, -1, -1 };
        public readonly int[] LastLine = { -1, -1, -1, -1 };

        public void AfterBreak(DateTime now)
        {
            NextOffer = now.AddSeconds(65);
            OfferEnd = now.AddMinutes(5);
        }
        public bool Due(DateTime now,bool byScreen=false)
        {
            return (byScreen || (now>=NextOffer && now<OfferEnd)) && now.Date!=SilentDay &&
                now>=SoftUntil && (now-LastOffer).TotalHours>=4 && (now.Date!=Day || Count<2);
        }
        public void Offered(DateTime now)
        {
            if (Day!=now.Date) { Day=now.Date; Count=0; }
            Count++; LastOffer=now; OfferEnd=DateTime.MinValue;
        }
        public void End()
        {
            Generation++; Actor=null; Part=-1; Automatic=false; Until=DateTime.MinValue;
        }
        public static int Different(int previous, int length, Random random)
        {
            if (previous<0) return random.Next(length);
            int i=random.Next(length-1);
            return i>=previous ? i+1 : i;
        }
    }

    partial class Life
    {
        public const int DefaultSupportMode=2;
        public static int SupportMode=DefaultSupportMode;
        static int ReadSupportMode(string v) { return v=="0" ? 0 : v=="1" ? 1 : DefaultSupportMode; }
        // 0 wyłączone, 1 ręcznie, 2 po przerwie
        readonly SupportSession care=new SupportSession();
        bool Supporting { get { return care.Actor!=null; } }
        bool Gentle { get { return SupportMode>0 && (Supporting || DateTime.Now<care.SoftUntil); } }
        static bool Urgent(string id)
        {
            return CriticalSpeech(id) || id=="zlosc_na_ciebie" || id=="po_huku";
        }
        static bool CanEnter(bool enabled,int talk,int mode,bool full,bool absent,bool focused,bool auto)
        {
            return enabled && talk>0 && mode>0 && !full && (!auto || (mode==2 && talk>=2 && !absent && !focused));
        }
        static bool BadMoment(Mind m)
        {
            return m.Suffer>.5 || m.Emo[EPain]>.2 || m.Emo[EFear]>.5 || m.T.Hunger>.9 || m.T.Cold>.9;
        }
        Func<bool> supportFull=IsFullNow;
        Func<bool> supportNight=()=>Night;
        Func<int> supportIdle=IdleSeconds;
        Action<IPet,string,string[],Action<string>> supportShow=SpeechBubble.ShowSupport;
        internal static bool IsFullNow()
        {
            IntPtr fg=GetForegroundWindow(); RC r;
            if (fg==IntPtr.Zero || IsShell(fg) || !GetWindowRect(fg,out r)) return false;
            var b=Screen.FromHandle(fg).Bounds;
            return CoversScreen(b,r.L,r.T,r.R,r.B);
        }
        internal static bool CoversScreen(System.Drawing.Rectangle b,int l,int t,int r,int bottom)
        {
            return l<=b.Left && t<=b.Top && r>=b.Right && bottom>=b.Bottom;
        }
        bool Allowed(bool auto)
        {
            return CanEnter(SoulOn,Talk,SupportMode,Fullscreen,soulAway,auto && Quiet(),auto) && !supportFull();
        }
        public void StopSupport()
        {
            var p=care.Actor;
            care.End();
            if (p!=null) SpeechBubble.CloseSupport(p);
        }
        public void ResetSupport()
        {
            StopSupport();
            care.OfferEnd=care.SoftUntil=DateTime.MinValue;
        }
        public void SetSupport(int mode)
        {
            ResetSupport(); SupportMode=mode;
        }
        void SilenceSupport()
        {
            ResetSupport();
            care.SilentDay=DateTime.Today;
            care.SoftUntil=DateTime.Now.AddMinutes(15);
        }
        static int SupportKind(string name)
        {
            if (name.StartsWith("Bela")) return 0;
            if (name.StartsWith("Mruczek")) return 1;
            if (name.StartsWith("Rudka")) return 2;
            if (name.StartsWith("Tuptuś")) return 3;
            return -1;
        }
        string SupportText(Mind m,int group)
        {
            int lvl=StageToLevel(Stage(m));
            if (lvl<2) return null;
            var set=supportLines[group*3+lvl-2];
            int i=SupportSession.Different(care.LastLine[group],set.Length,rnd);
            care.LastLine[group]=i;
            return set[i];
        }
        static bool PlaySupport(IPet p,string move)
        {
            if (!p.Play(move)) return false;
            var xml=p as XmlPet;
            if (xml!=null) xml.Hold(2100);
            return true;
        }

        public ToolStripMenuItem SupportMenu(IPet p)
        {
            var menu=new ToolStripMenuItem("Chwila dla mnie");
            menu.DropDownItems.Add("Rozwesel mnie",null,(s,e)=>BeginSupport(p,"Żart",false));
            menu.DropDownItems.Add("Posiedź ze mną",null,(s,e)=>BeginSupport(p,"Posiedź",false));
            menu.DropDownItems.Add("Mam gorszy dzień",null,(s,e)=>BeginSupport(p,"Wybór",false));
            menu.DropDownItems.Add("Jak się teraz czuję?",null,(s,e)=>BeginSupport(p,"Pytanie",false));
            menu.DropDownItems.Add("Co teraz robię?",null,(s,e)=>BeginSupport(p,"Kontekst",false));
            menu.DropDownItems.Add("Zakończ",null,(s,e)=>ResetSupport());
            menu.DropDownItems.Add("Nie pytaj już dziś",null,(s,e)=>SilenceSupport());
            menu.DropDownOpening+=(s,e)=>{
                for (int i=0;i<5;i++) menu.DropDownItems[i].Enabled=(i!=4 || WatchApps) && SupportMode>0 && SoulOn && Talk>0 &&
                    p.Alive && !p.Sleeping && !p.Dragged && (p==care.Actor || (p.Free && !SpeechBubble.Has(p))) &&
                    conv.Count==0 && !BadMoment(MindOf(p)) && !pending.Any(x=>Urgent(x.Intent)) && (i<2 || Stage(MindOf(p))>=3);
            };
            return menu;
        }
        bool BeginSupport(IPet p,string action,bool auto)
        {
            if (!Allowed(auto) || p==null || !p.Alive || p.Sleeping || p.Dragged || conv.Count!=0 ||
                pending.Any(x=>Urgent(x.Intent)) || (soulAll!=null && soulAll.Any(q=>q!=care.Actor && SpeechBubble.Asking(q)))) return false;
            if (p!=care.Actor && (SpeechBubble.Has(p) || !p.Free)) return false;
            if (BadMoment(MindOf(p))) return false;
            if (Supporting) { if (auto) return false; StopSupport(); }
            if (SpeechBubble.Has(p)) return false;
            care.Actor=p; care.Automatic=auto; care.OfferEnd=DateTime.MinValue;
            HandleSupport(action);
            return Supporting;
        }

        void ShowCare(IPet p,string line,string[] buttons,Action<string> answer)
        {
            supportShow(p,line,buttons,answer);
            if (buttons==null) SpeechBubble.DismissAction(p,StopSupport);
        }

        void HandleSupport(string action)
        {
            if (action=="Cisza") { SilenceSupport(); return; }
            var p=care.Actor;
            if (p==null || action==null || !p.Alive || p.Sleeping || p.Dragged || !Allowed(false))
            { StopSupport(); return; }
            var m=MindOf(p);
            if (BadMoment(m)) { StopSupport(); return; }
            var now=DateTime.Now;
            bool words=Stage(m)>=3;
            if (!words && action!="Żart" && action!="Posiedź") { StopSupport(); return; }
            if (action=="Kontekst" && words)
            {
                string hint=ActivityHint();
                int token=++care.Generation;
                care.Until=now.AddSeconds(27);
                if (hint=="") { ShowCare(p,"Nie mam pewności. Wolę nie zgadywać.",null,null); care.Until=now.AddSeconds(6); return; }
                ShowCare(p,hint,new[]{"Tak","Coś innego","Cisza"},answer=>{
                    if (token!=care.Generation) return;
                    care.Generation++;
                    if (answer=="Coś innego") { context.Offered=true; context.Corrected=true; }
                    if (answer=="Cisza") SilenceSupport(); else StopSupport();
                });
                return;
            }
            string reply=action;
            if (action=="Ciężko" || action=="Bez sił") action="Wybór";
            if (action=="Wybór") care.SoftUntil=now.AddMinutes(15);
            if (words && (action=="Pytanie" || action=="Wybór"))
            {
                bool mood=action=="Pytanie";
                var buttons=mood ? new[]{"Dobrze","Ciężko","Bez sił","Cisza"} : new[]{"Żart","Posiedź","Cisza"};
                int token=++care.Generation;
                care.Until=now.AddSeconds(27);
                string line=reply=="Bez sił" ? "Możemy odpocząć razem. Co wybierasz?" :
                    reply=="Ciężko" ? "Dziękuję, że mi mówisz. Co by Ci teraz pomogło?" : SupportText(m,mood?0:1);
                if (mood && care.Automatic && WatchApps)
                {
                    Activity a=context.Stable(now);
                    string prefix=a==Activity.Errors ? "Może przyda się chwila oddechu. " :
                        a==Activity.Difficult ? "Jestem obok. " :
                        a==Activity.Study ? "Może przerwa w nauce? " :
                        a==Activity.Work || a==Activity.Code || a==Activity.Creative ? "Może mała przerwa? " : "";
                    if (prefix!="") line=prefix+"Jak się teraz czujesz?";
                }
                ShowCare(p,line,buttons,answer=>{
                    if (token!=care.Generation) return;
                    care.Generation++;
                    if (answer!=null) care.Automatic=false;
                    HandleSupport(answer);
                });
                return;
            }
            care.SoftUntil=now.AddMinutes(15);
            care.Until=now.AddSeconds(6);
            int kind=SupportKind(Kind(p));
            if (action=="Żart" && kind>=0)
            {
                int i=SupportSession.Different(care.Previous[kind],3,rnd);
                int part=3*kind+i;
                var show=littleShows[part];
                if (PlaySupport(p,show[0]))
                {
                    care.Previous[kind]=i;
                    if (words)
                    {
                        care.Part=part;
                        care.Until=now.AddMilliseconds(2800+60*show[1].Length);
                        ShowCare(p,show[1],null,null);
                    }
                    return;
                }
            }
            bool happy=action=="Dobrze";
            if (!PlaySupport(p,happy?"wave":"sit_front")) PlaySupport(p,"look");
            if (words) ShowCare(p,SupportText(m,happy?3:2),null,null);
        }

        void SupportTick(List<IPet> all,int now,Func<IPet,bool> busy)
        {
            DateTime stamp=DateTime.Now;
            var p=care.Actor;
            if (p!=null)
            {
                if (!Allowed(false) || (care.Automatic && (SupportMode!=2 || Talk<2 || soulAway ||
                    (WatchApps && ScreenContext.Block(context.Current)))) || !p.Alive || !all.Contains(p) || p.Dragged || p.Sleeping ||
                    busy(p) || BadMoment(MindOf(p)) || pending.Any(x=>Urgent(x.Intent)))
                { StopSupport(); return; }
                if (stamp<care.Until) return;
                if (care.Part>=0 && stamp<care.Until.AddSeconds(3) && Stage(MindOf(p))>=3)
                {
                    string end=littleShows[care.Part][2];
                    care.Part=-1;
                    care.Until=stamp.AddMilliseconds(2800+60*end.Length);
                    ShowCare(p,end,null,null);
                }
                else StopSupport();
                return;
            }
            if (SupportMode!=2 || (WatchApps && (ScreenContext.Block(context.Current) || context.Samples==0 ||
                (stamp-context.Last).TotalSeconds>35)) || !care.Due(stamp,WatchApps && context.Invite(stamp)) ||
                !Allowed(true) || supportNight() || supportIdle()>90 ||
                !GlobalSpeechFree(now) || pending.Count>0 || conv.Count>0 || all.Any(SpeechBubble.Has)) return;
            var lead=all.Where(q=>q.Alive && !q.Sleeping && !q.Dragged && q.Free && !busy(q)
                && Stage(MindOf(q))>=3 && !BadMoment(MindOf(q))).OrderByDescending(q=>MindOf(q).Warmth).FirstOrDefault();
            if (lead!=null && BeginSupport(lead,"Pytanie",true)) { care.Offered(stamp); context.Offered=true; }
        }
    }
}
