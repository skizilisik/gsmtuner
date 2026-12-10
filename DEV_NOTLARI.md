# GSMTuner 1.1 - Geliştirme Devir Notları

Son güncelleme: 10.12.2026
Bu not, projeyi **başka bir PC'de** (OpenCode kurulu) sorunsuz devam ettirebilmen için gereken her şeyi içerir.

---

## 1. Genel Bakış

- **Ne:** Samsung/Android telefonlar için Windows GUI aracı (adb tabanlı): paket yönetimi, APK/veri yedekleme, APK düzenleme, recovery/bootloader işlemleri, bölüm yedekleme, terminal, dosya yöneticisi.
- **Dil/teknoloji:** C# 5 (WinForms), .NET Framework 4.x. `csc.exe` ile derlenir (Visual Studio GEREKMEZ).
- **Ana çıktı:** `GSMTunerGUI.exe` (tek dosya, ~440 KB) + yanındaki veri/araç dosyaları.
- **Platform:** Windows (PowerShell 5.1), en az Win10 önerilir (Segoe MDL2 ikonları, tar.exe).

## 2. Klasör Yapısı (surum1-1)

```
surum1-1\
  GSMTunerGUI.exe        <- derlenmiş uygulama
  derle.ps1              <- taşınabilir derleme betiği (BU dosyayı kullan)
  simge.ico              <- uygulama ikonu (exe'ye gömülür)
  cihaz_veritabani.json  <- yerel cihaz kayıtları (model -> kod adı, profiller)
  DURUM.md               <- kronolojik değişiklik günlüğü
  GSM_TOOL_PLAN.md       <- eksik özellikler / yol haritası
  HEIMDALL_PLAN.md       <- Odin'siz flash sürücü planı
  DEV_NOTLARI.md         <- bu dosya
  cs\
    GSMTunerGui.cs       <- ÇEKİRDEK: adb, MainForm(partial), AppForm, HesapForm, GuiDb, GuiProgram
    AnaEkran11.cs        <- MainForm(partial): 1.1 arayüzü, ekranlar, tüm yeni modüller
    Tema.cs              <- tema renkleri, özel kontroller (KartPanel, Rozet, Cip, PilKontrol...)
    Etki.cs              <- paket etki analizi (risk seviyesi, servisler, geri alma)
    ApkAnaliz.cs         <- APK analizi: AXML manifest okuyucu, izin/model, reklam SDK tespiti
    Catalogs.cs          <- 144 paketlik katalog (Samsung/Xiaomi/Huawei/Yeni)
  apks\
    APKEditor.jar       <- split APK birleştirme / decode-build
    apktool.jar         <- smali + kaynak açma/derleme
    uber-apk-signer.jar <- imzalama (v1/v2/v3)
    heimdall\           <- Heimdall Suite (Odin'siz Download-mod yazma) + zadig.exe
  yedek\                 <- (çalışınca oluşur) tüm yedekler
  recovery\              <- (çalışınca oluşur) indirilen recovery görselleri
  cache\                 <- (çalışınca oluşur) supported_devices.csv
  gui_ayarlar.txt        <- (çalışınca oluşur) tema + pencere konumu
  gsmtuner_log.txt       <- (çalışınca oluşur) log
```

> v1 (1.0) karşılaştırma kopyası: `D:\S8\EclipseROM\surum_1_yedek\` (ana kurulum `D:\S8\EclipseROM\` hâlâ v1'dir).

## 3. Yeni PC Kurulumu (adım adım)

1. **Windows 10/11** (PowerShell 5.1 hazır).
2. **.NET Framework 4.x** - Windows'ta hazır gelir. `csc.exe` yolu:
   `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
   (32-bit Windows'ta `Framework` klasörü.)
3. **Android platform-tools (adb/fastboot)** - PATH'te olmalı:
   - https://developer.android.com/tools/releases/platform-tools
   - Örn. `C:\platform-tools` ve ortam değişkenlerine eklenmiş.
4. **Java (JRE/JDK 17 önerilir)** - APKEditor, apktool ve uber-apk-signer için:
   - https://adoptium.net (Eclipse Temurin)
   - `java -version` çalışmalı.
5. **OpenCode** - proje klasörünü aç, `DEV_NOTLARI.md` + `DURUM.md`'yi okut, devam.
6. **Proje klasörünü kopyala** - bu `surum1-1` klasörünü olduğu gibi (apks\ dahil) yeni PC'ye taşı.
   - Araçlar yeniden inecekse: APKEditor (github.com/REAndroid/APKEditor), apktool (github.com/iBotPeaches/Apktool), uber-apk-signer (github.com/patrickfav/uber-apk-signer), Heimdall (bitbucket.org/benjamin_dobell/heimdall), Zadig (zadig.akeo.ie).
7. **Derle:**
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\derle.ps1
   ```
   Beklenen çıktı: `DERLEME HATASIZ`
8. **Çalıştır:**
   ```powershell
   Start-Process .\GSMTunerGUI.exe
   ```
   Telefon bağlıysa: Cihazlar > Yenile.

## 4. Derleme Detayı

`derle.ps1` şu komutu üretir:
```
csc.exe /nologo /target:winexe /codepage:65001 /win32icon:simge.ico /out:GSMTunerGUI.exe
  /r:System.Windows.Forms.dll /r:System.Drawing.dll /r:System.Web.Extensions.dll
  /r:System.IO.Compression.dll /r:System.IO.Compression.FileSystem.dll
  cs\GSMTunerGui.cs cs\Catalogs.cs cs\Tema.cs cs\AnaEkran11.cs cs\Etki.cs cs\ApkAnaliz.cs
```
- **Yeni .cs dosyası eklersen `derle.ps1`'e de ekle.**
- `GSMTuner.exe`, `GSMTuner_native.exe`, `GSMTuner.bat/ps1` konsol sürümüdür (farklı kök).
- Derlemeden önce çalışan `GSMTunerGUI.exe` olmalı, yoksa "dosya başka işlem tarafından kullanılıyor" hatası alırsın:
  ```powershell
  Get-Process GSMTunerGUI -ErrorAction SilentlyContinue | Stop-Process -Force
  ```

## 5. Kaynak Dosya Haritası

| Dosya | İçerik |
|---|---|
| `GSMTunerGui.cs` | `GuiDb` (cihaz DB okuma), `HesapForm`, `AppForm` (uygulamalar ekranı: APK/veri yedekleme, bölümler, detay), `MainForm` (partial - adb, cihaz tarama, paketler, bölüm/recovery/dosya/terminal yardımcıları), `GuiProgram.Main` |
| `AnaEkran11.cs` | `MainForm` (partial) - 1.1 arayüzü: kenar çubuğu, ekranlar (Paketler, Cihazlar, Araçlar, Ayarlar, Uygulamalar, APK Düzenle, APK Kutusu, Recovery, Bootloader, Bölümler, Terminal, Dosyalar), tema, toast, komut paleti, GitHub/TWRP/recovery/firmware yardımcıları |
| `Tema.cs` | `Tema` (renkler, ayarlar `gui_ayarlar.txt`), özel kontroller: `KartPanel`, `CihazKartPanel`, `PilKontrol`, `VurguButon`, `IkincilButon`, `MenuButon`, `Cip`, `Rozet`, `IpucuKutusu`, `BosDurum` |
| `Etki.cs` | `Etki.Analiz(GuiEnt)` - paket kapatılırsa risk seviyesi, etkilenecek servisler, geri alma komutu |
| `ApkAnaliz.cs` | `ApkAnaliz.Incele(yol)` - ZIP içeriği, AXML manifest (paket/sürüm/SDK/izin), DEX reklam/izleyici taraması, GitHub depo tespiti |
| `Catalogs.cs` | `Katalog.Liste()` - 144 paket (etiket, paket adı, açıklama, risk, grup) |

### Mimari Notlar
- `MainForm` **iki dosyaya bölünmüş partial class**: eski çekirdek `GSMTunerGui.cs` + yeni arayüz `AnaEkran11.cs`.
- `KOK` = exe'nin bulunduğu klasör. `cihaz_veritabani.json`, `simge.ico`, `apks\`, `yedek\` oradan okunur.
- `secilen` = aktif `GuiCihaz`; tüm işlemler onun `Serial`'i üzerinden adb ile yapılır.
- Ekranlar `ekranlar` sözlüğünde; `EkranSec("paketler")` görünürlüğü değiştirir.
- Yerel DB şeması: `{"cihazlar":[{id, ad, modeller[], cihazlar[], vendorlar[], kodlar[], fiziksel, profiller[], seriler[]}], "baglar":[{anahtar, cihazId}]}`.

## 6. KRİTİK TUZAKLAR (bunları atlarsan bozulur!)

1. **C# 5 sınırı:** Derleyici eski `csc.exe` (C# 5). KULLANMA: string interpolation `$"..."`, `?.`, `nameof`, expression-bodied üyeler, pattern matching, `out var`, tuples, local functions. Lambdalar, LINQ, `delegate {}`, `var`, generics serbesttir.
2. **Türkçe kodlama:** Tüm .cs dosyaları **UTF-8 (BOM'suz)**. PowerShell ile dosya okuma/yazma yaparken ASLA `Get-Content` / `Set-Content` (varsayılan ANSI) kullanma; şunu kullan:
   ```powershell
   $m = [IO.File]::ReadAllText($yol, [Text.Encoding]::UTF8)
   [IO.File]::WriteAllText($yol, $m, (New-Object Text.UTF8Encoding($false)))
   ```
   Bir kez bu hata yüzünden tüm Türkçe karakterler bozuldu (`açık` -> `aÃ§Ä±k`).
3. **Mantık değerlerini çevirme!** Kod içinde karşılaştırılan değerler: `"kaldirildi"`, `"açık"`, `"kapalı"`, `"device"`, `"recovery"`, `"offline"`, `"unauthorized"`. Bunlar ekranda gösterilse de değiştirilirse program bozulur.
4. **cmd/ps1 kullanmayın:** Komutları `RunAdb()` ile argüman dizisi olarak ver (her argüman tırnaklanır). PowerShell'den `adb shell 'uzun karmaşık komut'` çalıştırmak tırnak kaçışları yüzünden bozulabilir - uygulama içinde basit komutlar tercih edildi.
- **Buton/ekran eklerken:** yeni alanları ilgili partial dosyaya, ekranı `ekranlar` sözlüğüne, menüyü `MenuEkle()`'ye, başlığı `EkranSec()`'e ekle.
- **Tema:** yeni kontrollerde renkleri `Tema.*` üzerinden al; `Tag="alt"/"risk"/"uyari"/"yuzey"` etiketleri `Tema.Uygula()` tarafından yorumlanır.
- **Exe kilitli:** derlemeden önce çalışan örneği kapat.

## 7. Dış Bağımlılıklar / Araçlar

| Araç | Yer | Ne için |
|---|---|---|
| `adb` / `fastboot` | PATH (platform-tools) | Tüm telefon işlemleri |
| `java` (17) | PATH | APKEditor, apktool, uber-apk-signer |
| `APKEditor.jar` | `apks\` | Split birleştirme, APK decode/build |
| `apktool.jar` | `apks\` | Smali açma/derleme |
| `uber-apk-signer.jar` | `apks\` | Yeniden imzalama |
| `heimdall.exe` | `apks\heimdall\Heimdall Suite\` | Odin'siz Download-mod yazma |
| `zadig.exe` | `apks\heimdall\Heimdall Suite\Drivers\` | Heimdall için WinUSB sürücüsü |

## 8. Test Kontrol Listesi

```powershell
# 1) Derleme
powershell -ExecutionPolicy Bypass -File .\derle.ps1     # -> DERLEME HATASIZ

# 2) Açılış (9 sn bekle - pencere başlığı gecikebilir)
$p = Start-Process .\GSMTunerGUI.exe -PassThru; Start-Sleep 9; $p.Refresh()
$p.MainWindowTitle    # -> GSMTuner 1.1
Stop-Process -Id $p.Id -Force

# 3) adb
adb devices -l
```
Gerçek cihazda: Cihazlar > Yenile, bir uygulama seç, APK yedekle, Recovery Yükle > Tara (TWRP listesi), APK Kutusu > dosya seç.

## 9. Kalan İşler (yol haritası)

1. Async adb (arayüz donmasını bitirme) - en büyük teknik borç
2. Samsung firmware indirme (FUS/samloader) + APK çıkarma
3. Gerçek uygulama ikonları
4. Toplu yedekleme
5. Çoklu cihaz desteği
6. Yedek şifreleme / zamanlanmış yedek
7. Çok dil (TR/EN)
8. DPI-aware manifest (yüksek ölçekte layout riski nedeniyle ertelendi)

## 10. Dokümanlar

- `DURUM.md` - yapılanların kronolojik listesi
- `GSM_TOOL_PLAN.md` - kapsamlı yol haritası + GitHub muadilleri
- `HEIMDALL_PLAN.md` - Heimdall sürücü planı
- `ARASTIRMA_1.1.md` (üst klasörde / kopyası) - 1.1 arayüz araştırması

## 11. Git ile Taşıma

Bu klasör bir git deposudur (`main` dalı, `v1.1` etiketi).

Yeni PC'de:
```powershell
# 1) Klasörü kopyaladıysan (en kolay - apks araçları dahil):
git -C .\surum1-1 log --oneline --decorate

# 2) veya git sunucusu / USB üzerinden klonla:
git clone <depo-yolu> surum1-1

# Değişiklik yaptıktan sonra:
git status
git add -A
git commit -m "kisa aciklama"
```

Not: `.gitignore` sayesinde `yedek\, recovery\, cache\, *.log, exe` gibi üretilen dosyalar depoya girmez. `apks\` araçları (APKEditor, apktool, uber-apk-signer, Heimdall) depoya dahildir - yeni PC'de ek indirme gerekmez.

Ek: Uygulama kapanınca `GitOtomatikKaydet()` çalışır - klasör bir git deposuysa değişiklikler otomatik commit edilir (git PATH'te değilse sessizce atlanır).

