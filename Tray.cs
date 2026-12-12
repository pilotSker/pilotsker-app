using System;
using System.Diagnostics;

namespace PilotSker
{
    public class Tray : IDisposable
    {
        private System.Windows.Forms.NotifyIcon ni;

        public Tray(Action show, Action exit)
        {
            ni = new System.Windows.Forms.NotifyIcon();
            try { ni.Icon = System.Drawing.Icon.ExtractAssociatedIcon(Process.GetCurrentProcess().MainModule.FileName); } catch { ni.Icon = System.Drawing.SystemIcons.Application; }
            ni.Text = "PilotSker";
            System.Windows.Forms.ContextMenuStrip m = new System.Windows.Forms.ContextMenuStrip();
            m.Items.Add("PilotSker'ı aç", null, delegate { show(); });
            m.Items.Add("Çıkış (oyun motoru da kapanır)", null, delegate { exit(); });
            ni.ContextMenuStrip = m;
            ni.DoubleClick += delegate { show(); };
            ni.Visible = true;
        }

        public void Dispose() { try { ni.Visible = false; ni.Dispose(); } catch { } }
    }
}
