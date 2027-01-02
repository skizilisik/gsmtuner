// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Globalization;

// Basit coklu dil katmani: Turkce kaynak metin -> secili dil cevirisi
static class Dil
{
    public static string Secili = "tr";

    static Dictionary<string, string> en = new Dictionary<string, string>(StringComparer.Ordinal)
    {
        // Sol menu / ekran basliklari
        { "Cihazlar", "Devices" },
        { "Paketler", "Packages" },
        { "Araçlar", "Tools" },
        { "TWRP", "TWRP" },
        { "ROM ADB No-Auth", "ROM ADB No-Auth" },
        { "ROM Zip Ekle...", "Add ROM Zip..." },
        { "Listeyi Temizle", "Clear List" },
        { "Seçileni Kaldır", "Remove Selected" },
        { "Tuş İstemini Kaldır", "Remove Key Prompt" },
        { "Tam Doğrulama", "Full Verification" },
        { "Hedef Varsa Üzerine Yaz", "Overwrite Existing Output" },
        { "Bitince Klasörü Aç", "Open Folder When Done" },
        { "Uygulamalar (APK)", "Apps (APK)" },
        { "APK Düzenle", "APK Editor" },
        { "APK Kutusu", "APK Box" },
        { "Recovery Yükle", "Install Recovery" },
        { "Bootloader", "Bootloader" },
        { "Bölümler", "Partitions" },
        { "Terminal / Logcat", "Terminal / Logcat" },
        { "Download Modu (Odin)", "Download Mode (Odin)" },
        { "Dosya Gezgini", "File Explorer" },
        { "Root Araçları", "Root Tools" },
        { "Yedek Yönetimi", "Backup Manager" },
        { "İşlem Geçmişi", "Operation History" },
        { "Modüller", "Modules" },
        { "Performans", "Performance" },
        { "Hesaplar", "Accounts" },
        { "Ayarlar", "Settings" },

        // Arac kartlari
        { "Hızlı Temizlik", "Quick Clean" },
        { "Çözünürlük", "Resolution" },
        { "Yazı Boyutu", "Font Size" },
        { "AOD Aç/Kapat", "AOD On/Off" },
        { "Dressroom Aç/Kapat", "Dressroom On/Off" },
        { "Cihaz Durumu", "Device Status" },
        { "Yeniden Başlat", "Reboot" },
        { "Reklam Engelleme (DNS)", "Ad Blocking (DNS)" },
        { "TWRP: Yedekle", "TWRP: Backup" },
        { "TWRP: Cache Temizle", "TWRP: Clear Cache" },
        { "TWRP: Dosya Yükle", "TWRP: Upload File" },
        { "Gizli Kodlar", "Secret Codes" },
        { "Ekran Görüntüsü Al", "Take Screenshot" },
        { "Ekran Yansıt (scrcpy)", "Mirror Screen (scrcpy)" },
        { "Başlat", "Start" },
        { "Firmware Bilgisi Sorgula", "Query Firmware Info" },
        { "Samfw.com'da Firmware Ara", "Search Firmware on Samfw.com" },
        { "Animasyonları Kapat (0x)", "Disable Animations (0x)" },
        { "Animasyonları Hızlandır (0.5x)", "Speed Up Animations (0.5x)" },
        { "Animasyonları Fabrikaya Döndür (1x)", "Reset Animations (1x)" },

        // Butonlar / etiketler
        { "Uygula", "Apply" },
        { "İptal", "Cancel" },
        { "Tamam", "OK" },
        { "Tüm Reklamları Kapat", "Disable All Ads" },
        { "Komutlar (Ctrl+K)", "Commands (Ctrl+K)" },
        { "Aç", "Enable" },
        { "Kapat", "Close" },
        { "Devre Dışı", "Disable" },
        { "Dondur", "Freeze" },
        { "Çöz", "Unfreeze" },
        { "İzinler", "Permissions" },
        { "Kaydet", "Save" },
        { "Yükle", "Load" },
        { "Sil", "Delete" },
        { "Dışa Aktar", "Export" },
        { "Yenile", "Refresh" },
        { "Tümünü Seç", "Select All" },
        { "Yeni Cihaz Bağla", "Connect New Device" },
        { "Listeyi Yenile", "Refresh List" },
        { "Depolama", "Storage" },
        { "Kök", "Filesystem Root" },
        { "Gözat", "Browse" },
        { "Temizle", "Clear" },
        { "Kopyala", "Copy" },
        { "Cihaza Kur", "Install to Device" },
        { "Klasörü Aç", "Open Folder" },
        { "Seç...", "Select..." },
        { "Geri Al", "Undo" },
        { "Geçmiş", "History" },
        { "Gizle", "Hide" },
        { "Seçileni İndir", "Download Selected" },
        { "Sürümleri Getir", "Fetch Versions" },
        { "Yukarı", "Up" },
        { "PC'ye Çek", "Pull to PC" },
        { "Telefona Gönder", "Send to Phone" },
        { "Yeni Klasör", "New Folder" },
        { "Yeniden Adlandır", "Rename" },
        { "Git", "Go" },
        { "Çalıştır", "Run" },
        { "Logcat Al", "Get Logcat" },
        { "Canlı Akış", "Live Stream" },
        { "Akışı Durdur", "Stop Stream" },
        { "Tüm Cihazlarda", "On All Devices" },
        { "Seçilenleri Uygula", "Apply Selected" },
        { "Hiçbirini Seçme", "Select None" },
        { "Tüm Cihazlara Uygula", "Apply to All Devices" },
        { "Güncelleme Kontrolü", "Check Updates" },
        { "Kritik Seç", "Select Critical" },
        { "Doğrula", "Verify" },
        { "Tümünü Doğrula", "Verify All" },
        { "Geri Yükle", "Restore" },
        { "İndir", "Download" },
        { "Raporu Kopyala", "Copy Report" },
        { "Düzenle (APKEditor)", "Edit (APKEditor)" },
        { "Derle", "Build" },
        { "Smali Aç", "Open Smali" },
        { "Smali Derle", "Build Smali" },
        { "İmzala", "Sign" },
        { "APKS Geri Yükle", "Restore APKS" },
        { "Cihazı Bul", "Find Device" },
        { "PIT Oku", "Read PIT" },
        { "Yeniden Başlat...", "Reboot..." },
        { "IMG Yaz...", "Write IMG..." },
        { "İçeriği Göster", "Show Contents" },
        { "Yuvaları Yaz...", "Write Slots..." },
        { "PIT Tablosu", "PIT Table" },
        { "MD5 Doğrula", "Verify MD5" },
        { "Download Moduna Al", "Enter Download Mode" },
        { "Cihaz Bilgisi", "Device Info" },
        { "Tara / Yenile", "Scan / Refresh" },
        { "Fastboot İle Yükle", "Flash with Fastboot" },
        { "Root İle Yükle (Dd)", "Flash with Root (dd)" },
        { "/Sdcard'a Gönder", "Send to /sdcard" },
        { "Odin .Tar Hazırla", "Prepare Odin .tar" },
        { "Download Modu", "Download Mode" },
        { "Odin'i Aç", "Open Odin" },
        { "Recovery'yi Yedekle", "Back up Recovery" },
        { "Farklı Modelleri De Göster", "Show Other Models" },

        // Filtre cipleri
        { "Tümü", "All" },
        { "Reklam", "Ads" },
        { "Uygulama", "App" },
        { "Değişenler", "Changed" },
        { "Riskli", "Risky" },
        { "Kaldırılan", "Removed" },

        // Ekran ici etiketler
        { "Bağlı Cihazlar", "Connected Devices" },
        { "Yazma Yuvaları (Odin Tarzı)", "Write Slots (Odin-style)" },
        { "Desteklenen Modlar", "Supported Modes" },
        { "Panel Modları", "Panel Modes" },
        { "Ölçek Değeri:", "Scale Value:" },
        { "Elle Giriş", "Manual Entry" },
        { "Cihaz Kimliği Değiştir", "Device ID Change" },
        { "Addon Zip (Dil/Locale)", "Addon Zip (Language/Locale)" },
        { "TWRP Addon Zip (Dil/Locale)", "TWRP Addon Zip (Language/Locale)" },
        { "Yedek Al", "Backup" },
        { "Tara", "Scan" },
        { "Özel (Elle Gir)", "Custom (Manual)" },
        { "Hedef Model", "Target Model" },
        { "Mevcut Kimlik", "Current Identity" },

        // Wi-Fi şifreleri ekranı
        { "Wi-Fi Şifreleri", "Wi-Fi Passwords" },
        { "Ağ ara (SSID)...", "Search network (SSID)..." },
        { "SSID", "SSID" },
        { "Şifre", "Password" },
        { "Güvenlik", "Security" },
        { "Kaynak", "Source" },
        { "Wi-Fi Şifrelerini Al", "Get Wi-Fi Passwords" },
        { "Tümünü Kopyala", "Copy All" },
        { "Seçileni Kopyala", "Copy Selected" },
        { "Dışa Aktar...", "Export..." },
        { "Yedekten Geri Yükle...", "Restore from Backup..." },
        { "Yedekten Geri Yükle", "Restore from Backup" },
        { "Wi-Fi'yi Yeniden Başlat", "Restart Wi-Fi" },
        { "Yedek Klasörünü Aç", "Open Backup Folder" },
        { "Seçileni Kopyala (SSID + Şifre)", "Copy Selected (SSID + Password)" },
        { "Seçilenlerin Sadece Şifresini Kopyala", "Copy Only Passwords of Selected" },
        { "Seçilenlerin Sadece SSID'sini Kopyala", "Copy Only SSIDs of Selected" },
        { "Wi-Fi şifrelerini dışa aktar", "Export Wi-Fi passwords" },
        { "Geri yüklenecek Wi-Fi yedek klasörünü seçin (manifest.txt içeren)", "Select the Wi-Fi backup folder to restore (containing manifest.txt)" },
        { "Wi-Fi Yedeğini Geri Yükle", "Restore Wi-Fi Backup" },
        { "Telefona Yaz...", "Write to Phone..." },
        { "Seçilenleri Telefona Yaz...", "Write Selected to Phone..." },
        { "Tümünü Telefona Yaz...", "Write All to Phone..." },
        { "Telefona yazma başlatıldı...", "Writing to phone..." },
        { "Hedef yapılandırma okunuyor...", "Reading target configuration..." },
        { "Ağlar hazırlanıyor...", "Preparing networks..." },
        { "Telefona yazılıyor...", "Writing to phone..." },
        { "Mevcut yapılandırma okunuyor...", "Reading current configuration..." },
        { "Cihaz yeniden başlatılıyor...", "Rebooting device..." },
        { "Cihazın açılması bekleniyor...", "Waiting for device to boot..." },
        { "Wi-Fi şifrelerini almak için 'Wi-Fi Şifrelerini Al' düğmesine basın.", "Press 'Get Wi-Fi Passwords' to read saved Wi-Fi passwords." },
        { "Root (Magisk/KernelSU) veya TWRP gerekir; TWRP'de /data şifresi açılmış olmalı.", "Requires root (Magisk/KernelSU) or TWRP; /data must be decrypted in TWRP." },
        { "Cihaz seçilmedi - üstten cihaz seçin.", "No device selected - select a device above." },
        { "Hazır", "Ready" },
        { "Taranıyor...", "Scanning..." },
        { "Okunamadı", "Read failed" },
        { "Root/TWRP kontrol ediliyor...", "Checking root/TWRP..." },
        { "Mevcut yapılandırma yedekleniyor...", "Backing up current configuration..." },
        { "Geri yükleme başlatıldı...", "Restore started..." },
        { "Geri yüklenecek:", "Restoring:" },
        { "Wi-Fi kapatılıyor...", "Disabling Wi-Fi..." },
        { "Wi-Fi açılıyor...", "Enabling Wi-Fi..." },
        { "Geri yükleniyor", "Restoring" },
        { "Wi-Fi yeniden başlatılıyor...", "Restarting Wi-Fi..." },
        { "Wi-Fi kapatılıp yeniden açılacak. Devam edilsin mi?", "Wi-Fi will be turned off and on again. Continue?" },
        { "Root/TWRP yok - Wi-Fi şifreleri okunamaz. Root veya TWRP gerekir.", "No root/TWRP - Wi-Fi passwords cannot be read. Root or TWRP is required." },
        { "Wi-Fi yapılandırma dosyası bulunamadı/okunamadı.", "Wi-Fi configuration file not found/unreadable." },
        { "Wi-Fi yedekleri cihaza geri yüklenecek:", "Wi-Fi backups will be restored to the device:" },
        { "Önce cihazdaki mevcut Wi-Fi yapılandırması otomatik olarak PC'ye yedeklenecek.", "The current Wi-Fi configuration on the device will be backed up to the PC first." },
        { "UYARI: Yanlış veya başka cihaza ait yedek Wi-Fi ayarlarını bozabilir. İşlem sırasında telefonu kapatmayın.", "WARNING: A wrong backup or one from another device may break Wi-Fi settings. Do not turn off the phone during the operation." },
        { "Devam edilsin mi?", "Continue?" },
        // Wi-Fi ADB ekrani
        { "1) USB'den Wi-Fi'ye (root gerekmez)", "1) USB to Wi-Fi (no root required)" },
        { "2) Kablosuz Hata Ayıklama (Android 11+)", "2) Wireless Debugging (Android 11+)" },
        { "ADB Cihazlarını Yenile", "Refresh ADB Devices" },
        { "Adres:", "Address:" },
        { "Bağlan", "Connect" },
        { "Bağlantı:", "Connection:" },
        { "Bul", "Find" },
        { "Cihaz yetkisiz: telefonda USB hata ayıklama iznini onaylayın.", "Device unauthorized: approve the USB debugging prompt on the phone." },
        { "Durum okunuyor...", "Reading status..." },
        { "Durumu Yenile", "Refresh Status" },
        { "Eşleştir", "Pair" },
        { "Eşleştir:", "Pair:" },
        { "Geliştirici Seçenekleri Ayarları", "Developer Options Settings" },
        { "Geliştirici Seçeneklerini Aç", "Enable Developer Options" },
        { "IP:bağlantı portu", "IP:connection port" },
        { "IP:eşleştirme portu", "IP:pairing port" },
        { "IP:port (örn. 192.168.1.27:5555)", "IP:port (e.g. 192.168.1.27:5555)" },
        { "İşlem sürüyor; önce bitmesini bekleyin.", "Operation in progress; wait for it to finish first." },
        { "Kablosuz Hata Ayıklama Ayarları", "Wireless Debugging Settings" },
        { "Kablosuz Hata Ayıklamayı Aç", "Enable Wireless Debugging" },
        { "Kablosuz Hata Ayıklamayı Kapat", "Disable Wireless Debugging" },
        { "Kod", "Code" },
        { "mDNS taranıyor...", "Scanning mDNS..." },
        { "Önce cihaz seçin.", "Select a device first." },
        { "Önce 'Eşleştir', sonra 'Bağlan'. Portlar dinamiktir; 'Bul' mDNS ile bulur.\nKablosuz hata ayıklama ekranı açıkken telefon portunu duyurur.", "First 'Pair', then 'Connect'. Ports are dynamic; 'Find' locates them via mDNS.\nThe phone advertises its port while Wireless debugging is open." },
        { "Port 5555 veya 8080 olabilir (özel port da yazılabilir).\nKlasik ADB şifreli değildir; güvenilmeyen ağda kullanmayın.\nİş bitince 'Wi-Fi Bağlantısını Kes / USB'ye Dön' deyin.", "Port can be 5555 or 8080 (a custom port may also be entered).\nClassic ADB is not encrypted; do not use it on untrusted networks.\nWhen done, click 'Disconnect Wi-Fi / Return to USB'." },
        { "Port:", "Port:" },
        { "Root gerekmez. Telefonda Geliştirici seçenekleri > Kablosuz hata ayıklama\naçık olmalı; 'Cihazları eşleştir' ekranındaki kodu girin.", "No root required. On the phone, Developer options > Wireless debugging\nmust be on; enter the code shown on the 'Pair device' screen." },
        { "Telefon USB ile bağlı ve USB hata ayıklama açık olmalı.\nadbd seçilen portta Wi-Fi üzerinden dinlemeye başlar.", "The phone must be connected via USB with USB debugging enabled.\nadbd starts listening over Wi-Fi on the selected port." },
        { "Wi-Fi ADB ve Geliştirici Seçenekleri", "Wi-Fi ADB and Developer Options" },
        { "Wi-Fi ADB'yi Başlat (USB)", "Start Wi-Fi ADB (USB)" },
        { "Wi-Fi Bağlantısını Kes / USB'ye Dön", "Disconnect Wi-Fi / Return to USB" },
    };

    public static void Yukle()
    {
        string d;
        bool kayitli = Tema.Ayarlar.TryGetValue("dil", out d) && d.Length > 0 && d != "auto";
        if (kayitli)
            Secili = d.ToLowerInvariant().StartsWith("en") ? "en" : "tr";
        else
            // First run / auto: Turkish Windows -> Turkish; every other UI language -> English.
            Secili = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";
    }

    public static string Cevir(string tr)
    {
        if (Secili == "en" && tr != null)
        {
            string v;
            if (en.TryGetValue(tr, out v)) return v;
        }
        return tr;
    }

    public static void Ayarla(string dil, string kok)
    {
        if (dil == "auto")
        {
            Secili = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "tr" ? "tr" : "en";
            Tema.Ayarlar["dil"] = "auto";
        }
        else
        {
            Secili = dil == "en" ? "en" : "tr";
            Tema.Ayarlar["dil"] = Secili;
        }
        Tema.AyarlariKaydet(kok);
    }
}
