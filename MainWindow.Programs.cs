using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;

namespace PilotSker
{
    public partial class MainWindow : Window
    {
        private bool procsBuilt = false, startBuilt = false;

        private TextBlock Muted(string t, double size) { return new TextBlock { Text = t, FontSize = size, Foreground = Br("#8C9099"), TextWrapping = TextWrapping.Wrap }; }

        // ---------------- PROGRAMLAR ----------------
        private async void LoadProcs()
        {
            if (!procsBuilt) { procsBuilt = true; btnRefProc.Click += delegate { LoadProcs(); }; }
            procList.Children.Clear();
            procList.Children.Add(Muted("Yükleniyor…", 13));
            List<ProcGroup> groups = await Task.Run(() => Programs.Top(15));
            procList.Children.Clear();
            if (groups.Count == 0) { procList.Children.Add(Muted("Gösterilecek program yok.", 13)); return; }
            StackPanel inner = new StackPanel();
            bool first = true;
            foreach (ProcGroup p in groups)
            {
                if (!first) inner.Children.Add(GSep());
                first = false;
                Grid g = new Grid { Margin = new Thickness(16, 9, 16, 9) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                StackPanel left = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                left.Children.Add(new TextBlock { Text = p.Name + (p.Count > 1 ? "   (" + p.Count + " işlem)" : ""), FontSize = 14 });
                if (p.Title.Length > 0) left.Children.Add(new TextBlock { Text = p.Title, FontSize = 12, Foreground = Br("#8C9099"), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 380, Margin = new Thickness(0, 2, 0, 0) });
                StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                right.Children.Add(new TextBlock { Text = Cleaner.FormatSize(p.Mem), FontWeight = FontWeights.SemiBold, VerticalAlignment = VerticalAlignment.Center, Width = 84, TextAlignment = TextAlignment.Right });
                string name = p.Name;
                Button bp = new Button { Content = "Öncelik ↑", Style = (Style)FindResource("Ghost"), Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(10, 0, 0, 0) };
                bp.Click += delegate { int c = Programs.Boost(name); procStatus.Text = name + " önceliği Yüksek yapıldı (" + c + " işlem)."; };
                Button bk = new Button { Content = "Kapat", Style = (Style)FindResource("Ghost"), Foreground = Br("#F87171"), Height = 28, Padding = new Thickness(12, 0, 12, 0), Margin = new Thickness(8, 0, 0, 0) };
                bk.Click += async delegate
                {
                    if (MessageBox.Show(this, name + " kapatılacak. Kaydedilmemiş işler kaybolabilir.\n\nDevam edilsin mi?", "Programı kapat", MessageBoxButton.YesNo, MessageBoxImage.Warning) != MessageBoxResult.Yes) return;
                    bool ok = await Task.Run(() => Programs.Kill(name));
                    if (!ok) MessageBox.Show(this, "Kapatılamadı: " + name, "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning);
                    await Task.Delay(500);
                    LoadProcs();
                };
                right.Children.Add(bp); right.Children.Add(bk);
                Grid.SetColumn(right, 1);
                g.Children.Add(left); g.Children.Add(right);
                inner.Children.Add(g);
            }
            procList.Children.Add(GCard(inner));
        }

        // ---------------- BASLANGIC ----------------
        private async void LoadStartup()
        {
            if (!startBuilt) { startBuilt = true; btnRefStart.Click += delegate { LoadStartup(); }; }
            startList.Children.Clear();
            startList.Children.Add(Muted("Yükleniyor…", 13));
            List<StartItem> items = await Task.Run(() => StartupApps.Load());
            startList.Children.Clear();
            if (items.Count == 0) { startList.Children.Add(Muted("Başlangıç programı bulunamadı.", 13)); return; }
            StackPanel inner = new StackPanel();
            bool first = true;
            foreach (StartItem s in items)
            {
                if (!first) inner.Children.Add(GSep());
                first = false;
                Grid g = new Grid { Margin = new Thickness(16, 10, 16, 10) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                CheckBox cb = new CheckBox { IsChecked = s.Enabled, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
                StartItem it = s;
                cb.Click += delegate
                {
                    bool want = cb.IsChecked == true;
                    try { StartupApps.SetEnabled(it.Name, it.Location, want); }
                    catch { cb.IsChecked = !want; MessageBox.Show(this, "Değiştirilemedi: " + it.Name, "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning); }
                };
                StackPanel sp = new StackPanel();
                sp.Children.Add(new TextBlock { Text = s.Name, FontSize = 14 });
                sp.Children.Add(new TextBlock { Text = s.Command, FontSize = 12, Foreground = Br("#8C9099"), TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 560, Margin = new Thickness(0, 2, 0, 0) });
                Grid.SetColumn(sp, 1);
                g.Children.Add(cb); g.Children.Add(sp);
                inner.Children.Add(g);
            }
            startList.Children.Add(GCard(inner));
        }
    }
}
