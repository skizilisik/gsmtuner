# Heimdall (Odin'siz Download-mod yazma) - Kurulum Planı

Tarih: 10.12.2026 · Klasör: `surum1-1\apks\heimdall\`

## 1. Mevcut Durum
- **Heimdall Suite 1.4.0 (win32)** indirildi ve açıldı:
  - `Heimdall Suite\heimdall.exe`
  - `Heimdall Suite\heimdall-frontend.exe`
  - `Heimdall Suite\libusb-1.0.dll` (gerekli)
  - `Heimdall Suite\Drivers\zadig.exe` (sürücü bağlama aracı)
- Uygulama bu klasörü otomatik tanır → Recovery ekranında "Heimdall ile yükle" butonu görünür.
- Odin alternatifi hazır: `D:\S8\Odin3_v3.14.4\Odin3 v3.14.4.exe`

## 2. Neden Sürücü Gerekli?
Download modundaki Samsung cihaz, Windows'ta Samsung USB sürücüsüyle görünür.
Heimdall, USB cihazına erişmek için **libusb/WinUSB** sürücüsü ister.
Bu bağlama işlemi bir kez yapılır ve **geri alınabilir**.

## 3. Adımlar (Bir kez)

1. **Telefonu Download moduna al**
   - Uygulama → Recovery Yükle → **Download modu** butonu (veya Ses Aşağı + Bixby/Home + güç tuş kombinasyonu)
   - Ekranda "Downloading..." uyarısı görünmeli.

2. **Zadig'ı yönetici olarak çalıştır**
   - `D:\S8\EclipseROM\surum1-1\apks\heimdall\Heimdall Suite\Drivers\zadig.exe`

3. **Zadig ayarları**
   - Menü: `Options` → **List All Devices** işaretle.
   - Üstteki listede Download modundaki cihazı bul:
     - Genellikle `SAMSUNG Android Phone` / `Samsung USB Composite Device` / `Gadget Serial` benzeri.
   - **DİKKAT:** Telefon DIŞINDA bir cihaz seçme (klavye, fare, ses kartı gibi) - seçilen cihazın sürücüsü değişir!

4. **Sürücüyü değiştir**
   - Sağdaki yeşil ok kutusunda hedef sürücü olarak **WinUSB** seç.
   - **Replace Driver** (veya Install Driver) butonuna bas.
   - "The driver was installed successfully" görmelisin.

5. **Test (Download modundayken)**
   ```powershell
   & 'D:\S8\EclipseROM\surum1-1\apks\heimdall\Heimdall Suite\heimdall.exe' detect
   ```
   → `Device detected` yazmalı.
   Ek olarak PIT kontrolü:
   ```powershell
   & '...\heimdall.exe' print-pit
   ```

6. **Uygulamada kullanım**
   - Telefon Download modunda
   - Recovery Yükle → listeden uygun `.img` seç
   - **Heimdall ile yükle** → onay → `heimdall flash --RECOVERY <img>`

## 4. Riskler ve Geri Dönüş

| Risk | Önlem / Geri dönüş |
|---|---|
| Yanlış cihaza WinUSB bağlama (klavye/fare çalışmaz) | Aygıt Yöneticisi → cihaz → "Sürücüyü kaldır" → yeniden tak |
| Odin artık cihazı göremez | WinUSB sürücüsünü kaldır → Samsung USB sürücüsü geri gelir (Odin paketindeki sürücü veya Samsung USB Driver yeniden kurulur) |
| Heimdall 1.4.0 eski (2017) - yeni modellerde PIT/protokol hatası | Önce `print-pit` ile dene; hata verirse Odin kullan |
| Yanlış recovery yazma | Uygulama dosya adında kod adı kontrolü yapar; dd öncesi otomatik yedek alır |
| Yazma sonrası cihaz açılmazsa | Download moduna girip Odin ile stok firmware yükle |

## 5. Notlar
- Heimdall **yalnızca Download modu** içindir; normal sistemde çalışmaz.
- Windows'ta erişim reddedilirse (`libusb error`), heimdall'ı **yönetici olarak** çalıştır.
- Bu kurulum tamamen isteğe bağlıdır: Odin zaten kurulu ve çalışıyor. Heimdall'ı "gereksiz" bulursak `apks\heimdall` klasörünü silmek yeterli - uygulama butonu otomatik gizler.
