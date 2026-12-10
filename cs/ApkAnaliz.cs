using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

// GSMTuner 1.1 - APK analiz raporu
class ApkRapor
{
    public string Dosya = "";
    public long Boyut;
    public string PaketAdi = "-";
    public string SurumAdi = "-";
    public int SurumKodu;
    public int MinSdk = -1;
    public int TargetSdk = -1;
    public List<string> Izinler = new List<string>();
    public List<string> ReklamSdk = new List<string>();
    public List<string> Izleyici = new List<string>();
    public List<string> AbiListesi = new List<string>();
    public List<string> Imzalar = new List<string>();
    public int DexSayisi;
    public int DosyaSayisi;
    public bool KaynakVar;
    public string Hata = "";
}

// APK icerigini inceler: manifest (AXML), dex icindeki reklam/izleyici SDK izleri, ABI, imza
static class ApkAnaliz
{
    static Dictionary<string, string> reklamlar = new Dictionary<string, string>
    {
        { "com/google/android/gms/ads", "Google AdMob" },
        { "com/google/ads", "Google Ads" },
        { "com/facebook/ads", "Facebook Audience Network" },
        { "com/unity3d/ads", "Unity Ads" },
        { "com/applovin", "AppLovin" },
        { "com/ironsource", "ironSource" },
        { "com/mopub", "MoPub" },
        { "com/startapp", "StartApp" },
        { "com/chartboost", "Chartboost" },
        { "com/adcolony", "AdColony" },
        { "com/vungle", "Vungle" },
        { "com/tapjoy", "Tapjoy" },
        { "com/smaato", "Smaato" },
        { "com/inmobi", "InMobi" },
        { "com/yandex/ads", "Yandex Ads" },
        { "com/huawei/hms/ads", "Huawei Ads" },
        { "com/mintegral", "Mintegral" },
        { "com/bytedance/sdk/openadsdk", "Pangle" }
    };

    static Dictionary<string, string> izleyiciler = new Dictionary<string, string>
    {
        { "com/google/firebase/analytics", "Firebase Analytics" },
        { "com/google/android/gms/analytics", "Google Analytics" },
        { "com/facebook/appevents", "Facebook Events" },
        { "com/adjust/sdk", "Adjust" },
        { "com/appsflyer", "AppsFlyer" },
        { "com/amplitude", "Amplitude" },
        { "com/mixpanel", "Mixpanel" },
        { "com/segment/analytics", "Segment" },
        { "com/flurry", "Flurry" },
        { "com/onesignal", "OneSignal" },
        { "com/braze", "Braze" },
        { "com/clevertap", "CleverTap" },
        { "io/sentry", "Sentry" }
    };

    public static ApkRapor Incele(string yol)
    {
        var r = new ApkRapor { Dosya = yol };
        try
        {
            r.Boyut = new FileInfo(yol).Length;
            using (var z = ZipFile.OpenRead(yol))
            {
                r.DosyaSayisi = z.Entries.Count;
                foreach (var e in z.Entries)
                {
                    string ad = e.FullName;
                    if (ad.StartsWith("classes") && ad.EndsWith(".dex")) r.DexSayisi++;
                    if (ad.StartsWith("lib/"))
                    {
                        var parca = ad.Split('/');
                        if (parca.Length > 1 && !r.AbiListesi.Contains(parca[1])) r.AbiListesi.Add(parca[1]);
                    }
                    if (ad.StartsWith("META-INF/") && (ad.EndsWith(".RSA") || ad.EndsWith(".DSA") || ad.EndsWith(".EC")))
                        r.Imzalar.Add(Path.GetFileName(ad) + " (v1)");
                    if (ad == "resources.arsc") r.KaynakVar = true;
                }
                foreach (var e in z.Entries)
                {
                    if (e.FullName == "AndroidManifest.xml")
                    {
                        using (var s = e.Open())
                        using (var ms = new MemoryStream())
                        {
                            s.CopyTo(ms);
                            AxmlOku(ms.ToArray(), r);
                        }
                    }
                    else if (e.FullName.StartsWith("classes") && e.FullName.EndsWith(".dex"))
                    {
                        using (var s = e.Open())
                        using (var ms = new MemoryStream())
                        {
                            s.CopyTo(ms);
                            var bayt = ms.ToArray();
                            DexTara(Encoding.GetEncoding(28591).GetString(bayt), r);
                        }
                    }
                }
            }
        }
        catch (Exception ex) { r.Hata = ex.Message; }
        r.Izinler = r.Izinler.Distinct().OrderBy(x => x).ToList();
        r.AbiListesi.Sort();
        return r;
    }

    static void DexTara(string icerik, ApkRapor r)
    {
        foreach (var kv in reklamlar)
            if (icerik.IndexOf(kv.Key, StringComparison.Ordinal) >= 0 && !r.ReklamSdk.Contains(kv.Value))
                r.ReklamSdk.Add(kv.Value);
        foreach (var kv in izleyiciler)
            if (icerik.IndexOf(kv.Key, StringComparison.Ordinal) >= 0 && !r.Izleyici.Contains(kv.Value))
                r.Izleyici.Add(kv.Value);
    }

    // ---------------- binary AndroidManifest.xml (AXML) okuyucu ----------------
    const int RES_VERSION_CODE = 0x0101021b;
    const int RES_VERSION_NAME = 0x0101021c;
    const int RES_MIN_SDK = 0x0101020c;
    const int RES_TARGET_SDK = 0x01010270;
    const int RES_NAME = 0x01010003;

    static void AxmlOku(byte[] d, ApkRapor r)
    {
        if (d == null || d.Length < 8) return;
        List<string> havuz = new List<string>();
        int[] kaynak = new int[0];
        int konum = 8; // dosya basligindan sonra
        while (konum + 8 <= d.Length)
        {
            int tip = BitConverter.ToUInt16(d, konum);
            int boy = (int)BitConverter.ToUInt32(d, konum + 4);
            if (boy <= 0 || konum + boy > d.Length) break;
            if (tip == 0x0001) havuz = HavuzOku(d, konum);
            else if (tip == 0x0180)
            {
                int n = (boy - 8) / 4;
                kaynak = new int[n];
                for (int i = 0; i < n; i++) kaynak[i] = (int)BitConverter.ToUInt32(d, konum + 8 + i * 4);
            }
            else if (tip == 0x0102) BaslangicElemani(d, konum, havuz, kaynak, r);
            konum += boy;
        }
    }

    static List<string> HavuzOku(byte[] d, int ofs)
    {
        var liste = new List<string>();
        try
        {
            int baslikBoy = BitConverter.ToUInt16(d, ofs + 2);
            int sayi = (int)BitConverter.ToUInt32(d, ofs + 8);
            int bayrak = (int)BitConverter.ToUInt32(d, ofs + 16);
            int veriBas = (int)BitConverter.ToUInt32(d, ofs + 20);
            bool utf8 = (bayrak & 0x100) != 0;
            int offsetBas = ofs + baslikBoy;
            for (int i = 0; i < sayi; i++)
            {
                if (offsetBas + i * 4 + 4 > d.Length) break;
                int so = (int)BitConverter.ToUInt32(d, offsetBas + i * 4);
                int p = ofs + veriBas + so;
                if (p < 0 || p >= d.Length - 1) { liste.Add(""); continue; }
                if (utf8)
                {
                    int l = d[p++];
                    if ((l & 0x80) != 0) { l = ((l & 0x7F) << 8) | d[p++]; }
                    int l2 = d[p++];
                    if ((l2 & 0x80) != 0) { l2 = ((l2 & 0x7F) << 8) | d[p++]; }
                    int bas = p;
                    while (p < d.Length && d[p] != 0) p++;
                    int uzun = Math.Min(p - bas, l);
                    if (uzun < 0) uzun = 0;
                    liste.Add(Encoding.UTF8.GetString(d, bas, uzun));
                }
                else
                {
                    int l = BitConverter.ToUInt16(d, p); p += 2;
                    if ((l & 0x8000) != 0) { l = ((l & 0x7FFF) << 16) | BitConverter.ToUInt16(d, p); p += 2; }
                    var sb = new StringBuilder(l);
                    for (int c = 0; c < l && p + 1 < d.Length; c++) { sb.Append((char)BitConverter.ToUInt16(d, p)); p += 2; }
                    liste.Add(sb.ToString());
                }
            }
        }
        catch { }
        return liste;
    }

    static string Ad(List<string> havuz, int idx)
    {
        if (idx < 0 || idx >= havuz.Count) return "";
        return havuz[idx] ?? "";
    }

    static string Deger(List<string> havuz, int raw, int tip, int veri)
    {
        if (tip == 0x03 && veri >= 0 && veri < havuz.Count) return havuz[veri];
        if (raw >= 0 && raw < havuz.Count) return havuz[raw];
        return veri.ToString();
    }

    static void BaslangicElemani(byte[] d, int ofs, List<string> havuz, int[] kaynak, ApkRapor r)
    {
        try
        {
            int adIdx = (int)BitConverter.ToUInt32(d, ofs + 20);
            int attrBas = BitConverter.ToUInt16(d, ofs + 24);
            int attrBoy = BitConverter.ToUInt16(d, ofs + 26);
            int attrSayi = BitConverter.ToUInt16(d, ofs + 28);
            string elem = Ad(havuz, adIdx);
            if (attrBoy < 20) attrBoy = 20;
            int p = ofs + 16 + attrBas;
            for (int i = 0; i < attrSayi; i++)
            {
                if (p + 20 > d.Length) break;
                int nsIdx = (int)BitConverter.ToUInt32(d, p);
                int adI = (int)BitConverter.ToUInt32(d, p + 4);
                int rawI = (int)BitConverter.ToUInt32(d, p + 8);
                int tip = d[p + 15];
                int veri = BitConverter.ToInt32(d, p + 16);
                string aname = Ad(havuz, adI);
                int resId = (adI >= 0 && adI < kaynak.Length) ? kaynak[adI] : 0;
                string sval = Deger(havuz, rawI, tip, veri);
                if (elem == "manifest")
                {
                    if (aname == "package" && resId == 0) r.PaketAdi = sval;
                    else if (resId == RES_VERSION_CODE) r.SurumKodu = veri;
                    else if (resId == RES_VERSION_NAME) r.SurumAdi = sval;
                }
                else if (elem == "uses-sdk")
                {
                    if (resId == RES_MIN_SDK) r.MinSdk = veri;
                    else if (resId == RES_TARGET_SDK) r.TargetSdk = veri;
                }
                else if (elem == "uses-permission" || elem == "uses-permission-sdk-23")
                {
                    if (resId == RES_NAME || aname == "name")
                        if (!string.IsNullOrEmpty(sval)) r.Izinler.Add(sval);
                }
                p += attrBoy;
            }
        }
        catch { }
    }

    // DEX dosyalarinda gecen github.com/<owner>/<repo> adreslerini siklik sirasiyla dondur
    public static List<string> GithubDepolari(string apkYolu)
    {
        var sayac = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (var z = ZipFile.OpenRead(apkYolu))
            {
                foreach (var e in z.Entries)
                {
                    if (!(e.FullName.StartsWith("classes") && e.FullName.EndsWith(".dex"))) continue;
                    using (var s = e.Open())
                    using (var ms = new MemoryStream())
                    {
                        s.CopyTo(ms);
                        string icerik = Encoding.GetEncoding(28591).GetString(ms.ToArray());
                        foreach (Match m in Regex.Matches(icerik, "github\\.com/([A-Za-z0-9_.\\-]+)/([A-Za-z0-9_.\\-]+)"))
                        {
                            string anahtar = m.Groups[1].Value + "/" + m.Groups[2].Value;
                            if (anahtar.EndsWith(".git", StringComparison.OrdinalIgnoreCase)) anahtar = anahtar.Substring(0, anahtar.Length - 4);
                            int n;
                            sayac.TryGetValue(anahtar, out n);
                            sayac[anahtar] = n + 1;
                        }
                    }
                }
            }
        }
        catch { }
        return sayac.OrderByDescending(x => x.Value).Select(x => x.Key).ToList();
    }
}
