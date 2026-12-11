# GSMTuner - Durum Ã–zeti

Son gÃ¼ncelleme: 2026-12-06

## AmaÃ§
S8'i (ve baÄŸlÄ± diÄŸer telefonlarÄ±) ADB Ã¼zerinden hÄ±zlandÄ±rmak iÃ§in tek tÄ±kla
Ã§alÄ±ÅŸan Windows .bat araÃ§larÄ±. KullanÄ±cÄ±yla TÃ¼rkÃ§e iletiÅŸim.

## Dosyalar (D:\S8\EclipseROM\)
1. `S8_Hizlandirma.bat` - ilk basit sÃ¼rÃ¼m (Ã¶zellikleri korunuyor):
   18 paketi kapatÄ±r, 1080p + 420 dpi + yazÄ± 1.3 uygular, yeniden baÅŸlatma onayÄ±.
   Ã‡oklu cihazda `-s <seri>` ile tek cihaza kilitlenir; birden fazlaysa uyarÄ±p Ã§Ä±kar.
2. `GSMTuner.bat` - **ana araÃ§**: ok tuÅŸlu menÃ¼ (eski adÄ±: S8_Hizlandirma_Menu.bat).
3. `Dressroom_Ayar.bat` - Dressroom (tema servisi) aÃ§/kapat; cihaz seÃ§imi + onay.
4. `cihaz_veritabani.json` - modele gÃ¶re profil veritabanÄ± (ekran/dpi/yazÄ±/
   AOD/Dressroom). MenÃ¼deki "Cihaz profilleri" satÄ±rÄ±yla yÃ¶netilir.

## Teknik yapÄ±
- .bat dosyasÄ± = baÅŸlatÄ±cÄ±; en altÄ±nda `::PSCODE` iÅŸareti ve altÄ±nda saf
  PowerShell kodu durur.
- Ã‡alÄ±ÅŸÄ±rken kendi gÃ¶vdesinden PS bÃ¶lÃ¼mÃ¼nÃ¼ Ã§Ä±karÄ±r (UTF-8 okunur/yazÄ±lÄ±r,
  TÃ¼rkÃ§e karakterler korunur):
  `powershell -Command "$l = Get-Content -LiteralPath '%~f0' -Encoding UTF8; $i = [Array]::IndexOf($l,'::PSCODE'); ... | Set-Content -Encoding UTF8 '%TEMP%\s8menu.ps1'"`
  sonra `powershell -File "%TEMP%\s8menu.ps1" "%~dp0."` Ã§alÄ±ÅŸtÄ±rÄ±r (klasÃ¶r yolu
  veritabanÄ±nÄ± bulmasÄ± iÃ§in argÃ¼man olarak geÃ§irilir) ve siler.
- PowerShell tarafÄ± tÃ¼m iÅŸlemleri `adb -s <seri> shell ...` ile yapar.
- **Ã–NEMLÄ°:** Ã‡alÄ±ÅŸan .bat asla dÃ¼zenlenmemeli (cmd dosyayÄ± satÄ±r satÄ±r okur, bozulur).
- Yeniden inÅŸa: bat header'Ä±nÄ± yaz (`::PSCODE` satÄ±rÄ±na kadar), sonra
  `Get-Content s8menu2.ps1 | Add-Content -Path <bat> -Encoding UTF8`.
- Bat header'Ä± (echo baÅŸlÄ±klarÄ±) ASCII kalÄ±r - cmd, BOM'suz dosyayÄ± konsol
  kod sayfasÄ±yla okur, UTF-8 TÃ¼rkÃ§e karakterleri bozar. TÃ¼rkÃ§e metinler yalnÄ±zca
  PS bÃ¶lÃ¼mÃ¼ndedir (UTF-8 olarak Ã§Ä±karÄ±lÄ±p Ã§alÄ±ÅŸtÄ±rÄ±lÄ±r).

## GSMTuner.bat menÃ¼ yapÄ±sÄ±
- **Cihaz seÃ§imi:** birden fazla cihaz baÄŸlÄ±ysa zorunlu. Her satÄ±rda [Wi-Fi]/[USB]
  etiketi, seri/IP, "SN:", "O:" (orijinal model - veritabanÄ± + vendor
  fingerprint/baseband + fiziksel Ã§Ã¶zÃ¼nÃ¼rlÃ¼k; bilinmiyorsa "?" ve platform
  ipucu) ve "P:" (port/ROM'un bildirdiÄŸi model/device) gÃ¶rÃ¼nÃ¼r. SatÄ±rlar konsol
  geniÅŸliÄŸine sÄ±ÄŸar (uzun alanlar "..." ile kÄ±salÄ±r).
  Wi-Fi cihazlar IP'ye gÃ¶re kÃ¼Ã§Ã¼kten bÃ¼yÃ¼ÄŸe sÄ±ralanÄ±r, USB cihazlar sonra listelenir.
  Tek cihaz varsa atlanÄ±r.
- **Yeni cihaz baÄŸla:** listede son satÄ±r olarak durur. `adb mdns services` ile
  eÅŸleÅŸtirme portu otomatik bulunur (aynÄ± aÄŸda birden fazlaysa seÃ§tirilir),
  kullanÄ±cÄ±dan yalnÄ±zca telefondaki 6 haneli kod istenir (`adb pair`), sonra
  aynÄ± IP'nin baÄŸlantÄ± portu bulunup `adb connect` yapÄ±lÄ±r. EÅŸleÅŸtirme ekranÄ±
  kapalÄ±ysa mDNS baÄŸlantÄ± portlarÄ±yla doÄŸrudan `adb connect` denenir (daha Ã¶nce
  eÅŸleÅŸmiÅŸ cihaz kod sormadan baÄŸlanÄ±r; zaten baÄŸlÄ± IP'ler atlanÄ±r).
- **AÄŸ cihazlarÄ±nÄ± otomatik baÄŸla:** cihaz seÃ§imi aÃ§Ä±lmadan Ã¶nce mDNS'te
  duyurulan `_adb._tcp` servislerine (Ã¶r. tcpip modundaki Huawei) otomatik
  `adb connect` yapÄ±lÄ±r - telefon aÄŸa baÄŸlÄ±ysa listede kendiliÄŸinden Ã§Ä±kar.
  (Huawei Mate 20 lite'ta `adb tcpip 5555` bir kez yapÄ±ldÄ±; yeniden baÅŸlatma
  sonrasÄ± tekrar gerekir.)
- **Ana menÃ¼:** Gereksiz paketler (cihazdaki sayÄ±) [KAPALI/AÃ‡IK/KARMA], Ekran Ã§Ã¶zÃ¼nÃ¼rlÃ¼ÄŸÃ¼
  [uygulanan deÄŸer: 1080x2220 @ 420 gibi], YazÄ± tipi boyutu [0.85/1.0/1.15/1.3/1.4/1.5],
  AOD [AÃ‡IK/KAPALI/-], Dressroom [AÃ‡IK/KAPALI/-] (kapatÄ±rken tema/duvar kaÄŸÄ±dÄ±
  uyarÄ±sÄ± sorulur), Cihaz profilleri, Yeniden baÅŸlat.
- **Paket alt menÃ¼sÃ¼:** cihazda kurulu paketler (dostÃ§a adlarÄ±yla; cihazda
  olmayanlar gizlenir, adb'den okunur) konsol geniÅŸliÄŸine gÃ¶re Ã§ok sÃ¼tunlu
  dÃ¼zende gÃ¶sterilir (Ã¶nce 1. sÃ¼tun aÅŸaÄŸÄ±, sonra yan sÃ¼tunlar). Xiaomi/Huawei
  cihazlarda reklam/takip yazÄ±lÄ±mlarÄ± listenin baÅŸÄ±nda `(!)` ile iÅŸaretlenir.
  BoÅŸluk = AÃ‡IK/KAPALI deÄŸiÅŸtir (Ã¶nizleme: `-> KAPALI`, sarÄ±), Sol/SaÄŸ = sÃ¼tunlar
  arasÄ± geÃ§iÅŸ, YukarÄ±/AÅŸaÄŸÄ± = satÄ±r, A = tÃ¼m reklam/takip paketlerini kapatmayÄ±
  iÅŸaretle, / = arama (filtre; kÃ¼ltÃ¼rden baÄŸÄ±msÄ±z), S = seÃ§imi kaydet
  (`secimler\*.json`), L = seÃ§im yÃ¼kle; Enter = uygula (Ã¶nce deÄŸiÅŸiklik Ã¶zetiyle
  Evet/HayÄ±r onayÄ± sorulur), Esc = geri (iÅŸaretlemeler hafÄ±zada kalÄ±r), Q = tamamen Ã§Ä±k.
  KullanÄ±cÄ± iÃ§in kaldÄ±rÄ±lmÄ±ÅŸ paketler `KALDIRILDI` (mor) olarak gÃ¶rÃ¼nÃ¼r - AÃ‡IK'a
  Ã§evirip uygulayÄ±nca `install-existing` ile geri yÃ¼klenir.
  Listenin altÄ±nda seÃ§ili paketin notu gÃ¶rÃ¼nÃ¼r (kapalÄ±yken ne Ã§alÄ±ÅŸmaz).
- **Ã‡Ã¶zÃ¼nÃ¼rlÃ¼k modlarÄ±:** cihazÄ±n fiziksel Ã§Ã¶zÃ¼nÃ¼rlÃ¼ÄŸÃ¼nden Ã¼retilir - native,
  %75 ve %50 Ã¶lÃ§ek (dpi orantÄ±lÄ±). S8'de sonuÃ§ eski deÄŸerlerle aynÄ±:
  1440x2960 (560 dpi) / 1080x2220 (420 dpi) / 720x1480 (280 dpi).
  Ana menÃ¼de etiket yerine uygulanan deÄŸer gÃ¶sterilir (Ã¶r. "1080x2340 @ 440").
- Onaylar (AOD/Dressroom/reboot) Evet/HayÄ±r ok tuÅŸlu menÃ¼yle yapÄ±lÄ±r.
- Renkler: yeÅŸil = AÃ‡IK, kÄ±rmÄ±zÄ± = KAPALI, sarÄ± = KARMA / deÄŸiÅŸecek.
- TÃ¼m menÃ¼lerde YukarÄ±/AÅŸaÄŸÄ±/Sol/SaÄŸ gezinir; Esc 1 seviye geri; Q tam Ã§Ä±kÄ±ÅŸ.
  Ana menÃ¼de Esc cihaz seÃ§im ekranÄ±na dÃ¶ner; cihaz seÃ§iminde Esc programdan Ã§Ä±kar.

## Paket listeleri - dostÃ§a adlarÄ±yla
Samsung (34): Bixby UyandÄ±rma, Bixby AsistanÄ±, Google Uyg./Asistan, Routines,
Oyun Optimizasyonu (GOS), AkÄ±llÄ± Ã–neriler, Samsung DQAgent, Samsung SCPM,
Rubin/Customization, AÄŸ TeÅŸhis, Google ConfigUpdater, Google AdServices,
Mainline AdServices, Adaptive Pil (Turbo), Medya Arama, Samsung eSIM,
Google eSIM, Galaxy Watch, Link to Windows, Android Auto, Duo/Meet,
ARCore, Edge gÃ¶rev paneli, Pano kenarÄ±, Samsung Cloud, Smart Switch, Facebook,
Messenger, Google TV/Filmler, YazÄ±cÄ± Ã¶nerisi, Galaxy Themes, Tema merkezi,
Samsung Members, Chrome ayarlarÄ±.

Xiaomi/MIUI (35): Xiaomi sistem reklamlarÄ±, Reklam Ã§Ã¶zÃ¼mÃ¼, Xiaomi analitik,
Spock, MiSight telemetri, MIUI daemon, Duvar kaÄŸÄ±dÄ± karuselÄ±, AÄŸ konum saÄŸlayÄ±cÄ±,
Quick Apps (+eklentisi), GetApps, Mi TarayÄ±cÄ±, Mi Video, Mi MÃ¼zik, Mi Temizleyici,
Mi Bulut (+yedek), Antispam, Mi Geri Bildirim, Servisler & geri bildirim,
Mi Oyun Merkezi/OyunlarÄ±/Oyun servisi, Mi MaÄŸaza, Mi Topluluk, Mi Home, App Vault
yan panel, Mi Notlar, Mi Hava Durumu, Mi Hesap Makinesi, FM Radyo, Ekran kaydÄ±,
Share Me, Mi QR TarayÄ±cÄ±, Mi Takvim.

Huawei/EMUI (42): Dergi kilit ekranÄ±, Huawei AsistanÄ±/TarayÄ±cÄ±/Video/SaÄŸlÄ±k,
HiVoice, Ãœye Merkezi, HiCare, ipuÃ§larÄ±, hava durumu, pusula, video dÃ¼zenleyici,
AI Lens, HiSuite, kartvizit tarayÄ±cÄ±, kiÅŸi eÅŸitleme, bulut, teÅŸhis, mÃ¼hendislik
menÃ¼sÃ¼, gÃ¼ncelleme rehberi, Huawei Share, ses/yazÄ±lÄ±m servisleri, akÄ±llÄ± kilit,
gÃ¼ven Ã§emberi, oyun asistanÄ±, MeeTime, Optimizer (riskli) vb.

Yeni (30, UAD taramasÄ± - cihazlarda kurulu, gÃ¼venli, katalogda yok): Facebook
servisleri/yÃ¼kleyici, Google Asistan Go, Sesli eriÅŸim, Haritalar, Gmail, YouTube,
Google geri yÃ¼kleme, Cihaz kiÅŸiselleÅŸtirme, Ã–zel hesaplama, Federated Compute,
konum geÃ§miÅŸi, aile denetimi, ilk kurulum, Samsung Ã¶nerileri, gÃ¼ncelleme merkezi,
Ã¶nerilen uygulamalar, kolay kurulum, oyun merkezi/araÃ§larÄ±, Bixby Vision, AllShare,
sesli giriÅŸ, yÃ¼z servisi, akÄ±llÄ± arama, Samsung Push, tek elle kullanÄ±m,
SoundAlive, otomatik Ã§izim, Smart Switch (eski).
- Toplam katalog: 144 tanÄ±m. Cihazda kurulu olmayan paketler menÃ¼de gizlenir;
  ana menÃ¼deki sayÄ± cihazdaki paket sayÄ±sÄ±nÄ± gÃ¶sterir (adb'den okunur).
- Riskli grup (Knox Ã§ekirdeÄŸi, klavye, launcher, eriÅŸilebilirlik) bilinÃ§li olarak
  listeye alÄ±nmadÄ±.
(Not: AOD ve Dressroom ayrÄ± anahtar olarak menÃ¼de; paket grubunun iÃ§inde deÄŸil.)

## Cihaz profilleri (cihaz_veritabani.json)
- MenÃ¼ baÅŸlÄ±ÄŸÄ±nda: kimlik (device/model), orjinal (fiziksel) Ã§Ã¶zÃ¼nÃ¼rlÃ¼k + dpi,
  mevcut deÄŸerler (Ã§Ã¶zÃ¼nÃ¼rlÃ¼k, dpi, yazÄ±, AOD, Dressroom) ve eÅŸleÅŸen model.
- Profil listesinde her profilin deÄŸerleri gÃ¶sterilir; gÃ¼ncel deÄŸerlerle birebir
  aynÄ± olan profil "<= mevcut" ile iÅŸaretlenir.
- MenÃ¼ seÃ§enekleri: profil uygula | "Yedek al" (otomatik ad: Yedek yyyy-MM-dd HH-mm) |
  "Yeni profil kaydet" (isim sorar) | eÅŸleÅŸme yoksa "modelle eÅŸleÅŸtir".
- EÅŸleÅŸtirme sÄ±rasÄ±: `baglar` anahtarÄ± (device|model|fiziksel) â†’ `vendorlar`
  (ro.vendor.build.fingerprint - donanÄ±mÄ±n gerÃ§ek kimliÄŸi, port ROM'da da korunur)
  â†’ `ro.product.device` â†’ `ro.product.model` â†’ `kodlar` (baseband/bootloader, Ã¶r.
  G950/N970) â†’ fiziksel Ã§Ã¶zÃ¼nÃ¼rlÃ¼k. Belirsizse kullanÄ±cÄ± model seÃ§er ve eÅŸleÅŸme
  `baglar`a yazÄ±lÄ±r (bir daha sorulmaz).
- Profil alanlarÄ±: size, dpi, font, aod, dressroom (null = o ayara dokunma).
- Ã–NEMLÄ°: BaÄŸlÄ± cihazlarÄ±n hepsinde port ROM var; kimlik props'larÄ± yalan sÃ¶yler.
  Vendor fingerprint donanÄ±mÄ± korur: .7 dreamlte (S8), .9 Xiaomi/tucana
  (Mi Note 10 - Samsung deÄŸil, One UI 8 portu), .20 d1 (Note 10), .22 beyond1 (S10).
- Samsung dÄ±ÅŸÄ± cihazlarda AOD/Dressroom paketi yoktur: menÃ¼de "-" gÃ¶rÃ¼nÃ¼r, profil
  kaydederken bu alanlar null (dokunma) yazÄ±lÄ±r, uygulanÄ±rken atlanÄ±r.

- **Uygulamalar (APK) ekranÄ± (GUI):** ayrÄ± pencerede kullanÄ±cÄ± uygulamalarÄ± (`pm list packages -3`) listelenir; seÃ§ili uygulamanÄ±n **ne iÅŸe yaradÄ±ÄŸÄ±** (tanÄ±ma sÃ¶zlÃ¼ÄŸÃ¼ + akÄ±llÄ± tahmin), sÃ¼rÃ¼mÃ¼, yÃ¼kleyeni, kurulum tarihi ve APK parÃ§a sayÄ±sÄ± gÃ¶sterilir. "APK yedekle" split parÃ§alarÄ± `apks\APKEditor.jar` (Java 17) ile **tek evrensel `_evrensel.apk`'ya birleÅŸtirir** - jar yoksa `.apks` yedeÄŸi alÄ±nÄ±r. Tek parÃ§aysa doÄŸrudan `.apk` kopyalanÄ±r. "KaldÄ±r" `pm uninstall --user 0` (onaylÄ±), "APK yÃ¼kle" `.apk` veya `.apks` seÃ§er; APKS `adb install-multiple` ile kurulur. Log + uyarÄ± satÄ±rÄ± vardÄ±r.
- **APKS sÄ±nÄ±rÄ±:** split seti yalnÄ±zca aynÄ± cihaz/ABI/Android sÃ¼rÃ¼mÃ¼nde gÃ¼venilirdir; cihazlar arasÄ± taÅŸÄ±mada APKEditor birleÅŸtirme (evrensel APK) tercih edilir. Yine de Android sÃ¼rÃ¼mÃ¼/imza uyumsuzluÄŸu olabilir.

- **Simge:** `simge.jpg` (1024x1024) 6 boyutlu `simge.ico`'ya Ã§evrildi; GUI ve
  konsol EXE'leri `/win32icon` ile derlenir, pencereler Ã§alÄ±ÅŸma anÄ±nda ikonu
  `simge.ico`'dan (yoksa JPG'den) yÃ¼kler.
- EtkileÅŸimsiz test:
  `cmd /c "echo 3| D:\S8\EclipseROM\GSMTuner.bat"`
  ("3" = listedeki S8) â†’ sadece durumlarÄ± gÃ¶sterir, deÄŸiÅŸiklik yapmaz.
- Ok tuÅŸlu etkileÅŸim gerÃ§ek konsolda Ã§alÄ±ÅŸÄ±r ([Console]::ReadKey).

- **Hesaplar ekranÄ± (GUI):** `dumpsys account` ile hesap adÄ±/tÃ¼rÃ¼ okunur (Google,
  Samsung, Meet, Telegram vb.); her hesabÄ±n ne iÅŸe yaradÄ±ÄŸÄ± saÄŸ panelde yazÄ±lÄ±r.
  "Listeyi yedekle" hesaplarÄ± `yedek\<Marka>\<SN>_<Model>\hesaplar\*.json`
  altÄ±na kaydeder. "Hesap ekle ekranÄ±" Android'in `ADD_ACCOUNT_SETTINGS`
  ekranÄ±nÄ± aÃ§ar; "Ayarlara git" genel ayarlarÄ± aÃ§ar.
  **KURAL/SINIR:** ÅŸifre, token ve oturum anahtarlarÄ± adb ile okunamaz (root
  gerekir); otomatik giriÅŸ/geri yÃ¼kleme yapÄ±lamaz. Geri yÃ¼kleme elle giriÅŸle
  yapÄ±lÄ±r. Google/Samsung kendi cloud yedekleri kullanÄ±lmalÄ±dÄ±r.
- **ROOT desteÄŸi:** `su -c 'id -u'` ile root algÄ±lanÄ±r; cihaz listesinde,
  Hesaplar ve Uygulamalar ekranlarÄ±nda `ROOT: VAR/YOK` gÃ¶sterilir. Root varsa
  Hesaplar ekranÄ±nda **"Root DB yedekle"** aktif olur ve
  `/data/system_ce/0/accounts_ce.db` + `/data/system_de/0/accounts_de.db`
  dosyalarÄ±nÄ± `yedek\<Marka>\<SN>_<Model>\hesaplar\root_<zaman>\` altÄ±na alÄ±r.
  Yine de token'lar kilit ekranÄ± anahtarÄ±yla ÅŸifrelidir; cihazlar arasÄ± geri
  yÃ¼kleme garanti edilmez (root + aynÄ± Android + aynÄ± kullanÄ±cÄ± gerekir).

## Son durum / notlar
- Son doÄŸrulanan S8 durumu: paketler KARMA (16/17 - Bixby UyandÄ±rma aÃ§Ä±k),
  Ã§Ã¶zÃ¼nÃ¼rlÃ¼k FHD+, yazÄ± 1.3, AOD AÃ‡IK, Dressroom KAPALI.
- KullanÄ±cÄ± istekleri tamamlandÄ±: sol/saÄŸ ok seÃ§imi, Esc ile 1 seviye geri,
  alt menÃ¼ iÅŸaretlemelerinin hafÄ±zada tutulmasÄ±, yazÄ± Ã¶lÃ§ekleri 1.4/1.5.
- 2026-12-06 kod inceleme dÃ¼zeltmeleri:
  - MenÃ¼ aracÄ±: adb komut sonucu kontrolÃ¼ (baÅŸarÄ±sÄ±z paket/ayar kÄ±rmÄ±zÄ± uyarÄ±),
    cihaz kopunca uyarÄ± + bekleme, sayÄ± giriÅŸinde TryParse, cihaz yokken adb
    Ã§Ä±ktÄ±sÄ± ve "unauthorized" ipucu, deÄŸiÅŸmeyen pakete gereksiz komut gitmiyor.
  - Basit sÃ¼rÃ¼m: Ã§oklu cihazda seri tespiti ve `-s` ile tÃ¼m komutlar; birden
    fazla cihazda uyarÄ±p Ã§Ä±kÄ±yor.
  - Dressroom: `findstr` artÄ±k `package:` Ã¶nekini arÄ±yor (yanlÄ±ÅŸ eÅŸleÅŸme yok),
    cihaz seÃ§imi iptal edilince hata kodu 1 dÃ¶nÃ¼yor.
- Dressroom'daki gÃ¶mÃ¼lÃ¼ base64 cihaz seÃ§ici bilinÃ§li olarak korundu (Ã§alÄ±ÅŸÄ±yor;
  `::PSCODE` yÃ¶ntemine Ã§evirmek isteÄŸe baÄŸlÄ± bir iyileÅŸtirme olarak duruyor).
- 2026-12-06: Cihaz profilleri Ã¶zelliÄŸi eklendi (JSON veritabanÄ± + ana menÃ¼
  satÄ±rÄ± + cihazdan kaydetme + yedekleme + orjinal/mevcut deÄŸer karÅŸÄ±laÅŸtÄ±rmasÄ±).
  Telefonlarda HENÃœZ test edilmedi; son test kullanÄ±cÄ±yla birlikte yapÄ±lacak.
- 2026-12-06: GerÃ§ek Xiaomi (Redmi Note 13 Pro, garnet) kablosuz eÅŸleÅŸtirmeyle baÄŸlandÄ±;
  salt okuma testi geÃ§ti (34 MIUI paketi, AOD/Dressroom "-"). Redmi'de root yok.
  KURAL: cihazlarda deÄŸiÅŸiklik yapmadan Ã¶nce her zaman kullanÄ±cÄ±ya sorulur.
  Paket uygulamasÄ±nda deÄŸiÅŸiklik Ã¶zeti + Evet/HayÄ±r onayÄ± vardÄ±r; kapatÄ±lamayan
  paketler kÄ±rmÄ±zÄ± raporlanÄ±r (root gerekebilir).
- 2026-12-06: Hashtable anahtar hatasÄ± dÃ¼zeltildi: satÄ±r indeksi ondalÄ±k (0.0)
  hesaplanÄ±yordu, hedefler tam sayÄ± (0) anahtarÄ±yla saklanÄ±yordu - ilk satÄ±rda
  boÅŸluk deÄŸiÅŸikliÄŸi kaydedilip gÃ¶rÃ¼ntÃ¼lenemiyordu. $rows artÄ±k int.
- 2026-12-06: KURAL - her iÅŸlemden Ã¶nce yedek. Program, her deÄŸiÅŸiklik Ã¶ncesi
  `yedek\durum_<etiket>_<zaman>.txt` yazar (cihaz kimliÄŸi, wm size/density,
  font_scale, pm list -e/-d/-u). VeritabanÄ± her yazÄ±mda Ã¶nceki hÃ¢lini
  `yedek\cihaz_veritabani_onceki.json`a kopyalar. Dosya dÃ¼zenlemelerinden Ã¶nce
  `.bat`/`.json` kopyalarÄ± da `yedek\` altÄ±nda tutulur.
- 2026-12-06: HyperOS korumalÄ± sistem paketleri `disable-user` ile kapatÄ±lamÄ±yor
  ("Cannot disable system packages"). Eklenen Ã§Ã¶zÃ¼m: baÅŸarÄ±sÄ±z kapatmalar iÃ§in
  kullanÄ±cÄ±ya sorularak `pm uninstall --user 0` denenir; geri yÃ¼kleme menÃ¼den
  AÃ‡IK yapÄ±larak `cmd package install-existing` ile olur (durum: "kaldirildi").
- Bu dosya yalnÄ±zca .bat araÃ§larÄ±yla ilgilidir; ROM/telefon ayarlarÄ±nÄ±n
  ayrÄ±ntÄ±larÄ± bilinÃ§li olarak Ã§Ä±karÄ±lmÄ±ÅŸtÄ±r.

- 2026-12-07: GUI paket listesi sorunlarÄ± giderildi:
  - ListView (MultiColumn yok) + Scrollable=true ile paket listesinin saÄŸ kenarÄ±na otomatik dikey kaydÄ±rma Ã§ubuÄŸu geldi; taÅŸan paketler artÄ±k gÃ¶rÃ¼nÃ¼yor.
  - Fare tekerleÄŸi ListView Ã¼stÃ¼nde Kaydirim() ile listeyi yukarÄ±/aÅŸaÄŸÄ± kaydÄ±rÄ±yor (artÄ±k tekerleÄŸe Ã¶zel kod gerekli yok).
  - Butonlar yeniden boyutlandÄ±rÄ±ldÄ± (GeniÅŸlik 150, AutoSize=true) - uzun metinler kÄ±smaz; uyari/detay metinleri 200 karakterle kÄ±salÄ±r.
  - GSMTunerGUI.exe yeniden derlendi ve test edildi (pencere aÃ§Ä±lÄ±yor, kapanÄ±yor, derleme hatasÄ±z).
- 2026-12-07: GUI paket listesi kaydÄ±rma sorunu - SON Ã‡Ã–ZÃœM (Panel + AutoScroll):
  - TÃ¼m Ã¶zel kaydÄ±rma kodlarÄ± Panel tabanlÄ± geri getirildi: Panel pnlPaketler
    (AutoScroll=true, AutoScrollMinSize, absolute checkbox konumlar).
  - SÄ±ra listesi artÄ±k System.Windows.Forms.ListView (View=Details, CheckBoxes=true,
    FullRowSelect=true, Columns.Add("Paket",740)) ile oluÅŸturuluyor.
  - KaydÄ±rma Ã§ubuÄŸu ve fare tekerleÄŸi artÄ±k ListView'in KENDI native yÃ¶netiminden
    geÃ§iyor (WM_MOUSEWHEEL ListView tarafÄ±ndan iÅŸlenir, scrollbar ihtiyaÃ§ta otomatik).
  - GSMTunerGUI.exe bu mantÄ±kla yeniden derlendi, derleme hatasÄ±z, testte pencere Ã§alÄ±ÅŸÄ±yor.



---

## 1.1 (surum1-1) - 10.12.2026

- Klasor: `surum1-1\` (v1 yedegi: `surum_1_yedek\`)
- Yeni modern arayuz: sol kenar cubugu + ekranlar (Cihazlar / Paketler / Araclar / Ayarlar), acik + koyu tema (`gui_ayarlar.txt` ile kalici).
- Yeni kontroller: `Tema.cs` (KartPanel, VurguButon, IkincilButon, MenuButon, Cip, Rozet, IpucuKutusu, BosDurum).
- Paketler ekrani: arama + filtre cipleri + sanal liste (ListView, ikonlu) + sag detay paneli + "Uygula (N)" birincil cubugu.
- 7 yeni ozellik: APK surukle-birak, Ctrl+K komut paleti, toast bildirimleri, profil sablonlari (secimler\*.json), paket ikonlari, cihaz panosu (model/Android/depolama/batarya), yedek onizleme diyalogu.
- Uygulama acilisinda otomatik cihaz taramasi KALDIRILDI; tarama kullanici "Yenile" basinica yapilir.
- Derleme: `DERLEME HATASIZ` (yalnizca eski olu kod uyarilari). Pencere acilis dogrulandi.
- Bekleyen: adb cagrilarinin asenkron hale getirilmesi (tarama sirasinda kisa donma olabilir), gercek cihazda kullanici testi.
- 10.12.2026: "Uygulamalar (APK)" ve "Hesaplar" artik ayri pencere acmiyor; AppForm/HesapForm ana pencerenin icerik alanina gomuluyor (TopLevel=false, sekme gezinme hissi). Paket disi ekranlarda alt eylem cubugu ve uyari seridi gizleniyor.
- 10.12.2026: Acilis ekrani artik "Cihazlar". Cihaz bilgileri panosu genisletildi: model, cihaz, uretici, marka, Android, SDK, build, SN, ADB baglantisi/turu, donanim, bootloader, cozunurluk, yogunluk, /data depolama, RAM, CPU ABI, batarya, sicaklik, IP, cekirdek, guvenlik yamasi, boot durumu, ADB kullanicisi (tek adb cagrisiyla toplanir).
- 10.12.2026: Paket detay paneli etki analizi eklendi (Etki.cs). Secilen paket icin risk seviyesi (Kritik/Yuksek/Dikkat/Dusuk/Bilgi), etkilenecek servis listesi, ne etkilenecegi aciklamasi ve geri alma komutu gosterilir. Liste "Risk" kolonu seviye gosterir; "Riskli" filtresi Derece>=2 ile calisir.
- 10.12.2026: Uygulamalar ekranina "APK Yükle" alani eklendi (surukle-birak + Gozat + bekleyen dosya). Sol menuye "APK Yükle" kisayolu eklendi. Bekleyen APK, Uygula ile (onay sonrasi) kurulur; basarili kurulumda bekleyen temizlenir. Gomulu AppForm icindeki APK yukle butonu da bu alana yonlendirilir.
- 10.12.2026: "APK Duzenle / Analiz" ekrani eklendi (ApkAnaliz.cs): AXML manifest okuyucu (paket, surum, min/hedef SDK), izin listesi ([!] hassas izinler), DEX icinde reklam SDK ve izleyici tespiti, ABI, META-INF imza, dex/dosya sayisi. Gercek bir 118 MB sistem APK'sinda dogrulandi. Ayrica Araclar'a "Reklam engelleme (DNS) ac/kapat" eklendi (ozel DNS dns.adguard.com); yedeklemeye private_dns ayarlari da eklendi.
- 10.12.2026: Eksik araclar tamamlandi: apktool 3.0.3 ve uber-apk-signer 1.3.0 `apks\` klasorune indirildi. APK Duzenle ekranina "Smali ac" (apktool d), "Smali derle" (apktool b) ve "Imzala" (uber-apk-signer) eklendi; APKEditor/apktool derlemelerinden sonra otomatik imzalama yapilir. Java 17 ile arac calistirma dogrulandi.
- 10.12.2026: Split APK yedekleme duzeltildi: _temp artik her yedekten once temizleniyor (eski parca karismasi bitti), .apks arsivi her zaman olusturuluyor (bit-birebir), evrensel APK mumkunse uber-apk-signer ile imzalanip dogrulaniyor, eksik parca varsa dosya adi _EKSIK oluyor, bilgi.txt'ye geri yukleme komutlari yaziliyor. Gercek 4 parcali bir uygulamada (contactkeys) pull+birlestirme+imzalama test edildi (v3 imza dogrulandi).
- 10.12.2026: Play Integrity API Checker (gr.nikolasspyr.integritycheck v2.2) ile test: 4 parca yedeklendi, APKEditor ile birlestirildi, uber-apk-signer ile imzalandi (v1/v2/v3). Orijinal imza CN=Android/O=Google Inc (Play App Signing) SHA256 17:95:..; yedek imzasi CN=Android Debug SHA256 1E:08:.. -> imza DEGISIYOR. adb install -r: INSTALL_FAILED_UPDATE_INCOMPATIBLE (orijinal uygulama bozulmadi). Play Store guncellemesi imza farki nedeniyle yapilamaz; once kaldirip Play Store'dan kurmak gerekir.
- 10.12.2026: "APKS geri yükle" eklendi (APK Duzenle ekrani): .apks arsivindeki orijinal parcalar install-multiple -r ile geri yuklenir; imza korunur, Play Store guncellemeleri calismaya devam eder.
- 10.12.2026: Yol haritasi devam: pencere boyut/konum kaliciligi (gui_ayarlar.txt), log dosyasi (gsmtuner_log.txt), APK Kutusu toplu islem ilerleme cubugu, gizli kodlar menusu, ekran goruntusu (PNG), scrcpy entegrasyonu eklendi.
- 10.12.2026: Wi-Fi adb eslestirme dialogu (adb pair + connect), uygulama detay uzmani (dumpsys ozeti + tam cikti, kopyala), bagli cihaz kartinda pil simgesi eklendi.
- 11.12.2026: "Root Araçları" ekranı eklendi: Magisk, KernelSU, KernelSU Next ve APatch sürümleri GitHub'dan listelenir (son sürüm boot imajıyla uyumsuz olabileceği için eski sürüm seçilebilir), seçilen APK Apk-Ksu-vs klasörüne indirilir. DPI-aware manifest (app.manifest) eklendi.
- 11.12.2026: "Yedek Yönetimi" ekrani (tum yedek dosyalari, dogrulama/sha256, sil, geri yükle) ve Uygulamalar ekraninda gerçek uygulama ikonlari (unzip -p ile yalniz ikon dosyasi cekilir, ARSC cozumleyici) eklendi.
