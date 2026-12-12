# TempWidgetV3 (v3.1.0) — Windows 11 CPU/GPU Sıcaklık Widget'ı Kapsamlı Proje Dokümantasyonu

Bu doküman, **TempWidgetV3 (v3.1.0)** uygulamasının amacını, V2'den V3.1'e yapılan tüm teknik iyileştirmeleri, mimari kararlarını, eksiksiz kaynak kodlarını ve sıfırdan tek dosyalık (`.exe`) kurulumsuz sürüm oluşturma adımlarını içerir. Bu dosyayı alan bir geliştirici, ek bir kaynağa ihtiyaç duymadan projeyi birebir yeniden oluşturup derleyebilir.

---

## 1. Projenin Amacı ve Temel Özellikler

**TempWidgetV3**, Windows 11 estetiğine uyumlu, hafif, karanlık temalı ve bağımsız (kurulum gerektirmeyen) bir masaüstü CPU/GPU sıcaklık izleyicisidir.

* **Tek Dosya (Self-Contained Single-File):** `.NET 10` çalışma zamanı, özel fontlar (`Nunito`), uygulama simgesi ve donanım kütüphaneleri tek bir `TempWidgetV3.exe` dosyasına gömülür.
* **Çift Dilli Arayüz (İngilizce / Türkçe):** Açılışta Windows sistem dilini otomatik algılar (`Auto`); sağ tık ve tepsi menüsündeki **Dil / Language** alt menüsünden anında `English` veya `Türkçe` seçilebilir.
* **Tek Örnek Koruması (Single-Instance):** `Mutex` kontrolüyle uygulamanın aynı anda birden fazla kopyasının çalışması, çift tepsi ikonu ve ayar/sürücü çakışması engellenir.
* **Çift Katmanlı Opaklık:** Arka plan ve rakam katmanları ayrı yönetilir. Normal durumda rakamlar, arka plandan **+%30 daha opak** görünür (ör. arka plan `%45` iken rakamlar `%75`).
* **3 Haneli Sıcaklık Uyumu:** `100 °C` ve üzeri sıcaklıklarda rakam puntosu otomatik küçülür (`20 pt → 16.5 pt`), ortadaki diyagonal çizgiyle çakışma olmaz.
* **Oyun Kilidi (Click-Through):** `WS_EX_TRANSPARENT` pencere stiliyle fare tıklamalarını arkadaki oyuna/pencereye geçirir. Sistem tepsisi ikonuna çift tıklayarak anında açılıp kapatılabilir.
* **Otomatik Sürücü Yönetimi (PawnIO):** İşlemci sensörlerini okumak için modern ve Microsoft imzalı **PawnIO** sürücüsünü kullanır. Sistemde kurulu değilse kullanıcıya **Evet (Kur) / Hayır (Geç) / İptal (Bir daha sorma)** seçeneklerini sunar.
* **UAC Sormadan Otomatik Başlatma:** Sağ tık menüsündeki *Windows ile başlat* seçeneği, Windows Görev Zamanlayıcı COM arayüzünü (`Schedule.Service`) arka planda kullanarak oturum açılışında 5 saniye gecikmeli ve en yüksek ayrıcalıklı görev oluşturur.
* **Kaydırılabilir Sensör Tanılama:** Çok çekirdekli işlemcilerde taşma yapmayan, kaydırılabilir ve **Panoya Kopyala** butonlu koyu tanılama penceresi sunar.
* **Çoklu Monitör Güvenliği:** Ekran çözünürlüğü veya monitör düzeni değiştiğinde widget ekran dışında kalırsa otomatik olarak görünür alana çekilir.
* **Kişiselleştirme ve Kalıcılık:** Konum, opaklık, renk teması, dil, her zaman üstte, fareyle belirginleşme, kilit durumu ve sürücü uyarı tercihi `%AppData%\TempWidgetV3\settings.json` dosyasında saklanır.

---

## 2. V2'den V3.1'e Yapılan Teknik İyileştirmeler

1. **Çift Dil Desteği (`v3.1.0` — `AppStrings.cs`):** Sistem diline göre otomatik İngilizce/Türkçe açılış ve menüden anında dil değiştirme eklendi.
2. **Tek Örnek (`Mutex`) Koruması:** `App.xaml.cs` içinde `Local\TempWidgetV3_SingleInstance` mutex'i ile çift açılma engellendi.
3. **Çoklu GPU Sensör Önceliği Düzeltmesi:** `SelectGpuSensor` içinde GPU önceliği (`NVIDIA > AMD > Intel`) korunarak her kart kendi içinde değerlendirilir.
4. **Kapanış Güvenliği:** `volatile bool isClosing`, `CancellationToken` aktarımı ve `pollTask.Wait(500ms)` ile kapanış anında `ObjectDisposedException` riski giderildi.
5. **3 Haneli Sıcaklık Desteği:** `100+ °C` değerlerde otomatik punto küçültme eklendi.
6. **Modern Sensör Tanılama Penceresi:** Standart `MessageBox` yerine koyu temalı, kaydırılabilir ve kopyalanabilir WPF penceresi eklendi.
7. **COM & Görev Zamanlayıcı İyileştirmeleri:** `WindowsIdentity.GetCurrent().Name` kullanımı, tüm COM nesnelerinin `Marshal.FinalReleaseComObject` ile temizlenmesi, COM çağrılarının `Task.Run` ile arka plana alınması ve başarısızlıkta menü tikinin geri alınması sağlandı.
8. **PawnIO "Bir Daha Sorma" Desteği:** `WidgetSettings.SuppressPawnIoPrompt` ayarı eklendi.
9. **Ekran Değişikliği Takibi:** `SystemEvents.DisplaySettingsChanged` olayı ile monitör kopması veya çözünürlük değişikliğinde konum koruması eklendi.
10. **Simge Şekil Tutarlılığı & Modern Paketleme:** Tepsi ikonu da yuvarlak köşeli yapıldı; legacy uyarısı veren `IncludeAllContentForSelfExtract` kaldırıldı ve tüm yayın ayarları `.csproj` içine alındı.

---

## 3. Mimari ve Tasarım Kararları

| Alan | Karar | Gerekçe |
| :--- | :--- | :--- |
| **Framework** | WPF + WinForms (`net10.0-windows`) | Modern vektörel arayüz ve animasyonlar için WPF; sistem tepsisi (`NotifyIcon`) için WinForms kullanıldı. |
| **Yerelleştirme** | `AppStrings.cs` (`Auto` / `en` / `tr`) | Ek `.resx` / satellite assembly üretmeden tek dosya yayın uyumluluğunu korur ve anlık dil değişimine izin verir. |
| **Başlangıç Yöntemi** | `App.xaml.cs` (`OnStartup`) | Tek dosya (`PublishSingleFile`) yayınında `StartupUri="MainWindow.xaml"` kaynak çözümleme hatasını önler. |
| **Paketleme Ayarı** | `EnableCompressionInSingleFile=false` | WPF'in dahili BAML/kaynak okuyucusunun tek dosya sıkıştırmasıyla çakışmasını önler. |
| **Donanım Sürücüsü** | `LibreHardwareMonitorLib` (`0.9.7-pre794`) + `PawnIO` | Eski `WinRing0` sürücüsü Defender ve anti-cheat sistemlerince engellendiği için PawnIO tercih edildi. |
| **Otomatik Başlatma** | `Schedule.Service` COM API | Yönetici izni gerektiren uygulamalar Başlangıç klasöründen UAC'ye takılır; COM API doğrudan ve antivirüs dostudur. |

---

## 4. Proje Klasör Yapısı

```text
TempWidgetV3/
├── .gitignore
├── LICENSE
├── README.md
├── README.tr.md
├── TempWidgetV3.slnx
├── TempWidgetV3/
│   ├── Fonts/
│   │   ├── Nunito-Bold.ttf
│   │   └── Nunito-SemiBold.ttf
│   ├── app.ico
│   ├── app.manifest
│   ├── App.xaml
│   ├── App.xaml.cs
│   ├── AppStrings.cs
│   ├── MainWindow.xaml
│   ├── MainWindow.xaml.cs
│   ├── TempWidgetV3.csproj
│   └── WidgetSettings.cs
├── Publish/
│   └── TempWidgetV3.exe
├── TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.md
└── TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.pdf
```

> **Font Notu:** Google Fonts üzerinden indirilen `Nunito` arşivinin ana klasöründe *Variable Font* (`Nunito-VariableFont_wght.ttf`) bulunur. `Fonts/` klasörüne mutlaka arşivin içindeki **`static/`** alt klasöründe yer alan `Nunito-Bold.ttf` ve `Nunito-SemiBold.ttf` dosyaları kopyalanmalıdır.

---

## 5. Uygulama Simgesi (`app.ico`) Oluşturma

Widget'ın koyu yuvarlak tasarımına uyumlu, çoklu çözünürlüklü (`16`, `32`, `48`, `256` px) `app.ico` dosyasını oluşturmak için `TempWidgetV3\TempWidgetV3` klasöründe şu PowerShell betiği çalıştırılır:

```powershell
Add-Type -AssemblyName System.Drawing

$outPath = ".\app.ico"
$sizes = @(16, 32, 48, 256)
$pngList = New-Object System.Collections.ArrayList

foreach ($s in $sizes) {
    $bmp = New-Object System.Drawing.Bitmap($s, $s)
    $g = [System.Drawing.Graphics]::FromImage($bmp)
    $g.SmoothingMode = [System.Drawing.Drawing2D.SmoothingMode]::AntiAlias
    $g.Clear([System.Drawing.Color]::Transparent)

    $pad = [float]($s * 0.06)
    $w = [float]($s - 2 * $pad)
    $d = [float]($s * 0.44)

    $path = New-Object System.Drawing.Drawing2D.GraphicsPath
    $path.AddArc($pad, $pad, $d, $d, [float]180, [float]90)
    $path.AddArc([float]($pad + $w - $d), $pad, $d, $d, [float]270, [float]90)
    $path.AddArc([float]($pad + $w - $d), [float]($pad + $w - $d), $d, $d, [float]0, [float]90)
    $path.AddArc($pad, [float]($pad + $w - $d), $d, $d, [float]90, [float]90)
    $path.CloseFigure()

    $bgBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 18, 21, 28))
    $borderPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(255, 58, 66, 86), [float]([Math]::Max(1.0, $s * 0.045)))
    $diagPen = New-Object System.Drawing.Pen([System.Drawing.Color]::FromArgb(170, 98, 112, 139), [float]([Math]::Max(1.0, $s * 0.035)))
    $cpuBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 255, 159, 67))
    $gpuBrush = New-Object System.Drawing.SolidBrush([System.Drawing.Color]::FromArgb(255, 61, 220, 151))

    $g.FillPath($bgBrush, $path)
    $g.DrawPath($borderPen, $path)
    $g.DrawLine($diagPen, [float]($s * 0.22), [float]($s * 0.78), [float]($s * 0.78), [float]($s * 0.22))

    $dot = [float]($s * 0.27)
    $g.FillEllipse($cpuBrush, [float]($s * 0.19), [float]($s * 0.19), $dot, $dot)
    $g.FillEllipse($gpuBrush, [float]($s * 0.54), [float]($s * 0.54), $dot, $dot)

    $ms = New-Object System.IO.MemoryStream
    $bmp.Save($ms, [System.Drawing.Imaging.ImageFormat]::Png)
    [void]$pngList.Add($ms.ToArray())

    $ms.Dispose(); $bgBrush.Dispose(); $borderPen.Dispose(); $diagPen.Dispose()
    $cpuBrush.Dispose(); $gpuBrush.Dispose(); $path.Dispose(); $g.Dispose(); $bmp.Dispose()
}

$fs = [System.IO.File]::Create($outPath)
$bw = New-Object System.IO.BinaryWriter($fs)
$bw.Write([UInt16]0); $bw.Write([UInt16]1); $bw.Write([UInt16]$sizes.Count)

$offset = 6 + (16 * $sizes.Count)
for ($i = 0; $i -lt $sizes.Count; $i++) {
    $sz = $sizes[$i]
    $dim = if ($sz -ge 256) { [byte]0 } else { [byte]$sz }
    $data = [byte[]]$pngList[$i]
    $bw.Write($dim); $bw.Write($dim); $bw.Write([byte]0); $bw.Write([byte]0)
    $bw.Write([UInt16]1); $bw.Write([UInt16]32)
    $bw.Write([UInt32]$data.Length); $bw.Write([UInt32]$offset)
    $offset += $data.Length
}
foreach ($item in $pngList) { $bw.Write([byte[]]$item) }
$bw.Close(); $fs.Close()
```

---

## 6. Tam Kaynak Kodları

### 6.1. `TempWidgetV3.slnx`

```xml
<Solution>
  <Project Path="TempWidgetV3/TempWidgetV3.csproj" />
</Solution>
```

### 6.2. `TempWidgetV3/TempWidgetV3.csproj`

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>enable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
    <UseWPF>true</UseWPF>
    <UseWindowsForms>true</UseWindowsForms>
    <ApplicationManifest>app.manifest</ApplicationManifest>
    <ApplicationIcon>app.ico</ApplicationIcon>
    <AssemblyName>TempWidgetV3</AssemblyName>
    <RootNamespace>TempWidgetV3</RootNamespace>
    <Version>3.1.0</Version>
  </PropertyGroup>

  <PropertyGroup Condition="'$(Configuration)' == 'Release'">
    <DebugType>none</DebugType>
    <DebugSymbols>false</DebugSymbols>
    <PublishSingleFile Condition="'$(RuntimeIdentifier)' != ''">true</PublishSingleFile>
    <IncludeNativeLibrariesForSelfExtract>true</IncludeNativeLibrariesForSelfExtract>
    <EnableCompressionInSingleFile>false</EnableCompressionInSingleFile>
  </PropertyGroup>

  <ItemGroup>
    <None Remove="Fonts\Nunito-Bold.ttf" />
    <None Remove="Fonts\Nunito-SemiBold.ttf" />
  </ItemGroup>

  <ItemGroup>
    <Using Remove="System.Windows.Forms" />
    <Using Remove="System.Drawing" />
  </ItemGroup>

  <ItemGroup>
    <PackageReference Include="LibreHardwareMonitorLib" Version="0.9.7-pre794" />
  </ItemGroup>

  <ItemGroup>
    <Resource Include="Fonts\Nunito-Bold.ttf" />
    <Resource Include="Fonts\Nunito-SemiBold.ttf" />
  </ItemGroup>

</Project>
```

### 6.3. `TempWidgetV3/app.manifest`

```xml
<?xml version="1.0" encoding="utf-8"?>
<assembly manifestVersion="1.0" xmlns="urn:schemas-microsoft-com:asm.v1">
  <assemblyIdentity version="3.1.0.0" name="TempWidgetV3.app"/>
  <trustInfo xmlns="urn:schemas-microsoft-com:asm.v2">
    <security>
      <requestedPrivileges xmlns="urn:schemas-microsoft-com:asm.v3">
        <requestedExecutionLevel level="requireAdministrator" uiAccess="false" />
      </requestedPrivileges>
    </security>
  </trustInfo>
</assembly>
```

### 6.4. `TempWidgetV3/App.xaml`

```xml
<Application x:Class="TempWidgetV3.App"
             xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
             xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
             ThemeMode="Dark">
    <Application.Resources>
    </Application.Resources>
</Application>
```

### 6.5. `TempWidgetV3/App.xaml.cs`

```csharp
using System.Threading;
using System.Windows;

namespace TempWidgetV3
{
    public partial class App : Application
    {
        private const string SingleInstanceMutexName = @"Local\TempWidgetV3_SingleInstance";
        private Mutex? singleInstanceMutex;
        private bool ownsMutex;

        protected override void OnStartup(StartupEventArgs e)
        {
            // Uygulamanın aynı anda yalnızca tek bir örneğinin çalışmasını sağlar.
            singleInstanceMutex = new Mutex(initiallyOwned: true, SingleInstanceMutexName, out ownsMutex);
            if (!ownsMutex)
            {
                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
                Shutdown();
                return;
            }

            base.OnStartup(e);

            // Tek dosya (PublishSingleFile) yayınında kaynak hatasını önlemek için pencere koddan başlatılır.
            var mainWindow = new MainWindow();
            MainWindow = mainWindow;
            mainWindow.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            if (singleInstanceMutex is not null)
            {
                if (ownsMutex)
                {
                    try
                    {
                        singleInstanceMutex.ReleaseMutex();
                    }
                    catch
                    {
                        // Çıkışta mutex serbest bırakma hatasını yoksay.
                    }
                }

                singleInstanceMutex.Dispose();
                singleInstanceMutex = null;
            }

            base.OnExit(e);
        }
    }
}
```

### 6.6. `TempWidgetV3/AppStrings.cs`

```csharp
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
```

### 6.7. `TempWidgetV3/WidgetSettings.cs`

```csharp
using System;
using System.IO;
using System.Text.Json;

namespace TempWidgetV3
{
    public sealed class WidgetSettings
    {
        public double? Left { get; set; }
        public double? Top { get; set; }
        public double NormalOpacity { get; set; } = 0.45;
        public bool Topmost { get; set; } = true;
        public bool HoverEnabled { get; set; } = true;
        public bool ClickThrough { get; set; } = false;
        public string ColorTheme { get; set; } = "OrangeGreen";
        public bool SuppressPawnIoPrompt { get; set; } = false;
        public string Language { get; set; } = "Auto";

        private static string SettingsPath => Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "TempWidgetV3",
            "settings.json");

        public static WidgetSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    string json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<WidgetSettings>(json) ?? new WidgetSettings();
                }
            }
            catch
            {
                // Bozuk veya okunamayan ayar dosyasında varsayılanlara dön.
            }

            return new WidgetSettings();
        }

        public void Save()
        {
            try
            {
                string? dir = Path.GetDirectoryName(SettingsPath);
                if (!string.IsNullOrEmpty(dir))
                    Directory.CreateDirectory(dir);

                string json = JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true });
                File.WriteAllText(SettingsPath, json);
            }
            catch
            {
                // Yazma hatasını sessizce yoksay.
            }
        }
    }
}
```

### 6.8. `TempWidgetV3/MainWindow.xaml`

```xml
<Window x:Class="TempWidgetV3.MainWindow"
        xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
        xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml"
        Title="TempWidgetV3"
        Width="76"
        Height="76"
        WindowStyle="None"
        AllowsTransparency="True"
        Background="Transparent"
        ResizeMode="NoResize"
        ShowInTaskbar="False"
        Topmost="True"
        MouseEnter="Window_MouseEnter"
        MouseLeave="Window_MouseLeave">

    <Window.Resources>
        <FontFamily x:Key="WidgetFont">pack://application:,,,/Fonts/#Nunito</FontFamily>
    </Window.Resources>

    <Border Background="Transparent"
            CornerRadius="12"
            SnapsToDevicePixels="True">
        <Border.ContextMenu>
            <ContextMenu x:Name="WidgetContextMenu"
                         FontSize="12"
                         Padding="2"
                         Opened="ContextMenu_Opened"
                         Closed="ContextMenu_Closed">
                <ContextMenu.Resources>
                    <Style TargetType="MenuItem" BasedOn="{StaticResource {x:Type MenuItem}}">
                        <Setter Property="FontSize" Value="12"/>
                        <Setter Property="MinHeight" Value="24"/>
                        <Setter Property="Padding" Value="6,3"/>
                    </Style>
                </ContextMenu.Resources>

                <MenuItem x:Name="TopmostMenuItem"
                          Header="Always on top"
                          IsCheckable="True"
                          Click="TopmostMenuItem_Click"/>

                <MenuItem x:Name="ClickThroughMenuItem"
                          Header="Game lock (click-through)"
                          IsCheckable="True"
                          Click="ClickThroughMenuItem_Click"/>

                <MenuItem x:Name="StartWithWindowsMenuItem"
                          Header="Start with Windows"
                          IsCheckable="True"
                          Click="StartWithWindowsMenuItem_Click"/>

                <Separator Margin="4,2"/>

                <MenuItem x:Name="HoverMenuItem"
                          Header="Brighten on mouse hover"
                          IsCheckable="True"
                          Click="HoverMenuItem_Click"/>

                <MenuItem x:Name="OpacityMenuItem"
                          Header="Normal opacity">
                    <MenuItem Header="20% (Text 50%)" IsCheckable="True" Tag="0.20" Click="OpacityMenuItem_Click"/>
                    <MenuItem Header="30% (Text 60%)" IsCheckable="True" Tag="0.30" Click="OpacityMenuItem_Click"/>
                    <MenuItem Header="45% (Text 75%)" IsCheckable="True" Tag="0.45" Click="OpacityMenuItem_Click"/>
                    <MenuItem Header="60% (Text 90%)" IsCheckable="True" Tag="0.60" Click="OpacityMenuItem_Click"/>
                    <MenuItem Header="80% (Text 100%)" IsCheckable="True" Tag="0.80" Click="OpacityMenuItem_Click"/>
                    <MenuItem Header="100%" IsCheckable="True" Tag="1.00" Click="OpacityMenuItem_Click"/>
                </MenuItem>

                <MenuItem x:Name="ColorThemeMenuItem"
                          Header="Color theme">
                    <MenuItem Header="Orange &amp; Green" IsCheckable="True" Tag="OrangeGreen" Click="ColorThemeMenuItem_Click"/>
                    <MenuItem Header="Ice Blue &amp; Orange" IsCheckable="True" Tag="BlueOrange" Click="ColorThemeMenuItem_Click"/>
                    <MenuItem Header="Green &amp; Coral" IsCheckable="True" Tag="GreenCoral" Click="ColorThemeMenuItem_Click"/>
                    <MenuItem Header="Gold &amp; Ice Blue" IsCheckable="True" Tag="GoldBlue" Click="ColorThemeMenuItem_Click"/>
                    <MenuItem Header="Blue &amp; Purple (Classic)" IsCheckable="True" Tag="BluePurple" Click="ColorThemeMenuItem_Click"/>
                </MenuItem>

                <MenuItem x:Name="LanguageMenuItem"
                          Header="Language / Dil">
                    <MenuItem Header="Auto (System)" IsCheckable="True" Tag="Auto" Click="LanguageMenuItem_Click"/>
                    <MenuItem Header="English" IsCheckable="True" Tag="en" Click="LanguageMenuItem_Click"/>
                    <MenuItem Header="Türkçe" IsCheckable="True" Tag="tr" Click="LanguageMenuItem_Click"/>
                </MenuItem>

                <Separator Margin="4,2"/>

                <MenuItem x:Name="ResetPositionMenuItem"
                          Header="Reset position"
                          Click="ResetPositionMenuItem_Click"/>

                <MenuItem x:Name="DiagnosticsMenuItem"
                          Header="Sensor diagnostics"
                          Click="DiagnosticsMenuItem_Click"/>

                <Separator Margin="4,2"/>

                <MenuItem x:Name="ExitMenuItem"
                          Header="Exit"
                          Click="ExitMenuItem_Click"/>
            </ContextMenu>
        </Border.ContextMenu>

        <Grid>
            <!-- Arka Plan Katmanı -->
            <Border x:Name="BackgroundLayer"
                    Background="#E612151C"
                    BorderBrush="#554A5568"
                    BorderThickness="1"
                    CornerRadius="12"
                    SnapsToDevicePixels="True"/>

            <!-- İçerik (Rakam & Etiket) Katmanı -->
            <Grid x:Name="ContentLayer" Margin="5">
                <Line X1="10" Y1="56" X2="56" Y2="10"
                      Stroke="#4462708B"
                      StrokeThickness="1"
                      SnapsToDevicePixels="True"/>

                <TextBlock Text="CPU"
                           FontFamily="{StaticResource WidgetFont}"
                           FontSize="8.5"
                           FontWeight="SemiBold"
                           Foreground="#99CBD5E1"
                           HorizontalAlignment="Left"
                           VerticalAlignment="Top"
                           Margin="2,1,0,0"/>

                <TextBlock x:Name="CpuTempText"
                           Text="--"
                           FontFamily="{StaticResource WidgetFont}"
                           FontSize="20"
                           FontWeight="Bold"
                           Foreground="#FF9F43"
                           HorizontalAlignment="Left"
                           VerticalAlignment="Top"
                           Margin="4,10,0,0"/>

                <TextBlock x:Name="GpuTempText"
                           Text="--"
                           FontFamily="{StaticResource WidgetFont}"
                           FontSize="20"
                           FontWeight="Bold"
                           Foreground="#3DDC97"
                           HorizontalAlignment="Right"
                           VerticalAlignment="Bottom"
                           Margin="0,0,4,10"/>

                <TextBlock Text="GPU"
                           FontFamily="{StaticResource WidgetFont}"
                           FontSize="8.5"
                           FontWeight="SemiBold"
                           Foreground="#99CBD5E1"
                           HorizontalAlignment="Right"
                           VerticalAlignment="Bottom"
                           Margin="0,0,2,1"/>
            </Grid>
        </Grid>
    </Border>
</Window>
```

### 6.9. `TempWidgetV3/MainWindow.xaml.cs`

```csharp
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Animation;
using LibreHardwareMonitor.Hardware;
using LibreHardwareMonitor.KernelDriver;
using Microsoft.Win32;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace TempWidgetV3
{
    public partial class MainWindow : Window
    {
        private const int GwlExStyle = -20;
        private const int WsExTransparent = 0x00000020;
        private const int WsExToolWindow = 0x00000080;
        private const double ContentOpacityBoost = 0.30;
        private const double TwoDigitFontSize = 20.0;
        private const double ThreeDigitFontSize = 16.5;
        private const string StartupTaskName = "TempWidgetV3";

        private sealed record ColorThemeDefinition(string Key, string CpuHex, string GpuHex);

        private static readonly ColorThemeDefinition[] ColorThemes =
        [
            new("OrangeGreen", "#FF9F43", "#3DDC97"),
            new("BlueOrange", "#38BDF8", "#FB923C"),
            new("GreenCoral", "#4ADE80", "#FB7185"),
            new("GoldBlue", "#FACC15", "#38BDF8"),
            new("BluePurple", "#42B8FF", "#B18AFF")
        ];

        private readonly object hardwareLock = new();
        private readonly CancellationTokenSource pollCts = new();
        private readonly WidgetSettings settings;
        private readonly Task pollTask;

        private Computer computer;
        private Forms.NotifyIcon? trayIcon;
        private Action? refreshTrayTexts;
        private AppStrings strings = AppStrings.FromSetting("Auto");
        private string currentLanguageSetting = "Auto";
        private double normalOpacity = 0.45;
        private bool hoverEnabled = true;
        private bool clickThrough;
        private string currentThemeKey = "OrangeGreen";
        private bool isContextMenuOpen;
        private volatile bool isClosing;

        public MainWindow()
        {
            InitializeComponent();

            settings = WidgetSettings.Load();
            ApplyLoadedSettings();
            InitializeTrayIcon();
            ApplyLanguage(settings.Language, save: false);

            computer = CreateAndOpenComputer();

            SystemEvents.DisplaySettingsChanged += SystemEvents_DisplaySettingsChanged;
            Loaded += MainWindow_Loaded;
            pollTask = Task.Run(() => PollTemperaturesLoopAsync(pollCts.Token));
        }

        private static Computer CreateAndOpenComputer()
        {
            HardwareDriver.Kind = HardwareDriverKind.PawnIo;

            var comp = new Computer
            {
                IsCpuEnabled = true,
                IsGpuEnabled = true
            };

            try
            {
                comp.Open();
            }
            catch
            {
                // Sürücü açılamazsa widget çökmeden "--" gösterir.
            }

            return comp;
        }

        private void ReopenHardware()
        {
            lock (hardwareLock)
            {
                if (isClosing)
                    return;

                try
                {
                    computer.Close();
                }
                catch
                {
                    // Kapatma hatasını yoksay.
                }

                computer = CreateAndOpenComputer();
            }
        }

        private async void MainWindow_Loaded(object sender, RoutedEventArgs e)
        {
            try
            {
                await CheckAndPromptPawnIoAsync();
            }
            catch
            {
                // Kontrol sırasında beklenmedik hata olursa widget çalışmaya devam etsin.
            }
        }

        private async Task CheckAndPromptPawnIoAsync()
        {
            if (settings.SuppressPawnIoPrompt)
                return;

            if (await IsPawnIoInstalledAsync())
                return;

            if (isClosing)
                return;

            var answer = MessageBox.Show(
                this,
                strings.PawnIoPromptMessage,
                strings.PawnIoPromptTitle,
                MessageBoxButton.YesNoCancel,
                MessageBoxImage.Information);

            if (answer == MessageBoxResult.Cancel)
            {
                settings.SuppressPawnIoPrompt = true;
                SaveSettings();
                return;
            }

            if (answer != MessageBoxResult.Yes)
                return;

            bool installed = await TryInstallPawnIoViaWingetAsync();

            if (isClosing)
                return;

            if (installed)
            {
                await Task.Run(() =>
                {
                    ReopenHardware();
                    ReadAndDispatchTemperatures(pollCts.Token);
                });

                MessageBox.Show(
                    this,
                    strings.PawnIoInstalledMessage,
                    strings.PawnIoInstalledTitle,
                    MessageBoxButton.OK,
                    MessageBoxImage.Information);
            }
            else
            {
                var openSite = MessageBox.Show(
                    this,
                    strings.PawnIoManualMessage,
                    strings.PawnIoManualTitle,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning);

                if (openSite == MessageBoxResult.Yes)
                {
                    try
                    {
                        Process.Start(new ProcessStartInfo("https://pawnio.eu")
                        {
                            UseShellExecute = true
                        });
                    }
                    catch
                    {
                        // Tarayıcı açılamazsa sessizce geç.
                    }
                }
            }
        }

        private static async Task<bool> IsPawnIoInstalledAsync()
        {
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "sc.exe",
                        Arguments = "query PawnIO",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true
                    }
                };

                process.Start();
                var outputTask = process.StandardOutput.ReadToEndAsync();
                var errorTask = process.StandardError.ReadToEndAsync();
                await process.WaitForExitAsync();
                await Task.WhenAll(outputTask, errorTask);

                return process.ExitCode == 0;
            }
            catch
            {
                return false;
            }
        }

        private static async Task<bool> TryInstallPawnIoViaWingetAsync()
        {
            try
            {
                using var process = new Process
                {
                    StartInfo = new ProcessStartInfo
                    {
                        FileName = "winget",
                        Arguments = "install --id namazso.PawnIO --accept-package-agreements --accept-source-agreements",
                        UseShellExecute = false,
                        CreateNoWindow = false
                    }
                };

                process.Start();
                await process.WaitForExitAsync();

                return await IsPawnIoInstalledAsync();
            }
            catch
            {
                return false;
            }
        }

        private static string GetCurrentWindowsUser()
        {
            try
            {
                using var identity = WindowsIdentity.GetCurrent();
                if (!string.IsNullOrWhiteSpace(identity.Name))
                    return identity.Name;
            }
            catch
            {
                // WindowsIdentity okunamazsa ortam değişkenlerine dön.
            }

            return string.IsNullOrWhiteSpace(Environment.UserDomainName)
                ? Environment.UserName
                : $"{Environment.UserDomainName}\\{Environment.UserName}";
        }

        private static void SafeReleaseComObject(object? comObject)
        {
            if (comObject is not null && Marshal.IsComObject(comObject))
            {
                try
                {
                    Marshal.FinalReleaseComObject(comObject);
                }
                catch
                {
                    // COM serbest bırakma hatasını yoksay.
                }
            }
        }

        private static bool IsStartWithWindowsEnabled()
        {
            object? serviceObj = null;
            object? rootFolderObj = null;
            object? taskObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;
                taskObj = rootFolder.GetTask(StartupTaskName);
                return taskObj is not null;
            }
            catch
            {
                return false;
            }
            finally
            {
                SafeReleaseComObject(taskObj);
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private async Task<bool> SetStartWithWindowsAsync(bool enabled)
        {
            string taskDescription = strings.StartupTaskDescription;

            try
            {
                // COM çağrısını arka planda çalıştırarak arayüzün donmasını önler.
                bool success = await Task.Run(() => enabled
                    ? EnableStartWithWindows(taskDescription)
                    : DisableStartWithWindows());

                if (!success && !isClosing)
                {
                    MessageBox.Show(
                        this,
                        enabled ? strings.StartupEnableFailed : strings.StartupDisableFailed,
                        strings.StartupDialogTitle,
                        MessageBoxButton.OK,
                        MessageBoxImage.Warning);
                }

                return success;
            }
            catch
            {
                return false;
            }
        }

        private static bool EnableStartWithWindows(string taskDescription)
        {
            string? exePath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exePath))
                return false;

            object? serviceObj = null;
            object? rootFolderObj = null;
            object? taskDefObj = null;
            object? triggerObj = null;
            object? actionObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;

                taskDefObj = service.NewTask(0);
                dynamic taskDef = taskDefObj;

                string currentUser = GetCurrentWindowsUser();

                taskDef.RegistrationInfo.Description = taskDescription;
                taskDef.Principal.UserId = currentUser;
                taskDef.Principal.LogonType = 3; // TASK_LOGON_INTERACTIVE_TOKEN
                taskDef.Principal.RunLevel = 1;  // TASK_RUNLEVEL_HIGHEST

                taskDef.Settings.Enabled = true;
                taskDef.Settings.DisallowStartIfOnBatteries = false;
                taskDef.Settings.StopIfGoingOnBatteries = false;
                taskDef.Settings.ExecutionTimeLimit = "PT0S";
                taskDef.Settings.MultipleInstances = 2; // TASK_INSTANCES_IGNORE_NEW

                triggerObj = taskDef.Triggers.Create(9); // TASK_TRIGGER_LOGON
                dynamic trigger = triggerObj;
                trigger.UserId = currentUser;
                trigger.Delay = "PT5S";

                actionObj = taskDef.Actions.Create(0); // TASK_ACTION_EXEC
                dynamic action = actionObj;
                action.Path = exePath;
                action.WorkingDirectory = System.IO.Path.GetDirectoryName(exePath) ?? string.Empty;

                rootFolder.RegisterTaskDefinition(
                    StartupTaskName,
                    taskDef,
                    6, // TASK_CREATE_OR_UPDATE
                    currentUser,
                    null,
                    3, // TASK_LOGON_INTERACTIVE_TOKEN
                    null);

                return true;
            }
            catch
            {
                return false;
            }
            finally
            {
                SafeReleaseComObject(actionObj);
                SafeReleaseComObject(triggerObj);
                SafeReleaseComObject(taskDefObj);
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private static bool DisableStartWithWindows()
        {
            object? serviceObj = null;
            object? rootFolderObj = null;

            try
            {
                var taskServiceType = Type.GetTypeFromProgID("Schedule.Service");
                if (taskServiceType is null)
                    return false;

                serviceObj = Activator.CreateInstance(taskServiceType);
                if (serviceObj is null)
                    return false;

                dynamic service = serviceObj;
                service.Connect(Type.Missing, Type.Missing, Type.Missing, Type.Missing);
                rootFolderObj = service.GetFolder("\\");
                dynamic rootFolder = rootFolderObj;
                rootFolder.DeleteTask(StartupTaskName, 0);
                return true;
            }
            catch
            {
                return !IsStartWithWindowsEnabled();
            }
            finally
            {
                SafeReleaseComObject(rootFolderObj);
                SafeReleaseComObject(serviceObj);
            }
        }

        private void ApplyLoadedSettings()
        {
            currentLanguageSetting = AppStrings.NormalizeLanguageSetting(settings.Language);
            strings = AppStrings.FromSetting(currentLanguageSetting);

            Topmost = settings.Topmost;
            hoverEnabled = settings.HoverEnabled;
            normalOpacity = Math.Clamp(settings.NormalOpacity, 0.20, 1.0);
            clickThrough = settings.ClickThrough;

            if (settings.Left.HasValue && settings.Top.HasValue &&
                IsPositionOnScreen(settings.Left.Value, settings.Top.Value))
            {
                WindowStartupLocation = WindowStartupLocation.Manual;
                Left = settings.Left.Value;
                Top = settings.Top.Value;
            }
            else
            {
                ResetPosition(save: false);
            }

            ApplyColorTheme(settings.ColorTheme, save: false);
            AnimateLayersOpacity(fullBright: false, durationMs: 0);
        }

        private void ApplyLanguage(string? languageSetting, bool save = true)
        {
            currentLanguageSetting = AppStrings.NormalizeLanguageSetting(languageSetting);
            strings = AppStrings.FromSetting(currentLanguageSetting);

            ApplyWpfMenuLocalization();
            refreshTrayTexts?.Invoke();
            UpdateTrayTooltip();

            if (save)
                SaveSettings();
        }

        private void ApplyWpfMenuLocalization()
        {
            TopmostMenuItem.Header = strings.MenuTopmost;
            ClickThroughMenuItem.Header = strings.MenuClickThrough;
            StartWithWindowsMenuItem.Header = strings.MenuStartWithWindows;
            HoverMenuItem.Header = strings.MenuHover;
            OpacityMenuItem.Header = strings.MenuOpacity;
            ColorThemeMenuItem.Header = strings.MenuColorTheme;
            LanguageMenuItem.Header = strings.MenuLanguage;
            ResetPositionMenuItem.Header = strings.MenuResetPosition;
            DiagnosticsMenuItem.Header = strings.MenuDiagnostics;
            ExitMenuItem.Header = strings.MenuExit;

            foreach (var option in OpacityMenuItem.Items.OfType<MenuItem>())
            {
                if (double.TryParse(option.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                {
                    int bgPct = (int)Math.Round(val * 100);
                    int textPct = (int)Math.Round(Math.Min(1.0, val + ContentOpacityBoost) * 100);
                    option.Header = strings.FormatOpacityOption(bgPct, textPct);
                }
            }

            foreach (var option in ColorThemeMenuItem.Items.OfType<MenuItem>())
            {
                if (option.Tag is string key)
                    option.Header = strings.GetThemeLabel(key);
            }

            foreach (var option in LanguageMenuItem.Items.OfType<MenuItem>())
            {
                if (option.Tag is string langTag)
                {
                    option.Header = langTag switch
                    {
                        "Auto" => strings.MenuLanguageAuto,
                        "en" => strings.MenuLanguageEnglish,
                        "tr" => strings.MenuLanguageTurkish,
                        _ => option.Header
                    };
                }
            }
        }

        private void SystemEvents_DisplaySettingsChanged(object? sender, EventArgs e)
        {
            if (isClosing)
                return;

            // Ekran çözünürlüğü veya monitör düzeni değiştiğinde widget dışarıda kalırsa görünür alana çek.
            Dispatcher.BeginInvoke(() =>
            {
                if (!isClosing && !IsPositionOnScreen(Left, Top))
                    ResetPosition(save: true);
            });
        }

        private static ColorThemeDefinition ResolveTheme(string? key)
        {
            return ColorThemes.FirstOrDefault(t =>
                t.Key.Equals(key, StringComparison.OrdinalIgnoreCase))
                ?? ColorThemes[0];
        }

        private void ApplyColorTheme(string? themeKey, bool save = true)
        {
            var theme = ResolveTheme(themeKey);
            currentThemeKey = theme.Key;

            var cpuColor = (Color)ColorConverter.ConvertFromString(theme.CpuHex);
            var gpuColor = (Color)ColorConverter.ConvertFromString(theme.GpuHex);

            CpuTempText.Foreground = new SolidColorBrush(cpuColor);
            GpuTempText.Foreground = new SolidColorBrush(gpuColor);

            if (trayIcon is not null)
            {
                var oldIcon = trayIcon.Icon;
                trayIcon.Icon = CreateTrayIcon(theme.CpuHex, theme.GpuHex);
                oldIcon?.Dispose();
            }

            if (save)
                SaveSettings();
        }

        private bool IsPositionOnScreen(double left, double top)
        {
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vRight = vLeft + SystemParameters.VirtualScreenWidth;
            double vBottom = vTop + SystemParameters.VirtualScreenHeight;

            return left >= vLeft - 20 &&
                   top >= vTop - 20 &&
                   left + Width <= vRight + 20 &&
                   top + Height <= vBottom + 20;
        }

        private void ResetPosition(bool save = true)
        {
            var workArea = SystemParameters.WorkArea;
            WindowStartupLocation = WindowStartupLocation.Manual;
            Left = workArea.Right - Width - 20;
            Top = workArea.Top + 20;

            if (save)
                SaveSettings();
        }

        protected override void OnSourceInitialized(EventArgs e)
        {
            base.OnSourceInitialized(e);
            ApplyWindowExtendedStyles();
        }

        private void ApplyWindowExtendedStyles()
        {
            var hwnd = new WindowInteropHelper(this).Handle;
            if (hwnd == IntPtr.Zero)
                return;

            int style = GetWindowLong(hwnd, GwlExStyle);
            style |= WsExToolWindow;

            if (clickThrough)
                style |= WsExTransparent;
            else
                style &= ~WsExTransparent;

            SetWindowLong(hwnd, GwlExStyle, style);
            UpdateTrayTooltip();
        }

        private async Task PollTemperaturesLoopAsync(CancellationToken token)
        {
            ReadAndDispatchTemperatures(token);

            using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
            try
            {
                while (await timer.WaitForNextTickAsync(token).ConfigureAwait(false))
                {
                    ReadAndDispatchTemperatures(token);
                }
            }
            catch (OperationCanceledException)
            {
                // Kapanışta normal iptal.
            }
        }

        private void ReadAndDispatchTemperatures(CancellationToken token)
        {
            if (token.IsCancellationRequested || isClosing)
                return;

            float? cpuTemp = null;
            float? gpuTemp = null;

            lock (hardwareLock)
            {
                if (isClosing || token.IsCancellationRequested)
                    return;

                try
                {
                    foreach (var hardware in computer.Hardware)
                        UpdateHardware(hardware);

                    cpuTemp = SelectCpuSensor(computer.Hardware)?.Value;
                    gpuTemp = SelectGpuSensor(computer.Hardware)?.Value;
                }
                catch
                {
                    return;
                }
            }

            if (token.IsCancellationRequested || isClosing)
                return;

            Dispatcher.BeginInvoke(() =>
            {
                if (isClosing)
                    return;

                UpdateTempText(CpuTempText, cpuTemp);
                UpdateTempText(GpuTempText, gpuTemp);
            });
        }

        private static void UpdateTempText(TextBlock target, float? temp)
        {
            if (!temp.HasValue)
            {
                target.FontSize = TwoDigitFontSize;
                target.Text = "--";
                return;
            }

            int rounded = (int)Math.Round(temp.Value);
            // 100°C ve üzerindeki 3 haneli değerlerin çizgiyle çakışmaması için puntoyu küçült.
            target.FontSize = rounded >= 100 ? ThreeDigitFontSize : TwoDigitFontSize;
            target.Text = rounded.ToString(CultureInfo.InvariantCulture);
        }

        private static IEnumerable<ISensor> GetSensors(IHardware hardware)
        {
            foreach (var sensor in hardware.Sensors)
                yield return sensor;

            foreach (var sub in hardware.SubHardware)
            {
                foreach (var sensor in GetSensors(sub))
                    yield return sensor;
            }
        }

        private static void UpdateHardware(IHardware hardware)
        {
            hardware.Update();

            foreach (var sub in hardware.SubHardware)
                UpdateHardware(sub);
        }

        private static ISensor? SelectCpuSensor(IEnumerable<IHardware> hardwareList)
        {
            var sensors = hardwareList
                .Where(h => h.HardwareType == HardwareType.Cpu)
                .SelectMany(GetSensors)
                .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue && s.Value.Value > 0f && s.Value.Value < 150f)
                .ToList();

            return sensors
                .OrderByDescending(s =>
                    s.Name.Contains("Tctl/Tdie", StringComparison.OrdinalIgnoreCase) ? 4 :
                    s.Name.Contains("Package", StringComparison.OrdinalIgnoreCase) ? 3 :
                    s.Name.Contains("Core Average", StringComparison.OrdinalIgnoreCase) ? 2 :
                    s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) ? 1 : 0)
                .FirstOrDefault();
        }

        private static ISensor? SelectGpuSensor(IEnumerable<IHardware> hardwareList)
        {
            // GPU önceliğini koruyarak her kartın kendi en iyi sensörünü sırayla ara (harici GPU dahili GPU'ya ezilmesin).
            var orderedGpus = hardwareList
                .Where(h =>
                    h.HardwareType == HardwareType.GpuNvidia ||
                    h.HardwareType == HardwareType.GpuAmd ||
                    h.HardwareType == HardwareType.GpuIntel)
                .OrderByDescending(h =>
                    h.HardwareType == HardwareType.GpuNvidia ? 3 :
                    h.HardwareType == HardwareType.GpuAmd ? 2 : 1);

            foreach (var gpu in orderedGpus)
            {
                var bestSensor = GetSensors(gpu)
                    .Where(s => s.SensorType == SensorType.Temperature && s.Value.HasValue && s.Value.Value > 0f && s.Value.Value < 150f)
                    .OrderByDescending(s =>
                        s.Name.Equals("GPU Core", StringComparison.OrdinalIgnoreCase) ? 4 :
                        s.Name.Contains("GPU Core", StringComparison.OrdinalIgnoreCase) ? 3 :
                        (s.Name.Contains("Core", StringComparison.OrdinalIgnoreCase) &&
                         !s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase)) ? 2 :
                        (!s.Name.Contains("Hot Spot", StringComparison.OrdinalIgnoreCase) &&
                         !s.Name.Contains("Memory", StringComparison.OrdinalIgnoreCase)) ? 1 : 0)
                    .FirstOrDefault();

                if (bestSensor is not null)
                    return bestSensor;
            }

            return null;
        }

        private void AnimateLayersOpacity(bool fullBright, int durationMs = 140)
        {
            double bgTarget = fullBright ? 1.0 : normalOpacity;
            double contentTarget = fullBright ? 1.0 : Math.Min(1.0, normalOpacity + ContentOpacityBoost);

            if (durationMs <= 0)
            {
                BackgroundLayer.BeginAnimation(OpacityProperty, null);
                ContentLayer.BeginAnimation(OpacityProperty, null);
                BackgroundLayer.Opacity = bgTarget;
                ContentLayer.Opacity = contentTarget;
                return;
            }

            var duration = TimeSpan.FromMilliseconds(durationMs);
            var ease = new QuadraticEase { EasingMode = EasingMode.EaseOut };

            BackgroundLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(bgTarget, duration) { EasingFunction = ease });
            ContentLayer.BeginAnimation(OpacityProperty, new DoubleAnimation(contentTarget, duration) { EasingFunction = ease });
        }

        private void SetTopmost(bool enabled)
        {
            Topmost = enabled;
            SaveSettings();
        }

        private void SetClickThrough(bool enabled)
        {
            clickThrough = enabled;
            ApplyWindowExtendedStyles();

            if (clickThrough)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SetHoverEnabled(bool enabled)
        {
            hoverEnabled = enabled;

            if (hoverEnabled && IsMouseOver && !clickThrough)
                AnimateLayersOpacity(fullBright: true);
            else if (!isContextMenuOpen)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SetNormalOpacity(double value)
        {
            normalOpacity = Math.Clamp(value, 0.20, 1.0);

            if (!hoverEnabled || !IsMouseOver || clickThrough)
                AnimateLayersOpacity(fullBright: false);

            SaveSettings();
        }

        private void SaveSettings()
        {
            settings.Left = Left;
            settings.Top = Top;
            settings.NormalOpacity = normalOpacity;
            settings.Topmost = Topmost;
            settings.HoverEnabled = hoverEnabled;
            settings.ClickThrough = clickThrough;
            settings.ColorTheme = currentThemeKey;
            settings.Language = currentLanguageSetting;
            settings.Save();
        }

        // WPF Sağ Tık Menüsü
        private void ContextMenu_Opened(object sender, RoutedEventArgs e)
        {
            isContextMenuOpen = true;
            TopmostMenuItem.IsChecked = Topmost;
            ClickThroughMenuItem.IsChecked = clickThrough;
            StartWithWindowsMenuItem.IsChecked = IsStartWithWindowsEnabled();
            HoverMenuItem.IsChecked = hoverEnabled;

            foreach (var option in OpacityMenuItem.Items.OfType<MenuItem>())
            {
                if (double.TryParse(option.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double val))
                    option.IsChecked = Math.Abs(val - normalOpacity) < 0.01;
            }

            foreach (var option in ColorThemeMenuItem.Items.OfType<MenuItem>())
            {
                option.IsChecked = string.Equals(option.Tag?.ToString(), currentThemeKey, StringComparison.OrdinalIgnoreCase);
            }

            foreach (var option in LanguageMenuItem.Items.OfType<MenuItem>())
            {
                option.IsChecked = string.Equals(option.Tag?.ToString(), currentLanguageSetting, StringComparison.OrdinalIgnoreCase);
            }
        }

        private void ContextMenu_Closed(object sender, RoutedEventArgs e)
        {
            isContextMenuOpen = false;

            if (!IsMouseOver || !hoverEnabled || clickThrough)
                AnimateLayersOpacity(fullBright: false);
        }

        private void TopmostMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetTopmost(item.IsChecked);
        }

        private void ClickThroughMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetClickThrough(item.IsChecked);
        }

        private async void StartWithWindowsMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
            {
                bool targetState = item.IsChecked;
                bool success = await SetStartWithWindowsAsync(targetState);
                if (!success)
                    item.IsChecked = !targetState;
            }
        }

        private void HoverMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item)
                SetHoverEnabled(item.IsChecked);
        }

        private void OpacityMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item &&
                double.TryParse(item.Tag?.ToString(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value))
            {
                SetNormalOpacity(value);
            }
        }

        private void ColorThemeMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is string themeKey)
                ApplyColorTheme(themeKey);
        }

        private void LanguageMenuItem_Click(object sender, RoutedEventArgs e)
        {
            if (sender is MenuItem item && item.Tag is string languageTag)
                ApplyLanguage(languageTag);
        }

        private void ResetPositionMenuItem_Click(object sender, RoutedEventArgs e) => ResetPosition();
        private void DiagnosticsMenuItem_Click(object sender, RoutedEventArgs e) => ShowSensorDiagnostics();
        private void ExitMenuItem_Click(object sender, RoutedEventArgs e) => Close();

        // Fare Etkileşimleri
        private void Window_MouseEnter(object sender, MouseEventArgs e)
        {
            if (hoverEnabled && !clickThrough)
                AnimateLayersOpacity(fullBright: true);
        }

        private void Window_MouseLeave(object sender, MouseEventArgs e)
        {
            if (!isContextMenuOpen)
                AnimateLayersOpacity(fullBright: false);
        }

        protected override void OnMouseLeftButtonDown(MouseButtonEventArgs e)
        {
            base.OnMouseLeftButtonDown(e);

            if (!clickThrough && e.ButtonState == MouseButtonState.Pressed)
            {
                try
                {
                    DragMove();
                    SaveSettings();
                }
                catch (InvalidOperationException)
                {
                    // Hızlı tıklamada sürükleme iptal olursa yoksay.
                }
            }
        }

        // Sistem Tepsisi (Tray Icon)
        private void InitializeTrayIcon()
        {
            var darkBg = Drawing.Color.FromArgb(30, 34, 44);
            var lightText = Drawing.Color.FromArgb(240, 242, 248);

            var menu = new Forms.ContextMenuStrip
            {
                Renderer = new DarkMenuRenderer(),
                BackColor = darkBg,
                ForeColor = lightText,
                Font = new Drawing.Font("Segoe UI", 9.5f)
            };

            var topmostItem = new Forms.ToolStripMenuItem(strings.MenuTopmost) { CheckOnClick = true };
            topmostItem.Click += (_, _) => Dispatcher.Invoke(() => SetTopmost(topmostItem.Checked));

            var lockItem = new Forms.ToolStripMenuItem(strings.MenuClickThrough) { CheckOnClick = true };
            lockItem.Click += (_, _) => Dispatcher.Invoke(() => SetClickThrough(lockItem.Checked));

            var startupItem = new Forms.ToolStripMenuItem(strings.MenuStartWithWindows) { CheckOnClick = true };
            startupItem.Click += (_, _) => _ = Dispatcher.InvokeAsync(async () =>
            {
                bool targetState = startupItem.Checked;
                bool success = await SetStartWithWindowsAsync(targetState);
                if (!success)
                    startupItem.Checked = !targetState;
            });

            var hoverItem = new Forms.ToolStripMenuItem(strings.MenuHover) { CheckOnClick = true };
            hoverItem.Click += (_, _) => Dispatcher.Invoke(() => SetHoverEnabled(hoverItem.Checked));

            var opacityRoot = new Forms.ToolStripMenuItem(strings.MenuOpacity);
            opacityRoot.DropDown.BackColor = darkBg;
            opacityRoot.DropDown.ForeColor = lightText;
            opacityRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(opacityRoot.DropDown.Handle);

            double[] opacityLevels = [0.20, 0.30, 0.45, 0.60, 0.80, 1.00];
            var opacityItems = new List<(Forms.ToolStripMenuItem Item, double Value)>();

            foreach (double level in opacityLevels)
            {
                int bgPct = (int)Math.Round(level * 100);
                int textPct = (int)Math.Round(Math.Min(1.0, level + ContentOpacityBoost) * 100);
                var opt = new Forms.ToolStripMenuItem(strings.FormatOpacityOption(bgPct, textPct));
                double captured = level;
                opt.Click += (_, _) => Dispatcher.Invoke(() => SetNormalOpacity(captured));
                opacityRoot.DropDownItems.Add(opt);
                opacityItems.Add((opt, captured));
            }

            var themeRoot = new Forms.ToolStripMenuItem(strings.MenuColorTheme);
            themeRoot.DropDown.BackColor = darkBg;
            themeRoot.DropDown.ForeColor = lightText;
            themeRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(themeRoot.DropDown.Handle);

            var themeItems = new List<(Forms.ToolStripMenuItem Item, string Key)>();

            foreach (var theme in ColorThemes)
            {
                var opt = new Forms.ToolStripMenuItem(strings.GetThemeLabel(theme.Key));
                string capturedKey = theme.Key;
                opt.Click += (_, _) => Dispatcher.Invoke(() => ApplyColorTheme(capturedKey));
                themeRoot.DropDownItems.Add(opt);
                themeItems.Add((opt, capturedKey));
            }

            var languageRoot = new Forms.ToolStripMenuItem(strings.MenuLanguage);
            languageRoot.DropDown.BackColor = darkBg;
            languageRoot.DropDown.ForeColor = lightText;
            languageRoot.DropDown.Opened += (_, _) => ApplyRoundedCorners(languageRoot.DropDown.Handle);

            var languageItems = new List<(Forms.ToolStripMenuItem Item, string Tag)>();
            foreach (string langTag in new[] { "Auto", "en", "tr" })
            {
                string initialText = langTag switch
                {
                    "Auto" => strings.MenuLanguageAuto,
                    "en" => strings.MenuLanguageEnglish,
                    _ => strings.MenuLanguageTurkish
                };

                var opt = new Forms.ToolStripMenuItem(initialText);
                string capturedLang = langTag;
                opt.Click += (_, _) => Dispatcher.Invoke(() => ApplyLanguage(capturedLang));
                languageRoot.DropDownItems.Add(opt);
                languageItems.Add((opt, capturedLang));
            }

            var resetItem = new Forms.ToolStripMenuItem(strings.MenuResetPosition);
            resetItem.Click += (_, _) => Dispatcher.Invoke(() => ResetPosition());

            var diagItem = new Forms.ToolStripMenuItem(strings.MenuDiagnostics);
            diagItem.Click += (_, _) => Dispatcher.Invoke(ShowSensorDiagnostics);

            var exitItem = new Forms.ToolStripMenuItem(strings.MenuExit);
            exitItem.Click += (_, _) => Dispatcher.Invoke(Close);

            menu.Items.AddRange(new Forms.ToolStripItem[]
            {
                topmostItem,
                lockItem,
                startupItem,
                new Forms.ToolStripSeparator(),
                hoverItem,
                opacityRoot,
                themeRoot,
                languageRoot,
                new Forms.ToolStripSeparator(),
                resetItem,
                diagItem,
                new Forms.ToolStripSeparator(),
                exitItem
            });

            refreshTrayTexts = () =>
            {
                topmostItem.Text = strings.MenuTopmost;
                lockItem.Text = strings.MenuClickThrough;
                startupItem.Text = strings.MenuStartWithWindows;
                hoverItem.Text = strings.MenuHover;
                opacityRoot.Text = strings.MenuOpacity;
                themeRoot.Text = strings.MenuColorTheme;
                languageRoot.Text = strings.MenuLanguage;
                resetItem.Text = strings.MenuResetPosition;
                diagItem.Text = strings.MenuDiagnostics;
                exitItem.Text = strings.MenuExit;

                foreach (var (item, value) in opacityItems)
                {
                    int bgPct = (int)Math.Round(value * 100);
                    int textPct = (int)Math.Round(Math.Min(1.0, value + ContentOpacityBoost) * 100);
                    item.Text = strings.FormatOpacityOption(bgPct, textPct);
                }

                foreach (var (item, key) in themeItems)
                    item.Text = strings.GetThemeLabel(key);

                foreach (var (item, tag) in languageItems)
                {
                    item.Text = tag switch
                    {
                        "Auto" => strings.MenuLanguageAuto,
                        "en" => strings.MenuLanguageEnglish,
                        _ => strings.MenuLanguageTurkish
                    };
                }
            };

            menu.Opening += (_, _) =>
            {
                topmostItem.Checked = Topmost;
                lockItem.Checked = clickThrough;
                startupItem.Checked = IsStartWithWindowsEnabled();
                hoverItem.Checked = hoverEnabled;

                foreach (var (item, value) in opacityItems)
                    item.Checked = Math.Abs(value - normalOpacity) < 0.01;

                foreach (var (item, key) in themeItems)
                    item.Checked = key.Equals(currentThemeKey, StringComparison.OrdinalIgnoreCase);

                foreach (var (item, tag) in languageItems)
                    item.Checked = tag.Equals(currentLanguageSetting, StringComparison.OrdinalIgnoreCase);
            };

            menu.Opened += (_, _) => ApplyRoundedCorners(menu.Handle);

            var activeTheme = ResolveTheme(currentThemeKey);
            trayIcon = new Forms.NotifyIcon
            {
                Icon = CreateTrayIcon(activeTheme.CpuHex, activeTheme.GpuHex),
                Visible = true,
                ContextMenuStrip = menu
            };

            trayIcon.DoubleClick += (_, _) => Dispatcher.Invoke(() => SetClickThrough(!clickThrough));
            UpdateTrayTooltip();
        }

        private static void ApplyRoundedCorners(IntPtr hwnd)
        {
            if (hwnd == IntPtr.Zero)
                return;

            try
            {
                int preference = 2; // DWMWCP_ROUND
                DwmSetWindowAttribute(hwnd, 33, ref preference, sizeof(int));
            }
            catch
            {
                // Desteklemeyen eski Windows sürümlerinde sessizce geç.
            }
        }

        private void UpdateTrayTooltip()
        {
            if (trayIcon is null)
                return;

            trayIcon.Text = clickThrough
                ? strings.TrayTooltipLocked
                : strings.TrayTooltipUnlocked;
        }

        private static Drawing.Icon CreateTrayIcon(string cpuHex, string gpuHex)
        {
            const float size = 32f;
            const float pad = 2f;
            const float width = size - 2f * pad;
            const float cornerDiameter = 12f;

            using var bmp = new Drawing.Bitmap(32, 32);
            using var g = Drawing.Graphics.FromImage(bmp);
            g.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
            g.Clear(Drawing.Color.Transparent);

            // Uygulama simgesi (app.ico) ile tutarlı yuvarlatılmış kare çerçeve oluştur.
            using var path = new Drawing.Drawing2D.GraphicsPath();
            path.AddArc(pad, pad, cornerDiameter, cornerDiameter, 180f, 90f);
            path.AddArc(pad + width - cornerDiameter, pad, cornerDiameter, cornerDiameter, 270f, 90f);
            path.AddArc(pad + width - cornerDiameter, pad + width - cornerDiameter, cornerDiameter, cornerDiameter, 0f, 90f);
            path.AddArc(pad, pad + width - cornerDiameter, cornerDiameter, cornerDiameter, 90f, 90f);
            path.CloseFigure();

            using var bgBrush = new Drawing.SolidBrush(Drawing.Color.FromArgb(18, 21, 28));
            using var borderPen = new Drawing.Pen(Drawing.Color.FromArgb(74, 85, 104), 1.6f);
            using var diagPen = new Drawing.Pen(Drawing.Color.FromArgb(160, 98, 112, 139), 1.3f);
            using var cpuBrush = new Drawing.SolidBrush(Drawing.ColorTranslator.FromHtml(cpuHex));
            using var gpuBrush = new Drawing.SolidBrush(Drawing.ColorTranslator.FromHtml(gpuHex));

            g.FillPath(bgBrush, path);
            g.DrawPath(borderPen, path);
            g.DrawLine(diagPen, 7f, 25f, 25f, 7f);
            g.FillEllipse(cpuBrush, 6.5f, 6.5f, 8.5f, 8.5f);
            g.FillEllipse(gpuBrush, 17f, 17f, 8.5f, 8.5f);

            IntPtr hIcon = bmp.GetHicon();
            try
            {
                using var temp = Drawing.Icon.FromHandle(hIcon);
                return (Drawing.Icon)temp.Clone();
            }
            finally
            {
                DestroyIcon(hIcon);
            }
        }

        private void ShowSensorDiagnostics()
        {
            var result = new StringBuilder();

            lock (hardwareLock)
            {
                var activeCpu = SelectCpuSensor(computer.Hardware);
                var activeGpu = SelectGpuSensor(computer.Hardware);

                result.AppendLine($"{strings.DiagnosticsSelectedCpu}: {(activeCpu is not null ? $"{activeCpu.Name} ({activeCpu.Value:0.#} °C)" : strings.DiagnosticsNotFound)}");
                result.AppendLine($"{strings.DiagnosticsSelectedGpu}: {(activeGpu is not null ? $"{activeGpu.Name} ({activeGpu.Value:0.#} °C)" : strings.DiagnosticsNotFound)}");
                result.AppendLine("========================================");
                result.AppendLine();

                foreach (var hardware in computer.Hardware)
                {
                    UpdateHardware(hardware);

                    result.AppendLine($"{strings.DiagnosticsHardwareLabel}: {hardware.Name}");
                    result.AppendLine($"{strings.DiagnosticsTypeLabel}: {hardware.HardwareType}");

                    bool anyTemp = false;
                    foreach (var sensor in GetSensors(hardware))
                    {
                        if (sensor.SensorType == SensorType.Temperature)
                        {
                            anyTemp = true;
                            string val = sensor.Value.HasValue ? $"{sensor.Value:0.#} °C" : "--";
                            result.AppendLine($"  • {sensor.Name}: {val}");
                        }
                    }

                    if (!anyTemp)
                        result.AppendLine(strings.DiagnosticsNoTempForHardware);

                    result.AppendLine("----------------------------------------");
                }
            }

            string report = result.Length > 0 ? result.ToString() : strings.DiagnosticsNoSensorsOverall;

            // Çok çekirdekli sistemlerde ekran taşmasını önlemek için kaydırılabilir ve kopyalanabilir pencere.
            var dialog = new Window
            {
                Title = strings.DiagnosticsWindowTitle,
                Width = 480,
                Height = 460,
                MinWidth = 360,
                MinHeight = 300,
                WindowStartupLocation = WindowStartupLocation.CenterScreen,
                Background = new SolidColorBrush(Color.FromRgb(22, 26, 35)),
                Foreground = new SolidColorBrush(Color.FromRgb(240, 242, 248)),
                Topmost = true
            };

            var layout = new Grid { Margin = new Thickness(12) };
            layout.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
            layout.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

            var textBox = new TextBox
            {
                Text = report,
                IsReadOnly = true,
                FontFamily = new FontFamily("Consolas"),
                FontSize = 12,
                Background = new SolidColorBrush(Color.FromRgb(15, 18, 25)),
                Foreground = new SolidColorBrush(Color.FromRgb(226, 232, 240)),
                BorderBrush = new SolidColorBrush(Color.FromRgb(58, 65, 82)),
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Auto,
                TextWrapping = TextWrapping.NoWrap,
                Padding = new Thickness(8)
            };
            Grid.SetRow(textBox, 0);

            var buttonPanel = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                HorizontalAlignment = HorizontalAlignment.Right,
                Margin = new Thickness(0, 10, 0, 0)
            };

            var copyButton = new Button
            {
                Content = strings.ButtonCopy,
                Padding = new Thickness(14, 6, 14, 6),
                Margin = new Thickness(0, 0, 8, 0)
            };
            copyButton.Click += (_, _) =>
            {
                try
                {
                    Clipboard.SetText(report);
                    copyButton.Content = strings.ButtonCopied;
                }
                catch
                {
                    // Pano erişim hatasını yoksay.
                }
            };

            var closeButton = new Button
            {
                Content = strings.ButtonClose,
                Padding = new Thickness(18, 6, 18, 6),
                IsDefault = true,
                IsCancel = true
            };
            closeButton.Click += (_, _) => dialog.Close();

            buttonPanel.Children.Add(copyButton);
            buttonPanel.Children.Add(closeButton);
            Grid.SetRow(buttonPanel, 1);

            layout.Children.Add(textBox);
            layout.Children.Add(buttonPanel);
            dialog.Content = layout;

            dialog.ShowDialog();
        }

        protected override void OnClosed(EventArgs e)
        {
            isClosing = true;
            SystemEvents.DisplaySettingsChanged -= SystemEvents_DisplaySettingsChanged;
            pollCts.Cancel();
            SaveSettings();

            lock (hardwareLock)
            {
                try
                {
                    computer.Close();
                }
                catch
                {
                    // Kapanışta sürücü hatasını yoksay.
                }
            }

            try
            {
                // Arka plan okuma döngüsünün temizce sonlanmasını kısa süre bekle.
                pollTask.Wait(TimeSpan.FromMilliseconds(500));
            }
            catch
            {
                // İptal veya zaman aşımını yoksay.
            }

            if (trayIcon is not null)
            {
                trayIcon.Visible = false;
                trayIcon.ContextMenuStrip?.Dispose();
                trayIcon.Icon?.Dispose();
                trayIcon.Dispose();
                trayIcon = null;
            }

            pollCts.Dispose();
            base.OnClosed(e);
        }

        private sealed class DarkMenuRenderer : Forms.ToolStripProfessionalRenderer
        {
            public DarkMenuRenderer() : base(new DarkMenuColorTable())
            {
                RoundedEdges = false;
            }

            protected override void OnRenderItemText(Forms.ToolStripItemTextRenderEventArgs e)
            {
                e.TextColor = Drawing.Color.FromArgb(240, 242, 248);
                base.OnRenderItemText(e);
            }

            protected override void OnRenderArrow(Forms.ToolStripArrowRenderEventArgs e)
            {
                e.ArrowColor = Drawing.Color.FromArgb(180, 188, 204);
                base.OnRenderArrow(e);
            }

            protected override void OnRenderSeparator(Forms.ToolStripSeparatorRenderEventArgs e)
            {
                int y = e.Item.Height / 2;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(52, 59, 74));
                e.Graphics.DrawLine(pen, 8, y, e.Item.Width - 8, y);
            }

            protected override void OnRenderItemCheck(Forms.ToolStripItemImageRenderEventArgs e)
            {
                e.Graphics.SmoothingMode = Drawing.Drawing2D.SmoothingMode.AntiAlias;
                var r = e.ImageRectangle;
                using var pen = new Drawing.Pen(Drawing.Color.FromArgb(240, 242, 248), 1.8f);
                e.Graphics.DrawLines(pen, new Drawing.Point[]
                {
                    new(r.Left + 3, r.Top + r.Height / 2),
                    new(r.Left + r.Width / 2 - 1, r.Bottom - 4),
                    new(r.Right - 3, r.Top + 4)
                });
            }
        }

        private sealed class DarkMenuColorTable : Forms.ProfessionalColorTable
        {
            private static readonly Drawing.Color Bg = Drawing.Color.FromArgb(30, 34, 44);
            private static readonly Drawing.Color Hover = Drawing.Color.FromArgb(46, 53, 68);
            private static readonly Drawing.Color Border = Drawing.Color.FromArgb(58, 65, 82);

            public override Drawing.Color ToolStripDropDownBackground => Bg;
            public override Drawing.Color ImageMarginGradientBegin => Bg;
            public override Drawing.Color ImageMarginGradientMiddle => Bg;
            public override Drawing.Color ImageMarginGradientEnd => Bg;
            public override Drawing.Color MenuBorder => Border;
            public override Drawing.Color MenuItemBorder => Hover;
            public override Drawing.Color MenuItemSelected => Hover;
            public override Drawing.Color MenuItemSelectedGradientBegin => Hover;
            public override Drawing.Color MenuItemSelectedGradientEnd => Hover;
            public override Drawing.Color MenuItemPressedGradientBegin => Hover;
            public override Drawing.Color MenuItemPressedGradientEnd => Hover;
            public override Drawing.Color CheckBackground => Drawing.Color.Transparent;
            public override Drawing.Color CheckSelectedBackground => Drawing.Color.Transparent;
            public override Drawing.Color CheckPressedBackground => Drawing.Color.Transparent;
            public override Drawing.Color SeparatorDark => Drawing.Color.FromArgb(52, 59, 74);
            public override Drawing.Color SeparatorLight => Drawing.Color.FromArgb(52, 59, 74);
        }

        [DllImport("user32.dll")]
        private static extern int GetWindowLong(IntPtr hwnd, int index);

        [DllImport("user32.dll")]
        private static extern int SetWindowLong(IntPtr hwnd, int index, int newStyle);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);
    }
}
```

---

## 7. Sıfırdan Derleme ve Tek Dosya (`.exe`) Yayınlama

Gerekli SDK: **.NET 10 SDK** (veya uyumlu daha yeni .NET SDK, Windows x64)

1. Klasör yapısını oluşturup Bölüm 6'daki kaynak dosyaları yerleştirin.
2. Google Fonts `Nunito` arşivinin **`static/`** klasöründen `Nunito-Bold.ttf` ve `Nunito-SemiBold.ttf` dosyalarını `TempWidgetV3\TempWidgetV3\Fonts\` içine kopyalayın.
3. Bölüm 5'teki PowerShell betiğini `TempWidgetV3\TempWidgetV3` klasöründe çalıştırarak `app.ico` dosyasını üretin.
4. Proje kök dizininde (`TempWidgetV3`) şu komutu çalıştırın:

```powershell
dotnet publish .\TempWidgetV3\TempWidgetV3.csproj -c Release -r win-x64 --self-contained true -o .\Publish
```

---

## 8. Son Kullanıcı Kullanım, Sorun Giderme ve Kaldırma

* **İlk Çalıştırma:** İmzalanmamış özel bir uygulama olduğu için Windows SmartScreen uyarısı çıkarsa **Ek bilgi → Yine de çalıştır** seçilmelidir.
* **PawnIO Kurulumu:** İlk açılışta PawnIO kurulu değilse gelen pencerede **Evet / Yes** seçildiğinde sürücü otomatik yüklenir. **İptal / Cancel** seçilirse bir daha sorulmaz.
* **Oyun Kilidi ve Tam Ekran Notu:** Widget, **Çerçevesiz Pencere (Borderless Windowed)** oyunların üzerinde görünür; *Exclusive Fullscreen* oyunların üzerine çıkmaz. Kilitliyken sistem tepsisi ikonuna **çift tıklayarak** kilidi açabilirsiniz.
* **Tamamen Kaldırma (Uninstall):**
  1. `TempWidgetV3.exe` dosyasını silin.
  2. Menüden **Windows ile başlat / Start with Windows** tikini kapatın.
  3. `%AppData%\TempWidgetV3` klasörünü silin.
  4. İsterseniz yönetici terminalinde `winget uninstall namazso.PawnIO` çalıştırın.