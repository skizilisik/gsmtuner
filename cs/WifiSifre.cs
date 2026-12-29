// SPDX-License-Identifier: GPL-3.0-only
// Wi-Fi kayitli ag sifreleri: WifiConfigStore.xml / wpa_supplicant.conf ayristirma,
// rapor (TXT/CSV/JSON) ve kopyalama yardimcilari. Motor cihaza hicbir sey yazmaz.

using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

class WifiAg
{
    public string Ssid = "";
    public string Sifre = "";
    public string Guvenlik = "";
    public string Kaynak = "";
    public string Not = "";

    public bool SifreVar { get { return !string.IsNullOrEmpty(Sifre); } }
}

static class WifiSifre
{
    // Android 11+ (apexdata), Android 10 ve eski wpa_supplicant sirasi.
    public static readonly string[] AdayYollar = new string[]
    {
        "/data/misc/apexdata/com.android.wifi/WifiConfigStore.xml",
        "/data/misc/wifi/WifiConfigStore.xml",
        "/data/misc/wifi/wpa_supplicant.conf"
    };

    static readonly Regex XmlCfgRx = new Regex(@"<WifiConfiguration\b[^>]*>(.*?)</WifiConfiguration\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex XmlStrRx = new Regex(@"<string\s+name\s*=\s*""([^""]+)""[^>]*>(.*?)</string\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex WpaNetRx = new Regex(@"network\s*=\s*\{(.*?)\}", RegexOptions.Singleline | RegexOptions.IgnoreCase | RegexOptions.Compiled);
    static readonly Regex WpaSatirRx = new Regex(@"^\s*([A-Za-z0-9_]+)\s*=\s*(.*?)\s*$", RegexOptions.Compiled);
    static readonly Regex Hex64Rx = new Regex(@"^[0-9a-fA-F]{64}$", RegexOptions.Compiled);

    public static bool BilinenYolMu(string yol)
    {
        if (string.IsNullOrEmpty(yol)) return false;
        foreach (var y in AdayYollar)
            if (string.Equals(y, yol, StringComparison.Ordinal)) return true;
        return false;
    }

    public static string YolEtiketi(string yol)
    {
        if (yol == null) return "";
        if (yol.IndexOf("/apexdata/", StringComparison.Ordinal) >= 0) return "apexdata";
        if (yol.EndsWith("/WifiConfigStore.xml", StringComparison.Ordinal)) return "WifiConfigStore";
        if (yol.EndsWith("/wpa_supplicant.conf", StringComparison.Ordinal)) return "wpa_supplicant";
        return yol;
    }

    static string XmlCoz(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.IndexOf('&') < 0) return s;
        return s.Replace("&lt;", "<").Replace("&gt;", ">").Replace("&quot;", "\"").Replace("&apos;", "'").Replace("&amp;", "&");
    }

    static string XmlDeger(string ham)
    {
        if (ham == null) return "";
        string s = XmlCoz(ham).Trim();
        if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
            s = s.Substring(1, s.Length - 2);
        return s;
    }

    static string ConfigKeySsid(string ham)
    {
        if (ham == null) return "";
        string s = XmlCoz(ham).Trim();
        if (s.Length == 0) return "";
        if (s[0] != '"') return "";
        var sb = new StringBuilder();
        for (int i = 1; i < s.Length; i++)
        {
            char c = s[i];
            if (c == '\\' && i + 1 < s.Length) { sb.Append(s[i + 1]); i++; continue; }
            if (c == '"') break;
            sb.Append(c);
        }
        return sb.ToString();
    }

    static string GuvenlikBelirle(string keyMgmt, string sifre, bool wep)
    {
        string k = (keyMgmt ?? "").Trim().ToUpperInvariant();
        if (k.IndexOf("WPA_PSK", StringComparison.Ordinal) >= 0 || k.IndexOf("WPA2", StringComparison.Ordinal) >= 0)
        {
            if (k.IndexOf("SAE", StringComparison.Ordinal) >= 0) return "WPA2/WPA3";
            return "WPA/WPA2";
        }
        if (k.IndexOf("SAE", StringComparison.Ordinal) >= 0) return "WPA3 (SAE)";
        if (k.IndexOf("WPA3", StringComparison.Ordinal) >= 0) return "WPA3";
        if (k.IndexOf("IEEE8021X", StringComparison.Ordinal) >= 0 || k.IndexOf("EAP", StringComparison.Ordinal) >= 0) return "Kurumsal (EAP)";
        if (k.IndexOf("WPA", StringComparison.Ordinal) >= 0) return "WPA/WPA2";
        if (k.IndexOf("WEP", StringComparison.Ordinal) >= 0 || wep) return "WEP";
        if (k.IndexOf("NONE", StringComparison.Ordinal) >= 0) return "Açık";
        if (k.Length == 0) return string.IsNullOrEmpty(sifre) ? "Açık" : "WPA/WPA2";
        return keyMgmt.Trim();
    }

    static string NotBelirle(string guvenlik, string sifre, string pskHam, bool pskTirnakli)
    {
        if (guvenlik.IndexOf("EAP", StringComparison.OrdinalIgnoreCase) >= 0)
            return "Kurumsal ağ: şifre cihazda saklanmaz";
        if (string.IsNullOrEmpty(sifre))
        {
            if (guvenlik == "Açık") return "Şifre yok";
            return "Şifre bulunamadı";
        }
        if (!pskTirnakli && pskHam != null && Hex64Rx.IsMatch(pskHam))
            return "64 haneli PSK özeti (ham anahtar)";
        return "";
    }

    static void XmlAyristir(string icerik, string kaynak, List<WifiAg> sonuc)
    {
        foreach (Match m in XmlCfgRx.Matches(icerik))
        {
            string blok = m.Groups[1].Value;
            var alan = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (Match sm in XmlStrRx.Matches(blok))
                alan[sm.Groups[1].Value.Trim()] = sm.Groups[2].Value;

            string ssidHam = Al(alan, "SSID");
            string ssid = XmlDeger(ssidHam);
            if (ssid.Length == 0)
            {
                string ck = Al(alan, "ConfigKey");
                ssid = ConfigKeySsid(ck);
            }
            if (ssid.Length == 0) continue;

            string keyMgmt = XmlDeger(Al(alan, "KeyMgmt"));
            string psk = XmlDeger(Al(alan, "PreSharedKey"));
            bool wep = false;
            if (psk.Length == 0)
            {
                string wepKeys = XmlDeger(Al(alan, "WEPKeys"));
                if (wepKeys.Length > 0)
                {
                    // WEPKeys bazi surumlerde "{ \"key\" }" veya "\"key\"" seklinde olabilir
                    string temiz = wepKeys.Trim();
                    if (temiz.StartsWith("{") && temiz.EndsWith("}")) temiz = temiz.Substring(1, temiz.Length - 2).Trim();
                    if (temiz.StartsWith("\"") && temiz.EndsWith("\"") && temiz.Length >= 2) temiz = temiz.Substring(1, temiz.Length - 2);
                    int virgul = temiz.IndexOf(',');
                    if (virgul >= 0) temiz = temiz.Substring(0, virgul).Trim().Trim('"');
                    psk = temiz;
                    wep = psk.Length > 0;
                }
            }
            string guvenlik = GuvenlikBelirle(keyMgmt, psk, wep);
            var ag = new WifiAg();
            ag.Ssid = ssid;
            ag.Sifre = psk;
            ag.Guvenlik = guvenlik;
            ag.Kaynak = kaynak ?? "";
            ag.Not = NotBelirle(guvenlik, psk, psk, true);
            sonuc.Add(ag);
        }
    }

    static string Al(Dictionary<string, string> d, string anahtar)
    {
        string v;
        return d.TryGetValue(anahtar, out v) ? (v ?? "") : "";
    }

    static string WpaDeger(string ham, out bool tirnakli)
    {
        tirnakli = false;
        string s = (ham ?? "").Trim();
        if (s.Length >= 2 && s[0] == '"' && s[s.Length - 1] == '"')
        {
            tirnakli = true;
            string ic = s.Substring(1, s.Length - 2);
            var sb = new StringBuilder();
            for (int i = 0; i < ic.Length; i++)
            {
                char c = ic[i];
                if (c == '\\' && i + 1 < ic.Length && (ic[i + 1] == '"' || ic[i + 1] == '\\'))
                {
                    sb.Append(ic[i + 1]);
                    i++;
                    continue;
                }
                sb.Append(c);
            }
            return sb.ToString();
        }
        return s;
    }

    static void WpaAyristir(string icerik, string kaynak, List<WifiAg> sonuc)
    {
        foreach (Match m in WpaNetRx.Matches(icerik))
        {
            string blok = m.Groups[1].Value;
            string ssid = "", psk = "", keyMgmt = "", pskHam = "";
            bool pskTirnakli = true, wep = false;
            foreach (string satirHam in blok.Split('\n'))
            {
                string satir = (satirHam ?? "").Trim();
                if (satir.Length == 0 || satir.StartsWith("#")) continue;
                var sm = WpaSatirRx.Match(satir);
                if (!sm.Success) continue;
                string k = sm.Groups[1].Value;
                string raw = sm.Groups[2].Value;
                bool tirnakli;
                string v = WpaDeger(raw, out tirnakli);
                if (string.Equals(k, "ssid", StringComparison.OrdinalIgnoreCase)) ssid = v;
                else if (string.Equals(k, "psk", StringComparison.OrdinalIgnoreCase)) { psk = v; pskHam = v; pskTirnakli = tirnakli; }
                else if (string.Equals(k, "key_mgmt", StringComparison.OrdinalIgnoreCase)) keyMgmt = v;
                else if (string.Equals(k, "wep_key0", StringComparison.OrdinalIgnoreCase) && psk.Length == 0) { psk = v; pskHam = v; pskTirnakli = tirnakli; wep = true; }
            }
            // key_mgmt satiri ssid'den sonra gelmis olabilir; guvenligi simdi hesapla
            if (string.Equals(keyMgmt, "NONE", StringComparison.OrdinalIgnoreCase) && psk.Length == 0) wep = false;
            if (ssid.Length == 0) continue;
            string guvenlik = GuvenlikBelirle(keyMgmt, psk, wep);
            var ag = new WifiAg();
            ag.Ssid = ssid;
            ag.Sifre = psk;
            ag.Guvenlik = guvenlik;
            ag.Kaynak = kaynak ?? "";
            ag.Not = NotBelirle(guvenlik, psk, pskHam, pskTirnakli);
            sonuc.Add(ag);
        }
    }

    public static List<WifiAg> Ayristir(string icerik, string kaynak)
    {
        var sonuc = new List<WifiAg>();
        if (string.IsNullOrEmpty(icerik)) return sonuc;
        if (icerik.IndexOf("<WifiConfiguration", StringComparison.OrdinalIgnoreCase) >= 0)
            XmlAyristir(icerik, kaynak, sonuc);
        else if (icerik.IndexOf("network", StringComparison.OrdinalIgnoreCase) >= 0 && icerik.IndexOf('{') >= 0)
            WpaAyristir(icerik, kaynak, sonuc);
        return sonuc;
    }

    public static List<WifiAg> Birlestir(IEnumerable<WifiAg> aglar)
    {
        var sonuc = new List<WifiAg>();
        if (aglar == null) return sonuc;
        foreach (var a in aglar)
        {
            if (a == null || string.IsNullOrEmpty(a.Ssid)) continue;
            int idx = -1;
            for (int i = 0; i < sonuc.Count; i++)
            {
                if (!string.Equals(sonuc[i].Ssid, a.Ssid, StringComparison.OrdinalIgnoreCase)) continue;
                if (string.Equals(sonuc[i].Sifre ?? "", a.Sifre ?? "", StringComparison.Ordinal)) { idx = i; break; }
                if (string.IsNullOrEmpty(sonuc[i].Sifre) && !string.IsNullOrEmpty(a.Sifre)) { idx = i; break; }
            }
            if (idx >= 0)
            {
                if (string.IsNullOrEmpty(sonuc[idx].Sifre) && !string.IsNullOrEmpty(a.Sifre)) sonuc[idx] = a;
                continue;
            }
            sonuc.Add(a);
        }
        sonuc.Sort(delegate(WifiAg x, WifiAg y) { return string.Compare(x.Ssid, y.Ssid, StringComparison.CurrentCultureIgnoreCase); });
        return sonuc;
    }

    public static string KopyaSatiri(WifiAg a, bool sadeceSifre, bool sadeceSsid)
    {
        if (a == null) return "";
        if (sadeceSifre) return a.Sifre ?? "";
        if (sadeceSsid) return a.Ssid ?? "";
        string sifre = string.IsNullOrEmpty(a.Sifre) ? "(yok)" : a.Sifre;
        return "SSID: " + a.Ssid + " | Şifre: " + sifre + (string.IsNullOrEmpty(a.Guvenlik) ? "" : " | " + a.Guvenlik);
    }

    public static string KopyaMetni(IEnumerable<WifiAg> aglar, bool sadeceSifre, bool sadeceSsid)
    {
        var sb = new StringBuilder();
        if (aglar == null) return "";
        foreach (var a in aglar)
        {
            string s = KopyaSatiri(a, sadeceSifre, sadeceSsid);
            if (s.Length == 0) continue;
            if (sb.Length > 0) sb.AppendLine();
            sb.Append(s);
        }
        return sb.ToString();
    }

    public static string RaporTxt(IEnumerable<WifiAg> aglar, string cihaz, string mod, DateTime zaman)
    {
        var liste = new List<WifiAg>();
        if (aglar != null) foreach (var a in aglar) if (a != null) liste.Add(a);
        int sifreli = 0;
        foreach (var a in liste) if (a.SifreVar) sifreli++;
        var sb = new StringBuilder();
        sb.AppendLine("GSMTuner - Kayıtlı Wi-Fi Şifreleri");
        sb.AppendLine("Cihaz  : " + (cihaz ?? ""));
        sb.AppendLine("Tarih  : " + zaman.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
        sb.AppendLine("Mod    : " + (mod ?? ""));
        sb.AppendLine("Ağ     : " + liste.Count + " kayıt (" + sifreli + " şifreli)");
        sb.AppendLine("============================================================");
        foreach (var a in liste)
        {
            sb.AppendLine("SSID     : " + a.Ssid);
            sb.AppendLine("Şifre    : " + (a.SifreVar ? a.Sifre : "(yok)"));
            sb.AppendLine("Güvenlik : " + a.Guvenlik);
            sb.AppendLine("Kaynak   : " + a.Kaynak);
            if (!string.IsNullOrEmpty(a.Not)) sb.AppendLine("Not      : " + a.Not);
            sb.AppendLine("------------------------------------------------------------");
        }
        return sb.ToString();
    }

    static string CsvKacis(string s)
    {
        return "\"" + (s ?? "").Replace("\"", "\"\"") + "\"";
    }

    public static string CsvOlustur(IEnumerable<WifiAg> aglar)
    {
        var sb = new StringBuilder();
        sb.AppendLine("SSID,Sifre,Guvenlik,Kaynak,Not");
        if (aglar != null)
        {
            foreach (var a in aglar)
            {
                if (a == null) continue;
                sb.Append(CsvKacis(a.Ssid)).Append(',');
                sb.Append(CsvKacis(a.Sifre)).Append(',');
                sb.Append(CsvKacis(a.Guvenlik)).Append(',');
                sb.Append(CsvKacis(a.Kaynak)).Append(',');
                sb.AppendLine(CsvKacis(a.Not));
            }
        }
        return sb.ToString();
    }

    static string JsonKacis(string s)
    {
        if (s == null) return "";
        var sb = new StringBuilder(s.Length + 8);
        foreach (char c in s)
        {
            switch (c)
            {
                case '\\': sb.Append("\\\\"); break;
                case '"': sb.Append("\\\""); break;
                case '\b': sb.Append("\\b"); break;
                case '\f': sb.Append("\\f"); break;
                case '\n': sb.Append("\\n"); break;
                case '\r': sb.Append("\\r"); break;
                case '\t': sb.Append("\\t"); break;
                default:
                    if (c < ' ') sb.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    else sb.Append(c);
                    break;
            }
        }
        return sb.ToString();
    }

    public static string JsonOlustur(IEnumerable<WifiAg> aglar)
    {
        var sb = new StringBuilder();
        sb.AppendLine("[");
        bool ilk = true;
        if (aglar != null)
        {
            foreach (var a in aglar)
            {
                if (a == null) continue;
                if (!ilk) sb.AppendLine(",");
                ilk = false;
                sb.Append("  {\"ssid\":\"").Append(JsonKacis(a.Ssid)).Append("\",");
                sb.Append("\"sifre\":\"").Append(JsonKacis(a.Sifre)).Append("\",");
                sb.Append("\"guvenlik\":\"").Append(JsonKacis(a.Guvenlik)).Append("\",");
                sb.Append("\"kaynak\":\"").Append(JsonKacis(a.Kaynak)).Append("\",");
                sb.Append("\"not\":\"").Append(JsonKacis(a.Not)).Append("\"}");
            }
        }
        if (!ilk) sb.AppendLine();
        sb.AppendLine("]");
        return sb.ToString();
    }
}
