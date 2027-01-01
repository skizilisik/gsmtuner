# GSMTuner

Windows için modern Android/Samsung cihaz aracı (WinForms, C# 5, .NET Framework 4.x).

## İndirme
- **Son sürüm:** [GitHub Releases — GSMTuner v1.2](https://github.com/skizilisik/gsmtuner/releases/latest)
- `GSMTuner-v1.2.zip` dosyasını indirip çıkarın ve `GSMTunerGUI.exe` uygulamasını çalıştırın (Windows 10/11, .NET Framework 4.x).
- Uygulama, güncelleme kontrolünde GitHub Releases üzerinden yeni sürüm olup olmadığını denetler.

## Özellikler (1.2)
- **Cihaz yönetimi:** USB/Wi-Fi adb, canlılık kontrolü, fabrika modeli + pazarlama adı + kod adı + şarj yüzdesi
- **Paketler:** 144 paketlik katalog, aç/kapat, filtre, etki analizi (risk + etkilenecek servisler), profil kaydet/yükle, CSV dışa aktar
- **APK yedekle/geri yükle:** split APK birleştirme + imzalama, market imzası korumalı `.apks` arşivi, SHA256 doğrulama, ABI/yoğunluk filtresi
- **Veri yedek/geri yükle:** root ile database/ayarlar/dosyalar, isteğe bağlı AES-256 şifreleme
- **APK düzenle:** manifest analizi, izinler, reklam/izleyici SDK tespiti, ikon çıkarma (ARSC), APKEditor, apktool (smali), uber-apk-signer
- **APK Kutusu:** yerel APK/APKS/ZIP/MP3 listesi, gerçek ikonlu bilgi paneli, toplu kurulum + ilerleme, GitHub sürüm kontrolü, çoklu cihaz
- **Recovery:** TWRP bul/indir/yaz (fastboot, dd, Heimdall, Odin tar), recovery yedeği
- **ROM ADB No-Auth:** ROM zip'in içindeki `system/build.prop` dosyasına `ro.adb.secure=0`, `ro.debuggable=1`, `ro.force.debuggable=1` yazar; `scripts/build.prop` + `scripts/adb_patch.sh` ekler, `updater-script`'e 4 satırlık ADB bloğu koyar (bayt uzunluğu korunur), isteğe bağlı tuş kombinasyonu istemini kaldırır; orijinal zip'e dokunmadan `<ad>_ADB-noauth.zip` üretir (`.new.dat(.br)` çoklu parça, `system.img`/ext4 destekli; TWRP kurulumunda yetki istemeden ADB)
- **TWRP ADB yetkilendirme:** PC adb anahtarını trust etme, `ro.adb.secure=0` (system/vendor prop onarımı, yedekli), `adb_enabled=1`, yetkisiz cihaz teşhisi, `adb_fix.zip`
- **Wi-Fi ADB:** root'suz geliştirici seçenekleri / USB hata ayıklama açma, `USB -> Wi-Fi` (`adb tcpip 5555/8080` + bağlantı), Android 11+ kablosuz hata ayıklama eşleştirme/bağlantı, doğrulanmış durum kartı ve işlem öncesi yedekler
- **TWRP eklenti zip:** ROM'a dokunmadan PC'de tek başına kurulabilir eklenti zip'i (ör. varsayılan dil) üretme
- **Cihaz kimliği değiştirme (TWRP):** aile/model/varyant prop güncelleme, yedekli, geri okuma doğrulamalı ve geri yüklemeli
- **Bootloader:** kilit durumu (özel ROM tespiti), OEM izni, marka rehberi, fastboot kilidi açma
- **Bölümler:** partition yedek/geri yükleme (satır bazlı yüzde, boyut doğrulama; geri yüklemede boyut kontrolü, yazılı onay, SHA256)
- **Ekstra:** Terminal/Logcat (canlı akış), Dosya Gezgini, Root Araçları (Magisk/KernelSU/KernelSU Next/APatch sürüm geçmişi), Yedek Yönetimi, İşlem Geçmişi + geri alma, Hızlı Temizlik, DNS reklam engelleme, animasyon ölçekleri, gizli kodlar, ekran görüntüsü, scrcpy

## Gereksinimler
- Windows 10/11
- Android platform-tools (`adb`, `fastboot`) PATH'te
- Java 17 (APKEditor/apktool/uber-apk-signer için)

## Derleme
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Çıktı: `GSMTunerGUI.exe` (Beklenen: `DERLEME HATASIZ`)

## Çalıştırma
```powershell
Start-Process .\GSMTunerGUI.exe
```

## Belgeler
- [DEV_NOTES.md](DEV_NOTES.md) - yeni PC'de geliştirmeye devam etme rehberi
- [AGENTS.md](AGENTS.md) - AI geliştiriciler için kurallar
- [CHANGELOG.md](CHANGELOG.md) - değişiklik günlüğü
- [ROADMAP.md](ROADMAP.md) - yol haritası
- [ODIN_PLAN.md](ODIN_PLAN.md) - Download modu entegrasyon planı
- [HEIMDALL_PLAN.md](HEIMDALL_PLAN.md) - Heimdall kurulum planı

## Açık kaynak araçlar
APKEditor (REAndroid), apktool (iBotPeaches), uber-apk-signer (patrickfav), Heimdall (Benjamin-Dobell), Zadig, scrcpy (Genymobile), SharpOdinClient (Alephgsm).

## Lisans
GSMTuner, **GNU GPL v3** (`GPL-3.0-only`) lisansı altındadır - bkz. [LICENSE](LICENSE).
Telif: Copyright (C) 2026 [skizilisik](https://github.com/skizilisik)
Üçüncü taraf araçların lisansları: [THIRD_PARTY.md](THIRD_PARTY.md).

GPL gereği: uygulama dağıtıldığında kaynak kodu da erişilebilir olmalıdır. Depo: https://github.com/skizilisik/gsmtuner
