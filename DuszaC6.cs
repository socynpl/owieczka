using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
partial class Life {
    public static bool OfflineStories=false;
    readonly HashSet<Mind> returned=new HashSet<Mind>();
    internal static int HoursAway(DateTime last,DateTime now,bool enabled){
        if(!enabled || last==DateTime.MinValue || last>=now)return 0;
        return Math.Min(24,(int)(now-last).TotalHours);
    }
    void ResumeOnce(IPet p,Mind m){
        if(!returned.Add(m))return;
        int hours=HoursAway(m.LastSeen,DateTime.Now,OfflineStories);
        if(hours==0)return;
        var t=m.T;
        int naps=Math.Min(8,Math.Max(1,hours/2));
        t.Tired=Math.Max(0,t.Tired-naps*.08);
        string note="Podczas przerwy był czas na drzemkę.";
        if(hours>=3 && t.Playful>.45){
            t.Bored=Math.Max(0,t.Bored-.18);
            note+=" Potem przyszła ochota na zabawę w chowanego.";
            m.Psy.Feel("zabawa po drzemce",.3,SoulNow);
        }
        m.Diary.Add(new Note2{When=SoulNow,Text=note+" (symulacja przerwy)"});
        if (Stage(m)>=3) QueueSay(p,m,hours>=3 && t.Playful>.45 ? "po_drzemce_zabawa" : "po_drzemce",.58,null,null,false);
        m.LastSeen=DateTime.Now;
    }
}
}
