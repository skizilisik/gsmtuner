# GSMTuner - Development Handoff Notes

Last update: 29.12.2026
These notes contain everything needed to continue development on **another PC** (with OpenCode installed).

---

## 1. Overview

- **What:** Windows GUI tool for Samsung/Android phones (adb-based): package management, APK/data backup, APK editing, recovery/bootloader operations, partition backup, terminal, file manager, Download-mode (Odin) tools.
- **Stack:** C# 5 (WinForms), .NET Framework 4.x. Built with `csc.exe` (no Visual Studio required).
- **Main output:** `GSMTunerGUI.exe` (single file) plus the data/tool files next to it.
- **Platform:** Windows (PowerShell 5.1), Windows 10+ recommended.
- **License:** GPL-3.0 (see `LICENSE`).

## 2. Folder layout (surum1-1)

```
surum1-1\
  GSMTunerGUI.exe         <- compiled app (gitignored)
  build.ps1               <- portable build script (USE THIS)
  icon.ico                <- app icon (embedded into the exe)
  device_db.json          <- local device records (gitignored; example: device_db.example.json)
  CHANGELOG.md            <- chronological change log (older entries in Turkish)
  ROADMAP.md              <- remaining features / roadmap
  ODIN_PLAN.md            <- Download-mode integration plan
  HEIMDALL_PLAN.md        <- Heimdall driver plan
  DEV_NOTES.md            <- this file
  cs\
    GSMTunerGui.cs        <- CORE: adb, MainForm (partial), AppForm, HesapForm, GuiDb, GuiProgram
    AnaEkran11.cs         <- MainForm (partial): 1.1 UI, screens, all newer modules
    Tema.cs               <- theme colors, custom controls
    Etki.cs               <- package impact analysis
    ApkAnaliz.cs          <- APK analysis (AXML manifest, ARSC resolver, DEX scanning)
    Catalogs.cs           <- 144-package catalog
    Dil.cs                <- lightweight i18n layer (TR source -> EN dictionary)
    SurumBilgisi.cs       <- assembly metadata
    OdinEkrani.cs         <- Download mode (Odin) screen
    GSMTuner.cs           <- console version (not part of the GUI build)
  apks\
    APKEditor.jar  apktool.jar  uber-apk-signer.jar
    heimdall\  scrcpy\  sharpodin\SharpOdinClient.dll
  backup\  recovery\  cache\   <- generated at runtime (gitignored)
```

## 3. New PC setup

1. Windows 10/11 with PowerShell 5.1.
2. .NET Framework 4.x (built into Windows). `csc.exe`:
   `C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe`
3. **Android platform-tools** (`adb`, `fastboot`) in PATH.
4. **Java 17** (for APKEditor / apktool / uber-apk-signer).
5. **OpenCode** installed.
6. Copy the whole `surum1-1` folder (including `apks\`).
7. Build:
   ```powershell
   powershell -ExecutionPolicy Bypass -File .\build.ps1
   ```
   Expected: `DERLEME HATASIZ`
8. Run: `Start-Process .\GSMTunerGUI.exe`

## 4. Build details

`build.ps1` calls `csc.exe` with `/target:winexe /codepage:65001 /win32icon:icon.ico /win32manifest:cs\app.manifest` and compiles all `.cs` files in `cs\` that are listed in the script. **When you add a new .cs file, add it to `build.ps1`.**

Close the running app before building (file lock):
```powershell
Get-Process GSMTunerGUI -ErrorAction SilentlyContinue | Stop-Process -Force
```

## 5. Architecture notes

- `MainForm` is a **partial class** split across `GSMTunerGui.cs` (core) and `AnaEkran11.cs` (+ `OdinEkrani.cs`).
- `KOK` = the folder containing the exe. Data files (`device_db.json`, `icon.ico`, `apks\`, `backup\`) are read from there.
- `secilen` = the active `GuiCihaz`; every adb operation uses its `Serial`.
- Screens live in the `ekranlar` dictionary; `EkranSec("paketler")` toggles visibility. New screen keys: `twrpkimlik` (Cihaz Kimliği Değiştir) and its engine `cs/CihazKimlik.cs` (pure transform, unit-testable) + `cs/CihazKimlikEkrani.cs`. TWRP prop write policy: only `system`/`system_ext`/`system_dlkm` are writable; vendor/product/odm/vendor_dlkm/odm_dlkm are erofs read-only - skipped with `[ATLANDI]` and warned.
- Language: `Dil.Cevir("Türkçe metin")` returns the English translation when selected; `Dil.Yukle()` runs at startup (saved setting `dil=` in `gui_settings.txt`, otherwise the system language).

## 6. CRITICAL GOTCHAS

1. **C# 5 only** (old `csc.exe`): no string interpolation, `?.`, `nameof`, expression-bodied members, pattern matching, tuples, `out var`, local functions.
2. **Encoding:** all `.cs` files are UTF-8 without BOM. Never use PowerShell `Get-Content`/`Set-Content`; use `[IO.File]::ReadAllText($p, [Text.Encoding]::UTF8)` / `[IO.File]::WriteAllText($p, $t, (New-Object Text.UTF8Encoding($false)))`.
3. **Never translate logic values:** `"kaldirildi"`, `"açık"`, `"kapalı"`, `"device"`, `"recovery"`, `"offline"`, `"unauthorized"` are compared in code.
4. Prefer simple adb shell commands; complex quoting through `RunAdb` breaks easily.
5. When adding UI: add fields to the right partial file, screen to `ekranlar`, menu item via `MenuEkle()`, title in `EkranSec()`, and call the `Kur...` method from `KurArayuz11()`.
6. Delete the app process before rebuilding (file lock).

## 7. External tools

| Tool | Location | Purpose |
|---|---|---|
| adb / fastboot | PATH | All phone operations |
| java (17) | PATH | APK tools |
| APKEditor.jar | `apks\` | Split merge, decode/build |
| apktool.jar | `apks\` | Smali decode/build |
| uber-apk-signer.jar | `apks\` | Re-signing |
| SharpOdinClient.dll | `apks\sharpodin\` | Download-mode (Odin/LOKE) protocol |
| heimdall.exe | `apks\heimdall\Heimdall Suite\` | Download-mode flashing without Odin |
| scrcpy | `apks\scrcpy\` | Screen mirroring |

## 8. Test checklist

```powershell
# 1) Build
powershell -ExecutionPolicy Bypass -File .\build.ps1     # -> DERLEME HATASIZ

# 2) Startup (wait ~9 s - first launch is slow)
$p = Start-Process .\GSMTunerGUI.exe -PassThru; Start-Sleep 9; $p.Refresh()
$p.MainWindowTitle    # -> GSMTuner 1.1
Stop-Process -Id $p.Id -Force

# 3) adb
adb devices -l
```
With a real device: Devices > Refresh, select an app, APK backup, Recovery screen scan, Download mode (Odin) port + PIT read.

## 8.1. TWRP Addon Zip / TR locale (2026-12-28)

- Yeni ekran `twrpaddon`: PC'de flashlanabilir addon zip üretir (ROM repack yok, cihaza yazma yok).
- Preset: `tr-TR` varsayılan locale; build.prop yollarına `ro.product.locale` / `persist.sys.locale` (+ language/region) yazar, her dosyayı `*.gsmtuner.bak` yedekler.
- UN1CA (G973F) incelemesi: OXM CSC'de TUR var (`customer.xml` tr_TR), `convert_locale_data.json` TR içeriyor, çalışan sistemde `system_locales=tr-TR,en-GB` görüldü; ama SetupWizard TR göstermedi ve TR seçilince dil değişmedi. Kök neden: ROM'da TR çeviri kaynakları (values-tr) soyulmuş; build.prop varsayılanı bunu çözmez. Addon zip dil kaynakları eklemez, sadece varsayılan/temiz kurulum locale ayarı içindir.

## 8.2. Wi-Fi Şifreleri (2026-12-29, build 74)

- Yeni ekran `wifi` ("Wi-Fi Şifreleri"): `cs/WifiSifre.cs` motoru (parser + TXT/CSV/JSON + kopya metni) ve `cs/WifiSifreEkrani.cs` arayüzü.
- Kaynak yollar: `/data/misc/apexdata/com.android.wifi/WifiConfigStore.xml`, `/data/misc/wifi/WifiConfigStore.xml`, `/data/misc/wifi/wpa_supplicant.conf`. XML `WifiConfiguration` blokları (`SSID`, `PreSharedKey`, `KeyMgmt`, `WEPKeys`, `ConfigKey` yedek SSID) ve eski `network={}` blokları (`ssid`, `psk`, `key_mgmt`, `wep_key0`) ayrıştırılır; SSID'ye göre birleştirilir, açık/EAP ağlarda şifre boş ve not düşülür.
- Erişim: TWRP (`id -u`=0) veya normal boot'ta root (`id -u`=0 ya da `su -c 'id -u'`); yoksa `[HATA]`, TWRP'de `/data/media/0` boşsa şifre uyarısı. Dosya okuma `adb exec-out cat` + geçersizse `base64` yedeği.
- Özellikler: listeleme (SSID/Şifre/Güvenlik/Kaynak), SSID arama, tümünü/seçileni kopyala (tam, sadece şifre, sadece SSID), TXT/CSV/JSON dışa aktarma, PC yedeği (`backup/wifi/<seri>_<zaman>/` + `manifest.txt` + `wifi_list.*`), seçilen `manifest.txt` klasöründen onaylı geri yükleme (önce `pre_restore` otomatik yedek, `su -c` desteği, owner/mode/SELinux bağlamı koruma, bayt bayt geri okuma doğrulaması, normal boot'ta `svc wifi disable/enable`), Wi-Fi'yi yeniden başlatma, yedek klasörünü açma, komut paleti girişleri.
- Parser örnek XML/wpa_supplicant içeriğiyle test edildi (Türkçe SSID, XML entity, açık/WEP/WPA3/EAP, kaçışlı psk). Gerçek cihazda okuma/yazma testi kullanıcı onayıyla yapılmalı (bağlı R58M86F2K9E).
- **Telefona yazma / farklı telefon (build 69-71):** `WifiSifreEkrani.cs` içinde "Telefona Yaz..." düğmesi ve sağ tık menüsü ("Seçilenleri Telefona Yaz...", "Tümünü Telefona Yaz..."); hedef her zaman üstteki cihaz listesinde seçili cihazdır (`secilen`). Kaynak liste cihaz değişince artık temizlenmez; `wifiSeri` kaynak seriyi tutar, `WifiDurumYaz()` başlıkta "Kaynak: ... · Hedef: ... (FARKLI CİHAZ)" gösterir. `WifiCihazDegisti()` `CihazSecildi()` içinden çağrılır ve hedef root durumunu sıfırlar.
- `WifiSifre.cs`: `XmlAgYaz` / `WpaAgYaz` (ve `WifiYazmaSonuc`) mevcut yapılandırmayı koruyarak ağ ekler/günceller: XML'de aynı SSID bloğu (`<Network>` içindeki `<WifiConfiguration>`) yerinde güncellenir (ConfigKey/SSID/KeyMgmt/PreSharedKey, WEPKeys silinir; diğer alanlar korunur), yeni bloklar `</NetworkList>` öncesine eklenir; wpa_supplicant.conf'ta eşleşen `network={}` bloğu değiştirilir/yenisi eklenir. WPA/WPA2=`WPA_PSK`, WPA3=`SAE`, WPA2/WPA3=`WPA_PSK SAE` (eski conf'ta `WPA-PSK` + bilgi notu), açık=`NONE`; WEP/EAP/şifresiz ağlar `[ATLANDI]` notuyla atlanır. `XmlDeger` artık `\"` ve `\\` kaçışlarını çözer.
- Hedef okuma/yedek: `WifiDosyalariTopla(seri, logla)` global listeyi bozmadan okur; `WifiYedekYaz(seri, onEk, dosyalar, aglar, ...)` ile hedef önce `backup/wifi/<seri>_pre_write_<ts>/` (veya `pre_restore`) klasörüne yedeklenir. Hedef yapılandırma dosyası `WifiHedefYolSec` ile mevcut dosyalardan (apexdata > wifi XML > conf) yoksa SDK'ya göre seçilir. Yazma `WifiDosyaYazDogrula` ile yapılır: `adb push` geçici dosya + `cat > hedef`, owner/mode/SELinux koruma (`stat`, `ls -lZ`, `chown/chmod/chcon/restorecon`), bayt bayt geri okuma doğrulaması; ardından içerik yeniden ayrıştırılıp yazılan her SSID/şifre kontrol edilir. Normal boot'ta `svc wifi disable/enable` (hata olsa bile `finally`'de Wi-Fi geri açılır), TWRP'de sistem yeniden başlatma notu düşülür. Aynı cihaza yazıldıysa bellek/ liste taze yapılandırmayla yenilenir.
- Geri yükleme farklı cihazda: manifest'teki `# cihaz:` satırı kaynak cihazı gösterir; hedefte olmayan yollar aynı türdeki hedef yola eşlenir (XML→hedef XML, wpa→hedefte varsa wpa), hedefte kullanılmayan tür ve çakışan ikinci dosya `[ATLANDI]`; ön yedek artık `WifiVeriOku` yerine `WifiDosyalariTopla` kullanır (kaynak liste bozulmaz).
- Birleştirme testleri (`Temp\opencode\wifi_yaz_test.cs`) başarılı: XML well-formed, güncelleme/ekleme/sayılar/idempotentlik, `& < > " $` ve Türkçe karakterli SSID/şifre, açığa çevirme, WEPKeys temizliği, MacAddress/IpConfiguration/NetworkStatusList korunması, wpa_supplicant güncelleme/ekleme, bozuk XML hatası. Gerçek cihazda yazma testi kullanıcı onayıyla yapılmalı (TWRP'de yedek alıp denemek önerilir).
- **Kritik düzeltme (build 72-74): "telefona yazmadı" - WifiService dosyayı geri yazıyordu.** Kullanıcı logu: yazma sırasında geri okuma 13316 bayt / 28 ağ doğrulandı, ancak `svc wifi enable` sonrası ~30 sn içinde hedef cihaz (R38MA0E7J1R) tekrar 6333 bayt / 1 ağ gösterdi. Nedeni: Android 11+ `WifiService/WifiConfigStore` bellekteki eski ağ listesini `WifiConfigStore.xml` üzerine geri yazar; `svc wifi enable` bu geri yazmayı tetikler. Dosya diske doğru yazılmıştı, servis eziyordu.
  - Çözüm: yazma/geri yükleme sonrası **`svc wifi enable` çağrılmıyor**. Kullanıcıya ikinci bir onay penceresiyle "Yazma doğrulandıktan sonra cihaz otomatik yeniden başlatılsın mı?" soruluyor (Evet önerilir / Hayır: cihazı elle yeniden başlat, Wi-Fi kapalı bırakılır).
  - Otomatik reboot: `adb -s <hedef> reboot` → 3 sn bekle → `adb wait-for-device` (180 sn) → `getprop sys.boot_completed` = 1 olana kadar 150 sn bekle → `WifiRootBekle()` (15 x 1.5 sn, Magisk/KernelSU geç gelebilir) → dosya `WifiDosyalariTopla` ile geri okunur, yazılan her SSID/şifre yeniden doğrulanır; geri yüklemede her dosya yedek baytlarıyla karşılaştırılır. `[TAMAM]` ancak bu doğrulama geçince yazılır; aksi halde `[UYARI]`/`[HATA]` ve LOG'a ayrıntı. Yardımcılar: `WifiYenidenBaslatVeBekle`, `WifiRootBekle`, `WifiListeyiTazele`.
  - `finally`'de hata sonrası `svc wifi enable` artık yalnızca dosya hiç yazılmadıysa (`wifiBirak == false`) çalışır; dosya yazıldıktan sonra açmak değişikliği geri yazdıracağı için bilerek açılmaz.
  - Aynı düzeltme `WifiGeriYukleThread` için de uygulandı (ikinci onay sorusu + reboot sonrası bayt doğrulaması + aynı cihaz listesini tazeleme). `WifiListeyiTazele` ortak yardımcıya çekildi.
  - Not: TWRP modunda `WifiService` çalışmadığı için dosya kalıcıdır; otomatik reboot seçilirse TWRP'den sisteme `adb reboot` yapılır, seçilmezse kullanıcıya "sisteme yeniden başlatın" denir.
  - Gerçek cihazda doğrulama henüz yapılmadı; kullanıcı onayıyla R38MA0E7J1R hedefine yazıp otomatik reboot sonrası `[TAMAM]` satırı ve cihazda ağların görünmesi kontrol edilmeli.

## 9. Remaining work

1. Full English coverage of all UI strings (i18n infrastructure exists; only navigation/titles/tool cards are translated).
2. Firmware download (Samsung FUS) - blocked on some networks (HTTP 403).
3. Download-mode flashing on a real device (write path implemented but untested; the user must explicitly approve any write).
4. Scheduled backups.
5. App self-update check (needs a release server).

## 10. Git

This folder is a git repository (`main`, tag `v1.1`). Remote: https://github.com/skizilisik/gsmtuner
```powershell
git status
git add -A
git commit -m "short description"
git push
```
`.gitignore` excludes generated files (`backup\`, `recovery\`, `cache\`, `*.log`, exe, personal data files). The app auto-commits when it closes (`GitOtomatikKaydet`).
