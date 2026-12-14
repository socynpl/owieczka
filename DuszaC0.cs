using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
class Clock {
    readonly Dictionary<string,int> next=new Dictionary<string,int>();
    public bool Due(string key,int now,int ms) {
        int at;
        if(next.TryGetValue(key,out at) && unchecked(now-at)<0) return false;
        next[key]=unchecked(now+ms);
        return true;
    }
}
partial class Psy {
    public DateTime Asked;
    public Dictionary<string,DateTime> Answers, Used;
    public string Encode(Mind m) {
        Asked=m.LastQuestion;
        Answers=m.AnswerAt;
        Used=m.Used.OrderByDescending(x=>x.Value).Take(100).ToDictionary(x=>x.Key,x=>x.Value);
        return Convert.ToBase64String(System.Text.Encoding.UTF8.GetBytes(
            new System.Web.Script.Serialization.JavaScriptSerializer().Serialize(this)));
    }
    public static void Decode(Mind m,string data) {
        try {
            var p=new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Psy>(
                System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(data)));
            if(p==null || p.Answers==null || p.Used==null)throw new System.IO.InvalidDataException();
            m.Psy=p;
            m.LastQuestion=p.Asked.ToLocalTime();
            foreach(var x in p.Answers)m.AnswerAt[x.Key]=x.Value.ToLocalTime();
            foreach(var x in p.Used)m.Used[x.Key]=x.Value.ToLocalTime();
        } catch(Exception ex){ throw new System.IO.InvalidDataException("Uszkodzony wpis psy",ex); }
    }
}
}
