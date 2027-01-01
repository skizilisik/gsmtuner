// SPDX-License-Identifier: GPL-3.0-only
// Wi-Fi ADB ekrani: root gerekmeden gelistirici seceneklerini acar, USB'den Wi-Fi'ye
// adb tcpip (5555/8080/ozel port) ile gecirir, Android 11+ kablosuz hata ayiklama
// eslestirme (adb pair) ve baglanti (adb connect) akisini yonetir. Her degisiklik oncesi
// kullanici onayi alinir; [TAMAM] yalnizca cihaz uzerinden dogrulama sonrasi yazilir.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

partial class MainForm
{
    class WifiAdbDurum
    {
        public string Seri = "";
        public string Model = "";
        public string Android = "";
        public string Sdk = "";
        public string Ip = "";
        public string Gelistirici = "";
        public string UsbHata = "";
        public string KablosuzHata = "";
        public string KablosuzDestek = "";
        public string BaglantiTuru = "";
        public string WifiBagli = "";
        public string Hata = "";
    }

    Label lblWifiAdbDurum, lblWifiAdbAyarlar, lblWifiAdbBaglanti, lblWifiAdbIslem;
    ComboBox cbWifiAdbPort;
    TextBox txtWifiAdbAdres, txtWifiAdbEslesme, txtWifiAdbKod, txtWifiAdbHedef;
    Button btnWifiAdbBaslat, btnWifiAdbBaglan, btnWifiAdbBulAdres;
    Button btnWifiAdbEsBul, btnWifiAdbEsles, btnWifiAdbHedefBul, btnWifiAdbHedefBaglan;
    Button btnWifiAdbGelistirici, btnWifiAdbKablosuz, btnWifiAdbKablosuzAyarlar, btnWifiAdbDurumYenile;
    Button btnWifiAdbKes, btnWifiAdbKablosuzKapat, btnWifiAdbGelistiriciAyarlar, btnWifiAdbCihazYenile;
    WifiAdbDurum wifiAdbDurum;
    string wifiAdbSonHedef = "";
    string wifiAdbSonIp = "";
    volatile bool wifiAdbCalisiyor;
    volatile bool wifiAdbSonraYenile;

    // =====================================================================
    //  WI-FI ADB EKRANI
    // =====================================================================
    void KurWifiAdbEkrani()
    {
        var p = ekranlar["wifiadb"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Margin = new Padding(0) };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 116));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        p.Controls.Add(yer);

        // ---- ust durum karti ----
        var ust = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 6), BackColor = Tema.Yuzey };
        var ustYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(14, 5, 12, 4), Margin = new Padding(0) };
        ustYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 18));
        ustYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Wi-Fi ADB ve Geliştirici Seçenekleri"),
            Font = Tema.FontAltBaslik,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 0);
        lblWifiAdbDurum = new Label
        {
            Text = "Cihaz seçilmedi.",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        lblWifiAdbAyarlar = new Label
        {
            Text = "",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        lblWifiAdbBaglanti = new Label
        {
            Text = "",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        lblWifiAdbIslem = new Label
        {
            Text = "Hazır",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            Tag = "alt",
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        };
        ustYer.Controls.Add(lblWifiAdbDurum, 0, 1);
        ustYer.Controls.Add(lblWifiAdbAyarlar, 0, 2);
        ustYer.Controls.Add(lblWifiAdbBaglanti, 0, 3);
        ustYer.Controls.Add(lblWifiAdbIslem, 0, 4);
        ust.Controls.Add(ustYer);
        yer.Controls.Add(ust, 0, 0);

        // ---- iki yontem karti ----
        var orta = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0, 0, 0, 6) };
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        orta.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.Controls.Add(orta, 0, 1);

        // Sol kart: USB -> Wi-Fi (klasik adb tcpip)
        var solKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 4, 0), BackColor = Tema.Yuzey };
        var solYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12, 6, 12, 6), Margin = new Padding(0) };
        solYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        solYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        solYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        solYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        solYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        solYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        solYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("1) USB'den Wi-Fi'ye (root gerekmez)"),
            Font = Tema.FontAltBaslik,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 0);
        solYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Telefon USB ile bağlı ve USB hata ayıklama açık olmalı.\nadbd seçilen portta Wi-Fi üzerinden dinlemeye başlar."),
            Font = Tema.FontKucuk,
            Tag = "alt",
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(0, 2, 0, 0)
        }, 0, 1);

        var solSatir1 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        solSatir1.Controls.Add(new Label { Text = Dil.Cevir("Port:"), AutoSize = true, Font = Tema.FontKucuk, Margin = new Padding(0, 8, 6, 0), BackColor = Color.Transparent });
        cbWifiAdbPort = new ComboBox { Width = 76, DropDownStyle = ComboBoxStyle.DropDown, Font = Tema.FontGovde, Margin = new Padding(0, 3, 8, 0) };
        cbWifiAdbPort.Items.AddRange(new object[] { "5555", "8080", "5556" });
        cbWifiAdbPort.Text = "5555";
        solSatir1.Controls.Add(cbWifiAdbPort);
        btnWifiAdbBaslat = new VurguButon { Text = Dil.Cevir("Wi-Fi ADB'yi Başlat (USB)"), Width = 188, Height = 30, Margin = new Padding(0, 2, 0, 0) };
        btnWifiAdbBaslat.Click += delegate { WifiAdbUsbdenWifiBaslat(); };
        solSatir1.Controls.Add(btnWifiAdbBaslat);
        solYer.Controls.Add(solSatir1, 0, 2);

        var solSatir2 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        solSatir2.Controls.Add(new Label { Text = Dil.Cevir("Adres:"), AutoSize = true, Font = Tema.FontKucuk, Margin = new Padding(0, 8, 6, 0), BackColor = Color.Transparent });
        txtWifiAdbAdres = new IpucuKutusu { Width = 150, Ipucu = Dil.Cevir("IP:port (örn. 192.168.1.27:5555)"), Margin = new Padding(0, 3, 4, 0) };
        solSatir2.Controls.Add(txtWifiAdbAdres);
        btnWifiAdbBulAdres = new IkincilButon { Text = Dil.Cevir("Bul"), Width = 46, Height = 28, Margin = new Padding(0, 2, 4, 0) };
        btnWifiAdbBulAdres.Click += delegate { WifiAdbMdnsBulTikla(false, txtWifiAdbAdres); };
        solSatir2.Controls.Add(btnWifiAdbBulAdres);
        btnWifiAdbBaglan = new IkincilButon { Text = Dil.Cevir("Bağlan"), Width = 82, Height = 28, Margin = new Padding(0, 2, 0, 0) };
        btnWifiAdbBaglan.Click += delegate { WifiAdbBaglanTikla(txtWifiAdbAdres, true); };
        solSatir2.Controls.Add(btnWifiAdbBaglan);
        solYer.Controls.Add(solSatir2, 0, 3);

        solYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Port 5555 veya 8080 olabilir (özel port da yazılabilir).\nKlasik ADB şifreli değildir; güvenilmeyen ağda kullanmayın.\nİş bitince 'Wi-Fi Bağlantısını Kes / USB'ye Dön' deyin."),
            Font = Tema.FontKucuk,
            Tag = "alt",
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(0, 4, 0, 0)
        }, 0, 4);
        solKart.Controls.Add(solYer);
        orta.Controls.Add(solKart, 0, 0);

        // Sag kart: Android 11+ kablosuz hata ayiklama / eslestirme
        var sagKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0), BackColor = Tema.Yuzey };
        var sagYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(12, 6, 12, 6), Margin = new Padding(0) };
        sagYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        sagYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
        sagYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
        sagYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        sagYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        sagYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sagYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("2) Kablosuz Hata Ayıklama (Android 11+)"),
            Font = Tema.FontAltBaslik,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 0);
        sagYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Root gerekmez. Telefonda Geliştirici seçenekleri > Kablosuz hata ayıklama\naçık olmalı; 'Cihazları eşleştir' ekranındaki kodu girin."),
            Font = Tema.FontKucuk,
            Tag = "alt",
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(0, 2, 0, 0)
        }, 0, 1);

        var sagSatir1 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        sagSatir1.Controls.Add(new Label { Text = Dil.Cevir("Eşleştir:"), AutoSize = true, Font = Tema.FontKucuk, Margin = new Padding(0, 8, 4, 0), BackColor = Color.Transparent });
        txtWifiAdbEslesme = new IpucuKutusu { Width = 128, Ipucu = Dil.Cevir("IP:eşleştirme portu"), Margin = new Padding(0, 3, 4, 0) };
        sagSatir1.Controls.Add(txtWifiAdbEslesme);
        btnWifiAdbEsBul = new IkincilButon { Text = Dil.Cevir("Bul"), Width = 42, Height = 28, Margin = new Padding(0, 2, 4, 0) };
        btnWifiAdbEsBul.Click += delegate { WifiAdbEslesmeBulTikla(); };
        sagSatir1.Controls.Add(btnWifiAdbEsBul);
        txtWifiAdbKod = new IpucuKutusu { Width = 52, Ipucu = Dil.Cevir("Kod"), MaxLength = 6, TextAlign = HorizontalAlignment.Center, Margin = new Padding(0, 3, 4, 0) };
        sagSatir1.Controls.Add(txtWifiAdbKod);
        btnWifiAdbEsles = new IkincilButon { Text = Dil.Cevir("Eşleştir"), Width = 76, Height = 28, Margin = new Padding(0, 2, 0, 0) };
        btnWifiAdbEsles.Click += delegate { WifiAdbEslesTikla(); };
        sagSatir1.Controls.Add(btnWifiAdbEsles);
        sagYer.Controls.Add(sagSatir1, 0, 2);

        var sagSatir2 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        sagSatir2.Controls.Add(new Label { Text = Dil.Cevir("Bağlantı:"), AutoSize = true, Font = Tema.FontKucuk, Margin = new Padding(0, 8, 4, 0), BackColor = Color.Transparent });
        txtWifiAdbHedef = new IpucuKutusu { Width = 145, Ipucu = Dil.Cevir("IP:bağlantı portu"), Margin = new Padding(0, 3, 4, 0) };
        sagSatir2.Controls.Add(txtWifiAdbHedef);
        btnWifiAdbHedefBul = new IkincilButon { Text = Dil.Cevir("Bul"), Width = 42, Height = 28, Margin = new Padding(0, 2, 4, 0) };
        btnWifiAdbHedefBul.Click += delegate { WifiAdbMdnsBulTikla(true, txtWifiAdbHedef); };
        sagSatir2.Controls.Add(btnWifiAdbHedefBul);
        btnWifiAdbHedefBaglan = new IkincilButon { Text = Dil.Cevir("Bağlan"), Width = 78, Height = 28, Margin = new Padding(0, 2, 0, 0) };
        btnWifiAdbHedefBaglan.Click += delegate { WifiAdbBaglanTikla(txtWifiAdbHedef, false); };
        sagSatir2.Controls.Add(btnWifiAdbHedefBaglan);
        sagYer.Controls.Add(sagSatir2, 0, 3);

        sagYer.Controls.Add(new Label
        {
            Text = Dil.Cevir("Önce 'Eşleştir', sonra 'Bağlan'. Portlar dinamiktir; 'Bul' mDNS ile bulur.\nKablosuz hata ayıklama ekranı açıkken telefon portunu duyurur."),
            Font = Tema.FontKucuk,
            Tag = "alt",
            Dock = DockStyle.Fill,
            AutoSize = false,
            TextAlign = ContentAlignment.TopLeft,
            Margin = new Padding(0, 4, 0, 0)
        }, 0, 4);
        sagKart.Controls.Add(sagYer);
        orta.Controls.Add(sagKart, 1, 0);

        // ---- alt buton karti ----
        var altKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey };
        var altYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10, 4, 10, 4), Margin = new Padding(0) };
        altYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        altYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        var satir1 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        var satir2 = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };

        btnWifiAdbGelistirici = new VurguButon { Text = Dil.Cevir("Geliştirici Seçeneklerini Aç"), Width = 192, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbGelistirici.Click += delegate { WifiAdbGelistiriciAktifEt(); };
        btnWifiAdbKablosuz = new IkincilButon { Text = Dil.Cevir("Kablosuz Hata Ayıklamayı Aç"), Width = 196, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbKablosuz.Click += delegate { WifiAdbKablosuzAktifEt(); };
        btnWifiAdbKablosuzAyarlar = new IkincilButon { Text = Dil.Cevir("Kablosuz Hata Ayıklama Ayarları"), Width = 204, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbKablosuzAyarlar.Click += delegate { WifiAdbKablosuzAyarlariAc(); };
        btnWifiAdbDurumYenile = new IkincilButon { Text = Dil.Cevir("Durumu Yenile"), Width = 112, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbDurumYenile.Click += delegate { WifiAdbDurumTazeleBaslat(); };
        satir1.Controls.Add(btnWifiAdbGelistirici);
        satir1.Controls.Add(btnWifiAdbKablosuz);
        satir1.Controls.Add(btnWifiAdbKablosuzAyarlar);
        satir1.Controls.Add(btnWifiAdbDurumYenile);

        btnWifiAdbKes = new IkincilButon { Text = Dil.Cevir("Wi-Fi Bağlantısını Kes / USB'ye Dön"), Width = 236, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbKes.Click += delegate { WifiAdbKes(); };
        btnWifiAdbKablosuzKapat = new IkincilButon { Text = Dil.Cevir("Kablosuz Hata Ayıklamayı Kapat"), Width = 196, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbKablosuzKapat.Click += delegate { WifiAdbKablosuzKapat(); };
        btnWifiAdbGelistiriciAyarlar = new IkincilButon { Text = Dil.Cevir("Geliştirici Seçenekleri Ayarları"), Width = 192, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbGelistiriciAyarlar.Click += delegate { WifiAdbGelistiriciAyarlariAc(); };
        btnWifiAdbCihazYenile = new IkincilButon { Text = Dil.Cevir("ADB Cihazlarını Yenile"), Width = 150, Height = 30, Margin = new Padding(0, 2, 8, 0) };
        btnWifiAdbCihazYenile.Click += delegate { WifiAdbCihazlariYenile(); };
        satir2.Controls.Add(btnWifiAdbKes);
        satir2.Controls.Add(btnWifiAdbKablosuzKapat);
        satir2.Controls.Add(btnWifiAdbGelistiriciAyarlar);
        satir2.Controls.Add(btnWifiAdbCihazYenile);

        altYer.Controls.Add(satir1, 0, 0);
        altYer.Controls.Add(satir2, 0, 1);
        altKart.Controls.Add(altYer);
        yer.Controls.Add(altKart, 0, 2);
    }

    // ------------------------- yardimcilar -------------------------
    void WifiAdbUi(Action a)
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

    void WifiAdbIslem(string metin)
    {
        WifiAdbUi(delegate { if (lblWifiAdbIslem != null) lblWifiAdbIslem.Text = metin; });
    }

    void WifiAdbMesgulAyarla(bool mesgul)
    {
        var butonlar = new Button[]
        {
            btnWifiAdbBaslat, btnWifiAdbBaglan, btnWifiAdbBulAdres,
            btnWifiAdbEsBul, btnWifiAdbEsles, btnWifiAdbHedefBul, btnWifiAdbHedefBaglan,
            btnWifiAdbGelistirici, btnWifiAdbKablosuz, btnWifiAdbKablosuzAyarlar, btnWifiAdbDurumYenile,
            btnWifiAdbKes, btnWifiAdbKablosuzKapat, btnWifiAdbGelistiriciAyarlar, btnWifiAdbCihazYenile
        };
        foreach (var b in butonlar) if (b != null) b.Enabled = !mesgul;
        if (cbWifiAdbPort != null) cbWifiAdbPort.Enabled = !mesgul;
        if (cbCihaz != null) cbCihaz.Enabled = !mesgul;
        if (btnYenile != null) btnYenile.Enabled = !mesgul;
    }

    bool WifiAdbCihazHazir()
    {
        if (secilen == null)
        {
            Toast(Dil.Cevir("Önce cihaz seçin."), Tema.Uyari);
            Log("[WIFIADB] [UYARI] Cihaz seçilmedi.");
            return false;
        }
        if (string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
        {
            Toast(Dil.Cevir("Cihaz yetkisiz: telefonda USB hata ayıklama iznini onaylayın."), Tema.Uyari);
            Log("[WIFIADB] [UYARI] Cihaz yetkisiz: " + secilen.Serial);
            return false;
        }
        return true;
    }

    bool WifiAdbMesgulMu()
    {
        if (!wifiAdbCalisiyor) return false;
        Toast(Dil.Cevir("İşlem sürüyor; önce bitmesini bekleyin."), Tema.Uyari);
        return true;
    }

    string WifiAdbSatirlariBirlestir(IEnumerable<string> satirlar)
    {
        var sb = new StringBuilder();
        if (satirlar != null)
        {
            foreach (string s in satirlar)
            {
                string t = (s ?? "").Trim();
                if (t.Length == 0) continue;
                if (sb.Length > 0) sb.Append(" | ");
                sb.Append(t);
            }
        }
        return sb.ToString();
    }

    string WifiAdbKomut(int zamanAsimiMs, params string[] args)
    {
        return WifiAdbSatirlariBirlestir(RunAdbSure(zamanAsimiMs, args));
    }

    // Satir yapisi korunmasi gereken cikislar icin (ornek: adb mdns services).
    string WifiAdbKomutSatir(int zamanAsimiMs, params string[] args)
    {
        return string.Join("\n", RunAdbSure(zamanAsimiMs, args));
    }

    string WifiAdbKabukTek(string seri, string komut, int zamanAsimiMs)
    {
        return WifiAdbSatirlariBirlestir(RunAdbSure(zamanAsimiMs, "-s", seri, "shell", komut));
    }

    string WifiAdbCihazDurumu(string hedef)
    {
        var r = RunAdbSure(7000, "devices");
        return WifiAdb.CihazDurumuBul(string.Join("\n", r), hedef);
    }

    // device olana kadar bekler; yetkisizdeDur true ise unauthorized gorunce hemen doner.
    string WifiAdbBaglantiBekle(string hedef, int toplamMs, bool yetkisizdeDur)
    {
        int gecen = 0;
        string son = "";
        while (gecen <= toplamMs)
        {
            son = WifiAdbCihazDurumu(hedef);
            if (son == "device") return son;
            if (yetkisizdeDur && son == "unauthorized") return son;
            Thread.Sleep(700);
            gecen += 700;
        }
        return son;
    }

    string WifiAdbIpOkuInternal(string seri)
    {
        if (string.IsNullOrEmpty(seri)) return "";
        string[] komutlar = new string[]
        {
            "ip -f inet addr show wlan0 2>/dev/null",
            "ip addr show wlan0 2>/dev/null",
            "ip -f inet addr show 2>/dev/null",
            "ifconfig wlan0 2>/dev/null"
        };
        foreach (string komut in komutlar)
        {
            string c = string.Join("\n", RunAdbSure(7000, "-s", seri, "shell", komut));
            string ip = WifiAdb.IpCikar(c);
            if (ip.Length > 0) return ip;
        }
        return "";
    }

    string WifiAdbAyarOkuInternal(string seri, string anahtar)
    {
        string c = string.Join("\n", RunAdbSure(9000, "-s", seri, "shell", "settings get global " + anahtar));
        return WifiAdb.AyarDegeri(c);
    }

    // Cihaz ayarina dokunan her islemden once mevcut degerler PC'ye yedeklenir.
    void WifiAdbYedekYaz(string seri, string islem, string icerik)
    {
        try
        {
            string s = string.IsNullOrEmpty(seri) ? "cihaz" : Regex.Replace(seri, "[^A-Za-z0-9_-]+", "_");
            string klasor = Path.Combine(KOK, "backup", "wifiadb");
            Directory.CreateDirectory(klasor);
            string zaman = DateTime.Now.ToString("yyyyMMdd_HHmmss", CultureInfo.InvariantCulture);
            string dosya = Path.Combine(klasor, s + "_" + zaman + ".txt");
            int i = 1;
            while (File.Exists(dosya))
                dosya = Path.Combine(klasor, s + "_" + zaman + "_" + (i++).ToString(CultureInfo.InvariantCulture) + ".txt");
            var sb = new StringBuilder();
            sb.AppendLine("# GSMTuner Wi-Fi ADB ayar yedegi (degisiklik oncesi)");
            sb.AppendLine("# cihaz: " + seri);
            sb.AppendLine("# islem: " + islem);
            sb.AppendLine("# tarih: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            sb.AppendLine(icerik ?? "");
            File.WriteAllText(dosya, sb.ToString(), new UTF8Encoding(false));
            Log("[WIFIADB] Değişiklik öncesi ayar yedeği: " + dosya);
        }
        catch (Exception ex)
        {
            Log("[WIFIADB] [UYARI] Ayar yedeği yazılamadı: " + ex.Message);
        }
    }

    string WifiAdbAyarEtiket(string deger)
    {
        if (deger == "1") return "Açık";
        if (deger == "0") return "Kapalı";
        if (deger == "null") return "Kapalı (tanımsız)";
        if (string.IsNullOrEmpty(deger)) return "okunamadı";
        return deger;
    }

    // Ortak arka plan islem calistirici. ardindanDurumTazele: islem bitince durum yeniden okunur.
    void WifiAdbCalistir(string islemMetni, Action isGovdesi, bool ardindanDurumTazele)
    {
        if (WifiAdbMesgulMu()) return;
        wifiAdbCalisiyor = true;
        wifiAdbSonraYenile = false;
        WifiAdbMesgulAyarla(true);
        WifiAdbIslem(islemMetni);
        var th = new Thread(delegate()
        {
            try
            {
                isGovdesi();
            }
            catch (Exception ex)
            {
                Log("[WIFIADB] [HATA] Beklenmeyen hata: " + ex.Message);
                WifiAdbUi(delegate { Toast("Wi-Fi ADB hatası - LOG'a bakın.", Tema.Hata); });
            }
            finally
            {
                wifiAdbCalisiyor = false;
                bool yenile = wifiAdbSonraYenile;
                wifiAdbSonraYenile = false;
                WifiAdbUi(delegate
                {
                    WifiAdbMesgulAyarla(false);
                    if (yenile)
                    {
                        CihazlariYenile();
                        WifiAdbDurumYaz();
                    }
                    else
                    {
                        WifiAdbDurumYaz();
                        if (ardindanDurumTazele && secilen != null && !wifiAdbCalisiyor
                            && !string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
                            WifiAdbDurumTazeleBaslat();
                    }
                    if (lblWifiAdbIslem != null && !wifiAdbCalisiyor) lblWifiAdbIslem.Text = "Hazır";
                });
            }
        });
        th.IsBackground = true;
        th.Start();
    }

    // ------------------------- durum okuma / yazma -------------------------
    WifiAdbDurum WifiAdbDurumOkuInternal(string seri)
    {
        var d = new WifiAdbDurum();
        d.Seri = seri ?? "";
        if (d.Seri.Length == 0) return d;
        string h;
        int p;
        d.BaglantiTuru = WifiAdb.HedefAyristir(d.Seri, out h, out p) ? "Wi-Fi" : "USB";
        string cmd = "echo @GSM_M; getprop ro.product.model; echo @GSM_R; getprop ro.build.version.release; echo @GSM_S; getprop ro.build.version.sdk; " +
                     "echo @GSM_G; settings get global development_settings_enabled; echo @GSM_U; settings get global adb_enabled; " +
                     "echo @GSM_W; settings get global adb_wifi_enabled; echo @GSM_I; ip addr show wlan0 2>/dev/null; " +
                     "echo @GSM_K; cmd adb is-wifi-supported 2>/dev/null; echo @GSM_SON";
        var r = RunAdbSure(14000, "-s", d.Seri, "shell", cmd);
        string cikti = string.Join("\n", r);
        if (cikti.IndexOf("@GSM_M", StringComparison.Ordinal) < 0)
        {
            d.Hata = WifiAdbSatirlariBirlestir(r);
            if (d.Hata.Length == 0) d.Hata = "cihaz yanıt vermedi (yetkisiz/çevrimdışı olabilir)";
            return d;
        }
        d.Model = WifiAdb.IlkDeger(WifiAdb.Alan(cikti, "@GSM_M", "@GSM_R"));
        d.Android = WifiAdb.IlkDeger(WifiAdb.Alan(cikti, "@GSM_R", "@GSM_S"));
        d.Sdk = WifiAdb.IlkDeger(WifiAdb.Alan(cikti, "@GSM_S", "@GSM_G"));
        d.Gelistirici = WifiAdb.AyarDegeri(WifiAdb.Alan(cikti, "@GSM_G", "@GSM_U"));
        d.UsbHata = WifiAdb.AyarDegeri(WifiAdb.Alan(cikti, "@GSM_U", "@GSM_W"));
        d.KablosuzHata = WifiAdb.AyarDegeri(WifiAdb.Alan(cikti, "@GSM_W", "@GSM_I"));
        d.Ip = WifiAdb.IpCikar(WifiAdb.Alan(cikti, "@GSM_I", "@GSM_K"));
        d.KablosuzDestek = WifiAdb.IlkDeger(WifiAdb.Alan(cikti, "@GSM_K", "@GSM_SON")).ToLowerInvariant();
        if (d.KablosuzDestek != "true") d.KablosuzDestek = "false";
        if (d.Ip.Length == 0 && d.BaglantiTuru == "Wi-Fi") d.Ip = h;

        var devSatirlari = RunAdbSure(7000, "devices");
        foreach (var c in WifiAdb.CihazlariAyristir(string.Join("\n", devSatirlari)))
        {
            if (c.Host.Length == 0) continue;
            bool ayni = (d.Ip.Length > 0 && string.Equals(c.Host, d.Ip, StringComparison.OrdinalIgnoreCase))
                || string.Equals(c.Seri, d.Seri, StringComparison.OrdinalIgnoreCase);
            if (!ayni) continue;
            if (d.WifiBagli.Length == 0 || string.Equals(c.Seri, d.Seri, StringComparison.OrdinalIgnoreCase))
                d.WifiBagli = c.Seri + " (" + c.Durum + ")";
        }
        return d;
    }

    void WifiAdbDurumOkuThread(bool logla)
    {
        string seri = secilen != null ? secilen.Serial : "";
        WifiAdbDurum d = WifiAdbDurumOkuInternal(seri);
        wifiAdbDurum = d;
        if (logla)
        {
            if (d.Hata.Length > 0)
                Log("[WIFIADB] [UYARI] Durum okunamadı (" + seri + "): " + d.Hata);
            else
                Log("[WIFIADB] Durum: " + d.Model + " · Android " + d.Android + " (SDK " + d.Sdk + ") · Wi-Fi IP " + (d.Ip.Length > 0 ? d.Ip : "-")
                    + " · Geliştirici=" + WifiAdb.AyarGoster(d.Gelistirici) + " · USB ADB=" + WifiAdb.AyarGoster(d.UsbHata)
                    + " · Kablosuz ADB=" + WifiAdb.AyarGoster(d.KablosuzHata) + " · Bağlantı=" + d.BaglantiTuru
                    + (d.WifiBagli.Length > 0 ? " · Wi-Fi bağlantısı=" + d.WifiBagli : ""));
        }
        WifiAdbUi(delegate { WifiAdbDurumYaz(); });
    }

    void WifiAdbDurumTazeleBaslat()
    {
        if (lblWifiAdbDurum == null) return;
        if (secilen == null)
        {
            WifiAdbDurumYaz();
            return;
        }
        if (string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
        {
            WifiAdbDurumYaz();
            return;
        }
        if (WifiAdbMesgulMu()) return;
        WifiAdbCalistir(Dil.Cevir("Durum okunuyor..."), delegate { WifiAdbDurumOkuThread(true); }, false);
    }

    void WifiAdbDurumYaz()
    {
        if (lblWifiAdbDurum == null) return;
        if (secilen == null)
        {
            lblWifiAdbDurum.Text = Dil.Cevir("Cihaz seçilmedi - üstten cihaz seçin.");
            lblWifiAdbAyarlar.Text = "";
            lblWifiAdbBaglanti.Text = "";
            return;
        }
        if (string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
        {
            lblWifiAdbDurum.Text = secilen.Serial + " · YETKİSİZ - telefonda USB hata ayıklama iznini onaylayın.";
            lblWifiAdbAyarlar.Text = "Ayarlar okunamıyor (cihaz yetkisiz).";
            lblWifiAdbBaglanti.Text = "Bağlantı: USB (yetkisiz)";
            return;
        }
        if (wifiAdbDurum == null || wifiAdbDurum.Seri != secilen.Serial)
        {
            lblWifiAdbDurum.Text = secilen.Serial + " · durum okunuyor...";
            lblWifiAdbAyarlar.Text = "Geliştirici seçenekleri: - · USB hata ayıklama: - · Kablosuz hata ayıklama: -";
            string h;
            int p;
            string tur = WifiAdb.HedefAyristir(secilen.Serial, out h, out p) ? "Wi-Fi" : "USB";
            lblWifiAdbBaglanti.Text = "ADB bağlantısı: " + tur + " · Wi-Fi ADB: - · Wi-Fi IP: - · Root gerekmez";
            return;
        }
        WifiAdbDurum d = wifiAdbDurum;
        if (d.Hata.Length > 0)
        {
            lblWifiAdbDurum.Text = secilen.Serial + " · durum okunamadı: " + d.Hata;
            lblWifiAdbAyarlar.Text = "";
            lblWifiAdbBaglanti.Text = "";
            return;
        }
        string model = d.Model.Length > 0 ? d.Model : "-";
        string android = d.Android.Length > 0 ? d.Android : "-";
        string sdk = d.Sdk.Length > 0 ? d.Sdk : "-";
        lblWifiAdbDurum.Text = model + " · Android " + android + " (SDK " + sdk + ") · Wi-Fi IP: " + (d.Ip.Length > 0 ? d.Ip : "-") + " · Root gerekmez";
        lblWifiAdbAyarlar.Text = "Geliştirici seçenekleri: " + WifiAdbAyarEtiket(d.Gelistirici)
            + " · USB hata ayıklama: " + WifiAdbAyarEtiket(d.UsbHata)
            + " · Kablosuz hata ayıklama: " + WifiAdbAyarEtiket(d.KablosuzHata)
            + " · Destek: " + (d.KablosuzDestek == "true" ? "var" : "yok");
        string wifiAdbMetin = d.WifiBagli.Length > 0 ? d.WifiBagli : "yok";
        lblWifiAdbBaglanti.Text = "ADB bağlantısı: " + d.BaglantiTuru + " · Wi-Fi ADB: " + wifiAdbMetin + " · Wi-Fi IP: " + (d.Ip.Length > 0 ? d.Ip : "-");
    }

    void WifiAdbEkranGuncelle()
    {
        if (lblWifiAdbDurum == null) return;
        WifiAdbDurumYaz();
        if (secilen != null && !wifiAdbCalisiyor
            && !string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
            WifiAdbDurumTazeleBaslat();
    }

    // CihazSecildi() icinden cagrilir.
    void WifiAdbCihazDegisti()
    {
        wifiAdbDurum = null;
        if (aktifEkran != "wifiadb" || lblWifiAdbDurum == null) return;
        WifiAdbDurumYaz();
        if (!wifiAdbCalisiyor && secilen != null
            && !string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
            WifiAdbDurumTazeleBaslat();
    }

    // ------------------------- mDNS -------------------------
    string WifiAdbTercihIp()
    {
        if (secilen != null)
        {
            string h;
            int p;
            if (WifiAdb.HedefAyristir(secilen.Serial, out h, out p)) return h;
            if (wifiAdbDurum != null && wifiAdbDurum.Seri == secilen.Serial && wifiAdbDurum.Ip.Length > 0)
                return wifiAdbDurum.Ip;
        }
        if (wifiAdbSonIp.Length > 0) return wifiAdbSonIp;
        return "";
    }

    void WifiAdbEslesmeBulTikla()
    {
        string tercih = WifiAdbTercihIp();
        WifiAdbCalistir(Dil.Cevir("mDNS taranıyor..."), delegate
        {
            WifiAdbMdnsBulThread(new string[] { "_adb-tls-pairing._tcp" }, tercih, txtWifiAdbEslesme, "eşleştirme");
        }, false);
    }

    void WifiAdbMdnsBulTikla(bool kablosuzHedef, TextBox kutu)
    {
        string tercih = WifiAdbTercihIp();
        string[] hizmetler = kablosuzHedef
            ? new string[] { "_adb-tls-connect._tcp", "_adb._tcp" }
            : new string[] { "_adb._tcp", "_adb-tls-connect._tcp" };
        string etiket = kablosuzHedef ? "kablosuz hata ayıklama bağlantısı" : "klasik ADB";
        WifiAdbCalistir(Dil.Cevir("mDNS taranıyor..."), delegate
        {
            WifiAdbMdnsBulThread(hizmetler, tercih, kutu, etiket);
        }, false);
    }

    void WifiAdbMdnsBulThread(string[] hizmetler, string tercihIp, TextBox kutu, string etiket)
    {
        string cikti = WifiAdbKomutSatir(8000, "mdns", "services");
        string hedef, hizmet, ad;
        if (WifiAdb.MdnsBul(cikti, hizmetler, tercihIp, out hedef, out hizmet, out ad))
        {
            WifiAdbUi(delegate { if (kutu != null && !kutu.IsDisposed) kutu.Text = hedef; });
            Log("[WIFIADB] [TAMAM] mDNS " + etiket + ": " + hedef + " (" + hizmet + (ad.Length > 0 ? ", " + ad : "") + ")");
            WifiAdbUi(delegate { Toast("mDNS ile bulundu: " + hedef, Tema.Basari); });
        }
        else
        {
            Log("[WIFIADB] [UYARI] mDNS " + etiket + " servisi bulunamadı. Telefondaki ekranda yazan IP:port'u elle girin (router istemci izolasyonu/mDNS engeli olabilir).");
            WifiAdbUi(delegate { Toast("mDNS servisi bulunamadı - adresi elle girin.", Tema.Uyari); });
        }
    }

    // ------------------------- USB -> Wi-Fi (adb tcpip) -------------------------
    void WifiAdbUsbdenWifiBaslat()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        string h;
        int p;
        if (WifiAdb.HedefAyristir(secilen.Serial, out h, out p))
        {
            Log("[WIFIADB] [UYARI] Seçili cihaz zaten Wi-Fi (" + secilen.Serial + "). Bu yöntem için USB ile bağlı cihazı seçin; mevcut Wi-Fi bağlantısı için 'Bağlan' alanını kullanın.");
            Toast("USB ile bağlı cihazı seçin (seçili cihaz Wi-Fi).", Tema.Uyari);
            return;
        }
        string portMetin = cbWifiAdbPort != null ? (cbWifiAdbPort.Text ?? "") : "";
        int port;
        if (!WifiAdb.PortGecerli(portMetin, out port))
        {
            Log("[WIFIADB] [HATA] Geçersiz port: '" + portMetin.Trim() + "'. 1024-65535 arası olmalı (5037 PC adb sunucu portu olamaz).");
            Toast("Geçersiz port (1024-65535, 5037 hariç).", Tema.Hata);
            return;
        }
        string seri = secilen.Serial;
        if (MessageBox.Show("Telefon Wi-Fi ADB moduna alınacak (port: " + port + ").\n\nBu modda bağlantı şifreli değildir; aynı Wi-Fi ağındaki cihazlar erişebilir. İş bitince 'Wi-Fi Bağlantısını Kes / USB'ye Dön' ile kapatın.\n\nDevam edilsin mi?",
            "Wi-Fi ADB Başlat", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            Log("[WIFIADB] [IPTAL] Wi-Fi ADB başlatma kullanıcı tarafından iptal edildi.");
            return;
        }
        WifiAdbCalistir("Wi-Fi ADB başlatılıyor (port " + port + ")...", delegate { WifiAdbUsbdenWifiThread(seri, port); }, true);
    }

    void WifiAdbUsbdenWifiThread(string seri, int port)
    {
        string ip = WifiAdbIpOkuInternal(seri);
        if (ip.Length == 0)
        {
            Log("[WIFIADB] [HATA] Telefonun Wi-Fi IP'si alınamadı (Wi-Fi bağlı değil olabilir).");
            WifiAdbUi(delegate { Toast("Telefonun Wi-Fi IP'si alınamadı.", Tema.Hata); });
            return;
        }
        string eskiPort = WifiAdbKabukTek(seri, "getprop service.adb.tcp.port", 7000);
        WifiAdbYedekYaz(seri, "adb tcpip " + port, "wifi_ip=" + ip + "\nservice.adb.tcp.port=" + (eskiPort.Length > 0 ? eskiPort : "(boş)"));
        string portMetin = port.ToString(CultureInfo.InvariantCulture);
        string cikti = WifiAdbKomut(20000, "-s", seri, "tcpip", portMetin);
        Log("[WIFIADB] adb -s " + seri + " tcpip " + port + " -> " + (cikti.Length > 0 ? cikti : "(çıktı yok)"));
        if (!WifiAdb.TcpipBasarili(cikti))
        {
            Log("[WIFIADB] [HATA] adb tcpip başarısız. USB bağlantısı ve hata ayıklama izni açık mı?");
            WifiAdbUi(delegate { Toast("adb tcpip başarısız - LOG'a bakın.", Tema.Hata); });
            return;
        }
        string hedef = ip + ":" + portMetin;
        Log("[WIFIADB] [TAMAM] adbd TCP moduna alındı (port " + port + "); Wi-Fi bağlantısı deneniyor: " + hedef);
        WifiAdbUi(delegate { if (txtWifiAdbAdres != null && !txtWifiAdbAdres.IsDisposed) txtWifiAdbAdres.Text = hedef; });
        Thread.Sleep(1400);
        bool ok = WifiAdbBaglanVeDogrula(hedef, ip, 3, 5000);
        if (!ok)
        {
            Log("[WIFIADB] [UYARI] Wi-Fi ADB bağlantısı kurulamadı. Telefon ile PC aynı Wi-Fi ağında mı? Güvenlik duvarı " + port + " portunu engelliyor olabilir. USB kablosu takılıysa 'Bağlan' ile elle deneyin.");
        }
    }

    // ------------------------- eslestirme / baglanti -------------------------
    void WifiAdbEslesTikla()
    {
        if (WifiAdbMesgulMu()) return;
        string hedefMetin = txtWifiAdbEslesme != null ? (txtWifiAdbEslesme.Text ?? "").Trim() : "";
        string kod = txtWifiAdbKod != null ? (txtWifiAdbKod.Text ?? "").Trim() : "";
        string host;
        int port;
        if (!WifiAdb.HedefAyristir(hedefMetin, out host, out port))
        {
            Log("[WIFIADB] [HATA] Geçersiz eşleştirme adresi: '" + hedefMetin + "'. Örnek: 192.168.1.27:41234");
            Toast("Eşleştirme adresi geçersiz (IP:port).", Tema.Hata);
            return;
        }
        if (!Regex.IsMatch(kod, "^\\d{6}$"))
        {
            Log("[WIFIADB] [HATA] Eşleştirme kodu 6 haneli olmalı.");
            Toast("6 haneli eşleştirme kodunu girin.", Tema.Hata);
            return;
        }
        string hedef = WifiAdb.HedefBirlestir(host, port);
        WifiAdbCalistir("Eşleştiriliyor: " + hedef + " ...", delegate { WifiAdbEslesThread(hedef, host, kod); }, false);
    }

    void WifiAdbEslesThread(string hedef, string host, string kod)
    {
        string cikti = WifiAdbKomut(30000, "pair", hedef, kod);
        Log("[WIFIADB] adb pair " + hedef + " ****** -> " + (cikti.Length > 0 ? cikti : "(çıktı yok)"));
        if (!WifiAdb.PairBasarili(cikti))
        {
            Log("[WIFIADB] [HATA] Eşleştirme başarısız. Kod yanlış veya süresi dolmuş olabilir; telefonda 'Cihazları eşleştir' ekranından yeni kod alın.");
            WifiAdbUi(delegate { Toast("Eşleştirme başarısız - LOG'a bakın.", Tema.Hata); });
            return;
        }
        Log("[WIFIADB] [TAMAM] Eşleştirme doğrulandı: " + hedef);
        WifiAdbUi(delegate { Toast("Eşleştirildi; bağlantı adresi aranıyor...", Tema.Basari); });

        string tercihIp = host;
        if (tercihIp.Length == 0 && wifiAdbDurum != null) tercihIp = wifiAdbDurum.Ip;
        if (tercihIp.Length == 0) tercihIp = wifiAdbSonIp;
        string[] hizmetler = new string[] { "_adb-tls-connect._tcp", "_adb._tcp" };
        string baglantiHedef = "", hizmet = "", ad = "";
        bool bulundu = false;
        for (int i = 0; i < 4 && !bulundu; i++)
        {
            if (i > 0) Thread.Sleep(900);
            string mdns = WifiAdbKomutSatir(8000, "mdns", "services");
            if (WifiAdb.MdnsBul(mdns, hizmetler, tercihIp, out baglantiHedef, out hizmet, out ad))
                bulundu = true;
        }
        if (!bulundu)
        {
            Log("[WIFIADB] [UYARI] Eşleştirme tamam ama bağlantı portu mDNS ile bulunamadı. Telefondaki Kablosuz hata ayıklama ekranındaki IP:port'u 'Bağlantı' alanına yazıp Bağlan'a basın.");
            WifiAdbUi(delegate { Toast("Eşleştirildi; bağlantı portunu elle girin.", Tema.Uyari); });
            return;
        }
        WifiAdbUi(delegate { if (txtWifiAdbHedef != null && !txtWifiAdbHedef.IsDisposed) txtWifiAdbHedef.Text = baglantiHedef; });
        Log("[WIFIADB] [TAMAM] mDNS bağlantı adresi: " + baglantiHedef + " (" + hizmet + (ad.Length > 0 ? ", " + ad : "") + ")");
        string bh;
        int bp;
        if (WifiAdb.HedefAyristir(baglantiHedef, out bh, out bp))
            WifiAdbBaglanVeDogrula(baglantiHedef, bh, 1, 6000);
    }

    void WifiAdbBaglanTikla(TextBox kaynak, bool klasikMi)
    {
        if (WifiAdbMesgulMu()) return;
        string metin = kaynak != null ? (kaynak.Text ?? "").Trim() : "";
        if (klasikMi && metin.Length > 0 && metin.IndexOf(':') < 0 && WifiAdb.Ipv4Mu(metin))
        {
            string portMetin = cbWifiAdbPort != null ? (cbWifiAdbPort.Text ?? "").Trim() : "";
            int varsayilanPort;
            if (WifiAdb.PortGecerli(portMetin, out varsayilanPort))
                metin = metin + ":" + varsayilanPort.ToString(CultureInfo.InvariantCulture);
        }
        string host;
        int port;
        if (!WifiAdb.HedefAyristir(metin, out host, out port))
        {
            Log("[WIFIADB] [HATA] Geçersiz adres: '" + metin + "'. Örnek: 192.168.1.27:5555");
            Toast("Geçersiz adres. IP:port girin.", Tema.Hata);
            return;
        }
        string hedef = WifiAdb.HedefBirlestir(host, port);
        WifiAdbCalistir("Bağlanıyor: " + hedef + " ...", delegate { WifiAdbBaglanVeDogrula(hedef, host, 1, 6000); }, false);
    }

    // adb connect dener; yalnizca adb devices 'device' gorurse [TAMAM] yazar.
    bool WifiAdbBaglanVeDogrula(string hedef, string host, int denemeSayisi, int bekleMs)
    {
        string sonCikti = "";
        for (int i = 0; i < denemeSayisi; i++)
        {
            sonCikti = WifiAdbKomut(20000, "connect", hedef);
            Log("[WIFIADB] adb connect " + hedef + " -> " + (sonCikti.Length > 0 ? sonCikti : "(çıktı yok)"));
            string durum = WifiAdbBaglantiBekle(hedef, bekleMs, true);
            if (durum == "unauthorized")
            {
                Log("[WIFIADB] [UYARI] " + hedef + " yetkisiz; telefonda ADB izin penceresi onaylanıyor...");
                WifiAdbUi(delegate { Toast("Telefonda ADB iznini onaylayın...", Tema.Uyari); });
                durum = WifiAdbBaglantiBekle(hedef, 12000, false);
            }
            if (durum == "device")
            {
                wifiAdbSonHedef = hedef;
                wifiAdbSonIp = host;
                wifiAdbSonraYenile = true;
                Log("[WIFIADB] [TAMAM] Wi-Fi ADB bağlantısı doğrulandı: " + hedef + " (device)");
                WifiAdbUi(delegate { Toast("Wi-Fi ADB bağlandı: " + hedef, Tema.Basari); });
                return true;
            }
            if (durum == "unauthorized")
            {
                Log("[WIFIADB] [UYARI] " + hedef + " bağlandı ama yetkisiz (unauthorized). Telefondaki ADB izin penceresini onaylayın.");
                WifiAdbUi(delegate { Toast("Bağlandı ama yetkisiz - telefonda onaylayın.", Tema.Uyari); });
                return false;
            }
            if (i + 1 < denemeSayisi) Thread.Sleep(1500);
        }
        string ek = "";
        if (sonCikti.IndexOf("authenticate", StringComparison.OrdinalIgnoreCase) >= 0)
            ek = " (TLS eşleştirmesi gerekli: önce 'Eşleştir')";
        Log("[WIFIADB] [HATA] Wi-Fi ADB bağlantısı kurulamadı: " + hedef + ek + " · son çıktı: " + (sonCikti.Length > 0 ? sonCikti : "(yok)"));
        WifiAdbUi(delegate { Toast("Bağlantı kurulamadı - LOG'a bakın.", Tema.Hata); });
        return false;
    }

    // ------------------------- gelistirici secenekleri / kablosuz hata ayiklama -------------------------
    void WifiAdbGelistiriciAktifEt()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        if (MessageBox.Show("Geliştirici seçenekleri ve USB hata ayıklama açılacak.\n\nMevcut değerler LOG'a yazılacak. Devam edilsin mi?",
            "Geliştirici Seçenekleri", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log("[WIFIADB] [IPTAL] Geliştirici seçenekleri açma kullanıcı tarafından iptal edildi.");
            return;
        }
        string seri = secilen.Serial;
        WifiAdbCalistir("Geliştirici seçenekleri açılıyor...", delegate { WifiAdbGelistiriciThread(seri); }, true);
    }

    void WifiAdbGelistiriciThread(string seri)
    {
        string eskiDev = WifiAdbAyarOkuInternal(seri, "development_settings_enabled");
        string eskiAdb = WifiAdbAyarOkuInternal(seri, "adb_enabled");
        Log("[WIFIADB] Önce: development_settings_enabled=" + WifiAdb.AyarGoster(eskiDev) + ", adb_enabled=" + WifiAdb.AyarGoster(eskiAdb));
        WifiAdbYedekYaz(seri, "gelistirici secenekleri ac", "development_settings_enabled=" + eskiDev + "\nadb_enabled=" + eskiAdb);
        string c1 = WifiAdbKomut(12000, "-s", seri, "shell", "settings put global development_settings_enabled 1");
        if (c1.Length > 0) Log("[WIFIADB] development_settings_enabled put -> " + c1);
        string c2 = WifiAdbKomut(12000, "-s", seri, "shell", "settings put global adb_enabled 1");
        if (c2.Length > 0) Log("[WIFIADB] adb_enabled put -> " + c2);
        Thread.Sleep(500);
        string yeniDev = WifiAdbAyarOkuInternal(seri, "development_settings_enabled");
        string yeniAdb = WifiAdbAyarOkuInternal(seri, "adb_enabled");
        if (yeniDev == "1" && yeniAdb == "1")
        {
            Log("[WIFIADB] [TAMAM] Doğrulandı: development_settings_enabled=1, adb_enabled=1 (root gerekmedi).");
            WifiAdbUi(delegate { Toast("Geliştirici seçenekleri ve USB hata ayıklama açık.", Tema.Basari); });
            return;
        }
        Log("[WIFIADB] [HATA] Ayarlar doğrulanamadı: development_settings_enabled=" + WifiAdb.AyarGoster(yeniDev)
            + ", adb_enabled=" + WifiAdb.AyarGoster(yeniAdb));
        string aciklama;
        bool acildi = WifiAdbAyarlarAcInternal(seri, false, out aciklama);
        if (acildi)
            Log("[WIFIADB] [UYARI] ADB shell ayar yazamadı; Ayarlar ekranı açıldı (" + aciklama + "). Geliştirici seçeneklerini ve USB hata ayıklamayı elle açın.");
        else
            Log("[WIFIADB] [HATA] Ayarlar ekranı da açılamadı: " + aciklama);
        WifiAdbUi(delegate { Toast("Otomatik açılamadı - telefonda elle açın.", Tema.Uyari); });
    }

    void WifiAdbKablosuzAktifEt()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        if (MessageBox.Show("Kablosuz hata ayıklama açılacak (Android 11+).\n\nGeliştirici seçenekleri de açılacak. Telefonun ekranı açık olmalı; ilk kez bu Wi-Fi ağı için 'Bu ağda kablosuz hata ayıklamaya izin ver' onayı istenebilir.\n\nDevam edilsin mi?",
            "Kablosuz Hata Ayıklama", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log("[WIFIADB] [IPTAL] Kablosuz hata ayıklama açma kullanıcı tarafından iptal edildi.");
            return;
        }
        string seri = secilen.Serial;
        WifiAdbCalistir("Kablosuz hata ayıklama açılıyor...", delegate { WifiAdbKablosuzThread(seri); }, true);
    }

    void WifiAdbKablosuzThread(string seri)
    {
        string sdkMetin = WifiAdbKabukTek(seri, "getprop ro.build.version.sdk", 7000);
        int sdk = 0;
        Match sdkM = Regex.Match(sdkMetin, "\\d+");
        if (sdkM.Success) int.TryParse(sdkM.Value, out sdk);
        if (sdk > 0 && sdk < 30)
        {
            Log("[WIFIADB] [HATA] Kablosuz hata ayıklama Android 11+ (SDK 30+) gerektirir; cihaz SDK " + sdk + ". Klasik USB → Wi-Fi yöntemini kullanın.");
            WifiAdbUi(delegate { Toast("Bu cihaz kablosuz hata ayıklamayı desteklemiyor (Android 11+ gerekir).", Tema.Hata); });
            return;
        }
        string ip = WifiAdbIpOkuInternal(seri);
        if (ip.Length == 0)
        {
            Log("[WIFIADB] [HATA] Wi-Fi bağlı değil veya IP alınamadı; kablosuz hata ayıklama açılamaz.");
            WifiAdbUi(delegate { Toast("Wi-Fi bağlı değil - kablosuz hata ayıklama açılamadı.", Tema.Hata); });
            return;
        }
        string eskiDev = WifiAdbAyarOkuInternal(seri, "development_settings_enabled");
        string eskiAdb = WifiAdbAyarOkuInternal(seri, "adb_enabled");
        string eskiWifi = WifiAdbAyarOkuInternal(seri, "adb_wifi_enabled");
        Log("[WIFIADB] Önce: development_settings_enabled=" + WifiAdb.AyarGoster(eskiDev) + ", adb_enabled=" + WifiAdb.AyarGoster(eskiAdb)
            + ", adb_wifi_enabled=" + WifiAdb.AyarGoster(eskiWifi));
        WifiAdbYedekYaz(seri, "kablosuz hata ayiklama ac", "development_settings_enabled=" + eskiDev + "\nadb_enabled=" + eskiAdb + "\nadb_wifi_enabled=" + eskiWifi);
        WifiAdbKomut(12000, "-s", seri, "shell", "settings put global development_settings_enabled 1");
        WifiAdbKomut(12000, "-s", seri, "shell", "settings put global adb_enabled 1");
        string c = WifiAdbKomut(12000, "-s", seri, "shell", "settings put global adb_wifi_enabled 1");
        if (c.Length > 0) Log("[WIFIADB] adb_wifi_enabled put -> " + c);
        string deger = "";
        bool onayBeklendi = false;
        for (int i = 0; i < 25; i++)
        {
            Thread.Sleep(800);
            deger = WifiAdbAyarOkuInternal(seri, "adb_wifi_enabled");
            if (deger == "1") break;
            if (!onayBeklendi)
            {
                onayBeklendi = true;
                Log("[WIFIADB] Telefonda Wi-Fi ağı onayı bekleniyor olabilir; ekrandaki onayı kabul edin...");
                WifiAdbUi(delegate { Toast("Telefonda Wi-Fi ağı onayını kabul edin...", Tema.Uyari); });
            }
        }
        if (deger == "1")
        {
            Log("[WIFIADB] [TAMAM] Doğrulandı: adb_wifi_enabled=1 (kablosuz hata ayıklama açık, IP " + ip + ").");
            WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama açık. 'Kablosuz Hata Ayıklama Ayarları' ile eşleştirin.", Tema.Basari); });
        }
        else
        {
            Log("[WIFIADB] [UYARI] adb_wifi_enabled=1 doğrulanamadı (son değer: " + WifiAdb.AyarGoster(deger) + "). Telefon ekranındaki ağ onayını verin veya Kablosuz Hata Ayıklama Ayarları ekranından elle açın.");
            WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama açılamadı - telefon ekranındaki onayı kontrol edin.", Tema.Uyari); });
        }
    }

    void WifiAdbKablosuzKapat()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        if (MessageBox.Show("Kablosuz hata ayıklama kapatılacak.\n\nWi-Fi üzerinden TLS'li ADB bağlantısı varsa kapanır; USB bağlantısı etkilenmez. Devam edilsin mi?",
            "Kablosuz Hata Ayıklamayı Kapat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log("[WIFIADB] [IPTAL] Kablosuz hata ayıklamayı kapatma kullanıcı tarafından iptal edildi.");
            return;
        }
        string seri = secilen.Serial;
        WifiAdbCalistir("Kablosuz hata ayıklama kapatılıyor...", delegate { WifiAdbKablosuzKapatThread(seri); }, true);
    }

    void WifiAdbKablosuzKapatThread(string seri)
    {
        string eski = WifiAdbAyarOkuInternal(seri, "adb_wifi_enabled");
        Log("[WIFIADB] Önce: adb_wifi_enabled=" + WifiAdb.AyarGoster(eski));
        WifiAdbYedekYaz(seri, "kablosuz hata ayiklama kapat", "adb_wifi_enabled=" + eski);
        string c = WifiAdbKomut(12000, "-s", seri, "shell", "settings put global adb_wifi_enabled 0");
        if (c.Length > 0) Log("[WIFIADB] adb_wifi_enabled=0 -> " + c);
        Thread.Sleep(900);
        string yeni = WifiAdbAyarOkuInternal(seri, "adb_wifi_enabled");
        if (yeni == "0")
        {
            Log("[WIFIADB] [TAMAM] Doğrulandı: adb_wifi_enabled=0 (kablosuz hata ayıklama kapalı).");
            WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama kapatıldı.", Tema.Basari); });
            return;
        }
        string h;
        int p;
        if (WifiAdb.HedefAyristir(seri, out h, out p))
        {
            Thread.Sleep(700);
            string durum = WifiAdbCihazDurumu(seri);
            if (durum.Length == 0 || durum == "offline")
            {
                wifiAdbSonraYenile = true;
                Log("[WIFIADB] [TAMAM] Kablosuz hata ayıklama kapatıldı; TLS bağlantısı sonlandı (" + seri + " artık ADB listesinde değil).");
                WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama kapatıldı.", Tema.Basari); });
                return;
            }
        }
        Log("[WIFIADB] [HATA] Kablosuz hata ayıklama kapatılamadı/doğrulanamadı (adb_wifi_enabled=" + WifiAdb.AyarGoster(yeni) + ").");
        WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama kapatılamadı - LOG'a bakın.", Tema.Hata); });
    }

    // ------------------------- baglanti kesme / USB'ye donme -------------------------
    void WifiAdbKes()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        var hedefler = WifiAdbKesilecekleriBul();
        if (hedefler.Count == 0)
        {
            Log("[WIFIADB] [ATLANDI] Wi-Fi ADB bağlantısı bulunamadı.");
            Toast("Wi-Fi ADB bağlantısı yok.", Tema.Uyari);
            return;
        }
        string liste = string.Join("\n", hedefler.ToArray());
        if (MessageBox.Show("Wi-Fi ADB bağlantısı kapatılacak:\n\n" + liste + "\n\nKlasik ADB bağlantısı ise adbd USB moduna döndürülecek; TLS bağlantısı kesilecek. Devam edilsin mi?",
            "Wi-Fi Bağlantısını Kes", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
        {
            Log("[WIFIADB] [IPTAL] Wi-Fi bağlantısını kesme kullanıcı tarafından iptal edildi.");
            return;
        }
        WifiAdbCalistir("Wi-Fi ADB bağlantısı kesiliyor...", delegate { WifiAdbKesThread(hedefler); }, false);
    }

    List<string> WifiAdbKesilecekleriBul()
    {
        var hedefler = new List<string>();
        string ip = "";
        string h;
        int p;
        if (secilen != null && WifiAdb.HedefAyristir(secilen.Serial, out h, out p)) ip = h;
        if (ip.Length == 0 && wifiAdbDurum != null && wifiAdbDurum.Ip.Length > 0) ip = wifiAdbDurum.Ip;
        if (ip.Length == 0 && secilen != null)
        {
            string okunan = WifiAdbIpOkuInternal(secilen.Serial);
            if (okunan.Length > 0) ip = okunan;
        }
        var r = RunAdbSure(7000, "devices");
        foreach (var c in WifiAdb.CihazlariAyristir(string.Join("\n", r)))
        {
            if (c.Host.Length == 0) continue;
            if (ip.Length > 0 && string.Equals(c.Host, ip, StringComparison.OrdinalIgnoreCase))
            {
                if (!hedefler.Contains(c.Seri)) hedefler.Add(c.Seri);
            }
        }
        if (secilen != null && WifiAdb.HedefAyristir(secilen.Serial, out h, out p))
        {
            if (!hedefler.Contains(secilen.Serial)) hedefler.Add(secilen.Serial);
        }
        return hedefler;
    }

    void WifiAdbKesThread(List<string> hedefler)
    {
        wifiAdbSonHedef = "";
        int basarili = 0;
        foreach (string hedef in hedefler)
        {
            string c1 = WifiAdbKomut(12000, "-s", hedef, "usb");
            if (c1.Length > 0) Log("[WIFIADB] adb -s " + hedef + " usb -> " + c1);
            if (!WifiAdb.UsbBasarili(c1))
                Log("[WIFIADB] USB modu komutu yanıt vermedi (TLS bağlantısı olabilir): " + (c1.Length > 0 ? c1 : "(çıktı yok)"));
            string c2 = WifiAdbKomut(12000, "disconnect", hedef);
            if (c2.Length > 0) Log("[WIFIADB] adb disconnect " + hedef + " -> " + c2);
            Thread.Sleep(700);
            string durum = "";
            for (int i = 0; i < 5; i++)
            {
                durum = WifiAdbCihazDurumu(hedef);
                if (durum.Length == 0) break;
                Thread.Sleep(500);
            }
            if (durum.Length == 0)
            {
                basarili++;
                Log("[WIFIADB] [TAMAM] Wi-Fi ADB bağlantısı kesildi: " + hedef + " (adb devices listesinde yok)");
            }
            else
            {
                Log("[WIFIADB] [UYARI] " + hedef + " hâlâ ADB listesinde (" + durum + "); Wi-Fi bağlantısını elle kapatın veya cihazı USB'ye alın.");
            }
            string hedefKopya = hedef;
            WifiAdbUi(delegate
            {
                if (txtWifiAdbAdres != null && txtWifiAdbAdres.Text == hedefKopya) txtWifiAdbAdres.Text = "";
                if (txtWifiAdbHedef != null && txtWifiAdbHedef.Text == hedefKopya) txtWifiAdbHedef.Text = "";
            });
        }
        if (basarili > 0)
        {
            wifiAdbSonraYenile = true;
            if (basarili == hedefler.Count)
                Log("[WIFIADB] [TAMAM] Tüm Wi-Fi ADB bağlantıları kapatıldı: " + basarili + "/" + hedefler.Count);
            else
                Log("[WIFIADB] [UYARI] Wi-Fi ADB bağlantılarının " + basarili + "/" + hedefler.Count + " tanesi kapatılabildi.");
            WifiAdbUi(delegate { Toast("Wi-Fi ADB bağlantısı kapatıldı.", Tema.Basari); });
        }
        else
        {
            Log("[WIFIADB] [HATA] Wi-Fi ADB bağlantısı kapatılamadı.");
            WifiAdbUi(delegate { Toast("Wi-Fi ADB bağlantısı kapatılamadı - LOG'a bakın.", Tema.Hata); });
        }
    }

    // ------------------------- ayarlar ekrani acma -------------------------
    bool WifiAdbAyarlarAcInternal(string seri, bool kablosuz, out string aciklama)
    {
        aciklama = "";
        if (kablosuz)
        {
            string c1 = WifiAdbKomut(10000, "-s", seri, "shell", "am start -n com.android.settings/.SubSettings -e :settings:show_fragment com.android.settings.development.WirelessDebuggingFragment");
            if (WifiAdb.AmStartBasarili(c1))
            {
                Thread.Sleep(700);
                if (WifiAdbOnPlanSettings(seri))
                {
                    aciklama = "kablosuz hata ayıklama ayarları (" + WifiAdbSatirlariBirlestir(new string[] { c1 }) + ")";
                    return true;
                }
            }
            string c2 = WifiAdbKomut(10000, "-s", seri, "shell", "am start -a android.settings.APPLICATION_DEVELOPMENT_SETTINGS");
            if (WifiAdb.AmStartBasarili(c2))
            {
                Thread.Sleep(700);
                if (WifiAdbOnPlanSettings(seri))
                {
                    aciklama = "geliştirici seçenekleri; 'Kablosuz hata ayıklama' bölümüne gidin";
                    return true;
                }
                aciklama = "geliştirici seçenekleri başlatma komutu gönderildi ama ön plan doğrulanamadı (ekran kilitli olabilir)";
                return false;
            }
            aciklama = "am start başarısız: " + WifiAdbSatirlariBirlestir(new string[] { c1, c2 });
            return false;
        }
        string c = WifiAdbKomut(10000, "-s", seri, "shell", "am start -a android.settings.APPLICATION_DEVELOPMENT_SETTINGS");
        if (WifiAdb.AmStartBasarili(c))
        {
            Thread.Sleep(700);
            if (WifiAdbOnPlanSettings(seri))
            {
                aciklama = "geliştirici seçenekleri";
                return true;
            }
            aciklama = "geliştirici seçenekleri başlatma komutu gönderildi ama ön plan doğrulanamadı (ekran kilitli olabilir)";
            return false;
        }
        aciklama = "am start başarısız: " + (c.Length > 0 ? c : "(çıktı yok)");
        return false;
    }

    bool WifiAdbOnPlanSettings(string seri)
    {
        string r = WifiAdbKomut(7000, "-s", seri, "shell", "dumpsys activity activities 2>/dev/null | grep -E 'mResumedActivity|topResumedActivity'");
        return r.IndexOf("com.android.settings", StringComparison.OrdinalIgnoreCase) >= 0;
    }

    void WifiAdbKablosuzAyarlariAc()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        string seri = secilen.Serial;
        WifiAdbCalistir("Kablosuz hata ayıklama ayarları açılıyor...", delegate
        {
            string aciklama;
            bool ok = WifiAdbAyarlarAcInternal(seri, true, out aciklama);
            if (ok)
            {
                Log("[WIFIADB] [TAMAM] Telefonda açıldı: " + aciklama);
                WifiAdbUi(delegate { Toast("Kablosuz hata ayıklama ayarları açıldı.", Tema.Basari); });
            }
            else
            {
                Log("[WIFIADB] [HATA] Kablosuz hata ayıklama ayarları açılamadı: " + aciklama);
                WifiAdbUi(delegate { Toast("Ayarlar ekranı açılamadı - LOG'a bakın.", Tema.Hata); });
            }
        }, false);
    }

    void WifiAdbGelistiriciAyarlariAc()
    {
        if (!WifiAdbCihazHazir()) return;
        if (WifiAdbMesgulMu()) return;
        string seri = secilen.Serial;
        WifiAdbCalistir("Geliştirici seçenekleri açılıyor...", delegate
        {
            string aciklama;
            bool ok = WifiAdbAyarlarAcInternal(seri, false, out aciklama);
            if (ok)
            {
                Log("[WIFIADB] [TAMAM] Telefonda açıldı: " + aciklama);
                WifiAdbUi(delegate { Toast("Geliştirici seçenekleri açıldı.", Tema.Basari); });
            }
            else
            {
                Log("[WIFIADB] [HATA] Geliştirici seçenekleri açılamadı: " + aciklama);
                WifiAdbUi(delegate { Toast("Ayarlar ekranı açılamadı - LOG'a bakın.", Tema.Hata); });
            }
        }, false);
    }

    void WifiAdbCihazlariYenile()
    {
        if (WifiAdbMesgulMu()) return;
        CihazlariYenile();
        WifiAdbDurumYaz();
        if (secilen != null && !wifiAdbCalisiyor
            && !string.Equals(secilen.AdbDurum, "unauthorized", StringComparison.OrdinalIgnoreCase))
            WifiAdbDurumTazeleBaslat();
    }
}
