using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace PilotSker
{
    public partial class MainWindow : Window
    {
        // ---------------- SISTEM BILGISI ----------------
        private bool infoBuilding = false, infoBuilt = false;
        private List<InfoSection> infoData;
        private readonly Dictionary<string, TextBlock> liveBlocks = new Dictionary<string, TextBlock>();
        private DispatcherTimer infoTimer;

        private async void BuildInfo()
        {
            if (infoBuilt || infoBuilding) { StartInfoTimer(); return; }
            infoBuilding = true;
            sysList.Children.Add(Muted("Donanım bilgileri okunuyor…", 13));
            infoData = await Task.Run(() => SysInfo.Load());
            sysList.Children.Clear();
            foreach (InfoSection sec in infoData)
            {
                sysList.Children.Add(GHead(sec.Title));
                StackPanel inner = new StackPanel();
                bool first = true;
                foreach (InfoRow r in sec.Rows)
                {
                    if (!first) inner.Children.Add(GSep());
                    first = false;
                    if (r.Bar >= 0)
                    {
                        StackPanel sp = new StackPanel { Margin = new Thickness(16, 10, 16, 12) };
                        sp.Children.Add(new TextBlock { Text = r.Label, FontSize = 13, TextWrapping = TextWrapping.Wrap });
                        ProgressBar pb = new ProgressBar { Style = (Style)FindResource("Bar"), Value = r.Bar, Margin = new Thickness(0, 8, 0, 0) };
                        if (r.Bar >= 90) pb.Foreground = Br("#F87171"); else if (r.Bar >= 75) pb.Foreground = Br("#FBBF24");
                        sp.Children.Add(pb);
                        inner.Children.Add(sp);
                        continue;
                    }
                    Grid g = new Grid { Margin = new Thickness(16, 10, 16, 10) };
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                    g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    TextBlock l = new TextBlock { Text = r.Label, FontSize = 13 };
                    TextBlock v = new TextBlock { Text = r.Value, FontSize = 13, Foreground = Br("#8C9099"), TextAlignment = TextAlignment.Right, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(24, 0, 0, 0) };
                    Grid.SetColumn(v, 1);
                    g.Children.Add(l); g.Children.Add(v);
                    inner.Children.Add(g);
                    if (r.Key != null) liveBlocks[r.Key] = v;
                }
                sysList.Children.Add(GCard(inner));
            }
            infoBuilt = true; infoBuilding = false;
            btnCopy.Click += BtnCopy_Click;
            StartInfoTimer();
        }

        private void StartInfoTimer()
        {
            if (infoTimer == null)
            {
                infoTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(2000) };
                infoTimer.Tick += async delegate
                {
                    if (!infoBuilt || pgInfo.Visibility != Visibility.Visible || !IsVisible) return;
                    Dictionary<string, string> d = await Task.Run(() => SysInfo.Live());
                    foreach (KeyValuePair<string, string> kv in d) { TextBlock tb; if (liveBlocks.TryGetValue(kv.Key, out tb)) tb.Text = kv.Value; }
                };
            }
            infoTimer.Start();
        }

        private void StopInfoTimer() { if (infoTimer != null) infoTimer.Stop(); }

        private void BtnCopy_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("PilotSker sistem raporu  -  " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
                foreach (InfoSection sec in infoData)
                {
                    sb.AppendLine(); sb.AppendLine("[" + sec.Title + "]");
                    foreach (InfoRow r in sec.Rows)
                    {
                        string val = r.Key != null && liveBlocks.ContainsKey(r.Key) ? liveBlocks[r.Key].Text : r.Value;
                        sb.AppendLine(r.Bar >= 0 ? r.Label : r.Label + ": " + val);
                    }
                }
                Clipboard.SetText(sb.ToString());
                btnCopy.Content = "Kopyalandı ✓";
            }
            catch { MessageBox.Show(this, "Rapor kopyalanamadı.", "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning); }
        }

        // ---------------- BUYUK DOSYALAR ----------------
        private bool bigWired = false;
        private BigScan bigScan;
        private CancellationTokenSource bigCts;

        private void WireBig()
        {
            if (bigWired) return;
            bigWired = true;
            btnBigScan.Click += async delegate
            {
                if (busy) return;
                SetBusy(true);
                bigList.Children.Clear();
                bigScan = new BigScan();
                bigCts = new CancellationTokenSource();
                DispatcherTimer tick = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(400) };
                tick.Tick += delegate { bigStatus.Text = "Taranıyor…  " + bigScan.Scanned + " klasör tarandı, " + bigScan.Found + " büyük dosya bulundu."; };
                tick.Start();
                BigScan sc = bigScan;
                string root = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
                CancellationToken ct = bigCts.Token;
                await Task.Run(() => sc.Run(root, ct));
                tick.Stop();
                List<BigFile> items = sc.Top(50);
                bigStatus.Text = "Tarama bitti: " + items.Count + " büyük dosya listelendi.";
                ShowBig(items);
                SetBusy(false);
            };
        }

        private void ShowBig(List<BigFile> items)
        {
            bigList.Children.Clear();
            if (items.Count == 0) { bigList.Children.Add(Muted("100 MB üstü dosya bulunamadı.", 13)); return; }
            StackPanel inner = new StackPanel();
            bool first = true;
            foreach (BigFile it in items)
            {
                if (!first) inner.Children.Add(GSep());
                first = false;
                Grid g = new Grid { Margin = new Thickness(16, 9, 16, 9) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                StackPanel left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                left.Children.Add(new TextBlock { Text = System.IO.Path.GetFileName(it.Path), FontSize = 14, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 380 });
                left.Children.Add(new TextBlock { Text = System.IO.Path.GetDirectoryName(it.Path), FontSize = 12, Foreground = Br("#8C9099"), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 380, Margin = new Thickness(0, 2, 0, 0) });
                StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                right.Children.Add(new TextBlock { Text = Cleaner.FormatSize(it.Size), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Width = 84, TextAlignment = TextAlignment.Right });
                string path = it.Path;
                Button bs = new Button { Content = "Göster", Style = (Style)FindResource("Ghost"), Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(10, 0, 0, 0) };
                bs.Click += delegate { try { System.Diagnostics.Process.Start("explorer.exe", "/select,\"" + path + "\""); } catch { } };
                Button bd = new Button { Content = "Sil", Style = (Style)FindResource("Ghost"), Foreground = Br("#F87171"), Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(8, 0, 0, 0) };
                Grid row = g;
                bd.Click += delegate
                {
                    if (MessageBox.Show(this, "Bu dosya Geri Dönüşüm Kutusu'na taşınacak:\n\n" + path, "Dosyayı sil", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    try
                    {
                        Microsoft.VisualBasic.FileIO.FileSystem.DeleteFile(path, Microsoft.VisualBasic.FileIO.UIOption.OnlyErrorDialogs, Microsoft.VisualBasic.FileIO.RecycleOption.SendToRecycleBin);
                        row.IsEnabled = false; row.Opacity = 0.35;
                    }
                    catch { MessageBox.Show(this, "Dosya silinemedi (kullanımda olabilir).", "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning); }
                };
                right.Children.Add(bs); right.Children.Add(bd);
                Grid.SetColumn(right, 1);
                g.Children.Add(left); g.Children.Add(right);
                inner.Children.Add(g);
            }
            bigList.Children.Add(GCard(inner));
        }
    }
}
