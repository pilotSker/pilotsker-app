using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;

namespace PilotSker
{
    public class BigFile { public string Path; public long Size; }

    public class BigScan
    {
        public volatile int Scanned = 0;
        public volatile int Found = 0;
        public List<BigFile> Items = new List<BigFile>();
        private readonly object lk = new object();
        public long MinBytes = 100L * 1048576;

        public void Run(string root, CancellationToken ct)
        {
            if (!Directory.Exists(root)) return;
            Stack<string> st = new Stack<string>();
            st.Push(root);
            while (st.Count > 0)
            {
                if (ct.IsCancellationRequested) return;
                string d = st.Pop();
                Scanned++;
                try
                {
                    foreach (string f in Directory.EnumerateFiles(d))
                    {
                        try { long len = new FileInfo(f).Length; if (len >= MinBytes) { lock (lk) Items.Add(new BigFile { Path = f, Size = len }); Found++; } } catch { }
                    }
                }
                catch { }
                try
                {
                    foreach (string s in Directory.EnumerateDirectories(d))
                    {
                        if (string.Equals(System.IO.Path.GetFileName(s), "AppData", StringComparison.OrdinalIgnoreCase)) continue;
                        try { if ((File.GetAttributes(s) & FileAttributes.ReparsePoint) == 0) st.Push(s); } catch { }
                    }
                }
                catch { }
            }
        }

        public List<BigFile> Top(int n) { lock (lk) return Items.OrderByDescending(x => x.Size).Take(n).ToList(); }
    }
}
