using System;
using System.IO;
using System.Runtime.InteropServices;

namespace PilotSker
{
    public static class SysStats
    {
        [StructLayout(LayoutKind.Sequential)] private struct FT { public uint Lo; public uint Hi; }
        [DllImport("kernel32.dll")] private static extern bool GetSystemTimes(out FT idle, out FT kernel, out FT user);
        [StructLayout(LayoutKind.Sequential)]
        private struct MEMSTAT { public uint Len; public uint Load; public ulong TotalPhys; public ulong AvailPhys; public ulong TotalPage; public ulong AvailPage; public ulong TotalVirt; public ulong AvailVirt; public ulong AvailExt; }
        [DllImport("kernel32.dll")] private static extern bool GlobalMemoryStatusEx(ref MEMSTAT m);
        private static ulong lastIdle, lastKernel, lastUser;
        private static bool have;
        private static ulong U(FT f) { return ((ulong)f.Hi << 32) | f.Lo; }

        public static int CpuPercent()
        {
            FT i, k, u;
            if (!GetSystemTimes(out i, out k, out u)) return -1;
            ulong ci = U(i), ck = U(k), cu = U(u);
            int res = -1;
            if (have)
            {
                ulong dI = ci - lastIdle, dK = ck - lastKernel, dU = cu - lastUser;
                ulong tot = dK + dU;
                if (tot > 0) { double v = 100.0 * (double)(tot - dI) / (double)tot; if (v < 0) v = 0; if (v > 100) v = 100; res = (int)Math.Round(v); }
            }
            lastIdle = ci; lastKernel = ck; lastUser = cu; have = true;
            return res;
        }

        public static bool Memory(out double total, out double avail)
        {
            total = 0; avail = 0;
            MEMSTAT m = new MEMSTAT(); m.Len = (uint)Marshal.SizeOf(typeof(MEMSTAT));
            if (!GlobalMemoryStatusEx(ref m)) return false;
            total = (double)m.TotalPhys; avail = (double)m.AvailPhys;
            return true;
        }
    }

    public static class Nvml
    {
        [StructLayout(LayoutKind.Sequential)] private struct Util { public uint Gpu; public uint Mem; }
        [StructLayout(LayoutKind.Sequential)] private struct MemInfo { public ulong Total; public ulong Free; public ulong Used; }
        [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] private static extern IntPtr LoadLibraryW(string f);
        [DllImport("nvml.dll")] private static extern int nvmlInit_v2();
        [DllImport("nvml.dll")] private static extern int nvmlDeviceGetHandleByIndex_v2(uint idx, out IntPtr h);
        [DllImport("nvml.dll")] private static extern int nvmlDeviceGetTemperature(IntPtr h, int sensor, out uint t);
        [DllImport("nvml.dll")] private static extern int nvmlDeviceGetUtilizationRates(IntPtr h, out Util u);
        [DllImport("nvml.dll")] private static extern int nvmlDeviceGetMemoryInfo(IntPtr h, out MemInfo m);
        [DllImport("nvml.dll")] private static extern int nvmlDeviceGetPowerUsage(IntPtr h, out uint mw);
        private static bool tried, ok;
        private static IntPtr dev = IntPtr.Zero;

        public static bool Available()
        {
            if (tried) return ok;
            tried = true;
            try
            {
                string c = Environment.GetEnvironmentVariable("ProgramFiles") + "\\NVIDIA Corporation\\NVSMI\\nvml.dll";
                try { if (File.Exists(c)) LoadLibraryW(c); } catch { }
                if (nvmlInit_v2() != 0) return false;
                if (nvmlDeviceGetHandleByIndex_v2(0, out dev) != 0) return false;
                ok = true;
            }
            catch { ok = false; }
            return ok;
        }

        public static bool ReadPower(out double watts)
        {
            watts = 0;
            if (!Available()) return false;
            try { uint p; if (nvmlDeviceGetPowerUsage(dev, out p) == 0) { watts = p / 1000.0; return true; } } catch { }
            return false;
        }

        public static bool Read(out int temp, out int util, out double memUsed, out double memTotal)
        {
            temp = 0; util = 0; memUsed = 0; memTotal = 0;
            if (!Available()) return false;
            try
            {
                uint t; if (nvmlDeviceGetTemperature(dev, 0, out t) == 0) temp = (int)t;
                Util u; if (nvmlDeviceGetUtilizationRates(dev, out u) == 0) util = (int)u.Gpu;
                MemInfo m; if (nvmlDeviceGetMemoryInfo(dev, out m) == 0) { memUsed = (double)m.Used; memTotal = (double)m.Total; }
                return true;
            }
            catch { return false; }
        }
    }
}
