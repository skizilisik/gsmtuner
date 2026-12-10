@echo off
setlocal EnableDelayedExpansion
title GSMTuner

echo ================================================================
echo.
echo  ####   ####  #   #   #####   #   #   #   #   #####   ####
echo #      #      ## ##     #     #   #   ##  #   #       #   #
echo #  ###  ###   # # #     #     #   #   # # #   ###     ####
echo #    #     #  #   #     #     #   #   #  ##   #       #  #
echo  ####  ####   #   #     #      ###    #   #   #####   #   #
echo.
echo ================================================================
echo.

where adb >nul 2>nul
if errorlevel 1 (
    echo [HATA] adb bulunamadi. Platform-tools kurulu olmali ve PATH'te yer almali.
    pause
    exit /b 1
)

rem Menu kodunu bu dosyanin sonundan cikar
powershell -NoProfile -ExecutionPolicy Bypass -Command "$l = Get-Content -LiteralPath '%~f0' -Encoding UTF8; $i = [Array]::IndexOf($l, '::PSCODE'); if ($i -lt 0) { exit 2 }; $l[($i + 1)..($l.Count - 1)] | Set-Content -Encoding UTF8 -Path '%TEMP%\s8menu.ps1'; exit 0"
if errorlevel 1 (
    echo [HATA] Menu kodu cikarilamadi.
    pause
    exit /b 1
)

powershell -NoProfile -ExecutionPolicy Bypass -File "%TEMP%\s8menu.ps1" "%~dp0."
set "RC=%ERRORLEVEL%"
del "%TEMP%\s8menu.ps1" >nul 2>nul
exit /b %RC%

::PSCODE
$ErrorActionPreference = 'Continue'
try { [Console]::OutputEncoding = [System.Text.Encoding]::UTF8 } catch { }

# Etkilesimsiz modda borudan gelen secim erkenden okunur
# (adb cagrilari stdin'i tuketebilir)
$TEST_GIRDI = $null
if ([Console]::IsInputRedirected) { try { $TEST_GIRDI = [Console]::In.ReadLine() } catch { } }

$KOK = if ($args.Count -ge 1 -and $args[0]) { [System.IO.Path]::GetFullPath($args[0]).TrimEnd('\') } else { (Get-Location).Path }
$DB_PATH = Join-Path $KOK 'cihaz_veritabani.json'

$PKG_INFO = @(
  [pscustomobject]@{ Label = 'Bixby Uyandırma';        Pkg = 'com.samsung.android.bixby.wakeup';            Not = 'Kapalı: "Hey Bixby" sesle uyandırma çalışmaz.' },
  [pscustomobject]@{ Label = 'Bixby Asistanı';          Pkg = 'com.samsung.android.bixby.agent';             Not = 'Kapalı: Bixby asistanı ve sesli komutlar çalışmaz.' },
  [pscustomobject]@{ Label = 'Google Uyg./Asistan';     Pkg = 'com.google.android.googlequicksearchbox';     Not = 'Kapalı: Google asistanı ve arama widgeti çalışmaz.' },
  [pscustomobject]@{ Label = 'Routines (Rutinler)';     Pkg = 'com.samsung.android.app.routines';            Not = 'Kapalı: Bixby Routines otomasyonları çalışmaz.' },
  [pscustomobject]@{ Label = 'Oyun Optimizasyonu (GOS)'; Pkg = 'com.samsung.android.game.gos';               Not = 'Kapalı: oyun optimizasyonu durur; performans/pil değişebilir.' },
  [pscustomobject]@{ Label = 'Akıllı Öneriler';         Pkg = 'com.samsung.android.smartsuggestions';        Not = 'Kapalı: akıllı öneriler ve klavye önerileri çalışmaz.' },
  [pscustomobject]@{ Label = 'Samsung DQAgent';         Pkg = 'com.samsung.android.dqagent';                 Not = 'Kapalı: Samsung tanı/hata raporu durur; kullanım etkilenmez.' },
  [pscustomobject]@{ Label = 'Samsung SCPM';            Pkg = 'com.samsung.android.scpm';                    Not = 'Kapalı: Samsung içerik/güncelleme servisi durur.' },
  [pscustomobject]@{ Label = 'Rubin/Customization';     Pkg = 'com.samsung.android.rubin.app';               Not = 'Kapalı: uygulama içerik güncellemeleri durur.' },
  [pscustomobject]@{ Label = 'Ağ Teşhis';               Pkg = 'com.samsung.android.networkdiagnostic';       Not = 'Kapalı: ağ teşhis raporu durur; bağlantı etkilenmez.' },
  [pscustomobject]@{ Label = 'Google ConfigUpdater';    Pkg = 'com.google.android.configupdater';            Not = 'Kapalı: Google yapılandırma güncellemeleri durur.' },
  [pscustomobject]@{ Label = 'Google AdServices';       Pkg = 'com.google.android.adservices.api';           Not = 'Kapalı: reklam servisleri durur; uygulamalar çalışır.' },
  [pscustomobject]@{ Label = 'Mainline AdServices';     Pkg = 'com.google.mainline.adservices';              Not = 'Kapalı: reklam modülü güncellemesi durur; uygulamalar çalışır.' },
  [pscustomobject]@{ Label = 'Adaptive Pil (Turbo)';    Pkg = 'com.google.android.apps.turbo';               Not = 'Kapalı: uyarlanabilir pil öğrenmesi durur; ömür kısalabilir.' },
  [pscustomobject]@{ Label = 'Medya Arama';             Pkg = 'com.samsung.mediasearch';                     Not = 'Kapalı: galeri/medya arama önerileri çalışmaz.' },
  [pscustomobject]@{ Label = 'Samsung eSIM';            Pkg = 'com.samsung.euicc';                           Not = 'Kapalı: eSIM kurulumu çalışmaz; fiziksel SIM etkilenmez.' },
  [pscustomobject]@{ Label = 'Google eSIM';             Pkg = 'com.google.android.euicc';                    Not = 'Kapalı: Google eSIM yönetimi çalışmaz.' },
  [pscustomobject]@{ Label = 'Galaxy Watch';            Pkg = 'com.samsung.android.app.watchmanager';        Not = 'Kapalı: Galaxy Watch bağlantısı çalışmaz (saat yoksa fark etmez).' },
  [pscustomobject]@{ Label = 'Link to Windows';         Pkg = 'com.samsung.android.mdx';                     Not = 'Kapalı: telefondan Windows bağlantısı çalışmaz.' },
  [pscustomobject]@{ Label = 'Android Auto';            Pkg = 'com.google.android.projection.gearhead';      Not = 'Kapalı: Android Auto / araba ekranı çalışmaz.' },
  [pscustomobject]@{ Label = 'Duo/Meet';                Pkg = 'com.google.android.apps.tachyon';              Not = 'Kapalı: Google Duo/Meet görüşmeleri çalışmaz; WhatsApp etkilenmez.' },
  [pscustomobject]@{ Label = 'ARCore (AR uyg.)';        Pkg = 'com.google.ar.core';                          Not = 'Kapalı: AR kamera/filtre uygulamaları çalışmaz.' },
  [pscustomobject]@{ Label = 'Edge görev paneli';       Pkg = 'com.samsung.android.app.taskedge';             Not = 'Kapalı: kenar görev paneli çalışmaz.' },
  [pscustomobject]@{ Label = 'Pano kenarı';             Pkg = 'com.samsung.android.app.clipboardedge';        Not = 'Kapalı: pano kenar paneli çalışmaz.' },
  [pscustomobject]@{ Label = 'Samsung Cloud';           Pkg = 'com.samsung.android.scloud';                   Not = 'Kapalı: Samsung bulut eşitlemesi durur.' },
  [pscustomobject]@{ Label = 'Smart Switch';            Pkg = 'com.sec.android.easyMover.Agent';              Not = 'Kapalı: Smart Switch veri aktarımı çalışmaz.' },
  [pscustomobject]@{ Label = 'Facebook';                Pkg = 'com.facebook.katana';                          Not = 'Kapalı: Facebook uygulaması açılmaz.' },
  [pscustomobject]@{ Label = 'Messenger';               Pkg = 'com.facebook.orca';                            Not = 'Kapalı: Messenger açılmaz.' },
  [pscustomobject]@{ Label = 'Google TV/Filmler';       Pkg = 'com.google.android.videos';                    Not = 'Kapalı: Google TV/Filmler uygulaması açılmaz.' },
  [pscustomobject]@{ Label = 'Yazici önerisi';          Pkg = 'com.google.android.printservice.recommendation'; Not = 'Kapalı: yazıcı önerileri görünmez; yazdırma çalışır.' },
  [pscustomobject]@{ Label = 'Galaxy Themes';           Pkg = 'com.samsung.android.themestore';               Not = 'Kapalı: tema mağazası açılmaz; mevcut tema kalır.' },
  [pscustomobject]@{ Label = 'Tema merkezi';            Pkg = 'com.samsung.android.themecenter';              Not = 'Kapalı: tema değiştirme servisi durur.' },
  [pscustomobject]@{ Label = 'Samsung Members';         Pkg = 'com.samsung.android.voc';                      Not = 'Kapalı: Samsung Members açılmaz.' },
  [pscustomobject]@{ Label = 'Chrome ayarları';         Pkg = 'com.sec.android.app.chromecustomizations';     Not = 'Kapalı: Chrome özel ayarları uygulanmaz.' }
)

# Xiaomi/MIUI katalogu (UAD Alliance listesinden; yalnızca güvenle kaldırılabilirler).
# Cihazda kurulu olmayanlar menüde görünmez - Samsung ve Xiaomi aynı menüde yaşar.
$PKG_INFO_XIAOMI = @(
  [pscustomobject]@{ Label = 'Xiaomi reklamları';       Pkg = 'com.miui.msa.global';                        Not = 'Kapalı: Xiaomi sistem reklamları durur.' },
  [pscustomobject]@{ Label = 'Reklam çözümü';            Pkg = 'com.miui.systemAdSolution';                   Not = 'Kapalı: hedefli reklam analizi durur.' },
  [pscustomobject]@{ Label = 'Xiaomi analitik';          Pkg = 'com.miui.analytics';                          Not = 'Kapalı: kullanım analitiği durur; sistem etkilenmez.' },
  [pscustomobject]@{ Label = 'Spock (analitik)';         Pkg = 'com.miui.spock';                              Not = 'Kapalı: arka planda sürekli çalışan analitik durur.' },
  [pscustomobject]@{ Label = 'MiSight telemetri';        Pkg = 'com.miui.misightservice';                     Not = 'Kapalı: telemetri/teşhis gönderimi durur.' },
  [pscustomobject]@{ Label = 'MIUI daemon';              Pkg = 'com.miui.daemon';                             Not = 'Kapalı: MIUI yardımcı servisi durur (analitik odaklı).' },
  [pscustomobject]@{ Label = 'Duvar kağıdı karuselı';    Pkg = 'com.miui.android.fashiongallery';             Not = 'Kapalı: kilit ekranı duvar kağıdı reklamları durur.' },
  [pscustomobject]@{ Label = 'Ağ konum sağlayıcı';       Pkg = 'com.miui.metoknlp';                           Not = 'Kapalı: Xiaomi ağ konumu durur; GPS çalışır.' },
  [pscustomobject]@{ Label = 'Quick Apps';               Pkg = 'com.miui.hybrid';                             Not = 'Kapalı: reklam ağırlıklı hızlı uygulamalar durur.' },
  [pscustomobject]@{ Label = 'Quick Apps eklentisi';     Pkg = 'com.miui.hybrid.accessory';                   Not = 'Kapalı: hızlı uygulama aksesuar servisi durur.' },
  [pscustomobject]@{ Label = 'GetApps (Mi Mağaza)';      Pkg = 'com.xiaomi.mipicks';                          Not = 'Kapalı: Xiaomi uygulama mağazası açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Tarayıcı';              Pkg = 'com.mi.globalbrowser';                        Not = 'Kapalı: Mi Tarayıcı açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Video';                 Pkg = 'com.miui.videoplayer';                        Not = 'Kapalı: Mi Video açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Müzik';                 Pkg = 'com.miui.player';                             Not = 'Kapalı: Mi Müzik açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Temizleyici';           Pkg = 'com.miui.cleanmaster';                        Not = 'Kapalı: Mi Temizleyici açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Bulut';                 Pkg = 'com.miui.cloudservice';                       Not = 'Kapalı: Mi Bulut eşitlemesi durur.' },
  [pscustomobject]@{ Label = 'Mi Bulut yedek';           Pkg = 'com.miui.cloudbackup';                        Not = 'Kapalı: bulut yedeği alınamaz.' },
  [pscustomobject]@{ Label = 'Antispam';                  Pkg = 'com.miui.antispam';                           Not = 'Kapalı: spam filtreleme durur.' },
  [pscustomobject]@{ Label = 'Mi Geri Bildirim';         Pkg = 'com.miui.bugreport';                          Not = 'Kapalı: hata bildirimi açılmaz.' },
  [pscustomobject]@{ Label = 'Servisler & geri bildirim'; Pkg = 'com.miui.miservice';                         Not = 'Kapalı: MIUI servisleri açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Oyun Merkezi';          Pkg = 'com.xiaomi.gamecenter';                       Not = 'Kapalı: oyun merkezi açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Oyunları';              Pkg = 'com.xiaomi.glgm';                             Not = 'Kapalı: Xiaomi oyunları açılmaz.' },
  [pscustomobject]@{ Label = 'Oyun servisi';             Pkg = 'com.xiaomi.migameservice';                    Not = 'Kapalı: oyun servis SDK durur.' },
  [pscustomobject]@{ Label = 'Mi Mağaza';                Pkg = 'com.mi.global.shop';                          Not = 'Kapalı: Mi Mağaza açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Topluluk';              Pkg = 'com.mi.global.bbs';                           Not = 'Kapalı: Mi Topluluk açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Home (akıllı ev)';      Pkg = 'com.xiaomi.smarthome';                        Not = 'Kapalı: Mi Home akıllı ev kontrolü çalışmaz.' },
  [pscustomobject]@{ Label = 'App Vault yan panel';      Pkg = 'com.mi.android.globalminusscreen';            Not = 'Kapalı: ana ekran yan paneli (reklam içerikli) durur.' },
  [pscustomobject]@{ Label = 'Mi Notlar';                Pkg = 'com.miui.notes';                              Not = 'Kapalı: Mi Notlar açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Hava Durumu';           Pkg = 'com.miui.weather2';                           Not = 'Kapalı: Mi Hava Durumu açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Hesap Makinesi';        Pkg = 'com.miui.calculator';                         Not = 'Kapalı: Mi Hesap Makinesi açılmaz.' },
  [pscustomobject]@{ Label = 'FM Radyo';                 Pkg = 'com.miui.fm';                                 Not = 'Kapalı: FM radyo çalışmaz.' },
  [pscustomobject]@{ Label = 'Ekran kaydı';              Pkg = 'com.miui.screenrecorder';                     Not = 'Kapalı: Mi ekran kaydı açılmaz.' },
  [pscustomobject]@{ Label = 'Share Me';                 Pkg = 'com.xiaomi.midrop';                           Not = 'Kapalı: Share Me dosya paylaşımı açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Tarayıcı (QR)';         Pkg = 'com.xiaomi.scanner';                          Not = 'Kapalı: Mi QR tarayıcı açılmaz.' },
  [pscustomobject]@{ Label = 'Mi Takvim';                Pkg = 'com.xiaomi.calendar';                         Not = 'Kapalı: Mi Takvim açılmaz.' },
  [pscustomobject]@{ Label = 'MIUI Güvenlik';            Pkg = 'com.miui.securitycenter';                     Not = 'Kapalı: MIUI Güvenlik uygulaması çalışmaz.'; Risk = 'Sistem koruması - izin yönetimi ve ayarlar etkilenebilir. Geri almak: menüden AÇIK.' },
  [pscustomobject]@{ Label = 'Pil koruması';             Pkg = 'com.miui.powerkeeper';                        Not = 'Kapalı: MIUI pil/ısı yönetimi durur.'; Risk = 'Pil tüketimi artabilir, cihaz ısınabilir. Geri almak: menüden AÇIK.' }
)

# Huawei/EMUI katalogu (UAD Alliance listesinden; yalnızca güvenle kaldırılabilirler).
# Cihazda kurulu olmayanlar menüde görünmez.
$PKG_INFO_HUAWEI = @(
  [pscustomobject]@{ Label = 'Dergi kilit ekranı';       Pkg = 'com.huawei.magazine';                        Not = 'Kapalı: kilit ekranı dergi/duvar kağıdı güncellemeleri durur.' },
  [pscustomobject]@{ Label = 'Huawei Asistanı';          Pkg = 'com.huawei.intelligent';                     Not = 'Kapalı: Huawei asistanı ve alışveriş önerileri durur.' },
  [pscustomobject]@{ Label = 'Huawei Tarayıcı';          Pkg = 'com.huawei.browser';                         Not = 'Kapalı: Huawei Tarayıcı açılmaz.' },
  [pscustomobject]@{ Label = 'Öneri sistemi';            Pkg = 'com.huawei.recsys';                          Not = 'Kapalı: akıllı öneri sistemi durur.' },
  [pscustomobject]@{ Label = 'HiVoice';                  Pkg = 'com.huawei.vassistant';                      Not = 'Kapalı: HiVoice sesli asistanı çalışmaz.' },
  [pscustomobject]@{ Label = 'Huawei Video';             Pkg = 'com.huawei.himovie.overseas';                Not = 'Kapalı: Huawei Video açılmaz.' },
  [pscustomobject]@{ Label = 'Huawei Sağlık';            Pkg = 'com.huawei.health';                          Not = 'Kapalı: Huawei Sağlık açılmaz (saat eşitlemesi durur).' },
  [pscustomobject]@{ Label = 'Üye Merkezi';              Pkg = 'com.huawei.mycenter';                        Not = 'Kapalı: Üye Merkezi açılmaz.' },
  [pscustomobject]@{ Label = 'HiCare';                   Pkg = 'com.huawei.phoneservice';                    Not = 'Kapalı: HiCare açılmaz.' },
  [pscustomobject]@{ Label = 'Özellik ipuçları';         Pkg = 'com.huawei.tips';                            Not = 'Kapalı: özellik ipuçları durur.' },
  [pscustomobject]@{ Label = 'Huawei Hava Durumu';       Pkg = 'com.huawei.android.totemweather';            Not = 'Kapalı: hava durumu uygulaması açılmaz.' },
  [pscustomobject]@{ Label = 'Pusula';                   Pkg = 'com.huawei.compass';                         Not = 'Kapalı: pusula açılmaz.' },
  [pscustomobject]@{ Label = 'Video düzenleyici';        Pkg = 'com.huawei.videoeditor';                     Not = 'Kapalı: video düzenleyici açılmaz.' },
  [pscustomobject]@{ Label = 'AI Lens';                  Pkg = 'com.huawei.scanner';                         Not = 'Kapalı: kamera ile arama (AI Lens) çalışmaz.' },
  [pscustomobject]@{ Label = 'HiSuite servisi';          Pkg = 'com.huawei.pcassistant';                     Not = 'Kapalı: HiSuite ile bilgisayar bağlantısı çalışmaz.' },
  [pscustomobject]@{ Label = 'Kartvizit tarayıcı';       Pkg = 'com.huawei.contactscamcard';                 Not = 'Kapalı: kartvizit tarama çalışmaz.' },
  [pscustomobject]@{ Label = 'Kişi eşitleme';            Pkg = 'com.huawei.contacts.sync';                   Not = 'Kapalı: kişi eşitleme durur.' },
  [pscustomobject]@{ Label = 'Huawei Bulut';             Pkg = 'com.huawei.hicloud';                         Not = 'Kapalı: Huawei Bulut eşitlemesi durur.' },
  [pscustomobject]@{ Label = 'Bulut klasörü';            Pkg = 'com.huawei.hifolder';                        Not = 'Kapalı: bulut klasörü erişimi durur.' },
  [pscustomobject]@{ Label = 'Akıllı teşhis';            Pkg = 'com.huawei.hwdetectrepair';                  Not = 'Kapalı: akıllı teşhis durur.' },
  [pscustomobject]@{ Label = 'Donanım teşhisi';          Pkg = 'com.huawei.hwdiagnosis';                     Not = 'Kapalı: donanım teşhisi durur.' },
  [pscustomobject]@{ Label = 'Mühendislik menüsü';       Pkg = 'com.huawei.android.projectmenu';             Not = 'Kapalı: mühendislik menüsü erişimi durur.' },
  [pscustomobject]@{ Label = 'Güncelleme rehberi';       Pkg = 'com.huawei.android.hwupgradeguide';          Not = 'Kapalı: güncelleme rehberi açılmaz.' },
  [pscustomobject]@{ Label = 'Huawei Share';             Pkg = 'com.huawei.android.instantshare';            Not = 'Kapalı: Huawei Share ile paylaşım çalışmaz.' },
  [pscustomobject]@{ Label = 'Ses aksesuar yöneticisi';  Pkg = 'com.huawei.audioaccessorymanager';           Not = 'Kapalı: ses aksesuar yönetimi durur.' },
  [pscustomobject]@{ Label = 'Ses motoru';               Pkg = 'com.huawei.multimedia.audioengine';          Not = 'Kapalı: Huawei ses motoru durur.' },
  [pscustomobject]@{ Label = 'Histen ses efektleri';     Pkg = 'com.huawei.imedia.sws';                      Not = 'Kapalı: Histen ses efektleri çalışmaz.' },
  [pscustomobject]@{ Label = 'Sensör veri platformu';    Pkg = 'com.huawei.msdp';                            Not = 'Kapalı: sensör veri platformu durur (hareket özellikleri etkilenebilir).' },
  [pscustomobject]@{ Label = 'İçerik sensörü';           Pkg = 'com.huawei.contentsensor';                   Not = 'Kapalı: içerik sensörü servisi durur.' },
  [pscustomobject]@{ Label = 'Akıllı kilit';             Pkg = 'com.huawei.trustagent';                      Not = 'Kapalı: akıllı kilit (güvenilir yerde açık kalma) çalışmaz.' },
  [pscustomobject]@{ Label = 'Davranış doğrulama';       Pkg = 'com.huawei.behaviorauth';                    Not = 'Kapalı: davranış doğrulama durur.' },
  [pscustomobject]@{ Label = 'Güven çemberi';            Pkg = 'com.huawei.trustcircle';                     Not = 'Kapalı: güven çemberi (cihaz doğrulama) durur.' },
  [pscustomobject]@{ Label = 'Oyun asistanı (HiGame)';   Pkg = 'com.huawei.gameassistant';                   Not = 'Kapalı: oyun asistanı çalışmaz.' },
  [pscustomobject]@{ Label = 'Kurulum sihirbazı';        Pkg = 'com.huawei.hwstartupguide';                  Not = 'Kapalı: kurulum sihirbazı açılmaz (kurulum zaten yapıldı).' },
  [pscustomobject]@{ Label = 'Donanım testi (MMI)';      Pkg = 'com.huawei.mmitest';                         Not = 'Kapalı: donanım test menüsü açılmaz.' },
  [pscustomobject]@{ Label = 'Tanılama (Hiview)';        Pkg = 'com.huawei.hiview';                          Not = 'Kapalı: hiview tanılama durur.' },
  [pscustomobject]@{ Label = 'HiTouch';                  Pkg = 'com.huawei.hitouch';                         Not = 'Kapalı: HiTouch (görselden arama) çalışmaz.' },
  [pscustomobject]@{ Label = 'iConnect';                 Pkg = 'com.huawei.iconnect';                        Not = 'Kapalı: iConnect durur.' },
  [pscustomobject]@{ Label = 'Ebeveyn kontrolü';         Pkg = 'com.huawei.parentcontrol';                   Not = 'Kapalı: ebeveyn kontrolü çalışmaz.' },
  [pscustomobject]@{ Label = 'MeeTime';                  Pkg = 'com.huawei.meetime';                         Not = 'Kapalı: MeeTime görüntülü arama çalışmaz.' },
  [pscustomobject]@{ Label = 'MeeTime VoIP';             Pkg = 'com.huawei.hwvoipservice';                   Not = 'Kapalı: MeeTime VoIP servisi durur.' },
  [pscustomobject]@{ Label = 'Yerel yedekleme';          Pkg = 'com.huawei.localBackup';                     Not = 'Kapalı: yerel yedekleme açılmaz.' },
  [pscustomobject]@{ Label = 'Optimizer';                Pkg = 'com.huawei.systemmanager';                    Not = 'Kapalı: Huawei Optimizer/Ayarlar bileşenleri çalışmayabilir.'; Risk = 'Sistem yönetimi - Ayarların bir kısmı bozulabilir. Geri almak: menüden AÇIK.' }
)

# Yeni (UAD taraması: cihazlarda kurulu, güvenli, katalogda yok)
$PKG_INFO_YENI = @(
  [pscustomobject]@{ Label = 'Facebook servisleri';      Pkg = 'com.facebook.services';                       Not = 'Kapalı: Facebook arka plan servisleri durur; uygulama açılır.' },
  [pscustomobject]@{ Label = 'Facebook yükleyici';       Pkg = 'com.facebook.system';                         Not = 'Kapalı: Facebook kendiliğinden kurulmaz.' },
  [pscustomobject]@{ Label = 'Google Asistan (Go)';      Pkg = 'com.google.android.apps.assistant';           Not = 'Kapalı: Google Asistan Go çalışmaz.' },
  [pscustomobject]@{ Label = 'Sesli erişim';             Pkg = 'com.google.android.apps.accessibility.voiceaccess'; Not = 'Kapalı: sesle ekran kontrolü çalışmaz.' },
  [pscustomobject]@{ Label = 'Google Haritalar';         Pkg = 'com.google.android.apps.maps';                Not = 'Kapalı: Google Haritalar açılmaz.' },
  [pscustomobject]@{ Label = 'Gmail';                    Pkg = 'com.google.android.gm';                       Not = 'Kapalı: Gmail açılmaz.' },
  [pscustomobject]@{ Label = 'YouTube';                  Pkg = 'com.google.android.youtube';                  Not = 'Kapalı: YouTube açılmaz.' },
  [pscustomobject]@{ Label = 'Google geri yükleme';      Pkg = 'com.google.android.apps.restore';             Not = 'Kapalı: kurulum sırasında uygulama geri yükleme çalışmaz.' },
  [pscustomobject]@{ Label = 'Cihaz kişiselleştirme';    Pkg = 'com.google.android.as';                       Not = 'Kapalı: Android System Intelligence durur (pil kazancı); bazı akıllı özellikler kapanır.' },
  [pscustomobject]@{ Label = 'Özel hesaplama';           Pkg = 'com.google.android.as.oss';                   Not = 'Kapalı: Private Compute Services durur.' },
  [pscustomobject]@{ Label = 'Federated Compute';        Pkg = 'com.google.android.federatedcompute';         Not = 'Kapalı: cihaz üstü model eğitimi durur.' },
  [pscustomobject]@{ Label = 'Konum geçmişi';            Pkg = 'com.google.android.gms.location.history';     Not = 'Kapalı: Google konum geçmişi durur.' },
  [pscustomobject]@{ Label = 'Aile denetimi';            Pkg = 'com.google.android.gms.supervision';          Not = 'Kapalı: Family Link denetimi çalışmaz.' },
  [pscustomobject]@{ Label = 'İlk kurulum servisi';      Pkg = 'com.google.android.onetimeinitializer';       Not = 'Kapalı: ilk açılış sihirbazı bileşeni durur (kurulum zaten yapıldı).' },
  [pscustomobject]@{ Label = 'Samsung önerileri';        Pkg = 'com.samsung.android.app.tips';                Not = 'Kapalı: Samsung ipuçları bildirimleri durur.' },
  [pscustomobject]@{ Label = 'Güncelleme merkezi';       Pkg = 'com.samsung.android.app.updatecenter';        Not = 'Kapalı: Galaxy Store güncelleme bildirimleri durur.' },
  [pscustomobject]@{ Label = 'Önerilen uygulamalar';     Pkg = 'com.samsung.android.app.omcagent';            Not = 'Kapalı: önerilen uygulama kurulumları durur.' },
  [pscustomobject]@{ Label = 'Kolay kurulum';            Pkg = 'com.samsung.android.easysetup';               Not = 'Kapalı: yakın cihaz kurulum önerileri durur.' },
  [pscustomobject]@{ Label = 'Oyun merkezi';             Pkg = 'com.samsung.android.game.gamehome';           Not = 'Kapalı: Samsung Game Launcher açılmaz.' },
  [pscustomobject]@{ Label = 'Oyun araçları';            Pkg = 'com.samsung.android.game.gametools';          Not = 'Kapalı: oyun sırasında araç çubuğu çalışmaz.' },
  [pscustomobject]@{ Label = 'Bixby Vision';             Pkg = 'com.samsung.android.bixbyvision.framework';   Not = 'Kapalı: kamera ile görsel arama çalışmaz.' },
  [pscustomobject]@{ Label = 'AllShare';                 Pkg = 'com.samsung.android.allshare.service.mediashare'; Not = 'Kapalı: SmartView / medya paylaşımı çalışmaz.' },
  [pscustomobject]@{ Label = 'Sesli giriş';              Pkg = 'com.samsung.android.svoiceime';               Not = 'Kapalı: Samsung sesli yazma çalışmaz.' },
  [pscustomobject]@{ Label = 'Yüz servisi';              Pkg = 'com.samsung.faceservice';                     Not = 'Kapalı: yüz tanıma/efektleri çalışmaz.' },
  [pscustomobject]@{ Label = 'Akıllı arama';             Pkg = 'com.samsung.android.smartcallprovider';       Not = 'Kapalı: arayan numara tanıma durur.' },
  [pscustomobject]@{ Label = 'Samsung Push';             Pkg = 'com.sec.spp.push';                            Not = 'Kapalı: Samsung itme bildirimleri durur.' },
  [pscustomobject]@{ Label = 'Akıllı tek elle';          Pkg = 'com.sec.android.easyonehand';                 Not = 'Kapalı: tek elle kullanım modu çalışmaz.' },
  [pscustomobject]@{ Label = 'Ses canlandırma';         Pkg = 'com.sec.android.app.soundalive';              Not = 'Kapalı: Dolby Atmos / ekolayzır ayarları çalışmaz.' },
  [pscustomobject]@{ Label = 'Otomatik çizim';           Pkg = 'com.sec.android.autodoodle.service';          Not = 'Kapalı: fotoğraf düzenleyicide otomatik çizim durur.' },
  [pscustomobject]@{ Label = 'Smart Switch (eski)';      Pkg = 'com.sec.android.easyMover';                   Not = 'Kapalı: Smart Switch veri aktarımı çalışmaz.' }
)

# Reklam/takip yazılımı olanlar ayrı işaretlenir
$REKLAM_PKGS = @('com.miui.msa.global','com.miui.systemAdSolution','com.miui.analytics','com.miui.spock','com.miui.misightservice','com.miui.daemon','com.miui.android.fashiongallery','com.miui.metoknlp','com.miui.hybrid','com.miui.hybrid.accessory','com.huawei.magazine','com.huawei.intelligent','com.huawei.browser','com.huawei.recsys')
foreach ($p in @($PKG_INFO_XIAOMI) + @($PKG_INFO_HUAWEI) + @($PKG_INFO_YENI)) {
    $p | Add-Member -NotePropertyName Grup -NotePropertyValue $(if ($REKLAM_PKGS -contains $p.Pkg) { 'reklam' } else { 'uygulama' }) -Force
}

# Aynı paket birden fazla listede varsa ilk tanım geçerli
$PKG_INFO = @(@($PKG_INFO) + @($PKG_INFO_XIAOMI) + @($PKG_INFO_HUAWEI) + @($PKG_INFO_YENI) | Group-Object Pkg | ForEach-Object { $_.Group[0] })
# Çözünürlük modları cihazın fiziksel ekranından üretilir (cihaz seçildikten sonra dolar)
$RES_MODES = @()

$FONT_SCALES = @('0.85', '1.0', '1.15', '1.3', '1.4', '1.5')

function Get-CihazBilgi([string]$Seri) {
    $phys = ''; $baseband = ''; $boot = ''; $vendor = ''; $platform = ''; $sn = ''
    $raw = @((& adb -s $Seri shell "wm size; getprop | grep -E 'gsm.version.baseband|ro.bootloader|ro.vendor.build.fingerprint|ro.board.platform|ro.serialno'" 2>$null) | ForEach-Object { $_.ToString() })
    foreach ($ln in $raw) {
        if ($ln -match 'Physical size: (\d+x\d+)') { $phys = $Matches[1] }
        elseif ($ln -match '^\[gsm\.version\.baseband\]: \[(.*)\]') { $baseband = $Matches[1] }
        elseif ($ln -match '^\[ro\.bootloader\]: \[(.*)\]') { $boot = $Matches[1] }
        elseif ($ln -match '^\[ro\.vendor\.build\.fingerprint\]: \[(.*)\]') { $vendor = $Matches[1] }
        elseif ($ln -match '^\[ro\.board\.platform\]: \[(.*)\]') { $platform = $Matches[1] }
        elseif ($ln -match '^\[ro\.serialno\]: \[(.*)\]') { $sn = $Matches[1] }
    }
    $aid = ((& adb -s $Seri shell settings get secure android_id 2>$null) -join '').Trim()
    return [pscustomobject]@{ Phys = $phys; Baseband = $baseband; Boot = $boot; Vendor = $vendor; Platform = $platform; Sn = $sn; AndroidId = $aid }
}

function Kisalt([string]$S, [int]$N) {
    if (-not $S) { return '' }
    if ($S.Length -le $N) { return $S }
    if ($N -le 3) { return $S.Substring(0, $N) }
    return $S.Substring(0, $N - 3) + '...'
}

function Get-Devices {
    $list = @()
    $db = Read-DB
    foreach ($l in @(adb devices -l 2>$null | Select-Object -Skip 1)) {
        if ($l -match '^\S+\s+device(\s|$)') {
            $p = $l -split '\s+'
            $serial = $p[0]
            # mDNS otomatik bağlanma kopyaları (ör. adb-xxx._adb-tls-connect._tcp) gerçek seri değil - atla
            if ($serial -match '\._adb-') { continue }
            # Canlılık kontrolü: adb kaydı eski olabilir (bağlantı kopunca bir süre "device" görünür)
            if ((((& adb -s $serial get-state 2>$null) -join '').Trim()) -ne 'device') { continue }
            $ip = ''
            $port = 0
            $tur = 'USB'
            if ($serial -match '^(\d{1,3}\.\d{1,3}\.\d{1,3}\.\d{1,3}):(\d+)$') {
                $ip = $Matches[1]; $port = [int]$Matches[2]; $tur = 'Wi-Fi'
            }
            $model = ''
            $devn = ''
            if ($l -match 'model:(\S+)') { $model = $Matches[1] }
            if ($l -match 'device:(\S+)') { $devn = $Matches[1] }
            $bilgi = Get-CihazBilgi $serial
            $phys = $bilgi.Phys
            $kim = [pscustomobject]@{ Model = $model; Device = $devn; Physical = $phys; Baseband = $bilgi.Baseband; Bootloader = $bilgi.Boot; Vendor = $bilgi.Vendor; Sn = $bilgi.Sn; Anahtar = "$devn|$model|$phys" }
            $e = Find-CihazEntry $db $kim
            $orj = if ($e) { $e.ad } else { '?' }
            $orjTxt = "O: $orj"
            if (-not $e -and $bilgi.Platform) { $orjTxt += " [$($bilgi.Platform)]" }
            $snTxt = if ($bilgi.Sn) { "SN:$($bilgi.Sn)" } else { '' }
            $portTxt = "P: $model/$devn"
            $list += [pscustomobject]@{ Serial = $serial; Desc = ($l -replace '^\S+\s+', ''); Tur = $tur; Ip = $ip; Port = $port; Phys = $phys; Orijinal = $orj; SnTxt = $snTxt; OrjTxt = $orjTxt; PortTxt = $portTxt; Ozet = '' }
        }
    }
    $net = @($list | Where-Object { $_.Tur -eq 'Wi-Fi' } | Sort-Object @{ Expression = { [version]$_.Ip } }, Port)
    $usb = @($list | Where-Object { $_.Tur -eq 'USB' } | Sort-Object Serial)
    $all = @($net + $usb)
    if ($all.Count -gt 0) {
        $w = 120
        try { if ([Console]::WindowWidth -gt 0) { $w = [Console]::WindowWidth } } catch { }
        $wSer = ($all | ForEach-Object { $_.Serial.Length } | Measure-Object -Maximum).Maximum
        $snMax = 19
        $portMax = if ($w -ge 120) { 30 } else { 22 }
        $orjMax = $w - 1 - 7 - 1 - $wSer - 3 - $snMax - 3 - 3 - $portMax
        if ($orjMax -lt 20) { $orjMax = 20 }
        foreach ($dd in $all) {
            $dd.Ozet = ('{0} {1}   {2}   {3}   {4}' -f ('[' + $dd.Tur + ']').PadRight(7), $dd.Serial.PadRight($wSer), (Kisalt $dd.SnTxt $snMax).PadRight($snMax), (Kisalt $dd.OrjTxt $orjMax).PadRight($orjMax), (Kisalt $dd.PortTxt $portMax))
        }
    }
    ,$all
}

function Read-Tus {
    $esk = $true
    try { $esk = [Console]::CursorVisible; [Console]::CursorVisible = $false } catch { }
    try { return [Console]::ReadKey($true) }
    finally { try { [Console]::CursorVisible = $esk } catch { } }
}

function Read-ArrowMenu {
    param([string[]]$Lines, [string]$Title, [int]$Start = 0, [string]$Hint = 'Yukarı/Aşağı/Sol/Sağ: gezin, Enter: sec, Esc: geri, Q: çık', [string]$Footer = '')
    if ($Lines.Count -eq 0) { return -1 }
    $i = [Math]::Max(0, [Math]::Min($Start, $Lines.Count - 1))
    while ($true) {
        Clear-Host
        Write-Host $Title -ForegroundColor Cyan
        Write-Host $Hint -ForegroundColor DarkGray
        Write-Host ''
        for ($j = 0; $j -lt $Lines.Count; $j++) {
            if ($j -eq $i) { Write-Host (' > ' + $Lines[$j]) -ForegroundColor Black -BackgroundColor White }
            else { Write-Host ('   ' + $Lines[$j]) }
        }
        if ($Footer) { Write-Host ''; Write-Host $Footer -ForegroundColor DarkGray }
        $k = Read-Tus
        if ($k.Key -eq 'UpArrow' -or $k.Key -eq 'LeftArrow') { if ($i -gt 0) { $i-- } }
        elseif ($k.Key -eq 'DownArrow' -or $k.Key -eq 'RightArrow') { if ($i -lt $Lines.Count - 1) { $i++ } }
        elseif ($k.Key -eq 'Enter') { return $i }
        elseif ($k.Key -eq 'Escape') { return -1 }
        elseif ($k.Key -eq 'Q') { return -2 }
    }
}

function Save-Secim($Entries, $Targets, [string]$Ad) {
    $dir = Join-Path $KOK 'secimler'
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    $liste = @()
    foreach ($kk in @($Targets.Keys)) {
        if ($kk -lt $Entries.Count) { $liste += [pscustomobject]@{ pkg = $Entries[$kk].Pkg; hedef = [bool]$Targets[$kk] } }
    }
    if ($liste.Count -eq 0) { return $null }
    $dosya = Join-Path $dir ((($Ad -replace '[^\w\s-]+', '_').Trim()) + '.json')
    $liste | ConvertTo-Json -Depth 4 | Set-Content -LiteralPath $dosya -Encoding UTF8
    return $dosya
}

function Load-Secim($Entries, $Targets, [string]$Dosya) {
    $ham = Get-Content -LiteralPath $Dosya -Raw -Encoding UTF8 | ConvertFrom-Json
    $veri = @()
    foreach ($h in @($ham)) {
        if ($h -is [array]) { $veri += @($h) } else { $veri += $h }
    }
    $adet = 0
    foreach ($v in $veri) {
        for ($j = 0; $j -lt $Entries.Count; $j++) {
            if ($Entries[$j].Pkg -eq $v.pkg -and $Entries[$j].On -ne [bool]$v.hedef) { $Targets[$j] = [bool]$v.hedef; $adet++ }
        }
    }
    return $adet
}

function Read-CheckMenu {
    param($Entries, [string]$Title, [hashtable]$Targets = @{})
    $i = 0
    $filtre = ''
    $filtreModu = $false
    while ($true) {
        $gorunen = @()
        for ($j = 0; $j -lt $Entries.Count; $j++) {
            if (-not $filtre -or $Entries[$j].Label.IndexOf($filtre, [StringComparison]::OrdinalIgnoreCase) -ge 0) { $gorunen += $j }
        }
        if ($gorunen.Count -eq 0) { $i = 0 } elseif ($i -ge $gorunen.Count) { $i = $gorunen.Count - 1 }
        Clear-Host
        Write-Host $Title -ForegroundColor Cyan
        if ($filtre) { Write-Host ('Filtre: ' + $filtre) -ForegroundColor White }
        Write-Host 'Boşluk: değiştir, Sol/Sağ: sütun, Yukarı/Aşağı: gezin' -ForegroundColor DarkGray
        Write-Host 'A: reklam kapat, /: ara, S: kaydet, L: yükle, Enter: uygula, Esc: geri, Q: çık' -ForegroundColor DarkGray
        if ($filtreModu) { Write-Host 'ARAMA MODU: harf yaz, Backspace sil, Enter bitir, Esc temizle' -ForegroundColor Yellow }
        Write-Host ''
        $w = 120
        try { if ([Console]::WindowWidth -gt 0) { $w = [Console]::WindowWidth } } catch { }
        $colW = 38
        $cols = [Math]::Max(1, [Math]::Floor(($w - 1) / $colW))
        $rows = [Math]::Max(1, [int][Math]::Ceiling($gorunen.Count / $cols))
        if ($gorunen.Count -eq 0) { Write-Host '  (eşleşen paket yok)' -ForegroundColor DarkGray }
        for ($r = 0; $r -lt $rows; $r++) {
            for ($c = 0; $c -lt $cols; $c++) {
                $pos = $c * $rows + $r
                if ($pos -ge $gorunen.Count) { continue }
                $j = $gorunen[$pos]
                $cur = $Entries[$j].On
                $tgt = if ($Targets.ContainsKey($j)) { $Targets[$j] } else { $cur }
                $changed = ($tgt -ne $cur)
                $dur = if ($Entries[$j].PSObject.Properties['Durum']) { $Entries[$j].Durum } else { '' }
                $stateTxt = if ($changed) { $(if ($tgt) { '-> AÇIK' } else { '-> KAPALI' }) } elseif ($dur -eq 'kaldirildi') { 'KALDIRILDI' } else { $(if ($tgt) { 'AÇIK' } else { 'KAPALI' }) }
                $txt = (Kisalt $Entries[$j].Label 25).PadRight(25) + ' ' + $stateTxt
                $son = ($c -eq $cols - 1) -or (($pos + $rows) -ge $gorunen.Count)
                $pad = if ($son) { $txt } else { $txt.PadRight($colW) }
                if ($pos -eq $i -and $changed) { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Black -BackgroundColor Yellow }
                elseif ($pos -eq $i) { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Black -BackgroundColor White }
                elseif ($changed) { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Yellow }
                elseif ($dur -eq 'kaldirildi') { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Magenta }
                elseif ($tgt) { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Green }
                else { Write-Host (' ' + $pad) -NoNewline -ForegroundColor Red }
            }
            Write-Host ''
        }
        Write-Host ''
        if ($gorunen.Count -gt 0) {
            $sj = $gorunen[$i]
            if ($Entries[$sj].PSObject.Properties['Grup'] -and $Entries[$sj].Grup -eq 'reklam') { Write-Host 'REKLAM/TAKİP yazılımı' -ForegroundColor Magenta }
            if ($Entries[$sj].PSObject.Properties['Risk'] -and $Entries[$sj].Risk) { Write-Host ('DİKKAT: ' + $Entries[$sj].Risk) -ForegroundColor Red }
            if ($Entries[$sj].Not) { Write-Host ('Not: ' + $Entries[$sj].Not) -ForegroundColor DarkGray }
        }
        $k = Read-Tus
        if ($filtreModu) {
            if ($k.Key -eq 'Enter') { $filtreModu = $false }
            elseif ($k.Key -eq 'Escape') { $filtre = ''; $filtreModu = $false; $i = 0 }
            elseif ($k.Key -eq 'Backspace') { if ($filtre.Length -gt 0) { $filtre = $filtre.Substring(0, $filtre.Length - 1) } }
            elseif ([int]$k.KeyChar -ge 32) { $filtre += $k.KeyChar }
            continue
        }
        if ($k.Key -eq 'UpArrow') { if ($i -gt 0) { $i-- } }
        elseif ($k.Key -eq 'DownArrow') { if ($i -lt $gorunen.Count - 1) { $i++ } }
        elseif ($k.Key -eq 'LeftArrow') { if ($i -ge $rows) { $i -= $rows } }
        elseif ($k.Key -eq 'RightArrow') {
            if ($gorunen.Count -gt 0) {
                $col = [Math]::Floor($i / $rows)
                if ($col -lt ($cols - 1)) {
                    $hedef = $i + $rows
                    if ($hedef -ge $gorunen.Count) { $hedef = $gorunen.Count - 1 }
                    $i = $hedef
                }
            }
        }
        elseif ($k.KeyChar -eq '/') { $filtreModu = $true }
        elseif ($k.Key -eq 'A') {
            for ($j = 0; $j -lt $Entries.Count; $j++) {
                if (-not ($Entries[$j].PSObject.Properties['Grup'] -and $Entries[$j].Grup -eq 'reklam')) { continue }
                if ($Entries[$j].On) { $Targets[$j] = $false }
                elseif ($Targets.ContainsKey($j)) { $Targets.Remove($j) }
            }
        }
        elseif ($k.Key -eq 'S') {
            $ad = Read-Host 'Seçim adı (boş = iptal)'
            if ($ad) {
                $ds = Save-Secim $Entries $Targets $ad
                if ($ds) { Write-Host "Seçim kaydedildi: $ds" -ForegroundColor Green; Start-Sleep -Seconds 2 }
                else { Write-Host 'Kaydedilecek işaret yok (önce Boşluk/A ile işaretle).' -ForegroundColor Yellow; Start-Sleep -Seconds 2 }
            }
        }
        elseif ($k.Key -eq 'L') {
            $dir = Join-Path $KOK 'secimler'
            $dosyalar = @()
            if (Test-Path -LiteralPath $dir) { $dosyalar = @(Get-ChildItem -LiteralPath $dir -Filter *.json | Sort-Object Name) }
            if ($dosyalar.Count -eq 0) { Write-Host 'Kayıtlı seçim yok.' -ForegroundColor Yellow; Start-Sleep -Seconds 2 }
            else {
                $sec = Read-ArrowMenu -Lines @($dosyalar | ForEach-Object { $_.BaseName }) -Title 'Yüklenecek seçim'
                if ($sec -eq -2) { return 'QUIT' }
                if ($sec -ge 0) {
                    $adet = Load-Secim $Entries $Targets $dosyalar[$sec].FullName
                    Write-Host "$adet paket işaretlendi (Enter ile uygula)." -ForegroundColor Green; Start-Sleep -Seconds 2
                }
            }
        }
        elseif ($k.Key -eq 'Spacebar' -or $k.KeyChar -eq ' ') {
            if ($gorunen.Count -gt 0) {
                $j = $gorunen[$i]
                $cur = $Entries[$j].On
                if ($Targets.ContainsKey($j) -and $Targets[$j] -ne $cur) { $Targets.Remove($j) } else { $Targets[$j] = -not $cur }
            }
        }
        elseif ($k.Key -eq 'Enter') { return 'APPLY' }
        elseif ($k.Key -eq 'Escape') {
            if ($filtre) { $filtre = ''; $i = 0 } else { return 'BACK' }
        }
        elseif ($k.Key -eq 'Q') { return 'QUIT' }
    }
}

function Read-Confirm {
    param([string]$Question)
    $r = Read-ArrowMenu -Lines @('Evet', 'Hayir') -Title $Question -Hint 'Sol/Sağ/Yukarı/Aşağı: sec, Enter: onayla, Esc: iptal'
    return ($r -eq 0)
}


function Sh([string]$Cmd) { & adb -s $SERIAL shell $Cmd 2>$null }
function ShOut([string]$Cmd) { (& adb -s $SERIAL shell $Cmd 2>$null) -join "`n" }
function Invoke-Adb([string]$Cmd) {
    $out = @(& adb -s $SERIAL shell $Cmd 2>&1)
    $code = $LASTEXITCODE
    $text = (($out | ForEach-Object { $_.ToString() }) -join "`n").Trim()
    $bad = ($code -ne 0) -or ($text -match 'Error|Exception|Failure|Unknown package|does not exist|not found|denied')
    if ($bad -and -not $text) { $text = 'adb hata dondurdu' }
    return [pscustomobject]@{ Ok = (-not $bad); Text = $text }
}
function Test-Device { ((& adb -s $SERIAL get-state 2>$null) -join '').Trim() -eq 'device' }

function Get-YedekDir {
    $marka = (ShOut 'getprop ro.product.manufacturer').Trim()
    if (-not $marka) { $marka = 'Bilinmeyen' }
    $marka = $marka.Substring(0, 1).ToUpperInvariant() + $marka.Substring(1).ToLowerInvariant()
    $model = (ShOut 'getprop ro.product.model').Trim()
    $sn = (ShOut 'getprop ro.serialno').Trim()
    if (-not $sn) { $sn = $SERIAL }
    $dir = Join-Path (Join-Path (Join-Path $KOK 'yedek') $marka) (("${sn}_$model") -replace '[^A-Za-z0-9_-]+', '_')
    if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
    return [pscustomobject]@{ Dir = $dir; Marka = $marka; Model = $model; Sn = $sn }
}

function Yedekle([string]$Etiket) {
    $ci = Get-YedekDir
    $devn = (ShOut 'getprop ro.product.device').Trim()
    $ts = Get-Date -Format 'yyyy-MM-dd_HH-mm-ss'
    $ad = ($Etiket -replace '[^A-Za-z0-9]+', '_')
    $dosya = Join-Path $ci.Dir "${ad}_$ts.txt"
    $satirlar = @()
    $satirlar += "GSMTuner yedek - $Etiket - $(Get-Date -Format 'yyyy-MM-dd HH:mm:ss')"
    $satirlar += "Marka: $($ci.Marka)"
    $satirlar += "Model: $($ci.Model)"
    $satirlar += "Device: $devn"
    $satirlar += "Seri No (SN): $($ci.Sn)"
    $satirlar += "ADB baglantisi: $SERIAL"
    $satirlar += "Android: $(ShOut 'getprop ro.build.version.release')"
    $imei = ''
    $kaynaklar = @()
    $kaynaklar += ((& adb -s $SERIAL shell "dumpsys iphonesubinfo 2>/dev/null" 2>$null) -join ' ')
    $kaynaklar += ((& adb -s $SERIAL shell "service call iphonesubinfo 1" 2>$null) -join ' ')
    $kaynaklar += ((& adb -s $SERIAL shell "getprop 2>/dev/null | grep -i imei" 2>$null) -join ' ')
    foreach ($kk in $kaynaklar) {
        if ($kk -match '(?<!\d)(\d{15})(?!\d)' -and $Matches[1] -notmatch '^0+$') { $imei = $Matches[1]; break }
    }
    if (-not $imei) {
        $imeiDosya = Join-Path $ci.Dir 'imei.txt'
        if (Test-Path -LiteralPath $imeiDosya) { $imei = (Get-Content -LiteralPath $imeiDosya -Raw -Encoding UTF8).Trim() + ' [elle kayitli]' }
        else { $imei = 'okunamadi (sistem kisitlamasi; ana menuden "IMEI kaydet (elle)")' }
    }
    $satirlar += "IMEI: $imei"
    $satirlar += "Android ID: $((ShOut 'settings get secure android_id').Trim())"
    $satirlar += "wm size: $((ShOut 'wm size') -replace "`n", ' | ')"
    $satirlar += "wm density: $((ShOut 'wm density') -replace "`n", ' | ')"
    $satirlar += "font_scale: $(Get-FontScale)"
    $satirlar += '--- pm list packages -e --user 0 ---'
    $satirlar += @(& adb -s $SERIAL shell pm list packages -e --user 0 2>$null)
    $satirlar += '--- pm list packages -d --user 0 ---'
    $satirlar += @(& adb -s $SERIAL shell pm list packages -d --user 0 2>$null)
    $satirlar += '--- pm list packages -u --user 0 ---'
    $satirlar += @(& adb -s $SERIAL shell pm list packages -u --user 0 2>$null)
    $satirlar | Set-Content -LiteralPath $dosya -Encoding UTF8
    Write-Host "Yedek alındı: $dosya" -ForegroundColor DarkGray
}
function Get-PkgLists {
    $en = @(& adb -s $SERIAL shell pm list packages -e --user 0 2>$null)
    $dis = @(& adb -s $SERIAL shell pm list packages -d --user 0 2>$null)
    $un = @(& adb -s $SERIAL shell pm list packages -u --user 0 2>$null)
    return @{ Enabled = $en; Disabled = $dis; Uninstalled = $un }
}

function Get-Fiziksel {
    $o = ShOut 'wm size'
    $size = if ($o -match 'Physical size: (\d+x\d+)') { $Matches[1] } else { '' }
    $d = ShOut 'wm density'
    $dpi = if ($d -match 'Physical density: (\d+)') { $Matches[1] } else { '' }
    return [pscustomobject]@{ Size = $size; Dpi = $dpi }
}

function New-ResModes([string]$Size, [string]$Dpi) {
    if ($Size -notmatch '^(\d+)x(\d+)$' -or -not $Dpi) { return @() }
    $w = [int]$Matches[1]; $h = [int]$Matches[2]; $d = [int]$Dpi
    $modes = @()
    foreach ($sc in @(1.0, 0.75, 0.5)) {
        $w2 = [int]([Math]::Round($w * $sc / 2) * 2)
        $h2 = [int]([Math]::Round($h * $sc / 2) * 2)
        $d2 = [int][Math]::Round($d * $sc)
        $ad = if ($sc -eq 1.0) { 'Native' } elseif ($w2 -ge 1080) { 'FHD+' } elseif ($w2 -ge 720) { 'HD+' } else { 'SD' }
        $modes += [pscustomobject]@{ Label = ('{0} {1}x{2} ({3} dpi)' -f $ad, $w2, $h2, $d2); Size = "${w2}x${h2}"; Dpi = "$d2" }
    }
    return $modes
}

function Get-ResIndex {
    $o = ShOut 'wm size'
    $sz = if ($o -match 'Override size: (\d+x\d+)') { $Matches[1] } elseif ($o -match 'Physical size: (\d+x\d+)') { $Matches[1] } else { '' }
    for ($m = 0; $m -lt $RES_MODES.Count; $m++) { if ($RES_MODES[$m].Size -eq $sz) { return $m } }
    return -1
}

function Get-FontScale { (ShOut 'settings get system font_scale').Trim() }

function Get-MainLines {
    $lists = Get-PkgLists
    $var = 0; $kap = 0
    foreach ($p in $PKG_INFO) {
        $d = Get-PkgDurum $lists $p.Pkg
        if ($d -eq '-') { continue }
        $var++
        if ($d -in @('kapalı', 'kaldirildi')) { $kap++ }
    }
    $pkgTxt = if ($var -eq 0) { '-' } elseif ($kap -eq $var) { 'KAPALI' } elseif ($kap -eq 0) { 'AÇIK' } else { "KARMA ($kap/$var)" }
    $ek = Get-EkranDeger
    $resTxt = if ($ek.Size) { "$($ek.Size) @ $($ek.Dpi)" } else { '?' }
    $font = Get-FontScale
    $aod = (Get-PkgDurum $lists 'com.samsung.android.app.aodservice').ToUpper()
    $dr = (Get-PkgDurum $lists 'com.samsung.android.app.dressroom').ToUpper()
    return @(
        "Gereksiz paketler ($var)          $pkgTxt",
        "Ekran çözünürlüğü               $resTxt",
        "Yazı tipi boyutu               $font",
        "Always On Display (AOD)        $aod",
        "Dressroom (tema servisi)        $dr",
        "Cihaz profilleri               (modele göre)",
        "IMEI kaydet (elle)",
        "Yeniden başlat"
    )
}

# --- Cihaz profilleri (cihaz_veritabani.json) ---
function Format-Profil($p) {
    $t = @()
    if ($p.size) { $t += "$($p.size)" }
    if ($p.dpi) { $t += "dpi $($p.dpi)" }
    if ($p.font) { $t += "yazı $($p.font)" }
    if ($null -ne $p.aod) { if ($p.aod) { $t += 'AOD açık' } else { $t += 'AOD kapalı' } }
    if ($null -ne $p.dressroom) { if ($p.dressroom) { $t += 'Dress açık' } else { $t += 'Dress kapalı' } }
    return ($t -join ', ')
}

function Get-PkgDurum($lists, [string]$Pkg) {
    if ($lists.Enabled -contains "package:$Pkg") { return 'açık' }
    if ($lists.Disabled -contains "package:$Pkg") { return 'kapalı' }
    if ($lists.Uninstalled -contains "package:$Pkg") { return 'kaldirildi' }
    return '-'
}

function Get-Durum {
    $o = ShOut 'wm size'
    $phys = if ($o -match 'Physical size: (\d+x\d+)') { $Matches[1] } else { '?' }
    $size = if ($o -match 'Override size: (\d+x\d+)') { $Matches[1] } elseif ($o -match 'Physical size: (\d+x\d+)') { $Matches[1] } else { '?' }
    $d = ShOut 'wm density'
    $pdpi = if ($d -match 'Physical density: (\d+)') { $Matches[1] } else { '?' }
    $dpi = if ($d -match 'Override density: (\d+)') { $Matches[1] } elseif ($d -match 'Physical density: (\d+)') { $Matches[1] } else { '?' }
    $lists = Get-PkgLists
    return [pscustomobject]@{
        Phys = "$phys @ $pdpi"; Size = $size; Dpi = $dpi; Font = (Get-FontScale)
        Aod = (Get-PkgDurum $lists 'com.samsung.android.app.aodservice')
        Dress = (Get-PkgDurum $lists 'com.samsung.android.app.dressroom')
    }
}

function Get-EkranDeger {
    $o = ShOut 'wm size'
    $size = if ($o -match 'Override size: (\d+x\d+)') { $Matches[1] } elseif ($o -match 'Physical size: (\d+x\d+)') { $Matches[1] } else { '' }
    $d = ShOut 'wm density'
    $dpi = if ($d -match 'Override density: (\d+)') { $Matches[1] } elseif ($d -match 'Physical density: (\d+)') { $Matches[1] } else { '' }
    return [pscustomobject]@{ Size = $size; Dpi = $dpi }
}

function Get-Kimlik {
    $model = (ShOut 'getprop ro.product.model').Trim()
    $dev = (ShOut 'getprop ro.product.device').Trim()
    $bilgi = Get-CihazBilgi $SERIAL
    return [pscustomobject]@{ Model = $model; Device = $dev; Physical = $bilgi.Phys; Baseband = $bilgi.Baseband; Bootloader = $bilgi.Boot; Vendor = $bilgi.Vendor; Sn = $bilgi.Sn; Anahtar = "$dev|$model|$($bilgi.Phys)" }
}

function Read-DB {
    $bos = [pscustomobject]@{ cihazlar = @(); baglar = @() }
    if (-not (Test-Path -LiteralPath $DB_PATH)) { return $bos }
    $raw = Get-Content -LiteralPath $DB_PATH -Raw -Encoding UTF8
    if (-not $raw -or -not $raw.Trim()) { return $bos }
    try { $db = $raw | ConvertFrom-Json } catch { return $bos }
    if (-not $db) { return $bos }
    foreach ($n in @('cihazlar', 'baglar')) {
        if (-not $db.PSObject.Properties[$n]) { $db | Add-Member -NotePropertyName $n -NotePropertyValue @() }
        $db.$n = @($db.$n)
    }
    return $db
}

function Save-DB($db) {
    $dir = Join-Path $KOK 'yedek'
    if (Test-Path -LiteralPath $DB_PATH) {
        if (-not (Test-Path -LiteralPath $dir)) { New-Item -ItemType Directory -Path $dir -Force | Out-Null }
        Copy-Item -LiteralPath $DB_PATH -Destination (Join-Path $dir 'cihaz_veritabani_onceki.json') -Force
    }
    $db | ConvertTo-Json -Depth 10 | Set-Content -LiteralPath $DB_PATH -Encoding UTF8
}

function Find-CihazEntry($db, $kim) {
    foreach ($b in @($db.baglar)) {
        if ($b.anahtar -eq $kim.Anahtar) {
            $m = @($db.cihazlar | Where-Object { $_.id -eq $b.cihazId })
            if ($m.Count -eq 1) { return $m[0] }
        }
    }
    if ($kim.PSObject.Properties['Sn'] -and $kim.Sn) {
        $m = @($db.cihazlar | Where-Object { @($_.seriler) -contains $kim.Sn })
        if ($m.Count -eq 1) { return $m[0] }
    }
    if ($kim.PSObject.Properties['Vendor'] -and $kim.Vendor) {
        foreach ($c in @($db.cihazlar)) {
            foreach ($v in @($c.vendorlar)) {
                if ($v -and ($kim.Vendor -match ('/' + [regex]::Escape($v) + '[/:]'))) { return $c }
            }
        }
    }
    $m = @($db.cihazlar | Where-Object { @($_.cihazlar) -contains $kim.Device })
    if ($m.Count -eq 1) { return $m[0] }
    $m = @($db.cihazlar | Where-Object { @($_.modeller) -contains $kim.Model })
    if ($m.Count -eq 1) { return $m[0] }
    $kodTxt = ''
    if ($kim.PSObject.Properties['Baseband']) { $kodTxt += " $($kim.Baseband)" }
    if ($kim.PSObject.Properties['Bootloader']) { $kodTxt += " $($kim.Bootloader)" }
    if ($kodTxt.Trim()) {
        foreach ($c in @($db.cihazlar)) {
            foreach ($k in @($c.kodlar)) {
                if ($k -and ($kodTxt -match [regex]::Escape($k))) { return $c }
            }
        }
    }
    if ($kim.Physical) {
        $m = @($db.cihazlar | Where-Object { $_.fiziksel -eq $kim.Physical })
        if ($m.Count -eq 1) { return $m[0] }
    }
    return $null
}

function Apply-Profil($p) {
    $hata = @()
    $lists = Get-PkgLists
    if ($p.size) { $r = Invoke-Adb "wm size $($p.size)"; if (-not $r.Ok) { $hata += "size: $($r.Text)" } }
    if ($p.dpi) { $r = Invoke-Adb "wm density $($p.dpi)"; if (-not $r.Ok) { $hata += "dpi: $($r.Text)" } }
    if ($p.font) { $r = Invoke-Adb "settings put system font_scale $($p.font)"; if (-not $r.Ok) { $hata += "font: $($r.Text)" } }
    $aodVar = Get-PkgDurum $lists 'com.samsung.android.app.aodservice'
    if ($null -ne $p.aod -and $aodVar -notin @('-', 'kaldirildi')) {
        if ($p.aod) { $r = Invoke-Adb 'pm enable com.samsung.android.app.aodservice' }
        else { $r = Invoke-Adb 'pm disable-user --user 0 com.samsung.android.app.aodservice' }
        if (-not $r.Ok) { $hata += "AOD: $($r.Text)" }
    }
    $drVar = Get-PkgDurum $lists 'com.samsung.android.app.dressroom'
    if ($null -ne $p.dressroom -and $drVar -notin @('-', 'kaldirildi')) {
        if ($p.dressroom) { $r = Invoke-Adb 'pm enable com.samsung.android.app.dressroom' }
        else { $r = Invoke-Adb 'pm disable-user --user 0 com.samsung.android.app.dressroom' }
        if (-not $r.Ok) { $hata += "Dressroom: $($r.Text)" }
    }
    return $hata
}

function New-ProfilFromDevice($ad) {
    $ek = Get-EkranDeger
    $lists = Get-PkgLists
    $aod = Get-PkgDurum $lists 'com.samsung.android.app.aodservice'
    $dr = Get-PkgDurum $lists 'com.samsung.android.app.dressroom'
    return [pscustomobject]@{
        ad = $ad; size = $ek.Size; dpi = $ek.Dpi; font = (Get-FontScale)
        aod = $(if ($aod -in @('-', 'kaldirildi')) { $null } else { $aod -eq 'açık' })
        dressroom = $(if ($dr -in @('-', 'kaldirildi')) { $null } else { $dr -eq 'açık' })
    }
}

function Add-ProfilToDB($db, $e, $kim, $prof) {
    if (-not $e) {
        $e = [pscustomobject]@{
            id = $kim.Device; ad = $kim.Model; modeller = @($kim.Model)
            cihazlar = @($kim.Device); fiziksel = $kim.Physical; profiller = @()
        }
        $db.cihazlar = @($db.cihazlar) + $e
    }
    if (-not $e.PSObject.Properties['profiller']) { $e | Add-Member -NotePropertyName profiller -NotePropertyValue @() }
    $e.profiller = @($e.profiller) + $prof
    Save-DB $db
    return $e
}

function Show-Profiller {
    $db = Read-DB
    $kim = Get-Kimlik
    $e = Find-CihazEntry $db $kim
    $d = Get-Durum
    while ($true) {
        $prof = @()
        if ($e) { $prof = @($e.profiller) }
        $t = @()
        if ($e) { $t += "Cihaz profilleri - $($e.ad) ($($e.id))" } else { $t += 'Cihaz profilleri - model eşleşmedi' }
        $t += "Kimlik: $($kim.Device) / $($kim.Model)"
        $t += "Orijinal (fiziksel): $($d.Phys)"
        $t += "Mevcut: $($d.Size) @ $($d.Dpi), yazı $($d.Font), AOD $($d.Aod), Dress $($d.Dress)"
        $lines = @()
        foreach ($p in $prof) {
            $mark = ''
            if ($p.size -eq $d.Size -and $p.dpi -eq $d.Dpi -and $p.font -eq $d.Font) { $mark = '  <= mevcut' }
            $lines += ("$($p.ad)".PadRight(16) + (Format-Profil $p) + $mark)
        }
        $actions = @('YEDEK', 'YENI')
        $lines += 'Yedek al (mevcut değerleri kaydet)'
        $lines += 'Yeni profil kaydet (isim sor)'
        if (-not $e) {
            $actions += 'ESLESTIR'
            $lines += 'Bu cihazı mevcut bir modelle eşleştir'
        }
        $r = Read-ArrowMenu -Lines $lines -Title ($t -join "`n")
        if ($r -eq -2) { exit 0 }
        if ($r -lt 0) { return }
        if ($r -lt $prof.Count) {
            $p = $prof[$r]
            $q = "Uygula: $(Format-Profil $p) | Mevcut: $($d.Size) @ $($d.Dpi), yazı $($d.Font) | Devam?"
            if (Read-Confirm $q) {
                Yedekle "profil_$($p.ad)"
                $hata = @(Apply-Profil $p)
                if ($hata.Count -eq 0) { Write-Host 'Profil uygulandi.' -ForegroundColor Green }
                else { foreach ($h in $hata) { Write-Host "  [HATA] $h" -ForegroundColor Red } }
                $d = Get-Durum
                Start-Sleep -Seconds 2
            }
        }
        else {
            $act = $actions[$r - $prof.Count]
            if ($act -eq 'YEDEK') {
                $ad = 'Yedek ' + (Get-Date -Format 'yyyy-MM-dd HH-mm')
                $e = Add-ProfilToDB $db $e $kim (New-ProfilFromDevice $ad)
                $d = Get-Durum
                Write-Host "Yedek kaydedildi: $ad" -ForegroundColor Green
                Start-Sleep -Seconds 2
            }
            elseif ($act -eq 'YENI') {
                $ad = Read-Host 'Profil adı (örnek: Fabrika, Hızlı)'
                if (-not $ad) { continue }
                $yeni = New-ProfilFromDevice $ad
                $e = Add-ProfilToDB $db $e $kim $yeni
                $d = Get-Durum
                Write-Host "Profil kaydedildi: $ad ($(Format-Profil $yeni))" -ForegroundColor Green
                Start-Sleep -Seconds 2
            }
            else {
                $adaylar = @($db.cihazlar | ForEach-Object { "$($_.ad) ($($_.id)) - $($_.fiziksel) - " + ((@($_.profiller) | ForEach-Object { $_.ad }) -join ', ') })
                $sec = Read-ArrowMenu -Lines $adaylar -Title 'Bu cihaz hangi model? (fiziksel çözünürlük ve profiller listelenir)'
                if ($sec -eq -2) { exit 0 }
                if ($sec -lt 0) { continue }
                $hedef = @($db.cihazlar)[$sec]
                $kalan = @(@($db.baglar) | Where-Object { $_.anahtar -ne $kim.Anahtar })
                $db.baglar = $kalan + [pscustomobject]@{ anahtar = $kim.Anahtar; cihazId = $hedef.id }
                Save-DB $db
                $e = $hedef
            }
        }
    }
}

function Connect-YeniCihaz {
    Write-Host ''
    Write-Host 'Kablosuz eşleştirme: telefonda "Cihazla eşleştir (eşleştirme koduyla)" ekranı açık olmalı.' -ForegroundColor DarkGray
    for ($tur = 0; $tur -lt 2; $tur++) {
        $svc = @((& adb mdns services 2>$null) | ForEach-Object { $_.ToString() })
        $pair = @()
        foreach ($s in $svc) {
            if ($s -match '_adb-tls-pairing\._tcp\s+(\d{1,3}(?:\.\d{1,3}){3}):(\d+)') {
                $pair += [pscustomobject]@{ Ip = $Matches[1]; Port = $Matches[2] }
            }
        }
        if ($pair.Count -gt 0) {
            $sec = $pair[0]
            if ($pair.Count -gt 1) {
                $idx = Read-ArrowMenu -Lines @($pair | ForEach-Object { "$($_.Ip):$($_.Port)" }) -Title 'Eşleştirilecek cihaz'
                if ($idx -lt 0) { return }
                $sec = $pair[$idx]
            } else {
                Write-Host "Bulunan cihaz: $($sec.Ip):$($sec.Port)" -ForegroundColor Cyan
            }
            $code = Read-Host 'Telefondaki 6 haneli eşleştirme kodunu gir'
            if (-not $code) { return }
            $out = @((& adb pair "$($sec.Ip):$($sec.Port)" $code 2>&1) | ForEach-Object { $_.ToString() })
            $out | ForEach-Object { Write-Host ('  ' + $_) -ForegroundColor DarkGray }
            if (($out -join "`n") -notmatch 'Successfully paired') {
                Write-Host 'Eşleştirme başarısız (kod yanlış olabilir veya ekrandaki kod yenilenmiş olabilir).' -ForegroundColor Red
                Start-Sleep -Seconds 2
                return
            }
            Start-Sleep -Milliseconds 800
            $svc = @((& adb mdns services 2>$null) | ForEach-Object { $_.ToString() })
            $con = $null
            foreach ($s in $svc) {
                if ($s -match '_adb-tls-connect\._tcp\s+(\d{1,3}(?:\.\d{1,3}){3}):(\d+)' -and $Matches[1] -eq $sec.Ip) { $con = "$($Matches[1]):$($Matches[2])"; break }
            }
            if (-not $con) { $con = Read-Host "Bağlantı portu bulunamadı. Telefondaki kablosuz hata ayıklama ekranındaki IP:port (IP $($sec.Ip))" }
            if ($con) {
                $co = @((& adb connect $con 2>&1) | ForEach-Object { $_.ToString() })
                $co | ForEach-Object { Write-Host ('  ' + $_) -ForegroundColor DarkGray }
            }
            Start-Sleep -Seconds 1
            return
        }
        # Eşleştirme ekranı yok: belki daha önce eşleşmiştir - doğrudan bağlanmayı dene
        $bagli = @((& adb devices 2>$null) | ForEach-Object { ($_.ToString() -split '\s+')[0] })
        $bagliIps = @($bagli | Where-Object { $_ -match '^(\d{1,3}(?:\.\d{1,3}){3})' } | ForEach-Object { ([regex]::Match($_, '^\d{1,3}(?:\.\d{1,3}){3}')).Value })
        $basarili = $false
        foreach ($s in $svc) {
            if ($s -match '_adb-tls-connect\._tcp\s+(\d{1,3}(?:\.\d{1,3}){3}):(\d+)') {
                $ip = $Matches[1]; $ep = "$($Matches[1]):$($Matches[2])"
                if ($bagliIps -contains $ip) { continue }
                $co = @((& adb connect $ep 2>&1) | ForEach-Object { $_.ToString() })
                $co | ForEach-Object { Write-Host ('  ' + $_) -ForegroundColor DarkGray }
                if (($co -join ' ') -match 'connected to') { $basarili = $true }
            }
        }
        if ($basarili) { return }
        if ($tur -eq 0) {
            Write-Host 'Bağlantı kurulamadı - telefon büyük olasılıkla henüz eşleşmemiş.' -ForegroundColor Yellow
            $r = Read-Host 'Telefonda "Cihazla eşleştir" ekranını aç, sonra Enter (çıkmak için Q)'
            if ($r -match '^[Qq]$') { return }
            Start-Sleep -Seconds 2
        }
    }
    Write-Host 'Eşleştirme servisi bulunamadı.' -ForegroundColor Yellow
    Write-Host 'Telefonda "Cihazla eşleştir" ekranı açık mı? Aynı Wi-Fi ağında mısınız?' -ForegroundColor DarkGray
    Start-Sleep -Seconds 2
}

$SON_TARAMA = [datetime]::MinValue

function Connect-AgCihazlari {
    param([switch]$Zorla)
    # En fazla 15 saniyede bir taranir (her tus basiminda adb cagirmamak icin)
    if (-not $Zorla -and ((Get-Date) - $script:SON_TARAMA).TotalSeconds -lt 15) { return }
    $script:SON_TARAMA = Get-Date
    # mDNS'te duyurulan _adb._tcp servislerine otomatik baglan (canli olanlar listelenir)
    $bagli = @((& adb devices 2>$null) | ForEach-Object { ($_.ToString() -split '\s+')[0] })
    $svc = @((& adb mdns services 2>$null) | ForEach-Object { $_.ToString() })
    foreach ($s in $svc) {
        if ($s -match '_adb\._tcp\s+(\d{1,3}(?:\.\d{1,3}){3}):(\d+)') {
            $ep = "$($Matches[1]):$($Matches[2])"
            if ($bagli -notcontains $ep) { & adb connect $ep 2>$null | Out-Null }
        }
    }
}

function Select-Cihaz([switch]$Listele) {
    Connect-AgCihazlari
    while ($true) {
        $devList = Get-Devices
        if ($devList.Count -eq 1 -and -not $Listele) { return $devList[0] }
        if ([Console]::IsInputRedirected) {
            if ($devList.Count -eq 0) {
                Write-Host 'Bağlı cihaz bulunamadı.' -ForegroundColor Yellow
                & adb devices -l | Out-Host
                return $null
            }
            for ($j = 0; $j -lt $devList.Count; $j++) {
                Write-Host ("  [{0}] {1}" -f ($j + 1), $devList[$j].Ozet)
            }
            Write-Host 'Cihaz numarası'
            $n = $TEST_GIRDI
            $num = 0
            if ([int]::TryParse($n, [ref]$num) -and $num -ge 1 -and $num -le $devList.Count) { return $devList[$num - 1] }
            return $null
        }
        if ($devList.Count -eq 0) {
            Write-Host 'Bağlı cihaz bulunamadı.' -ForegroundColor Yellow
            Write-Host 'İpucu: cihaz "unauthorized" ise telefondaki USB izin penceresini onaylayın.' -ForegroundColor DarkGray
        }
        $lines = @($devList | ForEach-Object { $_.Ozet }) + 'Yeni cihaz bağla (kablosuz eşleştirme)'
        $sec = Read-ArrowMenu -Lines $lines -Title 'Hedef cihazı seçin (Wi-Fi: IP küçükten büyüğe, sonra USB)' -Hint 'Yukarı/Aşağı: gezin, Enter: sec, Esc/Q: çık'
        if ($sec -eq -2) { exit 0 }
        if ($sec -lt 0) {
            if ($devList.Count -gt 0) { Write-Host 'İptal edildi.' }
            return $null
        }
        if ($sec -lt $devList.Count) { return $devList[$sec] }
        Connect-YeniCihaz
    }
}

$dev = Select-Cihaz
if (-not $dev) { exit 1 }
$SERIAL = $dev.Serial

# Çözünürlük modları cihaz seçilince fiziksel ekrandan üretilir (ana menü döngüsünde)
$FIZ = $null
$FIZ_serial = ''

# --- Etkilesimsiz mod (test): sadece durumu goster ---
if ([Console]::IsInputRedirected) {
    Write-Host "Cihaz: $SERIAL"
    $lines = Get-MainLines
    for ($j = 0; $j -lt $lines.Count; $j++) { Write-Host ("  [{0}] {1}" -f ($j + 1), $lines[$j]) }
    exit 0
}

# --- Ana menu ---
$sel = 0
$pkgPending = @{}
while ($true) {
    Connect-AgCihazlari
    if (-not (Test-Device)) {
        Connect-AgCihazlari -Zorla
        if (Test-Device) { continue }
        Clear-Host
        Write-Host "Cihaz bağlantısı yok: $SERIAL" -ForegroundColor Red
        Write-Host 'Kabloyu kontrol edin. Baglaninca Enter, cihaz seçimi icin Esc, çıkmak icin Q.' -ForegroundColor DarkGray
        $k = Read-Tus
        if ($k.Key -eq 'Q') { exit 1 }
        if ($k.Key -eq 'Escape') {
            $dev = Select-Cihaz -Listele
            if (-not $dev) { exit 1 }
            if ($dev.Serial -ne $SERIAL) { $sel = 0; $pkgPending = @{} }
            $SERIAL = $dev.Serial
        }
        continue
    }
    $lines = Get-MainLines
    if ($FIZ_serial -ne $SERIAL) {
        $FIZ = Get-Fiziksel
        $RES_MODES = @(New-ResModes $FIZ.Size $FIZ.Dpi)
        $FIZ_serial = $SERIAL
    }
    $ustBilgi = "GSMTuner - Cihaz: $SERIAL"
    if ($dev) { $ustBilgi += "`n$($dev.OrjTxt)   $($dev.PortTxt)   $($dev.SnTxt)" }
    $ek = Get-EkranDeger
    $ustBilgi += "`nEkran: $($ek.Size) @ $($ek.Dpi)   Yazı: $(Get-FontScale)"
    $altBilgi = if ($FIZ -and $FIZ.Size) { "Orijinal (donanım) ayarlar: $($FIZ.Size) @ $($FIZ.Dpi)" } else { '' }
    $r = Read-ArrowMenu -Lines $lines -Title $ustBilgi -Footer $altBilgi -Start $sel -Hint 'Yukarı/Aşağı: gezin, Enter: sec, Esc: cihaz seçimi, Q: çık'
    if ($r -eq -2) { exit 0 }
    if ($r -eq -1) {
        $dev = Select-Cihaz -Listele
        if (-not $dev) { exit 1 }
        if ($dev.Serial -ne $SERIAL) { $sel = 0; $pkgPending = @{} }
        $SERIAL = $dev.Serial
        continue
    }
    $sel = $r
    switch ($r) {
        0 {
            $lists = Get-PkgLists
            $entries = @()
            $reklam = @(); $diger = @()
            foreach ($p in $PKG_INFO) {
                if ((Get-PkgDurum $lists $p.Pkg) -eq '-') { continue }
                $etiket = $p.Label
                if ($p.Grup -eq 'reklam') { $etiket = '(!) ' + $etiket }
                $ent = [pscustomobject]@{ Label = $etiket; Pkg = $p.Pkg; Not = $p.Not; Risk = $(if ($p.PSObject.Properties['Risk']) { $p.Risk } else { '' }); Grup = $p.Grup; Durum = (Get-PkgDurum $lists $p.Pkg); On = ($lists.Enabled -contains "package:$($p.Pkg)") }
                if ($p.Grup -eq 'reklam') { $reklam += $ent } else { $diger += $ent }
            }
            $entries = @($reklam + $diger)
            if ($entries.Count -eq 0) {
                Write-Host 'Bu cihazda listedeki paketlerin hiçbiri yok.' -ForegroundColor Yellow
                Start-Sleep -Seconds 2
            } else {
                $act = Read-CheckMenu -Entries $entries -Title 'Gereksiz paketler - AÇIK olanlar çalışır (! = reklam/takip)' -Targets $pkgPending
                if ($act -eq 'QUIT') { exit 0 }
                if ($act -eq 'APPLY') {
                    $plan = @()
                    foreach ($k in @($pkgPending.Keys | Sort-Object)) {
                        if ($k -ge $entries.Count) { continue }
                        $e = $entries[$k]
                        if ($pkgPending[$k] -eq $e.On) { continue }
                        $plan += [pscustomobject]@{ E = $e; Yeni = [bool]$pkgPending[$k] }
                    }
                    if ($plan.Count -eq 0) {
                        $pkgPending.Clear()
                    } else {
                        $ozet = @($plan | ForEach-Object { $_.E.Label + $(if ($_.Yeni) { ' -> AÇIK' } else { ' -> KAPALI' }) + $(if ($_.E.Risk) { ' [DİKKAT]' } else { '' }) })
                        if ($ozet.Count -gt 5) { $ozet = @($ozet[0..4]) + "... (+$($plan.Count - 5) paket daha)" }
                        if (Read-Confirm ("Uygulanacak: " + ($ozet -join ', ') + " | Onaylıyor musun?")) {
                            Yedekle 'paket_degisikligi'
                            $ok = 0; $fail = 0; $basarisiz = @()
                            foreach ($pl in $plan) {
                                if ($pl.Yeni) {
                                    if ($pl.E.Durum -eq 'kaldirildi') { $res = Invoke-Adb "cmd package install-existing $($pl.E.Pkg)" }
                                    else { $res = Invoke-Adb "pm enable $($pl.E.Pkg)" }
                                }
                                else { $res = Invoke-Adb "pm disable-user --user 0 $($pl.E.Pkg)" }
                                if ($res.Ok) { $ok++ }
                                else {
                                    $fail++
                                    if (-not $pl.Yeni) { $basarisiz += $pl.E }
                                    Write-Host "  [HATA] $($pl.E.Label): $($res.Text)" -ForegroundColor Red
                                }
                            }
                            if ($ok -gt 0) { Write-Host "$ok paket değiştirildi." -ForegroundColor Green }
                            if ($fail -gt 0) { Write-Host "$fail paket değiştirilemedi (root gerekebilir)." -ForegroundColor Red }
                            if ($basarisiz.Count -gt 0) {
                                if (Read-Confirm ("$($basarisiz.Count) paket sistem koruması yüzünden kapatılamadı. 'Kullanıcı için kaldır' (uninstall --user 0) denensin mi? Menüden AÇIK yaparak geri yüklenebilir, fabrika ayarında geri gelir.")) {
                                    $ok2 = 0; $fail2 = 0
                                    foreach ($e2 in $basarisiz) {
                                        $res = Invoke-Adb "pm uninstall --user 0 $($e2.Pkg)"
                                        if ($res.Ok) { $ok2++ }
                                        else { $fail2++; Write-Host "  [HATA] $($e2.Label): $($res.Text)" -ForegroundColor Red }
                                    }
                                    if ($ok2 -gt 0) { Write-Host "$ok2 paket kullanıcı için kaldırıldı." -ForegroundColor Green }
                                    if ($fail2 -gt 0) { Write-Host "$fail2 paket kaldırılamadı (root gerekir)." -ForegroundColor Red }
                                }
                            }
                            if ($ok + $fail -gt 0) { Start-Sleep -Seconds 2 }
                            $pkgPending.Clear()
                        }
                    }
                }
            }
        }
        1 {
            $ri = Get-ResIndex
            $secenekler = @()
            for ($mm = 0; $mm -lt $RES_MODES.Count; $mm++) {
                $et = @()
                if ($mm -eq $ri) { $et += 'mevcut' }
                if ($mm -eq 0) { $et += 'önerilen (orijinal)' }
                $suf = if ($et.Count) { '  <= ' + ($et -join ', ') } else { '' }
                $secenekler += $RES_MODES[$mm].Label + $suf
            }
            $secenekler += 'Özel değer gir'
            $m = Read-ArrowMenu -Lines $secenekler -Title "Ekran çözünürlüğü`nDonanım (orijinal): $($FIZ.Size) @ $($FIZ.Dpi)" -Start ([Math]::Max(0, $ri))
            if ($m -eq -2) { exit 0 }
            if ($m -eq $RES_MODES.Count) {
                $gir = Read-Host 'Genişlik x Yükseklik (ör. 1080x2220)'
                if ($gir -notmatch '^\d+x\d+$') { Write-Host 'Geçersiz değer.' -ForegroundColor Red; Start-Sleep -Seconds 2 }
                else {
                    $dpiGir = Read-Host 'dpi (ör. 420)'
                    if ($dpiGir -notmatch '^\d+$') { Write-Host 'Geçersiz dpi.' -ForegroundColor Red; Start-Sleep -Seconds 2 }
                    else {
                        Yedekle 'cozunurluk_ozel'
                        $r1 = Invoke-Adb "wm size $gir"; $r2 = Invoke-Adb "wm density $dpiGir"
                        if ($r1.Ok -and $r2.Ok) { Write-Host 'Uygulandı.' -ForegroundColor Green }
                        else { Write-Host 'HATA: çözünürlük uygulanamadı.' -ForegroundColor Red }
                        Start-Sleep -Seconds 2
                    }
                }
            }
            elseif ($m -ge 0) {
                Yedekle 'cozunurluk'
                if ($m -eq 0) { $r1 = Invoke-Adb 'wm size reset'; $r2 = Invoke-Adb 'wm density reset' }
                else { $r1 = Invoke-Adb "wm size $($RES_MODES[$m].Size)"; $r2 = Invoke-Adb "wm density $($RES_MODES[$m].Dpi)" }
                if ($r1.Ok -and $r2.Ok) { Write-Host 'Uygulandı.' -ForegroundColor Green }
                else { Write-Host 'HATA: çözünürlük uygulanamadı.' -ForegroundColor Red }
                Start-Sleep -Seconds 2
            }
        }
        2 {
            $cur = Get-FontScale
            $ci = [Array]::IndexOf($FONT_SCALES, $cur)
            $sec = @()
            for ($ff = 0; $ff -lt $FONT_SCALES.Count; $ff++) {
                $et = @()
                if ($ff -eq $ci) { $et += 'mevcut' }
                if ($FONT_SCALES[$ff] -eq '1.0') { $et += 'önerilen (varsayılan)' }
                $suf = if ($et.Count) { '  <= ' + ($et -join ', ') } else { '' }
                $sec += "Ölçek $($FONT_SCALES[$ff])$suf"
            }
            $f = Read-ArrowMenu -Lines $sec -Title "Yazı tipi boyutu (mevcut: $cur)" -Start ([Math]::Max(0, $ci))
            if ($f -eq -2) { exit 0 }
            if ($f -ge 0) {
                Yedekle 'yazi_boyutu'
                $res = Invoke-Adb "settings put system font_scale $($FONT_SCALES[$f])"
                if ($res.Ok) { Write-Host "Yazı ölçeği $($FONT_SCALES[$f]) yapıldı." -ForegroundColor Green }
                else { Write-Host "HATA: yazı ölçeği değiştirilemedi. $($res.Text)" -ForegroundColor Red }
                Start-Sleep -Seconds 2
            }
        }
        3 {
            $lists = Get-PkgLists
            $on = $lists.Enabled -contains 'package:com.samsung.android.app.aodservice'
            if ((Get-PkgDurum $lists 'com.samsung.android.app.aodservice') -eq '-') { Write-Host 'Bu cihazda AOD paketi yok.' -ForegroundColor Yellow; Start-Sleep -Seconds 2 }
            else {
                $q = if ($on) { 'AOD kapatılsın mı?' } else { 'AOD açılsın mı?' }
                if (Read-Confirm $q) {
                    Yedekle 'aod'
                    if ($on) { $res = Invoke-Adb 'pm disable-user --user 0 com.samsung.android.app.aodservice' }
                    else { $res = Invoke-Adb 'pm enable com.samsung.android.app.aodservice' }
                    if (-not $res.Ok) { Write-Host "HATA: $($res.Text)" -ForegroundColor Red; Start-Sleep -Seconds 2 }
                }
            }
        }
        4 {
            $lists = Get-PkgLists
            $on = $lists.Enabled -contains 'package:com.samsung.android.app.dressroom'
            if ((Get-PkgDurum $lists 'com.samsung.android.app.dressroom') -eq '-') { Write-Host 'Bu cihazda Dressroom paketi yok.' -ForegroundColor Yellow; Start-Sleep -Seconds 2 }
            else {
                $q = if ($on) { 'Dressroom kapatılsın mı? Tema/duvar kağıdı değiştirilemez!' } else { 'Dressroom açılsın mı?' }
                if (Read-Confirm $q) {
                    Yedekle 'dressroom'
                    if ($on) { $res = Invoke-Adb 'pm disable-user --user 0 com.samsung.android.app.dressroom' }
                    else { $res = Invoke-Adb 'pm enable com.samsung.android.app.dressroom' }
                    if (-not $res.Ok) { Write-Host "HATA: $($res.Text)" -ForegroundColor Red; Start-Sleep -Seconds 2 }
                }
            }
        }
        5 {
            Show-Profiller
        }
        6 {
            $imeiGir = Read-Host 'IMEI girin (cift SIM: virgulle ayirin). Bos = iptal'
            if ($imeiGir) {
                if ($imeiGir -match '^[0-9][0-9 ,/]*$') {
                    $ci = Get-YedekDir
                    $imeiDosya = Join-Path $ci.Dir 'imei.txt'
                    Set-Content -LiteralPath $imeiDosya -Value $imeiGir -Encoding UTF8
                    Write-Host "IMEI kaydedildi: $imeiDosya" -ForegroundColor Green
                    Write-Host 'Sonraki yedeklerde otomatik yazilacak.' -ForegroundColor DarkGray
                } else { Write-Host 'Gecersiz IMEI (yalnizca rakam, bosluk, virgul, egik cizgi).' -ForegroundColor Red }
                Start-Sleep -Seconds 2
            }
        }
        7 {
            if (Read-Confirm 'Telefon yeniden başlatılsın mı?') {
                & adb -s $SERIAL reboot
                if ($LASTEXITCODE -eq 0) { exit 0 }
                Write-Host 'HATA: yeniden başlatma komutu gönderilemedi.' -ForegroundColor Red; Start-Sleep -Seconds 2
            }
        }
    }
}
