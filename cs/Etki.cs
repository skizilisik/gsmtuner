// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;

// Paket etki analizi sonucu
class EtkiSonuc
{
    public string Seviye = "Bilgi";
    public int Derece;
    public Color Renk = Color.SteelBlue;
    public string Aciklama = "";
    public List<string> Servisler = new List<string>();
    public string GeriAlma = "";
}

// GSMTuner 1.1 - bir paket kapatildiginda neyin etkilenecegini analiz eder
static class Etki
{
    class Kural
    {
        public string Parca;
        public string Seviye;
        public string[] Servisler;
        public Kural(string parca, string seviye, params string[] servisler)
        {
            Parca = parca; Seviye = seviye; Servisler = servisler;
        }
    }

    // Siralama onemli: en ozel/en kritik kural once gelir.
    static List<Kural> kurallar = new List<Kural>
    {
        // ---- Kritik sistem bilesenleri ----
        new Kural("com.android.systemui", "Kritik", "Durum cubugu", "Bildirimler", "Gezinme cubugu", "Kilit ekrani"),
        new Kural("incallui", "Kritik", "Gelen/giden arama ekrani"),
        new Kural("com.android.phone", "Kritik", "Arama", "SMS/MMS", "Mobil veri"),
        new Kural("com.samsung.android.dialer", "Kritik", "Telefon uygulamasi"),
        new Kural("com.android.dialer", "Kritik", "Telefon uygulamasi"),
        new Kural("telecom", "Kritik", "Cagri yonetimi"),
        new Kural("providers.telephony", "Kritik", "SMS/MMS verisi", "Arama kaydi"),
        new Kural("providers.contacts", "Kritik", "Kisiler", "Telefon defteri"),
        new Kural("providers.settings", "Kritik", "Sistem ayarlari verisi"),
        new Kural("packageinstaller", "Kritik", "APK kurulum/kaldirma"),
        new Kural("permissioncontroller", "Kritik", "Izin yonetimi"),
        new Kural("com.android.settings", "Kritik", "Sistem ayarlari", "Ayarlar uygulamasi"),
        new Kural("honeyboard", "Kritik", "Samsung klavye", "Yazi girisi"),
        new Kural("inputmethod.latin", "Kritik", "Klavye", "Yazi girisi"),

        // ---- Google servisleri ----
        new Kural("com.google.android.gms.location.history", "Dusuk", "Google konum gecmisi"),
        new Kural("com.google.android.gms.supervision", "Dusuk", "Family Link denetimi"),
        new Kural("com.google.android.gms", "Kritik", "Play Hizmetleri", "Bildirimler", "Senkronizasyon", "Konum"),
        new Kural("com.android.vending", "Yuksek", "Play Store", "Uygulama guncellemeleri"),

        // ---- Cekirdek baglantilar ----
        new Kural("com.android.bluetooth", "Yuksek", "Bluetooth", "Ses cihazlari"),
        new Kural("com.android.wifi", "Yuksek", "Wi-Fi"),
        new Kural("com.android.nfc", "Dikkat", "NFC odeme/etiket"),
        new Kural("com.android.mms", "Yuksek", "SMS uygulamasi"),
        new Kural("launcher", "Yuksek", "Ana ekran", "Uygulama cekmecesi"),

        // ---- Katalog paketleri ----
        new Kural("bixby.wakeup", "Dikkat", "Hey Bixby sesle uyandirma"),
        new Kural("bixby.agent", "Dikkat", "Bixby asistani", "Sesli komutlar"),
        new Kural("bixbyvision", "Dusuk", "Kamera ile gorsel arama"),
        new Kural("googlequicksearchbox", "Dikkat", "Google asistani", "Arama widgeti", "Ana ekran aramasi"),
        new Kural("app.routines", "Dikkat", "Bixby Routines otomasyonlari"),
        new Kural("game.gos", "Dusuk", "Oyun optimizasyonu (GOS)", "Isi/pil yonetimi"),
        new Kural("smartsuggestions", "Dusuk", "Akilli oneriler", "Klavye onerileri"),
        new Kural("dqagent", "Dusuk", "Samsung tani/hata raporu"),
        new Kural("scpm", "Dusuk", "Samsung icerik servisi"),
        new Kural("rubin.app", "Dusuk", "Customization servisi"),
        new Kural("networkdiagnostic", "Dusuk", "Ag teshis raporu"),
        new Kural("configupdater", "Dusuk", "Google yapilandirma guncellemeleri"),
        new Kural("adservices", "Dusuk", "Reklam servisleri (uygulamalar calisir)"),
        new Kural("apps.turbo", "Dikkat", "Uyarlanabilir pil ogrenmesi"),
        new Kural("mediasearch", "Dusuk", "Medya arama onerileri"),
        new Kural("euicc", "Dikkat", "eSIM yonetimi"),
        new Kural("watchmanager", "Dusuk", "Galaxy Watch baglantisi"),
        new Kural("samsung.android.mdx", "Dusuk", "Link to Windows"),
        new Kural("projection.gearhead", "Dusuk", "Android Auto"),
        new Kural("apps.tachyon", "Dusuk", "Duo/Meet gorusmeleri"),
        new Kural("google.ar.core", "Dusuk", "AR uygulamalari"),
        new Kural("taskedge", "Dusuk", "Kenar gorev paneli"),
        new Kural("clipboardedge", "Dusuk", "Pano kenar paneli"),
        new Kural("samsung.android.scloud", "Dusuk", "Samsung bulut esitlemesi"),
        new Kural("easymover", "Dusuk", "Smart Switch veri aktarimi"),
        new Kural("com.facebook.katana", "Bilgi", "Facebook uygulamasi"),
        new Kural("com.facebook.orca", "Bilgi", "Messenger"),
        new Kural("com.google.android.videos", "Bilgi", "Google TV/Filmler"),
        new Kural("themestore", "Dusuk", "Tema magazasi"),
        new Kural("themecenter", "Dikkat", "Tema degistirme servisi"),
        new Kural("samsung.android.voc", "Dusuk", "Samsung Members"),
        new Kural("chromecustomizations", "Dusuk", "Chrome ozel ayarlari"),
        new Kural("app.tips", "Dusuk", "Samsung ipuclari bildirimleri"),
        new Kural("updatecenter", "Dusuk", "Galaxy Store guncelleme bildirimleri"),
        new Kural("omcagent", "Dusuk", "Onerilen uygulama kurulumlari"),
        new Kural("easysetup", "Dusuk", "Yakin cihaz kurulum onerileri"),
        new Kural("game.gamehome", "Bilgi", "Samsung Game Launcher"),
        new Kural("game.gametools", "Bilgi", "Oyun sirasinda arac cubugu"),
        new Kural("allshare", "Dusuk", "SmartView / medya paylasimi"),
        new Kural("soundalive", "Dusuk", "Dolby Atmos / ekolayzir"),
        new Kural("svoiceime", "Dusuk", "Samsung sesli yazma"),
        new Kural("spp.push", "Dusuk", "Samsung itme bildirimleri"),
        new Kural("smartcallprovider", "Dusuk", "Arayan numara tanima"),
        new Kural("samsung.faceservice", "Dikkat", "Yuz tanima/efektleri"),
        new Kural("easyonehand", "Dusuk", "Tek elle kullanim modu"),
        new Kural("autodoodle", "Dusuk", "Fotografta otomatik cizim"),

        // ---- Xiaomi / MIUI ----
        new Kural("miui.securitycenter", "Dikkat", "MIUI izin yonetimi", "MIUI Guvenlik uygulamasi"),
        new Kural("miui.powerkeeper", "Dikkat", "MIUI pil/isi yonetimi"),
        new Kural("miui.msa.global", "Dusuk", "Xiaomi sistem reklamlari"),
        new Kural("systemadsolution", "Dusuk", "Hedefli reklam analizi"),
        new Kural("miui.analytics", "Dusuk", "Kullanim analitigi"),
        new Kural("miui.spock", "Dusuk", "Arka plan analitik"),
        new Kural("misightservice", "Dusuk", "Telemetri/teshis gonderimi"),
        new Kural("miui.daemon", "Dusuk", "MIUI yardimci servisi"),
        new Kural("fashiongallery", "Dusuk", "Kilit ekrani duvar kagidi karuseli"),
        new Kural("metoknlp", "Dusuk", "Xiaomi ag konumu (GPS calisir)"),
        new Kural("miui.hybrid", "Dusuk", "Quick Apps"),
        new Kural("miui.cloudservice", "Dusuk", "Mi Bulut esitlemesi"),
        new Kural("miui.cloudbackup", "Dusuk", "Mi Bulut yedegi"),
        new Kural("miui.antispam", "Dikkat", "Spam filtreleme"),

        // ---- Huawei / EMUI ----
        new Kural("huawei.systemmanager", "Dikkat", "Huawei sistem yonetimi", "Bazi Ayarlar bilesenleri"),
        new Kural("huawei.intelligent", "Dusuk", "Huawei asistani", "Alisveris onerileri"),
        new Kural("huawei.recsys", "Dusuk", "Akilli oneri sistemi"),
        new Kural("huawei.vassistant", "Dusuk", "HiVoice sesli asistan"),
        new Kural("huawei.health", "Dusuk", "Huawei Saglik", "Saat esitlemesi"),
        new Kural("huawei.hicloud", "Dusuk", "Huawei Bulut esitlemesi"),
        new Kural("huawei.hifolder", "Dusuk", "Bulut klasoru erisimi"),
        new Kural("huawei.pcassistant", "Dusuk", "HiSuite bilgisayar baglantisi"),
        new Kural("instantshare", "Dusuk", "Huawei Share"),
        new Kural("huawei.trustagent", "Dikkat", "Akilli kilit"),
        new Kural("hwvoipservice", "Dusuk", "MeeTime VoIP"),
        new Kural("huawei.meetime", "Dusuk", "MeeTime goruntulu arama"),
        new Kural("localbackup", "Dusuk", "Yerel yedekleme"),
        new Kural("imedia.sws", "Dusuk", "Histen ses efektleri"),
        new Kural("multimedia.audioengine", "Dikkat", "Huawei ses motoru"),
        new Kural("huawei.msdp", "Dikkat", "Sensor veri platformu", "Hareket ozellikleri"),

        // ---- Google ek ----
        new Kural("google.android.as.oss", "Dusuk", "Private Compute Services"),
        new Kural("google.android.as", "Dusuk", "Android System Intelligence akilli ozellikleri"),
        new Kural("federatedcompute", "Dusuk", "Cihaz ustu model egitimi"),
        new Kural("onetimeinitializer", "Dusuk", "Ilk kurulum bileseni"),
        new Kural("facebook.services", "Dusuk", "Facebook arka plan servisleri"),
        new Kural("facebook.system", "Dusuk", "Facebook kendiliginden kurulum"),
        new Kural("apps.restore", "Dusuk", "Uygulama geri yukleme"),
        new Kural("apps.assistant", "Dusuk", "Google Asistan Go"),
        new Kural("voiceaccess", "Dusuk", "Sesle ekran kontrolu"),
        new Kural("app.aodservice", "Dusuk", "Always On Display"),
        new Kural("dressroom", "Dusuk", "Duvar kagidi/tema servisi")
    };

    public static int Derece(string seviye)
    {
        if (seviye == "Kritik") return 4;
        if (seviye == "Yuksek" || seviye == "Yüksek") return 3;
        if (seviye == "Dikkat") return 2;
        if (seviye == "Dusuk" || seviye == "Düşük") return 1;
        return 0;
    }

    public static Color Renk(string seviye)
    {
        int d = Derece(seviye);
        if (d == 4) return Color.FromArgb(205, 45, 45);
        if (d == 3) return Color.FromArgb(220, 110, 20);
        if (d == 2) return Color.FromArgb(185, 135, 10);
        if (d == 1) return Color.FromArgb(40, 145, 75);
        return Color.FromArgb(50, 110, 190);
    }

    public static EtkiSonuc Analiz(GuiEnt e)
    {
        var s = new EtkiSonuc();
        Kural bulunan = null;
        foreach (var k in kurallar)
            if (e.PkgName.IndexOf(k.Parca, StringComparison.OrdinalIgnoreCase) >= 0) { bulunan = k; break; }
        if (bulunan != null)
        {
            s.Seviye = bulunan.Seviye;
            s.Servisler.AddRange(bulunan.Servisler);
        }
        else if (e.Grup == "reklam")
        {
            s.Seviye = "Dusuk";
            s.Servisler.Add("Reklam / takip servisleri");
        }
        else
        {
            s.Seviye = "Bilgi";
            s.Servisler.Add("Uygulama islevleri");
        }
        if (!string.IsNullOrEmpty(e.Risk) && Derece(s.Seviye) < 2) s.Seviye = "Dikkat";
        s.Derece = Derece(s.Seviye);
        s.Renk = Renk(s.Seviye);
        s.Aciklama = e.Not == null ? "" : e.Not;
        if (!string.IsNullOrEmpty(e.Risk))
            s.Aciklama += (s.Aciklama.Length > 0 ? "\n" : "") + "RISK: " + e.Risk;
        s.GeriAlma = e.Durum == "kaldirildi"
            ? "cmd package install-existing " + e.PkgName
            : "pm enable " + e.PkgName;
        return s;
    }

    public static string Kisa(GuiEnt e)
    {
        var s = Analiz(e);
        if (s.Seviye == "Yuksek") return "Yüksek";
        if (s.Seviye == "Dusuk") return "Düşük";
        if (s.Derece >= 2) return s.Seviye;
        return "";
    }

    public static string Baslik(EtkiSonuc s)
    {
        if (s.Seviye == "Kritik") return "KRİTİK · kapatmak sistemi bozabilir";
        if (s.Seviye == "Yuksek") return "YÜKSEK · önemli işlevler etkilenir";
        if (s.Seviye == "Dikkat") return "DİKKAT · bazı özellikler etkilenir";
        if (s.Seviye == "Dusuk") return "DÜŞÜK RİSK · güvenle kapatılabilir";
        return "BİLGİ · etkisi sınırlı";
    }
}
