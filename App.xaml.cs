using System;
using System.Threading;
using System.Windows;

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
