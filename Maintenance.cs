using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Security;
using System.Security.Principal;
using System.Text;

namespace PilotSker
{
    // Zamanlanmis otomatik temizlik: pencere acmadan "PilotSker.exe --autoclean" calistirir.
    public static class Maintenance
    {
        public const string TaskName = "PilotSker Otomatik Temizlik";
        public static string LogFile { get { return Path.Combine(Tweaks.AppDir, "autoclean.log"); } }

        internal static string BuildTaskXml(string freq, string time, string exe, string user, DateTime start)
        {
            string trigger;
            string sb = start.ToString("yyyy-MM-dd") + "T" + time + ":00";
            if (freq == "DAILY") trigger = "<ScheduleByDay><DaysInterval>1</DaysInterval></ScheduleByDay>";
            else if (freq == "WEEKLY") trigger = "<ScheduleByWeek><WeeksInterval>1</WeeksInterval><DaysOfWeek><Sunday /></DaysOfWeek></ScheduleByWeek>";
            else trigger = "<ScheduleByWeek><WeeksInterval>4</WeeksInterval><DaysOfWeek><Sunday /></DaysOfWeek></ScheduleByWeek>";
            return
                "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\n" +
                "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">\n" +
                "  <Triggers><CalendarTrigger><StartBoundary>" + sb + "</StartBoundary><Enabled>true</Enabled>" + trigger + "</CalendarTrigger></Triggers>\n" +
                "  <Principals><Principal id=\"Author\"><UserId>" + SecurityElement.Escape(user) + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>HighestAvailable</RunLevel></Principal></Principals>\n" +
                "  <Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries><StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><StartWhenAvailable>true</StartWhenAvailable><ExecutionTimeLimit>PT1H</ExecutionTimeLimit><Enabled>true</Enabled></Settings>\n" +
                "  <Actions Context=\"Author\"><Exec><Command>" + SecurityElement.Escape(exe) + "</Command><Arguments>--autoclean</Arguments></Exec></Actions>\n" +
                "</Task>\n";
        }

        public static bool SetTask(string freq, string time, out string message)
        {
            string o;
            if (freq == "OFF")
            {
                int rcd = Tweaks.Run("schtasks.exe", "/delete /tn \"" + TaskName + "\" /f", out o, 20000);
                message = "Otomatik temizlik kapatıldı.";
                return true;
            }
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                string user = WindowsIdentity.GetCurrent().Name;
                string xml = BuildTaskXml(freq, time, exe, user, DateTime.Now);
                string tmp = Path.Combine(Path.GetTempPath(), "pilotsker_auto.xml");
                File.WriteAllText(tmp, xml, Encoding.Unicode);
                int rc = Tweaks.Run("schtasks.exe", "/create /tn \"" + TaskName + "\" /xml \"" + tmp + "\" /f", out o, 30000);
                try { File.Delete(tmp); } catch { }
                if (rc == 0) { message = "Otomatik temizlik ayarlandı. Bilgisayar o saatte kapalıysa açılınca ilk fırsatta çalışır."; return true; }
                message = "Görev oluşturulamadı: " + o.Trim();
                return false;
            }
            catch (Exception ex) { message = "Görev oluşturulamadı: " + ex.Message; return false; }
        }

        public static bool TaskExists()
        {
            string o;
            return Tweaks.Run("schtasks.exe", "/query /tn \"" + TaskName + "\"", out o, 15000) == 0;
        }

        // Varsayilan isaretli (guvenli) kategorileri temizler; geri donusum kutusu ve GPU onbellegi haric.
        public static long RunAutoClean()
        {
            long freed = 0;
            try
            {
                foreach (CleanCategory c in Cleaner.Build().Where(x => x.Checked && x.Special != "recycle"))
                {
                    try { freed += Cleaner.Clean(c); } catch { }
                }
            }
            catch { }
            try
            {
                Directory.CreateDirectory(Tweaks.AppDir);
                File.AppendAllText(LogFile, DateTime.Now.ToString("dd.MM.yyyy HH:mm") + "  -  " + Cleaner.FormatSize(freed) + " yer açıldı" + Environment.NewLine);
            }
            catch { }
            return freed;
        }

        public static string LastRun()
        {
            try { if (File.Exists(LogFile)) { string[] l = File.ReadAllLines(LogFile); if (l.Length > 0) return l[l.Length - 1]; } } catch { }
            return null;
        }
    }
}
