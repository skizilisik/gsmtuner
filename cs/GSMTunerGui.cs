// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

class GuiCihaz
{
    public string Serial;
    public string Tur = "USB";
    public string Ip = "";
    public int Port;
    public string Model = "", Device = "", Phys = "", Vendor = "", Sn = "";
    public string Orijinal = "?";
    public string AdbDurum = "device";
    public override string ToString()
    {
        return "[" + Tur + "]" + (AdbDurum != "device" ? "(" + AdbDurum + ")" : "") + " " + Serial + "   O: " + Orijinal + "   P: " + Model + "/" + Device;
    }
}

class GuiEnt
{
    public string Label; public string PkgName; public string Not; public string Risk;
    public string Grup; public string Durum; public bool On; public bool Hedef;
    public override string ToString()
    {
        string hedefTxt = Hedef == On ? (On ? "AÇIK" : "KAPALI") : (Hedef ? "-> AÇIK" : "-> KAPALI");
        string d = Durum == "kaldirildi" ? "KALDIRILDI" : hedefTxt;
        return Label.PadRight(26) + " " + d;
    }
}

static class GuiDb
{
    public static List<Dictionary<string, object>> Cihazlar = new List<Dictionary<string, object>>();
    public static List<Dictionary<string, object>> Baglar = new List<Dictionary<string, object>>();

    public static void Yukle(string kok)
    {
        Cihazlar = new List<Dictionary<string, object>>();
        Baglar = new List<Dictionary<string, object>>();
        string yol = Path.Combine(kok, "device_db.json");
        if (!File.Exists(yol)) return;
        try
        {
            var kokD = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(File.ReadAllText(yol, Encoding.UTF8));
            object v;
            if (kokD.TryGetValue("cihazlar", out v)) Cihazlar = ToDictList(v);
            if (kokD.TryGetValue("baglar", out v)) Baglar = ToDictList(v);
        }
        catch { }
    }

    static List<Dictionary<string, object>> ToDictList(object v)
    {
        var sonuc = new List<Dictionary<string, object>>();
        var arr = v as IEnumerable;
        if (arr == null) return sonuc;
        foreach (var o in arr) { var d = o as Dictionary<string, object>; if (d != null) sonuc.Add(d); }
        return sonuc;
    }

    public static List<string> StrArr(Dictionary<string, object> d, string key)
    {
        var sonuc = new List<string>();
        object v;
        if (!d.TryGetValue(key, out v) || v == null) return sonuc;
        var arr = v as IEnumerable;
        if (arr != null && !(v is string)) { foreach (var o in arr) if (o != null) sonuc.Add(o.ToString()); return sonuc; }
        sonuc.Add(v.ToString());
        return sonuc;
    }

    public static string Str(Dictionary<string, object> d, string key)
    {
        object v;
        if (d.TryGetValue(key, out v) && v != null) return v.ToString();
        return "";
    }

    public static Dictionary<string, object> Bul(GuiCihaz c)
    {
        string anahtar = c.Device + "|" + c.Model + "|" + c.Phys;
        foreach (var b in Baglar)
            if (Str(b, "anahtar") == anahtar)
            {
                var es = Cihazlar.Where(x => Str(x, "id") == Str(b, "cihazId")).ToList();
                if (es.Count == 1) return es[0];
            }
        if (!string.IsNullOrEmpty(c.Sn))
        {
            var es = Cihazlar.Where(x => StrArr(x, "seriler").Contains(c.Sn, StringComparer.OrdinalIgnoreCase)).ToList();
            if (es.Count == 1) return es[0];
        }
        if (!string.IsNullOrEmpty(c.Vendor))
            foreach (var x in Cihazlar)
                foreach (var v in StrArr(x, "vendorlar"))
                    if (!string.IsNullOrEmpty(v) && Regex.IsMatch(c.Vendor, "/" + Regex.Escape(v) + "[/:]", RegexOptions.IgnoreCase)) return x;
        var m1 = Cihazlar.Where(x => StrArr(x, "cihazlar").Contains(c.Device, StringComparer.OrdinalIgnoreCase)).ToList();
        if (m1.Count == 1) return m1[0];
        var m2 = Cihazlar.Where(x => StrArr(x, "modeller").Contains(c.Model, StringComparer.OrdinalIgnoreCase)).ToList();
        if (m2.Count == 1) return m2[0];
        if (!string.IsNullOrEmpty(c.Phys))
        {
            var m3 = Cihazlar.Where(x => Str(x, "fiziksel") == c.Phys).ToList();
            if (m3.Count == 1) return m3[0];
        }
        return null;
    }
}

// Yedek dosyalari icin istege bagli AES-256 sifreleme (PBKDF2 + CBC)
static class YedekSifre
{
    public const string Baslik = "GSMENC1";

    public static string SifreSor(string baslik)
    {
        var f = new Form
        {
            Text = baslik, Width = 380, Height = 180,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false,
            Font = new Font("Segoe UI", 9f)
        };
        var lbl = new Label { Text = "Şifre (boş bırak = şifresiz):", Left = 12, Top = 12, Width = 330 };
        var tb = new TextBox { Left = 12, Top = 38, Width = 330, UseSystemPasswordChar = true };
        var ok = new Button { Text = "Tamam", Left = 186, Top = 78, Width = 75, DialogResult = DialogResult.OK };
        var ipt = new Button { Text = "İptal", Left = 267, Top = 78, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.Add(lbl); f.Controls.Add(tb); f.Controls.Add(ok); f.Controls.Add(ipt);
        f.AcceptButton = ok; f.CancelButton = ipt;
        return f.ShowDialog() == DialogResult.OK ? tb.Text : null;
    }

    public static bool SifreliMi(string dosya)
    {
        try
        {
            using (var fs = File.OpenRead(dosya))
            {
                var b = new byte[Baslik.Length];
                if (fs.Read(b, 0, b.Length) != b.Length) return false;
                return Encoding.ASCII.GetString(b) == Baslik;
            }
        }
        catch { return false; }
    }

    public static bool Sifrele(string dosya, string sifre)
    {
        try
        {
            byte[] veri = File.ReadAllBytes(dosya);
            var tuz = new byte[16];
            using (var rng = new RNGCryptoServiceProvider()) rng.GetBytes(tuz);
            using (var kdf = new Rfc2898DeriveBytes(sifre, tuz, 10000))
            using (var aes = new RijndaelManaged())
            {
                aes.Mode = CipherMode.CBC;
                aes.Padding = PaddingMode.PKCS7;
                aes.Key = kdf.GetBytes(32);
                aes.GenerateIV();
                using (var enc = aes.CreateEncryptor())
                using (var fs = File.Create(dosya + ".enc"))
                {
                    var bas = Encoding.ASCII.GetBytes(Baslik);
                    fs.Write(bas, 0, bas.Length);
                    fs.Write(tuz, 0, tuz.Length);
                    fs.Write(aes.IV, 0, aes.IV.Length);
                    using (var cs = new CryptoStream(fs, enc, CryptoStreamMode.Write))
                        cs.Write(veri, 0, veri.Length);
                }
            }
            File.Delete(dosya);
            return true;
        }
        catch { return false; }
    }

    public static bool SifreCoz(string dosya, string sifre, string hedef)
    {
        try
        {
            using (var fs = File.OpenRead(dosya))
            {
                var bas = new byte[Baslik.Length];
                fs.Read(bas, 0, bas.Length);
                if (Encoding.ASCII.GetString(bas) != Baslik) return false;
                var tuz = new byte[16]; fs.Read(tuz, 0, 16);
                var iv = new byte[16]; fs.Read(iv, 0, 16);
                using (var kdf = new Rfc2898DeriveBytes(sifre, tuz, 10000))
                using (var aes = new RijndaelManaged())
                {
                    aes.Mode = CipherMode.CBC;
                    aes.Padding = PaddingMode.PKCS7;
                    aes.Key = kdf.GetBytes(32);
                    aes.IV = iv;
                    using (var dec = aes.CreateDecryptor())
                    using (var cs = new CryptoStream(fs, dec, CryptoStreamMode.Read))
                    using (var hf = File.Create(hedef))
                        cs.CopyTo(hf);
                }
            }
            return true;
        }
        catch { return false; }
    }
}

class HesapForm : Form
{
    string KOK, SERIAL;
    ListBox lb;
    TextBox txtBilgi, txtLog;
    Label lblUyari;
    List<Dictionary<string, object>> hesaplar = new List<Dictionary<string, object>>();
    bool ROOT;

    public HesapForm(string kok, string serial)
    {
        KOK = kok; SERIAL = serial;
        Text = "GSMTuner - Hesaplar";
        Width = 760; Height = 600;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);
        try { this.Icon = new System.Drawing.Icon(Path.Combine(KOK, "icon.ico")); } catch { }
        ROOT = Adb("-s", SERIAL, "shell", "su -c 'id -u'").Any(x => x.Trim() == "0");
        Kur();
        Yenile();
    }

    static string[] Adb(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo("adb");
            foreach (var a in args) psi.Arguments += (psi.Arguments.Length > 0 ? " " : "") + "\"" + a.Replace("\"", "\\\"") + "\"";
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; psi.RedirectStandardInput = true;
            psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
            var p = Process.Start(psi);
            try
            {
                var tOut = p.StandardOutput.ReadToEndAsync();
                var tErr = p.StandardError.ReadToEndAsync();
                try { p.StandardInput.Close(); } catch { }
                p.WaitForExit();
                string o = "", e = "";
                try { o = tOut.Result; } catch { }
                try { e = tErr.Result; } catch { }
                return (o + "\n" + e).Replace("\r", "").Split('\n');
            }
            finally { try { p.Dispose(); } catch { } }
        }
        catch { return new string[] { }; }
    }

    string Sh(string cmd) { return string.Join("\n", Adb("-s", SERIAL, "shell", cmd)).Trim(); }

    void Log(string s)
    {
        txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        lblUyari.Text = s;
    }

    void Kur()
    {
        var ust = new Panel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
        var lbl = new Label { Text = "Cihaz: " + SERIAL + "   ROOT: " + (ROOT ? "VAR" : "YOK") + "   (AccountManager)", AutoSize = true, Location = new Point(8, 13) };
        var bYenile = new Button { Text = "Yenile", Left = 620, Top = 6, Width = 60, Height = 26 };
        bYenile.Click += delegate { Yenile(); };
        ust.Controls.AddRange(new Control[] { lbl, bYenile });

        lb = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9f), IntegralHeight = false };
        lb.SelectedIndexChanged += delegate { Bilgi(); };

        var sag = new Panel { Dock = DockStyle.Right, Width = 320 };
        txtBilgi = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f), Text = "Bir hesap seçin." };
        sag.Controls.Add(txtBilgi);

        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(6) };
        var bYedek = new Button { Text = "Listeyi yedekle", Width = 115 };
        bYedek.Click += delegate { Yedekle(); };
        var bRoot = new Button { Text = "Root DB yedekle", Width = 125, Enabled = ROOT };
        bRoot.Click += delegate { RootYedekle(); };
        var bEkle = new Button { Text = "Hesap ekle ekranı", Width = 125 };
        bEkle.Click += delegate { Ac("android.settings.ADD_ACCOUNT_SETTINGS"); };
        var bAyar = new Button { Text = "Ayarlara git", Width = 95 };
        bAyar.Click += delegate { Ac("android.settings.SETTINGS"); };
        var bKapat = new Button { Text = "Kapat", Width = 70 };
        bKapat.Click += delegate { Close(); };
        butonlar.Controls.AddRange(new Control[] { bYedek, bRoot, bEkle, bAyar, bKapat });

        lblUyari = new Label { Dock = DockStyle.Bottom, Height = 42, BackColor = Color.FromArgb(255, 250, 230), ForeColor = Color.DarkRed, Padding = new Padding(6, 4, 6, 3),
            Text = "DİKKAT: Şifre ve erişim token'ları adb ile okunamaz (root gerekir). Bu ekran hesap adlarını/tiplerini yedekler; giriş bilgilerini YEDEKLEMEZ." };
        txtLog = new TextBox { Dock = DockStyle.Bottom, Height = 110, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f) };

        Controls.Add(lb);
        Controls.Add(sag);
        Controls.Add(butonlar);
        Controls.Add(lblUyari);
        Controls.Add(txtLog);
        Controls.Add(ust);
    }

    void Yenile()
    {
        hesaplar.Clear();
        lb.Items.Clear();
        foreach (var line in Sh("dumpsys account").Split('\n'))
        {
            var m = Regex.Match(line, "Account \\{name=(.*), type=(.*)\\}");
            if (!m.Success) continue;
            var d = new Dictionary<string, object>();
            d["name"] = m.Groups[1].Value.Trim();
            d["type"] = m.Groups[2].Value.Trim();
            hesaplar.Add(d);
            lb.Items.Add(d["name"] + "   |   " + d["type"]);
        }
        Log(hesaplar.Count + " hesap okundu.");
    }

    void Bilgi()
    {
        if (lb.SelectedIndex < 0 || lb.SelectedIndex >= hesaplar.Count) { txtBilgi.Text = "Bir hesap seçin."; return; }
        var d = hesaplar[lb.SelectedIndex];
        string tur = d["type"].ToString();
        var sb = new StringBuilder();
        sb.AppendLine("Hesap: " + d["name"]);
        sb.AppendLine("Tür: " + tur);
        sb.AppendLine();
        if (tur == "com.google") sb.AppendLine("Google hesabı: Gmail, Play Store, Drive, senkronizasyon ve yedekleme için kullanılır.");
        else if (tur.Contains("samsung")) sb.AppendLine("Samsung hesabı: Samsung Cloud, Find My Mobile, Galaxy Store ve cihaz koruma için kullanılır.");
        else if (tur.Contains("tachyon")) sb.AppendLine("Google Meet/Duo yerel hesabı: görüntülü arama kimliği.");
        else if (tur.Contains("telegram")) sb.AppendLine("Telegram oturum kimliği: uygulama içinde giriş yapılır.");
        else sb.AppendLine("Uygulama hesabı: ilgili uygulama içinde giriş yapılır.");
        sb.AppendLine();
        sb.AppendLine("Yedeklenemeyen: şifre, token, oturum anahtarı.");
        sb.AppendLine("Geri yükleme: 'Hesap ekle ekranı' açılır, bilgiler elle girilir.");
        txtBilgi.Text = sb.ToString();
    }

    void Yedekle()
    {
        if (hesaplar.Count == 0) { Log("Yedeklenecek hesap yok."); return; }
        string marka = Sh("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Sh("getprop ro.product.model").Trim();
        string sn = Sh("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = SERIAL;
        string dir = Path.Combine(Path.Combine(Path.Combine(KOK, "backup"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_"));
        Directory.CreateDirectory(dir);
        string dosya = Path.Combine(dir, "accounts_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss") + ".json");
        var kok = new Dictionary<string, object>();
        kok["cihaz"] = model;
        kok["seri"] = sn;
        kok["tarih"] = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
        kok["not"] = "Yalnızca hesap adı ve türü. Şifre/token/root olmadan okunamaz, yedeklenmez.";
        kok["hesaplar"] = hesaplar;
        File.WriteAllText(dosya, new JavaScriptSerializer().Serialize(kok), new UTF8Encoding(false));
        Log("Hesap listesi yedeklendi: " + dosya);
    }

    void RootYedekle()
    {
        if (!ROOT) { Log("Bu cihazda root yok."); return; }
        string marka = Sh("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Sh("getprop ro.product.model").Trim();
        string sn = Sh("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = SERIAL;
        string dir = Path.Combine(Path.Combine(Path.Combine(Path.Combine(KOK, "backup"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_")), "accounts");
        string hedef = Path.Combine(dir, "root_" + DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss"));
        Directory.CreateDirectory(hedef);
        string[] yollar = { "/data/system_ce/0/accounts_ce.db", "/data/system_de/0/accounts_de.db" };
        var info = new StringBuilder();
        info.AppendLine("ROOT hesap veritabanı yedeği - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        info.AppendLine("Cihaz: " + model + " / " + sn);
        info.AppendLine("DİKKAT: Token'lar şifreli ve kilit ekranı anahtarına bağlıdır.");
        info.AppendLine("Geri yükleme root + aynı Android sürümü + aynı kullanıcı gerektirir; cihazlar arası garanti değildir.");
        int ok = 0;
        foreach (var yol in yollar)
        {
            string ad = Path.GetFileName(yol);
            string gecici = "/sdcard/gsm_" + ad;
            Adb("-s", SERIAL, "shell", "su -c 'cat " + yol + " > " + gecici + "'");
            string yerel = Path.Combine(hedef, ad);
            Adb("-s", SERIAL, "pull", gecici, yerel);
            if (File.Exists(yerel) && new FileInfo(yerel).Length > 0) { ok++; info.AppendLine("Alındı: " + ad); }
            else info.AppendLine("HATA: " + ad + " okunamadı");
            Adb("-s", SERIAL, "shell", "su -c 'rm -f " + gecici + "'");
        }
        File.WriteAllText(Path.Combine(hedef, "bilgi.txt"), info.ToString(), new UTF8Encoding(false));
        Log("Root hesap DB yedeği: " + ok + "/" + yollar.Length + " dosya -> " + hedef);
    }

    void Ac(string action)
    {
        var r = Adb("-s", SERIAL, "shell", "am start -a " + action);
        Log(action + " -> " + string.Join(" | ", r.Where(x => !string.IsNullOrEmpty(x))));
    }
}

class AppForm : Form
{
    string KOK, SERIAL;
    ListBox lb;
    TextBox txtBilgi, txtLog;
    Label lblUyari;
    bool ROOT;
    string sonYedekKlasoru = "";
    Dictionary<string, Image> uygIkonlar = new Dictionary<string, Image>();
    string ikonGeciciDizin;

    Action<string> ApkSecici;
    public AppForm(string kok, string serial) : this(kok, serial, null) { }
    public AppForm(string kok, string serial, Action<string> apkSecici)
    {
        KOK = kok; SERIAL = serial;
        ApkSecici = apkSecici;
        Text = "GSMTuner - Uygulamalar";
        Width = 760; Height = 620;
        StartPosition = FormStartPosition.CenterParent;
        Font = new Font("Segoe UI", 9f);
        SimgeAta();
        ROOT = Adb("-s", SERIAL, "shell", "id -u").Any(x => x.Trim() == "0") || Adb("-s", SERIAL, "shell", "su -c 'id -u'").Any(x => x.Trim() == "0");
        Kur();
        Yenile();
    }

    void SimgeAta()
    {
        string ico = Path.Combine(KOK, "icon.ico");
        if (File.Exists(ico)) { try { this.Icon = new System.Drawing.Icon(ico); return; } catch { } }
        string jpg = Path.Combine(KOK, "icon.jpg");
        if (File.Exists(jpg))
        {
            try
            {
                using (var img = Image.FromFile(jpg))
                using (var bmp = new Bitmap(img, 32, 32))
                    this.Icon = System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
            catch { }
        }
    }

    static string[] Adb(params string[] args)
    {
        try
        {
            var psi = new ProcessStartInfo("adb");
            foreach (var a in args) psi.Arguments += (psi.Arguments.Length > 0 ? " " : "") + "\"" + a.Replace("\"", "\\\"") + "\"";
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true; psi.RedirectStandardInput = true;
            psi.StandardOutputEncoding = Encoding.UTF8; psi.StandardErrorEncoding = Encoding.UTF8;
            var p = Process.Start(psi);
            try
            {
                var tOut = p.StandardOutput.ReadToEndAsync();
                var tErr = p.StandardError.ReadToEndAsync();
                try { p.StandardInput.Close(); } catch { }
                p.WaitForExit();
                string o = "", e = "";
                try { o = tOut.Result; } catch { }
                try { e = tErr.Result; } catch { }
                return (o + "\n" + e).Replace("\r", "").Split('\n');
            }
            finally { try { p.Dispose(); } catch { } }
        }
        catch { return new string[] { }; }
    }

    string Sh(string cmd) { return string.Join("\n", Adb("-s", SERIAL, "shell", cmd)).Trim(); }

    void Log(string s)
    {
        txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        lblUyari.Text = s;
    }

    void Kur()
    {
        var ust = new Panel { Dock = DockStyle.Top, Height = 42, Padding = new Padding(6) };
        var lbl = new Label { Text = "Cihaz: " + SERIAL + "   ROOT: " + (ROOT ? "VAR" : "YOK") + "   (kullanıcı uygulamaları)", AutoSize = true, Location = new Point(8, 13) };
        var btnYenile = new Button { Text = "Yenile", Left = 620, Top = 6, Width = 60, Height = 26 };
        btnYenile.Click += delegate { Yenile(); };
        ust.Controls.AddRange(new Control[] { lbl, btnYenile });

        lb = new ListBox { Dock = DockStyle.Fill, Font = new Font("Consolas", 9f), IntegralHeight = false };
        lb.SelectedIndexChanged += delegate { Bilgi(); };
        lb.DrawMode = DrawMode.OwnerDrawFixed;
        lb.ItemHeight = 20;
        lb.DrawItem += delegate(object s, DrawItemEventArgs e)
        {
            e.DrawBackground();
            if (e.Index < 0) return;
            string pkg = lb.Items[e.Index].ToString();
            Image img;
            if (!uygIkonlar.TryGetValue(pkg, out img))
            {
                img = OnbellektenIkon(pkg);
                if (img != null) uygIkonlar[pkg] = img;
            }
            if (img != null) e.Graphics.DrawImage(img, new Rectangle(e.Bounds.Left + 2, e.Bounds.Top + 2, 16, 16));
            using (var firca = new SolidBrush(e.ForeColor))
                e.Graphics.DrawString(pkg, e.Font, firca, new PointF(e.Bounds.Left + 22, e.Bounds.Top + 3));
            e.DrawFocusRectangle();
        };

        var sag = new Panel { Dock = DockStyle.Right, Width = 300 };
        txtBilgi = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f), Text = "Bir uygulama seçin." };
        sag.Controls.Add(txtBilgi);

        var butonlar = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 74, Padding = new Padding(6) };
        var bYedek = new Button { Text = "APK yedekle", Width = 110 };
        bYedek.Click += delegate { Yedekle(); };
        var bKaldir = new Button { Text = "Kaldır", Width = 90 };
        bKaldir.Click += delegate { Kaldir(); };
        var bYukle = new Button { Text = "APK yükle", Width = 100 };
        bYukle.Click += delegate { Yukle(); };
        var bKapat = new Button { Text = "Kapat", Width = 70 };
        bKapat.Click += delegate { Close(); };
        var bYedekKlasor = new Button { Text = "Yedek klasörü aç", Width = 130 };
        bYedekKlasor.Click += delegate { YedekKlasoruAc(); };
        var bVeriYedek = new Button { Text = "Veri yedekle (root)", Width = 130 };
        bVeriYedek.Click += delegate { VeriYedekle(); };
        var bVeriGeri = new Button { Text = "Veri geri yükle (root)", Width = 140 };
        bVeriGeri.Click += delegate { VeriGeriYukle(); };
        var bDetay = new Button { Text = "Detay (dumpsys)", Width = 120 };
        bDetay.Click += delegate { Detay(); };
        var bTumYedek = new Button { Text = "Tümünü yedekle", Width = 120 };
        bTumYedek.Click += delegate { TopluYedekle(); };
        var bIkon = new Button { Text = "İkonları getir", Width = 110 };
        bIkon.Click += delegate { IkonlariGetir(); };
        butonlar.Controls.AddRange(new Control[] { bYedek, bKaldir, bYukle, bVeriYedek, bVeriGeri, bYedekKlasor, bDetay, bTumYedek, bIkon, bKapat });

        lblUyari = new Label { Dock = DockStyle.Bottom, Height = 28, BackColor = Color.FromArgb(255, 250, 230), ForeColor = Color.DarkRed, Padding = new Padding(6, 5, 6, 3), Text = "Yalnızca kullanıcı uygulamaları listelenir. Kaldırma geri alınamaz; önce APK yedekleyin." };
        txtLog = new TextBox { Dock = DockStyle.Bottom, Height = 110, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 9f) };

        Controls.Add(lb);
        Controls.Add(sag);
        Controls.Add(butonlar);
        Controls.Add(lblUyari);
        Controls.Add(txtLog);
        Controls.Add(ust);
    }

    void Yenile()
    {
        lb.Items.Clear();
        foreach (var x in Adb("-s", SERIAL, "shell", "pm list packages -3 --user 0"))
        {
            if (x.StartsWith("package:")) lb.Items.Add(x.Substring(8));
        }
        Log(lb.Items.Count + " kullanıcı uygulaması listelendi.");
    }

    string Secili()
    {
        return lb.SelectedItem == null ? "" : lb.SelectedItem.ToString();
    }

    static readonly Dictionary<string, string> ACIKLAMALAR = new Dictionary<string, string>
    {
        { "com.google.android.safetycore", "Google güvenlik servisi - uygulama bütünlüğü ve tehdit kontrolü yapar." },
        { "com.google.android.contactkeys", "Google Kişiler anahtarları - kişi senkronizasyonu için yardımcı servis." },
        { "com.google.android.verifier", "Google Play Doğrulayıcı - yüklenen uygulamaları tarar." },
        { "com.facebook.katana", "Facebook resmi uygulaması - sosyal medya akışı, mesajlar, bildirimler." },
        { "gr.nikolasspyr.integritycheck", "Play Integrity API Checker - cihazın Google bütünlük durumunu kontrol eder (root/unlocked algılar)." },
        { "me.bmax.apatch", "APatch - root/yamalı kernel yönetim uygulaması (Magisk benzeri)." },
        { "com.samsung.android.app.tips", "Samsung ipuçları - cihaz özelliklerini anlatan rehber uygulaması." },
        { "com.samsung.android.app.smartcapture", "Akıllı ekran yakalama - kaydırma ekran görüntüsü ve yakalama araçları." },
        { "com.google.android.gms", "Google Play Hizmetleri - uygulamaların harita/giriş/bildirim gibi altyapısı." },
        { "com.google.android.gsf", "Google Services Framework - Google hesabı ve senkronizasyon altyapısı." },
        { "org.lineageos.jelly", "Jelly - LineageOS tarayıcısı." }
    };

    static string Aciklama(string p)
    {
        string sonuc;
        if (ACIKLAMALAR.TryGetValue(p, out sonuc)) return sonuc;
        if (p.Contains("facebook")) return "Facebook ile ilgili servis/uygulama - sosyal medya ve arka plan güncellemeleri.";
        if (p.Contains("google") && p.Contains("services")) return "Google arka plan servisi - senkronizasyon, konum veya bildirim sağlar.";
        if (p.Contains("browser")) return "Tarayıcı uygulaması - web sayfalarını görüntüler.";
        if (p.Contains("keyboard") || p.Contains("ime")) return "Klavye/giriş yöntemi - yazı girişini sağlar.";
        if (p.Contains("launcher")) return "Ana ekran başlatıcı - uygulama simgelerini ve widget'ları gösterir.";
        if (p.Contains("wallpaper")) return "Duvar kağıdı uygulaması - kilit/ana ekran görsellerini yönetir.";
        if (p.Contains("camera")) return "Kamera ile ilgili uygulama/servis - fotoğraf ve video çeker.";
        if (p.Contains("weather")) return "Hava durumu uygulaması - sıcaklık ve tahmin gösterir.";
        if (p.Contains("pay") || p.Contains("wallet")) return "Ödeme/cüzdan uygulaması - kart ve temassız ödeme yönetir.";
        return "Kullanıcı tarafından kurulmuş uygulama. Kaldırılırsa çalışmaz; verileri silinir.";
    }

    void Bilgi()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { txtBilgi.Text = "Bir uygulama seçin."; return; }
        var sb = new StringBuilder();
        sb.AppendLine("Paket: " + p);
        sb.AppendLine();
        sb.AppendLine("NE YAPAR:");
        sb.AppendLine(Aciklama(p));
        sb.AppendLine();
        sb.AppendLine("Tür: Kullanıcı uygulaması");
        string dump = Sh("dumpsys package " + p);
        foreach (var line in dump.Split('\n'))
        {
            if (line.Contains("versionName=")) { sb.AppendLine("Sürüm: " + line.Trim()); break; }
        }
        foreach (var line in dump.Split('\n'))
        {
            if (line.Contains("installerPackageName=")) { sb.AppendLine("Yükleyen: " + line.Trim()); break; }
        }
        foreach (var line in dump.Split('\n'))
        {
            if (line.Contains("firstInstallTime=")) { sb.AppendLine("Kurulum: " + line.Trim()); break; }
        }
        string[] yollar = Sh("pm path " + p).Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("package:")).ToArray();
        sb.AppendLine("APK parça sayısı: " + yollar.Length + (yollar.Length > 1 ? "  (split APK)" : ""));
        sb.AppendLine("Yedek biçimi: " + (yollar.Length > 1 ? " .apks arşivi (orijinal parçalar) + mümkünse imzalı evrensel .apk" : "tek .apk"));
        sb.AppendLine();
        sb.AppendLine("APK yedekle: size sorulur - market imzası korunur (.apks) veya yeniden imzalanır (evrensel APK).");
        sb.AppendLine("Veri yedeği ayrı butondan alınır: database, ayarlar, dosyalar (root).");
        sb.AppendLine("Kaldır: pm uninstall --user 0 (fabrika ayarında geri gelir).");
        txtBilgi.Text = sb.ToString();
    }

    void Yedekle()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { Log("Önce bir uygulama seçin."); return; }
        string[] yollar = Sh("pm path " + p).Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("package:")).ToArray();
        if (yollar.Length == 0) { Log("APK yolu bulunamadı."); return; }
        var secim = YedekSecimSor(yollar.Length > 1);
        if (secim == null) { Log("Yedekleme iptal edildi."); return; }
        int mod = secim.Mod;
        string marka = Sh("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Sh("getprop ro.product.model").Trim();
        string sn = Sh("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = SERIAL;
        string dir = Path.Combine(Path.Combine(Path.Combine(Path.Combine(KOK, "backup"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_")), "apk");
        Directory.CreateDirectory(dir);
        string surum = "sursuz";
        foreach (var line in Sh("dumpsys package " + p).Split('\n'))
            if (line.Contains("versionName="))
            {
                var mm = Regex.Match(line, "versionName=([^\\s}]+)");
                if (mm.Success) surum = Regex.Replace(mm.Groups[1].Value, "[^A-Za-z0-9._-]+", "_");
                break;
            }
        string hedefKlasor = Path.Combine(dir, p);
        string gecici = Path.Combine(hedefKlasor, "_temp");
        // eski kalintilari temizle: onceki yedekten kalan parca birlesmeye karismasin
        try { if (Directory.Exists(gecici)) Directory.Delete(gecici, true); } catch { }
        Directory.CreateDirectory(gecici);
        int ok = 0;
        var info = new StringBuilder();
        info.AppendLine("Paket: " + p);
        info.AppendLine("Sürüm: " + surum);
        info.AppendLine("Tarih: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        info.AppendLine("Cihaz: " + model + "   SN: " + sn);
        info.AppendLine("Parça sayısı: " + yollar.Length + (yollar.Length > 1 ? "  (split APK)" : ""));
        foreach (var satir in yollar)
        {
            string uzakYol = satir.Substring(8);
            string dosyaAdi = Path.GetFileName(uzakYol);
            var r = Adb("-s", SERIAL, "pull", uzakYol, Path.Combine(gecici, dosyaAdi));
            if (File.Exists(Path.Combine(gecici, dosyaAdi))) { ok++; info.AppendLine("Parça: " + dosyaAdi); }
            else info.AppendLine("HATA: " + dosyaAdi + " " + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x))));
        }
        bool tam = ok == yollar.Length;

        // 1) Her zaman BIT-BIREBIR arsiv: orijinal parcalar (geri yukleme: install-multiple)
        string apksDosya = Path.Combine(hedefKlasor, p + "_" + surum + (tam ? "" : "_EKSIK") + ".apks");
        try
        {
            if (File.Exists(apksDosya)) File.Delete(apksDosya);
            ZipFile.CreateFromDirectory(gecici, apksDosya);
            info.AppendLine("Arşiv: " + Path.GetFileName(apksDosya) + "  (orijinal parçalar, bit-birebir)");
        }
        catch (Exception ex) { info.AppendLine("Arşiv hatası: " + ex.Message); }

        // 2) Tek evrensel APK (mumkunse) + imzalama - yalnizca "yeniden imzala" modunda
        string tekApk = Path.Combine(hedefKlasor, p + "_" + surum + "_evrensel.apk");
        string sonApk = null;
        info.AppendLine("Mod: " + (yollar.Length == 1 ? "tek APK - orijinal imza korunuyor" : (mod == 1 ? "market imzası korunuyor (yalnız .apks arşivi)" : "yeniden imzalanmış evrensel APK")));
        if (yollar.Length == 1 && tam)
        {
            try
            {
                if (File.Exists(tekApk)) File.Delete(tekApk);
                File.Copy(Path.Combine(gecici, Path.GetFileName(yollar[0].Substring(8))), tekApk, true);
                sonApk = tekApk;
                info.AppendLine("Yedek biçimi: tek .apk (orijinal imza)");
            }
            catch (Exception ex) { info.AppendLine("Kopyalama hatası: " + ex.Message); }
        }
        string jar = Path.Combine(KOK, "apks", "APKEditor.jar");
        if (mod == 2 && sonApk == null && yollar.Length > 1 && File.Exists(jar) && tam)
        {
            bool birlesik = false;
            try
            {
                if (File.Exists(tekApk)) File.Delete(tekApk);
                var psi = new ProcessStartInfo("java");
                psi.Arguments = "-jar \"" + jar + "\" m -i \"" + gecici + "\" -o \"" + tekApk + "\"";
                psi.UseShellExecute = false; psi.CreateNoWindow = true;
                psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
                var pr = Process.Start(psi);
                string cikti = pr.StandardOutput.ReadToEnd() + pr.StandardError.ReadToEnd();
                pr.WaitForExit();
                birlesik = File.Exists(tekApk) && new FileInfo(tekApk).Length > 10000;
                if (birlesik)
                {
                    info.AppendLine("Birleştirme: APKEditor ile tek evrensel APK");
                    string imzali = ImzalaVeBul(tekApk);
                    sonApk = imzali != null ? imzali : tekApk;
                    info.AppendLine(imzali != null
                        ? "İmza: uber-apk-signer ile imzalandı (" + Path.GetFileName(imzali) + ")"
                        : "UYARI: imzalanamadı - kurulumdan önce imzalanmalı");
                }
                else info.AppendLine("Birleştirme hatası: " + cikti.Split('\n').LastOrDefault(x => x.Length > 0));
            }
            catch (Exception ex) { info.AppendLine("Birleştirme hatası: " + ex.Message); }
        }
        // 3) Istenirse uygulama verisi (root): database, ayarlar, dosyalar
        if (secim.Veri) VeriDosyasiYedekle(p, Path.Combine(hedefKlasor, "data"), info);
        info.AppendLine();
        info.AppendLine("GERİ YÜKLEME");
        if (yollar.Length == 1)
            info.AppendLine("  adb install \"" + Path.GetFileName(sonApk ?? tekApk) + "\"");
        else
        {
            info.AppendLine("  En sağlıklı: .apks arşivini açıp: adb install-multiple base.apk split_*.apk");
            if (sonApk != null)
                info.AppendLine("  Evrensel APK: adb install \"" + Path.GetFileName(sonApk) + "\"  (imza farkı nedeniyle önce uygulamayı kaldırmanız gerekebilir)");
        }
        try { Directory.Delete(gecici, true); } catch { }
        File.WriteAllText(Path.Combine(hedefKlasor, "bilgi.txt"), info.ToString(), new UTF8Encoding(false));
        sonYedekKlasoru = hedefKlasor;
        Log(p + " yedeklendi: " + ok + "/" + yollar.Length + " parça -> " + Path.GetFileName(apksDosya) + (sonApk != null ? " + " + Path.GetFileName(sonApk) : ""));
    }

    // Tum kullanici uygulamalarinin APK arsivini tek tek al
    void TopluYedekle()
    {
        var paketler = Adb("-s", SERIAL, "shell", "pm list packages -3 --user 0")
            .Where(x => x.StartsWith("package:")).Select(x => x.Substring(8).Trim()).Distinct().ToList();
        if (paketler.Count == 0) { Log("Kullanıcı uygulaması bulunamadı."); return; }
        if (MessageBox.Show(paketler.Count + " kullanıcı uygulamasının APK yedeği alınacak.\n\nİmza korunur (.apks arşivi), uygulama verisi alınmaz.\n\nDevam edilsin mi?", "Toplu yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int ok = 0, hata = 0, sira = 0;
        foreach (var p in paketler)
        {
            sira++;
            lblUyari.Text = "Toplu yedek " + sira + "/" + paketler.Count + ": " + p;
            Application.DoEvents();
            try
            {
                if (YedeklePaketArsiv(p) != null) ok++;
                else hata++;
            }
            catch (Exception ex) { hata++; Log("[HATA] " + p + ": " + ex.Message); }
        }
        lblUyari.Text = "Toplu yedek tamamlandı.";
        sonYedekKlasoru = CihazYedekDir("apk");
        Log("Toplu yedek: " + ok + " tamam, " + hata + " hatalı.");
    }

    string YedeklePaketArsiv(string p)
    {
        string[] yollar = Sh("pm path " + p).Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("package:")).ToArray();
        if (yollar.Length == 0) return null;
        string hedefKlasor = Path.Combine(CihazYedekDir("apk"), p);
        string gecici = Path.Combine(hedefKlasor, "_temp");
        try { if (Directory.Exists(gecici)) Directory.Delete(gecici, true); } catch { }
        Directory.CreateDirectory(gecici);
        string surum = "sursuz";
        foreach (var line in Sh("dumpsys package " + p).Split('\n'))
            if (line.Contains("versionName="))
            {
                var mm = Regex.Match(line, "versionName=([^\\s}]+)");
                if (mm.Success) surum = Regex.Replace(mm.Groups[1].Value, "[^A-Za-z0-9._-]+", "_");
                break;
            }
        int ok = 0;
        foreach (var s in yollar)
        {
            string u = s.Substring(8);
            string d = Path.GetFileName(u);
            Adb("-s", SERIAL, "pull", u, Path.Combine(gecici, d));
            if (File.Exists(Path.Combine(gecici, d))) ok++;
        }
        string apks = Path.Combine(hedefKlasor, p + "_" + surum + (ok == yollar.Length ? "" : "_EKSIK") + ".apks");
        try
        {
            if (File.Exists(apks)) File.Delete(apks);
            ZipFile.CreateFromDirectory(gecici, apks);
        }
        catch (Exception ex) { Log("[HATA] Arşiv: " + p + " " + ex.Message); }
        try { Directory.Delete(gecici, true); } catch { }
        if (!File.Exists(apks)) return null;
        Log(p + " yedeklendi -> " + Path.GetFileName(apks));
        return apks;
    }

    string IkonGecici()
    {
        if (ikonGeciciDizin != null) return ikonGeciciDizin;
        var r = Adb("-s", SERIAL, "shell", "ls -d /data/local/tmp");
        ikonGeciciDizin = r.Any(x => (x ?? "").Trim() == "/data/local/tmp") ? "/data/local/tmp" : "/sdcard";
        return ikonGeciciDizin;
    }

    string IkonOnbellek(string pkg) { return Path.Combine(KOK, "cache", "icons", pkg + ".png"); }

    Image OnbellektenIkon(string pkg)
    {
        try
        {
            string yol = IkonOnbellek(pkg);
            if (!File.Exists(yol)) return null;
            using (var ms = new MemoryStream(File.ReadAllBytes(yol)))
                return new Bitmap(Image.FromStream(ms));
        }
        catch { return null; }
    }

    // APK'nin tamamini cekmeden yalniz ikon dosyasini al (unzip -p)
    Image UygulamaIkonu(string pkg)
    {
        string onbellek = IkonOnbellek(pkg);
        if (File.Exists(onbellek)) return OnbellektenIkon(pkg);
        try
        {
            string apk = Sh("pm path " + pkg).Split('\n').Select(x => x.Trim()).Where(x => x.StartsWith("package:")).Select(x => x.Substring(8)).FirstOrDefault();
            if (apk == null) return null;
            string islem = IkonGecici() + "/.gsmtuner_ikon";
            Adb("-s", SERIAL, "shell", "mkdir -p " + islem);
            Adb("-s", SERIAL, "shell", "unzip -p \"" + apk + "\" AndroidManifest.xml > " + islem + "/m.xml");
            Adb("-s", SERIAL, "shell", "unzip -p \"" + apk + "\" resources.arsc > " + islem + "/r.arsc");
            string yerelM = Path.Combine(Path.GetTempPath(), "gsm_m.xml");
            string yerelR = Path.Combine(Path.GetTempPath(), "gsm_r.arsc");
            Adb("-s", SERIAL, "pull", islem + "/m.xml", yerelM);
            Adb("-s", SERIAL, "pull", islem + "/r.arsc", yerelR);
            string ikonYol = ApkAnaliz.IkonYolu(File.ReadAllBytes(yerelM), File.ReadAllBytes(yerelR));
            if (ikonYol == null) ikonYol = HeuristikIkon(apk);
            if (ikonYol == null) { Adb("-s", SERIAL, "shell", "rm -rf " + islem); return null; }
            Adb("-s", SERIAL, "shell", "unzip -p \"" + apk + "\" \"" + ikonYol + "\" > " + islem + "/i.png");
            string yerelI = Path.Combine(Path.GetTempPath(), "gsm_i.png");
            Adb("-s", SERIAL, "pull", islem + "/i.png", yerelI);
            Adb("-s", SERIAL, "shell", "rm -rf " + islem);
            Directory.CreateDirectory(Path.GetDirectoryName(onbellek));
            File.Copy(yerelI, onbellek, true);
            return OnbellektenIkon(pkg);
        }
        catch { return null; }
    }

    // ARSC cozumlemesi basarisizsa: APK icindeki ic_launcher benzeri png'lerden en buyugunu sec
    string HeuristikIkon(string apk)
    {
        try
        {
            var liste = Adb("-s", SERIAL, "shell", "unzip -l \"" + apk + "\"");
            string en = null;
            int enBoy = 0;
            foreach (var s in liste)
            {
                var mm = Regex.Match(s ?? "", "(res/[^\\s]*(?:mipmap|drawable)[^\\s]*(?:ic_launcher|ic_app|app_icon)[^\\s]*\\.png)");
                if (!mm.Success) continue;
                int boy = 0;
                var bm = Regex.Match(s.Trim(), "^(\\d+)");
                if (bm.Success) int.TryParse(bm.Groups[1].Value, out boy);
                if (boy > enBoy) { enBoy = boy; en = mm.Groups[1].Value; }
            }
            return en;
        }
        catch { return null; }
    }

    void IkonlariGetir()
    {
        // Canli koleksiyon yerine anlik kopya uzerinde don (DoEvents listeyi degistirebilir)
        var paketler = new List<string>();
        foreach (var o in lb.Items) paketler.Add(o.ToString());
        int toplam = paketler.Count, yapilan = 0, bulunan = 0;
        foreach (var pkg in paketler)
        {
            yapilan++;
            if (!uygIkonlar.ContainsKey(pkg))
            {
                Image img = UygulamaIkonu(pkg);
                if (img != null) { uygIkonlar[pkg] = img; bulunan++; }
            }
            lblUyari.Text = "İkonlar " + yapilan + "/" + toplam + "  (" + bulunan + " bulundu)";
            Application.DoEvents();
        }
        lb.Invalidate();
        Log("İkon getirme tamam: " + bulunan + " yeni ikon.");
    }

    void YedekKlasoruAc()
    {
        string klasor = sonYedekKlasoru;
        if (string.IsNullOrEmpty(klasor) || !Directory.Exists(klasor)) klasor = Path.Combine(KOK, "backup");
        try { Directory.CreateDirectory(klasor); Process.Start("explorer.exe", klasor); }
        catch (Exception ex) { Log("Klasör açılamadı: " + ex.Message); }
    }

    // Uygulama detay uzmanı: dumpsys package ozeti + tam cikti
    void Detay()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { Log("Önce bir uygulama seçin."); return; }
        Cursor = Cursors.WaitCursor;
        var r = Adb("-s", SERIAL, "shell", "dumpsys package " + p);
        Cursor = Cursors.Default;
        var sb = new StringBuilder();
        sb.AppendLine("=== " + p + " ===");
        sb.AppendLine();
        sb.AppendLine("ÖZET");
        foreach (var s in r)
        {
            string t = s.Trim();
            if (t.StartsWith("versionCode=") || t.StartsWith("versionName=") || t.StartsWith("codePath=") || t.StartsWith("dataDir=") ||
                t.StartsWith("targetSdk=") || t.StartsWith("minSdk=") || t.StartsWith("firstInstallTime=") || t.StartsWith("lastUpdateTime=") ||
                t.StartsWith("installerPackageName="))
                sb.AppendLine("  " + t);
        }
        sb.AppendLine();
        sb.AppendLine("TAM DUMPSYS ÇIKTISI (" + r.Length + " satır)");
        foreach (var s in r) sb.AppendLine(s);
        var f = new Form
        {
            Text = "Uygulama detayı - " + p,
            Width = 900,
            Height = 620,
            StartPosition = FormStartPosition.CenterParent,
            Font = new Font("Consolas", 9f),
            BackColor = Color.White
        };
        var tb = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both, WordWrap = false, Font = new Font("Consolas", 9f), Text = sb.ToString() };
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 40, Padding = new Padding(6) };
        var bKopyala = new Button { Text = "Kopyala", Width = 90 };
        bKopyala.Click += delegate { try { Clipboard.SetText(tb.Text); } catch { } };
        var bKapat = new Button { Text = "Kapat", Width = 80, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(bKopyala);
        alt.Controls.Add(bKapat);
        f.Controls.Add(tb);
        f.Controls.Add(alt);
        f.CancelButton = bKapat;
        f.ShowDialog();
    }

    class YedekSecim
    {
        public int Mod = 1;
        public bool Veri;
    }

    // null = iptal; Mod: 1 = market imzasi korunsun, 2 = yeniden imzala
    YedekSecim YedekSecimSor(bool split)
    {
        var f = new Form
        {
            Text = "APK Yedekleme",
            Width = 540,
            Height = split ? 272 : 170,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = new Font("Segoe UI", 9f)
        };
        f.Controls.Add(new Label
        {
            Left = 14, Top = 12, Width = 500, Height = 20, Font = new Font("Segoe UI", 9f, FontStyle.Bold),
            Text = ROOT ? "ROOT: VAR - uygulama verisi de yedeklenebilir" : "ROOT: YOK - yalnızca APK yedeklenebilir",
            ForeColor = ROOT ? Color.DarkGreen : Color.DarkRed
        });
        var cbVeri = new CheckBox
        {
            Left = 16, Top = 38, Width = 490, Height = 24,
            Text = "Uygulama verisi de yedeklensin (database, ayarlar, dosyalar)",
            Checked = ROOT, Enabled = ROOT
        };
        f.Controls.Add(cbVeri);
        RadioButton rbMarket = null, rbYeni = null;
        int y = 74;
        if (split)
        {
            rbMarket = new RadioButton
            {
                Left = 14, Top = y, Width = 490, Height = 44, AutoSize = false, Checked = true,
                Text = "Market imzası korunsun (.apks arşivi)\nOrijinal parçalar saklanır; geri yüklenince Play Store güncellemeleri çalışır."
            };
            rbYeni = new RadioButton
            {
                Left = 14, Top = y + 54, Width = 490, Height = 44, AutoSize = false,
                Text = "Yeniden imzalansın (evrensel APK)\nTek APK dosyası; debug imzası nedeniyle Play Store güncellemesi çalışmaz."
            };
            f.Controls.Add(rbMarket);
            f.Controls.Add(rbYeni);
        }
        int by = split ? y + 118 : 84;
        var ok = new Button { Text = "Yedekle", Left = 320, Top = by, Width = 90, DialogResult = DialogResult.OK };
        var ipt = new Button { Text = "İptal", Left = 420, Top = by, Width = 80, DialogResult = DialogResult.Cancel };
        f.Controls.Add(ok);
        f.Controls.Add(ipt);
        f.AcceptButton = ok;
        f.CancelButton = ipt;
        if (f.ShowDialog() != DialogResult.OK) return null;
        return new YedekSecim { Mod = rbYeni != null && rbYeni.Checked ? 2 : 1, Veri = cbVeri.Checked && cbVeri.Enabled };
    }

    // Veri yedekleri icin cihaz klasoru
    string CihazYedekDir(string alt)
    {
        string marka = Sh("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Sh("getprop ro.product.model").Trim();
        string sn = Sh("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = SERIAL;
        string dir = Path.Combine(Path.Combine(Path.Combine(Path.Combine(KOK, "backup"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_")), alt);
        Directory.CreateDirectory(dir);
        return dir;
    }

    // Cihazda root ise dogrudan, degilse su ile calistir
    string Su(string cmd)
    {
        string id = string.Join("", Adb("-s", SERIAL, "shell", "id -u")).Trim();
        return id == "0" ? cmd : "su -c '" + cmd + "'";
    }

    // Uygulama verisi (database, ayarlar, dahili dosyalar) - ROOT gerekir
    void VeriYedekle()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { Log("Önce bir uygulama seçin."); return; }
        if (!ROOT) { Log("Veri yedeği için ROOT gerekir (su erişimi yok)."); return; }
        if (MessageBox.Show(p + " uygulamasının verisi (database, ayarlar, dosyalar) yedeklensin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var info = new StringBuilder();
        VeriDosyasiYedekle(p, CihazYedekDir("data"), info);
        Log(info.ToString().Trim());
    }

    // p uygulamasinin verisini dir klasorune tgz olarak yaz; sonucu info'ya ekle
    void VeriDosyasiYedekle(string p, string dir, StringBuilder info)
    {
        if (!ROOT) { info.AppendLine("Veri: alınamadı (root yok)"); return; }
        try
        {
            Directory.CreateDirectory(dir);
            string dosya = Path.Combine(dir, p + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".tgz");
            string uzak = "/sdcard/GSMTuner_veri_" + Guid.NewGuid().ToString("N") + ".tgz";
            string tar = "tar -czf " + uzak + " data/data/" + p + " data/user_de/0/" + p +
                         " data/media/0/Android/data/" + p + " data/media/0/Android/obb/" + p;
            var r = Adb("-s", SERIAL, "shell", Su(tar));
            Adb("-s", SERIAL, "pull", uzak, dosya);
            Adb("-s", SERIAL, "shell", "rm -f " + uzak);
            if (File.Exists(dosya) && new FileInfo(dosya).Length > 0)
            {
                string sifre = YedekSifre.SifreSor("Veri yedeğini şifrele");
                if (!string.IsNullOrEmpty(sifre) && YedekSifre.Sifrele(dosya, sifre)) dosya += ".enc";
                info.AppendLine("Veri: " + Path.GetFileName(dosya) + "  (database/ayarlar/dosyalar" + (dosya.EndsWith(".enc") ? ", şifreli" : "") + ")");
                Log("Uygulama verisi yedeklendi: " + dosya);
            }
            else
            {
                try { File.Delete(dosya); } catch { }
                info.AppendLine("Veri: HATA - " + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x)).Take(2)));
            }
        }
        catch (Exception ex) { info.AppendLine("Veri: HATA - " + ex.Message); }
    }

    void VeriGeriYukle()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { Log("Önce bir uygulama seçin."); return; }
        if (!ROOT) { Log("Veri geri yükleme için ROOT gerekir (su erişimi yok)."); return; }
        var ofd = new OpenFileDialog { Filter = "Veri yedeği|*.tgz;*.enc;*.tar.gz|Tüm dosyalar|*.*", Title = "Geri yüklenecek veri yedeğini seçin" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        string kaynak = ofd.FileName;
        string gecici = null;
        if (YedekSifre.SifreliMi(kaynak))
        {
            string sifre = YedekSifre.SifreSor("Yedek şifresi");
            if (string.IsNullOrEmpty(sifre)) return;
            gecici = Path.Combine(Path.GetTempPath(), "gsm_coz_" + Guid.NewGuid().ToString("N") + ".tgz");
            if (!YedekSifre.SifreCoz(kaynak, sifre, gecici))
            {
                MessageBox.Show("Şifre yanlış veya dosya bozuk.", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error);
                try { File.Delete(gecici); } catch { }
                return;
            }
            kaynak = gecici;
        }
        try
        {
            if (MessageBox.Show("DİKKAT: " + p + " uygulamasının mevcut verisi bu yedekle değiştirilecek.\n\nDevam edilsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            string uzak = "/sdcard/GSMTuner_restore_" + Guid.NewGuid().ToString("N") + ".tgz";
            Adb("-s", SERIAL, "push", kaynak, uzak);
            Adb("-s", SERIAL, "shell", "am force-stop " + p);
            var r = Adb("-s", SERIAL, "shell", Su("tar -xzf " + uzak + " -C /"));
            Adb("-s", SERIAL, "shell", Su("restorecon -R /data/data/" + p + " /data/user_de/0/" + p));
            Adb("-s", SERIAL, "shell", "rm -f " + uzak);
            Log("Veri geri yükleme tamam: " + p + "  (" + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x)).Take(3)) + ")");
        }
        finally { if (gecici != null) try { File.Delete(gecici); } catch { } }
    }

    // uber-apk-signer ile imzala; imzali dosyanin yolunu dondur (yoksa null)
    string ImzalaVeBul(string apk)
    {
        string jar = Path.Combine(KOK, "apks", "uber-apk-signer.jar");
        if (!File.Exists(jar)) return null;
        try
        {
            var psi = new ProcessStartInfo("java");
            psi.Arguments = "-jar \"" + jar + "\" -a \"" + apk + "\" -o \"" + Path.GetDirectoryName(apk) + "\"";
            psi.UseShellExecute = false; psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true; psi.RedirectStandardError = true;
            var pr = Process.Start(psi);
            pr.StandardOutput.ReadToEnd();
            pr.StandardError.ReadToEnd();
            pr.WaitForExit();
            string ad = Path.GetFileNameWithoutExtension(apk);
            return Directory.GetFiles(Path.GetDirectoryName(apk), ad + "*-signed.apk")
                .OrderByDescending(x => File.GetLastWriteTime(x)).FirstOrDefault();
        }
        catch { return null; }
    }

    void Kaldir()
    {
        string p = Secili();
        if (string.IsNullOrEmpty(p)) { Log("Önce bir uygulama seçin."); return; }
        if (MessageBox.Show(p + "\n\nKaldırılsın mı? (Önce APK yedeklemenizi öneririz)", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        var r = Adb("-s", SERIAL, "shell", "pm uninstall --user 0 " + p);
        Log(p + " kaldırıldı: " + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x))));
        Yenile();
    }

    void Yukle()
    {
        var ofd = new OpenFileDialog { Filter = "APK / APKS|*.apk;*.apks|Tüm dosyalar|*.*", Title = "Kurulacak dosyayı seçin" };
        if (ofd.ShowDialog() != DialogResult.OK) return;
        if (ApkSecici != null) { ApkSecici(ofd.FileName); return; }
        if (MessageBox.Show(ofd.FileName + "\n\nKurulsun mu?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        string dosya = ofd.FileName;
        if (dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase))
        {
            string gecici = Path.Combine(Path.GetTempPath(), "gsm_apks_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(gecici);
            try
            {
                ZipFile.ExtractToDirectory(dosya, gecici);
                var apklar = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).ToList();
                if (apklar.Count == 0) { Log("APKS içinde APK bulunamadı."); return; }
                var args = new List<string> { "-s", SERIAL, "install-multiple" };
                args.AddRange(apklar);
                var r = Adb(args.ToArray());
                Log("APKS kurulum (" + apklar.Count + " parça): " + string.Join(" | ", r.Where(x => !string.IsNullOrEmpty(x))));
            }
            catch (Exception ex) { Log("APKS açma hatası: " + ex.Message); }
            finally { try { Directory.Delete(gecici, true); } catch { } }
        }
        else
        {
            var r = Adb("-s", SERIAL, "install", "-r", dosya);
            Log("APK kurulum: " + string.Join(" | ", r.Where(x => !string.IsNullOrEmpty(x))));
        }
        Yenile();
    }
}

partial class MainForm : Form
{
    string KOK;
    List<GuiCihaz> cihazlar = new List<GuiCihaz>();
    GuiCihaz secilen;
    List<GuiEnt> entries = new List<GuiEnt>();

    ComboBox cbCihaz;
    Button btnYenile;
    Label lblDetay;
    Label lblUyari;
    TextBox txtLog;
    StatusStrip durum;
    ToolStripStatusLabel durumLabel;
    Button btnUygula, btnReklam;

    public MainForm(string kok)
    {
        KOK = kok;
        EskiAdlariTasi();
        Tema.AyarlariYukle(KOK);
        Dil.Yukle();
        Text = "GSMTuner";
        Width = 1150; Height = 720;
        MinimumSize = new Size(900, 550);
        Font = new Font("Segoe UI", 9f);
        // Yuksek DPI'li servis ekranlarinda (125%/150%) sabit piksel kontrollerin
        // fontla birlikte buyumesi icin DPI olceklemesi; 96 DPI'da oran 1'dir.
        AutoScaleMode = AutoScaleMode.Dpi;
        StartPosition = FormStartPosition.CenterScreen;
        GuiDb.Yukle(KOK);
        SimgeAta();
        KurArayuz();
        EkrarlariKaydirmaGuvenligi();
        // Olcekleme veya kayitli pencere boyutu ekrana tasmamasi icin acilista sinirla.
        Load += delegate
        {
            try
            {
                var wa = Screen.FromControl(this).WorkingArea;
                int w = Math.Min(Width, wa.Width);
                int h = Math.Min(Height, wa.Height);
                if (w != Width || h != Height)
                {
                    StartPosition = FormStartPosition.Manual;
                    Size = new Size(w, h);
                    Location = new Point(wa.Left + Math.Max(0, (wa.Width - w) / 2), wa.Top + Math.Max(0, (wa.Height - h) / 2));
                }
            }
            catch { }
        };
        // pencere boyutu/konumu kalici
        string pEnc;
        if (Tema.Ayarlar.TryGetValue("pencere", out pEnc))
        {
            var par = pEnc.Split(',');
            int x, y, w, h;
            if (par.Length == 4 && int.TryParse(par[0], out x) && int.TryParse(par[1], out y) && int.TryParse(par[2], out w) && int.TryParse(par[3], out h)
                && w >= MinimumSize.Width && h >= MinimumSize.Height)
            {
                StartPosition = FormStartPosition.Manual;
                Location = new Point(x, y);
                Size = new Size(w, h);
            }
        }
        FormClosing += delegate(object gonderici, FormClosingEventArgs e)
        {
            if (odinMesgul) { e.Cancel = true; Toast("Odin işlemi sürüyor - bitmeden kapatmayın.", Tema.Hata); return; }
            Tema.Ayarlar["pencere"] = Location.X + "," + Location.Y + "," + Width + "," + Height;
            Tema.AyarlariKaydet(KOK);
            try { if (logcatProcess != null && !logcatProcess.HasExited) logcatProcess.Kill(); } catch { }
            GitOtomatikKaydet();
        };
    }

    void SimgeAta()
    {
        string ico = Path.Combine(KOK, "icon.ico");
        if (File.Exists(ico)) { try { this.Icon = new System.Drawing.Icon(ico); return; } catch { } }
        string jpg = Path.Combine(KOK, "icon.jpg");
        if (File.Exists(jpg))
        {
            try
            {
                using (var img = Image.FromFile(jpg))
                using (var bmp = new Bitmap(img, 32, 32))
                    this.Icon = System.Drawing.Icon.FromHandle(bmp.GetHicon());
            }
            catch { }
        }
    }

    // Eski Turkce dosya/klasor adlarini yeni Ingilizce adlara tasir (tek seferlik goc)
    void EskiAdlariTasi()
    {
        string[][] klasorler = new string[][]
        {
            new string[] { "yedek", "backup" },
            new string[] { "secimler", "profiles" },
            new string[] { "ekran", "screenshots" }
        };
        foreach (var c in klasorler)
        {
            try
            {
                string eski = Path.Combine(KOK, c[0]);
                string yeni = Path.Combine(KOK, c[1]);
                if (Directory.Exists(eski) && !Directory.Exists(yeni)) Directory.Move(eski, yeni);
            }
            catch { }
        }
        string[][] dosyalar = new string[][]
        {
            new string[] { "cihaz_veritabani.json", "device_db.json" },
            new string[] { "islem_gecmisi.json", "operation_history.json" },
            new string[] { "gui_ayarlar.txt", "gui_settings.txt" }
        };
        // Backup alt klasoru gocu (cihaz kimlik yedekleri)
        try
        {
            string eskiKimlik = Path.Combine(KOK, "backup", "cihaz_kimlik");
            string yeniKimlik = Path.Combine(KOK, "backup", "device_identity");
            if (Directory.Exists(eskiKimlik) && !Directory.Exists(yeniKimlik)) Directory.Move(eskiKimlik, yeniKimlik);
        }
        catch { }
        foreach (var c in dosyalar)
        {
            try
            {
                string eski = Path.Combine(KOK, c[0]);
                string yeni = Path.Combine(KOK, c[1]);
                if (File.Exists(eski) && !File.Exists(yeni)) File.Move(eski, yeni);
            }
            catch { }
        }
    }

    void KurArayuz()
    {
        KurArayuz11();
    }

    int logSayac;

    void Log(string s)
    {
        s = Tema.Baslik(s);
        txtLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        // sinirsiz buyumesin: uzun oturumda UI hantallasmasin
        if (txtLog.TextLength > 200000) txtLog.Text = txtLog.Text.Substring(100000);
        durumLabel.Text = s.Length > 80 ? s.Substring(0, 80) : s;
        try
        {
            string dosya = Path.Combine(KOK, "gsmtuner.log");
            // log dosyasi 10 MB'i gecerse dondur (.1)
            if (++logSayac % 200 == 0 && File.Exists(dosya) && new FileInfo(dosya).Length > 10 * 1024 * 1024)
            {
                try { if (File.Exists(dosya + ".1")) File.Delete(dosya + ".1"); } catch { }
                try { File.Move(dosya, dosya + ".1"); } catch { }
            }
            File.AppendAllText(dosya, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + Environment.NewLine, new UTF8Encoding(false));
        }
        catch { }
    }

    // ---------------- adb ----------------
    static string[] RunAdb(params string[] args) { return RunAdbSure(300000, args); }

    static string[] RunAdbSure(int zamanAsimiMs, params string[] args)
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
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            var p = Process.Start(psi);
            try
            {
                var tOut = p.StandardOutput.ReadToEndAsync();
                var tErr = p.StandardError.ReadToEndAsync();
                try { p.StandardInput.Close(); } catch { }
                if (!p.WaitForExit(zamanAsimiMs))
                {
                    try { p.Kill(); } catch { }
                    try { p.WaitForExit(3000); } catch { }
                }
                string o = "", e = "";
                try { o = tOut.Result; } catch { }
                try { e = tErr.Result; } catch { }
                return (o + "\n" + e).Replace("\r", "").Split('\n');
            }
            finally { try { p.Dispose(); } catch { } }
        }
        catch { return new string[] { }; }
    }

    string Shell(string cmd) { return string.Join("\n", RunAdb("-s", secilen.Serial, "shell", cmd)).Trim(); }
    bool RootVar() { return RunAdbSure(60000, "-s", secilen.Serial, "shell", "id -u").Any(x => x.Trim() == "0") || RunAdbSure(60000, "-s", secilen.Serial, "shell", "su -c 'id -u'").Any(x => x.Trim() == "0"); }

    class Sonuc { public bool Ok; public string Text; }
    Sonuc Invoke(string cmd)
    {
        var cikti = RunAdb("-s", secilen.Serial, "shell", cmd);
        string text = string.Join("\n", cikti).Trim();
        bool adbHata = cikti.Any(x => x.StartsWith("adb: error") || x.Contains("error: device"));
        bool bad = adbHata || Regex.IsMatch(text, "Error|Exception|Failure|Unknown package|does not exist|not found|denied");
        if (bad && text.Length == 0) text = "adb hata döndürdü";
        // Izin hatasi: root varsa su ile, yoksa appops izni ile yeniden dene (ör. MIUI settings put)
        if (bad && Regex.IsMatch(text, "permission|denied", RegexOptions.IgnoreCase))
        {
            if (!appopsDenendi && cmd.StartsWith("settings ", StringComparison.OrdinalIgnoreCase))
            {
                appopsDenendi = true;
                RunAdb("-s", secilen.Serial, "shell", "appops set com.android.shell WRITE_SETTINGS allow");
                var apCikti = RunAdb("-s", secilen.Serial, "shell", cmd);
                string apText = string.Join("\n", apCikti).Trim();
                bool apBad = apCikti.Any(x => x.StartsWith("adb: error"))
                    || Regex.IsMatch(apText, "Error|Exception|Failure|denied", RegexOptions.IgnoreCase);
                if (!apBad) return new Sonuc { Ok = true, Text = apText };
            }
            var suCikti = RunAdb("-s", secilen.Serial, "shell", SuKomut(cmd));
            string suText = string.Join("\n", suCikti).Trim();
            bool suBad = suCikti.Any(x => x.StartsWith("adb: error"))
                || Regex.IsMatch(suText, "Error|Exception|Failure|denied|not found", RegexOptions.IgnoreCase);
            if (!suBad) return new Sonuc { Ok = true, Text = suText };
            text = text + Environment.NewLine + "[root denemesi]: " + suText;
        }
        return new Sonuc { Ok = !bad, Text = text };
    }

    // ---------------- cihazlar ----------------
    void CihazlariYenile()
    {
        durumLabel.Text = "Cihazlar taranıyor...";
        Application.DoEvents();
        rootOnbellek.Clear(); // root izni sonradan verilmis olabilir - yeniden sorgula
        cihazlar = new List<GuiCihaz>();
        // adb sunucusu restart sonrasi takilabilir: kisa zaman asimi + bir kez sunucu yenileme
        var cihazSatirlari = RunAdbSure(8000, "devices", "-l");
        if (cihazSatirlari.Length == 0 || !cihazSatirlari.Any(x => (x ?? "").StartsWith("List of devices")))
        {
            Log("adb sunucusu yanıt vermedi - adb sunucusu yeniden başlatılıyor...");
            RunAdbSure(5000, "kill-server");
            RunAdbSure(5000, "start-server");
            cihazSatirlari = RunAdbSure(8000, "devices", "-l");
        }
        foreach (var ln in cihazSatirlari)
        {
            if (ln == null) continue;
            string t = ln.Trim();
            if (t.Length == 0) continue;
            if (t.StartsWith("List of devices")) continue;
            var parca = Regex.Split(t, "\\s+");
            if (parca.Length < 2) continue;
            string seri = parca[0];
            string durumAdb = parca[1];
            if (seri.Contains("._adb-")) continue;
            // olu / cevrimdisi cihazlari listeye alma
            if (durumAdb.Equals("offline", StringComparison.OrdinalIgnoreCase) || durumAdb.Equals("host", StringComparison.OrdinalIgnoreCase))
            {
                Log("Çevrimdışı cihaz atlandı: " + seri + "  (cihaz yeniden başlıyor olabilir)");
                continue;
            }
            // yetkisiz cihazi listeye al (YETKISIZ rozeti gosterilir), ama shell komutu gonderme
            bool yetkisiz = durumAdb.Equals("unauthorized", StringComparison.OrdinalIgnoreCase);
            if (!yetkisiz)
            {
                // canlilik kontrolu: restart sonrasi adb birkaç saniye "unknown" dönebilir -> bir kez tekrar dene
                string canliDurum = "";
                for (int deneme = 0; deneme < 2; deneme++)
                {
                    var canliCikti = RunAdbSure(4000, "-s", seri, "get-state");
                    canliDurum = canliCikti.Select(x => (x ?? "").Trim()).FirstOrDefault(x => x.Length > 0) ?? "";
                    if (canliDurum != "offline" && canliDurum != "unknown" && canliDurum.Length > 0 && !canliDurum.StartsWith("error")) break;
                    if (deneme == 0) System.Threading.Thread.Sleep(1200);
                }
                if (canliDurum == "offline" || canliDurum == "unknown" || canliDurum.Length == 0 || canliDurum.StartsWith("error"))
                {
                    Log("Erişilemeyen cihaz atlandı (bu tarama): " + seri + "  [get-state=" + canliDurum + "]");
                    continue;
                }
                if (canliDurum.Equals("unauthorized", StringComparison.OrdinalIgnoreCase)) yetkisiz = true;
            }
            if (yetkisiz) Log("YETKİSİZ cihaz: " + seri + "  -> telefonda 'USB hata ayıklamaya izin ver' penceresini onaylayın.");
            var c = new GuiCihaz();
            c.Serial = seri;
            c.AdbDurum = yetkisiz ? "unauthorized" : durumAdb;
            var m = Regex.Match(seri, "^(\\d{1,3}(?:\\.\\d{1,3}){3}):(\\d+)$");
            if (m.Success) { c.Tur = "Wi-Fi"; c.Ip = m.Groups[1].Value; c.Port = int.Parse(m.Groups[2].Value); }
            var modelM = Regex.Match(ln, "model:(\\S+)");
            if (modelM.Success) c.Model = modelM.Groups[1].Value;
            var devM = Regex.Match(ln, "device:(\\S+)");
            if (devM.Success) c.Device = devM.Groups[1].Value;
            if (!yetkisiz)
            {
                foreach (var x in RunAdbSure(5000, "-s", seri, "shell", "wm size"))
                {
                    var mm = Regex.Match(x ?? "", "Physical size: (\\d+x\\d+)");
                    if (mm.Success) c.Phys = mm.Groups[1].Value;
                }
                foreach (var x in RunAdbSure(5000, "-s", seri, "shell", "getprop ro.vendor.build.fingerprint")) c.Vendor = (x ?? "").Trim();
                foreach (var x in RunAdbSure(5000, "-s", seri, "shell", "getprop ro.serialno")) c.Sn = (x ?? "").Trim();
                var e = GuiDb.Bul(c);
                if (e != null) c.Orijinal = GuiDb.Str(e, "ad");
            }
            cihazlar.Add(c);
        }
        cihazlar = cihazlar.OrderBy(x => x.Tur == "Wi-Fi" ? 0 : 1)
                           .ThenBy(x => x.Tur == "Wi-Fi" ? x.Ip.PadLeft(15, '0') : x.Serial)
                           .ThenBy(x => x.Port).ToList();
        cbCihaz.Items.Clear();
        foreach (var c in cihazlar)
        {
            bool root = c.AdbDurum == "unauthorized" ? false : RootDurumu(c.Serial);
            c.Orijinal = c.AdbDurum == "unauthorized" ? c.Model : FabrikaModel(c.Serial);
            cbCihaz.Items.Add(c.ToString() + (c.AdbDurum == "unauthorized" ? "   YETKİSİZ" : "   ROOT: " + (root ? "VAR" : "YOK")));
        }
        CihazSeciminiAyarla();
        if (cbCihaz.Items.Count == 0) { durumLabel.Text = "Bağlı cihaz yok"; secilen = null; entries.Clear(); if (lvPaketler != null) lvPaketler.Items.Clear(); }
        Log("Cihaz tarama tamam: " + cihazlar.Count + " cihaz tespit edildi.");
        CihazKartlariniDoldur();
        CihazKartiGuncelle();
        PanoGuncelle();
    }

    void CihazSecildi()
    {
        if (comboGuncelleniyor) return;
        if (cbCihaz.SelectedIndex < 0 || cbCihaz.SelectedIndex >= cihazlar.Count) return;
        secilen = cihazlar[cbCihaz.SelectedIndex];
        sonSecilenSeri = secilen.Serial;
        Log("Seçilen cihaz: " + secilen.Serial);
        CihazKartiGuncelle();
        PanoGuncelle();
        GomuluCihazDegisti();
        RecoveryCihazDegisti();
        RootCihazDegisti();
        WifiCihazDegisti();
        WifiAdbCihazDegisti();
        CihazKartlariniDoldur();
        CozunurlukOtoUygula();
        PaketleriYukle();
    }

    // ---------------- paketler ----------------
    Dictionary<string, List<string>> PkgLists()
    {
        return PkgLists(secilen.Serial);
    }

    Dictionary<string, List<string>> PkgLists(string serial)
    {
        var d = new Dictionary<string, List<string>>();
        d["Enabled"] = RunAdb("-s", serial, "shell", "pm list packages -e --user 0").Where(x => x.StartsWith("package:")).ToList();
        d["Disabled"] = RunAdb("-s", serial, "shell", "pm list packages -d --user 0").Where(x => x.StartsWith("package:")).ToList();
        d["Uninstalled"] = RunAdb("-s", serial, "shell", "pm list packages -u --user 0").Where(x => x.StartsWith("package:")).ToList();
        return d;
    }

    static string Durum(Dictionary<string, List<string>> l, string pkg)
    {
        if (l["Enabled"].Contains("package:" + pkg)) return "açık";
        if (l["Disabled"].Contains("package:" + pkg)) return "kapalı";
        if (l["Uninstalled"].Contains("package:" + pkg)) return "kaldirildi";
        return "-";
    }

    void PaketleriYukle()
    {
        if (secilen == null || paketYukleniyor) return;
        paketYukleniyor = true;
        try
        {
            var hedef = secilen;
            Dictionary<string, List<string>> lists = null;
            ArkaPlanda(delegate { lists = PkgLists(hedef.Serial); });
            if (lists == null || secilen == null || secilen.Serial != hedef.Serial) return;
            entries = new List<GuiEnt>();
            foreach (var p in Katalog.Liste())
            {
                string d = Durum(lists, p.PkgName);
                if (d == "-") continue;
                entries.Add(new GuiEnt { Label = p.Label, PkgName = p.PkgName, Not = p.Not, Risk = p.Risk, Grup = p.Grup, Durum = d, On = d == "açık", Hedef = d == "açık" });
            }
            PaketleriDoldur();
        }
        finally { paketYukleniyor = false; }
    }

    void PaketleriDoldur()
    {
        PaketleriDoldur11();
    }

    // Islem gecmisi Tur anahtarlari Turkce kalabilir (eski kayitlarla uyum);
    // yalniz PC'ye olusan yedek dosya adlari Ingilizce olsun diye eslenir.
    string EtiketDosyaAdi(string etiket)
    {
        if (etiket == "paket_degisikligi") return "package_change";
        if (etiket == "hizli_temizlik") return "quick_clean";
        return etiket;
    }

    void Yedekle(string etiket)
    {
        if (secilen == null) return;
        string marka = Shell("getprop ro.product.manufacturer").Trim();
        if (marka.Length == 0) marka = "Bilinmeyen";
        marka = char.ToUpperInvariant(marka[0]) + marka.Substring(1).ToLowerInvariant();
        string model = Shell("getprop ro.product.model").Trim();
        string sn = Shell("getprop ro.serialno").Trim();
        if (sn.Length == 0) sn = secilen.Serial;
        string dir = Path.Combine(Path.Combine(Path.Combine(KOK, "backup"), marka), Regex.Replace(sn + "_" + model, "[^A-Za-z0-9_-]+", "_"));
        Directory.CreateDirectory(dir);
        string ts = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
        string dosya = Path.Combine(dir, Regex.Replace(EtiketDosyaAdi(etiket), "[^A-Za-z0-9]+", "_") + "_" + ts + ".txt");
        var sb = new StringBuilder();
        sb.AppendLine("GSMTuner yedek - " + etiket + " - " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
        sb.AppendLine("Marka: " + marka);
        sb.AppendLine("Model: " + model);
        sb.AppendLine("Seri No (SN): " + sn);
        sb.AppendLine("ADB baglantisi: " + secilen.Serial);
        sb.AppendLine("wm size: " + Shell("wm size").Replace("\n", " | "));
        sb.AppendLine("wm density: " + Shell("wm density").Replace("\n", " | "));
        sb.AppendLine("font_scale: " + Shell("settings get system font_scale").Trim());
        sb.AppendLine("private_dns_mode: " + Shell("settings get global private_dns_mode").Trim());
        sb.AppendLine("private_dns_specifier: " + Shell("settings get global private_dns_specifier").Trim());
        sb.AppendLine("--- pm list packages -e --user 0 ---");
        foreach (var x in RunAdb("-s", secilen.Serial, "shell", "pm list packages -e --user 0")) sb.AppendLine(x);
        sb.AppendLine("--- pm list packages -d --user 0 ---");
        foreach (var x in RunAdb("-s", secilen.Serial, "shell", "pm list packages -d --user 0")) sb.AppendLine(x);
        sb.AppendLine("--- pm list packages -u --user 0 ---");
        foreach (var x in RunAdb("-s", secilen.Serial, "shell", "pm list packages -u --user 0")) sb.AppendLine(x);
        File.WriteAllText(dosya, sb.ToString(), new UTF8Encoding(false));
        Log("Yedek alındı: " + dosya);
    }

    void Uygula()
    {
        if (aktifEkran == "uygulamalar" && !string.IsNullOrEmpty(apkBekleyen))
        {
            string d = apkBekleyen;
            if (ApkKur(d)) { apkBekleyen = ""; ApkAlaniniGuncelle(); }
            return;
        }
        if (secilen == null) return;
        var plan = entries.Where(e => e.Hedef != e.On).ToList();
        if (plan.Count == 0) { Log("Değişiklik yok."); return; }
        if (!YedekOnizle(plan)) return;
        Yedekle("paket_degisikligi");
        int ok = 0, fail = 0;
        var basarisiz = new List<GuiEnt>();
        foreach (var e in plan)
        {
            Sonuc r;
            if (e.Hedef) r = e.Durum == "kaldirildi" ? Invoke("cmd package install-existing " + e.PkgName) : Invoke("pm enable " + e.PkgName);
            else r = Invoke("pm disable-user --user 0 " + e.PkgName);
            if (r.Ok) ok++; else { fail++; if (!e.Hedef) basarisiz.Add(e); Log("[HATA] " + e.Label + ": " + r.Text); }
        }
        Log(ok + " paket değiştirildi, " + fail + " başarısız.");
        if (basarisiz.Count > 0 && MessageBox.Show(basarisiz.Count + " paket sistem koruması yüzünden kapatılamadı.\n'Kullanıcı için kaldır' (uninstall --user 0) denensin mi?", "Koruma", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
        {
            int ok2 = 0, fail2 = 0;
            foreach (var e in basarisiz)
            {
                var r = Invoke("pm uninstall --user 0 " + e.PkgName);
                if (r.Ok) ok2++; else { fail2++; Log("[HATA] " + e.Label + ": " + r.Text); }
            }
            Log(ok2 + " paket kullanıcı için kaldırıldı, " + fail2 + " başarısız.");
        }
        PaketleriYukle();
    }

    void TumReklamlar()
    {
        foreach (var e in entries) if (e.Grup == "reklam" && e.On) e.Hedef = false;
        PaketleriDoldur();
        Log("Reklam/takip paketleri kapatılacak olarak işaretlendi - Uygula ile onayla.");
    }

    void SecimKaydet()
    {
        var isaret = entries.Where(e => e.Hedef != e.On).ToList();
        if (isaret.Count == 0) { Log("Kaydedilecek işaret yok."); return; }
        string ad = InputBox("Seçim adı:", "Seçim kaydet", "deneme");
        if (string.IsNullOrEmpty(ad)) return;
        string dir = Path.Combine(KOK, "profiles");
        Directory.CreateDirectory(dir);
        var liste = isaret.Select(e => new Dictionary<string, object> { { "pkg", e.PkgName }, { "hedef", e.Hedef } }).ToList();
        string dosya = Path.Combine(dir, Regex.Replace(ad, "[^\\w\\s-]+", "_").Trim() + ".json");
        File.WriteAllText(dosya, new JavaScriptSerializer().Serialize(liste), new UTF8Encoding(false));
        Log("Seçim kaydedildi: " + dosya);
    }

    void SecimYukle()
    {
        string dir = Path.Combine(KOK, "profiles");
        if (!Directory.Exists(dir)) { Log("Kayıtlı seçim yok."); return; }
        var dosyalar = Directory.GetFiles(dir, "*.json").OrderBy(x => x).ToList();
        if (dosyalar.Count == 0) { Log("Kayıtlı seçim yok."); return; }
        string sec = InputBox("Yüklenecek seçim adı (" + string.Join(", ", dosyalar.Select(Path.GetFileNameWithoutExtension)) + "):", "Seçim yükle", Path.GetFileNameWithoutExtension(dosyalar[0]));
        if (string.IsNullOrEmpty(sec)) return;
        string dosya = dosyalar.FirstOrDefault(x => Path.GetFileNameWithoutExtension(x).Equals(sec, StringComparison.OrdinalIgnoreCase));
        if (dosya == null) { Log("Bulunamadı: " + sec); return; }
        var veri = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(dosya, Encoding.UTF8));
        int adet = 0;
        foreach (var v in veri)
        {
            string pkg = v["pkg"].ToString();
            bool hedef = Convert.ToBoolean(v["hedef"]);
            foreach (var e in entries)
                if (e.PkgName == pkg && e.On != hedef) { e.Hedef = hedef; adet++; }
        }
        PaketleriDoldur();
        Log(adet + " paket işaretlendi (Uygula ile uygula).");
    }

    class ResSecenek
    {
        public string Size; public string Dpi; public bool Panel;
        public override string ToString() { return Size + "  @ " + Dpi + " dpi" + (Panel ? "   (panel modu)" : ""); }
    }

    void CozunurlukDialog()
    {
        if (secilen == null) return;
        string hamSize = Shell("wm size");
        string hamDpi = Shell("wm density");
        var m = Regex.Match(hamSize, "Physical size: (\\d+x\\d+)");
        var m2 = Regex.Match(hamDpi, "Physical density: (\\d+)");
        if (!m.Success || !m2.Success) { Log("Donanım çözünürlüğü okunamadı."); return; }
        int w = int.Parse(m.Groups[1].Value.Split('x')[0]);
        int h = int.Parse(m.Groups[1].Value.Split('x')[1]);
        int d = int.Parse(m2.Groups[1].Value);
        var secenekler = new List<ResSecenek>();
        double[] olcekler = { 1.0, 0.75, 0.5 };
        foreach (var sc in olcekler)
        {
            int w2 = (int)(Math.Round(w * sc / 2) * 2);
            int h2 = (int)(Math.Round(h * sc / 2) * 2);
            int d2 = (int)Math.Round(d * sc);
            secenekler.Add(new ResSecenek { Size = w2 + "x" + h2, Dpi = d2.ToString() });
        }
        // Panelin gercekten destekledigi modlar (dumpsys display) - ayri grupta gosterilir
        var panelModlari = new List<ResSecenek>();
        foreach (Match pm in Regex.Matches(Shell("dumpsys display"), "width=(\\d+), height=(\\d+), fps=([\\d.]+)"))
        {
            string boy = pm.Groups[1].Value + "x" + pm.Groups[2].Value;
            if (secenekler.Any(x => x.Size == boy) || panelModlari.Any(x => x.Size == boy)) continue;
            int w2 = int.Parse(pm.Groups[1].Value);
            int d2 = (int)Math.Round((double)d * w2 / w);
            panelModlari.Add(new ResSecenek { Size = boy, Dpi = d2.ToString(), Panel = true });
        }
        var uyg = Regex.Match(hamSize, "Override size: (\\d+x\\d+)");
        var uygD = Regex.Match(hamDpi, "Override density: (\\d+)");
        string aktifBoy = uyg.Success ? uyg.Groups[1].Value : m.Groups[1].Value;
        string aktif = aktifBoy + " @ " + (uygD.Success ? uygD.Groups[1].Value : d.ToString()) + " dpi";
        string fabrika = m.Groups[1].Value + " @ " + d + " dpi";
        string port = secilen.Model + "/" + secilen.Device;

        var tumu = new List<ResSecenek>();
        tumu.AddRange(secenekler);
        int panelBas = tumu.Count;
        tumu.AddRange(panelModlari);
        int secIdx = tumu.FindIndex(x => x.Size == aktifBoy);
        if (secIdx < 0) secIdx = 0;

        var fontCip = new Font("Segoe UI", 9f);
        bool panelVar = panelModlari.Count > 0;
        int maxSol = secenekler.Max(x => Tema.CipGenisligi(x.ToString(), fontCip));
        int maxSag = panelVar ? panelModlari.Max(x => Tema.CipGenisligi(x.ToString(), fontCip)) : 0;
        int solX = 16;
        int sagX = solX + maxSol + 16;
        string bilgiMetni = "Fabrika: " + fabrika + "\nPort: " + port + "\nAktif: " + aktif + "\nYalnızca desteklenen modlar seçilebilir; elle değer girilmez.";
        int bilgiGen = bilgiMetni.Split('\n').Max(x => TextRenderer.MeasureText(x, Tema.FontGovde).Width) + 34;
        int butonToplam = 100 + 8 + 80;
        int istemciGen = Math.Max(Math.Max(bilgiGen, solX + maxSol + 16), butonToplam + 32);
        if (panelVar) istemciGen = Math.Max(istemciGen, sagX + maxSag + 16);
        int solGen = panelVar ? maxSol : istemciGen - 32;

        var f = new Form
        {
            Text = "Çözünürlük",
            Width = istemciGen + 16,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin,
            ShowIcon = false
        };
        f.Controls.Add(new Label
        {
            Left = 16, Top = 14, Width = istemciGen - 32, Height = 76, ForeColor = Tema.AltMetin,
            Text = bilgiMetni
        });

        var cipler = new List<Cip>();
        Action<int, int, int, int> grupCiz = delegate(int bas, int adet, int xx, int gen)
        {
            for (int i = 0; i < adet; i++)
            {
                int idx = bas + i;
                var c = new Cip { Left = xx, Top = 122 + i * 38, Width = gen, Height = 32, Text = tumu[idx].ToString(), Aktif = idx == secIdx };
                c.TextAlign = ContentAlignment.MiddleLeft;
                c.Padding = new Padding(10, 0, 0, 0);
                c.Font = fontCip;
                c.Temala();
                c.Click += delegate
                {
                    secIdx = idx;
                    foreach (var q in cipler) { q.Aktif = (q == c); q.Temala(); }
                };
                cipler.Add(c);
                f.Controls.Add(c);
            }
        };

        f.Controls.Add(new Label { Left = solX, Top = 96, AutoSize = true, Text = "Desteklenen modlar", Font = Tema.FontAltBaslik, ForeColor = Tema.Vurgu });
        grupCiz(0, secenekler.Count, solX, solGen);
        if (panelVar)
        {
            f.Controls.Add(new Label { Left = sagX, Top = 96, AutoSize = true, Text = "Panel modları", Font = Tema.FontAltBaslik, ForeColor = Tema.Vurgu });
            grupCiz(panelBas, panelModlari.Count, sagX, maxSag);
        }
        else
        {
            f.Controls.Add(new Label { Left = solX, Top = 122 + secenekler.Count * 38 + 4, AutoSize = true, Text = "Panel modları: ek mod yok (panelle aynı).", ForeColor = Tema.AltMetin });
        }

        int altY = 122 + Math.Max(1, Math.Max(secenekler.Count, panelVar ? panelModlari.Count : 0)) * 38 + (panelVar ? 6 : 28);
        int butonBas = (istemciGen - butonToplam) / 2;
        var ipt = new IkincilButon { Text = "İptal", Left = butonBas, Top = altY, Width = 80, Height = 32, DialogResult = DialogResult.Cancel };
        var ok = new VurguButon { Text = "Uygula", Left = butonBas + 80 + 8, Top = altY, Width = 100, Height = 32, DialogResult = DialogResult.OK };
        f.Controls.Add(ok);
        f.Controls.Add(ipt);
        f.AcceptButton = ok;
        f.CancelButton = ipt;
        f.Height = altY + 32 + 54;
        if (f.ShowDialog() != DialogResult.OK) return;
        var sec = tumu[secIdx];
        Yedekle("cozunurluk");
        var r1 = Invoke("wm size " + sec.Size);
        var r2 = Invoke("wm density " + sec.Dpi);
        Log(r1.Ok && r2.Ok ? "Çözünürlük uygulandı: " + sec.ToString() : "HATA: " + r1.Text + " " + r2.Text);
        if (r1.Ok && r2.Ok)
        {
            Tema.Ayarlar["coz_" + secilen.Serial] = sec.Size + "@" + sec.Dpi;
            Tema.AyarlariKaydet(KOK);
            if (MessageBox.Show("Bu çözünürlük yeniden başlatmada da kalıcı olsun mu?\n\n(root modülü olarak kurulur - Modüller ekranından kaldırılabilir)", "Kalıcı yap", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                CozunurlukKaliciYap(sec.Size, sec.Dpi);
        }
    }

    void YaziDialog()
    {
        if (secilen == null) return;
        string cur = Shell("settings get system font_scale").Trim();
        var olcekler = new List<string> { "0.85", "1.0", "1.15", "1.3", "1.4", "1.5" };
        double curD = 1.0;
        double.TryParse(cur.Replace(',', '.'), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out curD);
        double secim = curD;
        var fontCip = new Font("Segoe UI", 9f);
        var metinler = new List<string>();
        foreach (var o in olcekler)
        {
            double ov = double.Parse(o.Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            metinler.Add(o + (Math.Abs(ov - curD) < 0.001 ? "   (mevcut)" : ""));
        }
        string baslikMetin = "Telefonda geçerli ölçek: " + (cur.Length > 0 ? cur : "-");
        string ipucuMetin = "0.5 - 2.0 arası. Oklarla 0.05 artır/azalt.";
        int enCip = metinler.Max(x => Tema.CipGenisligi(x, fontCip));
        int enBaslik = TextRenderer.MeasureText(baslikMetin, Tema.FontAltBaslik).Width;
        int enIpucu = TextRenderer.MeasureText(ipucuMetin, Tema.FontGovde).Width;
        int enButon = 100 + 8 + 90;
        int kenar = 16;
        int kolonGen = enCip + 10;
        int icGen = Math.Max(Math.Max(kolonGen * 2, enBaslik), Math.Max(Math.Max(120, enIpucu), enButon)) + kenar * 2;

        int yBaslik = 14;
        int yCip = yBaslik + 30;
        int chipsatir = (olcekler.Count + 1) / 2;
        int yNumEtiket = yCip + chipsatir * 36 + 8;
        int yNum = yNumEtiket + 22;
        int yIpucu = yNum + 26;
        int yButon = yIpucu + 20 + 8;
        int istemciY = yButon + 32 + 22;

        var f = new Form
        {
            Text = "Yazı Boyutu",
            Width = icGen + 16,
            Height = istemciY + 39,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };

        f.Controls.Add(new Label { Left = kenar, Top = yBaslik, AutoSize = true, Text = baslikMetin, Font = Tema.FontAltBaslik, ForeColor = Tema.Vurgu, BackColor = Color.Transparent });

        NumericUpDown num = null;
        var cipler = new List<Cip>();
        for (int i = 0; i < olcekler.Count; i++)
        {
            double ov = double.Parse(olcekler[i].Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
            int kolon = i % 2;
            int satir = i / 2;
            var c = new Cip
            {
                Left = kenar + kolon * kolonGen,
                Top = yCip + satir * 36,
                Width = enCip,
                Height = 32,
                Text = metinler[i],
                Font = fontCip,
                TextAlign = ContentAlignment.MiddleLeft,
                Padding = new Padding(10, 0, 0, 0),
                Aktif = Math.Abs(ov - curD) < 0.001
            };
            c.Temala();
            c.Click += delegate
            {
                secim = ov;
                foreach (var q in cipler) { q.Aktif = (q == c); q.Temala(); }
                if (num != null) num.Value = (decimal)Math.Min(2.0, Math.Max(0.5, ov));
            };
            cipler.Add(c);
            f.Controls.Add(c);
        }

        f.Controls.Add(new Label { Left = kenar, Top = yNumEtiket, AutoSize = true, Text = "Ölçek değeri:", BackColor = Color.Transparent });
        num = new NumericUpDown { Left = kenar, Top = yNum, Width = 110, Minimum = 0.5m, Maximum = 2.0m, DecimalPlaces = 2, Increment = 0.05m, Font = Tema.FontMono, Value = (decimal)Math.Min(2.0, Math.Max(0.5, curD)) };
        f.Controls.Add(num);
        f.Controls.Add(new Label { Left = kenar, Top = yIpucu, AutoSize = true, Text = ipucuMetin, ForeColor = Tema.AltMetin, BackColor = Color.Transparent });
        num.ValueChanged += delegate
        {
            secim = (double)num.Value;
            for (int j = 0; j < cipler.Count; j++)
            {
                double qv = double.Parse(olcekler[j].Replace(',', '.'), System.Globalization.CultureInfo.InvariantCulture);
                cipler[j].Aktif = Math.Abs(qv - secim) < 0.001;
                cipler[j].Temala();
            }
        };

        var ok = new VurguButon { Text = "Uygula", Left = icGen - kenar - 100, Top = yButon, Width = 100, Height = 32 };
        var ipt = new IkincilButon { Text = "İptal", Left = icGen - kenar - 100 - 8 - 90, Top = yButon, Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
        f.Controls.Add(ok);
        f.Controls.Add(ipt);
        ok.Click += delegate
        {
            secim = (double)num.Value;
            f.DialogResult = DialogResult.OK;
            f.Close();
        };
        f.AcceptButton = ok;
        f.CancelButton = ipt;
        if (f.ShowDialog() != DialogResult.OK) return;
        string gir = secim.ToString("0.0#", System.Globalization.CultureInfo.InvariantCulture);
        Yedekle("yazi_boyutu");
        var r = Invoke("settings put system font_scale " + gir);
        Log(r.Ok ? "Yazı ölçeği " + gir + " yapıldı." : "HATA: " + r.Text);
        if (!r.Ok && MessageBox.Show("Cihaz yazma iznini reddetti (MIUI kısıtı olabilir).\n\nTelefonun kendi yazı boyutu ayarlarını açayım mı?", "İzin reddedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            AyarlarEkraniAc("font");
    }

    void AodDress(bool aod)
    {
        if (secilen == null) return;
        string pkg = aod ? "com.samsung.android.app.aodservice" : "com.samsung.android.app.dressroom";
        string ad = aod ? "AOD" : "Dressroom";
        string d = Durum(PkgLists(), pkg);
        if (d == "-") { Log("Bu cihazda " + ad + " paketi yok."); return; }
        bool on = d == "açık";
        string soru = on ? (aod ? "AOD kapatılsın mı?" : "Dressroom kapatılsın mı? Tema/duvar kağıdı değiştirilemez!") : ad + " açılsın mı?";
        if (MessageBox.Show(soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Yedekle(aod ? "aod" : "dressroom");
        var r = on ? Invoke("pm disable-user --user 0 " + pkg) : Invoke("pm enable " + pkg);
        Log(r.Ok ? ad + " değiştirildi." : "HATA: " + r.Text);
    }

    void Hesaplar()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        var f = new HesapForm(KOK, secilen.Serial);
        f.ShowDialog(this);
    }

    void Uygulamalar()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        var f = new AppForm(KOK, secilen.Serial);
        f.ShowDialog(this);
    }

    void YenidenBaslatMenu()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        Log("Yeniden başlat menüsü açıldı.");
        var ctx = new ContextMenuStrip();
        var mNormal = new ToolStripMenuItem("Normal yeniden başlat", null, delegate { Log("Menü seçildi: Normal"); YenidenBaslat("reboot"); });
        var mRec = new ToolStripMenuItem("Recovery moduna yükselt", null, delegate { Log("Menü seçildi: Recovery"); YenidenBaslat("recovery"); });
        var mDown = new ToolStripMenuItem("Download moduna yükselt", null, delegate { Log("Menü seçildi: Download"); YenidenBaslat("download"); });
        var mFast = new ToolStripMenuItem("Fastboot moduna yükselt", null, delegate { Log("Menü seçildi: Fastboot"); YenidenBaslat("fastboot"); });
        var mBak = new ToolStripMenuItem("TWRP modunda yedekleme", null, delegate { KurtarmaYedekle(); });
        var mCache = new ToolStripMenuItem("TWRP modunda cache temizle", null, delegate { KurtarmaCacheTemizle(); });
        var mPush = new ToolStripMenuItem("TWRP modunda telefona dosya yükle", null, delegate { KurtarmaDosyaYukle(); });
        ctx.Items.Add(mNormal); ctx.Items.Add(mRec); ctx.Items.Add(mDown); ctx.Items.Add(mFast); ctx.Items.Add(mBak); ctx.Items.Add(mCache); ctx.Items.Add(mPush);
        ctx.Show(Cursor.Position);
    }

    void KurtarmaDosyaYukle()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        var ofd = new OpenFileDialog { Filter = "TWRP dosyaları|*.zip;*.img|ZIP (kurulabilir)|*.zip|IMG (boot/recovery)|*.img|Tüm dosyalar|*.*", Title = "TWRP'ye gönderilecek dosyayı seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string dosya = ofd.FileName;
        string ad = Path.GetFileName(dosya);
        string onEk = "";
        if (dosya.EndsWith(".img", StringComparison.OrdinalIgnoreCase))
        {
            string imgAd = ImgBasligi(dosya);
            var f = new Form
            {
                Text = "IMG hedefi",
                Width = 440,
                Height = 165,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MaximizeBox = false,
                MinimizeBox = false,
                Font = new Font("Segoe UI", 9f),
                BackColor = Tema.Yuzey,
                ForeColor = Tema.Metin
            };
            f.Controls.Add(new Label
            {
                Left = 12, Top = 10, Width = 400, Height = 44, BackColor = Color.Transparent,
                Text = "IMG: " + ad + "\n" + (imgAd.Length > 0 ? "İmaj başlığı: " + imgAd : "İmaj başlığı okunamadı") + "   -   hangi bölüm için?"
            });
            f.Controls.Add(new Button { Text = "Recovery", Left = 12, Top = 62, Width = 100, DialogResult = DialogResult.Yes });
            f.Controls.Add(new Button { Text = "Boot", Left = 120, Top = 62, Width = 100, DialogResult = DialogResult.No });
            f.Controls.Add(new Button { Text = "Sadece gönder", Left = 228, Top = 62, Width = 110, DialogResult = DialogResult.Ignore });
            f.Controls.Add(new Button { Text = "Vazgeç", Left = 346, Top = 62, Width = 70, DialogResult = DialogResult.Cancel });
            var sonuc = f.ShowDialog(this);
            if (sonuc == DialogResult.Cancel) return;
            if (sonuc == DialogResult.Yes) onEk = "recovery_";
            else if (sonuc == DialogResult.No) onEk = "boot_";
        }
        else
        {
            if (MessageBox.Show("TWRP modunda \"" + ad + "\" /sdcard/Download altına yüklensin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        }
        RunAdb("-s", secilen.Serial, "shell", "mkdir -p /sdcard/Download");
        RunAdb("-s", secilen.Serial, "push", dosya, "/sdcard/Download/" + onEk + ad);
        Log("Gönderildi: /sdcard/Download/" + onEk + ad);
        Log("Kurmak için TWRP > Install: ZIP ise doğrudan; IMG ise 'Install Image' > dosyayı seç > hedef bölümü seç.");
    }

    // Android boot imajinin baslik adini oku (recovery / boot); v3+ ise bos
    string ImgBasligi(string yol)
    {
        try
        {
            using (var fs = File.OpenRead(yol))
            {
                var b = new byte[64];
                int n = fs.Read(b, 0, 64);
                if (n < 64) return "";
                if (Encoding.ASCII.GetString(b, 0, 8) != "ANDROID!") return "";
                uint surum = BitConverter.ToUInt32(b, 40);
                if (surum > 2) return "";
                return Encoding.ASCII.GetString(b, 48, 16).TrimEnd('\0', ' ');
            }
        }
        catch { return ""; }
    }

    void KurtarmaYedekle()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        string mod = CihazModu();
        if (mod.IndexOf("TWRP", StringComparison.OrdinalIgnoreCase) < 0)
        {
            Log("TWRP: Yedekle - cihaz TWRP modunda değil (" + mod + ").");
            if (MessageBox.Show("Cihaz TWRP modunda değil.\n\nBölüm (partition) yedeği için Bölümler ekranı kullanılabilir.\n\nYine de eski 'adb backup' yöntemi denensin mi?", "TWRP Yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                EskiAdbBackup();
            return;
        }
        // TWRP'nin Backup menüsünden alınmış nandroid yedeklerini bul
        var liste = RunAdb("-s", secilen.Serial, "shell", "find /sdcard/TWRP/BACKUPS -maxdepth 2 -type d")
            .Select(x => (x ?? "").Trim())
            .Where(x => x.StartsWith("/sdcard/TWRP/BACKUPS/") && x.Split('/').Length >= 6)
            .ToList();
        if (liste.Count == 0)
        {
            Log("TWRP nandroid yedeği bulunamadı. TWRP > Backup menüsünden yedek alın.");
            Toast("TWRP'de yedek bulunamadı - Backup menüsünden alın.", Tema.Uyari);
            return;
        }
        string son = liste.OrderByDescending(x => x).First();
        if (MessageBox.Show("En son TWRP yedeği PC'ye çekilsin mi?\n\n" + son, "TWRP Yedek", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        string hedef = Path.Combine(KOK, "backup", "twrp_" + Path.GetFileName(son.TrimEnd('/')) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(hedef);
        Cursor = Cursors.WaitCursor;
        RunAdb("-s", secilen.Serial, "pull", son, hedef);
        Cursor = Cursors.Default;
        Log("TWRP yedeği PC'ye çekildi: " + hedef);
        Toast("TWRP yedeği çekildi.", Tema.Basari);
    }

    void EskiAdbBackup()
    {
        if (MessageBox.Show("adb backup (eski yöntem) çalıştırılsın mı?\n\nNot: Android 12+ ve çoğu cihazda desteklenmez; .ab dosyası telefonda /sdcard'da kalır.", "adb backup", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "backup", "-apk", "-shared", "-all", "-f", "/sdcard/GSMTuner_TWRP_backup.ab");
        Log("adb backup komutu gönderildi: /sdcard/GSMTuner_TWRP_backup.ab");
    }

    void KurtarmaCacheTemizle()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        if (MessageBox.Show("TWRP modunda cache temizlensin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "shell", "rm", "-rf", "/cache");
        Log("TWRP modunda cache temizleme komutu gönderildi: rm -rf /cache");
    }

    void YenidenBaslat(string hedef)
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        string hedefAd = "Normal";
        string[] adbArgs;
        if (hedef == "recovery") { hedefAd = "Recovery moduna yükselt"; adbArgs = new string[] { "-s", secilen.Serial, "reboot", "recovery" }; }
        else if (hedef == "download") { hedefAd = "Download moduna yükselt"; adbArgs = new string[] { "-s", secilen.Serial, "reboot", "download" }; }
        else if (hedef == "fastboot") { hedefAd = "Fastboot moduna yükselt"; adbArgs = new string[] { "-s", secilen.Serial, "reboot", "bootloader" }; }
        else { adbArgs = new string[] { "-s", secilen.Serial, "reboot" }; }
        if (MessageBox.Show("Telefon yeniden başlatılsın mı?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) { Log("Onay: Hayir"); return; }
        Log("Onay: Evet");
        RunAdb(adbArgs);
        Log("Yeniden başlatma komutu gönderildi: " + hedefAd);
    }

    void CihazDurumu()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        var props = TumProplar();
        string bc1 = Prop(props, "sys.boot_completed");
        string bc2 = Prop(props, "sys.boot.completed");
        string bc3 = Prop(props, "dev.bootcomplete");
        string twrp = Prop(props, "ro.twrp.version");
        string bootmode = Prop(props, "ro.bootmode");
        if (bootmode.Length == 0) bootmode = Prop(props, "ro.boot.mode");
        string anim = Prop(props, "init.svc.bootanim");
        string bm = bootmode.ToLowerInvariant();
        string durum;
        if (twrp.Length > 0) durum = "Recovery (TWRP " + twrp + ")";
        else if (bm.Contains("recovery")) durum = "Recovery";
        else if (bm.Contains("download")) durum = "Download modu";
        else if (bm.Contains("fastboot")) durum = "Fastboot";
        else if (bc1 == "1" || bc2 == "1" || bc3 == "1" || anim == "stopped") durum = "Normal sistem";
        else durum = "Bilinmiyor (boot tamamlanma prop'u yok)";
        Log("Cihaz durumu: " + secilen.Serial + " | boot_completed=" + (bc1.Length > 0 ? bc1 : "-") + "/" + (bc2.Length > 0 ? bc2 : "-") + " | bootmode=" + (bootmode.Length > 0 ? bootmode : "-") + " | Mod=" + durum);
        if (durum.StartsWith("Recovery") || durum.StartsWith("Download") || durum.StartsWith("Fastboot"))
            Log("Bu modda normal paket işlemleri sınırlı; recovery özellikleri (cache temizleme, dosya yedekleme) kullanılabilir.");
    }

    // küçük girdi penceresi
    static string InputBox(string soru, string baslik, string varsayilan)
    {
        var f = new Form { Text = baslik, Width = 520, Height = 260, StartPosition = FormStartPosition.CenterParent, FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, Font = new Font("Segoe UI", 9f) };
        var lbl = new Label { Text = soru, Left = 12, Top = 12, Width = 480, Height = 120 };
        var tb = new TextBox { Left = 12, Top = 140, Width = 480, Text = varsayilan ?? "" };
        var ok = new Button { Text = "Tamam", Left = 330, Top = 175, Width = 75, DialogResult = DialogResult.OK };
        var ipt = new Button { Text = "İptal", Left = 415, Top = 175, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.AddRange(new Control[] { lbl, tb, ok, ipt });
        f.AcceptButton = ok; f.CancelButton = ipt;
        return f.ShowDialog() == DialogResult.OK ? tb.Text.Trim() : null;
    }
}

static class GuiProgram
{
    [STAThread]
    static void Main(string[] args)
    {
        Application.EnableVisualStyles();
        Application.SetCompatibleTextRenderingDefault(false);
        string kok = AppDomain.CurrentDomain.BaseDirectory.TrimEnd('\\');
        if (args.Length > 0 && args[0].Length > 0) kok = Path.GetFullPath(args[0]).TrimEnd('\\');
        Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
        Application.ThreadException += delegate(object s, System.Threading.ThreadExceptionEventArgs e)
        {
            try { File.AppendAllText(Path.Combine(kok, "error.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " GUI: " + e.Exception + Environment.NewLine); } catch { }
            MessageBox.Show("Beklenmeyen hata (hata_log.txt'ye yazıldı):\n\n" + e.Exception.Message, "GSMTuner", MessageBoxButtons.OK, MessageBoxIcon.Error);
        };
        AppDomain.CurrentDomain.UnhandledException += delegate(object s, UnhandledExceptionEventArgs e)
        {
            try { File.AppendAllText(Path.Combine(kok, "error.log"), DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + " APP: " + e.ExceptionObject + Environment.NewLine); } catch { }
        };
        Application.Run(new MainForm(kok));
    }
}

