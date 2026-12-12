using System;
using System.Globalization;

namespace TempWidgetV3
{
    /// <summary>
    /// Uygulama arayüzü için merkezi İngilizce / Türkçe yerelleştirme metinleri.
    /// </summary>
    internal sealed class AppStrings
    {
        public bool IsTurkish { get; }

        private AppStrings(bool isTurkish)
        {
            IsTurkish = isTurkish;
        }

        public static string NormalizeLanguageSetting(string? setting)
        {
            if (string.Equals(setting, "tr", StringComparison.OrdinalIgnoreCase))
                return "tr";

            if (string.Equals(setting, "en", StringComparison.OrdinalIgnoreCase))
                return "en";

            return "Auto";
        }

        public static AppStrings FromSetting(string? languageSetting)
        {
            string normalized = NormalizeLanguageSetting(languageSetting);
            bool isTr = normalized switch
            {
                "tr" => true,
                "en" => false,
                _ => CultureInfo.CurrentUICulture.TwoLetterISOLanguageName.Equals("tr", StringComparison.OrdinalIgnoreCase)
            };

            return new AppStrings(isTr);
        }

        // Menü öğeleri
        public string MenuTopmost => IsTurkish ? "Her şeyin üzerinde göster" : "Always on top";
        public string MenuClickThrough => IsTurkish ? "Oyun kilidi (tıklama geçirgen)" : "Game lock (click-through)";
        public string MenuStartWithWindows => IsTurkish ? "Windows ile başlat" : "Start with Windows";
        public string MenuHover => IsTurkish ? "Fareyle üzerine gelince belirginleş" : "Brighten on mouse hover";
        public string MenuOpacity => IsTurkish ? "Normal opaklık" : "Normal opacity";
        public string MenuColorTheme => IsTurkish ? "Renk teması" : "Color theme";
        public string MenuLanguage => IsTurkish ? "Dil / Language" : "Language / Dil";
        public string MenuLanguageAuto => IsTurkish ? "Otomatik (Sistem)" : "Auto (System)";
        public string MenuLanguageEnglish => "English";
        public string MenuLanguageTurkish => "Türkçe";
        public string MenuResetPosition => IsTurkish ? "Konumu sıfırla" : "Reset position";
        public string MenuDiagnostics => IsTurkish ? "Sensör tanılama" : "Sensor diagnostics";
        public string MenuExit => IsTurkish ? "Çıkış" : "Exit";

        public string FormatOpacityOption(int bgPct, int textPct)
        {
            if (bgPct >= 100)
                return IsTurkish ? "%100" : "100%";

            return IsTurkish
                ? $"%{bgPct} (Yazı %{textPct})"
                : $"{bgPct}% (Text {textPct}%)";
        }

        public string GetThemeLabel(string themeKey) => themeKey switch
        {
            "OrangeGreen" => IsTurkish ? "Turuncu & Yeşil" : "Orange & Green",
            "BlueOrange" => IsTurkish ? "Buz Mavisi & Turuncu" : "Ice Blue & Orange",
            "GreenCoral" => IsTurkish ? "Yeşil & Mercan" : "Green & Coral",
            "GoldBlue" => IsTurkish ? "Altın & Buz Mavisi" : "Gold & Ice Blue",
            "BluePurple" => IsTurkish ? "Mavi & Mor (Klasik)" : "Blue & Purple (Classic)",
            _ => themeKey
        };

        // Sistem tepsisi ipuçları
        public string TrayTooltipLocked => IsTurkish
            ? "TempWidgetV3 (Kilitli - açmak için çift tıkla)"
            : "TempWidgetV3 (Locked - double-click to unlock)";

        public string TrayTooltipUnlocked => IsTurkish
            ? "TempWidgetV3 (Kilitlemek için çift tıkla)"
            : "TempWidgetV3 (Double-click to lock)";

        // PawnIO uyarı metinleri
        public string PawnIoPromptTitle => IsTurkish
            ? "PawnIO Sürücüsü Gerekli"
            : "PawnIO Driver Required";

        public string PawnIoPromptMessage => IsTurkish
            ? "İşlemci (CPU) sıcaklığını okuyabilmek için ücretsiz ve Microsoft imzalı PawnIO sürücüsü gerekiyor.\n\n" +
              "• Evet: Şimdi otomatik kur (winget)\n" +
              "• Hayır: Şimdilik geç\n" +
              "• İptal: Bir daha sorma"
            : "The free, Microsoft-signed PawnIO driver is required to read CPU temperature sensors.\n\n" +
              "• Yes: Install automatically now (winget)\n" +
              "• No: Skip for now\n" +
              "• Cancel: Don't ask again";

        public string PawnIoInstalledTitle => IsTurkish
            ? "Kurulum Tamamlandı"
            : "Installation Complete";

        public string PawnIoInstalledMessage => IsTurkish
            ? "PawnIO sürücüsü başarıyla kuruldu.\n\nCPU sıcaklığı birkaç saniye içinde görünmezse uygulamayı kapatıp tekrar açın veya bilgisayarı yeniden başlatın."
            : "The PawnIO driver was installed successfully.\n\nIf the CPU temperature does not appear within a few seconds, restart the app or reboot your PC.";

        public string PawnIoManualTitle => IsTurkish
            ? "Manuel Kurulum Gerekli"
            : "Manual Installation Required";

        public string PawnIoManualMessage => IsTurkish
            ? "Otomatik kurulum tamamlanamadı (bu bilgisayarda winget bulunmuyor veya engellenmiş olabilir).\n\nResmi PawnIO indirme sayfası tarayıcıda açılsın mı?"
            : "Automatic installation could not be completed (winget may be unavailable or restricted on this PC).\n\nWould you like to open the official PawnIO download page in your browser?";

        // Otomatik başlatma metinleri
        public string StartupTaskDescription => IsTurkish
            ? "TempWidgetV3 otomatik başlatma"
            : "TempWidgetV3 automatic startup";

        public string StartupDialogTitle => IsTurkish
            ? "Otomatik Başlatma"
            : "Startup with Windows";

        public string StartupEnableFailed => IsTurkish
            ? "Windows ile otomatik başlatma görevi oluşturulamadı."
            : "Failed to create the startup task in Windows Task Scheduler.";

        public string StartupDisableFailed => IsTurkish
            ? "Windows ile otomatik başlatma görevi kaldırılamadı."
            : "Failed to remove the startup task from Windows Task Scheduler.";

        // Sensör tanılama penceresi metinleri
        public string DiagnosticsWindowTitle => IsTurkish
            ? "TempWidgetV3 — Sensör Tanılama"
            : "TempWidgetV3 — Sensor Diagnostics";

        public string DiagnosticsSelectedCpu => IsTurkish ? "Seçili CPU Sensörü" : "Selected CPU Sensor";
        public string DiagnosticsSelectedGpu => IsTurkish ? "Seçili GPU Sensörü" : "Selected GPU Sensor";
        public string DiagnosticsNotFound => IsTurkish ? "Bulunamadı" : "Not found";
        public string DiagnosticsHardwareLabel => IsTurkish ? "DONANIM" : "HARDWARE";
        public string DiagnosticsTypeLabel => IsTurkish ? "TÜR" : "TYPE";
        public string DiagnosticsNoTempForHardware => IsTurkish
            ? "  (Sıcaklık sensörü bulunamadı)"
            : "  (No temperature sensors found)";

        public string DiagnosticsNoSensorsOverall => IsTurkish
            ? "Sıcaklık sensörü bulunamadı."
            : "No temperature sensors found.";

        public string ButtonCopy => IsTurkish ? "Panoya Kopyala" : "Copy to Clipboard";
        public string ButtonCopied => IsTurkish ? "Kopyalandı" : "Copied";
        public string ButtonClose => IsTurkish ? "Kapat" : "Close";
    }
}
