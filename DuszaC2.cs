using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
partial class Psy {
    public string Options="", Choice="";
    public static bool Same(Episode x,Episode y){
        if(x.EventId!="" || y.EventId!="")return x.EventId==y.EventId;
        return x.When==y.When && x.Who==y.Who && x.Type==y.Type && x.When!=DateTime.MinValue;
    }
}
}
