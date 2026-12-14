using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
partial class Psy {
    public List<string> Changes=new List<string>();
    public long Changed, StoryDay;
    public double StartSocial=-1;
    public int Part;
    public string Partner="", Project="";
    public static void Profile(Traits t,Random r){
        var kind=(t.Kind??"").ToLowerInvariant();
        double[] v=kind.Contains("bela")?new[]{.85,.56,.58,.55}:
            kind.Contains("rudka")?new[]{.62,.82,.85,.9}:
            kind.Contains("mruczek")?new[]{.38,.67,.53,.76}:
            kind.Contains("tuptu")?new[]{.48,.28,.42,.64}:null;
        if(v==null)return;
        Func<int,double> get=i=>v[i]+(r.NextDouble()-.5)*.1;
        t.Social=get(0); t.Brave=get(1); t.Playful=get(2); t.Curious=get(3);
    }
    public void Grow(Traits t,double charge,string why,DateTime now){
        if(now.Ticks-Changed<TimeSpan.TicksPerDay)return;
        Changed=now.Ticks;
        double old=t.Social; if(StartSocial<0)StartSocial=old;
        t.Social=Math.Max(Math.Max(0,StartSocial-.15),Math.Min(Math.Min(1,StartSocial+.15),old+.008*Math.Sign(charge)));
        Changes.Insert(0,now.ToString("d MMM")+" • "+why+" • towarzyskość "+old.ToString("P1")+" → "+t.Social.ToString("P1"));
        if(Changes.Count>24)Changes.RemoveAt(24);
    }
}
partial class Life {
    void SharedStory(List<IPet> all,Func<IPet,bool> busy){
        var date=SoulNow.Date;
        foreach(var actor in all){
            var arc=MindOf(actor).Psy;
            if(arc.Partner!="" && date.Ticks-arc.StoryDay>TimeSpan.TicksPerDay*5 && !all.Any(o=>MindOf(o).Id==arc.Partner)){
                arc.Part=0; arc.Partner=arc.Project="";
            }
        }
        var ready=all.Where(o=>o.Alive && !o.Sleeping && !o.Dragged && o.Free && !busy(o)
            && MindOf(o).Psy.StoryDay<date.Ticks).ToList();
        foreach(var p in ready){
            var m=MindOf(p); var ps=m.Psy;
            var peer=ready.Where(o=>o!=p && SameLevel(p,o) && !Sulking(o,p) && !Sulking(p,o)
                && (ps.Partner=="" || ps.Partner==MindOf(o).Id)
                && (MindOf(o).Psy.Partner=="" || MindOf(o).Psy.Partner==m.Id))
                .OrderByDescending(o=>ps.With(MindOf(o)).Score()).FirstOrDefault();
            if(peer==null)continue;
            var n=MindOf(peer);
            string project=ps.Project;
            if(project=="")project=date.Month==12 && HasProp("choinka")?"choinka":
                HasProp("roślina")?"roślina":HasProp("domek")?"domek":"spotkanie";
            int part=ps.Part+1;
            if (Stage(m)>=3 && Math.Abs(p.CX-peer.CX)<230)
                QueueSay(p,m,"plan_"+project+part,.65,"kto",n.T.Name,false);
            foreach(var member in new[]{m,n}){
                var other=member==m?n:m;
                var state=member.Psy;
                state.StoryDay=date.Ticks;state.Part=part%3;
                state.Partner=part==3?"":other.Id;
                state.Project=part==3?"":project;
                string msg=(part==1?"Wspólny plan":part==2?"Wracamy do planu":"Koniec wspólnej opowieści")+" • "+project+" • "+other.T.Name;
                member.Diary.Add(new Note2{When=SoulNow,Text=msg});
                if(part==3)member.Auto.Add(new Episode{Type="rozdzial",Chapter=true,Extra=msg,When=SoulNow,LastRecall=SoulNow,Importance=.7});
                if(project=="choinka")AddGoal(member,"swieta","choinka",.8);
                if(project=="roślina")AddGoal(member,"roslina","",.7);
                if(project=="domek")AddGoal(member,"domek","",.7);
            }
            if(project=="spotkanie" && Math.Abs(p.CX-peer.CX)<180){
                p.FaceTo(Math.Sign(peer.CX-p.CX));peer.FaceTo(Math.Sign(p.CX-peer.CX)); p.Play("wave");peer.Play("nod");
            }
            return;
        }
    }
    void Explain(Mind m,Action<string> line,bool numbers){
        var ps=m.Psy;
        line("Teraz • "+(m.Cur==null?"bez aktywnego celu":GoalText(m,m.Cur)));
        line("Ostatni wybór • "+ps.Choice);
        line("Inne możliwości • "+ps.Options);
        line("Nastrój • "+ps.Mood(SoulNow).ToString("+0.00;-0.00;0"));
        foreach(var c in ps.Causes)line("  "+new DateTime(c.At).ToString("HH:mm")+"  "+c.Why+(numbers?" "+c.Value.ToString("+0.00;-0.00;0"):""));
        line("Relacje z mojej perspektywy");
        foreach(var kv in ps.Ties){
            var other=minds.Values.FirstOrDefault(z=>z.Id==kv.Key);
            Tie back=null;
            if(other!=null)other.Psy.Ties.TryGetValue(m.Id,out back);
            var tie=kv.Value;
            line("  "+tie.Name+" • "+tie.Relation(back));
            if(numbers)line(string.Format("  sympatia {0:P0}, zaufanie {1:P0}, szacunek {2:P0}, znajomość {3:P0}, bilans {4:F2}, zazdrość {5:P0}",tie.Like,tie.Trust,tie.Respect,tie.Familiar,tie.Balance,tie.Envy));
        }
        line("Przekonania");
        if(ps.TrickBy!="")line("  Podobno w domku jest skarb.");
        foreach(var pair in m.Opin)foreach(var op in pair.Value)line("  "+pair.Key+" • "+op.Key+" "+op.Value.ToString("F2"));
        line("Wspólny plan • "+ps.Project);
        line("Ważne wspomnienia");
        foreach(var ep in m.Auto.OrderByDescending(z=>z.When).Take(5))line("  "+ep.When.ToString("d MMM")+" "+(ep.Chapter?ep.Extra:PhraseOf(m,ep)));
        line("Zmiany charakteru");
        foreach(var change in ps.Changes)line("  "+change);
    }
}
}
