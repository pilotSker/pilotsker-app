using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;

namespace PilotSker
{
    public class CleanCategory : INotifyPropertyChanged
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Desc { get; set; }
        public string Special { get; set; }
        public string[] Paths { get; set; }

        private bool _checked;
        public bool Checked { get { return _checked; } set { if (_checked != value) { _checked = value; Raise("Checked"); } } }

        private long _size;
        public long Size { get { return _size; } set { _size = value; Raise("Size"); Raise("SizeText"); } }

        private bool _scanned;
        public bool Scanned { get { return _scanned; } set { _scanned = value; Raise("SizeText"); } }

        public string SizeText { get { return !_scanned ? "—" : Cleaner.FormatSize(_size); } }

        public event PropertyChangedEventHandler PropertyChanged;
        private void Raise(string n) { PropertyChangedEventHandler h = PropertyChanged; if (h != null) h(this, new PropertyChangedEventArgs(n)); }
    }

    public static class Cleaner
    {
        internal static bool AllowAnyPathForTests = false;
        private static readonly char Sep = Path.DirectorySeparatorChar;
        private static readonly Regex SafeRx = new Regex(@"^[A-Za-z]:\\[^\\*?]+\\.+", RegexOptions.Compiled);

        public static string FormatSize(double b)
        {
            if (b >= 1073741824.0) return string.Format("{0:0.00} GB", b / 1073741824.0);
            if (b >= 1048576.0) return string.Format("{0:0.0} MB", b / 1048576.0);
            if (b >= 1024.0) return string.Format("{0:0} KB", b / 1024.0);
            return string.Format("{0:0} B", b);
        }

        private static bool Safe(string pattern)
        {
            if (AllowAnyPathForTests) return true;
            return SafeRx.IsMatch(pattern);
        }

        private static string[] Join(string root, params string[] rest)
        {
            string[] r = new string[rest.Length];
            for (int i = 0; i < rest.Length; i++) r[i] = root + "\\" + rest[i];
            return r;
        }

        public static List<CleanCategory> Build()
        {
            string W = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string L = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string A = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string PD = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string T = Path.GetTempPath().TrimEnd('\\');
            string steam = null;
            try
            {
                object v = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Valve\Steam", "SteamPath", null);
                if (v != null) steam = v.ToString().Replace('/', '\\');
            }
            catch { }
            List<string> launch = new List<string>();
            if (!string.IsNullOrEmpty(steam)) { launch.Add(steam + "\\htmlcache\\*"); launch.Add(steam + "\\logs\\*"); launch.Add(steam + "\\dumps\\*"); }
            launch.Add(L + "\\EpicGamesLauncher\\Saved\\webcache*\\*");
            launch.Add(L + "\\EpicGamesLauncher\\Saved\\Logs\\*");

            List<CleanCategory> c = new List<CleanCategory>();
            Action<string, string, string, bool, string, string[]> add = delegate (string id, string name, string desc, bool chk, string special, string[] paths)
            {
                c.Add(new CleanCategory { Id = id, Name = name, Desc = desc, Checked = chk, Special = special, Paths = paths });
            };
            add("usertemp", "Kullanıcı geçici dosyaları", "Programların bıraktığı Temp çöpleri", true, null, new[] { T + "\\*" });
            add("wintemp", "Windows geçici dosyaları", "C:\\Windows\\Temp içeriği", true, null, new[] { W + "\\Temp\\*" });
            add("wu", "Windows Update önbelleği", "İndirilmiş eski güncelleme dosyaları", true, null, new[] { W + "\\SoftwareDistribution\\Download\\*" });
            add("do", "Teslim Optimizasyonu önbelleği", "Güncelleme paylaşım önbelleği", true, null, new[] { W + "\\ServiceProfiles\\NetworkService\\AppData\\Local\\Microsoft\\Windows\\DeliveryOptimization\\Cache\\*" });
            add("thumb", "Küçük resim önbelleği", "Klasör önizlemeleri, kendiliğinden yenilenir", true, null, new[] { L + "\\Microsoft\\Windows\\Explorer\\thumbcache_*.db" });
            add("wer", "Hata raporları ve çökme dökümleri", "Eski hata raporu ve dump dosyaları", true, null, new[] { PD + "\\Microsoft\\Windows\\WER\\ReportArchive\\*", PD + "\\Microsoft\\Windows\\WER\\ReportQueue\\*", L + "\\CrashDumps\\*", W + "\\Minidump\\*", W + "\\MEMORY.DMP" });
            add("logs", "Windows günlük (log) dosyaları", "Eski CBS ve Windows Update günlükleri", true, null, new[] { W + "\\Logs\\CBS\\*.log", W + "\\Logs\\WindowsUpdate\\*" });
            add("chrome", "Google Chrome önbelleği", "Sadece önbellek; şifre ve geçmiş silinmez", true, null, new[] { L + "\\Google\\Chrome\\User Data\\*\\Cache\\*", L + "\\Google\\Chrome\\User Data\\*\\Code Cache\\*", L + "\\Google\\Chrome\\User Data\\*\\GPUCache\\*" });
            add("edge", "Microsoft Edge önbelleği", "Sadece önbellek; şifre ve geçmiş silinmez", true, null, new[] { L + "\\Microsoft\\Edge\\User Data\\*\\Cache\\*", L + "\\Microsoft\\Edge\\User Data\\*\\Code Cache\\*", L + "\\Microsoft\\Edge\\User Data\\*\\GPUCache\\*" });
            add("firefox", "Firefox önbelleği", "Sadece önbellek", true, null, new[] { L + "\\Mozilla\\Firefox\\Profiles\\*\\cache2\\*" });
            add("otherbr", "Brave / Opera / Vivaldi önbelleği", "Sadece önbellek", true, null, new[] { L + "\\BraveSoftware\\Brave-Browser\\User Data\\*\\Cache\\*", L + "\\Vivaldi\\User Data\\*\\Cache\\*", A + "\\Opera Software\\Opera Stable\\Cache\\*", A + "\\Opera Software\\Opera GX Stable\\Cache\\*" });
            add("apps", "Discord / Spotify önbelleği", "Uygulamalar kapalıyken daha iyi temizler", true, null, new[] { A + "\\discord\\Cache\\*", A + "\\discord\\Code Cache\\*", A + "\\discord\\GPUCache\\*", L + "\\Spotify\\Storage\\*", L + "\\Spotify\\Data\\*" });
            add("launch", "Steam / Epic önbelleği ve günlükleri", "Web önbelleği, log ve çökme dosyaları; oyunlara dokunmaz", true, null, launch.ToArray());
            add("drv", "Sürücü kurulum artıkları", "NVIDIA / AMD kurulumundan kalan klasörler", true, null, new[] { "C:\\NVIDIA\\*", "C:\\AMD\\*", PD + "\\NVIDIA Corporation\\Downloader\\*" });
            add("msstore", "Microsoft Store önbelleği", "Mağaza geçici dosyaları", true, null, new[] { L + "\\Packages\\Microsoft.WindowsStore_8wekyb3d8bbwe\\LocalCache\\*" });
            add("gpu", "GPU shader önbelleği", "Oyunlarda ilk açılışı biraz yavaşlatabilir", false, null, new[] { L + "\\D3DSCache\\*", L + "\\NVIDIA\\DXCache\\*", L + "\\NVIDIA\\GLCache\\*", L + "\\AMD\\DxCache\\*" });
            add("recent", "Son kullanılan dosyalar listesi", "Gizlilik için; varsayılan kapalı", false, null, new[] { A + "\\Microsoft\\Windows\\Recent\\*" });
            add("recycle", "Geri dönüşüm kutusu", "DİKKAT: içindekiler kalıcı silinir", false, "recycle", new string[0]);
            add("dns", "DNS önbelleği", "İnternet bağlantı sorunlarına iyi gelir", true, "dns", new string[0]);
            return c;
        }

        // Desenleri gercek dosya/klasorlere cozer. "...\*" sonu: klasorun ICERIGI.
        internal static List<string> Resolve(string pattern)
        {
            string[] parts = pattern.Split(Sep);
            List<string> cur = new List<string>();
            cur.Add(parts[0] + Sep);
            for (int i = 1; i < parts.Length; i++)
            {
                string seg = parts[i];
                if (seg.Length == 0) continue;
                List<string> next = new List<string>();
                bool wild = seg.IndexOf('*') >= 0 || seg.IndexOf('?') >= 0;
                foreach (string c in cur)
                {
                    try
                    {
                        if (wild)
                        {
                            if (!Directory.Exists(c)) continue;
                            foreach (string e in Directory.EnumerateFileSystemEntries(c, seg)) next.Add(e);
                        }
                        else
                        {
                            string p = Path.Combine(c, seg);
                            if (File.Exists(p) || Directory.Exists(p)) next.Add(p);
                        }
                    }
                    catch { }
                }
                cur = next;
                if (cur.Count == 0) break;
            }
            return cur;
        }

        private static bool IsLink(string path)
        {
            try { return (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0; } catch { return true; }
        }

        internal static long MeasureItem(string path)
        {
            long total = 0;
            try
            {
                if (File.Exists(path)) return new FileInfo(path).Length;
                if (!Directory.Exists(path) || IsLink(path)) return 0;
                Stack<string> st = new Stack<string>();
                st.Push(path);
                while (st.Count > 0)
                {
                    string d = st.Pop();
                    try { foreach (string f in Directory.EnumerateFiles(d)) { try { total += new FileInfo(f).Length; } catch { } } } catch { }
                    try { foreach (string s in Directory.EnumerateDirectories(d)) { if (!IsLink(s)) st.Push(s); } } catch { }
                }
            }
            catch { }
            return total;
        }

        internal static long DeleteItem(string path)
        {
            long freed = 0;
            try
            {
                if (File.Exists(path))
                {
                    long len = 0; try { len = new FileInfo(path).Length; } catch { }
                    try { File.SetAttributes(path, FileAttributes.Normal); } catch { }
                    File.Delete(path);
                    return len;
                }
                if (!Directory.Exists(path)) return 0;
                if (IsLink(path)) { try { Directory.Delete(path, false); } catch { } return 0; }
                try { foreach (string f in Directory.EnumerateFiles(path)) freed += DeleteItem(f); } catch { }
                try { foreach (string s in Directory.EnumerateDirectories(path)) freed += DeleteItem(s); } catch { }
                try { Directory.Delete(path, false); } catch { }
            }
            catch { }
            return freed;
        }

        [StructLayout(LayoutKind.Sequential, Pack = 1)]
        private struct SHQUERYRBINFO { public int cbSize; public long i64Size; public long i64NumItems; }
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHQueryRecycleBin(string root, ref SHQUERYRBINFO info);
        [DllImport("shell32.dll", CharSet = CharSet.Unicode)] private static extern int SHEmptyRecycleBin(IntPtr hwnd, string root, uint flags);

        public static long Measure(CleanCategory cat)
        {
            if (cat.Special == "dns") return 0;
            if (cat.Special == "recycle")
            {
                try { SHQUERYRBINFO i = new SHQUERYRBINFO(); i.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO)); if (SHQueryRecycleBin(null, ref i) == 0) return i.i64Size; } catch { }
                return 0;
            }
            long tot = 0;
            foreach (string pat in cat.Paths)
            {
                if (!Safe(pat)) continue;
                foreach (string item in Resolve(pat)) tot += MeasureItem(item);
            }
            return tot;
        }

        // Temizler; kurtarilan bayt sayisini dondurur.
        public static long Clean(CleanCategory cat)
        {
            if (cat.Special == "dns")
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo("ipconfig", "/flushdns");
                    psi.CreateNoWindow = true; psi.UseShellExecute = false; psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process p = Process.Start(psi); if (p != null) { p.WaitForExit(5000); p.Dispose(); }
                }
                catch { }
                return 0;
            }
            if (cat.Special == "recycle")
            {
                long before = Measure(cat);
                try { SHEmptyRecycleBin(IntPtr.Zero, null, 7); } catch { }
                return before;
            }
            long freed = 0;
            foreach (string pat in cat.Paths)
            {
                if (!Safe(pat)) continue;
                foreach (string item in Resolve(pat)) freed += DeleteItem(item);
            }
            return freed;
        }
    }
}
