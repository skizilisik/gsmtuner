// SPDX-License-Identifier: GPL-3.0-only

using System.Collections.Generic;

public class Pkg
{
    public string Label;
    public string PkgName;
    public string Not;
    public string Risk;
    public string Grup;

    public Pkg(string label, string pkg, string not, string risk, string grup)
    {
        Label = label; PkgName = pkg; Not = not; Risk = risk; Grup = grup;
    }
}

public static class Katalog
{
    static string R(bool reklam) { return reklam ? "reklam" : "uygulama"; }

    public static List<Pkg> Liste()
    {
        var l = new List<Pkg>();
        // ---- Samsung ----
        l.Add(new Pkg("Bixby Uyandırma", "com.samsung.android.bixby.wakeup", "Kapalı: \"Hey Bixby\" sesle uyandırma çalışmaz.", null, R(false)));
        l.Add(new Pkg("Bixby Asistanı", "com.samsung.android.bixby.agent", "Kapalı: Bixby asistanı ve sesli komutlar çalışmaz.", null, R(false)));
        l.Add(new Pkg("Google Uyg./Asistan", "com.google.android.googlequicksearchbox", "Kapalı: Google asistanı ve arama widgeti çalışmaz.", null, R(false)));
        l.Add(new Pkg("Routines (Rutinler)", "com.samsung.android.app.routines", "Kapalı: Bixby Routines otomasyonları çalışmaz.", null, R(false)));
        l.Add(new Pkg("Oyun Optimizasyonu (GOS)", "com.samsung.android.game.gos", "Kapalı: oyun optimizasyonu durur; performans/pil değişebilir.", null, R(false)));
        l.Add(new Pkg("Akıllı Öneriler", "com.samsung.android.smartsuggestions", "Kapalı: akıllı öneriler ve klavye önerileri çalışmaz.", null, R(false)));
        l.Add(new Pkg("Samsung DQAgent", "com.samsung.android.dqagent", "Kapalı: Samsung tanı/hata raporu durur; kullanım etkilenmez.", null, R(false)));
        l.Add(new Pkg("Samsung SCPM", "com.samsung.android.scpm", "Kapalı: Samsung içerik/güncelleme servisi durur.", null, R(false)));
        l.Add(new Pkg("Rubin/Customization", "com.samsung.android.rubin.app", "Kapalı: uygulama içerik güncellemeleri durur.", null, R(false)));
        l.Add(new Pkg("Ağ Teşhis", "com.samsung.android.networkdiagnostic", "Kapalı: ağ teşhis raporu durur; bağlantı etkilenmez.", null, R(false)));
        l.Add(new Pkg("Google ConfigUpdater", "com.google.android.configupdater", "Kapalı: Google yapılandırma güncellemeleri durur.", null, R(false)));
        l.Add(new Pkg("Google AdServices", "com.google.android.adservices.api", "Kapalı: reklam servisleri durur; uygulamalar çalışır.", null, R(false)));
        l.Add(new Pkg("Mainline AdServices", "com.google.mainline.adservices", "Kapalı: reklam modülü güncellemesi durur; uygulamalar çalışır.", null, R(false)));
        l.Add(new Pkg("Adaptive Pil (Turbo)", "com.google.android.apps.turbo", "Kapalı: uyarlanabilir pil öğrenmesi durur; ömür kısalabilir.", null, R(false)));
        l.Add(new Pkg("Medya Arama", "com.samsung.mediasearch", "Kapalı: galeri/medya arama önerileri çalışmaz.", null, R(false)));
        l.Add(new Pkg("Samsung eSIM", "com.samsung.euicc", "Kapalı: eSIM kurulumu çalışmaz; fiziksel SIM etkilenmez.", null, R(false)));
        l.Add(new Pkg("Google eSIM", "com.google.android.euicc", "Kapalı: Google eSIM yönetimi çalışmaz.", null, R(false)));
        l.Add(new Pkg("Galaxy Watch", "com.samsung.android.app.watchmanager", "Kapalı: Galaxy Watch bağlantısı çalışmaz (saat yoksa fark etmez).", null, R(false)));
        l.Add(new Pkg("Link to Windows", "com.samsung.android.mdx", "Kapalı: telefondan Windows bağlantısı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Android Auto", "com.google.android.projection.gearhead", "Kapalı: Android Auto / araba ekranı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Duo/Meet", "com.google.android.apps.tachyon", "Kapalı: Google Duo/Meet görüşmeleri çalışmaz; WhatsApp etkilenmez.", null, R(false)));
        l.Add(new Pkg("ARCore (AR uyg.)", "com.google.ar.core", "Kapalı: AR kamera/filtre uygulamaları çalışmaz.", null, R(false)));
        l.Add(new Pkg("Edge görev paneli", "com.samsung.android.app.taskedge", "Kapalı: kenar görev paneli çalışmaz.", null, R(false)));
        l.Add(new Pkg("Pano kenarı", "com.samsung.android.app.clipboardedge", "Kapalı: pano kenar paneli çalışmaz.", null, R(false)));
        l.Add(new Pkg("Samsung Cloud", "com.samsung.android.scloud", "Kapalı: Samsung bulut eşitlemesi durur.", null, R(false)));
        l.Add(new Pkg("Smart Switch", "com.sec.android.easyMover.Agent", "Kapalı: Smart Switch veri aktarımı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Facebook", "com.facebook.katana", "Kapalı: Facebook uygulaması açılmaz.", null, R(false)));
        l.Add(new Pkg("Messenger", "com.facebook.orca", "Kapalı: Messenger açılmaz.", null, R(false)));
        l.Add(new Pkg("Google TV/Filmler", "com.google.android.videos", "Kapalı: Google TV/Filmler uygulaması açılmaz.", null, R(false)));
        l.Add(new Pkg("Yazıcı önerisi", "com.google.android.printservice.recommendation", "Kapalı: yazıcı önerileri görünmez; yazdırma çalışır.", null, R(false)));
        l.Add(new Pkg("Galaxy Themes", "com.samsung.android.themestore", "Kapalı: tema mağazası açılmaz; mevcut tema kalır.", null, R(false)));
        l.Add(new Pkg("Tema merkezi", "com.samsung.android.themecenter", "Kapalı: tema değiştirme servisi durur.", null, R(false)));
        l.Add(new Pkg("Samsung Members", "com.samsung.android.voc", "Kapalı: Samsung Members açılmaz.", null, R(false)));
        l.Add(new Pkg("Chrome ayarları", "com.sec.android.app.chromecustomizations", "Kapalı: Chrome özel ayarları uygulanmaz.", null, R(false)));

        // ---- Xiaomi / MIUI ----
        l.Add(new Pkg("Xiaomi reklamları", "com.miui.msa.global", "Kapalı: Xiaomi sistem reklamları durur.", null, R(true)));
        l.Add(new Pkg("Reklam çözümü", "com.miui.systemAdSolution", "Kapalı: hedefli reklam analizi durur.", null, R(true)));
        l.Add(new Pkg("Xiaomi analitik", "com.miui.analytics", "Kapalı: kullanım analitiği durur; sistem etkilenmez.", null, R(true)));
        l.Add(new Pkg("Spock (analitik)", "com.miui.spock", "Kapalı: arka planda sürekli çalışan analitik durur.", null, R(true)));
        l.Add(new Pkg("MiSight telemetri", "com.miui.misightservice", "Kapalı: telemetri/teşhis gönderimi durur.", null, R(true)));
        l.Add(new Pkg("MIUI daemon", "com.miui.daemon", "Kapalı: MIUI yardımcı servisi durur (analitik odaklı).", null, R(true)));
        l.Add(new Pkg("Duvar kağıdı karuselı", "com.miui.android.fashiongallery", "Kapalı: kilit ekranı duvar kağıdı reklamları durur.", null, R(true)));
        l.Add(new Pkg("Ağ konum sağlayıcı", "com.miui.metoknlp", "Kapalı: Xiaomi ağ konumu durur; GPS çalışır.", null, R(true)));
        l.Add(new Pkg("Quick Apps", "com.miui.hybrid", "Kapalı: reklam ağırlıklı hızlı uygulamalar durur.", null, R(true)));
        l.Add(new Pkg("Quick Apps eklentisi", "com.miui.hybrid.accessory", "Kapalı: hızlı uygulama aksesuar servisi durur.", null, R(true)));
        l.Add(new Pkg("GetApps (Mi Mağaza)", "com.xiaomi.mipicks", "Kapalı: Xiaomi uygulama mağazası açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Tarayıcı", "com.mi.globalbrowser", "Kapalı: Mi Tarayıcı açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Video", "com.miui.videoplayer", "Kapalı: Mi Video açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Müzik", "com.miui.player", "Kapalı: Mi Müzik açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Temizleyici", "com.miui.cleanmaster", "Kapalı: Mi Temizleyici açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Bulut", "com.miui.cloudservice", "Kapalı: Mi Bulut eşitlemesi durur.", null, R(false)));
        l.Add(new Pkg("Mi Bulut yedek", "com.miui.cloudbackup", "Kapalı: bulut yedeği alınamaz.", null, R(false)));
        l.Add(new Pkg("Antispam", "com.miui.antispam", "Kapalı: spam filtreleme durur.", null, R(false)));
        l.Add(new Pkg("Mi Geri Bildirim", "com.miui.bugreport", "Kapalı: hata bildirimi açılmaz.", null, R(false)));
        l.Add(new Pkg("Servisler & geri bildirim", "com.miui.miservice", "Kapalı: MIUI servisleri açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Oyun Merkezi", "com.xiaomi.gamecenter", "Kapalı: oyun merkezi açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Oyunları", "com.xiaomi.glgm", "Kapalı: Xiaomi oyunları açılmaz.", null, R(false)));
        l.Add(new Pkg("Oyun servisi", "com.xiaomi.migameservice", "Kapalı: oyun servis SDK durur.", null, R(false)));
        l.Add(new Pkg("Mi Mağaza", "com.mi.global.shop", "Kapalı: Mi Mağaza açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Topluluk", "com.mi.global.bbs", "Kapalı: Mi Topluluk açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Home (akıllı ev)", "com.xiaomi.smarthome", "Kapalı: Mi Home akıllı ev kontrolü çalışmaz.", null, R(false)));
        l.Add(new Pkg("App Vault yan panel", "com.mi.android.globalminusscreen", "Kapalı: ana ekran yan paneli (reklam içerikli) durur.", null, R(false)));
        l.Add(new Pkg("Mi Notlar", "com.miui.notes", "Kapalı: Mi Notlar açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Hava Durumu", "com.miui.weather2", "Kapalı: Mi Hava Durumu açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Hesap Makinesi", "com.miui.calculator", "Kapalı: Mi Hesap Makinesi açılmaz.", null, R(false)));
        l.Add(new Pkg("FM Radyo", "com.miui.fm", "Kapalı: FM radyo çalışmaz.", null, R(false)));
        l.Add(new Pkg("Ekran kaydı", "com.miui.screenrecorder", "Kapalı: Mi ekran kaydı açılmaz.", null, R(false)));
        l.Add(new Pkg("Share Me", "com.xiaomi.midrop", "Kapalı: Share Me dosya paylaşımı açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Tarayıcı (QR)", "com.xiaomi.scanner", "Kapalı: Mi QR tarayıcı açılmaz.", null, R(false)));
        l.Add(new Pkg("Mi Takvim", "com.xiaomi.calendar", "Kapalı: Mi Takvim açılmaz.", null, R(false)));
        l.Add(new Pkg("MIUI Güvenlik", "com.miui.securitycenter", "Kapalı: MIUI Güvenlik uygulaması çalışmaz.", "Sistem koruması - izin yönetimi ve ayarlar etkilenebilir. Geri almak: menüden AÇIK.", R(false)));
        l.Add(new Pkg("Pil koruması", "com.miui.powerkeeper", "Kapalı: MIUI pil/ısı yönetimi durur.", "Pil tüketimi artabilir, cihaz ısınabilir. Geri almak: menüden AÇIK.", R(false)));

        // ---- Huawei / EMUI ----
        l.Add(new Pkg("Dergi kilit ekranı", "com.huawei.magazine", "Kapalı: kilit ekranı dergi/duvar kağıdı güncellemeleri durur.", null, R(true)));
        l.Add(new Pkg("Huawei Asistanı", "com.huawei.intelligent", "Kapalı: Huawei asistanı ve alışveriş önerileri durur.", null, R(true)));
        l.Add(new Pkg("Huawei Tarayıcı", "com.huawei.browser", "Kapalı: Huawei Tarayıcı açılmaz.", null, R(true)));
        l.Add(new Pkg("Öneri sistemi", "com.huawei.recsys", "Kapalı: akıllı öneri sistemi durur.", null, R(true)));
        l.Add(new Pkg("HiVoice", "com.huawei.vassistant", "Kapalı: HiVoice sesli asistanı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Huawei Video", "com.huawei.himovie.overseas", "Kapalı: Huawei Video açılmaz.", null, R(false)));
        l.Add(new Pkg("Huawei Sağlık", "com.huawei.health", "Kapalı: Huawei Sağlık açılmaz (saat eşitlemesi durur).", null, R(false)));
        l.Add(new Pkg("Üye Merkezi", "com.huawei.mycenter", "Kapalı: Üye Merkezi açılmaz.", null, R(false)));
        l.Add(new Pkg("HiCare", "com.huawei.phoneservice", "Kapalı: HiCare açılmaz.", null, R(false)));
        l.Add(new Pkg("Özellik ipuçları", "com.huawei.tips", "Kapalı: özellik ipuçları durur.", null, R(false)));
        l.Add(new Pkg("Huawei Hava Durumu", "com.huawei.android.totemweather", "Kapalı: hava durumu uygulaması açılmaz.", null, R(false)));
        l.Add(new Pkg("Pusula", "com.huawei.compass", "Kapalı: pusula açılmaz.", null, R(false)));
        l.Add(new Pkg("Video düzenleyici", "com.huawei.videoeditor", "Kapalı: video düzenleyici açılmaz.", null, R(false)));
        l.Add(new Pkg("AI Lens", "com.huawei.scanner", "Kapalı: kamera ile arama (AI Lens) çalışmaz.", null, R(false)));
        l.Add(new Pkg("HiSuite servisi", "com.huawei.pcassistant", "Kapalı: HiSuite ile bilgisayar bağlantısı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Kartvizit tarayıcı", "com.huawei.contactscamcard", "Kapalı: kartvizit tarama çalışmaz.", null, R(false)));
        l.Add(new Pkg("Kişi eşitleme", "com.huawei.contacts.sync", "Kapalı: kişi eşitleme durur.", null, R(false)));
        l.Add(new Pkg("Huawei Bulut", "com.huawei.hicloud", "Kapalı: Huawei Bulut eşitlemesi durur.", null, R(false)));
        l.Add(new Pkg("Bulut klasörü", "com.huawei.hifolder", "Kapalı: bulut klasörü erişimi durur.", null, R(false)));
        l.Add(new Pkg("Akıllı teşhis", "com.huawei.hwdetectrepair", "Kapalı: akıllı teşhis durur.", null, R(false)));
        l.Add(new Pkg("Donanım teşhisi", "com.huawei.hwdiagnosis", "Kapalı: donanım teşhisi durur.", null, R(false)));
        l.Add(new Pkg("Mühendislik menüsü", "com.huawei.android.projectmenu", "Kapalı: mühendislik menüsü erişimi durur.", null, R(false)));
        l.Add(new Pkg("Güncelleme rehberi", "com.huawei.android.hwupgradeguide", "Kapalı: güncelleme rehberi açılmaz.", null, R(false)));
        l.Add(new Pkg("Huawei Share", "com.huawei.android.instantshare", "Kapalı: Huawei Share ile paylaşım çalışmaz.", null, R(false)));
        l.Add(new Pkg("Ses aksesuar yöneticisi", "com.huawei.audioaccessorymanager", "Kapalı: ses aksesuar yönetimi durur.", null, R(false)));
        l.Add(new Pkg("Ses motoru", "com.huawei.multimedia.audioengine", "Kapalı: Huawei ses motoru durur.", null, R(false)));
        l.Add(new Pkg("Histen ses efektleri", "com.huawei.imedia.sws", "Kapalı: Histen ses efektleri çalışmaz.", null, R(false)));
        l.Add(new Pkg("Sensör veri platformu", "com.huawei.msdp", "Kapalı: sensör veri platformu durur (hareket özellikleri etkilenebilir).", null, R(false)));
        l.Add(new Pkg("İçerik sensörü", "com.huawei.contentsensor", "Kapalı: içerik sensörü servisi durur.", null, R(false)));
        l.Add(new Pkg("Akıllı kilit", "com.huawei.trustagent", "Kapalı: akıllı kilit (güvenilir yerde açık kalma) çalışmaz.", null, R(false)));
        l.Add(new Pkg("Davranış doğrulama", "com.huawei.behaviorauth", "Kapalı: davranış doğrulama durur.", null, R(false)));
        l.Add(new Pkg("Güven çemberi", "com.huawei.trustcircle", "Kapalı: güven çemberi (cihaz doğrulama) durur.", null, R(false)));
        l.Add(new Pkg("Oyun asistanı (HiGame)", "com.huawei.gameassistant", "Kapalı: oyun asistanı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Kurulum sihirbazı", "com.huawei.hwstartupguide", "Kapalı: kurulum sihirbazı açılmaz (kurulum zaten yapıldı).", null, R(false)));
        l.Add(new Pkg("Donanım testi (MMI)", "com.huawei.mmitest", "Kapalı: donanım test menüsü açılmaz.", null, R(false)));
        l.Add(new Pkg("Tanılama (Hiview)", "com.huawei.hiview", "Kapalı: hiview tanılama durur.", null, R(false)));
        l.Add(new Pkg("HiTouch", "com.huawei.hitouch", "Kapalı: HiTouch (görselden arama) çalışmaz.", null, R(false)));
        l.Add(new Pkg("iConnect", "com.huawei.iconnect", "Kapalı: iConnect durur.", null, R(false)));
        l.Add(new Pkg("Ebeveyn kontrolü", "com.huawei.parentcontrol", "Kapalı: ebeveyn kontrolü çalışmaz.", null, R(false)));
        l.Add(new Pkg("MeeTime", "com.huawei.meetime", "Kapalı: MeeTime görüntülü arama çalışmaz.", null, R(false)));
        l.Add(new Pkg("MeeTime VoIP", "com.huawei.hwvoipservice", "Kapalı: MeeTime VoIP servisi durur.", null, R(false)));
        l.Add(new Pkg("Yerel yedekleme", "com.huawei.localBackup", "Kapalı: yerel yedekleme açılmaz.", null, R(false)));
        l.Add(new Pkg("Optimizer", "com.huawei.systemmanager", "Kapalı: Huawei Optimizer/Ayarlar bileşenleri çalışmayabilir.", "Sistem yönetimi - Ayarların bir kısmı bozulabilir. Geri almak: menüden AÇIK.", R(false)));

        // ---- Yeni (UAD taramasi: cihazlarda kurulu, guvenli, katalogda yok) ----
        l.Add(new Pkg("Facebook servisleri", "com.facebook.services", "Kapalı: Facebook arka plan servisleri durur; uygulama açılır.", null, R(true)));
        l.Add(new Pkg("Facebook yükleyici", "com.facebook.system", "Kapalı: Facebook kendiliğinden kurulmaz.", null, R(true)));
        l.Add(new Pkg("Google Asistan (Go)", "com.google.android.apps.assistant", "Kapalı: Google Asistan Go çalışmaz.", null, R(false)));
        l.Add(new Pkg("Sesli erişim", "com.google.android.apps.accessibility.voiceaccess", "Kapalı: sesle ekran kontrolü çalışmaz.", null, R(false)));
        l.Add(new Pkg("Google Haritalar", "com.google.android.apps.maps", "Kapalı: Google Haritalar açılmaz.", null, R(false)));
        l.Add(new Pkg("Gmail", "com.google.android.gm", "Kapalı: Gmail açılmaz.", null, R(false)));
        l.Add(new Pkg("YouTube", "com.google.android.youtube", "Kapalı: YouTube açılmaz.", null, R(false)));
        l.Add(new Pkg("Google geri yükleme", "com.google.android.apps.restore", "Kapalı: kurulum sırasında uygulama geri yükleme çalışmaz.", null, R(false)));
        l.Add(new Pkg("Cihaz kişiselleştirme", "com.google.android.as", "Kapalı: Android System Intelligence durur (pil kazancı); bazı akıllı özellikler kapanır.", null, R(true)));
        l.Add(new Pkg("Özel hesaplama", "com.google.android.as.oss", "Kapalı: Private Compute Services durur.", null, R(true)));
        l.Add(new Pkg("Federated Compute", "com.google.android.federatedcompute", "Kapalı: cihaz üstü model eğitimi durur.", null, R(true)));
        l.Add(new Pkg("Konum geçmişi", "com.google.android.gms.location.history", "Kapalı: Google konum geçmişi durur.", null, R(true)));
        l.Add(new Pkg("Aile denetimi", "com.google.android.gms.supervision", "Kapalı: Family Link denetimi çalışmaz.", null, R(false)));
        l.Add(new Pkg("İlk kurulum servisi", "com.google.android.onetimeinitializer", "Kapalı: ilk açılış sihirbazı bileşeni durur (kurulum zaten yapıldı).", null, R(false)));
        l.Add(new Pkg("Samsung önerileri", "com.samsung.android.app.tips", "Kapalı: Samsung ipuçları/openmessaging bildirimleri durur.", null, R(true)));
        l.Add(new Pkg("Güncelleme merkezi", "com.samsung.android.app.updatecenter", "Kapalı: Galaxy Store güncelleme bildirimleri durur.", null, R(false)));
        l.Add(new Pkg("Önerilen uygulamalar", "com.samsung.android.app.omcagent", "Kapalı: önerilen uygulama kurulumları durur.", null, R(true)));
        l.Add(new Pkg("Kolay kurulum", "com.samsung.android.easysetup", "Kapalı: yakın cihaz kurulum önerileri durur.", null, R(false)));
        l.Add(new Pkg("Oyun merkezi", "com.samsung.android.game.gamehome", "Kapalı: Samsung Game Launcher açılmaz.", null, R(false)));
        l.Add(new Pkg("Oyun araçları", "com.samsung.android.game.gametools", "Kapalı: oyun sırasında araç çubuğu çalışmaz.", null, R(false)));
        l.Add(new Pkg("Bixby Vision", "com.samsung.android.bixbyvision.framework", "Kapalı: kamera ile görsel arama çalışmaz.", null, R(false)));
        l.Add(new Pkg("AllShare", "com.samsung.android.allshare.service.mediashare", "Kapalı: SmartView / medya paylaşımı çalışmaz.", null, R(false)));
        l.Add(new Pkg("Sesli giriş", "com.samsung.android.svoiceime", "Kapalı: Samsung sesli yazma çalışmaz.", null, R(false)));
        l.Add(new Pkg("Yüz servisi", "com.samsung.faceservice", "Kapalı: yüz tanıma/efektleri çalışmaz.", null, R(false)));
        l.Add(new Pkg("Akıllı arama", "com.samsung.android.smartcallprovider", "Kapalı: arayan numara tanıma durur.", null, R(false)));
        l.Add(new Pkg("Samsung Push", "com.sec.spp.push", "Kapalı: Samsung itme bildirimleri durur.", null, R(true)));
        l.Add(new Pkg("Akıllı tek elle", "com.sec.android.easyonehand", "Kapalı: tek elle kullanım modu çalışmaz.", null, R(false)));
        l.Add(new Pkg("Ses canlandırma", "com.sec.android.app.soundalive", "Kapalı: Dolby Atmos / ekolayzır ayarları çalışmaz.", null, R(false)));
        l.Add(new Pkg("Otomatik çizim", "com.sec.android.autodoodle.service", "Kapalı: fotoğraf düzenleyicide otomatik çizim durur.", null, R(false)));
        l.Add(new Pkg("Smart Switch (eski)", "com.sec.android.easyMover", "Kapalı: Smart Switch veri aktarımı çalışmaz.", null, R(false)));

        return l;
    }
}
