using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Threading;

namespace PilotSker
{
    public static class Win
    {
        [StructLayout(LayoutKind.Sequential)] private struct RECT { public int Left, Top, Right, Bottom; }
        [StructLayout(LayoutKind.Sequential)] private struct MONITORINFO { public int cbSize; public RECT rcMonitor; public RECT rcWork; public uint dwFlags; }
        [DllImport("psapi.dll")] private static extern int EmptyWorkingSet(IntPtr h);
        [DllImport("ntdll.dll")] private static extern int NtSuspendProcess(IntPtr h);
        [DllImport("ntdll.dll")] private static extern int NtResumeProcess(IntPtr h);
        [DllImport("kernel32.dll")] private static extern IntPtr OpenProcess(uint access, bool inherit, int pid);
        [DllImport("kernel32.dll")] private static extern bool CloseHandle(IntPtr h);
        [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [DllImport("user32.dll")] private static extern bool GetWindowRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] private static extern IntPtr MonitorFromWindow(IntPtr h, uint flags);
        [DllImport("user32.dll")] private static extern bool GetMonitorInfo(IntPtr m, ref MONITORINFO mi);

        public static bool Trim(int pid)
        {
            try { IntPtr h = OpenProcess(0x0500, false, pid); if (h == IntPtr.Zero) return false; try { return EmptyWorkingSet(h) != 0; } finally { CloseHandle(h); } }
            catch { return false; }
        }
        public static bool Suspend(int pid)
        {
            try { IntPtr h = OpenProcess(0x0800, false, pid); if (h == IntPtr.Zero) return false; try { return NtSuspendProcess(h) == 0; } finally { CloseHandle(h); } }
            catch { return false; }
        }
        public static bool Resume(int pid)
        {
            try { IntPtr h = OpenProcess(0x0800, false, pid); if (h == IntPtr.Zero) return false; try { return NtResumeProcess(h) == 0; } finally { CloseHandle(h); } }
            catch { return false; }
        }
        public static int ForegroundFullscreenPid()
        {
            try
            {
                IntPtr h = GetForegroundWindow();
                if (h == IntPtr.Zero) return 0;
                RECT r; if (!GetWindowRect(h, out r)) return 0;
                IntPtr mon = MonitorFromWindow(h, 2);
                MONITORINFO mi = new MONITORINFO(); mi.cbSize = Marshal.SizeOf(typeof(MONITORINFO));
                if (!GetMonitorInfo(mon, ref mi)) return 0;
                bool full = r.Left <= mi.rcMonitor.Left && r.Top <= mi.rcMonitor.Top && r.Right >= mi.rcMonitor.Right && r.Bottom >= mi.rcMonitor.Bottom;
                if (!full) return 0;
                uint pid; GetWindowThreadProcessId(h, out pid);
                return (int)pid;
            }
            catch { return 0; }
        }
    }

    public static class GameDetector
    {
        private static readonly HashSet<string> known = new HashSet<string>(new string[] { "cs2", "csgo", "valorant-win64-shipping", "leagueoflegends", "league of legends", "dota2", "gta5", "gtav", "rdr2", "fortniteclient-win64-shipping", "r5apex", "overwatch", "rocketleague", "eldenring", "cyberpunk2077", "witcher3", "rainbowsix", "rainbowsix_vulkan", "destiny2", "tslgame", "rustclient", "escapefromtarkov", "hogwartslegacy", "bg3", "bg3_dx11", "helldivers2", "palworld-win64-shipping", "marvelrivals-win64-shipping", "thefinals", "deadlock", "wow", "hearthstone", "diablo iv", "starfield", "forzahorizon5", "fc25", "fc26", "nba2k25", "pubg", "minecraft.windows", "fifa23", "eurotrucks2", "warframe.x64", "terraria", "stardew valley" });
        private static readonly HashSet<string> excluded = new HashSet<string>(new string[] { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi", "vlc", "mpc-hc", "mpc-hc64", "potplayer", "potplayermini64", "wmplayer", "spotify", "obs64", "obs32", "explorer", "dwm", "searchhost", "applicationframehost", "powerpnt", "teams", "ms-teams", "zoom", "discord", "code", "devenv", "steam", "steamwebhelper", "epicgameslauncher", "battle.net", "galaxyclient", "riotclientservices", "riotclientux", "riotclientuxrender", "powershell", "pwsh", "windowsterminal", "cmd", "conhost", "taskmgr", "mmc", "systemsettings", "textinputhost", "shellexperiencehost", "startmenuexperiencehost", "lockapp", "pilotsker" });
        private static readonly string[] libs = new string[] { "\\steamapps\\common\\", "\\epic games\\", "\\riot games\\", "\\xboxgames\\", "\\gog galaxy\\games\\", "\\ea games\\", "\\origin games\\", "\\ubisoft game launcher\\games\\", "\\games\\" };
        private static readonly Regex notGame = new Regex("crash|report|launcher|setup|unins|redist|vc_|dxsetup|eac|easyanticheat|battleye|helper|webhelper|bootstrapper|updater|installer|ue4prereq|dotnet", RegexOptions.IgnoreCase);
        private static readonly Dictionary<int, bool> flag = new Dictionary<int, bool>();
        internal static string[] LibsForTest = null;

        public static bool IsExcluded(string n) { return excluded.Contains(n.ToLowerInvariant()); }
        public static bool NotGame(string n) { return notGame.IsMatch(n); }

        public static bool Alive(int pid)
        {
            try { Process p = Process.GetProcessById(pid); bool r = !p.HasExited; p.Dispose(); return r; } catch { return false; }
        }

        public static int Find(int ownPid, out string name)
        {
            name = "";
            Process[] all;
            try { all = Process.GetProcesses(); } catch { return 0; }
            HashSet<string> user = new HashSet<string>();
            foreach (string g in Settings.Games.ToArray()) user.Add(g.ToLowerInvariant().Replace(".exe", ""));
            int hit = 0;
            try
            {
                foreach (Process p in all)
                {
                    if (hit != 0) break;
                    try
                    {
                        int id = p.Id;
                        if (id == ownPid || id == 0 || id == 4) continue;
                        string n = p.ProcessName.ToLowerInvariant();
                        bool isHit = false;
                        if (user.Contains(n)) isHit = true;
                        else if (excluded.Contains(n)) continue;
                        else if (known.Contains(n)) isHit = true;
                        else if (Settings.AutoDetect)
                        {
                            bool f;
                            if (!flag.TryGetValue(id, out f))
                            {
                                f = false;
                                try
                                {
                                    if (p.SessionId != 0 && !notGame.IsMatch(n))
                                    {
                                        string lp = p.MainModule.FileName.ToLowerInvariant();
                                        foreach (string pat in (LibsForTest ?? libs)) { if (lp.Contains(pat)) { f = true; break; } }
                                    }
                                }
                                catch { }
                                flag[id] = f;
                            }
                            if (f) { try { isHit = (p.WorkingSet64 > 200L * 1024 * 1024) || (p.MainWindowHandle != IntPtr.Zero); } catch { } }
                        }
                        if (isHit) { hit = id; name = p.ProcessName; }
                    }
                    catch { }
                }
            }
            finally { foreach (Process p in all) { try { p.Dispose(); } catch { } } }
            if (flag.Count > 400) flag.Clear();
            return hit;
        }
    }

    public class GameEngine
    {
        private static readonly string[] browsers = new string[] { "chrome", "msedge", "firefox", "opera", "brave", "vivaldi" };
        private static readonly HashSet<string> protectedNames = new HashSet<string>(new string[] { "system", "idle", "registry", "smss", "csrss", "wininit", "winlogon", "services", "lsass", "svchost", "dwm", "explorer", "fontdrvhost", "audiodg", "sihost", "taskhostw", "ctfmon", "runtimebroker", "searchhost", "startmenuexperiencehost", "shellexperiencehost", "wmiprvse", "spoolsv", "msmpeng", "nissrv", "securityhealthservice", "securityhealthsystray", "lockapp", "textinputhost", "dllhost", "powershell", "pwsh", "conhost", "memcompression", "memory compression", "nvcontainer", "nvdisplay.container", "rtkauduservice64", "amdrsserv", "steam", "steamservice", "easyanticheat", "beservice", "vgc", "vgtray", "discord", "teamspeak3", "applicationframehost", "pilotsker" });

        private Timer timer;
        private int running = 0;
        private int ticks = 0;
        private readonly int ownPid = Process.GetCurrentProcess().Id;
        private readonly HashSet<int> fsChecked = new HashSet<int>();

        public bool Active { get; private set; }
        public int GamePid { get; private set; }
        public string Game { get; private set; }
        public int SuspendedCount { get { return suspended.Count; } }
        public int FreedMB { get; private set; }
        public event Action<string, string, int> Notify;     // baslik, metin, ms
        public event Action StateChanged;

        private readonly List<int> suspended = new List<int>();
        private readonly List<KeyValuePair<int, ProcessPriorityClass>> lowered = new List<KeyValuePair<int, ProcessPriorityClass>>();
        private readonly List<string> stoppedSvc = new List<string>();
        private string prevPlan = null;

        public GameEngine() { Game = ""; }

        public void Start() { if (timer == null) timer = new Timer(delegate { Tick(); }, null, 2000, 5000); }
        public void Stop()
        {
            if (timer != null) { timer.Dispose(); timer = null; }
            if (Active) StopBoost(true);
        }

        private void Raise(string t, string b, int ms) { Action<string, string, int> h = Notify; if (h != null && Settings.Toast) { try { h(t, b, ms); } catch { } } }
        private void State() { Action h = StateChanged; if (h != null) { try { h(); } catch { } } }

        public void Tick()
        {
            if (Interlocked.Exchange(ref running, 1) == 1) return;
            try
            {
                ticks++;
                if (Active)
                {
                    if (!GameDetector.Alive(GamePid)) { StopBoost(false); }
                    else if (Settings.Prio && (ticks % 4) == 0) { try { using (Process gp = Process.GetProcessById(GamePid)) { if (gp.PriorityClass != ProcessPriorityClass.High) gp.PriorityClass = ProcessPriorityClass.High; } } catch { } }
                }
                else
                {
                    string gn;
                    int gid = GameDetector.Find(ownPid, out gn);
                    if (gid > 0) { try { using (Process p = Process.GetProcessById(gid)) StartBoost(p); } catch { } }
                    else if (Settings.AutoDetect) TryFullscreen();
                }
                if ((ticks % 40) == 0) fsChecked.Clear();
                if ((ticks % 12) == 0) { try { GC.Collect(); Win.Trim(ownPid); } catch { } }
            }
            catch { }
            finally { Interlocked.Exchange(ref running, 0); }
        }

        private void TryFullscreen()
        {
            int fg = Win.ForegroundFullscreenPid();
            if (fg <= 0 || fsChecked.Contains(fg)) return;
            fsChecked.Add(fg);
            try
            {
                using (Process p = Process.GetProcessById(fg))
                {
                    string n = p.ProcessName.ToLowerInvariant();
                    if (p.Id == ownPid || GameDetector.IsExcluded(n) || GameDetector.NotGame(n)) return;
                    bool gfx = false;
                    foreach (ProcessModule m in p.Modules)
                    {
                        string mn = m.ModuleName.ToLowerInvariant();
                        if (mn == "d3d11.dll" || mn == "d3d12.dll" || mn == "vulkan-1.dll" || mn == "d3d9.dll") { gfx = true; break; }
                    }
                    if (gfx) StartBoost(p);
                }
            }
            catch { }
        }

        public void StartBoost(Process p)
        {
            Active = true; GamePid = p.Id; Game = p.ProcessName; FreedMB = 0;
            Raise("Oyun optimize ediliyor", p.ProcessName + " bulundu. Performans artırılıyor…", 3500);
            string o;
            if (Settings.Prio) { try { p.PriorityClass = ProcessPriorityClass.High; } catch { } }
            if (Settings.Power)
            {
                try
                {
                    Tweaks.Run("powercfg", "/getactivescheme", out o, 10000);
                    Match m = Regex.Match(o, "([0-9a-fA-F]{8}-([0-9a-fA-F]{4}-){3}[0-9a-fA-F]{12})");
                    if (m.Success) prevPlan = m.Groups[1].Value;
                    string u = Tweaks.GetUltimateGuidPublic();
                    if (u != null) Tweaks.Run("powercfg", "/setactive " + u, out o, 10000);
                }
                catch { }
            }
            Process[] all = new Process[0];
            try { all = Process.GetProcesses(); } catch { }
            try
            {
                if (Settings.Suspend)
                {
                    HashSet<string> list = new HashSet<string>();
                    foreach (string s in Settings.SuspendList.ToArray()) list.Add(s.ToLowerInvariant().Replace(".exe", ""));
                    foreach (Process q in all)
                    {
                        try { if (q.Id != p.Id && q.Id != ownPid && list.Contains(q.ProcessName.ToLowerInvariant())) { if (Win.Suspend(q.Id)) suspended.Add(q.Id); } } catch { }
                    }
                }
                if (Settings.LowPrio)
                {
                    foreach (Process q in all)
                    {
                        try
                        {
                            if (Array.IndexOf(browsers, q.ProcessName.ToLowerInvariant()) >= 0)
                            {
                                ProcessPriorityClass old = q.PriorityClass; q.PriorityClass = ProcessPriorityClass.BelowNormal;
                                lowered.Add(new KeyValuePair<int, ProcessPriorityClass>(q.Id, old));
                            }
                        }
                        catch { }
                    }
                }
                if (Settings.Svc)
                {
                    foreach (string sn in new string[] { "wuauserv", "WSearch" })
                    {
                        try
                        {
                            Tweaks.Run("sc.exe", "query " + sn, out o, 8000);
                            if (o.IndexOf("RUNNING", StringComparison.OrdinalIgnoreCase) >= 0) { Tweaks.Run("sc.exe", "stop " + sn, out o, 15000); stoppedSvc.Add(sn); }
                        }
                        catch { }
                    }
                }
                if (Settings.Trim)
                {
                    long freed = 0;
                    foreach (Process q in all)
                    {
                        try
                        {
                            string nm = q.ProcessName.ToLowerInvariant();
                            if (q.Id == p.Id || q.Id == ownPid || q.SessionId == 0 || protectedNames.Contains(nm)) continue;
                            long before = q.WorkingSet64;
                            if (before > 150L * 1048576) { if (Win.Trim(q.Id)) { q.Refresh(); freed += Math.Max(0, before - q.WorkingSet64); } }
                        }
                        catch { }
                    }
                    FreedMB = (int)Math.Round(freed / 1048576.0);
                }
            }
            finally { foreach (Process q in all) { try { q.Dispose(); } catch { } } }
            List<string> parts = new List<string>();
            if (suspended.Count > 0) parts.Add(suspended.Count + " arka plan uygulaması uyutuldu");
            if (FreedMB > 0) parts.Add("~" + FreedMB + " MB RAM boşaltıldı");
            Raise("Performans artırıldı", "Oyun önceliği yükseltildi" + (parts.Count > 0 ? ", " + string.Join(", ", parts.ToArray()) : "") + ".", 4500);
            State();
        }

        public void StopBoost(bool silent)
        {
            foreach (int id in suspended.ToArray()) { try { Win.Resume(id); } catch { } }
            foreach (KeyValuePair<int, ProcessPriorityClass> l in lowered.ToArray()) { try { using (Process q = Process.GetProcessById(l.Key)) q.PriorityClass = l.Value; } catch { } }
            string o;
            foreach (string sn in stoppedSvc.ToArray()) { try { Tweaks.Run("sc.exe", "start " + sn, out o, 15000); } catch { } }
            if (prevPlan != null) { try { Tweaks.Run("powercfg", "/setactive " + prevPlan, out o, 10000); } catch { } }
            string g = Game;
            Active = false; GamePid = 0; Game = ""; prevPlan = null; suspended.Clear(); lowered.Clear(); stoppedSvc.Clear();
            if (!silent) Raise("Oyun kapandı", g + " kapandı, ayarlar eski haline döndü.", 3000);
            State();
        }
    }
}
