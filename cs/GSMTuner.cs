// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Web.Script.Serialization;

class Mode { public string Label; public string Size; public string Dpi; }
class AdbSonuc { public bool Ok; public string Text; }
class Ent {
    public string Label; public string PkgName; public string Not; public string Risk;
    public string Grup; public string Durum; public bool On;
}
class Kimlik {
    public string Model = ""; public string Device = ""; public string Phys = "";
    public string Baseband = ""; public string Boot = ""; public string Vendor = "";
    public string Sn = ""; public string Platform = "";
    public string Anahtar { get { return Device + "|" + Model + "|" + Phys; } }
}
class Cihaz {
    public string Serial; public string Tur = "USB"; public string Ip = ""; public int Port;
    public Kimlik Kim; public string Orijinal = "?"; public string Ozet = "";
}
class Db {
    public List<Dictionary<string, object>> Cihazlar = new List<Dictionary<string, object>>();
    public List<Dictionary<string, object>> Baglar = new List<Dictionary<string, object>>();
}

class Program
{
    static string KOK;
    static string SERIAL;
    static List<Pkg> KATALOG = new List<Pkg>();
    static List<Mode> RES_MODES = new List<Mode>();
    static Mode FIZ = new Mode();
    static Db VERITABANI = new Db();
    static List<Ent> ENTRIES = new List<Ent>();
    static Dictionary<int, bool> TARGETS = new Dictionary<int, bool>();

    // ---------------- Konsol yardimcilari ----------------
    static void Yaz(string s) { Console.WriteLine(s); }
    static void Yaz(string s, ConsoleColor fg) { Console.ForegroundColor = fg; Console.WriteLine(s); Console.ResetColor(); }
    static void Yaz(string s, ConsoleColor fg, ConsoleColor bg) { Console.ForegroundColor = fg; Console.BackgroundColor = bg; Console.WriteLine(s); Console.ResetColor(); }
    static void YazKismi(string s, ConsoleColor fg, ConsoleColor bg) { Console.ForegroundColor = fg; Console.BackgroundColor = bg; Console.Write(s); Console.ResetColor(); }
    static void YazKismi(string s, ConsoleColor fg) { Console.ForegroundColor = fg; Console.Write(s); Console.ResetColor(); }

    static int ArrowMenu(string title, string[] lines, int start, string footer, string hint)
    {
        if (lines == null || lines.Length == 0) return -1;
        int i = Math.Max(0, Math.Min(start, lines.Length - 1));
        if (hint == null) hint = "Yukarı/Aşağı: gezin, Enter: seç, Esc: geri, Q: çık";
        while (true)
        {
            Console.Clear();
            Yaz(title, ConsoleColor.Cyan);
            Yaz(hint, ConsoleColor.DarkGray);
            Console.WriteLine();
            for (int j = 0; j < lines.Length; j++)
            {
                if (j == i) YazKismi(" > " + lines[j] + " ", ConsoleColor.Black, ConsoleColor.White);
                else Console.WriteLine("   " + lines[j]);
            }
            if (!string.IsNullOrEmpty(footer)) { Console.WriteLine(); Yaz(footer, ConsoleColor.DarkGray); }
            var k = Console.ReadKey(true);
            if (k.Key == ConsoleKey.UpArrow) { if (i > 0) i--; }
            else if (k.Key == ConsoleKey.DownArrow) { if (i < lines.Length - 1) i++; }
            else if (k.Key == ConsoleKey.Enter) return i;
            else if (k.Key == ConsoleKey.Escape) return -1;
            else if (k.Key == ConsoleKey.Q) return -2;
        }
    }

    static bool Onay(string soru)
    {
        return ArrowMenu(soru, new string[] { "Evet", "Hayır" }, 0, null,
            "Sol/Sağ/Yukarı/Aşağı: seç, Enter: onayla, Esc: iptal") == 0;
    }

    static string ReadHost(string soru)
    {
        Console.Write(soru + ": ");
        return Console.ReadLine();
    }

    static int KonsolGenisligi()
    {
        try { int w = Console.WindowWidth; if (w > 0) return w; } catch { }
        return 120;
    }

    static string Kisalt(string s, int n)
    {
        if (string.IsNullOrEmpty(s)) return "";
        if (s.Length <= n) return s;
        if (n <= 3) return s.Substring(0, n);
        return s.Substring(0, n - 3) + "...";
    }

    // ---------------- adb ----------------
    static string[] RunAdb(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo("adb");
            foreach (var a in args) psi.Arguments += (psi.Arguments.Length > 0 ? " " : "") + "\"" + a.Replace("\"", "\\\"") + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            var p = Process.Start(psi);
            string o = p.StandardOutput.ReadToEnd();
            string e = p.StandardError.ReadToEnd();
            try { p.StandardInput.Close(); } catch { }
            p.WaitForExit();
            var satirlar = (o + "\n" + e).Replace("\r", "").Split('\n');
            return satirlar;
        }
        catch { return new string[] { }; }
    }

    static string Shell(string cmd) { return string.Join("\n", RunAdb("-s", SERIAL, "shell", cmd)).Trim(); }

    static AdbSonuc InvokeAdb(string cmd)
    {
        var cikti = RunAdb("-s", SERIAL, "shell", cmd);
        string text = string.Join("\n", cikti).Trim();
        var temiz = cikti.Where(x => x.Trim().Length > 0 && !x.StartsWith("adb:")).ToList();
        bool adbHata = cikti.Any(x => x.StartsWith("adb: error") || x.Contains("error: device"));
        bool bad = adbHata || Regex.IsMatch(text, "Error|Exception|Failure|Unknown package|does not exist|not found|denied");
        if (bad && text.Length == 0) text = "adb hata döndürdü";
        return new AdbSonuc { Ok = !bad, Text = text };
    }

    static bool TestDevice() { return string.Join("", RunAdb("-s", SERIAL, "get-state")).Trim() == "device"; }

    static Dictionary<string, List<string>> GetPkgLists()
    {
        var d = new Dictionary<string, List<string>>();
        d["Enabled"] = RunAdb("-s", SERIAL, "shell", "pm list packages -e --user 0").Where(x => x.StartsWith("package:")).ToList();
        d["Disabled"] = RunAdb("-s", SERIAL, "shell", "pm list packages -d --user 0").Where(x => x.StartsWith("package:")).ToList();
        d["Uninstalled"] = RunAdb("-s", SERIAL, "shell", "pm list packages -u --user 0").Where(x => x.StartsWith("package:")).ToList();
        return d;
    }

    static string PkgDurum(Dictionary<string, List<string>> lists, string pkg)
    {
        if (lists["Enabled"].Contains("package:" + pkg)) return "açık";
        if (lists["Disabled"].Contains("package:" + pkg)) return "kapalı";
        if (lists["Uninstalled"].Contains("package:" + pkg)) return "kaldirildi";
        return "-";
    }

    // ---------------- Kimlik ----------------
    static Kimlik CihazBilgi(string seri)
    {
        var kim = new Kimlik();
        var raw = RunAdb("-s", seri, "shell", "wm size; getprop | grep -E 'gsm.version.baseband|ro.bootloader|ro.vendor.build.fingerprint|ro.board.platform|ro.serialno'");
        foreach (var ln0 in raw)
        {
            var ln = ln0 ?? "";
            var m = Regex.Match(ln, "Physical size: (\\d+x\\d+)");
            if (m.Success) { kim.Phys = m.Groups[1].Value; continue; }
            m = Regex.Match(ln, "^\\[gsm\\.version\\.baseband\\]: \\[(.*)\\]"); if (m.Success) { kim.Baseband = m.Groups[1].Value; continue; }
            m = Regex.Match(ln, "^\\[ro\\.bootloader\\]: \\[(.*)\\]"); if (m.Success) { kim.Boot = m.Groups[1].Value; continue; }
            m = Regex.Match(ln, "^\\[ro\\.vendor\\.build\\.fingerprint\\]: \\[(.*)\\]"); if (m.Success) { kim.Vendor = m.Groups[1].Value; continue; }
            m = Regex.Match(ln, "^\\[ro\\.board\\.platform\\]: \\[(.*)\\]"); if (m.Success) { kim.Platform = m.Groups[1].Value; continue; }
            m = Regex.Match(ln, "^\\[ro\\.serialno\\]: \\[(.*)\\]"); if (m.Success) { kim.Sn = m.Groups[1].Value; continue; }
        }
        kim.Model = string.Join("", RunAdb("-s", seri, "shell", "getprop ro.product.model")).Trim();
        kim.Device = string.Join("", RunAdb("-s", seri, "shell", "getprop ro.product.device")).Trim();
        return kim;
    }

    // ---------------- Veritabani ----------------
    static void DbYukle()
    {
        VERITABANI = new Db();
        string yol = Path.Combine(KOK, "cihaz_veritabani.json");
        if (!File.Exists(yol)) return;
        try
        {
            var js = new JavaScriptSerializer();
            var kok = js.Deserialize<Dictionary<string, object>>(File.ReadAllText(yol, Encoding.UTF8));
            object v;
            if (kok.TryGetValue("cihazlar", out v)) VERITABANI.Cihazlar = ToDictList(v);
            if (kok.TryGetValue("baglar", out v)) VERITABANI.Baglar = ToDictList(v);
        }
        catch { }
    }

    static List<Dictionary<string, object>> ToDictList(object v)
    {
        var sonuc = new List<Dictionary<string, object>>();
        var arr = v as IEnumerable;
        if (arr == null) return sonuc;
        foreach (var o in arr)
        {
            var d = o as Dictionary<string, object>;
            if (d != null) sonuc.Add(d);
        }
        return sonuc;
    }

    static List<string> StrArr(Dictionary<string, object> d, string key)
    {
        var sonuc = new List<string>();
        object v;
        if (!d.TryGetValue(key, out v) || v == null) return sonuc;
        var arr = v as IEnumerable;
        if (arr != null && !(v is string))
        {
            foreach (var o in arr) if (o != null) sonuc.Add(o.ToString());
            return sonuc;
        }
        sonuc.Add(v.ToString());
        return sonuc;
    }

    static string Str(Dictionary<string, object> d, string key)
    {
        object v;
        if (d.TryGetValue(key, out v) && v != null) return v.ToString();
        return "";
    }

    static Dictionary<string, object> FindCihazEntry(Kimlik kim)
    {
        foreach (var b in VERITABANI.Baglar)
        {
            if (Str(b, "anahtar") == kim.Anahtar)
            {
                var id = Str(b, "cihazId");
                var es = VERITABANI.Cihazlar.Where(c => Str(c, "id") == id).ToList();
                if (es.Count == 1) return es[0];
            }
        }
        if (!string.IsNullOrEmpty(kim.Sn))
        {
            var es = VERITABANI.Cihazlar.Where(c => StrArr(c, "seriler").Contains(kim.Sn, StringComparer.OrdinalIgnoreCase)).ToList();
            if (es.Count == 1) return es[0];
        }
        if (!string.IsNullOrEmpty(kim.Vendor))
        {
            foreach (var c in VERITABANI.Cihazlar)
                foreach (var v in StrArr(c, "vendorlar"))
                    if (!string.IsNullOrEmpty(v) && Regex.IsMatch(kim.Vendor, "/" + Regex.Escape(v) + "[/:]", RegexOptions.IgnoreCase)) return c;
        }
        var m1 = VERITABANI.Cihazlar.Where(c => StrArr(c, "cihazlar").Contains(kim.Device, StringComparer.OrdinalIgnoreCase)).ToList();
        if (m1.Count == 1) return m1[0];
        var m2 = VERITABANI.Cihazlar.Where(c => StrArr(c, "modeller").Contains(kim.Model, StringComparer.OrdinalIgnoreCase)).ToList();
        if (m2.Count == 1) return m2[0];
        string kodTxt = " " + kim.Baseband + " " + kim.Boot;
        foreach (var c in VERITABANI.Cihazlar)
            foreach (var k in StrArr(c, "kodlar"))
                if (!string.IsNullOrEmpty(k) && kodTxt.IndexOf(k, StringComparison.OrdinalIgnoreCase) >= 0) return c;
        if (!string.IsNullOrEmpty(kim.Phys))
        {
            var m3 = VERITABANI.Cihazlar.Where(c => Str(c, "fiziksel") == kim.Phys).ToList();
            if (m3.Count == 1) return m3[0];
        }
        return null;
    }

    // ---------------- Cihaz listesi ----------------
    static List<Cihaz> GetDevices()
    {
        var list = new List<Cihaz>();
        foreach (var ln in RunAdb("devices", "-l"))
        {
            if (ln == null || !Regex.IsMatch(ln, "^\\S+\\s+device(\\s|$)")) continue;
            var p = Regex.Split(ln.Trim(), "\\s+");
            var seri = p[0];
            if (seri.Contains("._adb-")) continue;
            if (string.Join("", RunAdb("-s", seri, "get-state")).Trim() != "device") continue;
            var c = new Cihaz();
            c.Serial = seri;
            var m = Regex.Match(seri, "^(\\d{1,3}(?:\\.\\d{1,3}){3}):(\\d+)$");
            if (m.Success) { c.Tur = "Wi-Fi"; c.Ip = m.Groups[1].Value; c.Port = int.Parse(m.Groups[2].Value); }
            c.Kim = CihazBilgi(seri);
            var e = FindCihazEntry(c.Kim);
            c.Orijinal = e != null ? Str(e, "ad") : "?";
            list.Add(c);
        }
        var net = list.Where(x => x.Tur == "Wi-Fi").OrderBy(x => { try { return (IComparable)Version.Parse(x.Ip); } catch { return (IComparable)new Version(0, 0, 0, 0); } }).ThenBy(x => x.Port).ToList();
        var usb = list.Where(x => x.Tur == "USB").OrderBy(x => x.Serial).ToList();
        var all = net.Concat(usb).ToList();
        int w = KonsolGenisligi();
        int wSer = all.Count > 0 ? all.Max(x => x.Serial.Length) : 0;
        int snMax = 19, portMax = w >= 120 ? 30 : 22;
        int orjMax = w - 1 - 7 - 1 - wSer - 3 - snMax - 3 - 3 - portMax;
        if (orjMax < 20) orjMax = 20;
        foreach (var c in all)
        {
            string snTxt = c.Kim.Sn.Length > 0 ? "SN:" + c.Kim.Sn : "";
            string orjTxt = "O: " + c.Orijinal;
            if (c.Orijinal == "?" && c.Kim.Platform.Length > 0) orjTxt += " [" + c.Kim.Platform + "]";
            string portTxt = "P: " + c.Kim.Model + "/" + c.Kim.Device;
            c.Ozet = string.Format("{0} {1}   {2}   {3}   {4}",
                ("[" + c.Tur + "]").PadRight(7), c.Serial.PadRight(wSer),
                Kisalt(snTxt, snMax).PadRight(snMax), Kisalt(orjTxt, orjMax).PadRight(orjMax), Kisalt(portTxt, portMax));
        }
        return all;
    }

    static void ConnectAgCihazlari()
    {
        var bagli = RunAdb("devices").Select(x => (x ?? "").Split(' ')[0]).Where(x => x.Length > 0).ToList();
        foreach (var s in RunAdb("mdns", "services"))
        {
            var m = Regex.Match(s ?? "", "_adb\\._tcp\\s+(\\d{1,3}(?:\\.\\d{1,3}){3}:\\d+)");
            if (m.Success && !bagli.Contains(m.Groups[1].Value)) RunAdb("connect", m.Groups[1].Value);
        }
    }

    // ---------------- Ekran ----------------
    static Mode GetFiziksel()
    {
        var f = new Mode();
        var o = Shell("wm size");
        var m = Regex.Match(o, "Physical size: (\\d+x\\d+)");
        if (m.Success) f.Size = m.Groups[1].Value;
        o = Shell("wm density");
        m = Regex.Match(o, "Physical density: (\\d+)");
        if (m.Success) f.Dpi = m.Groups[1].Value;
        return f;
    }

    static string[] GetAktif()
    {
        var o = Shell("wm size");
        var m = Regex.Match(o, "Override size: (\\d+x\\d+)");
        string size = m.Success ? m.Groups[1].Value : (Regex.Match(o, "Physical size: (\\d+x\\d+)").Groups[1].Value);
        var d = Shell("wm density");
        var m2 = Regex.Match(d, "Override density: (\\d+)");
        string dpi = m2.Success ? m2.Groups[1].Value : Regex.Match(d, "Physical density: (\\d+)").Groups[1].Value;
        return new string[] { size, dpi };
    }

    static string GetFont() { return Shell("settings get system font_scale").Trim(); }

    static List<Mode> NewResModes(string size, string dpi)
    {
        var sonuc = new List<Mode>();
        var m = Regex.Match(size ?? "", "^(\\d+)x(\\d+)$");
        int d;
        if (!m.Success || !int.TryParse(dpi, out d)) return sonuc;
        int w = int.Parse(m.Groups[1].Value), h = int.Parse(m.Groups[2].Value);
        double[] olcekler = new double[] { 1.0, 0.75, 0.5 };
        foreach (var sc in olcekler)
        {
            int w2 = (int)(Math.Round(w * sc / 2) * 2);
            int h2 = (int)(Math.Round(h * sc / 2) * 2);
            int d2 = (int)Math.Round(d * sc);
            string ad = sc == 1.0 ? "Native" : (w2 >= 1080 ? "FHD+" : (w2 >= 720 ? "HD+" : "SD"));
            sonuc.Add(new Mode { Label = string.Format("{0} {1}x{2} ({3} dpi)", ad, w2, h2, d2), Size = w2 + "x" + h2, Dpi = d2.ToString() });
        }
        return sonuc;
    }

    static int GetResIndex()
    {
        var a = GetAktif();
        for (int m = 0; m < RES_MODES.Count; m++) if (RES_MODES[m].Size == a[0]) return m;
        return -1;
    }

    // ---------------- Yedekleme ----------------
    static void Yedekle(string etiket)
    {
        string marka = Shell("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = Char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Shell("getprop ro.product.model").Trim();
        string sn = Shell("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = SERIAL;
        string devn = Shell("getprop ro.product.device").Trim();
        string dir = Path.Combine(Path.Combine(Path.Combine(KOK, "yedek"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_"));
        Directory.CreateDirectory(dir);
        string ts = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string ad = Regex.Replace(etiket, "[^A-Za-z0-9]+", "_");
        string dosya = Path.Combine(dir, ad + "_" + ts + ".txt");
        var sb = new StringBuilder();
        sb.AppendLine("GSMTuner yedek - " + etiket + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("Marka: " + marka);
        sb.AppendLine("Model: " + model);
        sb.AppendLine("Device: " + devn);
        sb.AppendLine("Seri No (SN): " + sn);
        sb.AppendLine("ADB baglantisi: " + SERIAL);
        sb.AppendLine("Android: " + Shell("getprop ro.build.version.release").Trim());
        string imei = "";
        foreach (var kaynak in new string[] { "dumpsys iphonesubinfo 2>/dev/null", "service call iphonesubinfo 1 2>/dev/null", "getprop 2>/dev/null | grep -i imei" })
        {
            var t = Shell(kaynak);
            var mm = Regex.Match(t, "(?<!\\d)(\\d{15})(?!\\d)");
            if (mm.Success && !Regex.IsMatch(mm.Groups[1].Value, "^0+$")) { imei = mm.Groups[1].Value; break; }
        }
        if (imei.Length == 0)
        {
            string imeiDosya = Path.Combine(dir, "imei.txt");
            if (File.Exists(imeiDosya)) imei = File.ReadAllText(imeiDosya, Encoding.UTF8).Trim() + " [elle kayitli]";
            else imei = "okunamadi (sistem kisitlamasi; ana menuden \"IMEI kaydet (elle)\")";
        }
        sb.AppendLine("IMEI: " + imei);
        sb.AppendLine("Android ID: " + Shell("settings get secure android_id").Trim());
        sb.AppendLine("wm size: " + Shell("wm size").Replace("\n", " | "));
        sb.AppendLine("wm density: " + Shell("wm density").Replace("\n", " | "));
        sb.AppendLine("font_scale: " + GetFont());
        sb.AppendLine("--- pm list packages -e --user 0 ---");
        foreach (var x in RunAdb("-s", SERIAL, "shell", "pm list packages -e --user 0")) sb.AppendLine(x);
        sb.AppendLine("--- pm list packages -d --user 0 ---");
        foreach (var x in RunAdb("-s", SERIAL, "shell", "pm list packages -d --user 0")) sb.AppendLine(x);
        sb.AppendLine("--- pm list packages -u --user 0 ---");
        foreach (var x in RunAdb("-s", SERIAL, "shell", "pm list packages -u --user 0")) sb.AppendLine(x);
        File.WriteAllText(dosya, sb.ToString(), new UTF8Encoding(false));
        Yaz("Yedek alındı: " + dosya, ConsoleColor.DarkGray);
    }

    // ---------------- Seçim kaydet/yükle ----------------
    static string SecimlerDir { get { return Path.Combine(KOK, "secimler"); } }

    static string SaveSecim(List<Ent> entries, Dictionary<int, bool> targets, string ad)
    {
        Directory.CreateDirectory(SecimlerDir);
        var liste = new List<Dictionary<string, object>>();
        foreach (var k in targets.Keys)
            if (k < entries.Count)
                liste.Add(new Dictionary<string, object> { { "pkg", entries[k].PkgName }, { "hedef", targets[k] } });
        if (liste.Count == 0) return null;
        string dosya = Path.Combine(SecimlerDir, Regex.Replace(ad, "[^\\w\\s-]+", "_").Trim() + ".json");
        File.WriteAllText(dosya, new JavaScriptSerializer().Serialize(liste), new UTF8Encoding(false));
        return dosya;
    }

    static int LoadSecim(List<Ent> entries, Dictionary<int, bool> targets, string dosya)
    {
        int adet = 0;
        var veri = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(dosya, Encoding.UTF8));
        foreach (var v in veri)
        {
            string pkg = v["pkg"].ToString();
            bool hedef = Convert.ToBoolean(v["hedef"]);
            for (int j = 0; j < entries.Count; j++)
                if (entries[j].PkgName == pkg && entries[j].On != hedef) { targets[j] = hedef; adet++; }
        }
        return adet;
    }

    // ---------------- Paket secim menusu ----------------
    static string CheckMenu(List<Ent> entries, string title)
    {
        int i = 0;
        string filtre = "";
        bool filtreModu = false;
        while (true)
        {
            var gorunen = new List<int>();
            for (int j = 0; j < entries.Count; j++)
                if (filtre.Length == 0 || entries[j].Label.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) gorunen.Add(j);
            if (gorunen.Count == 0) i = 0;
            else if (i >= gorunen.Count) i = gorunen.Count - 1;
            Console.Clear();
            Yaz(title, ConsoleColor.Cyan);
            if (filtre.Length > 0) Yaz("Filtre: " + filtre, ConsoleColor.White);
            Yaz("Boşluk: değiştir, Sol/Sağ: sütun, Yukarı/Aşağı: gezin", ConsoleColor.DarkGray);
            Yaz("A: reklam kapat, /: ara, S: kaydet, L: yükle, Enter: uygula, Esc: geri, Q: çık", ConsoleColor.DarkGray);
            if (filtreModu) Yaz("ARAMA MODU: harf yaz, Backspace sil, Enter bitir, Esc temizle", ConsoleColor.Yellow);
            Console.WriteLine();
            int w = KonsolGenisligi();
            int colW = 38;
            int cols = Math.Max(1, (w - 1) / colW);
            int rows = Math.Max(1, (int)Math.Ceiling((double)gorunen.Count / cols));
            if (gorunen.Count == 0) Yaz("  (eşleşen paket yok)", ConsoleColor.DarkGray);
            for (int r = 0; r < rows; r++)
            {
                for (int c = 0; c < cols; c++)
                {
                    int pos = c * rows + r;
                    if (pos >= gorunen.Count) continue;
                    int j = gorunen[pos];
                    bool cur = entries[j].On;
                    bool tgt = TARGETS.ContainsKey(j) ? TARGETS[j] : cur;
                    bool changed = tgt != cur;
                    string stateTxt = changed ? (tgt ? "-> AÇIK" : "-> KAPALI") : (entries[j].Durum == "kaldirildi" ? "KALDIRILDI" : (tgt ? "AÇIK" : "KAPALI"));
                    string txt = Kisalt(entries[j].Label, 25).PadRight(25) + " " + stateTxt;
                    bool son = (c == cols - 1) || (pos + rows >= gorunen.Count);
                    string pad = son ? txt : txt.PadRight(colW);
                    if (pos == i && changed) YazKismi(" " + pad, ConsoleColor.Black, ConsoleColor.Yellow);
                    else if (pos == i) YazKismi(" " + pad, ConsoleColor.Black, ConsoleColor.White);
                    else if (changed) YazKismi(" " + pad, ConsoleColor.Yellow);
                    else if (entries[j].Durum == "kaldirildi") YazKismi(" " + pad, ConsoleColor.Magenta);
                    else if (tgt) YazKismi(" " + pad, ConsoleColor.Green);
                    else YazKismi(" " + pad, ConsoleColor.Red);
                }
                Console.WriteLine();
            }
            Console.WriteLine();
            if (gorunen.Count > 0)
            {
                var se = entries[gorunen[i]];
                if (se.Grup == "reklam") Yaz("REKLAM/TAKİP yazılımı", ConsoleColor.Magenta);
                if (!string.IsNullOrEmpty(se.Risk)) Yaz("DİKKAT: " + se.Risk, ConsoleColor.Red);
                if (!string.IsNullOrEmpty(se.Not)) Yaz("Not: " + se.Not, ConsoleColor.DarkGray);
            }
            var k = Console.ReadKey(true);
            if (filtreModu)
            {
                if (k.Key == ConsoleKey.Enter) filtreModu = false;
                else if (k.Key == ConsoleKey.Escape) { filtre = ""; filtreModu = false; i = 0; }
                else if (k.Key == ConsoleKey.Backspace) { if (filtre.Length > 0) filtre = filtre.Substring(0, filtre.Length - 1); }
                else if ((int)k.KeyChar >= 32) filtre += k.KeyChar;
                continue;
            }
            if (k.Key == ConsoleKey.UpArrow) { if (i > 0) i--; }
            else if (k.Key == ConsoleKey.DownArrow) { if (i < gorunen.Count - 1) i++; }
            else if (k.Key == ConsoleKey.LeftArrow) { if (i >= rows) i -= rows; }
            else if (k.Key == ConsoleKey.RightArrow)
            {
                if (gorunen.Count > 0)
                {
                    int col = i / rows;
                    if (col < cols - 1)
                    {
                        int hedef = i + rows;
                        if (hedef >= gorunen.Count) hedef = gorunen.Count - 1;
                        i = hedef;
                    }
                }
            }
            else if (k.KeyChar == '/') filtreModu = true;
            else if (k.Key == ConsoleKey.A)
            {
                for (int j = 0; j < entries.Count; j++)
                {
                    if (entries[j].Grup != "reklam") continue;
                    if (entries[j].On) TARGETS[j] = false;
                    else if (TARGETS.ContainsKey(j)) TARGETS.Remove(j);
                }
            }
            else if (k.Key == ConsoleKey.S)
            {
                string ad = ReadHost("Seçim adı (boş = iptal)");
                if (!string.IsNullOrEmpty(ad))
                {
                    string ds = SaveSecim(entries, TARGETS, ad);
                    if (ds != null) { Yaz("Seçim kaydedildi: " + ds, ConsoleColor.Green); System.Threading.Thread.Sleep(2000); }
                    else { Yaz("Kaydedilecek işaret yok (önce Boşluk/A ile işaretle).", ConsoleColor.Yellow); System.Threading.Thread.Sleep(2000); }
                }
            }
            else if (k.Key == ConsoleKey.L)
            {
                var dosyalar = Directory.Exists(SecimlerDir) ? Directory.GetFiles(SecimlerDir, "*.json").OrderBy(x => x).ToList() : new List<string>();
                if (dosyalar.Count == 0) { Yaz("Kayıtlı seçim yok.", ConsoleColor.Yellow); System.Threading.Thread.Sleep(2000); }
                else
                {
                    var adlar = dosyalar.Select(x => Path.GetFileNameWithoutExtension(x)).ToArray();
                    int sec = ArrowMenu("Yüklenecek seçim", adlar, 0, null, null);
                    if (sec == -2) return "QUIT";
                    if (sec >= 0)
                    {
                        int adet = LoadSecim(entries, TARGETS, dosyalar[sec]);
                        Yaz(adet + " paket işaretlendi (Enter ile uygula).", ConsoleColor.Green); System.Threading.Thread.Sleep(2000);
                    }
                }
            }
            else if (k.Key == ConsoleKey.Spacebar)
            {
                if (gorunen.Count > 0)
                {
                    int j = gorunen[i];
                    bool cur = entries[j].On;
                    if (TARGETS.ContainsKey(j) && TARGETS[j] != cur) TARGETS.Remove(j);
                    else TARGETS[j] = !cur;
                }
            }
            else if (k.Key == ConsoleKey.Enter) return "APPLY";
            else if (k.Key == ConsoleKey.Escape) { if (filtre.Length > 0) { filtre = ""; i = 0; } else return "BACK"; }
            else if (k.Key == ConsoleKey.Q) return "QUIT";
        }
    }

    // ---------------- Islemler ----------------
    static void PaketMenusu()
    {
        var lists = GetPkgLists();
        var reklam = new List<Ent>();
        var diger = new List<Ent>();
        foreach (var p in KATALOG)
        {
            string durum = PkgDurum(lists, p.PkgName);
            if (durum == "-") continue;
            var e = new Ent { Label = p.Label, PkgName = p.PkgName, Not = p.Not, Risk = p.Risk, Grup = p.Grup, Durum = durum, On = durum == "açık" };
            if (p.Grup == "reklam") { e.Label = "(!) " + e.Label; reklam.Add(e); }
            else diger.Add(e);
        }
        ENTRIES = reklam.Concat(diger).ToList();
        if (ENTRIES.Count == 0) { Yaz("Bu cihazda listedeki paketlerin hiçbiri yok.", ConsoleColor.Yellow); System.Threading.Thread.Sleep(2000); return; }
        string act = CheckMenu(ENTRIES, "Gereksiz paketler - AÇIK olanlar çalışır (! = reklam/takip)");
        if (act == "QUIT") Environment.Exit(0);
        if (act == "APPLY") Uygula();
    }

    static void Uygula()
    {
        var plan = new List<KeyValuePair<int, bool>>();
        foreach (int k in TARGETS.Keys.OrderBy(x => x))
        {
            if (k >= ENTRIES.Count) continue;
            if (TARGETS[k] == ENTRIES[k].On) continue;
            plan.Add(new KeyValuePair<int, bool>(k, TARGETS[k]));
        }
        if (plan.Count == 0) { TARGETS.Clear(); return; }
        var ozet = plan.Select(x => ENTRIES[x.Key].Label + (x.Value ? " -> AÇIK" : " -> KAPALI") + (string.IsNullOrEmpty(ENTRIES[x.Key].Risk) ? "" : " [DİKKAT]")).ToList();
        string oz = string.Join(", ", ozet.Take(5));
        if (ozet.Count > 5) oz += string.Format("... (+{0} paket daha)", ozet.Count - 5);
        if (!Onay("Uygulanacak: " + oz + " | Onaylıyor musun?")) return;
        Yedekle("paket_degisikligi");
        int ok = 0, fail = 0;
        var basarisiz = new List<Ent>();
        foreach (var pl in plan)
        {
            var e = ENTRIES[pl.Key];
            AdbSonuc res;
            if (pl.Value) res = e.Durum == "kaldirildi" ? InvokeAdb("cmd package install-existing " + e.PkgName) : InvokeAdb("pm enable " + e.PkgName);
            else res = InvokeAdb("pm disable-user --user 0 " + e.PkgName);
            if (res.Ok) ok++;
            else
            {
                fail++;
                if (!pl.Value) basarisiz.Add(e);
                Yaz("  [HATA] " + e.Label + ": " + res.Text, ConsoleColor.Red);
            }
        }
        if (ok > 0) Yaz(ok + " paket değiştirildi.", ConsoleColor.Green);
        if (fail > 0) Yaz(fail + " paket değiştirilemedi (root gerekebilir).", ConsoleColor.Red);
        if (basarisiz.Count > 0 && Onay(basarisiz.Count + " paket sistem koruması yüzünden kapatılamadı. 'Kullanıcı için kaldır' (uninstall --user 0) denensin mi? Menüden AÇIK yaparak geri yüklenebilir, fabrika ayarında geri gelir."))
        {
            int ok2 = 0, fail2 = 0;
            foreach (var e in basarisiz)
            {
                var res = InvokeAdb("pm uninstall --user 0 " + e.PkgName);
                if (res.Ok) ok2++;
                else { fail2++; Yaz("  [HATA] " + e.Label + ": " + res.Text, ConsoleColor.Red); }
            }
            if (ok2 > 0) Yaz(ok2 + " paket kullanıcı için kaldırıldı.", ConsoleColor.Green);
            if (fail2 > 0) Yaz(fail2 + " paket kaldırılamadı (root gerekir).", ConsoleColor.Red);
        }
        if (ok + fail > 0) System.Threading.Thread.Sleep(2000);
        TARGETS.Clear();
    }

    static void CozunurlukMenusu()
    {
        int ri = GetResIndex();
        var sec = new List<string>();
        for (int m = 0; m < RES_MODES.Count; m++)
        {
            var et = new List<string>();
            if (m == ri) et.Add("mevcut");
            if (m == 0) et.Add("önerilen (orijinal)");
            sec.Add(RES_MODES[m].Label + (et.Count > 0 ? "  <= " + string.Join(", ", et) : ""));
        }
        sec.Add("Özel değer gir");
        int s = ArrowMenu("Ekran çözünürlüğü\nDonanım (orijinal): " + FIZ.Size + " @ " + FIZ.Dpi, sec.ToArray(), Math.Max(0, ri), null, null);
        if (s == -2) Environment.Exit(0);
        if (s < 0) return;
        if (s == RES_MODES.Count)
        {
            string gir = ReadHost("Genişlik x Yükseklik (ör. 1080x2220)");
            if (gir == null || !Regex.IsMatch(gir.Trim(), "^\\d+x\\d+$")) { Yaz("Geçersiz değer.", ConsoleColor.Red); System.Threading.Thread.Sleep(1500); return; }
            string dpiGir = ReadHost("dpi (ör. 420)");
            if (dpiGir == null || !Regex.IsMatch(dpiGir.Trim(), "^\\d+$")) { Yaz("Geçersiz dpi.", ConsoleColor.Red); System.Threading.Thread.Sleep(1500); return; }
            Yedekle("cozunurluk_ozel");
            var r1 = InvokeAdb("wm size " + gir.Trim());
            var r2 = InvokeAdb("wm density " + dpiGir.Trim());
            Yaz(r1.Ok && r2.Ok ? "Uygulandı." : "HATA: çözünürlük uygulanamadı.", r1.Ok && r2.Ok ? ConsoleColor.Green : ConsoleColor.Red);
            System.Threading.Thread.Sleep(2000);
        }
        else
        {
            Yedekle("cozunurluk");
            AdbSonuc r1, r2;
            if (s == 0) { r1 = InvokeAdb("wm size reset"); r2 = InvokeAdb("wm density reset"); }
            else { r1 = InvokeAdb("wm size " + RES_MODES[s].Size); r2 = InvokeAdb("wm density " + RES_MODES[s].Dpi); }
            Yaz(r1.Ok && r2.Ok ? "Uygulandı." : "HATA: çözünürlük uygulanamadı.", r1.Ok && r2.Ok ? ConsoleColor.Green : ConsoleColor.Red);
            System.Threading.Thread.Sleep(2000);
        }
    }

    static void YaziMenusu()
    {
        string[] olcekler = { "0.85", "1.0", "1.15", "1.3", "1.4", "1.5" };
        string cur = GetFont();
        int ci = Array.IndexOf(olcekler, cur);
        var sec = new List<string>();
        for (int f = 0; f < olcekler.Length; f++)
        {
            var et = new List<string>();
            if (f == ci) et.Add("mevcut");
            if (olcekler[f] == "1.0") et.Add("önerilen (varsayılan)");
            sec.Add("Ölçek " + olcekler[f] + (et.Count > 0 ? "  <= " + string.Join(", ", et) : ""));
        }
        int s = ArrowMenu("Yazı tipi boyutu (mevcut: " + cur + ")", sec.ToArray(), Math.Max(0, ci), null, null);
        if (s == -2) Environment.Exit(0);
        if (s < 0) return;
        Yedekle("yazi_boyutu");
        var res = InvokeAdb("settings put system font_scale " + olcekler[s]);
        if (res.Ok) Yaz("Yazı ölçeği " + olcekler[s] + " yapıldı.", ConsoleColor.Green);
        else Yaz("HATA: yazı ölçeği değiştirilemedi. " + res.Text, ConsoleColor.Red);
        System.Threading.Thread.Sleep(2000);
    }

    static void AodDressroom(bool aod)
    {
        var lists = GetPkgLists();
        string pkg = aod ? "com.samsung.android.app.aodservice" : "com.samsung.android.app.dressroom";
        string ad = aod ? "AOD" : "Dressroom";
        string durum = PkgDurum(lists, pkg);
        if (durum == "-") { Yaz("Bu cihazda " + ad + " paketi yok.", ConsoleColor.Yellow); System.Threading.Thread.Sleep(2000); return; }
        bool on = durum == "açık";
        string q = on ? (aod ? "AOD kapatılsın mı?" : "Dressroom kapatılsın mı? Tema/duvar kağıdı değiştirilemez!") : ad + " açılsın mı?";
        if (!Onay(q)) return;
        Yedekle(aod ? "aod" : "dressroom");
        var res = on ? InvokeAdb("pm disable-user --user 0 " + pkg) : InvokeAdb("pm enable " + pkg);
        if (!res.Ok) { Yaz("HATA: " + res.Text, ConsoleColor.Red); System.Threading.Thread.Sleep(2000); }
    }

    static void YenidenBaslat()
    {
        if (!Onay("Telefon yeniden başlatılsın mı?")) return;
        RunAdb("-s", SERIAL, "reboot");
        Environment.Exit(0);
    }

    // ---------------- Ana dongu ----------------
    static Cihaz SECILEN;
    static DateTime SON_TARAMA = DateTime.MinValue;

    static string[] AnaMenuSatirlari()
    {
        var lists = GetPkgLists();
        int var = 0, kap = 0;
        foreach (var p in KATALOG)
        {
            string d = PkgDurum(lists, p.PkgName);
            if (d == "-") continue;
            var++;
            if (d == "kapalı" || d == "kaldirildi") kap++;
        }
        string pkgTxt = var == 0 ? "-" : (kap == var ? "KAPALI" : (kap == 0 ? "AÇIK" : string.Format("KARMA ({0}/{1})", kap, var)));
        var a = GetAktif();
        return new string[] {
            "Gereksiz paketler (" + var + ")          " + pkgTxt,
            "Ekran çözünürlüğü               " + a[0] + " @ " + a[1],
            "Yazı tipi boyutu               " + GetFont(),
            "Always On Display (AOD)        " + PkgDurum(lists, "com.samsung.android.app.aodservice").ToUpperInvariant(),
            "Dressroom (tema servisi)        " + PkgDurum(lists, "com.samsung.android.app.dressroom").ToUpperInvariant(),
            "Yeniden başlat"
        };
    }

    static void AnaDongu()
    {
        int sel = 0;
        while (true)
        {
            if ((DateTime.Now - SON_TARAMA).TotalSeconds >= 15)
            {
                SON_TARAMA = DateTime.Now;
                ConnectAgCihazlari();
            }
            if (!TestDevice())
            {
                Console.Clear();
                Yaz("Cihaz bağlantısı yok: " + SERIAL, ConsoleColor.Red);
                Yaz("Kabloyu kontrol edin. Bağlanınca Enter, cihaz seçimi için Esc, çıkmak için Q.", ConsoleColor.DarkGray);
                var kk = Console.ReadKey(true);
                if (kk.Key == ConsoleKey.Q) Environment.Exit(1);
                continue;
            }
            var lines = AnaMenuSatirlari();
            string baslik = "GSMTuner - Cihaz: " + SERIAL;
            if (SECILEN != null)
            {
                baslik += "\nO: " + SECILEN.Orijinal + "   P: " + SECILEN.Kim.Model + "/" + SECILEN.Kim.Device;
                if (SECILEN.Kim.Sn.Length > 0) baslik += "   SN:" + SECILEN.Kim.Sn;
            }
            var ak = GetAktif();
            baslik += "\nEkran: " + ak[0] + " @ " + ak[1] + "   Yazı: " + GetFont();
            string alt = FIZ != null && !string.IsNullOrEmpty(FIZ.Size) ? "Orijinal (donanım) ayarlar: " + FIZ.Size + " @ " + FIZ.Dpi : "";
            int r = ArrowMenu(baslik, lines, sel, alt, "Yukarı/Aşağı: gezin, Enter: seç, Q: çık");
            if (r == -2) Environment.Exit(0);
            if (r < 0) continue;
            sel = r;
            if (r == 0) PaketMenusu();
            else if (r == 1) CozunurlukMenusu();
            else if (r == 2) YaziMenusu();
            else if (r == 3) AodDressroom(true);
            else if (r == 4) AodDressroom(false);
            else if (r == 5) YenidenBaslat();
        }
    }

    // ---------------- Giris ----------------
    static void Main(string[] args)
    {
        try { Console.OutputEncoding = Encoding.UTF8; } catch { }
        KOK = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        if (args.Length > 0 && args[0].Length > 0) KOK = Path.GetFullPath(args[0]).TrimEnd('\\');
        KATALOG = Katalog.Liste();
        DbYukle();
        ConnectAgCihazlari();
        bool redirected = Console.IsInputRedirected;
        var cihazlar = GetDevices();
        Cihaz sec = null;
        if (cihazlar.Count == 1) sec = cihazlar[0];
        else if (redirected)
        {
            if (cihazlar.Count == 0) { Yaz("Bağlı cihaz bulunamadı.", ConsoleColor.Yellow); Environment.Exit(1); }
            for (int j = 0; j < cihazlar.Count; j++) Yaz(string.Format("  [{0}] {1}", j + 1, cihazlar[j].Ozet));
            Yaz("Cihaz numarası");
            string n = Console.ReadLine();
            int num;
            if (n != null && int.TryParse(n, out num) && num >= 1 && num <= cihazlar.Count) sec = cihazlar[num - 1];
        }
        else
        {
            if (cihazlar.Count == 0)
            {
                Yaz("Bağlı cihaz bulunamadı.", ConsoleColor.Yellow);
                Yaz("İpucu: cihaz \"unauthorized\" ise telefondaki izin penceresini onaylayın.", ConsoleColor.DarkGray);
                Environment.Exit(1);
            }
            var satirlar = cihazlar.Select(x => x.Ozet).ToArray();
            int s = ArrowMenu("Hedef cihazı seçin (Wi-Fi: IP küçükten büyüğe, sonra USB)", satirlar, 0, null, null);
            if (s == -2) Environment.Exit(0);
            if (s >= 0) sec = cihazlar[s];
        }
        if (sec == null) { Yaz("İptal edildi."); Environment.Exit(1); }
        SECILEN = sec;
        SERIAL = sec.Serial;
        FIZ = GetFiziksel();
        RES_MODES = NewResModes(FIZ.Size, FIZ.Dpi);
        if (redirected)
        {
            Yaz("Cihaz: " + SERIAL);
            var lines = AnaMenuSatirlari();
            for (int j = 0; j < lines.Length; j++) Yaz(string.Format("  [{0}] {1}", j + 1, lines[j]));
            Environment.Exit(0);
        }
        AnaDongu();
    }
}
