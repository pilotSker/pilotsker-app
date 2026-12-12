using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace PilotSker
{
    public partial class MainWindow : Window
    {
        private bool gamesBuilt = false;
        private TextBlock gameStateText;
        private StackPanel gameListPanel, suspListPanel;
        private static readonly string[] RecSuspend = new string[] { "OneDrive", "Dropbox", "GoogleDriveFS", "Teams", "ms-teams", "Skype", "Slack", "Zoom", "AdobeCollabSync", "AdobeUpdateService", "GoogleCrashHandler", "EpicWebHelper" };

        private Border GCard(StackPanel inner)
        {
            return new Border { Background = Br("#1F2127"), BorderBrush = Br("#2B2E34"), BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(14), Child = inner };
        }
        private TextBlock GHead(string t) { return new TextBlock { Text = t, FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Br("#8C9099"), Margin = new Thickness(8, 18, 0, 6) }; }
        private UIElement GSep() { return new Border { Height = 1, Background = Br("#2B2E34"), Margin = new Thickness(16, 0, 0, 0) }; }

        private UIElement OptRow(string name, string desc, bool value, Action<bool> set)
        {
            Grid g = new Grid { Margin = new Thickness(16, 11, 16, 11) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            CheckBox cb = new CheckBox { IsChecked = value, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            cb.Checked += delegate { set(true); };
            cb.Unchecked += delegate { set(false); };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = name, FontSize = 14, TextWrapping = TextWrapping.Wrap });
            if (!string.IsNullOrEmpty(desc)) sp.Children.Add(new TextBlock { Text = desc, FontSize = 12, Foreground = Br("#8C9099"), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
            Grid.SetColumn(sp, 1);
            g.Children.Add(cb); g.Children.Add(sp);
            return g;
        }

        private void RefreshGameState()
        {
            if (gameStateText == null) return;
            if (App.Engine.Active) gameStateText.Text = "Şu an hızlandırılıyor: " + App.Engine.Game + (App.Engine.SuspendedCount > 0 ? "  •  " + App.Engine.SuspendedCount + " uygulama uyutuldu" : "") + (App.Engine.FreedMB > 0 ? "  •  ~" + App.Engine.FreedMB + " MB RAM boşaltıldı" : "");
            else if (Settings.Engine) gameStateText.Text = "Oyun bekleniyor. Bir oyun açtığında otomatik hızlandırılacak.";
            else gameStateText.Text = "Otomatik hızlandırma kapalı. Aşağıdan açabilirsin.";
        }

        private void BuildGames()
        {
            if (gamesBuilt) return;
            gamesBuilt = true;
            try
            {
                App.Engine.StateChanged += delegate { Dispatcher.BeginInvoke(new Action(RefreshGameState)); };

                // Durum
                StackPanel st = new StackPanel();
                gameStateText = new TextBlock { Margin = new Thickness(18, 14, 18, 14), FontSize = 14, TextWrapping = TextWrapping.Wrap };
                st.Children.Add(gameStateText);
                gamesPanel.Children.Add(GCard(st));

                // Genel
                gamesPanel.Children.Add(GHead("Genel"));
                StackPanel gen = new StackPanel();
                gen.Children.Add(OptRow("Oyun açılınca otomatik hızlandır", "Oyunu bulur, arka planı hafifletir, kapanınca her şeyi eski haline getirir. Pencereyi kapatsan da tepsiden çalışmaya devam eder.", Settings.Engine, delegate (bool v)
                {
                    Settings.Engine = v; Settings.Save();
                    if (v) App.Engine.Start(); else App.Engine.Stop();
                    RefreshGameState();
                }));
                gen.Children.Add(GSep());
                gen.Children.Add(OptRow("Windows açılınca arka planda başlat", "Bilgisayarı açtığında pencere açılmadan sadece oyun motoru çalışır (tepside simge görünür).", Settings.Startup, delegate (bool v)
                {
                    string msg; bool ok = Startup.Set(v, out msg);
                    if (v && !ok) { Settings.Startup = false; }
                    else Settings.Startup = v;
                    Settings.Save();
                    MessageBox.Show(this, msg, "PilotSker", MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
                }));
                gamesPanel.Children.Add(GCard(gen));

                // Secenekler
                gamesPanel.Children.Add(GHead("Oyun başlayınca yapılacaklar"));
                StackPanel opt = new StackPanel();
                opt.Children.Add(OptRow("Oyunu kendisi bul", "Bilinen oyunlar ve Steam/Epic/Riot gibi oyun klasörlerindeki programlar otomatik algılanır.", Settings.AutoDetect, delegate (bool v) { Settings.AutoDetect = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Oyun önceliğini yükselt", "Oyun işlemcide öne geçer.", Settings.Prio, delegate (bool v) { Settings.Prio = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Nihai Performans güç planı", "Oyun boyunca güç planı en yükseğe alınır, kapanınca eskisine döner. Dizüstünde pil çabuk biter.", Settings.Power, delegate (bool v) { Settings.Power = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Arka plan programlarını uyut", "Aşağıdaki listedeki programlar oyun boyunca dondurulur, oyun kapanınca devam eder.", Settings.Suspend, delegate (bool v) { Settings.Suspend = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Boşta duran RAM'i serbest bırak", "Diğer programların kullanmadığı belleği oyuna açar.", Settings.Trim, delegate (bool v) { Settings.Trim = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Tarayıcıları düşük öncelikle çalıştır", "Chrome, Edge, Firefox gibi tarayıcılar oyunu yavaşlatmaz (açık kalır).", Settings.LowPrio, delegate (bool v) { Settings.LowPrio = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Windows Update ve Arama'yı geçici durdur", "Oyun sırasında arka plan indirme/indeksleme durur, oyun kapanınca geri başlar.", Settings.Svc, delegate (bool v) { Settings.Svc = v; Settings.Save(); }));
                opt.Children.Add(GSep());
                opt.Children.Add(OptRow("Sağ üstte bildirim göster", "\"Oyun optimize ediliyor\" bildirimi. Tam ekran (özel mod) oyunlarda görünmeyebilir; pencereli tam ekranda görünür.", Settings.Toast, delegate (bool v) { Settings.Toast = v; Settings.Save(); }));
                gamesPanel.Children.Add(GCard(opt));

                // Elle oyunlar
                gamesPanel.Children.Add(GHead("Elle eklenen oyunlar"));
                gamesPanel.Children.Add(AddBox("Oyunun işlem adı (örn: cs2, valorant, GTA5)", null, delegate (string n) { AddTo(Settings.Games, n); RebuildLists(); }));
                gameListPanel = new StackPanel();
                gamesPanel.Children.Add(gameListPanel);
                gamesPanel.Children.Add(new TextBlock { Text = "Çoğu oyun zaten kendiliğinden bulunur. Bulunmayan bir oyun için işlem adını (Görev Yöneticisi'ndeki ad) buraya yaz.", Foreground = Br("#8C9099"), FontSize = 12, Margin = new Thickness(8, 8, 0, 0), TextWrapping = TextWrapping.Wrap });

                // Uyutulacaklar
                gamesPanel.Children.Add(GHead("Oyun sırasında uyutulacak programlar"));
                gamesPanel.Children.Add(AddBox("Program işlem adı (örn: OneDrive)", "Önerilenleri ekle", delegate (string n) { if (n == null) { foreach (string r in RecSuspend) AddTo(Settings.SuspendList, r); } else AddTo(Settings.SuspendList, n); RebuildLists(); }));
                suspListPanel = new StackPanel();
                gamesPanel.Children.Add(suspListPanel);
                gamesPanel.Children.Add(new TextBlock { Text = "Uyutulan program oyun kapanınca kendiliğinden uyanır. Ses/sohbet programlarını (Discord vb.) listeye ekleme.", Foreground = Br("#8C9099"), FontSize = 12, Margin = new Thickness(8, 8, 0, 14), TextWrapping = TextWrapping.Wrap });

                RebuildLists();
                RefreshGameState();
            }
            catch (Exception ex) { gamesPanel.Children.Add(new TextBlock { Text = "Sayfa oluşturulamadı: " + ex.Message, Foreground = Br("#F87171"), TextWrapping = TextWrapping.Wrap }); }
        }

        private static void AddTo(List<string> list, string raw)
        {
            string n = (raw ?? "").Trim();
            if (n.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)) n = n.Substring(0, n.Length - 4);
            if (n.Length == 0 || list.Any(x => string.Equals(x, n, StringComparison.OrdinalIgnoreCase))) return;
            list.Add(n);
            Settings.Save();
        }

        // extraBtn null degilse ikinci bir "Onerilenleri ekle" dugmesi; callback'e null verilirse onerilenleri ekler
        private UIElement AddBox(string hint, string extraBtn, Action<string> add)
        {
            Grid g = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            TextBox tb = new TextBox { Height = 34, Padding = new Thickness(8, 6, 8, 0), ToolTip = hint, Background = Br("#2B2E35"), Foreground = Br("#F4F5F7"), CaretBrush = Br("#F4F5F7"), BorderThickness = new Thickness(0) };
            Button b = new Button { Content = "Ekle", Style = (Style)FindResource("Primary"), Height = 34, Padding = new Thickness(18, 0, 18, 0), Margin = new Thickness(8, 0, 0, 0) };
            Grid.SetColumn(b, 1);
            b.Click += delegate { if (tb.Text.Trim().Length > 0) { add(tb.Text); tb.Text = ""; } };
            tb.KeyDown += delegate (object s, System.Windows.Input.KeyEventArgs e) { if (e.Key == System.Windows.Input.Key.Enter && tb.Text.Trim().Length > 0) { add(tb.Text); tb.Text = ""; } };
            g.Children.Add(tb); g.Children.Add(b);
            if (extraBtn != null)
            {
                Button e2 = new Button { Content = extraBtn, Style = (Style)FindResource("Ghost"), Height = 34, Padding = new Thickness(14, 0, 14, 0), Margin = new Thickness(8, 0, 0, 0) };
                Grid.SetColumn(e2, 2);
                e2.Click += delegate { add(null); };
                g.Children.Add(e2);
            }
            TextBlock ph = new TextBlock { Text = hint, Foreground = Br("#6B6F78"), IsHitTestVisible = false, Margin = new Thickness(10, 7, 0, 0), FontSize = 13 };
            tb.TextChanged += delegate { ph.Visibility = tb.Text.Length == 0 ? Visibility.Visible : Visibility.Collapsed; };
            Grid.SetColumn(ph, 0); g.Children.Add(ph);
            return g;
        }

        private void RebuildLists()
        {
            FillNameList(gameListPanel, Settings.Games, "Henüz elle eklenmiş oyun yok.");
            FillNameList(suspListPanel, Settings.SuspendList, "Liste boş.");
        }

        private void FillNameList(StackPanel panel, List<string> list, string empty)
        {
            panel.Children.Clear();
            if (list.Count == 0) { panel.Children.Add(new TextBlock { Text = empty, Foreground = Br("#8C9099"), FontSize = 12, Margin = new Thickness(8, 0, 0, 0) }); return; }
            StackPanel inner = new StackPanel();
            bool first = true;
            foreach (string n in list.ToArray())
            {
                if (!first) inner.Children.Add(GSep());
                first = false;
                Grid g = new Grid { Margin = new Thickness(16, 8, 16, 8) };
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                g.Children.Add(new TextBlock { Text = n, VerticalAlignment = VerticalAlignment.Center });
                string name = n;
                Button rm = new Button { Content = "Kaldır", Style = (Style)FindResource("Ghost"), Foreground = Br("#F87171"), Height = 28, Padding = new Thickness(12, 0, 12, 0) };
                rm.Click += delegate { list.RemoveAll(x => string.Equals(x, name, StringComparison.OrdinalIgnoreCase)); Settings.Save(); RebuildLists(); };
                Grid.SetColumn(rm, 1);
                g.Children.Add(rm);
                inner.Children.Add(g);
            }
            panel.Children.Add(GCard(inner));
        }
    }
}
