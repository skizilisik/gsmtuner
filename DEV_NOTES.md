# GSMTuner - Development Handoff Notes

Last update: 01.01.2027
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
  - **ÖNEMLİ (29.12.2026 bootloop):** Android 15 Samsung (R38MA0E7J1R) cihazda "Telefona Yaz" mevcut ağ bloğu şablonu kullanmadan minimal XML blokları yazdı; cihaz bootloop'a girdi. TWRP'de orijinal `WifiConfigStore.xml` geri yazılarak kurtarıldı (SHA-256 `65903E839C840072C14FDE8957C8D4634CD62E0D7B0E9A44EDE0643280B25669`); bozuk dosya `backup/wifi/R38MA0E7J1R_bootloop_20261229/bozuk_WifiConfigStore.xml` altında saklandı. Bu özellik güvenli hale getirilene/devre dışı bırakılana kadar gerçek cihazda kullanılmamalı.

## 8.3. Wi-Fi ADB ekranı (2027-01-01, build 77)

- Yeni ekran `wifiadb` ("Wi-Fi ADB"): `cs/WifiAdb.cs` (saf ayrıştırma/doğrulama motoru) + `cs/WifiAdbEkrani.cs` (`partial class MainForm`, arayüz + thread'li işlemler). `build.ps1`, `AnaEkran11.cs` (menü, `ekranlar["wifiadb"]`, başlık, `KurWifiAdbEkrani`, komut paleti `Ekran: Wi-Fi ADB`, log yüksekliği 112, `EkranSec`), `GSMTunerGui.cs` (`CihazSecildi` → `WifiAdbCihazDegisti`), `Dil.cs` (32 yeni TR→EN anahtarı) güncellendi.
- Root'suz yol: ADB shell `com.android.shell` UID'si `WRITE_SECURE_SETTINGS` izniyle `settings put global development_settings_enabled 1`, `adb_enabled 1`, `adb_wifi_enabled 1` yazabilir; her yazma sonrası `settings get` ile doğrulanır, başarısızsa telefonda `am start -a android.settings.APPLICATION_DEVELOPMENT_SETTINGS` (veya `com.android.settings/.SubSettings -e :settings:show_fragment com.android.settings.development.WirelessDebuggingFragment`) ile ilgili ekran açılır ve `dumpsys activity activities` içindeki `mResumedActivity`/`topResumedActivity` ile `com.android.settings` ön planda mı doğrulanır.
- USB→Wi-Fi (klasik): seçili cihaz USB olmalı; seçilen port (`5555`, `8080` veya özel 1024-65535, 5037 PC adb portu hariç) doğrulanır; IP `ip -f inet addr show wlan0` çıktısından alınır, `service.adb.tcp.port` eski değeri yedeklenir; `adb -s <seri> tcpip <port>` çıktısında `restarting in TCP mode port` aranır; 1.4 sn sonra `adb connect IP:port` + `adb devices` üzerinden `device` doğrulanır (3 deneme, `unauthorized` görülürse telefonda onay beklenir). 8080 bir proxy değil, `tcpip` için seçilebilen alternatif porttur; `adb forward` PC tarafında yönlendirmedir, root'suz telefonda adbd'yi Wi-Fi'ya açmaz.
- Android 11+ kablosuz hata ayıklama (TLS): mDNS `adb mdns services` çıktısından `_adb-tls-pairing._tcp` (eşleştirme) ve `_adb-tls-connect._tcp` (bağlantı; yoksa `_adb._tcp`) kayıtları çıkarılır, aynı IP tercih edilir. `adb pair IP:port <6 hane>` çıktısında `Successfully paired` doğrulanır; ardından bağlantı portu 4 denemeye kadar mDNS ile aranır, bulunamazsa kullanıcıya `Bağlantı` alanına elle girmesi söylenir. Doğrulama `adb devices` üzerinden `device` ile yapılır.
- Bağlantı kesme: seçili cihazın IP'sine ait Wi-Fi hedefleri (`adb devices` içindeki `IP:port` serileri) bulunur; onay sonrası `adb -s <hedef> usb` + `adb disconnect <hedef>`, ardından `adb devices` listesinde hedefin görünmemesi doğrulanır. Kablosuz hata ayıklama kapatma: `adb_wifi_enabled=0` doğrulanır (olmazsa TLS bağlantısı düştüyse `[TAMAM]`, aksi halde `[HATA]`).
- Güvenlik: cihaz ayarına dokunan/comut çalıştıran her işlem öncesi `MessageBox` onayı; her değişiklik öncesi `backup/wifiadb/<seri>_<zaman>.txt` dosyasına eski ayarlar yazılır (`WifiAdbYedekYaz`); loglar `[WIFIADB]` önekli, `[TAMAM]` yalnızca cihaz üzerinden doğrulama sonrası. İşlemler arka plan thread'inde çalışır, UI güncellemeleri `WifiAdbUi` ile UI thread'ine taşınır; işlem sırasında butonlar/cihaz seçici kilitlenir.
- `WifiAdb.cs` çevrimdışı test harness'ı (`Temp\opencode\wifiadb_test.cs`): port/hedef doğrulama, IP ayrıştırma, `adb devices` ayrıştırma, mDNS kayıtları/tercihli seçim, `tcpip`/`usb`/`pair`/`am start` çıktı doğrulama, `settings get` değerleri ve `echo @GSM_*` alan ayrıştırma — tümü geçti. Uygulama build 77 ile hatasız derlendi ve açılış testi geçti (`GSMTuner 1.1.77`). `adb mdns services` çıktısı satır yapısı korunarak (`WifiAdbKomutSatir`) ayrıştırılır; IP okuma dört komut varyantıyla yedeklidir (`ip -f inet addr show wlan0`, `ip addr show wlan0`, `ip -f inet addr show`, `ifconfig wlan0`).
- Gerçek cihaz testi kullanıcı onayıyla yapılmalı: root'suz R58M91HJDQX (Android 17, `adb_wifi_enabled=0`, `ro.adb.secure=0`) ve root'lu R58M86F2K9E (Android 16, `service.adb.tcp.port=5555`). Önce USB→Wi-Fi `tcpip 5555/8080`, sonra Android 11+ eşleştirme akışı denenmeli; `adb tcpip` sırasında USB transport kısa süre kaybolur, IP önceden alınır.

## 8.4. Modüller yedekleme + Dosya Gezgini düzeltmeleri (2027-01-02, build 80, v1.2.1)

- **Modüller - "PC'ye yedekle" çalışmıyordu** (boş klasör açılıyordu). Neden: `ModulYedekle` doğrudan `adb pull /data/adb/modules` yapıyordu; `adb pull` **shell** kullanıcısıyla çalışır, `/data/adb` root'a özeldir (`ls /data/adb/modules` → `Permission denied`), pull sessizce başarısız oluyordu ve kod sonucu kontrol etmeden "yedeklendi" diyordu.
  - Yeni akış (`ModulYedekleInternal`): 1) `su ls -d /data/adb/modules/*/` ile cihazdaki modül listesi; 2) `su -c 'cp -a /data/adb/modules /data/local/tmp/gsm_modul_yedek_<ts>/modules'` + `chmod -R 777`; 3) shell olarak `ls` ile kopyanın doğrulanması; 4) `adb pull` (600 sn); 5) PC tarafında doğrulama: her modül klasörü var mı + toplam dosya > 0; 6) cihazdan geçici kopyanın silinmesi (`ModulGeciciTemizle`); 7) `manifest.txt` yazımı. `[TAMAM]` yalnız 5. adım geçilirse; hata halinde explorer açılmıyor.
  - `ModulKurZip` (Modül ekle): kurulum öncesi `ekleme_oncesi` yedeği alınamazsa kurulum `[IPTAL]` ediliyor (kullanıcıya açıklayan mesaj + log).
  - Gerçek cihazda doğrulandı (R58M91HJDQX, KernelSU): rezygisk + tricky_store + zygisksu = 3 modül / 77 dosya / 7,8 MB çekildi, `module.prop` içerikleri sağlam, geçici kopya silindi. `adb pull` davranış notu: hedef klasör önceden oluşturulmuşsa `hedef\modules\...` yapısı çıkar; her iki durum da doğrulamada destekleniyor.
- **Dosya Gezgini - /sdcard ilk tıklamada boş görünüyordu.** Neden: Android 11+ `ls -la /sdcard` sembolik bağlantının **kendisini** döndürür (`lrw-r--r-- ... /sdcard -> /storage/self/primary`); eski kod bunu "klasör" sanıp `sdcard -> /storage/self/primary` adıyla listeye koyuyor, tıklayınca bozuk yol listeleniyordu.
  - Çözüm: `DosyaListeleTek` her zaman `ls -la "<yol>/"` yapar (sondaki eğik çizgi bağlantıyı hedefine takip ettirir; `/sdcard/` → 15 öğe doğru gelir), adlardan ` -> hedef` ayıklanır.
  - Hata çıktısı algılanınca (`No such file or directory`, `Not a directory`, `Permission denied`) mevcut liste **korunur** ve `-1` döner; `DosyaCiftTikla` başarısız gezinmede yolu geri alır ve uyarı gösterir. Boş sonuç gelirse 700 ms sonra bir kez daha denenir (FUSE ilk erişim). `secilen == null` iken `DosyaBaslat`/`DosyaListele` NRE riski kaldırıldı; aday yollara `/storage/self/primary` eklendi.
  - Doğrulandı (shell, su'suz): `ls -la /sdcard/` 15 öğe; dosyaya `/` ile erişim `Not a directory`; olmayan yol `No such file or directory` — üçü de algılanıyor.
- **Root'suz denetim (aynı sınıf hatalar için tarama):** `pm list packages` (436 paket), `pm path` + APK pull (57 MB), `dumpsys account` shell olarak sorunsuz; TWRP/root gerektiren tüm pull'lar ya /sdcard üzerinden kopyalıyor ya root kontrolüyle kilitli. Bölümler/Wi-Fi şifreleri/Modüller root'suz telefonda açıkça uyarıyor.
- Sürüm `1.2.1` (build 80); v1.2.1 GitHub release (exe + notlar) yayımlandı, `KendiniGuncelleKontrol` (Surum.Ana vs releases tag) `v1.2.1` ile eşleşir (`SurumKiyas` rakamları karşılaştırır, "v" öneki sorun değil). `SurumBilgisi.cs` düzeltildi: AssemblyVersion/FileVersion en fazla 4 sayısal parça alır (`1.2.1.0`, `1.2.1.80`); `ModulEkrani.cs`'te C# 5 kısıtı gereği `out hedef` anonim metoda yakalanamaz, yerel kopyayla çözüldü.

## 8.5. Modül ZIP yedekleme / geri yükleme (2027-01-02, build 81, v1.3)

- İstek: "telefondaki modülleri ZIP olarak al, farklı telefona aynı şekilde kurulsun". `cs/ModulEkrani.cs`'e "ZIP'e yedekle" ve "ZIP'ten geri yükle..." düğmeleri eklendi (başlık paneli 250→470 piksel).
- **Kısıt (tasarım gereği):** `/data/adb/modules/<id>` KURULMUŞ modül klasörüdür; orijinal kurulum ZIP'inin `META-INF/com/google/android/update-binary` kurucu scriptini içermez. Bu yüzden GSMTuner ZIP'i Magisk/KSU uygulamasından "Install from storage" ile KURULAMAZ; doğru yöntem klasörü `/data/adb/modules` altına geri kopyalayıp reboot etmek (KernelSU/Magisk yedekleme araçlarının yöntemi). GSMTuner "ZIP'ten geri yükle" bu akışı otomatik yapar; kullanıcıya neden Magisk uygulamasından kurulmadığı cevapta açıklanmalı.
- **ZIP yazma pahası (`ModulZipYaz`):** .NET Framework `ZipFile.CreateFromDirectory` girdileri TERS eğik çizgiyle yazar; Android toybox `unzip` bunları tek parça düz dosya adı olarak çıkarır (gerçek cihazda doğrulandı: `rezygisk\module.prop` gibi dosyalar oluştu, klasörler yok). Çözüm: `ZipArchive` ile girdiler elle `CreateEntry(ilgiliYol.Replace('\\','/'))` ile yazılır → cihazda klasör yapısı doğru oluşur (test edildi: `gsm_z2/rezygisk/...`, `tricky_store/zygisk/arm64-v8a.so` ✓). PC tarafında tüketilen `.apks` arşivleri (`GSMTunerGui.cs` 695/814) Windows'ta açılıp kapatıldığı için aynı düzeltmeyi gerektirmez.
- **ZIP'e yedekle:** `ModulYedekleInternal("zip")` (v1.2.1'deki su-kopya+pull+doğrulama akışı) → `manifest.txt` zip köküne kopyalanır → `ModulZipYaz` → ZIP doğrulama: zip içindeki `<id>/module.prop` sayısı = hazırlık klasöründe `module.prop` içeren klasör sayısı → staging klasörü silinir, yalnız ZIP kalır → explorer `/select` ile açılır.
- **ZIP'ten geri yükle:** ZIP doğrulama (ters eğik çizgi girdisi varsa açık red; `<id>/module.prop` yoksa "GSMTuner yedeği değil"), manifest `# cihaz:` satırından kaynak seri okunur → hedef cihaz farklıysa onay penceresinde UYARI → push → `su unzip -o /data/local/tmp/gsm_modul_geri_*.zip -d /data/adb/modules` (`which unzip` boşsa: PC'de `ExtractToDirectory` + `push` klasör + `su cp -a klasor/* /data/adb/modules/` yedeği) → `rm -f /data/adb/modules/manifest.txt` (zip manifest'i modules kökünü kirletmesin) → her id için `rm -f .../remove` (yedekteki silinme işareti modülü boot'ta sildirmesin), `chmod -R 755`, `restorecon -R 2>/dev/null` → doğrulama: `su ls -d /data/adb/modules/*/` listesinde her id var mı → `[TAMAM]` + reboot uyarısı + liste yenilenir. Tüm cihaz yazma adımları kullanıcı onayı sonrası çalışır.
- Cihaz testleri (R58M91HJDQX, KernelSU, Android 17): geri/ileri eğik çizgili zip davranışı, `unzip` varlığı (`/system/bin/unzip`), temp dizine unzip klasör yapısı ve temizlik doğrulandı. `/data/adb/modules`'a gerçek yazma testi kullanıcı onayıyla yapılacak.
- Sürüm `1.3` (build 81); v1.3 release (exe + CHANGELOG notları) yayımlandı.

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
