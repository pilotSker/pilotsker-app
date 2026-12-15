using System;
using System.Threading;
using System.Windows;
using System.Windows.Threading;

namespace PilotSker
{
    public partial class App : Application
    {
        public static readonly GameEngine Engine = new GameEngine();
        public static bool Quitting = false;
        private Mutex mutex;
        private EventWaitHandle showEvt;
        private Tray tray;

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);
            bool trayArg = Array.IndexOf(e.Args, "--tray") >= 0;
            if (Array.IndexOf(e.Args, "--autoclean") >= 0)
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown;
                Settings.Load();
                Thread w0 = new Thread(delegate ()
                {
                    long f = Maintenance.RunAutoClean();
                    Dispatcher.BeginInvoke(new Action(delegate
                    {
                        if (Settings.Toast) ToastWindow.Popup("Otomatik temizlik bitti", Cleaner.FormatSize(f) + " yer açıldı.", 4000);
                        DispatcherTimer end = new DispatcherTimer { Interval = TimeSpan.FromSeconds(5) };
                        end.Tick += delegate { Shutdown(); };
                        end.Start();
                    }));
                });
                w0.IsBackground = true; w0.Start();
                return;
            }
            bool created;
            mutex = new Mutex(true, "Global\\PilotSkerApp2", out created);
            showEvt = new EventWaitHandle(false, EventResetMode.AutoReset, "Global\\PilotSkerApp2Show");
            if (!created)
            {
                if (!trayArg) { try { showEvt.Set(); } catch { } }
                Shutdown();
                return;
            }
            ShutdownMode = ShutdownMode.OnExplicitShutdown;
            Settings.Load();
            if (trayArg && !Settings.Engine) { Shutdown(); return; }

            Engine.Notify += delegate (string t, string b, int ms) { Dispatcher.BeginInvoke(new Action(delegate { ToastWindow.Popup(t, b, ms); })); };
            PilotSker.MainWindow w = new PilotSker.MainWindow();
            this.MainWindow = w;
            tray = new Tray(ShowMain, ExitApp);
            if (Settings.Engine) Engine.Start();
            if (!trayArg) w.Show();

            Thread th = new Thread(delegate () { while (true) { showEvt.WaitOne(); Dispatcher.BeginInvoke(new Action(ShowMain)); } });
            th.IsBackground = true; th.Start();
        }

        public void ShowMain()
        {
            Window w = this.MainWindow;
            if (w == null) return;
            w.Show();
            if (w.WindowState == WindowState.Minimized) w.WindowState = WindowState.Normal;
            w.Activate();
        }

        public void ExitApp()
        {
            Quitting = true;
            try { Engine.Stop(); } catch { }
            try { if (tray != null) tray.Dispose(); } catch { }
            Shutdown();
        }

        public static void ExitAll() { ((App)Current).ExitApp(); }
    }
}
