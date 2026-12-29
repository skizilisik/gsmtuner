// SPDX-License-Identifier: GPL-3.0-only
// Wi-Fi kayitli ag sifreleri: WifiConfigStore.xml / wpa_supplicant.conf ayristirma,
// rapor (TXT/CSV/JSON), kopyalama ve hedef cihaz yapilandirmasina ag ekleme/guncelleme
// yardimcilari. Bu dosyadaki kod cihaza dogrudan erismez; ADB islemleri ekran sinifindadir.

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

class WifiYazmaSonuc
{
    public string Icerik = "";
    public string Hata = "";
    public int Eklenen;
    public int Guncellenen;
    public int Ayni;
    public int Atlanan;
    public List<string> Notlar = new List<string>();
    public List<WifiAg> Yazilanlar = new List<WifiAg>();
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
        {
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

    // =====================================================================
    //  HEDEF CIHAZA AG YAZMA (XML / wpa_supplicant birlestirme)
    // =====================================================================

    public static string YazmaEngeli(WifiAg a)
    {
        if (a == null || string.IsNullOrEmpty(a.Ssid)) return "SSID boş";
        string g = a.Guvenlik ?? "";
        if (g.IndexOf("EAP", StringComparison.OrdinalIgnoreCase) >= 0) return "Kurumsal (EAP) ağ desteklenmiyor";
        if (g.IndexOf("WEP", StringComparison.OrdinalIgnoreCase) >= 0) return "WEP desteklenmiyor";
        if (string.Equals(g, "Açık", StringComparison.OrdinalIgnoreCase)) return "";
        if (string.IsNullOrEmpty(a.Sifre)) return "Şifre yok";
        return "";
    }

    public static string XmlKeyMgmt(WifiAg a)
    {
        if (YazmaEngeli(a).Length > 0) return "";
        string g = a.Guvenlik ?? "";
        if (string.Equals(g, "Açık", StringComparison.OrdinalIgnoreCase)) return "NONE";
        if (g.IndexOf("WPA2/WPA3", StringComparison.OrdinalIgnoreCase) >= 0) return "WPA_PSK SAE";
        if (g.IndexOf("SAE", StringComparison.OrdinalIgnoreCase) >= 0) return "SAE";
        if (g.IndexOf("WPA3", StringComparison.OrdinalIgnoreCase) >= 0) return "SAE";
        return "WPA_PSK";
    }

    static string WpaIcinEngel(WifiAg a)
    {
        string engel = YazmaEngeli(a);
        if (engel.Length > 0) return engel;
        string g = a.Guvenlik ?? "";
        bool wpa3 = g.IndexOf("WPA3", StringComparison.OrdinalIgnoreCase) >= 0 || g.IndexOf("SAE", StringComparison.OrdinalIgnoreCase) >= 0;
        if (wpa3 && g.IndexOf("WPA2/WPA3", StringComparison.OrdinalIgnoreCase) < 0)
            return "WPA3 (SAE) eski wpa_supplicant.conf ile yazılamaz";
        return "";
    }

    static string WpaKeyMgmt(WifiAg a, List<string> notlar)
    {
        string g = a.Guvenlik ?? "";
        if (string.Equals(g, "Açık", StringComparison.OrdinalIgnoreCase)) return "NONE";
        if (g.IndexOf("WPA2/WPA3", StringComparison.OrdinalIgnoreCase) >= 0)
        {
            if (notlar != null) notlar.Add("[BILGI] " + a.Ssid + ": WPA2/WPA3 ağı eski wpa_supplicant.conf'a WPA-PSK olarak yazıldı");
            return "WPA-PSK";
        }
        return "WPA-PSK";
    }

    // XML metin icerigi icin kacis (& < >). Tirnaklar metin iceriginde literal kalir.
    static string XmlMetinKacis(string s)
    {
        if (string.IsNullOrEmpty(s)) return "";
        return s.Replace("&", "&amp;").Replace("<", "&lt;").Replace(">", "&gt;");
    }

    // Android'in bekledigi tirnakli deger: "..." (icindeki \ ve " kacisli)
    static string WifiTirnakli(string s)
    {
        var sb = new StringBuilder();
        sb.Append('"');
        if (s != null)
        {
            foreach (char c in s)
            {
                if (c == '\\' || c == '"') sb.Append('\\');
                sb.Append(c);
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    static string XmlDegerAta(string blok, string ad, string icMetin)
    {
        string icerik = "<string name=\"" + ad + "\">" + icMetin + "</string>";
        var rx = new Regex("<string\\s+name\\s*=\\s*\"" + Regex.Escape(ad) + "\"[^>]*>.*?</string\\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        if (rx.IsMatch(blok))
            return rx.Replace(blok, delegate(Match mm) { return icerik; }, 1);
        int idx = blok.IndexOf("</WifiConfiguration>", StringComparison.OrdinalIgnoreCase);
        if (idx < 0) return blok;
        return blok.Substring(0, idx) + icerik + "\n" + blok.Substring(idx);
    }

    static string XmlDegerSil(string blok, string ad)
    {
        var rx = new Regex("<string\\s+name\\s*=\\s*\"" + Regex.Escape(ad) + "\"[^>]*>.*?</string\\s*>\\s*", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        return rx.Replace(blok, "");
    }

    static string XmlYeniBlok(WifiAg a, string keyMgmt)
    {
        string ssidK = WifiTirnakli(a.Ssid);
        string ckMgmt = keyMgmt == "WPA_PSK SAE" ? "WPA_PSK" : keyMgmt;
        var sb = new StringBuilder();
        sb.AppendLine("<Network>");
        sb.AppendLine("<WifiConfiguration>");
        sb.AppendLine("<string name=\"ConfigKey\">" + XmlMetinKacis(ssidK + ckMgmt) + "</string>");
        sb.AppendLine("<string name=\"SSID\">" + XmlMetinKacis(ssidK) + "</string>");
        if (keyMgmt != "NONE")
            sb.AppendLine("<string name=\"PreSharedKey\">" + XmlMetinKacis(WifiTirnakli(a.Sifre)) + "</string>");
        sb.AppendLine("<string name=\"KeyMgmt\">" + XmlMetinKacis(keyMgmt) + "</string>");
        sb.AppendLine("</WifiConfiguration>");
        sb.Append("</Network>");
        return sb.ToString();
    }

    static string XmlBlokGuncelle(string blok, WifiAg a, string keyMgmt)
    {
        string ssidK = WifiTirnakli(a.Ssid);
        string ckMgmt = keyMgmt == "WPA_PSK SAE" ? "WPA_PSK" : keyMgmt;
        blok = XmlDegerAta(blok, "ConfigKey", XmlMetinKacis(ssidK + ckMgmt));
        blok = XmlDegerAta(blok, "SSID", XmlMetinKacis(ssidK));
        blok = XmlDegerAta(blok, "KeyMgmt", XmlMetinKacis(keyMgmt));
        blok = XmlDegerSil(blok, "WEPKeys");
        if (keyMgmt == "NONE") blok = XmlDegerAta(blok, "PreSharedKey", "\"\"");
        else blok = XmlDegerAta(blok, "PreSharedKey", XmlMetinKacis(WifiTirnakli(a.Sifre)));
        return blok;
    }

    static WifiAg XmlBlokOku(string blok)
    {
        var l = new List<WifiAg>();
        if (blok == null) return null;
        if (blok.IndexOf("<WifiConfiguration", StringComparison.OrdinalIgnoreCase) < 0) return null;
        XmlAyristir(blok, "", l);
        return l.Count > 0 ? l[0] : null;
    }

    public static WifiYazmaSonuc XmlAgYaz(string mevcutXml, IEnumerable<WifiAg> aglar)
    {
        var sonuc = new WifiYazmaSonuc();
        string xml = mevcutXml ?? "";
        if (xml.Length > 0 && xml[0] == '\uFEFF') xml = xml.Substring(1);
        if (xml.Trim().Length == 0)
            xml = "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n<WifiConfigStoreData>\n<NetworkList>\n</NetworkList>\n</WifiConfigStoreData>\n";

        var plan = new List<WifiAg>();
        var planKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var planAg = new Dictionary<string, WifiAg>(StringComparer.OrdinalIgnoreCase);
        if (aglar != null)
        {
            foreach (var a in aglar)
            {
                if (a == null || string.IsNullOrEmpty(a.Ssid)) continue;
                if (planAg.ContainsKey(a.Ssid)) continue;
                string engel = YazmaEngeli(a);
                if (engel.Length > 0)
                {
                    sonuc.Atlanan++;
                    sonuc.Notlar.Add("[ATLANDI] " + a.Ssid + ": " + engel);
                    continue;
                }
                string km = XmlKeyMgmt(a);
                if (km.Length == 0)
                {
                    sonuc.Atlanan++;
                    sonuc.Notlar.Add("[ATLANDI] " + a.Ssid + ": güvenlik türü yazılamıyor");
                    continue;
                }
                plan.Add(a);
                planKey[a.Ssid] = km;
                planAg[a.Ssid] = a;
            }
        }
        if (plan.Count == 0) { sonuc.Icerik = xml; return sonuc; }

        var durum = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in plan) durum[a.Ssid] = "ekle";

        var netRx = new Regex(@"<Network\b[^>]*>.*?</Network\s*>", RegexOptions.Singleline | RegexOptions.IgnoreCase);
        var matches = netRx.Matches(xml);
        var sb = new StringBuilder();
        int pos = 0;
        foreach (Match m in matches)
        {
            string blok = m.Value;
            var mevcutAg = XmlBlokOku(blok);
            string ssid = mevcutAg != null ? mevcutAg.Ssid : "";
            string yeniBlok = blok;
            if (ssid.Length > 0 && planAg.ContainsKey(ssid))
            {
                var hedef = planAg[ssid];
                string km = planKey[hedef.Ssid];
                string guvHedef = GuvenlikBelirle(km, hedef.Sifre, false);
                bool ayniMi = string.Equals(mevcutAg.Sifre ?? "", hedef.Sifre ?? "", StringComparison.Ordinal)
                    && string.Equals(mevcutAg.Guvenlik ?? "", guvHedef, StringComparison.OrdinalIgnoreCase);
                if (ayniMi) durum[ssid] = "ayni";
                else { yeniBlok = XmlBlokGuncelle(blok, hedef, km); durum[ssid] = "guncelle"; }
            }
            sb.Append(xml, pos, m.Index - pos);
            sb.Append(yeniBlok);
            pos = m.Index + m.Length;
        }
        sb.Append(xml, pos, xml.Length - pos);
        string sonucXml = sb.ToString();

        var yeniBloklar = new StringBuilder();
        foreach (var a in plan)
        {
            if (durum[a.Ssid] == "ekle")
            {
                yeniBloklar.AppendLine();
                yeniBloklar.Append(XmlYeniBlok(a, planKey[a.Ssid]));
            }
        }
        if (yeniBloklar.Length > 0)
        {
            int kapanis = sonucXml.LastIndexOf("</NetworkList>", StringComparison.OrdinalIgnoreCase);
            if (kapanis >= 0)
            {
                sonucXml = sonucXml.Substring(0, kapanis) + yeniBloklar.ToString() + "\n" + sonucXml.Substring(kapanis);
            }
            else
            {
                int kokKapanis = sonucXml.LastIndexOf("</WifiConfigStoreData>", StringComparison.OrdinalIgnoreCase);
                if (kokKapanis < 0)
                {
                    sonuc.Hata = "WifiConfigStore.xml yapısı tanınmadı (</NetworkList> veya </WifiConfigStoreData> bulunamadı).";
                    sonuc.Icerik = mevcutXml ?? "";
                    return sonuc;
                }
                string eklenti = "<NetworkList>\n" + yeniBloklar.ToString() + "\n</NetworkList>\n";
                sonucXml = sonucXml.Substring(0, kokKapanis) + eklenti + sonucXml.Substring(kokKapanis);
            }
        }

        foreach (var a in plan)
        {
            string d = durum[a.Ssid];
            if (d == "ekle") { sonuc.Eklenen++; sonuc.Yazilanlar.Add(a); }
            else if (d == "guncelle") { sonuc.Guncellenen++; sonuc.Yazilanlar.Add(a); }
            else
            {
                sonuc.Ayni++;
                sonuc.Notlar.Add("[ATLANDI] " + a.Ssid + ": hedefte zaten aynı şifreyle kayıtlı");
            }
        }
        sonuc.Icerik = sonucXml;
        return sonuc;
    }

    static string WpaTirnakli(string s)
    {
        var sb = new StringBuilder();
        sb.Append('"');
        if (s != null)
        {
            foreach (char c in s)
            {
                if (c == '\\' || c == '"') sb.Append('\\');
                sb.Append(c);
            }
        }
        sb.Append('"');
        return sb.ToString();
    }

    static string WpaYeniBlok(WifiAg a, string keyMgmt)
    {
        var sb = new StringBuilder();
        sb.AppendLine("network={");
        sb.AppendLine("\tssid=" + WpaTirnakli(a.Ssid));
        if (keyMgmt == "NONE") sb.AppendLine("\tkey_mgmt=NONE");
        else
        {
            sb.AppendLine("\tpsk=" + WpaTirnakli(a.Sifre));
            sb.AppendLine("\tkey_mgmt=" + keyMgmt);
        }
        sb.Append("}");
        return sb.ToString();
    }

    static WifiAg WpaBlokOku(string blok)
    {
        var l = new List<WifiAg>();
        if (blok == null) return null;
        WpaAyristir(blok, "", l);
        return l.Count > 0 ? l[0] : null;
    }

    public static WifiYazmaSonuc WpaAgYaz(string mevcutConf, IEnumerable<WifiAg> aglar)
    {
        var sonuc = new WifiYazmaSonuc();
        string conf = mevcutConf ?? "";
        if (conf.Length > 0 && conf[0] == '\uFEFF') conf = conf.Substring(1);

        var plan = new List<WifiAg>();
        var planAg = new Dictionary<string, WifiAg>(StringComparer.OrdinalIgnoreCase);
        var planKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (aglar != null)
        {
            foreach (var a in aglar)
            {
                if (a == null || string.IsNullOrEmpty(a.Ssid)) continue;
                if (planAg.ContainsKey(a.Ssid)) continue;
                string engel = WpaIcinEngel(a);
                if (engel.Length > 0)
                {
                    sonuc.Atlanan++;
                    sonuc.Notlar.Add("[ATLANDI] " + a.Ssid + ": " + engel);
                    continue;
                }
                plan.Add(a);
                planAg[a.Ssid] = a;
                planKey[a.Ssid] = WpaKeyMgmt(a, sonuc.Notlar);
            }
        }
        if (plan.Count == 0) { sonuc.Icerik = conf; return sonuc; }

        var durum = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        foreach (var a in plan) durum[a.Ssid] = "ekle";
        var matches = WpaNetRx.Matches(conf);
        var sb = new StringBuilder();
        int pos = 0;
        foreach (Match m in matches)
        {
            string blok = m.Value;
            var mevcut = WpaBlokOku(blok);
            string ssid = mevcut != null ? mevcut.Ssid : "";
            string yeniBlok = blok;
            if (ssid.Length > 0 && planAg.ContainsKey(ssid))
            {
                var hedef = planAg[ssid];
                string km = planKey[hedef.Ssid];
                string guvHedef = GuvenlikBelirle(km, hedef.Sifre, false);
                bool ayniMi = string.Equals(mevcut.Sifre ?? "", hedef.Sifre ?? "", StringComparison.Ordinal)
                    && string.Equals(mevcut.Guvenlik ?? "", guvHedef, StringComparison.OrdinalIgnoreCase);
                if (ayniMi) durum[ssid] = "ayni";
                else { yeniBlok = WpaYeniBlok(hedef, km); durum[ssid] = "guncelle"; }
            }
            sb.Append(conf, pos, m.Index - pos);
            sb.Append(yeniBlok);
            pos = m.Index + m.Length;
        }
        sb.Append(conf, pos, conf.Length - pos);
        string sonucConf = sb.ToString();

        var ekler = new StringBuilder();
        foreach (var a in plan)
        {
            if (durum[a.Ssid] == "ekle")
            {
                if (ekler.Length > 0) ekler.AppendLine();
                ekler.Append(WpaYeniBlok(a, planKey[a.Ssid]));
                ekler.AppendLine();
            }
        }
        if (ekler.Length > 0)
        {
            if (sonucConf.Length > 0 && sonucConf[sonucConf.Length - 1] != '\n') sonucConf += "\n";
            sonucConf += ekler.ToString();
        }

        foreach (var a in plan)
        {
            string d = durum[a.Ssid];
            if (d == "ekle") { sonuc.Eklenen++; sonuc.Yazilanlar.Add(a); }
            else if (d == "guncelle") { sonuc.Guncellenen++; sonuc.Yazilanlar.Add(a); }
            else
            {
                sonuc.Ayni++;
                sonuc.Notlar.Add("[ATLANDI] " + a.Ssid + ": hedefte zaten aynı şifreyle kayıtlı");
            }
        }
        sonuc.Icerik = sonucConf;
        return sonuc;
    }
}
