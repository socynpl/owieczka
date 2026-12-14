using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
class Cause {public string Why; public double Value; public long At;}
partial class Psy {
    public List<Cause> Causes=new List<Cause>();
    public void Feel(string why,double value,DateTime now){
        Causes.RemoveAll(c=>c.Why==why);
        Causes.Insert(0,new Cause{Why=why,Value=value,At=now.Ticks});
        if(Causes.Count>6)Causes.RemoveAt(6);
    }
    public double Mood(DateTime now){
        Causes.RemoveAll(c=>now.Ticks<c.At || now.Ticks-c.At>=TimeSpan.TicksPerHour*3);
        return Math.Tanh(Causes.Sum(c=>c.Value*Math.Exp(-(now.Ticks-c.At)/(double)TimeSpan.TicksPerHour)));
    }
}
}
