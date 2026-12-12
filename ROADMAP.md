# GSMTuner - Tam GSM Tool Yol Haritası

Tarih: 10.12.2026 · Sürüm: 1.1 (surum1-1)

## 1. Mevcut Durum (1.1)

| Alan | Var |
|---|---|
| Cihaz bilgisi | Model (fabrika), pazarlama adı, kod adı, Android, SDK, RAM, depolama, batarya, IP, çekirdek, güvenlik yaması, boot durumu |
| Paket yönetimi | 144 paket kataloğu, aç/kapat, kaldır, filtre/arama, etki analizi (risk seviyesi + etkilenecek servisler + geri alma) |
| APK yedekleme | Split → tek evrensel APK, imzalama, market imzası korumalı .apks arşivi, hash doğrulama |
| APK geri yükleme | Yedek listesi, APK + veri otomatik, ABI/yoğunluk filtresi, sürüm düşürme seçeneği |
| Veri yedeği | Root ile /data/data + user_de + harici veri (database/ayarlar/dosyalar), geri yükleme |
| APK düzenleme | Analiz (AXML manifest, izinler, reklam/izleyici tespiti), APKEditor, apktool (smali), uber-apk-signer |
| APK Kutusu | Yerel APK/APKS/ZIP/MP3 listesi, bilgi paneli, toplu kurulum, güncelleme kontrolü (telefon + GitHub) |
| Recovery | Yerel/resmi/GitHub TWRP bulma, model eşlemesi, indirme, fastboot/dd/Heimdall/Odin tar, recovery yedeği |
| Bootloader | Kilit durumu, OEM izni, markaya göre rehber, fastboot kilidi açma
| Ekstra | DNS reklam engelleme, komut paleti, açık/koyu tema, toast, profil şablonları |

Stabilite: 0 hata / 0 uyarı; süreç çıktısı deadlock riski, adb zaman aşımı ve global hata yakalama düzeltildi.

## 2. Kalan Stabilite İşleri (P0)

1. **adb çağrılarını asenkron yap** - uzun tarama/kurulum sırasında UI donması
2. **İlerleme göstergesi** - toplu kurulum/yedekleme
3. **DPI-aware manifest** - yüksek çözünürlükte net yazı
4. **Pencere durumu kalıcılığı** - boyut/konum/splitter
5. **Log'u dosyaya kaydet** - destek için
6. **Kod temizliği** - kalan küçük tekrarlar (`VeriYedekle` / `VeriDosyasiYedekle` tekrarı gibi)

## 3. GitHub Muadilleri (açık kaynak, öncelikli)

Gerçek GitHub aramasıyla doğrulanan yıldızlar:

| Proje | Yıldız | Dil | Ne yapar | Bizim için değeri |
|---|---|---|---|---|
| Genymobile/scrcpy | 157.032 | C | Telefon ekranını yansıt/yönet | "Ekran yansıt" modülü (scrcpy.exe varsa çalıştır) |
| barry-ran/QtScrcpy | 33.240 | C++ | scrcpy GUI | Ekran modülü tasarımı |
| 0x192/universal-android-debloater | 20.664 | Rust | ADB ile debloat GUI | Paket kataloğu + öneri seviyeleri + seçim dışa aktarma |
| Universal-Debloater-Alliance/UAD-ng | 10.671 | Rust | UAD devamı | Katalog genişletme, çok kullanıcı desteği |
| viarotel-org/escrcpy | 12.629 | JS | scrcpy GUI | UX örnekleri |
| SimonAKing/scrcpy-gui | 4.230 | TS | scrcpy GUI | Basit ekran kontrolü |
| vaibhavpandeyvpz/apkstudio | 4.772 | C++/Qt | APK reverse engineering IDE | APK düzenleme akışı (decompile → edit → build → sign) |
| REAndroid/APKEditor | 2.477 | Java | APK birleştirme/düzenleme | Zaten kullanıyoruz |

Bilinen diğer önemli projeler (yıldız doğrulanmadı, GitHub'da aktiftir):
- **MuntashirAkon/AppManager** - Android içinde izin/aktivite/servis/tracker yönetimi + APK analizi
- **RikkaApps/Shizuku** - root'suz yetkili API erişimi
- **Aefyr/SAI** - split APK kurucu
- **tiann/KernelSU**, **topjohnwu/Magisk**, **bmax121/APatch** - modül ekosistemi
- **bkerler/mtkclient** - MediaTek flash/unbrick; **bkerler/edl** - Qualcomm EDL flash
- **samloader** (çeşitli fork'lar) - Samsung firmware indirme (FUS protokolü)
- **iBotPeaches/Apktool**, **skylot/jadx**, **patrickfav/uber-apk-signer** - APK iş akışı
- **Benjamin-Dobell/Heimdall** - Odin'siz Download modu

## 4. Eksik Özellikler ve Öncelikler

### P0 - Çekirdek GSM tool (olmazsa olmaz)
1. **Bölüm yedeği/geri yükleme** (dd ile): boot, recovery, modem, efs, super, param - "GSM tool"un kalbi. Otomatik doğrulama (hash) ve yedek klasörü.
2. **EFS/IMEI yedeği** (yalnızca yedek/geri yükleme; IMEI değiştirme YOK)
3. **ADB terminali + Logcat görüntüleyici** (filtre, kaydet)
4. **Dosya yöneticisi** (telefon içinde gez, push/pull, sil, yeniden adlandır)
5. **Async adb + ilerleme** (stabilite)

### P1 - Güçlü fark yaratanlar
6. **Samsung firmware indirme** (model + CSC seç → samloader/FUS) ve içinden APK/partition çıkarma
7. **Ekran yansıtma** (scrcpy varsa) + **ekran görüntüsü/kaydı**
8. **Wi-Fi adb eşleştirme** (adb pair kodu girişi) - Android 11+
9. **Uygulama detay uzmanı** (izinler, aktiviteler, servisler, sağlayıcılar - App Manager tarzı)
10. **Gerçek uygulama ikonlarını çekme**
11. **Toplu yedekleme** (tüm kullanıcı uygulamaları APK+veri)
12. **Gizli kodlar menüsü** (*#0*#, *#1234#, *#*#4636#*#* vb.)

### P2 - Cila
13. Çoklu cihaz desteği (aynı anda birden fazla telefona işlem kuyruğu)
14. Yedeky şifreleme + zamanlanmış yedek
15. Çok dil (TR/EN)
16. Paket listesinde sıralama, tümünü seç, dışa aktar
17. Uygulama güncelleme kontrolü (kendi sürümümüz)

## 5. Önerilen Yol Haritası

| Sprint | İçerik | Süre (tahmini) |
|---|---|---|
| S1 - Stabilite | async adb, ilerleme, DPI manifest, pencere durumu, log dosyası | 1-2 gün |
| S2 - Çekirdek | ADB terminal, logcat, dosya yöneticisi, bölüm yedeği, EFS yedeği | 3-5 gün |
| S3 - Firmware | Samsung firmware indirme + APK çıkarma, gizli kodlar | 3-5 gün |
| S4 - Medya/Ekran | scrcpy entegrasyonu, ekran görüntüsü/kaydı | 1-2 gün |
| S5 - Uzman | uygulama detayı, ikonlar, toplu yedek, Wi-Fi pairing | 3-5 gün |
| S6 - Cila | çoklu cihaz, şifreleme, dil, otomatik güncelleme | 2-3 gün |

## 6. Sınırlar (yapılmayacaklar)

- Bootloader/kilit **bypass** veya exploit - yalnızca üreticinin resmi yolu
- IMEI değiştirme / "IMEI repair" - yasal değil, desteklenmez
- Ücretli uygulama özelliklerini/lisansı aşma
- Üçüncü taraf hesap/şifre ele geçirme

## 7. Not

Yedekler daima önce alınır; her cihaz işlemi onay ister (kullanıcı kuralı). Firmware/flash işlemleri "tuğla" riski taşır - ekranlarda uyarı ve geri dönüş yolu gösterilir.
