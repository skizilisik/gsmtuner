// SPDX-License-Identifier: GPL-3.0-only
// Wi-Fi Sifreleri ekrani: kayitli aglarin sifrelerini okur, kopyalar, disa aktarir,
// PC'ye yedekler ve yedekten geri yukler. Okuma root/TWRP gerektirir; yazma oncesi
// kullanicidan onay alinir ve mevcut yapilandirma otomatik yedeklenir.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

partial class MainForm
{
    class WifiOkunanDosya
    {
        public string Yol;
        public byte[] Veri;
        public List<WifiAg> Aglar;
    }

    class WifiYedekGirdi
    {
        public string CihazYolu;
        public string YerelAd;
        public string YerelYol;
        public long Boyut;
    }

    ListView lvWifi;
    TextBox txtWifiAra;
    Label lblWifiDurum, lblWifiKaynak, lblWifiIslem, lblWifiSayi;
    Button btnWifiTara, btnWifiKopyala, btnWifiSecKopyala, btnWifiDisari, btnWifiYedek, btnWifiGeriYukle, btnWifiYenidenBaslat, btnWifiKlasor, btnWifiTemizle;
    List<WifiAg> wifiAglar = new List<WifiAg>();
    List<WifiAg> wifiGorunen = new List<WifiAg>();
    List<WifiOkunanDosya> wifiDosyalar = new List<WifiOkunanDosya>();
    string wifiRootTipi = "";
    string wifiSeri = "";
    string wifiSonYedek = "";
    volatile bool wifiCalisiyor;
    bool wifiTwrp;

    // =====================================================================
    //  WI-FI SIFRELERI EKRANI
    // =====================================================================
    void KurWifiSifreEkrani()
    {
        var p = ekranlar["wifi"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Margin = new Padding(0) };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 94));
        p.Controls.Add(yer);

        // ---- ust durum karti ----
        var ust = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), BackColor = Tema.Yuzey };
        var ustYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(14, 5, 12, 4), Margin = new Padding(0) };
        ustYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ustYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Wi-Fi Şifreleri"),
            Font = Tema.FontAltBaslik,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 0);
        lblWifiDurum = new Label
        {
            Text = "Cihaz seçilmedi.",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        lblWifiKaynak = new Label
        {
            Text = "",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            Tag = "alt",
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        lblWifiIslem = new Label
        {
            Text = "Hazır",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            Tag = "alt",
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        ustYer.Controls.Add(lblWifiDurum, 0, 1);
        ustYer.Controls.Add(lblWifiKaynak, 0, 2);
        ustYer.Controls.Add(lblWifiIslem, 0, 3);
        ust.Controls.Add(ustYer);
        yer.Controls.Add(ust, 0, 0);

        // ---- arama / sayac cubugu ----
        var araYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0, 0, 0, 4) };
        araYer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 230));
        araYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        araYer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
        araYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        txtWifiAra = new IpucuKutusu { Dock = DockStyle.Fill, Ipucu = Dil.Cevir("Ağ ara (SSID)..."), Margin = new Padding(0, 4, 8, 2) };
        txtWifiAra.TextChanged += delegate { WifiListeDoldur(); };
        lblWifiSayi = new Label { Text = "", Font = Tema.FontKucuk, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight, Tag = "alt", AutoEllipsis = true, Margin = new Padding(0) };
        araYer.Controls.Add(txtWifiAra, 0, 0);
        araYer.Controls.Add(lblWifiSayi, 2, 0);
        yer.Controls.Add(araYer, 0, 1);

        // ---- liste karti ----
        var listeKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), BackColor = Tema.Yuzey, Padding = new Padding(8) };
        lvWifi = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            FullRowSelect = true,
            HideSelection = false,
            MultiSelect = true,
            ShowItemToolTips = true,
            BorderStyle = BorderStyle.None,
            Font = Tema.FontGovde
        };
        lvWifi.Columns.Add(Dil.Cevir("SSID"), 200);
        lvWifi.Columns.Add(Dil.Cevir("Şifre"), 190);
        lvWifi.Columns.Add(Dil.Cevir("Güvenlik"), 190);
        lvWifi.Columns.Add(Dil.Cevir("Kaynak"), 100);
        lvWifi.Resize += delegate { WifiKolonAyarla(); };
        var menu = new ContextMenuStrip();
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Seçileni Kopyala (SSID + Şifre)"), null, delegate { WifiKopyala(true, false, false); }));
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Seçilenlerin Sadece Şifresini Kopyala"), null, delegate { WifiKopyala(true, true, false); }));
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Seçilenlerin Sadece SSID'sini Kopyala"), null, delegate { WifiKopyala(true, false, true); }));
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Dışa Aktar..."), null, delegate { WifiDisariAktar(); }));
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Yedek Al"), null, delegate { WifiYedekAl(); }));
        menu.Items.Add(new ToolStripMenuItem(Dil.Cevir("Yedekten Geri Yükle..."), null, delegate { WifiGeriYukle(); }));
        lvWifi.ContextMenuStrip = menu;
        lvWifi.DoubleClick += delegate { WifiKopyala(true, false, false); };
        listeKart.Controls.Add(lvWifi);
        yer.Controls.Add(listeKart, 0, 2);

        // ---- alt buton karti ----
        var altKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey };
        var altYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10, 4, 10, 4), Margin = new Padding(0) };
        altYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        altYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        var satir1 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        var satir2 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        btnWifiTara = new VurguButon { Text = Dil.Cevir("Wi-Fi Şifrelerini Al"), Width = 160, Height = 32, Margin = new Padding(0, 2, 8, 0) };
        btnWifiTara.Click += delegate { WifiTara(); };
        btnWifiKopyala = new IkincilButon { Text = Dil.Cevir("Tümünü Kopyala"), Width = 118, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiKopyala.Click += delegate { WifiKopyala(false, false, false); };
        btnWifiSecKopyala = new IkincilButon { Text = Dil.Cevir("Seçileni Kopyala"), Width = 118, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiSecKopyala.Click += delegate { WifiKopyala(true, false, false); };
        btnWifiDisari = new IkincilButon { Text = Dil.Cevir("Dışa Aktar..."), Width = 100, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiDisari.Click += delegate { WifiDisariAktar(); };
        btnWifiTemizle = new IkincilButon { Text = Dil.Cevir("Temizle"), Width = 76, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiTemizle.Click += delegate { WifiTemizle(); };
        satir1.Controls.Add(btnWifiTara);
        satir1.Controls.Add(btnWifiKopyala);
        satir1.Controls.Add(btnWifiSecKopyala);
        satir1.Controls.Add(btnWifiDisari);
        satir1.Controls.Add(btnWifiTemizle);

        btnWifiYedek = new IkincilButon { Text = Dil.Cevir("Yedek Al"), Width = 96, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiYedek.Click += delegate { WifiYedekAl(); };
        btnWifiGeriYukle = new IkincilButon { Text = Dil.Cevir("Yedekten Geri Yükle..."), Width = 162, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiGeriYukle.Click += delegate { WifiGeriYukle(); };
        btnWifiYenidenBaslat = new IkincilButon { Text = Dil.Cevir("Wi-Fi'yi Yeniden Başlat"), Width = 150, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiYenidenBaslat.Click += delegate { WifiYenidenBaslat(); };
        btnWifiKlasor = new IkincilButon { Text = Dil.Cevir("Yedek Klasörünü Aç"), Width = 136, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiKlasor.Click += delegate { WifiKlasorAc(); };
        satir2.Controls.Add(btnWifiYedek);
        satir2.Controls.Add(btnWifiGeriYukle);
        satir2.Controls.Add(btnWifiYenidenBaslat);
        satir2.Controls.Add(btnWifiKlasor);
        altYer.Controls.Add(satir1, 0, 0);
        altYer.Controls.Add(satir2, 0, 1);
        altKart.Controls.Add(altYer);
        yer.Controls.Add(altKart, 0, 3);
    }

    void WifiKolonAyarla()
    {
        if (lvWifi == null || lvWifi.Columns.Count < 4) return;
        int genis = lvWifi.ClientSize.Width - 4;
        if (genis <= 0) return;
        int sabit = 100;
        int kalan = Math.Max(300, genis - sabit);
        lvWifi.Columns[0].Width = (int)(kalan * 0.30);
        lvWifi.Columns[1].Width = (int)(kalan * 0.30);
        lvWifi.Columns[2].Width = kalan - lvWifi.Columns[0].Width - lvWifi.Columns[1].Width;
        lvWifi.Columns[3].Width = sabit;
    }

    void WifiUi(Action a)
    {
        try
        {
            if (IsDisposed || Disposing) return;
            if (IsHandleCreated && InvokeRequired) BeginInvoke(a);
            else a();
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    void WifiIslem(string metin)
    {
        WifiUi(delegate { if (lblWifiIslem != null) lblWifiIslem.Text = metin; });
    }

    void WifiMesgulAyarla(bool mesgul)
    {
        if (btnWifiTara != null) btnWifiTara.Enabled = !mesgul;
        if (btnWifiKopyala != null) btnWifiKopyala.Enabled = !mesgul;
        if (btnWifiSecKopyala != null) btnWifiSecKopyala.Enabled = !mesgul;
        if (btnWifiDisari != null) btnWifiDisari.Enabled = !mesgul;
        if (btnWifiYedek != null) btnWifiYedek.Enabled = !mesgul;
        if (btnWifiGeriYukle != null) btnWifiGeriYukle.Enabled = !mesgul;
        if (btnWifiYenidenBaslat != null) btnWifiYenidenBaslat.Enabled = !mesgul;
        if (btnWifiTemizle != null) btnWifiTemizle.Enabled = !mesgul;
        if (cbCihaz != null) cbCihaz.Enabled = !mesgul;
        if (btnYenile != null) btnYenile.Enabled = !mesgul;
    }

    bool WifiCihazHazir()
    {
        if (secilen == null)
        {
            Toast("Önce cihaz seçin.", Tema.Uyari);
            Log("[WIFI] [UYARI] Cihaz seçilmedi.");
            return false;
        }
        return true;
    }

    string WifiRootEtiketi()
    {
        if (wifiRootTipi == "twrp") return "TWRP";
        if (wifiRootTipi == "root") return "root (adb)";
        if (wifiRootTipi == "su") return "root (su)";
        return "root yok";
    }

    string WifiRootParcasi(string komut)
    {
        if (wifiRootTipi == "root" || wifiRootTipi == "twrp") return komut;
        if (wifiRootTipi == "su") return "su -c '" + komut + "'";
        return komut;
    }

    string WifiAdbKabuk(string komut, int zamanAsimiMs)
    {
        if (secilen == null) return "";
        var r = RunAdbSure(zamanAsimiMs, "-s", secilen.Serial, "shell", komut);
        return string.Join("\n", r).Trim();
    }

    string WifiRootShell(string komut, int zamanAsimiMs)
    {
        return WifiAdbKabuk(WifiRootParcasi(komut), zamanAsimiMs);
    }

    void WifiRootHazirla()
    {
        wifiRootTipi = "yok";
        wifiTwrp = false;
        if (secilen == null) return;
        string twrp = WifiAdbKabuk("getprop ro.twrp.version 2>/dev/null", 6000).Trim();
        string uid = WifiAdbKabuk("id -u 2>/dev/null", 6000).Trim();
        if (uid == "0")
        {
            wifiTwrp = twrp.Length > 0;
            wifiRootTipi = wifiTwrp ? "twrp" : "root";
            return;
        }
        string su = WifiAdbKabuk("su -c 'id -u' 2>/dev/null", 12000).Trim();
        if (su == "0")
        {
            wifiTwrp = twrp.Length > 0;
            wifiRootTipi = "su";
            return;
        }
        wifiRootTipi = "yok";
    }

    byte[] WifiHamOkuRoot(string komut, int zamanAsimiMs, out string hata)
    {
        hata = "";
        if (secilen == null) return new byte[0];
        try
        {
            var psi = new ProcessStartInfo("adb");
            psi.Arguments = "-s \"" + secilen.Serial + "\" exec-out \"" + WifiRootParcasi(komut) + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.RedirectStandardInput = true;
            var p = Process.Start(psi);
            try
            {
                var ms = new MemoryStream();
                var kopya = p.StandardOutput.BaseStream.CopyToAsync(ms);
                var hataGorevi = p.StandardError.ReadToEndAsync();
                try { p.StandardInput.Close(); } catch { }
                if (!p.WaitForExit(zamanAsimiMs))
                {
                    try { p.Kill(); } catch { }
                    try { p.WaitForExit(2000); } catch { }
                    hata = "zaman aşımı";
                }
                try { kopya.Wait(5000); } catch { }
                try { hata = hataGorevi.Result; } catch { }
                return ms.ToArray();
            }
            finally { try { p.Dispose(); } catch { } }
        }
        catch (Exception ex)
        {
            hata = ex.Message;
            return new byte[0];
        }
    }

    byte[] WifiDosyaOku(string yol, int zamanAsimiMs, out string hata)
    {
        byte[] veri = WifiHamOkuRoot("cat " + yol, zamanAsimiMs, out hata);
        if (veri != null && veri.Length > 0) return veri;
        // exec-out calismazsa base64 ile shell uzerinden oku
        string b64 = WifiAdbKabuk(WifiRootParcasi("base64 " + yol), zamanAsimiMs);
        string temiz = Regex.Replace(b64 ?? "", @"\s+", "");
        if (temiz.Length > 0 && Regex.IsMatch(temiz, "^[A-Za-z0-9+/=]+$"))
        {
            try
            {
                byte[] x = Convert.FromBase64String(temiz);
                if (x.Length > 0) return x;
            }
            catch { }
        }
        return new byte[0];
    }

    void WifiEkranGuncelle()
    {
        if (lblWifiDurum == null) return;
        if (secilen == null)
        {
            lblWifiDurum.Text = Dil.Cevir("Cihaz seçilmedi - üstten cihaz seçin.");
            lblWifiKaynak.Text = "";
            return;
        }
        if (wifiSeri != secilen.Serial)
        {
            wifiAglar.Clear();
            wifiGorunen.Clear();
            wifiDosyalar.Clear();
            wifiSeri = secilen.Serial;
            wifiRootTipi = "";
            wifiTwrp = false;
            if (lvWifi != null) lvWifi.Items.Clear();
            if (lblWifiSayi != null) lblWifiSayi.Text = "";
            lblWifiDurum.Text = secilen.Serial + " · " + Dil.Cevir("Wi-Fi şifrelerini almak için 'Wi-Fi Şifrelerini Al' düğmesine basın.");
            lblWifiKaynak.Text = Dil.Cevir("Root (Magisk/KernelSU) veya TWRP gerekir; TWRP'de /data şifresi açılmış olmalı.");
            lblWifiIslem.Text = Dil.Cevir("Hazır");
        }
    }

    bool WifiVeriOku(bool logla)
    {
        if (secilen == null) return false;
        WifiRootHazirla();
        if (wifiRootTipi == "yok")
        {
            if (logla) Log("[WIFI] [HATA] Root/TWRP yok. Wi-Fi yapılandırması /data altında korumalıdır; root (Magisk/KernelSU) veya TWRP'de 'Veriyi Şifre Aç' gerekir.");
            string seriYok = secilen.Serial;
            WifiUi(delegate
            {
                if (lblWifiDurum != null) lblWifiDurum.Text = seriYok + " · " + Dil.Cevir("Root yok - Wi-Fi şifreleri okunamaz. Root veya TWRP gerekir.");
                if (lblWifiKaynak != null) lblWifiKaynak.Text = "";
            });
            return false;
        }
        if (wifiRootTipi == "twrp")
        {
            string data = WifiAdbKabuk("ls /data/media/0 2>/dev/null | head -3", 6000);
            if (data.Trim().Length == 0 && logla)
                Log("[WIFI] [UYARI] TWRP: /data/media/0 boş görünüyor; /data şifreli veya açılmamış olabilir. TWRP'de 'Veriyi Şifre Aç' gerekebilir.");
        }
        wifiDosyalar.Clear();
        var tum = new List<WifiAg>();
        foreach (string yol in WifiSifre.AdayYollar)
        {
            string hata;
            byte[] veri = WifiDosyaOku(yol, 15000, out hata);
            if (veri == null || veri.Length == 0)
            {
                if (logla) Log("[WIFI] [ATLANDI] " + yol + " - bulunamadı veya okunamadı" + (string.IsNullOrEmpty(hata) ? "" : " (" + hata.Trim().Replace("\n", " | ") + ")"));
                continue;
            }
            string metin = new UTF8Encoding(false).GetString(veri);
            if (metin.Length > 0 && metin[0] == '\uFEFF') metin = metin.Substring(1);
            var aglar = WifiSifre.Ayristir(metin, yol);
            var okunan = new WifiOkunanDosya();
            okunan.Yol = yol;
            okunan.Veri = veri;
            okunan.Aglar = aglar;
            wifiDosyalar.Add(okunan);
            tum.AddRange(aglar);
            if (logla) Log("[WIFI] Kaynak okundu: " + yol + " (" + veri.Length + " bayt, " + aglar.Count + " ağ)");
        }
        wifiAglar = WifiSifre.Birlestir(tum);
        wifiSeri = secilen.Serial;
        return wifiDosyalar.Count > 0;
    }

    void WifiTara()
    {
        if (!WifiCihazHazir()) return;
        if (wifiCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        Cursor = Cursors.WaitCursor;
        try
        {
            WifiIslem(Dil.Cevir("Taranıyor..."));
            if (lblWifiIslem != null) { lblWifiIslem.Refresh(); try { Application.DoEvents(); } catch { } }
            bool okundu = WifiVeriOku(true);
            if (!okundu)
            {
                if (wifiRootTipi == "yok")
                {
                    Log("[WIFI] [HATA] Wi-Fi şifreleri okunamadı: root/TWRP yok.");
                    Toast("Root/TWRP gerekli - LOG'a bakın.", Tema.Hata);
                }
                else
                {
                    if (lblWifiDurum != null) lblWifiDurum.Text = secilen.Serial + " · " + WifiRootEtiketi() + " · " + Dil.Cevir("Wi-Fi yapılandırma dosyası bulunamadı/okunamadı.");
                    if (lblWifiKaynak != null) lblWifiKaynak.Text = "";
                    Log("[WIFI] [HATA] Wi-Fi yapılandırma dosyası bulunamadı/okunamadı (root=" + WifiRootEtiketi() + ", TWRP'de /data şifresi açık mı?).");
                    Toast("Wi-Fi yapılandırması okunamadı - LOG'a bakın.", Tema.Hata);
                }
                if (lblWifiIslem != null) lblWifiIslem.Text = Dil.Cevir("Okunamadı");
                return;
            }
            WifiListeDoldur();
            int sifreli = 0;
            foreach (var a in wifiAglar) if (a.SifreVar) sifreli++;
            if (lblWifiDurum != null) lblWifiDurum.Text = secilen.Serial + " · " + WifiRootEtiketi() + " · " + wifiAglar.Count + " ağ (" + sifreli + " şifreli) · " + wifiDosyalar.Count + " dosya";
            var etiketler = new List<string>();
            foreach (var d in wifiDosyalar) etiketler.Add(WifiSifre.YolEtiketi(d.Yol));
            if (lblWifiKaynak != null) lblWifiKaynak.Text = "Kaynak: " + string.Join(", ", etiketler.ToArray());
            if (lblWifiIslem != null) lblWifiIslem.Text = "Son tarama: " + DateTime.Now.ToString("HH:mm:ss");
            if (wifiAglar.Count > 0)
            {
                Log("[WIFI] [TAMAM] " + wifiAglar.Count + " kayıtlı ağ okundu (" + sifreli + " şifreli, " + wifiDosyalar.Count + " dosya, mod=" + WifiRootEtiketi() + ").");
                Toast(wifiAglar.Count + " kayıtlı ağ bulundu.", Tema.Basari);
            }
            else
            {
                Log("[WIFI] [UYARI] Kaynak dosyalar okundu ancak kayıtlı ağ bulunamadı (" + wifiDosyalar.Count + " dosya).");
                Toast("Kayıtlı ağ bulunamadı.", Tema.Uyari);
            }
        }
        catch (Exception ex)
        {
            Log("[WIFI] [HATA] Tarama hatası: " + ex.Message);
            Toast("Tarama hatası - LOG'a bakın.", Tema.Hata);
        }
        finally { Cursor = Cursors.Default; }
    }

    void WifiListeDoldur()
    {
        if (lvWifi == null) return;
        string filtre = txtWifiAra != null ? (txtWifiAra.Text ?? "").Trim() : "";
        wifiGorunen.Clear();
        lvWifi.BeginUpdate();
        try
        {
            lvWifi.Items.Clear();
            foreach (var a in wifiAglar)
            {
                if (a == null) continue;
                if (filtre.Length > 0 && a.Ssid.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) < 0) continue;
                wifiGorunen.Add(a);
                string sifre = a.SifreVar ? a.Sifre : (a.Guvenlik == "Açık" ? "(açık)" : "(yok)");
                string guv = a.Guvenlik + (string.IsNullOrEmpty(a.Not) ? "" : " · " + a.Not);
                var it = new ListViewItem(a.Ssid);
                it.SubItems.Add(sifre);
                it.SubItems.Add(guv);
                it.SubItems.Add(WifiSifre.YolEtiketi(a.Kaynak));
                it.Tag = a;
                it.ToolTipText = a.Kaynak;
                lvWifi.Items.Add(it);
            }
        }
        finally { lvWifi.EndUpdate(); }
        if (lblWifiSayi != null)
            lblWifiSayi.Text = filtre.Length > 0 ? (wifiGorunen.Count + " / " + wifiAglar.Count + " ağ") : (wifiAglar.Count + " ağ");
    }

    void WifiKopyala(bool secili, bool sadeceSifre, bool sadeceSsid)
    {
        if (lvWifi == null) return;
        var liste = new List<WifiAg>();
        if (secili)
        {
            foreach (ListViewItem it in lvWifi.SelectedItems)
            {
                var a = it.Tag as WifiAg;
                if (a != null) liste.Add(a);
            }
        }
        else
        {
            liste.AddRange(wifiGorunen);
        }
        if (liste.Count == 0)
        {
            Toast(secili ? "Önce listeden ağ seçin." : "Kopyalanacak ağ yok - önce Wi-Fi Şifrelerini Al.", Tema.Uyari);
            return;
        }
        string metin = WifiSifre.KopyaMetni(liste, sadeceSifre, sadeceSsid);
        if (metin.Length == 0)
        {
            Toast("Kopyalanacak içerik yok.", Tema.Uyari);
            return;
        }
        try { Clipboard.SetText(metin); }
        catch (Exception ex)
        {
            Log("[WIFI] [HATA] Panoya kopyalanamadı: " + ex.Message);
            Toast("Panoya kopyalanamadı.", Tema.Hata);
            return;
        }
        string ek = sadeceSifre ? " (sadece şifre)" : (sadeceSsid ? " (sadece SSID)" : "");
        Log("[WIFI] " + liste.Count + " ağ panoya kopyalandı" + ek + ".");
        Toast(liste.Count + " ağ panoya kopyalandı.", Tema.Basari);
    }

    void WifiDisariAktar()
    {
        if (wifiAglar.Count == 0)
        {
            Toast("Dışa aktarılacak ağ yok - önce Wi-Fi Şifrelerini Al.", Tema.Uyari);
            return;
        }
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string seri = secilen != null ? Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") : "cihaz";
        using (var sfd = new SaveFileDialog())
        {
            sfd.Title = Dil.Cevir("Wi-Fi şifrelerini dışa aktar");
            sfd.Filter = "Metin dosyası (*.txt)|*.txt|CSV (*.csv)|*.csv|JSON (*.json)|*.json";
            sfd.FilterIndex = 1;
            sfd.AddExtension = true;
            sfd.DefaultExt = "txt";
            sfd.OverwritePrompt = true;
            sfd.FileName = "wifi_sifreleri_" + seri + "_" + ts + ".txt";
            if (sfd.ShowDialog(this) != DialogResult.OK) return;
            string yol = sfd.FileName;
            string uzanti = (Path.GetExtension(yol) ?? "").ToLowerInvariant();
            try
            {
                string metin;
                bool bom;
                if (uzanti == ".csv")
                {
                    metin = WifiSifre.CsvOlustur(wifiAglar);
                    bom = true;
                }
                else if (uzanti == ".json")
                {
                    metin = WifiSifre.JsonOlustur(wifiAglar);
                    bom = false;
                }
                else
                {
                    metin = WifiSifre.RaporTxt(wifiAglar, secilen != null ? secilen.Serial : "", WifiRootEtiketi(), DateTime.Now);
                    bom = true;
                }
                File.WriteAllText(yol, metin, new UTF8Encoding(bom));
                Log("[WIFI] [TAMAM] Dışa aktarıldı: " + wifiAglar.Count + " ağ -> " + yol);
                Toast("Dışa aktarıldı: " + Path.GetFileName(yol), Tema.Basari);
            }
            catch (Exception ex)
            {
                Log("[WIFI] [HATA] Dışa aktarma hatası: " + ex.Message);
                Toast("Dışa aktarılamadı - LOG'a bakın.", Tema.Hata);
            }
        }
    }

    string WifiYedekKlasoru(string onEk)
    {
        string seri = secilen != null ? Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") : "cihaz";
        string ad = string.IsNullOrEmpty(onEk) ? (seri + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss")) : (seri + "_" + onEk + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        return Path.Combine(KOK, "backup", "wifi", ad);
    }

    bool WifiYedekAlInternal(string onEk, out string klasor, out string hata)
    {
        klasor = "";
        hata = "";
        if (wifiDosyalar == null || wifiDosyalar.Count == 0) { hata = "okunmuş yapılandırma dosyası yok"; return false; }
        if (secilen == null) { hata = "cihaz seçilmedi"; return false; }
        try
        {
            klasor = WifiYedekKlasoru(onEk);
            Directory.CreateDirectory(klasor);
            var sb = new StringBuilder();
            sb.AppendLine("# GSMTuner Wi-Fi yedek");
            sb.AppendLine("# cihaz: " + secilen.Serial);
            sb.AppendLine("# tarih: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine("# mod: " + WifiRootEtiketi());
            sb.AppendLine("# yol\tdosya\tboyut");
            int i = 0;
            foreach (var d in wifiDosyalar)
            {
                i++;
                string ad = i.ToString("00", CultureInfo.InvariantCulture) + "_" + Path.GetFileName(d.Yol);
                File.WriteAllBytes(Path.Combine(klasor, ad), d.Veri);
                sb.AppendLine(d.Yol + "\t" + ad + "\t" + d.Veri.Length);
            }
            File.WriteAllText(Path.Combine(klasor, "manifest.txt"), sb.ToString(), new UTF8Encoding(false));
            DateTime simdi = DateTime.Now;
            string cihaz = secilen != null ? secilen.Serial : "";
            File.WriteAllText(Path.Combine(klasor, "wifi_list.txt"), WifiSifre.RaporTxt(wifiAglar, cihaz, WifiRootEtiketi(), simdi), new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(klasor, "wifi_list.csv"), WifiSifre.CsvOlustur(wifiAglar), new UTF8Encoding(true));
            File.WriteAllText(Path.Combine(klasor, "wifi_list.json"), WifiSifre.JsonOlustur(wifiAglar), new UTF8Encoding(false));
            return true;
        }
        catch (Exception ex)
        {
            hata = ex.Message;
            return false;
        }
    }

    void WifiYedekAl()
    {
        if (!WifiCihazHazir()) return;
        if (wifiCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        Cursor = Cursors.WaitCursor;
        try
        {
            if (wifiDosyalar.Count == 0 || wifiSeri != secilen.Serial)
            {
                WifiIslem(Dil.Cevir("Taranıyor..."));
                if (!WifiVeriOku(true))
                {
                    Log("[WIFI] [HATA] Yedek alınamadı: Wi-Fi yapılandırması okunamadı.");
                    Toast("Yedek alınamadı - LOG'a bakın.", Tema.Hata);
                    return;
                }
                WifiListeDoldur();
                int sifreli = 0;
                foreach (var a in wifiAglar) if (a.SifreVar) sifreli++;
                if (lblWifiDurum != null) lblWifiDurum.Text = secilen.Serial + " · " + WifiRootEtiketi() + " · " + wifiAglar.Count + " ağ (" + sifreli + " şifreli) · " + wifiDosyalar.Count + " dosya";
                var etiketler = new List<string>();
                foreach (var d in wifiDosyalar) etiketler.Add(WifiSifre.YolEtiketi(d.Yol));
                if (lblWifiKaynak != null) lblWifiKaynak.Text = "Kaynak: " + string.Join(", ", etiketler.ToArray());
            }
            string klasor, hata;
            if (!WifiYedekAlInternal("", out klasor, out hata))
            {
                Log("[WIFI] [HATA] Yedek alınamadı: " + hata);
                Toast("Yedek alınamadı: " + hata, Tema.Hata);
                return;
            }
            wifiSonYedek = klasor;
            if (lblWifiIslem != null) lblWifiIslem.Text = "Yedek: " + klasor;
            Log("[WIFI] [TAMAM] Wi-Fi yedeği alındı: " + wifiDosyalar.Count + " dosya, " + wifiAglar.Count + " ağ -> " + klasor);
            Toast("Wi-Fi yedeği alındı (" + wifiDosyalar.Count + " dosya).", Tema.Basari);
        }
        catch (Exception ex)
        {
            Log("[WIFI] [HATA] Yedek hatası: " + ex.Message);
            Toast("Yedek hatası - LOG'a bakın.", Tema.Hata);
        }
        finally { Cursor = Cursors.Default; }
    }

    List<WifiYedekGirdi> WifiManifestOku(string klasor, out string hata)
    {
        hata = "";
        string manifest = Path.Combine(klasor, "manifest.txt");
        if (!File.Exists(manifest))
        {
            hata = "Seçilen klasörde manifest.txt yok. Geçerli bir Wi-Fi yedek klasörü seçin.";
            return null;
        }
        var liste = new List<WifiYedekGirdi>();
        try
        {
            foreach (string satirHam in File.ReadAllLines(manifest, new UTF8Encoding(false)))
            {
                string satir = (satirHam ?? "").Trim();
                if (satir.Length == 0 || satir.StartsWith("#")) continue;
                string[] parca = satir.Split('\t');
                if (parca.Length < 3) { Log("[WIFI] [UYARI] Manifest satırı geçersiz, atlandı: " + satir); continue; }
                string cihazYolu = parca[0].Trim();
                string yerelAd = parca[1].Trim();
                if (!WifiSifre.BilinenYolMu(cihazYolu)) { Log("[WIFI] [UYARI] Bilinmeyen hedef yol, atlandı: " + cihazYolu); continue; }
                if (yerelAd.Length == 0 || yerelAd != Path.GetFileName(yerelAd)) { Log("[WIFI] [UYARI] Geçersiz yerel dosya adı, atlandı: " + yerelAd); continue; }
                string yerel = Path.Combine(klasor, yerelAd);
                if (!File.Exists(yerel)) { Log("[WIFI] [UYARI] Yedek dosyası eksik, atlandı: " + yerelAd); continue; }
                long boyut = 0;
                long.TryParse(parca[2].Trim(), out boyut);
                long gercek = new FileInfo(yerel).Length;
                if (boyut > 0 && gercek != boyut) { Log("[WIFI] [UYARI] Dosya boyutu manifest ile uyuşmuyor, atlandı: " + yerelAd); continue; }
                var g = new WifiYedekGirdi();
                g.CihazYolu = cihazYolu;
                g.YerelAd = yerelAd;
                g.YerelYol = yerel;
                g.Boyut = gercek;
                liste.Add(g);
            }
        }
        catch (Exception ex)
        {
            hata = "Manifest okunamadı: " + ex.Message;
            return null;
        }
        if (liste.Count == 0)
        {
            hata = "Manifest içinde geri yüklenecek geçerli dosya bulunamadı.";
            return null;
        }
        return liste;
    }

    void WifiGeriYukle()
    {
        if (!WifiCihazHazir()) return;
        if (wifiCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        string bas = Path.Combine(KOK, "backup", "wifi");
        using (var fbd = new FolderBrowserDialog())
        {
            fbd.Description = Dil.Cevir("Geri yüklenecek Wi-Fi yedek klasörünü seçin (manifest.txt içeren)");
            fbd.ShowNewFolderButton = false;
            if (Directory.Exists(wifiSonYedek)) fbd.SelectedPath = wifiSonYedek;
            else if (Directory.Exists(bas)) fbd.SelectedPath = bas;
            if (fbd.ShowDialog(this) != DialogResult.OK) return;

            string hata;
            var girdiler = WifiManifestOku(fbd.SelectedPath, out hata);
            if (girdiler == null)
            {
                Log("[WIFI] [HATA] " + hata);
                Toast(hata, Tema.Hata);
                return;
            }
            var sb = new StringBuilder();
            sb.AppendLine(Dil.Cevir("Wi-Fi yedekleri cihaza geri yüklenecek:"));
            sb.AppendLine();
            foreach (var g in girdiler) sb.AppendLine("  • " + g.CihazYolu + "  (" + g.Boyut + " bayt)");
            sb.AppendLine();
            sb.AppendLine(Dil.Cevir("Önce cihazdaki mevcut Wi-Fi yapılandırması otomatik olarak PC'ye yedeklenecek."));
            sb.AppendLine();
            sb.AppendLine(Dil.Cevir("UYARI: Yanlış veya başka cihaza ait yedek Wi-Fi ayarlarını bozabilir. İşlem sırasında telefonu kapatmayın."));
            sb.AppendLine();
            sb.AppendLine(Dil.Cevir("Devam edilsin mi?"));
            if (MessageBox.Show(sb.ToString(), Dil.Cevir("Wi-Fi Yedeğini Geri Yükle"), MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                Log("[WIFI] [IPTAL] Kullanıcı Wi-Fi geri yüklemeyi iptal etti.");
                return;
            }
            wifiCalisiyor = true;
            WifiMesgulAyarla(true);
            WifiIslem(Dil.Cevir("Geri yükleme başlatıldı..."));
            string klasor = fbd.SelectedPath;
            var th = new Thread(delegate() { WifiGeriYukleThread(klasor, girdiler); });
            th.IsBackground = true;
            th.Start();
        }
    }

    static bool WifiBaytEsit(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    void WifiGeriYukleThread(string klasor, List<WifiYedekGirdi> girdiler)
    {
        int tamam = 0, hatali = 0;
        string sonMesaj = "Geri yükleme tamamlandı.";
        Color sonRenk = Tema.Basari;
        try
        {
            if (secilen == null) { Log("[WIFI] [HATA] Geri yükleme: cihaz seçilmedi."); return; }
            string seri = secilen.Serial;
            WifiIslem(Dil.Cevir("Root/TWRP kontrol ediliyor..."));
            WifiRootHazirla();
            if (wifiRootTipi == "yok")
            {
                Log("[WIFI] [HATA] Geri yükleme için root/TWRP gerekli.");
                sonMesaj = "Root/TWRP yok - geri yükleme yapılamadı.";
                sonRenk = Tema.Hata;
                return;
            }
            bool twrp = wifiRootTipi == "twrp";
            if (twrp)
            {
                string data = WifiAdbKabuk("ls /data/media/0 2>/dev/null | head -3", 6000);
                if (data.Trim().Length == 0)
                {
                    Log("[WIFI] [HATA] TWRP: /data erişilemiyor (şifreli/açılmamış olabilir). Önce TWRP'de 'Veriyi Şifre Aç' yapın.");
                    sonMesaj = "TWRP'de /data erişilemiyor - önce şifreyi açın.";
                    sonRenk = Tema.Hata;
                    return;
                }
            }
            Log("[WIFI] Geri yükleme başlıyor: " + girdiler.Count + " dosya · mod=" + WifiRootEtiketi() + " · kaynak=" + klasor);

            // Mevcut yapılandırmayı yedekle (her değişiklik öncesi yedek)
            WifiIslem(Dil.Cevir("Mevcut yapılandırma yedekleniyor..."));
            bool mevcutOkundu = WifiVeriOku(true);
            if (mevcutOkundu && wifiDosyalar.Count > 0)
            {
                string yKlasor, yHata;
                if (!WifiYedekAlInternal("pre_restore", out yKlasor, out yHata))
                {
                    Log("[WIFI] [HATA] Geri yükleme öncesi yedek alınamadı: " + yHata + " - işlem durduruldu.");
                    sonMesaj = "Ön yedek alınamadı - işlem durduruldu.";
                    sonRenk = Tema.Hata;
                    return;
                }
                Log("[WIFI] [TAMAM] Geri yükleme öncesi yedek alındı: " + yKlasor);
            }
            else
            {
                Log("[WIFI] [UYARI] Cihazda mevcut Wi-Fi yapılandırma dosyası okunamadı; yedeklenecek dosya yok, hedefler yeni oluşturulacak.");
            }

            if (!twrp)
            {
                WifiIslem(Dil.Cevir("Wi-Fi kapatılıyor..."));
                WifiRootShell("svc wifi disable", 10000);
                Thread.Sleep(1200);
            }

            string tmpKok = twrp ? "/tmp" : "/data/local/tmp";
            for (int i = 0; i < girdiler.Count; i++)
            {
                var g = girdiler[i];
                WifiIslem(Dil.Cevir("Geri yükleniyor") + " (" + (i + 1) + "/" + girdiler.Count + "): " + Path.GetFileName(g.CihazYolu));
                byte[] yerelVeri;
                try { yerelVeri = File.ReadAllBytes(g.YerelYol); }
                catch (Exception ex) { Log("[WIFI] [HATA] Yerel yedek okunamadı: " + g.YerelYol + " (" + ex.Message + ")"); hatali++; continue; }

                // Mevcut izin/sahiplik/SELinux bağlamını koru
                string uid = "", gid = "", mode = "", ctx = "";
                string meta = WifiRootShell("stat -c %u:%g:%a " + g.CihazYolu + " 2>/dev/null", 6000).Trim();
                var mm = Regex.Match(meta, @"(?:^|\n)(\d+):(\d+):([0-7]{3,4})");
                if (mm.Success)
                {
                    uid = mm.Groups[1].Value;
                    gid = mm.Groups[2].Value;
                    mode = mm.Groups[3].Value;
                }
                string ls = WifiRootShell("ls -lZ " + g.CihazYolu + " 2>/dev/null", 6000);
                var cm = Regex.Match(ls, @"u:object_r:[^\s]+");
                if (cm.Success) ctx = cm.Value;

                string gecici = tmpKok + "/gsmtuner_wifi_" + i + ".bak";
                var push = RunAdbSure(30000, "-s", seri, "push", g.YerelYol, gecici);
                bool pushHata = false;
                foreach (var s in push)
                {
                    string sat = (s ?? "");
                    if (sat.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || sat.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0) pushHata = true;
                }
                string tmpKontrol = WifiRootShell("[ -f " + gecici + " ] && echo VAR || echo YOK", 6000);
                if (pushHata || tmpKontrol.IndexOf("VAR", StringComparison.Ordinal) < 0)
                {
                    Log("[WIFI] [HATA] Geçici dosya cihaza itilemedi: " + g.CihazYolu + " (" + string.Join(" | ", push).Replace("\n", " ") + ")");
                    WifiRootShell("rm -f " + gecici, 6000);
                    hatali++;
                    continue;
                }

                string yaz = WifiRootShell("cat " + gecici + " > " + g.CihazYolu + " 2>&1", 15000);
                if (yaz.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 || yaz.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0 || yaz.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0)
                    Log("[WIFI] [UYARI] Yazma komutu: " + yaz.Trim().Replace("\n", " | "));

                if (uid.Length > 0 && gid.Length > 0)
                {
                    WifiRootShell("chown " + uid + ":" + gid + " " + g.CihazYolu + " 2>&1", 6000);
                    WifiRootShell("chmod " + (mode.Length > 0 ? mode : "600") + " " + g.CihazYolu + " 2>&1", 6000);
                }
                else
                {
                    WifiRootShell("chown wifi:wifi " + g.CihazYolu + " 2>/dev/null || chown 1010:1010 " + g.CihazYolu + " 2>&1", 6000);
                    WifiRootShell("chmod " + (mode.Length > 0 ? mode : "600") + " " + g.CihazYolu + " 2>&1", 6000);
                }
                if (ctx.Length > 0)
                    WifiRootShell("chcon " + ctx + " " + g.CihazYolu + " 2>/dev/null || restorecon " + g.CihazYolu + " 2>/dev/null", 6000);
                else
                    WifiRootShell("restorecon " + g.CihazYolu + " 2>/dev/null", 6000);
                WifiRootShell("sync", 6000);
                WifiRootShell("rm -f " + gecici, 6000);

                // Doğrulama: geri okuyup bayt karşılaştır
                string vhata;
                byte[] geri = WifiDosyaOku(g.CihazYolu, 15000, out vhata);
                if (WifiBaytEsit(geri, yerelVeri))
                {
                    tamam++;
                    string sonMeta = WifiRootShell("stat -c %u:%g:%a " + g.CihazYolu + " 2>/dev/null", 6000).Trim();
                    string ctxNot = "";
                    if (ctx.Length > 0)
                    {
                        string lsSon = WifiRootShell("ls -lZ " + g.CihazYolu + " 2>/dev/null", 6000);
                        if (lsSon.IndexOf(ctx, StringComparison.Ordinal) < 0) ctxNot = " · [UYARI] SELinux bağlamı korunamadı";
                    }
                    Log("[WIFI] [TAMAM] Geri yüklendi ve doğrulandı: " + g.CihazYolu + " (" + geri.Length + " bayt, izin=" + (sonMeta.Length > 0 ? sonMeta : "?") + ")" + ctxNot);
                }
                else
                {
                    hatali++;
                    Log("[WIFI] [HATA] Geri yükleme doğrulanamadı: " + g.CihazYolu + " (okunan " + (geri != null ? geri.Length : 0) + " bayt, beklenen " + yerelVeri.Length + " bayt" + (string.IsNullOrEmpty(vhata) ? "" : " · " + vhata.Trim()) + ")");
                }
            }

            if (!twrp)
            {
                WifiIslem(Dil.Cevir("Wi-Fi açılıyor..."));
                WifiRootShell("svc wifi enable", 10000);
                string wifiOn = "";
                for (int k = 0; k < 8; k++)
                {
                    Thread.Sleep(500);
                    wifiOn = WifiRootShell("settings get global wifi_on", 6000).Trim();
                    if (wifiOn == "1") break;
                }
                Log("[WIFI] Wi-Fi durumu (wifi_on): " + (wifiOn.Length > 0 ? wifiOn : "?"));
            }
            else
            {
                Log("[WIFI] [BILGI] TWRP modunda Wi-Fi servisi çalışmaz; değişiklik sistem yeniden başlatılınca etkili olur.");
            }

            if (hatali == 0 && tamam == girdiler.Count && tamam > 0)
            {
                Log("[WIFI] [TAMAM] Geri yükleme tamamlandı: " + tamam + " dosya doğrulandı.");
                sonMesaj = twrp ? (tamam + " dosya geri yüklendi - sisteme yeniden başlatın.") : (tamam + " dosya geri yüklendi - Wi-Fi yeniden başlatıldı.");
                sonRenk = Tema.Basari;
            }
            else
            {
                Log("[WIFI] Geri yükleme bitti: " + tamam + " tamam, " + hatali + " hata, " + girdiler.Count + " dosya.");
                sonMesaj = tamam + " tamam, " + hatali + " hata - LOG'a bakın.";
                sonRenk = Tema.Hata;
            }
        }
        catch (Exception ex)
        {
            Log("[WIFI] [HATA] Geri yükleme hatası: " + ex.Message);
            sonMesaj = "Geri yükleme hatası - LOG'a bakın.";
            sonRenk = Tema.Hata;
        }
        finally
        {
            string mesaj = sonMesaj;
            Color renk = sonRenk;
            WifiUi(delegate
            {
                wifiCalisiyor = false;
                WifiMesgulAyarla(false);
                if (lblWifiIslem != null) lblWifiIslem.Text = mesaj;
                Toast(mesaj, renk);
            });
        }
    }

    void WifiYenidenBaslat()
    {
        if (!WifiCihazHazir()) return;
        if (wifiCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        if (wifiRootTipi.Length == 0 || wifiSeri != secilen.Serial) WifiRootHazirla();
        if (wifiRootTipi == "twrp") { Toast("TWRP'de Wi-Fi servisi çalışmaz; sisteme yeniden başlatın.", Tema.Uyari); Log("[WIFI] [ATLANDI] TWRP modunda Wi-Fi yeniden başlatma atlandı."); return; }
        if (wifiRootTipi == "yok") { Log("[WIFI] [HATA] Wi-Fi yeniden başlatma için root gerekli."); Toast("Root gerekli - LOG'a bakın.", Tema.Hata); return; }
        if (MessageBox.Show(Dil.Cevir("Wi-Fi kapatılıp yeniden açılacak. Devam edilsin mi?"), Dil.Cevir("Wi-Fi'yi Yeniden Başlat"), MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            WifiIslem(Dil.Cevir("Wi-Fi yeniden başlatılıyor..."));
            WifiRootShell("svc wifi disable", 10000);
            Thread.Sleep(1200);
            WifiRootShell("svc wifi enable", 10000);
            string wifiOn = "";
            for (int k = 0; k < 8; k++)
            {
                Thread.Sleep(500);
                wifiOn = WifiRootShell("settings get global wifi_on", 6000).Trim();
                if (wifiOn == "1") break;
            }
            if (wifiOn == "1")
            {
                Log("[WIFI] [TAMAM] Wi-Fi yeniden başlatıldı (wifi_on=1).");
                if (lblWifiIslem != null) lblWifiIslem.Text = "Wi-Fi yeniden başlatıldı (wifi_on=1)";
                Toast("Wi-Fi yeniden başlatıldı.", Tema.Basari);
            }
            else
            {
                Log("[WIFI] [UYARI] Wi-Fi açma doğrulanamadı (wifi_on=" + (wifiOn.Length > 0 ? wifiOn : "?") + "). Telefonda Wi-Fi'yi elle açın.");
                if (lblWifiIslem != null) lblWifiIslem.Text = "Wi-Fi açma doğrulanamadı - telefonda elle açın";
                Toast("Wi-Fi açma doğrulanamadı - telefonda elle açın.", Tema.Uyari);
            }
        }
        catch (Exception ex)
        {
            Log("[WIFI] [HATA] Wi-Fi yeniden başlatma hatası: " + ex.Message);
            Toast("Wi-Fi yeniden başlatılamadı - LOG'a bakın.", Tema.Hata);
        }
        finally { Cursor = Cursors.Default; }
    }

    void WifiTemizle()
    {
        if (wifiCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        wifiAglar.Clear();
        wifiGorunen.Clear();
        wifiDosyalar.Clear();
        if (lvWifi != null) lvWifi.Items.Clear();
        if (txtWifiAra != null) txtWifiAra.Text = "";
        if (lblWifiSayi != null) lblWifiSayi.Text = "";
        if (lblWifiIslem != null) lblWifiIslem.Text = "Liste temizlendi.";
        if (lblWifiKaynak != null) lblWifiKaynak.Text = "";
        if (secilen != null && lblWifiDurum != null)
            lblWifiDurum.Text = secilen.Serial + " · " + Dil.Cevir("Wi-Fi şifrelerini almak için 'Wi-Fi Şifrelerini Al' düğmesine basın.");
        Log("[WIFI] Liste temizlendi (yedekler silinmedi).");
    }

    void WifiKlasorAc()
    {
        string hedef = Directory.Exists(wifiSonYedek) ? wifiSonYedek : Path.Combine(KOK, "backup", "wifi");
        try
        {
            Directory.CreateDirectory(hedef);
            Process.Start("explorer.exe", "\"" + hedef + "\"");
        }
        catch (Exception ex)
        {
            Toast("Klasör açılamadı: " + ex.Message, Tema.Hata);
        }
    }
}
