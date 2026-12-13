using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Management;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using Microsoft.Win32;

namespace PilotSker
{
    public class InfoRow { public string Label, Value, Key; public int Bar = -1; }
    public class InfoSection { public string Title; public List<InfoRow> Rows = new List<InfoRow>(); }

    public static class SysInfo
    {
        private static List<ManagementObject> Q(string scope, string query)
        {
            List<ManagementObject> l = new List<ManagementObject>();
            try
            {
                using (ManagementObjectSearcher s = scope == null ? new ManagementObjectSearcher(query) : new ManagementObjectSearcher(scope, query))
                using (ManagementObjectCollection c = s.Get()) { foreach (ManagementObject m in c) l.Add(m); }
            }
            catch { }
            return l;
        }
        private static string S(ManagementBaseObject m, string p) { try { object o = m[p]; return o == null ? "" : o.ToString().Trim(); } catch { return ""; } }
        private static double D(ManagementBaseObject m, string p) { try { return Convert.ToDouble(m[p]); } catch { return 0; } }

        private static InfoRow R(InfoSection s, string label, string value, string key)
        {
            InfoRow r = new InfoRow { Label = label, Value = value, Key = key };
            s.Rows.Add(r); return r;
        }

        private static double GpuVram(string name, double fallback)
        {
            try
            {
                using (RegistryKey bk = RegistryKey.OpenBaseKey(RegistryHive.LocalMachine, RegistryView.Registry64))
                using (RegistryKey cls = bk.OpenSubKey(@"SYSTEM\CurrentControlSet\Control\Class\{4d36e968-e325-11ce-bfc1-08002be10318}"))
                {
                    if (cls == null) return fallback;
                    foreach (string sub in cls.GetSubKeyNames())
                    {
                        using (RegistryKey k = cls.OpenSubKey(sub))
                        {
                            if (k == null) continue;
                            if (!string.Equals(Convert.ToString(k.GetValue("DriverDesc")), name, StringComparison.OrdinalIgnoreCase)) continue;
                            object v = k.GetValue("HardwareInformation.qwMemorySize");
                            if (v is long) return (double)(long)v;
                            byte[] b = v as byte[];
                            if (b != null && b.Length >= 8) return (double)BitConverter.ToInt64(b, 0);
                        }
                    }
                }
            }
            catch { }
            return fallback;
        }

        public static List<InfoSection> Load()
        {
            List<InfoSection> all = new List<InfoSection>();
            string dash = "—";

            InfoSection cpu = new InfoSection { Title = "İşlemci (CPU)" }; all.Add(cpu);
            foreach (ManagementObject m in Q(null, "SELECT Name, NumberOfCores, NumberOfLogicalProcessors, MaxClockSpeed, L3CacheSize FROM Win32_Processor").Take(1))
            {
                R(cpu, "Model", System.Text.RegularExpressions.Regex.Replace(S(m, "Name"), @"\s+", " "), null);
                R(cpu, "Çekirdek / İş parçacığı", S(m, "NumberOfCores") + " / " + S(m, "NumberOfLogicalProcessors"), null);
                R(cpu, "Maksimum hız", (D(m, "MaxClockSpeed") / 1000.0).ToString("0.00") + " GHz", null);
                if (D(m, "L3CacheSize") > 0) R(cpu, "L3 önbellek", Math.Round(D(m, "L3CacheSize") / 1024.0) + " MB", null);
            }
            R(cpu, "Kullanım", dash, "cpuUse");
            R(cpu, "Sıcaklık", dash, "cpuTemp");

            InfoSection gpu = new InfoSection { Title = "Ekran Kartı (GPU)" }; all.Add(gpu);
            List<ManagementObject> vcs = Q(null, "SELECT Name, DriverVersion, AdapterRAM, CurrentRefreshRate FROM Win32_VideoController")
                .Where(v => System.Text.RegularExpressions.Regex.IsMatch(S(v, "Name"), "Basic|Remote|Virtual|Mirror") == false).ToList();
            int gi = 0; int hz = 0;
            foreach (ManagementObject v in vcs)
            {
                gi++; string pre = vcs.Count > 1 ? "GPU " + gi + " " : "";
                R(gpu, pre + "Model", S(v, "Name"), null);
                R(gpu, pre + "Sürücü sürümü", S(v, "DriverVersion"), null);
                double vram = GpuVram(S(v, "Name"), D(v, "AdapterRAM"));
                if (vram > 0) R(gpu, pre + "Video belleği", Cleaner.FormatSize(vram), null);
                if (hz == 0) hz = (int)D(v, "CurrentRefreshRate");
            }
            if (hz > 0) R(gpu, "Ekran yenileme hızı", hz + " Hz", null);
            R(gpu, "Kullanım", dash, "gpuUse");
            R(gpu, "Sıcaklık", dash, "gpuTemp");
            R(gpu, "Video belleği kullanımı", dash, "gpuMem");
            R(gpu, "Güç tüketimi", dash, "gpuPow");

            InfoSection ram = new InfoSection { Title = "Bellek (RAM)" }; all.Add(ram);
            double t, a;
            if (SysStatsSafe(out t, out a)) R(ram, "Toplam", Cleaner.FormatSize(t), null);
            foreach (ManagementObject m in Q(null, "SELECT Capacity, SMBIOSMemoryType, ConfiguredClockSpeed, Speed, Manufacturer FROM Win32_PhysicalMemory"))
            {
                int mt = (int)D(m, "SMBIOSMemoryType");
                string type = mt == 26 ? "DDR4" : mt == 34 ? "DDR5" : mt == 24 ? "DDR3" : "RAM";
                double sp = D(m, "ConfiguredClockSpeed") > 0 ? D(m, "ConfiguredClockSpeed") : D(m, "Speed");
                R(ram, "Modül", Math.Round(D(m, "Capacity") / 1073741824.0) + " GB " + type + " " + sp + " MHz  " + S(m, "Manufacturer"), null);
            }
            R(ram, "Kullanım", dash, "ramUse");

            InfoSection dk = new InfoSection { Title = "Depolama" }; all.Add(dk);
            List<ManagementObject> pd = Q(@"root\Microsoft\Windows\Storage", "SELECT FriendlyName, Size, MediaType, BusType FROM MSFT_PhysicalDisk");
            foreach (ManagementObject m in pd)
            {
                int mtp = (int)D(m, "MediaType");
                string media = mtp == 3 ? "HDD" : mtp == 4 ? "SSD" : mtp == 5 ? "SCM" : "?";
                R(dk, "Fiziksel disk", S(m, "FriendlyName") + "  -  " + Math.Round(D(m, "Size") / 1073741824.0) + " GB  (" + media + ")", null);
            }
            if (pd.Count == 0)
                foreach (ManagementObject m in Q(null, "SELECT Model, Size FROM Win32_DiskDrive"))
                    R(dk, "Fiziksel disk", S(m, "Model") + "  -  " + Math.Round(D(m, "Size") / 1073741824.0) + " GB", null);
            try
            {
                foreach (DriveInfo di in DriveInfo.GetDrives())
                {
                    if (di.DriveType != DriveType.Fixed || !di.IsReady) continue;
                    long used = di.TotalSize - di.AvailableFreeSpace;
                    int pct = (int)(100.0 * used / di.TotalSize);
                    InfoRow r = R(dk, di.Name + "   " + Cleaner.FormatSize(used) + " / " + Cleaner.FormatSize(di.TotalSize) + "   (%" + pct + " dolu, " + Cleaner.FormatSize(di.AvailableFreeSpace) + " boş)", "", null);
                    r.Bar = pct;
                }
            }
            catch { }

            InfoSection bd = new InfoSection { Title = "Anakart ve BIOS" }; all.Add(bd);
            foreach (ManagementObject m in Q(null, "SELECT Manufacturer, Model FROM Win32_ComputerSystem").Take(1)) R(bd, "Bilgisayar", (S(m, "Manufacturer") + " " + S(m, "Model")).Trim(), null);
            foreach (ManagementObject m in Q(null, "SELECT Manufacturer, Product FROM Win32_BaseBoard").Take(1)) R(bd, "Anakart", (S(m, "Manufacturer") + " " + S(m, "Product")).Trim(), null);
            foreach (ManagementObject m in Q(null, "SELECT SMBIOSBIOSVersion, ReleaseDate FROM Win32_BIOS").Take(1))
            {
                string d = ""; try { d = ManagementDateTimeConverter.ToDateTime(S(m, "ReleaseDate")).ToString("yyyy-MM-dd"); } catch { }
                R(bd, "BIOS", S(m, "SMBIOSBIOSVersion") + (d.Length > 0 ? "  (" + d + ")" : ""), null);
            }

            InfoSection os = new InfoSection { Title = "İşletim Sistemi" }; all.Add(os);
            foreach (ManagementObject m in Q(null, "SELECT Caption, OSArchitecture, Version FROM Win32_OperatingSystem").Take(1))
            {
                R(os, "Sürüm", (S(m, "Caption") + " " + S(m, "OSArchitecture")).Trim(), null);
                R(os, "Yapı numarası", S(m, "Version"), null);
            }
            R(os, "Açık kalma süresi", dash, "uptime");

            List<string> nets = new List<string>();
            try
            {
                foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback || ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;
                    string ip = "";
                    foreach (UnicastIPAddressInformation u in ni.GetIPProperties().UnicastAddresses) { if (u.Address.AddressFamily == AddressFamily.InterNetwork) { ip = u.Address.ToString(); break; } }
                    string spd = ni.Speed > 0 ? (ni.Speed >= 1000000000L ? (ni.Speed / 1000000000.0).ToString("0.#") + " Gbps" : (ni.Speed / 1000000) + " Mbps") : "";
                    nets.Add(ni.Name + (spd.Length > 0 ? "  -  " + spd : "") + (ip.Length > 0 ? "  -  " + ip : ""));
                }
            }
            catch { }
            if (nets.Count > 0) { InfoSection nt = new InfoSection { Title = "Ağ" }; all.Add(nt); foreach (string n in nets) R(nt, "Bağdaştırıcı", n, null); }
            return all;
        }

        private static bool SysStatsSafe(out double t, out double a) { t = 0; a = 0; try { return SysStats.Memory(out t, out a); } catch { return false; } }

        private static string cpuTempCache = "—";
        private static DateTime lastTemp = DateTime.MinValue;

        public static string ReadCpuTemp()
        {
            try
            {
                List<double> vals = new List<double>();
                foreach (ManagementObject m in Q(@"root\wmi", "SELECT CurrentTemperature FROM MSAcpi_ThermalZoneTemperature"))
                {
                    double c = D(m, "CurrentTemperature") / 10.0 - 273.15;
                    if (c > 10 && c < 125) vals.Add(c);
                }
                if (vals.Count > 0) return Math.Round(vals.Max()) + " °C";
            }
            catch { }
            return "Windows bu bilgisayarda vermiyor";
        }

        // Canli degerler. Pahali olanlar (sicaklik, acik kalma) seyrek yenilenir.
        public static Dictionary<string, string> Live()
        {
            Dictionary<string, string> d = new Dictionary<string, string>();
            try { int c = SysStats.CpuPercent(); if (c >= 0) d["cpuUse"] = "%" + c; } catch { }
            try
            {
                double t, a;
                if (SysStats.Memory(out t, out a) && t > 0) d["ramUse"] = Cleaner.FormatSize(t - a) + " / " + Cleaner.FormatSize(t) + "  (%" + Math.Round(100 * (t - a) / t) + ")";
            }
            catch { }
            try
            {
                int tp, ut; double mu, mt, pw;
                if (Nvml.Read(out tp, out ut, out mu, out mt))
                {
                    d["gpuUse"] = "%" + ut; d["gpuTemp"] = tp + " °C";
                    d["gpuMem"] = Cleaner.FormatSize(mu) + " / " + Cleaner.FormatSize(mt);
                    if (Nvml.ReadPower(out pw) && pw > 0) d["gpuPow"] = pw.ToString("0") + " W";
                }
                else { d["gpuUse"] = "NVIDIA kartı bulunamadı"; }
            }
            catch { }
            if ((DateTime.Now - lastTemp).TotalSeconds > 10) { cpuTempCache = ReadCpuTemp(); lastTemp = DateTime.Now; }
            d["cpuTemp"] = cpuTempCache;
            try { TimeSpan up = TimeSpan.FromMilliseconds(Environment.TickCount & int.MaxValue); d["uptime"] = (int)up.TotalDays + " gün " + up.Hours + " sa " + up.Minutes + " dk"; } catch { }
            return d;
        }
    }
}
