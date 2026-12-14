using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
class Tie {
    public string Name;
    public double Like=.5, Trust=.5, Respect=.5, Familiar, Balance, Envy;
    static double Unit(double x){return Math.Max(0,Math.Min(1,x));}
    public void Meet(double value,bool actor){
        Familiar=Unit(Familiar+.025);
        Like=Unit(Like+value*(actor?.015:.055));
        Trust=Unit(Trust+value*(actor?.005:.045));
        Respect=Unit(Respect+.025*value);
        Balance=Math.Max(-1,Math.Min(1,Balance*.95+(actor?1:-1)*value*.12));
        Envy=Unit(Envy*.92-Math.Max(0,value)*.06);
    }
    public double Score(){return Like*.35+Trust*.35+Respect*.15+Familiar*.15-Envy*.4-Math.Abs(Balance)*.1;}
    public string Relation(Tie back){
        if(Envy>.25 || Like<.3)return "rywalizacja";
        if(back!=null && Trust>.65 && back.Trust>.65 && Respect>.58 && back.Respect>.58)return "sojusz";
        return Like>.65?"przyjaźń":"znajomość";
    }
}
partial class Psy {
    public Dictionary<string,Tie> Ties=new Dictionary<string,Tie>();
    public string TrickBy="";
    public Tie With(Mind other){
        Tie t;
        if(!Ties.TryGetValue(other.Id,out t))Ties[other.Id]=t=new Tie();
        t.Name=other.T.Name;
        return t;
    }
}
}
