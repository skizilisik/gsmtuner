# GSMTuner

Windows için modern Android/Samsung cihaz aracı (WinForms, C# 5, .NET Framework 4.x).

## Özellikler (1.1)
- **Cihaz yönetimi:** USB/Wi-Fi adb, canlılık kontrolü, fabrika modeli + pazarlama adı + kod adı + şarj yüzdesi
- **Paketler:** 144 paketlik katalog, aç/kapat, filtre, etki analizi (risk + etkilenecek servisler), profil kaydet/yükle, CSV dışa aktar
- **APK yedekle/geri yükle:** split APK birleştirme + imzalama, market imzası korumalı `.apks` arşivi, SHA256 doğrulama, ABI/yoğunluk filtresi
- **Veri yedek/geri yükle:** root ile database/ayarlar/dosyalar, isteğe bağlı AES-256 şifreleme
- **APK düzenle:** manifest analizi, izinler, reklam/izleyici SDK tespiti, ikon çıkarma (ARSC), APKEditor, apktool (smali), uber-apk-signer
- **APK Kutusu:** yerel APK/APKS/ZIP/MP3 listesi, gerçek ikonlu bilgi paneli, toplu kurulum + ilerleme, GitHub sürüm kontrolü, çoklu cihaz
- **Recovery:** TWRP bul/indir/yaz (fastboot, dd, Heimdall, Odin tar), recovery yedeği
- **Bootloader:** kilit durumu (özel ROM tespiti), OEM izni, marka rehberi, fastboot kilidi açma
- **Bölümler:** partition yedek/geri yükleme (satır bazlı yüzde, boyut doğrulama; geri yüklemede boyut kontrolü, yazılı onay, SHA256)
- **Ekstra:** Terminal/Logcat (canlı akış), Dosya Gezgini, Root Araçları (Magisk/KernelSU/KernelSU Next/APatch sürüm geçmişi), Yedek Yönetimi, İşlem Geçmişi + geri alma, Hızlı Temizlik, DNS reklam engelleme, animasyon ölçekleri, gizli kodlar, ekran görüntüsü, scrcpy

## Gereksinimler
- Windows 10/11
- Android platform-tools (`adb`, `fastboot`) PATH'te
- Java 17 (APKEditor/apktool/uber-apk-signer için)

## Derleme
```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```
Çıktı: `GSMTunerGUI.exe` (Beklenen: `DERLEME HATASIZ`)

## Çalıştırma
```powershell
Start-Process .\GSMTunerGUI.exe
```

## Belgeler
- [DEV_NOTLARI.md](DEV_NOTLARI.md) - yeni PC'de geliştirmeye devam etme rehberi
- [AGENTS.md](AGENTS.md) - AI geliştiriciler için kurallar
- [DURUM.md](DURUM.md) - değişiklik günlüğü
- [GSM_TOOL_PLAN.md](GSM_TOOL_PLAN.md) - yol haritası
- [ODIN_PLAN.md](ODIN_PLAN.md) - Download modu entegrasyon planı
- [HEIMDALL_PLAN.md](HEIMDALL_PLAN.md) - Heimdall kurulum planı

## Açık kaynak araçlar
APKEditor (REAndroid), apktool (iBotPeaches), uber-apk-signer (patrickfav), Heimdall (Benjamin-Dobell), Zadig, scrcpy (Genymobile), SharpOdinClient (Alephgsm).

## Lisans
GSMTuner, **GNU GPL v3** (`GPL-3.0-only`) lisansı altındadır - bkz. [LICENSE](LICENSE).
Telif: Copyright (C) 2026 [skizilisik](https://github.com/skizilisik)
Üçüncü taraf araçların lisansları: [THIRD_PARTY.md](THIRD_PARTY.md).

GPL gereği: uygulama dağıtıldığında kaynak kodu da erişilebilir olmalıdır. Depo: https://github.com/skizilisik/gsmtuner
