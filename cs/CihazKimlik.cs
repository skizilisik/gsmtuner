// SPDX-License-Identifier: GPL-3.0-only
// Cihaz Kimligi Degistirme (TWRP) - prop donusturme motoru
// TWRP modunda cihazin kimligini (ro.product.* / ro.build.*) hedef modele cevirir.
// Motor saf veri donusumu yapar: cihaza hicbir sey yazmaz, ekran cagirir.

using System;
using System.Collections.Generic;
using System.Text;
using System.Text.RegularExpressions;

// ---------------------------------------------------------------- katalog
static class CihazKimlikKatalog
{
    // Bolge varyanti: gorunen ad -> model numarasi eki
    public class Varyant
    {
        public string Ad;
        public string Ek;
        public Varyant(string ad, string ek) { Ad = ad; Ek = ek; }
    }

    // Bir hedef model: model numarasi govdesi + device/name
    public class Model
    {
        public string Ad;            // "S26"
        public string ModelNoGovde;  // "SM-S942"
        public string Device;        // "m1s"
        public string Name;          // "m1sxxx"
        public Varyant[] Varyantlar;
    }

    // Bir aile: Samsung S26 ailesi vb.
    public class Aile
    {
        public string Ad;
        public Model[] Modeller;
    }

    static readonly Varyant[] VarsayilanVaryantlar = new Varyant[] {
        new Varyant("Uluslararasi (B)", "B"),
        new Varyant("Kore (N)", "N"),
        new Varyant("ABD tasiyici (U)", "U"),
        new Varyant("ABD chipsiz (U1)", "U1"),
        new Varyant("Kanada (W)", "W"),
        new Varyant("Cin/HK (0)", "0")
    };

    public static Aile[] Aileler()
    {
        return new Aile[] { S26Ailesi() };
    }

    static Aile S26Ailesi()
    {
        return new Aile
        {
            Ad = "Samsung Galaxy S26 (2026)",
            Modeller = new Model[] {
                new Model { Ad = "S26",       ModelNoGovde = "SM-S942", Device = "m1s", Name = "m1sxxx", Varyantlar = VarsayilanVaryantlar },
                new Model { Ad = "S26+",      ModelNoGovde = "SM-S947", Device = "m2s", Name = "m2sxxx", Varyantlar = VarsayilanVaryantlar },
                new Model { Ad = "S26 Ultra", ModelNoGovde = "SM-S948", Device = "m3q", Name = "m3qxxx", Varyantlar = VarsayilanVaryantlar }
            }
        };
    }
}

// ---------------------------------------------------------------- motor
static class CihazKimlik
{
    public const string EtiketTamam = "[TAMAM]";
    public const string EtiketHata = "[HATA]";
    public const string EtiketAtlandi = "[ATLANDI]";
    public const string EtiketIptal = "[IPTAL]";
    public const string EtiketUyari = "[UYARI]";

    // Secilmis hedef model (aile -> model -> varyant)
    public class HedefModel
    {
        public string AileAd;
        public string ModelAd;
        public string VaryantAd;
        public string ModelNo;      // SM-S942B
        public string Device;       // m1s
        public string Name;         // m1sxxx
        public string Brand;        // samsung
        public string Manufacturer; // samsung
        public bool Ozel;           // elle girildi mi?
    }

    // prop dosyasi satirini ayristir: null ise prop satiri degil
    static Regex SatirRx = new Regex(@"^\s*([A-Za-z0-9_.\-]+)\s*=\s*(.*?)\s*$", RegexOptions.Compiled);

    public static bool PropSatiri(string satir, out string anahtar, out string deger)
    {
        anahtar = null; deger = null;
        if (satir == null) return false;
        var m = SatirRx.Match(satir);
        if (!m.Success) return false;
        anahtar = m.Groups[1].Value;
        deger = m.Groups[2].Value;
        return true;
    }

    // satir dizisinden son deger haritasi (buyuk/kucuk harf duyarli, son gecer)
    public static Dictionary<string, string> PropHaritasi(string[] satirlar)
    {
        var sonuc = new Dictionary<string, string>();
        if (satirlar == null) return sonuc;
        foreach (var s in satirlar)
        {
            string k, v;
            if (PropSatiri(s, out k, out v)) sonuc[k] = v;
        }
        return sonuc;
    }

    static string Mevcut(Dictionary<string, string> m, string anahtar, string varsayilan)
    {
        string v;
        if (m.TryGetValue(anahtar, out v) && v.Length > 0) return v;
        return varsayilan;
    }

    // mevcut build alanlarindan fingerprint/description/flavor bilesenleri
    class MevcutBilesenler
    {
        public string Release, Id, Incremental, Type, Tags;
    }

    static MevcutBilesenler Bilesenler(Dictionary<string, string> m)
    {
        var b = new MevcutBilesenler();
        b.Release = Mevcut(m, "ro.build.version.release_or_codename", Mevcut(m, "ro.build.version.release", "17"));
        b.Id = Mevcut(m, "ro.build.id", "CP4A.261205.010");
        b.Incremental = Mevcut(m, "ro.build.version.incremental", "S948BXXU7ZZLC");
        b.Type = Mevcut(m, "ro.build.type", "user");
        b.Tags = Mevcut(m, "ro.build.tags", "release-keys");
        return b;
    }

    // hedef prop -> deger haritasi (tum hedef prop'lar; mevcut dosyada olmayanlar eklenir)
    public static Dictionary<string, string> HedefPropDegerleri(HedefModel h, Dictionary<string, string> mevcut)
    {
        var b = Bilesenler(mevcut);
        string fp = h.Brand + "/" + h.Name + "/" + h.Device + ":" + b.Release + "/" + b.Id + "/" + b.Incremental + ":" + b.Type + "/" + b.Tags;
        string flavor = h.Name + "-" + b.Type;
        string desc = flavor + " " + Mevcut(mevcut, "ro.build.version.release", b.Release) + " " + b.Id + " " + b.Incremental + " " + b.Tags;
        var d = new Dictionary<string, string>();

        string[] partlar = new string[] { "system", "vendor", "product", "odm", "system_ext", "vendor_dlkm", "odm_dlkm", "system_dlkm" };
        foreach (var p in partlar)
        {
            d["ro.product." + p + ".brand"] = h.Brand;
            d["ro.product." + p + ".manufacturer"] = h.Manufacturer;
            d["ro.product." + p + ".model"] = h.ModelNo;
            d["ro.product." + p + ".device"] = h.Device;
            d["ro.product." + p + ".name"] = h.Name;
        }
        d["ro.product.brand"] = h.Brand;
        d["ro.product.manufacturer"] = h.Manufacturer;
        d["ro.product.model"] = h.ModelNo;
        d["ro.product.device"] = h.Device;
        d["ro.product.name"] = h.Name;
        d["ro.product.device_for_attestation"] = h.Device;
        d["ro.product.name_for_attestation"] = h.Name;
        d["ro.build.product"] = h.Device;
        d["ro.build.flavor"] = flavor;
        d["ro.build.description"] = desc;
        d["ro.build.fingerprint"] = fp;
        foreach (var p in partlar) d["ro." + p + ".build.fingerprint"] = fp;
        d["ro.product.property_source_order"] = "system";
        return d;
    }

    // prop dosyasi satirlarini hedefe gore gunceller.
    // ekle=true: hedef prop dosyada yoksa sona eklenir (system build.prop gibi ana dosya).
    // ekle=false: yalnizca var olan satirlar guncellenir (vendor/odm/product EROFS -> base eklenmez).
    public static string[] Uygula(string[] satirlar, Dictionary<string, string> hedef, bool ekle)
    {
        if (satirlar == null) satirlar = new string[0];
        var yeni = new List<string>();
        var guncellenen = new HashSet<string>();
        foreach (var s in satirlar)
        {
            string k, v;
            if (PropSatiri(s, out k, out v) && hedef.ContainsKey(k))
            {
                yeni.Add(k + "=" + hedef[k]);
                guncellenen.Add(k);
            }
            else yeni.Add(s);
        }
        if (ekle)
        {
            foreach (var kv in hedef)
            {
                if (guncellenen.Contains(kv.Key)) continue;
                yeni.Add(kv.Key + "=" + kv.Value);
            }
        }
        return yeni.ToArray();
    }

    // hedef prop'lardan dosyada eksik olanlar (log/ozet icin)
    public static List<string> EksikProp(Dictionary<string, string> hedef, string[] satirlar)
    {
        var varOlan = new HashSet<string>();
        foreach (var s in satirlar)
        {
            string k, v;
            if (PropSatiri(s, out k, out v)) varOlan.Add(k);
        }
        var eksik = new List<string>();
        foreach (var kv in hedef) if (!varOlan.Contains(kv.Key)) eksik.Add(kv.Key);
        return eksik;
    }
}
