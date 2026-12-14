// Ikona programu w zasobniku: glowka rysunkowej Beli (installer\owieczka.ico, wkompilowana do programu).
using System.Drawing;
using System.Windows.Forms;

namespace Owieczka
{
    static class AppIcon
    {
        public static Icon Make()
        {
            try
            {
                using (var s = typeof(AppIcon).Assembly.GetManifestResourceStream("owieczka.ico"))
                    if (s != null) return new Icon(s, SystemInformation.SmallIconSize);
            }
            catch (System.Exception) { }
            return SystemIcons.Application;
        }
    }
}
