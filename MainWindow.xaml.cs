using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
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
            Closing += delegate (object s, CancelEventArgs ev)
            {
                if (Settings.Engine && !App.Quitting) { ev.Cancel = true; Hide(); }
                else { App.ExitAll(); }
            };
            IsVisibleChanged += delegate
            {
                if (IsVisible && pgDash.Visibility == Visibility.Visible) { Tick(); timer.Start(); }
                else timer.Stop();
            };
            navDash.IsChecked = true;
            if (!Settings.FirstRunDone) ShowOnboarding();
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
            if (pgDash == null || pgClean == null || pgTweaks == null || pgGames == null || pgProcs == null || pgStart == null || pgInfo == null || pgBig == null || pgAuto == null) return;
            string tag = (string)((RadioButton)sender).Tag;
            pgDash.Visibility = tag == "dash" ? Visibility.Visible : Visibility.Collapsed;
            pgClean.Visibility = tag == "clean" ? Visibility.Visible : Visibility.Collapsed;
            pgTweaks.Visibility = tag == "tweaks" ? Visibility.Visible : Visibility.Collapsed;
            pgGames.Visibility = tag == "games" ? Visibility.Visible : Visibility.Collapsed;
            pgProcs.Visibility = tag == "procs" ? Visibility.Visible : Visibility.Collapsed;
            pgStart.Visibility = tag == "start" ? Visibility.Visible : Visibility.Collapsed;
            pgInfo.Visibility = tag == "info" ? Visibility.Visible : Visibility.Collapsed;
            pgBig.Visibility = tag == "big" ? Visibility.Visible : Visibility.Collapsed;
            if (tag == "info") BuildInfo(); else StopInfoTimer();
            if (tag == "big") WireBig();
            pgAuto.Visibility = tag == "auto" ? Visibility.Visible : Visibility.Collapsed;
            if (tag == "auto") BuildAuto();
            if (tag == "procs") LoadProcs();
            if (tag == "start") LoadStartup();
            if (tag == "tweaks") BuildTweaks();
            if (tag == "games") BuildGames();
            // Canli sensorler yalniz Genel Bakis acikken calisir (CPU tasarrufu)
            if (tag == "dash") { Tick(); timer.Start(); } else timer.Stop();
            if (tag == "clean" && !scannedOnce && !busy) BtnScan_Click(null, null);
        }

        private void SetBusy(bool on)
        {
            busy = on;
            btnScan.IsEnabled = !on;
            btnClean.IsEnabled = !on;
            btnApply.IsEnabled = !on;
            btnRevert.IsEnabled = !on;
            btnPresetRec.IsEnabled = !on; btnPresetUnlost.IsEnabled = !on; btnPresetNone.IsEnabled = !on;
            navDash.IsEnabled = !on; navClean.IsEnabled = !on; navTweaks.IsEnabled = !on; navGames.IsEnabled = !on; navProcs.IsEnabled = !on; navStart.IsEnabled = !on; navInfo.IsEnabled = !on; navBig.IsEnabled = !on; navAuto.IsEnabled = !on;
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


        // ================= WINDOWS AYARLARI =================
        private List<Tweak> tweaks = new List<Tweak>();
        private bool tweaksBuilt = false;

        private static Brush Br(string hex) { return (Brush)new BrushConverter().ConvertFromString(hex); }

        private void BuildTweaks()
        {
            if (tweaksBuilt) return;
            tweaksBuilt = true;
            try
            {
                bool w11 = Tweaks.IsWin11();
                tweaks = TweakData.Build(w11, Tweaks.IsLaptop()).Where(t => !t.Win11Only || w11).ToList();
                string last = null; StackPanel card = null;
                foreach (Tweak t in tweaks)
                {
                    t.Selected = t.Rec;
                    if (t.Group != last)
                    {
                        TextBlock h = new TextBlock { Text = t.Group, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Br("#8C9099"), Margin = new Thickness(8, 16, 0, 6) };
                        tweakPanel.Children.Add(h);
                        card = new StackPanel();
                        Border b = new Border { Background = Br("#1F2127"), BorderBrush = Br("#2B2E34"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Child = card };
                        tweakPanel.Children.Add(b);
                        last = t.Group;
                    }
                    else card.Children.Add(new Border { Height = 1, Background = Br("#2B2E34"), Margin = new Thickness(16, 0, 0, 0) });
                    card.Children.Add(MakeTweakRow(t));
                }
                // Araclar
                tweakPanel.Children.Add(new TextBlock { Text = "Araçlar", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Br("#8C9099"), Margin = new Thickness(8, 16, 0, 6) });
                StackPanel tools = new StackPanel();
                tweakPanel.Children.Add(new Border { Background = Br("#1F2127"), BorderBrush = Br("#2B2E34"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Child = tools });
                tools.Children.Add(ToolRow("Geri yükleme noktası oluştur", "Ayarlardan önce güvenlik ağı. Bir şey bozulursa geri dönebilirsin.", "Oluştur", async delegate
                {
                    SetBusy(true); tweakStatus.Text = "Geri yükleme noktası oluşturuluyor… (birkaç saniye sürebilir)";
                    string r = await Task.Run(() => Tweaks.CreateRestorePoint());
                    SetBusy(false);
                    tweakStatus.Text = r == "ok" ? "Geri yükleme noktası oluşturuldu." : "Geri yükleme noktası oluşturulamadı: " + r;
                }));
                tools.Children.Add(new Border { Height = 1, Background = Br("#2B2E34"), Margin = new Thickness(16, 0, 0, 0) });
                tools.Children.Add(ToolRow("Masaüstünü toparla", "Masaüstündeki dosyaları tek klasöre taşır, hiçbir şey silinmez. Kalabalık masaüstü açılışı yavaşlatır.", "Toparla", async delegate
                {
                    if (MessageBox.Show(this, "Masaüstündeki öğeler 'Masaüstü Dosyalarım' klasörüne taşınacak. Hiçbir şey silinmez. Devam edilsin mi?", "Masaüstünü toparla", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;
                    int moved = 0; string r = "";
                    SetBusy(true);
                    try { r = await Task.Run(() => { int m; string s = Tweaks.TidyDesktop(out m); return s; }); } catch (Exception ex) { r = "Hata: " + ex.Message; }
                    SetBusy(false);
                    tweakStatus.Text = r;
                }));
                tools.Children.Add(new Border { Height = 1, Background = Br("#2B2E34"), Margin = new Thickness(16, 0, 0, 0) });
                tools.Children.Add(ToolRow("Ekran yenileme hızı", "Monitörün daha yüksek hızı destekliyorsa ayarlardan yükselt (Windows bazen eski değere döner).", "Ayarları aç", delegate { try { System.Diagnostics.Process.Start("ms-settings:display-advanced"); } catch { } return Task.FromResult(0); }));
                tools.Children.Add(new Border { Height = 1, Background = Br("#2B2E34"), Margin = new Thickness(16, 0, 0, 0) });
                tools.Children.Add(ToolRow("Grafik ayarları", "Donanım hızlandırmalı GPU zamanlama (HAGS) ve oyun başına ekran kartı seçimi.", "Aç", delegate { try { System.Diagnostics.Process.Start("ms-settings:display-advanced-graphics"); } catch { } return Task.FromResult(0); }));
            }
            catch (Exception ex) { tweakStatus.Text = "Liste oluşturulamadı: " + ex.Message; }
        }

        private UIElement MakeTweakRow(Tweak t)
        {
            Grid g = new Grid { Margin = new Thickness(16, 11, 16, 11) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            CheckBox cb = new CheckBox { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            cb.SetBinding(CheckBox.IsCheckedProperty, new Binding("Selected") { Source = t, Mode = BindingMode.TwoWay });
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = t.Name, FontSize = 14, TextWrapping = TextWrapping.Wrap });
            sp.Children.Add(new TextBlock { Text = t.Desc, FontSize = 12, Foreground = Br("#8C9099"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            Grid.SetColumn(sp, 1);
            g.Children.Add(cb); g.Children.Add(sp);
            return g;
        }

        private UIElement ToolRow(string name, string desc, string btnText, Func<object, Task> action)
        {
            Grid g = new Grid { Margin = new Thickness(16, 11, 16, 11) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = name, FontSize = 14 });
            sp.Children.Add(new TextBlock { Text = desc, FontSize = 12, Foreground = Br("#8C9099"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            Button b = new Button { Content = btnText, Style = (Style)FindResource("Ghost"), Height = 32, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(14, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
            b.Click += async delegate { try { await action(null); } catch (Exception ex) { tweakStatus.Text = "Hata: " + ex.Message; SetBusy(false); } };
            Grid.SetColumn(b, 1);
            g.Children.Add(sp); g.Children.Add(b);
            return g;
        }

        private void BtnPreset_Click(object sender, RoutedEventArgs e)
        {
            BuildTweaks();
            string p = (string)((Button)sender).Tag;
            foreach (Tweak t in tweaks)
            {
                if (p == "rec") t.Selected = t.Rec || t.Video;
                else if (p == "unlost") t.Selected = t.Video;
                else t.Selected = false;
            }
            if (p == "rec") tweakStatus.Text = "Önerilen paket seçildi: Unlost videosundaki her ayar + benim önerilerim. Uygulamadan önce listeyi bir kez gözden geçir.";
            else if (p == "unlost") tweakStatus.Text = "Unlost videosundaki ayarlar seçildi (uygulama kaldırma ve OneDrive dahil).";
            else tweakStatus.Text = "Hepsi kapatıldı.";
        }

        private void BtnApply_Click(object sender, RoutedEventArgs e) { RunTweaks(false); }
        private void BtnRevert_Click(object sender, RoutedEventArgs e) { RunTweaks(true); }

        private async void RunTweaks(bool revert)
        {
            if (busy) return;
            List<Tweak> sel = tweaks.Where(t => t.Selected && !(revert && (t.Id == "debloat" || t.Id == "onedrive"))).ToList();
            if (sel.Count == 0) { MessageBox.Show(this, "Önce en az bir ayarı işaretle.", "PilotSker"); return; }
            string names = string.Join("\n", sel.Select(t => "  - " + t.Name));
            string extra = "";
            if (!revert && sel.Any(t => t.Id == "onedrive")) extra += "\n\nOneDrive kaldırılacak: buluttaki dosyalarının bilgisayarında da durduğundan emin ol!";
            if (!revert && sel.Any(t => t.Id == "debloat")) extra += "\n\nYaklaşık 43 Windows uygulaması kaldırılacak (Posta, Teams, Haberler, Sticky Notes, Copilot vb.).";
            if (!revert && sel.Any(t => t.Id == "memint")) extra += "\n\nBellek Bütünlüğü kapanınca güvenlik azalır; Valorant gibi oyunların hile koruması çalışmayabilir.";
            if (sel.Any(t => t.Explorer)) extra += "\n\nDosya Gezgini kısa süre yeniden başlatılacak (açık klasör pencereleri kapanır).";
            if (!revert) extra += "\n\nÖnce otomatik bir geri yükleme noktası oluşturulacak.";
            string verb = revert ? "geri alınacak" : "uygulanacak";
            if (MessageBox.Show(this, "Şu ayarlar " + verb + ":\n\n" + names + extra + "\n\nDevam edilsin mi?", "Onay", MessageBoxButton.YesNo, MessageBoxImage.Question) != MessageBoxResult.Yes) return;

            SetBusy(true);
            List<string> ok = new List<string>(), fail = new List<string>(), notes = new List<string>();
            bool needRestart = false, needExplorer = false, needSignout = false, restoreOk = true;
            try
            {
                if (!revert)
                {
                    tweakStatus.Text = "Geri yükleme noktası oluşturuluyor…";
                    restoreOk = (await Task.Run(() => Tweaks.CreateRestorePoint())) == "ok";
                }
                foreach (Tweak t in sel)
                {
                    tweakStatus.Text = t.Name + "…";
                    Tweak tt = t;
                    try
                    {
                        string note = await Task.Run(() =>
                        {
                            if (revert) { Tweaks.Revert(tt); return (string)null; }
                            return Tweaks.Apply(tt);
                        });
                        ok.Add(t.Name);
                        if (note != null) notes.Add(note);
                        if (t.Restart) needRestart = true;
                        if (t.Explorer) needExplorer = true;
                        if (t.Signout) needSignout = true;
                    }
                    catch (Exception ex) { fail.Add(t.Name + " (" + ex.Message + ")"); }
                }
                if (needExplorer) await Task.Run(() => Tweaks.RestartExplorer());
            }
            catch (Exception ex) { fail.Add("Genel hata: " + ex.Message); }
            string res = "Tamamlanan: " + ok.Count;
            if (!revert && !restoreOk) res += "\n(Geri yükleme noktası oluşturulamadı, ayarlar yine de uygulandı.)";
            foreach (string n in notes) res += "\n" + n;
            if (fail.Count > 0) res += "\nBaşarısız: " + string.Join("; ", fail);
            if (needRestart) res += "\nBazı ayarlar için bilgisayarı yeniden başlat.";
            if (needSignout) res += "\nGörsel efekt / fare ayarı için oturumu kapatıp tekrar aç.";
            tweakStatus.Text = res.Replace("\n", "  |  ");
            SetBusy(false);
            MessageBox.Show(this, res, "PilotSker", MessageBoxButton.OK, fail.Count > 0 ? MessageBoxImage.Warning : MessageBoxImage.Information);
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
