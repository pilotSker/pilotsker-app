using System;
using System.Reflection;
using System.Windows;
using System.Windows.Threading;

namespace PilotSker
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer timer = new DispatcherTimer();

        public MainWindow()
        {
            InitializeComponent();
            verText.Text = "sürüm " + Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            timer.Interval = TimeSpan.FromMilliseconds(1500);
            timer.Tick += delegate { Tick(); };
            Tick();
            timer.Start();
            StateChanged += delegate { if (WindowState == WindowState.Minimized) timer.Stop(); else timer.Start(); };
        }

        private void Tick()
        {
            try
            {
                int c = SysStats.CpuPercent();
                if (c >= 0) { cpuText.Text = "%" + c; cpuBar.Value = c; }
                double tot, av;
                if (SysStats.Memory(out tot, out av) && tot > 0)
                {
                    double used = tot - av; int p = (int)Math.Round(100 * used / tot);
                    ramText.Text = "%" + p; ramBar.Value = p;
                    ramSub.Text = string.Format("{0:0.0} / {1:0.0} GB", used / 1073741824.0, tot / 1073741824.0);
                }
                int t, u; double mu, mt;
                if (Nvml.Read(out t, out u, out mu, out mt))
                {
                    gpuText.Text = "%" + u; gpuBar.Value = u;
                    gpuSub.Text = string.Format("{0}°C   {1:0.0} / {2:0.0} GB", t, mu / 1073741824.0, mt / 1073741824.0);
                }
                else { gpuText.Text = "—"; gpuSub.Text = "NVIDIA kartı bulunamadı"; }
            }
            catch { }
        }
    }
}
