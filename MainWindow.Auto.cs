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
        private bool autoBuilt = false;
        private int pillGroup = 0;
        private TextBlock autoInfo;
        private List<RadioButton> timePills = new List<RadioButton>();

        private Border MakePills(string[] labels, string[] values, string selected, Action<string> onChange, List<RadioButton> keep)
        {
            pillGroup++;
            string gn = "pill" + pillGroup;
            StackPanel sp = new StackPanel { Orientation = Orientation.Horizontal };
            Border b = new Border { CornerRadius = new CornerRadius(12), Padding = new Thickness(3), Background = Br("#2B2E35"), HorizontalAlignment = HorizontalAlignment.Left, Child = sp };
            for (int i = 0; i < labels.Length; i++)
            {
                string v = values[i];
                RadioButton rb = new RadioButton { Content = labels[i], GroupName = gn, Style = (Style)FindResource("Pill"), IsChecked = v == selected };
                rb.Checked += delegate { onChange(v); };
                sp.Children.Add(rb);
                if (keep != null) keep.Add(rb);
            }
            return b;
        }

        private void RefreshAutoInfo()
        {
            if (autoInfo == null) return;
            bool on = Maintenance.TaskExists();
            string last = Maintenance.LastRun();
            autoInfo.Text = (on ? "Aktif." : "Kapalı.") + (last != null ? "  Son otomatik temizlik: " + last : "") +
                "\nOtomatik temizlik, Temizlik sayfasında varsayılan açık olan öğeleri temizler (geri dönüşüm kutusu ve GPU shader önbelleği dahil değil).";
        }

        private void BuildAuto()
        {
            if (autoBuilt) { RefreshAutoInfo(); return; }
            autoBuilt = true;
            StackPanel g = new StackPanel();
            string[] fl = { "Kapalı", "Günlük", "Haftalık", "Aylık" };
            string[] fv = { "OFF", "DAILY", "WEEKLY", "MONTHLY" };
            string[] tl = { "09:00", "13:00", "20:00", "23:00" };

            Grid r1 = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            r1.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel l1 = new StackPanel();
            l1.Children.Add(new TextBlock { Text = "Ne sıklıkla temizlensin?", FontSize = 14 });
            l1.Children.Add(Muted("Bilgisayar o saatte kapalıysa, açılınca ilk fırsatta çalışır.", 12));
            Border p1 = MakePills(fl, fv, Settings.AutoFreq, delegate (string v) { ApplyAuto(v, Settings.AutoTime); }, null);
            Grid.SetColumn(p1, 1);
            r1.Children.Add(l1); r1.Children.Add(p1);
            g.Children.Add(r1);
            g.Children.Add(GSep());

            Grid r2 = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            r2.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel l2 = new StackPanel();
            l2.Children.Add(new TextBlock { Text = "Saat kaçta?", FontSize = 14 });
            l2.Children.Add(Muted("Bilgisayarı kullanmadığın bir saati seç.", 12));
            Border p2 = MakePills(tl, tl, Settings.AutoTime, delegate (string v) { Settings.AutoTime = v; Settings.Save(); if (Settings.AutoFreq != "OFF") ApplyAuto(Settings.AutoFreq, v); }, timePills);
            foreach (RadioButton rb in timePills) rb.IsEnabled = Settings.AutoFreq != "OFF";
            Grid.SetColumn(p2, 1);
            r2.Children.Add(l2); r2.Children.Add(p2);
            g.Children.Add(r2);
            g.Children.Add(GSep());

            Grid r3 = new Grid { Margin = new Thickness(16, 12, 16, 12) };
            r3.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            r3.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            StackPanel l3 = new StackPanel();
            l3.Children.Add(new TextBlock { Text = "Şimdi bir kez çalıştır", FontSize = 14 });
            l3.Children.Add(Muted("Varsayılan listeyi hemen temizler.", 12));
            Button now = new Button { Content = "Şimdi temizle", Style = (Style)FindResource("Ghost"), Height = 32, Padding = new Thickness(14, 0, 14, 0) };
            now.Click += async delegate
            {
                if (busy) return;
                SetBusy(true); autoInfo.Text = "Temizleniyor…";
                long f = await Task.Run(() => Maintenance.RunAutoClean());
                SetBusy(false);
                RefreshAutoInfo();
                autoInfo.Text = Cleaner.FormatSize(f) + " yer açıldı.\n" + autoInfo.Text;
            };
            Grid.SetColumn(now, 1);
            r3.Children.Add(l3); r3.Children.Add(now);
            g.Children.Add(r3);

            autoPanel.Children.Add(GCard(g));
            autoInfo = new TextBlock { Foreground = Br("#8C9099"), FontSize = 12, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(8, 12, 0, 0) };
            autoPanel.Children.Add(autoInfo);
            RefreshAutoInfo();
        }

        private async void ApplyAuto(string freq, string time)
        {
            Settings.AutoFreq = freq; Settings.AutoTime = time; Settings.Save();
            foreach (RadioButton rb in timePills) rb.IsEnabled = freq != "OFF";
            string msg = "";
            bool ok = await Task.Run(() => { string m; bool r = Maintenance.SetTask(freq, time, out m); msg = m; return r; });
            RefreshAutoInfo();
            if (!ok) MessageBox.Show(this, msg, "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning);
        }

        // ---------------- ILK ACILIS SIHIRBAZI ----------------
        private string onbFreq = "WEEKLY";
        private bool onbEngine = true;

        private void ShowOnboarding()
        {
            onbList.Children.Clear();
            StackPanel a = new StackPanel { Margin = new Thickness(0, 0, 0, 14) };
            a.Children.Add(new TextBlock { Text = "Otomatik temizlik", FontSize = 15, FontWeight = FontWeights.SemiBold });
            a.Children.Add(Muted("Bilgisayar arka planda, belirlediğin sıklıkta kendiliğinden temizlensin.", 12));
            Border p = MakePills(new[] { "Kapalı", "Haftalık", "Aylık" }, new[] { "OFF", "WEEKLY", "MONTHLY" }, onbFreq, delegate (string v) { onbFreq = v; }, null);
            p.Margin = new Thickness(0, 8, 0, 0);
            a.Children.Add(p);
            onbList.Children.Add(a);
            StackPanel b = new StackPanel();
            CheckBox cb = new CheckBox { IsChecked = true, Content = "Oyun açılınca otomatik hızlandır (Windows açılınca arka planda başlasın)", Foreground = Br("#F4F5F7"), FontSize = 14 };
            cb.Checked += delegate { onbEngine = true; };
            cb.Unchecked += delegate { onbEngine = false; };
            b.Children.Add(cb);
            b.Children.Add(Muted("Oyunu kendisi bulur, arka planı hafifletir, kapanınca eski haline getirir. Sağ üstte bildirim gösterir.", 12));
            onbList.Children.Add(b);
            onboard.Visibility = Visibility.Visible;
        }

        private async void BtnOnbDone_Click(object sender, RoutedEventArgs e)
        {
            btnOnbDone.IsEnabled = false;
            string freq = onbFreq; bool eng = onbEngine;
            Settings.FirstRunDone = true; Settings.AutoFreq = freq; Settings.Engine = eng; Settings.Startup = eng;
            Settings.Save();
            List<string> problems = new List<string>();
            await Task.Run(() =>
            {
                string m;
                if (freq != "OFF" && !Maintenance.SetTask(freq, Settings.AutoTime, out m)) { Settings.AutoFreq = "OFF"; problems.Add(m); }
                if (eng && !Startup.Set(true, out m)) { Settings.Startup = false; problems.Add(m); }
            });
            Settings.Save();
            if (eng) App.Engine.Start();
            onboard.Visibility = Visibility.Collapsed;
            btnOnbDone.IsEnabled = true;
            if (problems.Count > 0) MessageBox.Show(this, string.Join("\n", problems), "PilotSker", MessageBoxButton.OK, MessageBoxImage.Warning);
        }
    }
}
