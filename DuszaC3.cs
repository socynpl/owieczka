using System;
using System.Collections.Generic;
using System.Linq;
namespace Owieczka {
partial class Psy {
    public static bool Local(Goal g){return g.Kind=="pauza" || g.Kind=="rozrywka";}
}
}
