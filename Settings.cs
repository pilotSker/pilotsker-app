using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;

namespace PilotSker
{
    public static class Settings
    {
        public static List<string> Games = new List<string>();
        public static List<string> SuspendList = new List<string> { "OneDrive", "Dropbox", "GoogleDriveFS", "Teams", "ms-teams", "Skype" };
        public static bool AutoDetect = true, Prio = true, Power = true, Trim = true, Suspend = true, LowPrio = true, Svc = true, Toast = true;
        public static bool Engine = false;   // oyun acilinca otomatik hizlandir
        public static bool Startup = false;  // Windows acilinca arka planda baslat
        public static string AutoFreq = "OFF"; // OFF, DAILY, WEEKLY, MONTHLY
        public static string AutoTime = "20:00";
        public static bool FirstRunDone = false;
        public static string FileOverride = null;

        private static string FilePath { get { return FileOverride ?? Path.Combine(Tweaks.AppDir, "settings.ini"); } }
        private static bool B(string v, bool d) { bool r; return bool.TryParse(v, out r) ? r : d; }
        private static List<string> L(string v)
        {
            List<string> l = new List<string>();
            foreach (string s in v.Split('|')) { string t = s.Trim(); if (t.Length > 0 && !l.Contains(t)) l.Add(t); }
            return l;
        }

        public static void Load()
        {
            try
            {
                if (!File.Exists(FilePath)) return;
                foreach (string line in File.ReadAllLines(FilePath))
                {
                    int i = line.IndexOf('=');
                    if (i <= 0) continue;
                    string k = line.Substring(0, i).Trim(), v = line.Substring(i + 1).Trim();
                    switch (k)
                    {
                        case "games": Games = L(v); break;
                        case "suspendList": SuspendList = L(v); break;
                        case "autoDetect": AutoDetect = B(v, AutoDetect); break;
                        case "prio": Prio = B(v, Prio); break;
                        case "power": Power = B(v, Power); break;
                        case "trim": Trim = B(v, Trim); break;
                        case "suspend": Suspend = B(v, Suspend); break;
                        case "lowprio": LowPrio = B(v, LowPrio); break;
                        case "svc": Svc = B(v, Svc); break;
                        case "toast": Toast = B(v, Toast); break;
                        case "engine": Engine = B(v, Engine); break;
                        case "startup": Startup = B(v, Startup); break;
                        case "autoFreq": if (v == "OFF" || v == "DAILY" || v == "WEEKLY" || v == "MONTHLY") AutoFreq = v; break;
                        case "autoTime": if (Regex.IsMatch(v, @"^\d\d:\d\d$")) AutoTime = v; break;
                        case "firstRunDone": FirstRunDone = B(v, FirstRunDone); break;
                    }
                }
            }
            catch { }
        }

        public static void Save()
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(FilePath));
                string[] lines = new string[] {
                    "games=" + string.Join("|", Games), "suspendList=" + string.Join("|", SuspendList),
                    "autoDetect=" + AutoDetect, "prio=" + Prio, "power=" + Power, "trim=" + Trim, "suspend=" + Suspend,
                    "lowprio=" + LowPrio, "svc=" + Svc, "toast=" + Toast, "engine=" + Engine, "startup=" + Startup,
                    "autoFreq=" + AutoFreq, "autoTime=" + AutoTime, "firstRunDone=" + FirstRunDone };
                File.WriteAllLines(FilePath, lines);
            }
            catch { }
        }
    }
}
