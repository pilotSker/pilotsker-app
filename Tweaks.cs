using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Management;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PilotSker
{
    public class RegVal { public string Key, Name, Apply, Revert, Type; }

    public class Tweak : INotifyPropertyChanged
    {
        public string Id, Group, Name, Desc;
        public bool Rec, Video, Win11Only, Restart, Explorer, Signout;
        public List<RegVal> Regs = new List<RegVal>();
        private bool _sel;
        public bool Selected { get { return _sel; } set { if (_sel != value) { _sel = value; PropertyChangedEventHandler h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs("Selected")); } } }
        public event PropertyChangedEventHandler PropertyChanged;
    }

    public static class Tweaks
    {
        public static readonly string AppDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PilotSker");
        private const string ClassicKey = @"Software\Classes\CLSID\{86ca1aa0-34aa-4e8b-a509-50c905bae2a2}";
        public static readonly string[] AppxList = new string[] {
            "Clipchamp.Clipchamp", "Microsoft.3DBuilder", "Microsoft.549981C3F5F10", "Microsoft.BingFinance", "Microsoft.BingFoodAndDrink",
            "Microsoft.BingHealthAndFitness", "Microsoft.BingNews", "Microsoft.BingSports", "Microsoft.BingTranslator", "Microsoft.BingTravel",
            "Microsoft.BingWeather", "Microsoft.Windows.AIHub", "Microsoft.PCManager", "Microsoft.Getstarted", "Microsoft.Messaging",
            "Microsoft.Microsoft3DViewer", "Microsoft.MicrosoftJournal", "Microsoft.MicrosoftOfficeHub", "Microsoft.MicrosoftPowerBIForWindows",
            "Microsoft.MicrosoftSolitaireCollection", "Microsoft.MicrosoftStickyNotes", "Microsoft.MixedReality.Portal", "Microsoft.News",
            "Microsoft.Office.OneNote", "Microsoft.Office.Sway", "Microsoft.OneConnect", "Microsoft.Print3D", "Microsoft.PowerAutomateDesktop",
            "Microsoft.SkypeApp", "Microsoft.Todos", "Microsoft.Windows.DevHome", "Microsoft.WindowsAlarms", "Microsoft.WindowsFeedbackHub",
            "Microsoft.WindowsMaps", "Microsoft.WindowsSoundRecorder", "Microsoft.XboxApp", "Microsoft.ZuneVideo", "MicrosoftCorporationII.MicrosoftFamily",
            "MicrosoftCorporationII.QuickAssist", "MicrosoftTeams", "MSTeams", "Microsoft.People", "microsoft.windowscommunicationsapps", "Microsoft.Copilot" };

        // ---------- sistem bilgisi ----------
        public static bool IsWin11()
        {
            try
            {
                object v = Registry.GetValue(@"HKEY_LOCAL_MACHINE\SOFTWARE\Microsoft\Windows NT\CurrentVersion", "CurrentBuildNumber", null);
                int b; if (v != null && int.TryParse(v.ToString(), out b)) return b >= 22000;
            }
            catch { }
            return false;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SYSTEM_POWER_STATUS { public byte AC; public byte BatteryFlag; public byte BatteryLifePercent; public byte Reserved; public int LifeTime; public int FullLifeTime; }
        [DllImport("kernel32.dll")] private static extern bool GetSystemPowerStatus(out SYSTEM_POWER_STATUS s);
        public static bool IsLaptop()
        {
            try { SYSTEM_POWER_STATUS s; if (GetSystemPowerStatus(out s)) return s.BatteryFlag != 128 && s.BatteryFlag != 255; } catch { }
            return false;
        }

        // ---------- yardimcilar ----------
        public static int Run(string file, string args, out string output, int timeoutMs)
        {
            output = "";
            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(file, args);
                psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.WindowStyle = ProcessWindowStyle.Hidden;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                psi.StandardOutputEncoding = Encoding.UTF8;
                using (Process p = Process.Start(psi))
                {
                    string o = p.StandardOutput.ReadToEnd();
                    string e = p.StandardError.ReadToEnd();
                    if (!p.WaitForExit(timeoutMs)) { try { p.Kill(); } catch { } output = "zaman asimi"; return -1; }
                    output = o + e;
                    return p.ExitCode;
                }
            }
            catch (Exception ex) { output = ex.Message; return -2; }
        }

        public static int RunPs(string script, out string output, int timeoutMs)
        {
            string enc = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            return Run("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -EncodedCommand " + enc, out output, timeoutMs);
        }

        public static byte[] HexToBytes(string h)
        {
            byte[] b = new byte[h.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(h.Substring(i * 2, 2), 16);
            return b;
        }

        public static void RegSet(string full, string name, string val, string type)
        {
            int i = full.IndexOf('\\');
            string hive = full.Substring(0, i), sub = full.Substring(i + 1);
            RegistryHive h = hive == "HKLM" ? RegistryHive.LocalMachine : RegistryHive.CurrentUser;
            using (RegistryKey bk = RegistryKey.OpenBaseKey(h, RegistryView.Registry64))
            {
                if (val == null)
                {
                    using (RegistryKey k = bk.OpenSubKey(sub, true)) { if (k != null) k.DeleteValue(name, false); }
                    return;
                }
                using (RegistryKey k = bk.CreateSubKey(sub))
                {
                    if (k == null) throw new Exception("Anahtar açılamadı: " + sub);
                    if (type == "REG_DWORD") k.SetValue(name, int.Parse(val), RegistryValueKind.DWord);
                    else if (type == "REG_BINARY") k.SetValue(name, HexToBytes(val), RegistryValueKind.Binary);
                    else k.SetValue(name, val, RegistryValueKind.String);
                }
            }
        }

        public static string GetUltimateGuidPublic() { return GetUltimateGuid(); }
        private static string GetUltimateGuid()
        {
            string o; string guid = null;
            Run("powercfg", "/list", out o, 15000);
            Regex rx = new Regex("([0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12})");
            foreach (string line in o.Split('\n'))
            {
                if (line.IndexOf("Ultimate", StringComparison.OrdinalIgnoreCase) >= 0 || line.IndexOf("Nihai", StringComparison.OrdinalIgnoreCase) >= 0)
                { Match m = rx.Match(line); if (m.Success) guid = m.Groups[1].Value; }
            }
            if (guid == null)
            {
                Run("powercfg", "-duplicatescheme e9a42b02-d5df-448d-aa00-03f14749eb61", out o, 15000);
                Match m = rx.Match(o); if (m.Success) guid = m.Groups[1].Value;
            }
            return guid;
        }

        [DllImport("user32.dll", CharSet = CharSet.Unicode)] private static extern bool SystemParametersInfo(uint action, uint param, string value, uint flags);
        private static string WallFile { get { return Path.Combine(AppDir, "wallpaper.txt"); } }

        // ---------- uygula ----------
        public static string Apply(Tweak t)
        {
            string note = null, o; int rc;
            if (t.Regs.Count > 0)
            {
                int fail = 0;
                foreach (RegVal r in t.Regs) { try { RegSet(r.Key, r.Name, r.Apply, r.Type); } catch { fail++; } }
                if (fail == t.Regs.Count) throw new Exception("Kayıt defteri değerleri yazılamadı (bu Windows sürümünde korumalı olabilir).");
            }
            switch (t.Id)
            {
                case "power":
                    string g = GetUltimateGuid();
                    if (g == null) throw new Exception("Bu bilgisayarda Nihai Performans planı oluşturulamadı.");
                    rc = Run("powercfg", "/setactive " + g, out o, 15000);
                    if (rc != 0) throw new Exception("Güç planı etkinleştirilemedi.");
                    break;
                case "nosleep":
                    Run("powercfg", "/change monitor-timeout-ac 0", out o, 15000);
                    Run("powercfg", "/change standby-timeout-ac 0", out o, 15000);
                    break;
                case "memcomp":
                    rc = RunPs("Disable-MMAgent -MemoryCompression -ErrorAction Stop", out o, 60000);
                    if (rc != 0) throw new Exception("Bellek sıkıştırma kapatılamadı.");
                    break;
                case "wallpaper":
                    try
                    {
                        object cur = Registry.GetValue(@"HKEY_CURRENT_USER\Control Panel\Desktop", "WallPaper", "");
                        Directory.CreateDirectory(AppDir);
                        if (cur != null && cur.ToString().Length > 0) File.WriteAllText(WallFile, cur.ToString());
                    }
                    catch { }
                    RegSet(@"HKCU\Control Panel\Colors", "Background", "28 28 30", "REG_SZ");
                    SystemParametersInfo(0x0014, 0, "", 3);
                    break;
                case "classic":
                    using (RegistryKey k = Registry.CurrentUser.CreateSubKey(ClassicKey + @"\InprocServer32")) { if (k != null) k.SetValue("", ""); }
                    break;
                case "wsearch":
                    Run("sc.exe", "config WSearch start= disabled", out o, 15000);
                    Run("sc.exe", "stop WSearch", out o, 15000);
                    break;
                case "debloat":
                    note = Debloat();
                    break;
                case "onedrive":
                    Run("taskkill", "/f /im OneDrive.exe", out o, 15000);
                    foreach (string p in new string[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"System32\OneDriveSetup.exe"), Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), @"SysWOW64\OneDriveSetup.exe") })
                        if (File.Exists(p)) Run(p, "/uninstall", out o, 180000);
                    try
                    {
                        string users = Path.Combine(Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), "Users");
                        foreach (string f in Directory.GetFiles(users, "OneDriveSetup.exe", SearchOption.AllDirectories)) { if (f.IndexOf(@"\Microsoft\OneDrive\", StringComparison.OrdinalIgnoreCase) >= 0) Run(f, "/uninstall", out o, 180000); }
                    }
                    catch { }
                    break;
                case "vmp":
                    rc = Run("dism.exe", "/online /disable-feature /featurename:VirtualMachinePlatform /norestart", out o, 300000);
                    if (rc != 0 && rc != 3010) throw new Exception("Sanal Makine Platformu kapatılamadı.");
                    break;
            }
            return note;
        }

        public static void Revert(Tweak t)
        {
            if (t.Id == "debloat" || t.Id == "onedrive") return;
            foreach (RegVal r in t.Regs) { try { RegSet(r.Key, r.Name, r.Revert, r.Type); } catch { } }
            string o; int rc;
            switch (t.Id)
            {
                case "power": Run("powercfg", "/setactive 381b4222-f694-41f0-9685-ff5bb260df2e", out o, 15000); break;
                case "nosleep": Run("powercfg", "/change monitor-timeout-ac 10", out o, 15000); Run("powercfg", "/change standby-timeout-ac 30", out o, 15000); break;
                case "memcomp":
                    rc = RunPs("Enable-MMAgent -MemoryCompression -ErrorAction Stop", out o, 60000);
                    if (rc != 0) throw new Exception("Bellek sıkıştırma açılamadı.");
                    break;
                case "wallpaper":
                    string old = File.Exists(WallFile) ? File.ReadAllText(WallFile).Trim() : "";
                    if (old.Length > 0 && File.Exists(old)) SystemParametersInfo(0x0014, 0, old, 3);
                    else throw new Exception("Eski duvar kağıdı bulunamadı; Ayarlar > Kişiselleştirme'den seçebilirsin.");
                    break;
                case "classic":
                    try { Registry.CurrentUser.DeleteSubKeyTree(ClassicKey, false); } catch { }
                    break;
                case "wsearch":
                    Run("sc.exe", "config WSearch start= delayed-auto", out o, 15000);
                    Run("sc.exe", "start WSearch", out o, 15000);
                    break;
                case "vmp":
                    rc = Run("dism.exe", "/online /enable-feature /featurename:VirtualMachinePlatform /norestart", out o, 300000);
                    if (rc != 0 && rc != 3010) throw new Exception("Sanal Makine Platformu açılamadı.");
                    break;
            }
        }

        private static string Debloat()
        {
            StringBuilder names = new StringBuilder();
            foreach (string n in AppxList) names.Append("'").Append(n).Append("',");
            string script =
                "$ErrorActionPreference='SilentlyContinue'; $names=@(" + names.ToString().TrimEnd(',') + "); $removed=0;$absent=0;$failed=@();" +
                "$prov=@(); try{$prov=@(Get-AppxProvisionedPackage -Online)}catch{};" +
                "foreach($n in $names){ $pk=@(Get-AppxPackage -AllUsers -Name $n); $pv=@($prov|Where-Object{$_.DisplayName -eq $n});" +
                " if($pk.Count -eq 0 -and $pv.Count -eq 0){$absent++;continue}; $ok=$true;" +
                " foreach($x in $pk){try{Remove-AppxPackage -Package $x.PackageFullName -AllUsers -ErrorAction Stop}catch{$ok=$false}};" +
                " foreach($x in $pv){try{[void](Remove-AppxProvisionedPackage -Online -PackageName $x.PackageName -ErrorAction Stop)}catch{$ok=$false}};" +
                " if($ok){$removed++}else{$failed+=$n} };" +
                "if(Get-Command winget -ErrorAction SilentlyContinue){ try{ & winget uninstall --id XP9CXNGPPJ97XX --source msstore --accept-source-agreements --silent --disable-interactivity 2>&1 | Out-Null }catch{} };" +
                "Write-Output ('RESULT|'+$removed+'|'+$absent+'|'+($failed -join ', '))";
            string o;
            Run("taskkill", "/f /im Teams.exe", out o, 10000);
            RunPs(script, out o, 900000);
            Match m = Regex.Match(o, @"RESULT\|(\d+)\|(\d+)\|(.*)");
            if (!m.Success) return "Uygulama temizliği sonucu okunamadı.";
            string failed = m.Groups[3].Value.Trim();
            return "Uygulama temizliği: " + m.Groups[1].Value + " kaldırıldı, " + m.Groups[2].Value + " zaten yoktu" + (failed.Length > 0 ? ", kaldırılamayan: " + failed : "") + ".";
        }

        public static void RestartExplorer()
        {
            try
            {
                foreach (Process p in Process.GetProcessesByName("explorer")) { try { p.Kill(); } catch { } }
                System.Threading.Thread.Sleep(900);
                if (Process.GetProcessesByName("explorer").Length == 0) Process.Start("explorer.exe");
            }
            catch { }
        }

        public static string CreateRestorePoint()
        {
            try
            {
                try { RegSet(@"HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion\SystemRestore", "SystemRestorePointCreationFrequency", "0", "REG_DWORD"); } catch { }
                ManagementClass mc = new ManagementClass(@"\\.\root\default", "SystemRestore", null);
                try { mc.InvokeMethod("Enable", new object[] { Path.GetPathRoot(Environment.GetFolderPath(Environment.SpecialFolder.Windows)), 0 }); } catch { }
                object r = mc.InvokeMethod("CreateRestorePoint", new object[] { "PilotSker", 12, 100 });
                if (r != null && Convert.ToInt32(r) == 0) return "ok";
                return "Kod: " + r;
            }
            catch (Exception ex) { return ex.Message; }
        }

        public static string TidyDesktop(out int moved)
        {
            moved = 0;
            string desk = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);
            string destName = "Masaüstü Dosyalarım";
            string dest = Path.Combine(desk, destName);
            List<string> items = new List<string>();
            foreach (string f in Directory.GetFileSystemEntries(desk))
            {
                string n = Path.GetFileName(f);
                if (n.Equals("desktop.ini", StringComparison.OrdinalIgnoreCase) || n == destName) continue;
                items.Add(f);
            }
            if (items.Count == 0) return "Masaüstü zaten temiz.";
            Directory.CreateDirectory(dest);
            foreach (string f in items)
            {
                try
                {
                    string target = Path.Combine(dest, Path.GetFileName(f));
                    if (Directory.Exists(f)) Directory.Move(f, target); else File.Move(f, target);
                    moved++;
                }
                catch { }
            }
            return moved + " öğe taşındı.";
        }
    }
}
