using System;
using System.Collections.Generic;

namespace PilotSker
{
    // Otomatik uretildi: eski PowerShell surumundeki ayar listesinden.
    public static partial class TweakData
    {
        private static RegVal R(string k, string n, string a, string r, string t) { return new RegVal { Key = k, Name = n, Apply = a, Revert = r, Type = t }; }

        public static List<Tweak> Build(bool win11, bool laptop)
        {
            List<Tweak> l = new List<Tweak>();
            Tweak t;
            t = new Tweak { Id = "power", Group = "Güç ve Bellek", Name = "Nihai Performans güç planı", Desc = "İşlemciyi beklemeden tam hızda tutar. Dizüstünde pil çabuk biter, fan çok çalışır.", Rec = (!laptop), Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "nosleep", Group = "Güç ve Bellek", Name = "Ekran ve uyku modu hiç kapanmasın (prizdeyken)", Desc = "Masaüstü için; oyun ve indirme sırasında kesinti olmaz.", Rec = true, Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "memcomp", Group = "Güç ve Bellek", Name = "Bellek sıkıştırmayı kapat", Desc = "RAM sıkıştırmasını durdurur, işlemci yükü azalır. 12 GB altı RAM için önerilmez. Yeniden başlatma gerekir.", Rec = false, Video = true, Win11Only = false, Restart = true, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "perf", Group = "Görünüm ve Hız", Name = "Görsel efektler: en iyi performans", Desc = "Videodaki gibi: animasyonlar, gölgeler, kayma/solma efektleri, pencere içeriğini sürüklerken gösterme kapanır. Yazı kenarı yumuşatma açık kalır. Oturumu kapatıp açınca tam etkili olur.", Rec = true, Video = true, Win11Only = false, Restart = false, Explorer = true, Signout = true };
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "UserPreferencesMask", "9012038010000000", "9E3E078012000000", "REG_BINARY"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "FontSmoothing", "2", "2", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "FontSmoothingType", "2", "2", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "DragFullWindows", "0", "1", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop\\WindowMetrics", "MinAnimate", "0", "1", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAnimations", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewAlphaSelect", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "ListviewShadow", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\DWM", "EnableAeroPeek", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "MenuShowDelay", "0", "400", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\VisualEffects", "VisualFXSetting", "2", "0", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "transp", Group = "Görünüm ve Hız", Name = "Saydamlık efektlerini kapat", Desc = "Başlat menüsü ve pencerelerdeki bulanık saydam görünüm kalkar, ekran kartına yük biner.", Rec = true, Video = true, Win11Only = false, Restart = false, Explorer = true, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "EnableTransparency", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "thumbs", Group = "Görünüm ve Hız", Name = "Resim önizlemelerini gizle (simge göster)", Desc = "Videodaki gibi klasörlerde küçük resim yerine simge gösterir. Fotoğraf/video ile çalışıyorsan kapalı bırak.", Rec = true, Video = true, Win11Only = false, Restart = false, Explorer = true, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "IconsOnly", "1", "0", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "darktheme", Group = "Görünüm ve Hız", Name = "Windows koyu teması", Desc = "Uygulamalar ve sistem koyu tema olur, göz yormaz.", Rec = false, Video = true, Win11Only = false, Restart = false, Explorer = true, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "AppsUseLightTheme", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Themes\\Personalize", "SystemUsesLightTheme", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "wallpaper", Group = "Görünüm ve Hız", Name = "Masaüstü arka planı düz renk", Desc = "Duvar kağıdı kalkar, koyu düz renk olur (canlı duvar kağıtları oyunu yavaşlatır). Eski duvar kağıdı geri alınca döner.", Rec = false, Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "taskbar", Group = "Görünüm ve Hız", Name = "Görev çubuğunu sadeleştir", Desc = "Arama kutusu, Görev Görünümü, Haberler ve İlgi Alanları ve Kişiler gizlenir.", Rec = true, Video = true, Win11Only = false, Restart = false, Explorer = true, Signout = false };
            t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Search", "SearchboxTaskbarMode", "0", win11 ? "1" : "2", "REG_DWORD"));
            t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "ShowTaskViewButton", "0", "1", "REG_DWORD"));
            if (win11)
            {
                t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarDa", "0", "1", "REG_DWORD"));
                t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced", "TaskbarMn", "0", "1", "REG_DWORD"));
            }
            else
            {
                t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Feeds", "ShellFeedsTaskbarViewMode", "2", "0", "REG_DWORD"));
                t.Regs.Add(R(@"HKCU\Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced\People", "PeopleBand", "0", "1", "REG_DWORD"));
            }
            l.Add(t);
            t = new Tweak { Id = "taskbarleft", Group = "Görünüm ve Hız", Name = "Görev çubuğu simgeleri sola hizalı (Windows 11)", Desc = "Videodaki gibi Başlat düğmesi ve simgeler soldan başlar.", Rec = false, Video = true, Win11Only = true, Restart = false, Explorer = true, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Advanced", "TaskbarAl", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "classic", Group = "Görünüm ve Hız", Name = "Klasik sağ tık menüsü (Windows 11)", Desc = "\"Daha fazla seçenek göster\" adımını kaldırır, eski tam menüyü açar.", Rec = true, Video = true, Win11Only = true, Restart = false, Explorer = true, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "startdelay", Group = "Görünüm ve Hız", Name = "Başlangıç programı gecikmesini kaldır", Desc = "Windows açılınca başlangıç programlarının bekletilmesini sıfırlar, masaüstü daha çabuk hazır olur.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\Explorer\\Serialize", "StartupDelayInMSec", "0", null, "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "shutdown", Group = "Görünüm ve Hız", Name = "Kapanışı hızlandır", Desc = "Yanıt vermeyen programları 2 saniyede kapatır; kapanış ve yeniden başlatma kısalır.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "WaitToKillAppTimeout", "2000", "5000", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "HungAppTimeout", "1000", "5000", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Desktop", "AutoEndTasks", "1", "0", "REG_SZ"));
            l.Add(t);
            t = new Tweak { Id = "gamedvr", Group = "Oyun", Name = "Arka plan oyun kaydını (Game DVR) kapat", Desc = "Arka planda sürekli klip kaydetme özelliğini durdurur, FPS kaybını azaltır.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\System\\GameConfigStore", "GameDVR_Enabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\GameDVR", "AppCaptureEnabled", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "hags", Group = "Oyun", Name = "Donanım hızlandırmalı GPU zamanlama", Desc = "Videodaki gibi: DLSS/FSR ile gecikmeyi azaltabilir. Uyumlu ekran kartı ve güncel sürücü gerekir. Yeniden başlatma gerekir.", Rec = true, Video = true, Win11Only = false, Restart = true, Explorer = false, Signout = false };
            t.Regs.Add(R("HKLM\\SYSTEM\\CurrentControlSet\\Control\\GraphicsDrivers", "HwSchMode", "2", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "mouse", Group = "Oyun", Name = "Fare hızlandırmasını kapat", Desc = "İmleç hızı elinin hızına göre değişmez, nişan almak kolaylaşır. Oturumu kapatıp açınca etkili olur.", Rec = false, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = true };
            t.Regs.Add(R("HKCU\\Control Panel\\Mouse", "MouseSpeed", "0", "1", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Mouse", "MouseThreshold1", "0", "6", "REG_SZ"));
            t.Regs.Add(R("HKCU\\Control Panel\\Mouse", "MouseThreshold2", "0", "10", "REG_SZ"));
            l.Add(t);
            t = new Tweak { Id = "bgapps", Group = "Arka Plan ve Uygulamalar", Name = "Arka plan uygulamalarını kapat", Desc = "Mağaza uygulamalarının arka planda çalışmasını engeller.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\BackgroundAccessApplications", "GlobalUserDisabled", "1", "0", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "tips", Group = "Arka Plan ve Uygulamalar", Name = "Öneri, ipucu ve reklamları kapat", Desc = "Başlat menüsündeki önerilen uygulamalar ve Windows ipuçları kapanır.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338388Enabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-338389Enabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-353694Enabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SubscribedContent-353696Enabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SystemPaneSuggestionsEnabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SoftLandingEnabled", "0", "1", "REG_DWORD"));
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\ContentDeliveryManager", "SilentInstalledAppsEnabled", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "notif", Group = "Arka Plan ve Uygulamalar", Name = "Bildirimleri kapat", Desc = "Videodaki gibi sağ alttan çıkan tüm Windows bildirimleri durur. Oyun sırasında rahatsız etmez.", Rec = false, Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKCU\\Software\\Microsoft\\Windows\\CurrentVersion\\PushNotifications", "ToastEnabled", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "delivopt", Group = "Arka Plan ve Uygulamalar", Name = "Güncelleme paylaşımını (Teslim Optimizasyonu) kapat", Desc = "Bilgisayarın güncelleme dosyalarını başkalarına yüklemesini engeller, internet ve disk boşta kalır.", Rec = true, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            t.Regs.Add(R("HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\DeliveryOptimization\\Config", "DODownloadMode", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "wsearch", Group = "Arka Plan ve Uygulamalar", Name = "Arama dizinlemeyi (Windows Search) kapat", Desc = "Diskte arka plan taramasını durdurur (özellikle HDD'de fark eder). Başlat menüsü araması yavaşlar.", Rec = false, Video = false, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "debloat", Group = "Arka Plan ve Uygulamalar", Name = "Gereksiz Windows uygulamalarını kaldır", Desc = "Videodaki liste: Bing Haber/Hava, Clipchamp, Solitaire, Teams, Skype, Posta ve Takvim, Sticky Notes, To Do, Copilot vb. (43 uygulama). Geri almak için Microsoft Store'dan yeniden yüklenir.", Rec = false, Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "onedrive", Group = "Arka Plan ve Uygulamalar", Name = "OneDrive'ı kaldır", Desc = "DİKKAT: Dosyaların yalnızca bulutta duruyorsa erişemezsin. Önce eşitlemenin bittiğinden emin ol.", Rec = false, Video = true, Win11Only = false, Restart = false, Explorer = false, Signout = false };
            l.Add(t);
            t = new Tweak { Id = "memint", Group = "Güvenlik-performans dengesi (dikkatli)", Name = "Bellek Bütünlüğü'nü (Core Isolation) kapat", Desc = "Windows 11'de oyun FPS'ini düşürebilen güvenlik özelliklerinden biri. Kapatınca kernel koruması azalır; Valorant (Vanguard) gibi bazı hile korumaları açık olmasını ister. Yeniden başlatma gerekir.", Rec = false, Video = false, Win11Only = false, Restart = true, Explorer = false, Signout = false };
            t.Regs.Add(R("HKLM\\SYSTEM\\CurrentControlSet\\Control\\DeviceGuard\\Scenarios\\HypervisorEnforcedCodeIntegrity", "Enabled", "0", "1", "REG_DWORD"));
            l.Add(t);
            t = new Tweak { Id = "vmp", Group = "Güvenlik-performans dengesi (dikkatli)", Name = "Sanal Makine Platformu'nu kapat", Desc = "Oyun performansı için kapatılması önerilir. WSL2, Docker, Windows Sandbox ve Android uygulamaları çalışmaz. Yeniden başlatma gerekir.", Rec = false, Video = false, Win11Only = false, Restart = true, Explorer = false, Signout = false };
            l.Add(t);
            return l;
        }
    }
}
