# TempWidgetV3

*Dil seçimi: [English](README.md) | **Türkçe***

Windows 11 estetiğine uyumlu, kurulumsuz, hafif ve karanlık temalı **CPU / GPU sıcaklık widget'ı**.

> Tek bir `.exe` dosyası olarak çalışır. Ek çalışma zamanı (`.NET`) kurulumu gerektirmez.

---

## Özellikler

* **Tek Dosya (Portable):** `.NET 10`, `Nunito` fontları ve donanım kütüphaneleri tek bir `TempWidgetV3.exe` içine gömülüdür.
* **Çift Katmanlı Opaklık:** Arka plan ve rakam opaklığı ayrı yönetilir; rakamlar her zaman arka plandan **+%30 daha okunaklı** görünür.
* **3 Haneli Sıcaklık Uyumu:** `100 °C` ve üzerindeki sıcaklıklarda yazı boyutu otomatik küçülür, diyagonal çizgiyle çakışmaz.
* **Oyun Kilidi (Click-Through):** Fare tıklamalarını arkadaki pencereye/oyuna geçirir. Sistem tepsisi ikonuna **çift tıklayarak** anında açılıp kapatılır.
* **Otomatik PawnIO Sürücü Yönetimi:** Eski `WinRing0` yerine Microsoft imzalı modern **PawnIO** sürücüsünü kullanır. Kurulu değilse ilk açılışta `winget` üzerinden otomatik kurulum teklif eder.
* **UAC Sormadan Otomatik Başlatma:** Windows Görev Zamanlayıcı COM API (`Schedule.Service`) ile oturum açılışında sessizce başlar.
* **Tek Örnek Koruması (`Mutex`):** Uygulamanın yanlışlıkla birden fazla kez açılmasını engeller.
* **Çoklu GPU & Monitör Güvenliği:** Harici GPU'yu (`NVIDIA > AMD > Intel`) önceliklendirir; ekran düzeni değiştiğinde dışarıda kalan widget'ı görünür alana çeker.
* **Kaydırılabilir Sensör Tanılama:** Tüm algılanan sıcaklık sensörlerini listeleyen ve **Panoya Kopyala** butonuna sahip koyu tanılama penceresi içerir.
* **Çift Dilli Arayüz (Türkçe / English):** Açılışta Windows sistem dilini otomatik algılar; menüdeki **Dil / Language** seçeneğiyle (`Otomatik`, `English`, `Türkçe`) anında değiştirilebilir.
* **5 Renk Teması & Kalıcı Ayarlar:** Tüm tercihler `%AppData%\TempWidgetV3\settings.json` dosyasında saklanır.

---

## İndirme ve Kurulum

1. Sağdaki **[Releases](../../releases)** bölümünden en güncel `TempWidgetV3.exe` dosyasını indirin.
2. İstediğiniz bir klasöre yerleştirip çift tıklayarak çalıştırın.
   * *İmzalanmamış bireysel bir uygulama olduğu için Windows SmartScreen uyarısı çıkarsa **Ek bilgi → Yine de çalıştır** seçin.*
3. İlk açılışta sisteminizde **PawnIO** sürücüsü kurulu değilse gelen pencerede **Evet** diyerek otomatik kurabilirsiniz.

> **Oyun İçi Kullanım Notu:** Widget, **Çerçevesiz Pencere (Borderless Windowed)** modundaki oyunların üzerinde görünür; *Exclusive Fullscreen* (özel tam ekran) oyunların üzerine çıkmaz.

---

## Kaynaktan Derleme

Gerekli SDK: **.NET 10 SDK** (veya daha yeni uyumlu .NET SDK, Windows x64)

```powershell
dotnet publish .\TempWidgetV3\TempWidgetV3.csproj -c Release -r win-x64 --self-contained true -o .\Publish
```

İşlem tamamlandığında `Publish\TempWidgetV3.exe` tek başına çalışmaya hazır olur.

Detaylı mimari açıklamalar ve tüm dokümantasyon için:
* [TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.md](TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.md)
* [TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.pdf](TempWidgetV3_Kapsamli_Proje_Dokumantasyonu.pdf)

---

## Kaldırma (Uninstall)

1. `TempWidgetV3.exe` dosyasını silin.
2. Sağ tık menüsünden **Windows ile başlat** tikini kapatın (veya Görev Zamanlayıcı'dan `TempWidgetV3` görevini silin).
3. `%AppData%\TempWidgetV3` klasörünü silin.
4. İsterseniz PawnIO sürücüsünü kaldırmak için yönetici terminalinde `winget uninstall namazso.PawnIO` çalıştırın.

---

## Üçüncü Parti Bileşenler ve Lisans

* Proje kaynak kodları **MIT Lisansı** altında paylaşılmıştır ([LICENSE](LICENSE)).
* Donanım sensör okumaları için [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (**MPL-2.0**) ve [PawnIO](https://pawnio.eu) kullanılır.
* Arayüz yazı tipi olarak Google Fonts [Nunito](https://fonts.google.com/specimen/Nunito) (**SIL Open Font License**) kullanılmıştır.
