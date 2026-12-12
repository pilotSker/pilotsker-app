using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;

namespace PilotSker
{
    // Sag ustte beliren kucuk bildirim. Odak calmaz, tiklamayi gecirir (oyunu bolmez).
    public class ToastWindow : Window
    {
        [DllImport("user32.dll")] private static extern int GetWindowLong(IntPtr h, int i);
        [DllImport("user32.dll")] private static extern int SetWindowLong(IntPtr h, int i, int v);
        private static ToastWindow current;
        private DispatcherTimer holdTimer;

        private ToastWindow(string title, string body)
        {
            WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
            Topmost = true; ShowInTaskbar = false; ShowActivated = false; ResizeMode = ResizeMode.NoResize;
            SizeToContent = SizeToContent.Height; Width = 390; Opacity = 0;
            Rect wa = SystemParameters.WorkArea;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = wa.Right - 390 - 18; Top = wa.Top + 18;
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = new SolidColorBrush(Color.FromRgb(242, 242, 247)) });
            sp.Children.Add(new TextBlock { Text = body, FontSize = 12, Foreground = new SolidColorBrush(Color.FromRgb(160, 160, 168)), TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 3, 0, 0) });
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            System.Windows.Shapes.Ellipse dot = new System.Windows.Shapes.Ellipse { Width = 12, Height = 12, Fill = new SolidColorBrush(Color.FromRgb(48, 209, 88)), Margin = new Thickness(0, 4, 14, 0), VerticalAlignment = VerticalAlignment.Top };
            Grid.SetColumn(sp, 1);
            g.Children.Add(dot); g.Children.Add(sp);
            Content = new Border
            {
                Background = new SolidColorBrush(Color.FromRgb(44, 44, 46)), BorderBrush = new SolidColorBrush(Color.FromRgb(72, 72, 74)),
                BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(16), Padding = new Thickness(18, 14, 18, 14), Child = g
            };
            SourceInitialized += delegate
            {
                IntPtr h = new WindowInteropHelper(this).Handle;
                int ex = GetWindowLong(h, -20);
                SetWindowLong(h, -20, ex | 0x08000000 | 0x00000080 | 0x00000008 | 0x00000020); // NOACTIVATE|TOOLWINDOW|TOPMOST|TRANSPARENT
            };
        }

        public static void Popup(string title, string body, int ms)
        {
            try
            {
                if (current != null) { try { current.Close(); } catch { } current = null; }
                ToastWindow t = new ToastWindow(title, body);
                current = t;
                t.Show();
                t.BeginAnimation(UIElement.OpacityProperty, new DoubleAnimation(0, 0.97, TimeSpan.FromMilliseconds(220)));
                t.holdTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(ms) };
                t.holdTimer.Tick += delegate
                {
                    t.holdTimer.Stop();
                    DoubleAnimation fade = new DoubleAnimation(0, TimeSpan.FromMilliseconds(300));
                    fade.Completed += delegate { try { t.Close(); } catch { } if (current == t) current = null; };
                    t.BeginAnimation(UIElement.OpacityProperty, fade);
                };
                t.holdTimer.Start();
            }
            catch { }
        }
    }
}
