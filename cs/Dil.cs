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
        { "Firmware Bilgisi Sorgula", "Query Firmware Info" },
        { "Samfw.com'da Firmware Ara", "Search Firmware on Samfw.com" },
        { "Animasyonları Kapat (0x)", "Disable Animations (0x)" },
        { "Animasyonları Hızlandır (0.5x)", "Speed Up Animations (0.5x)" },
        { "Animasyonları Fabrikaya Döndür (1x)", "Reset Animations (1x)" }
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
