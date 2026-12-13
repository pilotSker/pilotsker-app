using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Management;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace PilotSker
{
    public class ProcGroup { public string Name; public int Count; public double Mem; public string Title; }
    public class StartItem { public string Name, Command, Location; public bool Enabled; }

    public static class Programs
    {
        private static readonly HashSet<string> protectedProcs = new HashSet<string>(new string[] { "system", "idle", "registry", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost", "dwm", "explorer", "fontdrvhost", "memcompression", "powershell", "pwsh", "conhost", "audiodg", "sihost", "taskhostw", "ctfmon", "runtimebroker", "searchhost", "searchindexer", "startmenuexperiencehost", "shellexperiencehost", "wmiprvse", "spoolsv", "msmpeng", "nissrv", "securityhealthservice", "securityhealthsystray", "lockapp", "textinputhost", "dllhost", "unsecapp", "memory compression", "pilotsker" });

        public static bool IsProtected(string name) { return protectedProcs.Contains(name.ToLowerInvariant()); }

        public static List<ProcGroup> Top(int n)
        {
            Process[] all = new Process[0];
            try { all = Process.GetProcesses(); } catch { }
            try
            {
                var map = new Dictionary<string, ProcGroup>(StringComparer.OrdinalIgnoreCase);
                foreach (Process p in all)
                {
                    try
                    {
                        string nm = p.ProcessName;
                        if (IsProtected(nm)) continue;
                        ProcGroup g;
                        if (!map.TryGetValue(nm, out g)) { g = new ProcGroup { Name = nm, Title = "" }; map[nm] = g; }
                        g.Count++;
                        try { g.Mem += p.WorkingSet64; } catch { }
                        if (g.Title.Length == 0) { try { g.Title = p.MainWindowTitle ?? ""; } catch { } }
                    }
                    catch { }
                }
                return map.Values.OrderByDescending(g => g.Mem).Take(n).ToList();
            }
            finally { foreach (Process p in all) { try { p.Dispose(); } catch { } } }
        }

        public static int Boost(string name)
        {
            int c = 0;
            foreach (Process p in Process.GetProcessesByName(name)) { try { p.PriorityClass = ProcessPriorityClass.High; c++; } catch { } p.Dispose(); }
            return c;
        }

        public static bool Kill(string name)
        {
            bool ok = true;
            foreach (Process p in Process.GetProcessesByName(name)) { try { p.Kill(); } catch { ok = false; } p.Dispose(); }
            return ok;
        }
    }

    public static class StartupApps
    {
        internal static string ApprovedSub(string loc, out bool hklm)
        {
            hklm = Regex.IsMatch(loc, "^HKLM", RegexOptions.IgnoreCase) || loc.IndexOf("Common", StringComparison.OrdinalIgnoreCase) >= 0;
            if (loc.IndexOf("Startup", StringComparison.OrdinalIgnoreCase) >= 0) return "StartupFolder";
            if (loc.IndexOf("WOW6432Node", StringComparison.OrdinalIgnoreCase) >= 0) return "Run32";
            return "Run";
        }
        private const string Base = @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer\StartupApproved\";

        public static List<StartItem> Load()
        {
            List<StartItem> l = new List<StartItem>();
            try
            {
                using (ManagementObjectSearcher s = new ManagementObjectSearcher("SELECT Name, Command, Location FROM Win32_StartupCommand"))
                using (ManagementObjectCollection c = s.Get())
                {
                    foreach (ManagementObject m in c)
                    {
                        string name = Convert.ToString(m["Name"]), cmd = Convert.ToString(m["Command"]), loc = Convert.ToString(m["Location"]);
                        if (string.IsNullOrEmpty(name)) continue;
                        l.Add(new StartItem { Name = name, Command = cmd, Location = loc, Enabled = IsEnabled(name, loc) });
                        m.Dispose();
                    }
                }
            }
            catch { }
            return l;
        }

        public static bool IsEnabled(string name, string loc)
        {
            try
            {
                bool hklm; string sub = ApprovedSub(loc ?? "", out hklm);
                using (RegistryKey bk = RegistryKey.OpenBaseKey(hklm ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64))
                using (RegistryKey k = bk.OpenSubKey(Base + sub))
                {
                    if (k == null) return true;
                    byte[] v = k.GetValue(name) as byte[];
                    if (v != null && v.Length > 0 && (v[0] & 1) == 1) return false;
                }
            }
            catch { }
            return true;
        }

        public static void SetEnabled(string name, string loc, bool enable)
        {
            bool hklm; string sub = ApprovedSub(loc ?? "", out hklm);
            using (RegistryKey bk = RegistryKey.OpenBaseKey(hklm ? RegistryHive.LocalMachine : RegistryHive.CurrentUser, RegistryView.Registry64))
            using (RegistryKey k = bk.CreateSubKey(Base + sub))
            {
                byte[] b = new byte[12]; b[0] = (byte)(enable ? 2 : 3);
                k.SetValue(name, b, RegistryValueKind.Binary);
            }
        }
    }
}
