# Download Modu (Odin) Entegrasyon Planı

Tarih: 11.12.2026 · Durum: araştırma tamam, entegrasyon bekliyor

## 1. Bulgular

- **SharpOdinClient** (Alephgsm, GPL-3.0, C#, .NET 4.5.1) hazır derlenmiş DLL olarak indirildi:
  `surum1-1\apks\sharpodin\SharpOdinClient.dll` (328 KB, Costura ile bağımlılıkları gömülü)
- USB iletişimi **COM portu** üzerinden (Samsung USB sürücüsü) - WinUSB değişimi GEREKMEZ.
- DLL bu makinede yüklendi ve çalıştı (cihaz yokken `FindDownloadModePort` boş port döndürdü).
- Public API (doğrulandı):
  - `FindDownloadModePort()` → `Task<ItypePort>`
  - `FindAndSetDownloadMode()` / `IsOdin()` → `Task<bool>`
  - `Read_Pit()` → `Task<ReadPitResult>`
  - `FlashSingleFile(FileFlash, List<TPIT_Entry>, EfsClear, BootUpdate, Debug)` → `Task<bool>`
  - `FlashFirmware(List<...>, List<...>, EfsClear, BootUpdate, Debug)` → `Task<bool>`
  - `PDAToNormal()` → `Task<bool>` (Download modundan çık, yeniden başlat)
  - Olaylar: `Log(string Text, MsgType Color)`, `ProgressChanged(string filename, long max, long value, long WritenSize)`

## 2. ÖNEMLİ: Lisans Kararı Gerekiyor

SharpOdinClient **GPL-3.0**. Onu GSMTuner exe'sine bağlarsak ve uygulamayı dağıtırsak, GPL koşulları GSMTuner'ın tamamına yayılır (yani GSMTuner'ın da GPL-3.0 açık kaynak olması gerekir).

Seçenekler:
- **A) GSMTuner'ı GPL-3.0 yap** (kaynağı yayınla) → entegrasyon serbest.
- **B) Ayrı bir GPL araç exe'si** olarak tut, GSMTuner'dan süreç başlatarak kullan (temiz ayrım).
- **C) Entegre etme**, yalnız belgeler ve harici araç olarak kalsın.

> Bu karar senin; hangisini istediğini söylemeden kodu bağlamıyorum.

## 3. Riskler

- Yanlış dosya/bölüm yazmak **cihazı tuğlaya çevirebilir**.
- Samsung Download modu + doğru USB sürücüsü gerekir.
- Gerçek cihaz olmadan test edilemez; önce PIT okuma gibi **salt-okuma** adımlar test edilmeli.
- Bu araç asla IMEI/EFS değiştirme için kullanılmaz (yasal sınır) - yalnız resmi firmware/recovery yazma.

## 4. Aşamalı Uygulama Planı (GPL kararı verildikten sonra)

**Aşama A - salt okuma (güvenli):**
- Yeni ekran: "Download Modu (Odin)"
- "Cihazı bul" → `FindDownloadModePort` / `FindAndSetDownloadMode`
- "PIT oku" → `Read_Pit` → bölüm tablosunu ListView'de göster (ad, boyut)
- Log olayını mevcut log paneline bağla
- Test: cihazı Download moduna al, PIT listesi gelmeli.

**Aşama B - tek dosya yazma (onaylı):**
- Tar/img seç → hedef bölüm (PIT'ten) → çoklu onay ("BRICK riski" yazılı onay)
- `FlashSingleFile` + `ProgressChanged` → yüzde çubuğu
- Bitince `PDAToNormal` sorulur
- Test: bilinen iyi bir recovery.tar ile.

**Aşama C - tam firmware:**
- tar.md5 seç → `FlashFirmware` → ilerleme + sonuç logu.

## 5. Diğer GitHub Araçları (listeye kayıtlı)

| Proje | Yıldız | Dil | Değerlendirme |
|---|---|---|---|
| bkerler/edl | 2.764 | Python | Qualcomm EDL yazma. EDL sürücüsü + cihaza özel firehose programmer dosyası gerekir - ağır entegrasyon. |
| shomykohai/penumbra | 553 | Rust | MediaTek flash. Rust yok; önceden derlenmiş binary gerekir. |
| qualcomm/qdl | 484 | C | EDL CLI. Derleme + sürücü gerekir. |
| PHATWalrus/universal-flasher | 87 | Python | Fastboot/MTK evrensel flash. Python var; sürücü gerekir. |
| mvt-project/mvt | 16.367 | Python | Adli inceleme (yedek analizi). Python var; bir yedek dosyasıyla sarılabilir. |
| xenon92/efs-backup, Android-partition-backup | - | Java/Shell | EFS/NV/GPT yedeği. Bizde zaten Bölümler ekranı var (daha kapsamlı). |
| Alephgsm/SharpOdinClient | 60 | C# | **En uygun**: aynı dil, hazır DLL, COM portu. |

## 6. Şimdiye Kadar Eklenen
- `SharpOdinClient.dll` indirildi (`apks\sharpodin\`)
- API'si çıkarıldı ve bu makinede çalıştığı doğrulandı
- Bölümler ekranına "Kritik seç" ön ayarı (EFS, persist, modem, boot, recovery, param, vbmeta, dtbo, keydata) eklendi
