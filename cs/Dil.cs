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
    };

    public static void Yukle()
    {
        string d;
        if (Tema.Ayarlar.TryGetValue("dil", out d) && d.Length > 0)
            Secili = d.ToLowerInvariant().StartsWith("en") ? "en" : "tr";
        else
            Secili = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "en" ? "en" : "tr";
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
        Secili = dil == "en" ? "en" : "tr";
        Tema.Ayarlar["dil"] = Secili;
        Tema.AyarlariKaydet(kok);
    }
}
