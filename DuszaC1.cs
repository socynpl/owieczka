using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
partial class Life {
    public static bool AutoTalk=true;
    readonly object pageLock=new object();
    volatile int pageEpoch;
    public void ClearPage(){
        context.Clear();
        ClearDocument();
    }
    void ClearDocument(){
        lock(pageLock){ pageEpoch++; pageResult=null; scrTopic=""; windowKey=""; }
    }
    internal static bool Focused(bool work,int idle,int duration){
        return idle<8 && duration>(work?30000:180000);
    }
    bool Quiet(){
        return AutoTalk && Focused(WatchApps && appCat=="praca",IdleSeconds(),unchecked(Environment.TickCount-workSince));
    }
}
}
