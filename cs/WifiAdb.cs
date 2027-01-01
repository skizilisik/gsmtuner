// SPDX-License-Identifier: GPL-3.0-only
// Wi-Fi ADB motoru: adres/port ayristirma, mDNS kayitlari, adb cihaz/ayar cikti cozumleme.
// Bu sinif cihazda degisiklik yapmaz; yalnizca metin ayristirma ve dogrulama yardimcilari sunar.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;

class WifiAdbCihaz
{
    public string Seri = "";
    public string Durum = "";
    public string Host = "";
    public int Port;
}

class WifiAdbMdnsKayit
{
    public string Ad = "";
    public string Hizmet = "";
    public string Hedef = "";
    public string Host = "";
    public int Port;
}

static class WifiAdb
{
    public const int VarsayilanPort = 5555;
    public const int ProxyPort = 8080; // adb tcpip icin yaygin alternatif port (HTTP proxy degildir)

    public static bool Ipv4Mu(string s)
    {
        if (string.IsNullOrEmpty(s)) return false;
        string[] p = s.Trim().Split('.');
        if (p.Length != 4) return false;
        for (int i = 0; i < 4; i++)
        {
            int v;
            if (!int.TryParse(p[i], NumberStyles.None, CultureInfo.InvariantCulture, out v)) return false;
            if (v < 0 || v > 255) return false;
            if (p[i].Length > 1 && p[i][0] == '0') return false;
        }
        return true;
    }

    public static bool PortGecerli(string metin, out int port)
    {
        port = 0;
        if (string.IsNullOrEmpty(metin)) return false;
        string t = metin.Trim();
        if (!int.TryParse(t, NumberStyles.None, CultureInfo.InvariantCulture, out port)) return false;
        if (port < 1024 || port > 65535) return false;
        if (port == 5037) return false; // PC adb sunucu portu
        return true;
    }

    public static bool HedefAyristir(string metin, out string host, out int port)
    {
        host = "";
        port = 0;
        if (string.IsNullOrEmpty(metin)) return false;
        string t = metin.Trim();
        Match m = Regex.Match(t, "^([A-Za-z0-9](?:[A-Za-z0-9._-]*[A-Za-z0-9])?):(\\d{1,5})$");
        if (!m.Success) return false;
        string h = m.Groups[1].Value;
        int p;
        if (!int.TryParse(m.Groups[2].Value, NumberStyles.None, CultureInfo.InvariantCulture, out p)) return false;
        if (p < 1 || p > 65535) return false;
        if (Regex.IsMatch(h, "^\\d+(?:\\.\\d+){3}$") && !Ipv4Mu(h)) return false;
        host = h;
        port = p;
        return true;
    }

    public static string HedefBirlestir(string host, int port)
    {
        return (host ?? "").Trim() + ":" + port.ToString(CultureInfo.InvariantCulture);
    }

    // "ip:port" veya "host:port" seri adini birlestirir; degilse false.
    public static bool SeriHedefMi(string seri, out string host, out int port)
    {
        return HedefAyristir(seri, out host, out port);
    }

    public static string IpCikar(string cikti)
    {
        if (string.IsNullOrEmpty(cikti)) return "";
        string yedek = "";
        string[] satirlar = cikti.Replace("\r", "").Split('\n');
        foreach (string satir in satirlar)
        {
            Match m = Regex.Match(satir, @"\binet\s+(?:addr:)?(\d{1,3}(?:\.\d{1,3}){3})");
            if (!m.Success) continue;
            string ip = m.Groups[1].Value;
            if (!Ipv4Mu(ip) || ip.StartsWith("127.")) continue;
            if (satir.IndexOf("wlan", StringComparison.OrdinalIgnoreCase) >= 0) return ip;
            if (yedek.Length == 0) yedek = ip;
        }
        return yedek;
    }

    public static string Alan(string cikti, string bas, string son)
    {
        if (string.IsNullOrEmpty(cikti) || string.IsNullOrEmpty(bas)) return "";
        int i = cikti.IndexOf(bas, StringComparison.Ordinal);
        if (i < 0) return "";
        int start = i + bas.Length;
        if (start >= cikti.Length) return "";
        if (string.IsNullOrEmpty(son)) return cikti.Substring(start);
        int j = cikti.IndexOf(son, start, StringComparison.Ordinal);
        if (j < 0) return cikti.Substring(start);
        return cikti.Substring(start, j - start);
    }

    public static string IlkDeger(string metin)
    {
        if (string.IsNullOrEmpty(metin)) return "";
        string[] satirlar = metin.Replace("\r", "").Split('\n');
        foreach (string satir in satirlar)
        {
            string t = (satir ?? "").Trim();
            if (t.Length > 0) return t;
        }
        return "";
    }

    public static string AyarDegeri(string metin)
    {
        string v = IlkDeger(metin);
        if (v.Length == 0) return "";
        if (string.Equals(v, "null", StringComparison.OrdinalIgnoreCase)) return "null";
        if (v == "1" || v == "0") return v;
        if (Regex.IsMatch(v, "(?i)error|exception|denied|permission|not found")) return "";
        return v;
    }

    public static string AyarGoster(string deger)
    {
        if (deger == "1") return "Açık";
        if (deger == "0") return "Kapalı";
        if (deger == "null") return "Kapalı (tanımsız)";
        if (string.IsNullOrEmpty(deger)) return "okunamadı";
        return deger;
    }

    public static List<WifiAdbCihaz> CihazlariAyristir(string cikti)
    {
        var liste = new List<WifiAdbCihaz>();
        if (string.IsNullOrEmpty(cikti)) return liste;
        string[] satirlar = cikti.Replace("\r", "").Split('\n');
        foreach (string satir in satirlar)
        {
            string t = (satir ?? "").Trim();
            if (t.Length == 0) continue;
            if (t.StartsWith("List of devices", StringComparison.OrdinalIgnoreCase)) continue;
            if (t.StartsWith("*", StringComparison.Ordinal)) continue;
            string[] p = Regex.Split(t, "\\s+");
            if (p.Length < 2) continue;
            string seri = p[0];
            string durum = p[1].ToLowerInvariant();
            if (durum.Length == 0) continue;
            var c = new WifiAdbCihaz();
            c.Seri = seri;
            c.Durum = durum;
            string h;
            int port;
            if (HedefAyristir(seri, out h, out port))
            {
                c.Host = h;
                c.Port = port;
            }
            liste.Add(c);
        }
        return liste;
    }

    public static string CihazDurumuBul(string devicesCikti, string seri)
    {
        if (string.IsNullOrEmpty(seri)) return "";
        foreach (var c in CihazlariAyristir(devicesCikti))
        {
            if (string.Equals(c.Seri, seri, StringComparison.OrdinalIgnoreCase))
                return c.Durum;
        }
        return "";
    }

    public static List<WifiAdbMdnsKayit> MdnsKayitlari(string cikti)
    {
        var liste = new List<WifiAdbMdnsKayit>();
        if (string.IsNullOrEmpty(cikti)) return liste;
        string[] satirlar = cikti.Replace("\r", "").Split('\n');
        foreach (string satir in satirlar)
        {
            string t = (satir ?? "").Trim();
            if (t.Length == 0) continue;
            if (t.StartsWith("List of discovered", StringComparison.OrdinalIgnoreCase)) continue;
            if (t.StartsWith("*", StringComparison.Ordinal)) continue;
            string[] p = Regex.Split(t, "\\s+");
            if (p.Length < 3) continue;
            string ad = p[p.Length - 3];
            string hizmet = p[p.Length - 2];
            string hedef = p[p.Length - 1];
            if (hizmet.Length == 0 || hizmet[0] != '_') continue;
            string h;
            int port;
            if (!HedefAyristir(hedef, out h, out port)) continue;
            var k = new WifiAdbMdnsKayit();
            k.Ad = ad;
            k.Hizmet = hizmet;
            k.Hedef = h;
            k.Host = h;
            k.Port = port;
            k.Hedef = HedefBirlestir(h, port);
            liste.Add(k);
        }
        return liste;
    }

    // Once hizmet sirasina gore tercih edilen IP'yi arar; yoksa ilk bulunan kaydi dondurur.
    public static bool MdnsBul(string cikti, string[] hizmetler, string tercihIp, out string hedef, out string hizmet, out string ad)
    {
        hedef = "";
        hizmet = "";
        ad = "";
        List<WifiAdbMdnsKayit> kayitlar = MdnsKayitlari(cikti);
        if (kayitlar.Count == 0 || hizmetler == null) return false;
        string tercih = (tercihIp ?? "").Trim();
        if (tercih.Length > 0)
        {
            foreach (string h in hizmetler)
            {
                foreach (var k in kayitlar)
                {
                    if (!string.Equals(k.Hizmet, h, StringComparison.OrdinalIgnoreCase)) continue;
                    if (!string.Equals(k.Host, tercih, StringComparison.OrdinalIgnoreCase)) continue;
                    hedef = k.Hedef; hizmet = k.Hizmet; ad = k.Ad;
                    return true;
                }
            }
        }
        foreach (string h in hizmetler)
        {
            foreach (var k in kayitlar)
            {
                if (!string.Equals(k.Hizmet, h, StringComparison.OrdinalIgnoreCase)) continue;
                hedef = k.Hedef; hizmet = k.Hizmet; ad = k.Ad;
                return true;
            }
        }
        return false;
    }

    public static bool TcpipBasarili(string cikti)
    {
        if (string.IsNullOrEmpty(cikti)) return false;
        if (cikti.IndexOf("restarting in tcp mode", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        if (cikti.IndexOf("restarting in tcp mode port", StringComparison.OrdinalIgnoreCase) >= 0) return true;
        return false;
    }

    public static bool UsbBasarili(string cikti)
    {
        if (string.IsNullOrEmpty(cikti)) return false;
        return cikti.IndexOf("restarting in usb mode", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool PairBasarili(string cikti)
    {
        if (string.IsNullOrEmpty(cikti)) return false;
        return cikti.IndexOf("successfully paired", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    public static bool AmStartBasarili(string cikti)
    {
        if (string.IsNullOrEmpty(cikti)) return false;
        if (cikti.IndexOf("Starting: Intent", StringComparison.OrdinalIgnoreCase) < 0) return false;
        if (Regex.IsMatch(cikti, "(?i)\\bError:|Exception|does not exist|Permission Denial|unable to resolve|not found")) return false;
        return true;
    }
}
