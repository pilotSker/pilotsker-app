using System;
using System.Diagnostics;
using System.IO;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace PilotSker
{
    // Windows acilisinda oyun motorunu arka planda (tepsi) baslatan zamanlanmis gorev.
    public static class Startup
    {
        private const string TaskName = "PilotSker Oyun Motoru";

        public static bool Set(bool on, out string message)
        {
            string o;
            if (!on)
            {
                int rcd = Tweaks.Run("schtasks.exe", "/delete /tn \"" + TaskName + "\" /f", out o, 20000);
                message = rcd == 0 ? "Windows açılışında başlatma kapatıldı." : "Görev kaldırılamadı (zaten yok olabilir).";
                return true;
            }
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                string user = WindowsIdentity.GetCurrent().Name;
                string xml =
                    "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n" +
                    "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\n" +
                    "  <Triggers><LogonTrigger><Enabled>true</Enabled><UserId>" + SecurityElement.Escape(user) + "</UserId><Delay>PT30S</Delay></LogonTrigger></Triggers>\n" +
                    "  <Principals><Principal id=\"Author\"><UserId>" + SecurityElement.Escape(user) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\n" +
                    "  <Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><ExecutionTimeLimit>PT0S</ExecutionTimeLimit><Enabled>true</Enabled></Settings>\n" +
                    "  <Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--tray</Arguments></Exec></Actions>\n" +
                    "</Task>\n";
                string tmp = Path.Combine(Path.GetTempPath(), "pilotsker_task.xml");
                File.WriteAllText(tmp, xml, Encoding.Unicode);
                int rc = Tweaks.Run("schtasks.exe", "/create /tn \"" + TaskName + "\" /xml \"" + tmp + "\" /f", out o, 30000);
                try { File.Delete(tmp); } catch { }
                if (rc == 0) { message = "Windows açılışında arka planda başlayacak (30 sn sonra). Programı başka klasöre taşırsan bu anahtarı kapatıp tekrar aç."; return true; }
                message = "Görev oluşturulamadı: " + o.Trim();
                return false;
            }
            catch (Exception ex) { message = "Görev oluşturulamadı: " + ex.Message; return false; }
        }
    }
}
