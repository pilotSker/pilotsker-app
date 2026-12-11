using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PilotSker
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer timer = new DispatcherTimer();
        private List<CleanCategory> cats = new List<CleanCategory>();
        private bool busy = false;
        private bool scannedOnce = false;

        public MainWindow()
        {
            InitializeComponent();
            verText.Text = "sürüm " + Assembly.GetExecutingAssembly().GetName().Version.ToString(3);
            timer.Interval = TimeSpan.FromMilliseconds(1500);
            timer.Tick += delegate { Tick(); };
            Tick();
            timer.Start();
            StateChanged += delegate { if (WindowState == WindowState.Minimized) timer.Stop(); else if (pgDash.Visibility == Visibility.Visible) timer.Start(); };

            cats = Cleaner.Build();
            foreach (CleanCategory c in cats) c.PropertyChanged += OnCatChanged;
            cleanList.ItemsSource = cats;
            navDash.IsChecked = true;
        }

        private void OnCatChanged(object s, PropertyChangedEventArgs e)
        {
            if (e.PropertyName == "Checked" || e.PropertyName == "Size") UpdateTotal();
        }

        private void UpdateTotal()
        {
            if (!scannedOnce) { totalText.Text = "Seçili toplam: —"; return; }
            long sum = cats.Where(c => c.Checked).Sum(c => c.Size);
            totalText.Text = "Seçili toplam: " + Cleaner.FormatSize(sum);
        }

        private void Nav_Checked(object sender, RoutedEventArgs e)
        {
            if (pgDash == null || pgClean == null) return;
            string tag = (string)((RadioButton)sender).Tag;
            pgDash.Visibility = tag == "dash" ? Visibility.Visible : Visibility.Collapsed;
            pgClean.Visibility = tag == "clean" ? Visibility.Visible : Visibility.Collapsed;
            // Canli sensorler yalniz Genel Bakis acikken calisir (CPU tasarrufu)
            if (tag == "dash") { Tick(); timer.Start(); } else timer.Stop();
            if (tag == "clean" && !scannedOnce && !busy) BtnScan_Click(null, null);
        }

        private void SetBusy(bool on)
        {
            busy = on;
            btnScan.IsEnabled = !on;
            btnClean.IsEnabled = !on;
            navDash.IsEnabled = !on;
        }

        private async void BtnScan_Click(object sender, RoutedEventArgs e)
        {
            if (busy) return;
            SetBusy(true);
            try
            {
                cleanProg.Value = 0;
                int n = cats.Count, i = 0;
                foreach (CleanCategory c in cats)
                {
                    i++;
                    cleanStatus.Text = "Taranıyor: " + c.Name;
                    CleanCategory cc = c;
                    long size = await Task.Run(() => Cleaner.Measure(cc));
                    cc.Size = size; cc.Scanned = true;
                    cleanProg.Value = 100.0 * i / n;
                }
                scannedOnce = true;
                UpdateTotal();
                cleanStatus.Text = "Tarama bitti.";
            }
            catch (Exception ex) { cleanStatus.Text = "Hata: " + ex.Message; }
            SetBusy(false);
        }

        private async void BtnClean_Click(object sender, RoutedEventArgs e)
        {
            if (busy) return;
            List<CleanCategory> sel = cats.Where(c => c.Checked).ToList();
            if (sel.Count == 0) { cleanStatus.Text = "Önce temizlenecek bir şey seç."; return; }
            if (sel.Any(c => c.Special == "recycle"))
            {
                if (MessageBox.Show(this, "Geri dönüşüm kutusundaki her şey kalıcı olarak silinecek. Devam edilsin mi?", "PilotSker", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
            }
            SetBusy(true);
            long freed = 0;
            try
            {
                cleanProg.Value = 0;
                int n = sel.Count, i = 0;
                foreach (CleanCategory c in sel)
                {
                    i++;
                    cleanStatus.Text = "Temizleniyor: " + c.Name;
                    CleanCategory cc = c;
                    long f = await Task.Run(() => Cleaner.Clean(cc));
                    freed += f;
                    long left = await Task.Run(() => Cleaner.Measure(cc));
                    cc.Size = left;
                    cleanProg.Value = 100.0 * i / n;
                }
                cleanStatus.Text = "Bitti. " + Cleaner.FormatSize(freed) + " yer açıldı. (Kullanımdaki dosyalar silinemez, kalan boyut yanda görünür.)";
            }
            catch (Exception ex) { cleanStatus.Text = "Hata: " + ex.Message; }
            UpdateTotal();
            SetBusy(false);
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
