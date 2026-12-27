// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;
using System.Web.Script.Serialization;

// Komut paleti girdisi
class Komut
{
    public string Ad;
    public Action Islem;
    public Komut(string ad, Action islem) { Ad = ad; Islem = islem; }
    public override string ToString() { return Ad; }
}

// Geri yukleme listesi girdisi (APK + istege bagli veri yedegi)
class YedekGirdi
{
    public string Uygulama;
    public string Apks;
    public string Veri;
    public DateTime Tarih;
}

// Guncelleme kontrolu girdisi
class GuncellemeGirdi
{
    public string Dosya;
    public string Ad;
    public string Yerel;
    public string Uzak;
    public string Durum;
    public string Indir;
    public bool Guncelle;
}

// Root yoneticisi surumu (KernelSU / Magisk / APatch / KernelSU Next)
class RootSurum
{
    public string Proje;
    public string Depo;
    public string Etiket;
    public DateTime Tarih;
    public string ApkAd;
    public string ApkUrl;
}

// Telefonda yapilan islem kaydi (geri alma icin onceki durum saklanir)
class IslemKaydi
{
    public string Zaman;
    public string Cihaz;
    public string Baslik;
    public string Tur;
    public string Onceki;
    public string Sonraki;
    public string Durum;
}

// Recovery (TWRP) gorseli girdisi
class RecoveryGirdi
{
    public string Dosya;
    public string Surum;
    public string Kaynak;
    public long Boyut;
    public string Durum;
    public string IndirUrl;
    public string YerelYol;
    public string Kod;
}

// GSMTuner 1.1 - yeni arayuz (MainForm'un partial parcasi)
partial class MainForm
{
    // ---- 1.1 arayuz alanlari ----
    ListView lvPaketler;
    ImageList paketIkonlari;
    Dictionary<string, int> ikonOnbellek = new Dictionary<string, int>();
    Panel pnlIcerik;
    Dictionary<string, Panel> ekranlar = new Dictionary<string, Panel>();
    List<MenuButon> menuButonlari = new List<MenuButon>();
    string aktifEkran = "paketler";
    Label lblEkranBaslik;
    ComboBox cbProfil;
    Rozet rozetCihaz;
    Label lblCihazKartModel, lblCihazKartAlt, lblCihazKartPazar, lblCihazKartRom, lblCihazKartPil;
    PilKontrol pilCihaz;
    Button btnYansit;
    FlowLayoutPanel pnlCihazKartlari;
    TableLayoutPanel panoTablo;
    Dictionary<string, Label> panoAlanlari = new Dictionary<string, Label>();
    Label lblRiskSeviye;
    Panel pnlToast;
    Label lblToast;
    Timer toastTimer;
    IpucuKutusu txtAra11;
    string cipGrup = "tumu";
    bool cipDegisen, cipRiskli, cipKaldirilan;
    bool dolduruyor;
    bool temaIsleniyor;
    int siralaKolon = -1;
    bool siralaArtan = true;
    List<Cip> cipler = new List<Cip>();
    Button btnProfilKaydet, btnProfilYukle, btnProfilSil;
    RadioButton rbAcik, rbKoyu;
    List<Komut> komutlar;
    SplitContainer bolPaket;
    Button btnTema;
    Form gomuluApp; string gomuluAppSeri;
    Form gomuluHesap; string gomuluHesapSeri;
    TableLayoutPanel sagYerlesim;
    string bootMarka = "";
    Label lblBootModel, lblBootDurum, lblBootOem;
    TextBox txtBootAdimlar;
    string apkBekleyen = "";
    Label lblApkBekleyen;
    Button btnApkSec, btnApkTemizle;
    Panel pnlUygulamaGom;
    KartPanel apkKarti;
    string duzenlenenApk = "";
    string sonDuzenlemeKlasoru = "";
    string sonUretilenApk = "";
    Label lblDuzenlenenApk;
    TextBox txtApkRapor;
    ListView lvKutu;
    Label lblKutuYol;
    ProgressBar pbKutu;
    Label lblKutuIslem;
    Button btnKutuUygula;
    CheckBox cbTumCihazlarKutu;
    ListView lvBolumler;
    Label lblBolumCihaz, lblBolumIslem;
    ProgressBar pbBolum;
    bool bolumIslemSuruyor;
    Dictionary<string, long> bolumBoyutlari = new Dictionary<string, long>();
    TextBox txtKomut, txtTerminalCikti, txtLogcatFiltre;
    CheckBox cbTerminalTum;
    Process logcatProcess;
    Button btnLogcatAkis;
    Timer logcatTimer;
    Queue<string> logcatKuyruk = new Queue<string>();
    object logcatKilit = new object();
    ListView lvDosyalar;
    TextBox txtDosyaYol;
    string dosyaYol = "/sdcard";
    ListView lvYedekler;
    Label lblYedekOzet;
    ListView lvIslemler;
    KartPanel hizliBildirim;
    Label lblHizliBildirim;
    IslemKaydi hizliSonKayit;
    ListView lvRoot;
    ListView lvRootProjeler;
    string seciliRootProje = "";
    string kuruluRootProje = "";
    string kuruluRootSurum = "";
    Label lblRootCihaz;
    List<RootSurum> rootSurumler = new List<RootSurum>();
    static string[,] rootProjeler = {
        { "Magisk", "topjohnwu/Magisk" },
        { "KernelSU", "tiann/KernelSU" },
        { "KernelSU Next", "KernelSU-Next/KernelSU-Next" },
        { "APatch", "bmax121/APatch" }
    };
    SplitContainer bolKutu;
    TextBox txtKutuBilgi;
    Dictionary<string, string> kutuBilgiOnbellek = new Dictionary<string, string>();
    Dictionary<string, Image> kutuIkonOnbellek = new Dictionary<string, Image>();
    PictureBox pbKutuIkon;
    ListView lvRecovery;
    Label lblRecModel, lblRecDurum, lblRecPart;
    List<RecoveryGirdi> recoveryler = new List<RecoveryGirdi>();
    string odinOnbellek;
    Dictionary<string, string> modelKodOnbellek;
    Dictionary<string, string> fabrikaModelOnbellek = new Dictionary<string, string>();
    Dictionary<string, string> modelAdOnbellek = new Dictionary<string, string>();
    Dictionary<string, string> modelAdTablosu;
    Dictionary<string, bool> rootOnbellek = new Dictionary<string, bool>();
    List<string> sonCihazSerileri = new List<string>();
    string sonSecilenSeri = "";
    bool comboGuncelleniyor;
    bool paketYukleniyor;
    bool appopsDenendi;
    CheckBox cbTumYerel;
    bool sonTaramaOnline;

    // Paket adi -> GitHub deposu (bilinen root/KSU ekosistemi uygulamalari)
    static Dictionary<string, string> repoEsleme = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
        { "me.weishu.kernelsu", "tiann/KernelSU" },
        { "com.rifsxd.ksunext", "KernelSU-Next/KernelSU-Next" },
        { "com.topjohnwu.magisk", "topjohnwu/Magisk" },
        { "me.bmax.apatch", "bmax121/APatch" },
        { "moe.shizuku.privileged.api", "RikkaApps/Shizuku" },
        { "org.lsposed.manager", "LSPosed/LSPosed" },
        { "io.github.muntashirakon.AppManager", "MuntashirAkon/AppManager" },
        { "com.aistra.hail", "aistra0528/Hail" },
        { "com.aurora.store", "AuroraOSS/AuroraStore" },
        { "com.termux", "termux/termux-app" },
        { "org.fdroid.fdroid", "f-droid/fdroidclient" },
        { "io.github.vvb2060.mahoshojo", "vvb2060/MaMo" }
    };

    // DEX icinde gecen ama uygulamanin kendi deposu olmayan yaygin kutuphaneler
    static HashSet<string> yokSayRepo = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
    {
        "google/gson", "square/okhttp", "square/retrofit", "facebook/fresco", "google/guava",
        "bumptech/glide", "airbnb/lottie-android", "material-components/material-components-android",
        "google/ExoPlayer", "androidx/androidx", "JetBrains/kotlin", "ReactiveX/RxJava",
        "greenrobot/EventBus", "coil-kt/coil", "google/tink", "apache/commons-lang",
        "facebook/react-native", "google/webrtc", "danikula/AndroidVideoCache", "yalantis/ucrop"
    };

    // =====================================================================
    //  ANA YERLESIM
    // =====================================================================
    void KurArayuz11()
    {
        SuspendLayout();
        Controls.Clear();
        Text = Surum.Etiket;
        Font = Tema.FontGovde;
        BackColor = Tema.Zemin;
        ForeColor = Tema.Metin;
        MinimumSize = new Size(1024, 640);
        Size = new Size(1300, 820);
        KeyPreview = true;

        durum = new StatusStrip();
        durumLabel = new ToolStripStatusLabel("Hazır");
        durum.Items.Add(durumLabel);

        var kok = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, BackColor = Color.Transparent };
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 236));
        kok.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        kok.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        Controls.Add(kok);
        Controls.Add(durum);

        // ---------- sol menu ----------
        var sol = new Panel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Tag = "yuzey" };
        kok.Controls.Add(sol, 0, 0);

        var solY = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4, Padding = new Padding(10, 12, 10, 10) };
        solY.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        solY.RowStyles.Add(new RowStyle(SizeType.Absolute, 126));
        solY.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        solY.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        sol.Controls.Add(solY);

        var logo = new Panel { Dock = DockStyle.Fill };
        logo.Controls.Add(new Label { Text = "GSMTuner", Font = new Font("Segoe UI", 15f, FontStyle.Bold), AutoSize = true, Location = new Point(4, 6) });
        logo.Controls.Add(new Label { Text = Surum.Tam, Font = Tema.FontKucuk, AutoSize = true, Location = new Point(112, 19), ForeColor = Tema.Vurgu });
        solY.Controls.Add(logo, 0, 0);

        var kart = new CihazKartPanel { Dock = DockStyle.Fill, Margin = new Padding(2, 4, 2, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "BAĞLI CİHAZ", Font = new Font("Segoe UI", 7.5f, FontStyle.Bold), AutoSize = true, Location = new Point(12, 10), ForeColor = Tema.AltMetin, Tag = "alt" });
        lblCihazKartPil = new Label { Text = "", Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, Width = 58, Height = 16, Location = new Point(136, 9), TextAlign = ContentAlignment.MiddleRight, Tag = "risk" };
        pilCihaz = new PilKontrol { Location = new Point(108, 11) };
        lblCihazKartModel = new Label { Text = "-", Font = Tema.FontAltBaslik, AutoSize = false, Width = 196, Height = 20, Location = new Point(12, 30), AutoEllipsis = true };
        lblCihazKartPazar = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = false, Width = 196, Height = 16, Location = new Point(12, 50), AutoEllipsis = true };
        lblCihazKartAlt = new Label { Text = "cihaz yok", Font = Tema.FontKucuk, AutoSize = false, Width = 196, Height = 16, Location = new Point(12, 68), AutoEllipsis = true, Tag = "alt" };
        rozetCihaz = new Rozet { Location = new Point(12, 88) };
        lblCihazKartRom = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = false, Width = 132, Height = 16, Location = new Point(66, 91), AutoEllipsis = true, ForeColor = Tema.Uyari };
        rozetCihaz.Ayarla("YOK", Tema.AltMetin);
        kart.Controls.Add(lblCihazKartModel);
        kart.Controls.Add(lblCihazKartPazar);
        kart.Controls.Add(lblCihazKartAlt);
        kart.Controls.Add(lblCihazKartRom);
        kart.Controls.Add(lblCihazKartPil);
        kart.Controls.Add(pilCihaz);
        kart.Controls.Add(rozetCihaz);
        solY.Controls.Add(kart, 0, 1);

        var menu = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.TopDown,
            WrapContents = false,
            AutoScroll = true,
            TabStop = true,
            Padding = new Padding(0, 6, 0, 0)
        };
        // Ok tuşları / PageUp-PageDown ile kaydırma (mouse tekerleği AutoScroll ile zaten çalışır)
        menu.KeyDown += delegate(object s, KeyEventArgs e)
        {
            int simdiki = -menu.AutoScrollPosition.Y;
            int adim = 40;
            if (e.KeyCode == Keys.Down) simdiki += adim;
            else if (e.KeyCode == Keys.Up) simdiki = Math.Max(0, simdiki - adim);
            else if (e.KeyCode == Keys.PageDown) simdiki += menu.Height - 60;
            else if (e.KeyCode == Keys.PageUp) simdiki = Math.Max(0, simdiki - (menu.Height - 60));
            else return;
            menu.AutoScrollPosition = new Point(0, simdiki);
            e.SuppressKeyPress = true;
        };
        solY.Controls.Add(menu, 0, 2);
        MenuEkle(menu, "cihazlar", "Cihazlar");
        MenuEkle(menu, "paketler", "Paketler");
        MenuEkle(menu, "araclar", "Araçlar");
        MenuEkle(menu, "twrp", "TWRP");
        MenuEkle(menu, "romadbfix", "ROM ADB No-Auth");
        MenuEkle(menu, "twrpkimlik", "Cihaz Kimliği Değiştir");
        MenuEkle(menu, "uygulamalar", "Uygulamalar (APK)");
        MenuEkle(menu, "apkduzenle", "APK Düzenle");
        MenuEkle(menu, "apkkutusu", "APK Kutusu");
        MenuEkle(menu, "recovery", "Recovery Yükle");
        MenuEkle(menu, "odin", "Download Modu (Odin)");
        MenuEkle(menu, "bootloader", "Bootloader");
        MenuEkle(menu, "bolumler", "Bölümler");
        MenuEkle(menu, "terminal", "Terminal / Logcat");
        MenuEkle(menu, "dosyalar", "Dosya Gezgini");
        MenuEkle(menu, "rootaraclari", "Root Araçları");
        MenuEkle(menu, "yedekler", "Yedek Yönetimi");
        MenuEkle(menu, "islemler", "İşlem Geçmişi");
        MenuEkle(menu, "moduller", "Modüller");
        MenuEkle(menu, "performans", "Performans");
        MenuEkle(menu, "hesaplar", "Hesaplar");
        MenuEkle(menu, "ayarlar", "Ayarlar");

        btnTema = new IkincilButon { Text = Tema.Koyu ? "Açık tema" : "Koyu tema", Dock = DockStyle.Fill, Margin = new Padding(2, 10, 2, 0) };
        btnTema.Click += delegate { TemaDegistir(!Tema.Koyu); };
        solY.Controls.Add(btnTema, 0, 3);

        // ---------- sag icerik ----------
        var sag = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 5, Padding = new Padding(14, 10, 14, 8), BackColor = Color.Transparent };
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 54));
        sag.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        sag.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        kok.Controls.Add(sag, 1, 0);
        sagYerlesim = sag;

        // ust bar
        var ust = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 1, Margin = new Padding(0) };
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 400));
        ust.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 96));
        lblEkranBaslik = new Label { Text = "Paketler", Font = Tema.FontBaslik, AutoSize = true, Anchor = AnchorStyles.Left, Margin = new Padding(0) };
        cbCihaz = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(6, 8, 6, 8) };
        cbCihaz.SelectedIndexChanged += delegate { CihazSecildi(); };
        cbCihaz.DropDown += delegate { CihazlariHizliKontrol(); };
        btnYenile = new IkincilButon { Text = "Yenile", Dock = DockStyle.Fill, Margin = new Padding(4, 8, 0, 8) };
        btnYenile.Click += delegate { CihazlariYenile(); };
        ust.Controls.Add(lblEkranBaslik, 0, 0);
        ust.Controls.Add(cbCihaz, 1, 0);
        ust.Controls.Add(btnYenile, 2, 0);
        sag.Controls.Add(ust, 0, 0);

        // icerik alani
        pnlIcerik = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        sag.Controls.Add(pnlIcerik, 0, 1);

        ekranlar["paketler"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["cihazlar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["araclar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["ayarlar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["uygulamalar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["hesaplar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["apkduzenle"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["apkkutusu"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["bolumler"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["terminal"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["dosyalar"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["rootaraclari"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["yedekler"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["islemler"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["moduller"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["performans"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["odin"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["recovery"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["bootloader"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["twrp"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["romadbfix"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        ekranlar["twrpkimlik"] = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        foreach (var p in ekranlar.Values) pnlIcerik.Controls.Add(p);

        // eylem cubugu
        var eylem = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 6) };
        btnUygula = new VurguButon { Text = "Uygula", Width = 130 };
        btnUygula.Click += delegate { Uygula(); };
        btnReklam = new IkincilButon { Text = "Tüm reklamları kapat", Width = 170 };
        btnReklam.Click += delegate { TumReklamlar(); };
        var btnKomut = new IkincilButon { Text = "Komutlar (Ctrl+K)", Width = 150 };
        btnKomut.Click += delegate { KomutPaletiAc(); };
        eylem.Controls.Add(btnUygula);
        eylem.Controls.Add(btnReklam);
        eylem.Controls.Add(btnKomut);
        sag.Controls.Add(eylem, 0, 2);

        // uyari seridi
        lblUyari = new Label
        {
            Dock = DockStyle.Fill,
            Font = Tema.FontKucuk,
            Padding = new Padding(10, 8, 10, 6),
            AutoSize = false,
            Tag = "uyari",
            BackColor = Tema.Koyu ? Color.FromArgb(54, 45, 18) : Color.FromArgb(255, 250, 230),
            ForeColor = Tema.Koyu ? Color.FromArgb(255, 210, 120) : Color.FromArgb(140, 40, 20)
        };
        sag.Controls.Add(lblUyari, 0, 3);

        // log paneli
        var logPanel = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, BackColor = Tema.Yuzey2, Tag = "yuzey2" };
        logPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        logPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var logUst = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(4, 2, 0, 0) };
        logUst.Controls.Add(new Label { Text = "LOG", Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = true, Margin = new Padding(6, 7, 10, 0), ForeColor = Tema.AltMetin, Tag = "alt" });
        var btnLogTemizle = new IkincilButon { Text = "Temizle", Width = 66, Height = 24, Margin = new Padding(2, 4, 2, 0) };
        btnLogTemizle.Click += delegate { txtLog.Clear(); };
        var btnLogKopyala = new IkincilButon { Text = "Kopyala", Width = 66, Height = 24, Margin = new Padding(2, 4, 2, 0) };
        btnLogKopyala.Click += delegate
        {
            try { if (txtLog.TextLength > 0) { Clipboard.SetText(txtLog.Text); Toast("Log kopyalandı.", Tema.Basari); } }
            catch { }
        };
        logUst.Controls.Add(btnLogTemizle);
        logUst.Controls.Add(btnLogKopyala);
        txtLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None };
        logPanel.Controls.Add(logUst, 0, 0);
        logPanel.Controls.Add(txtLog, 0, 1);
        sag.Controls.Add(logPanel, 0, 4);

        // toast
        pnlToast = new Panel { Visible = false, Width = 400, Height = 46 };
        lblToast = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Padding = new Padding(14, 0, 0, 0), Font = Tema.FontGovde };
        pnlToast.Controls.Add(lblToast);
        Controls.Add(pnlToast);
        toastTimer = new Timer { Interval = 4200 };
        toastTimer.Tick += delegate { pnlToast.Visible = false; toastTimer.Stop(); };
        Resize += delegate { KonumlanToast(); };

        // ekranlari kur
        KurPaketEkrani();
        KurCihazEkrani();
        KurUygulamaEkrani();
        KurApkDuzenleEkrani();
        KurKutuEkrani();
        KurRecoveryEkrani();
        KurBootEkrani();
        KurOdinEkrani();
        KurBolumEkrani();
        KurTerminalEkrani();
        KurTwrpEkrani();
        KurDosyaEkrani();
        KurRootEkrani();
        KurYedekEkrani();
        KurIslemEkrani();
        KurModulEkrani();
        KurPerformansEkrani();
        KurRomAdbFixEkrani();
        KurCihazKimlikEkrani();
        KurAraclarEkrani();
        KurAyarlarEkrani();

        // kisayollar
        KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.K) { e.SuppressKeyPress = true; KomutPaletiAc(); }
            else if (e.KeyCode == Keys.F5) { e.SuppressKeyPress = true; CihazlariYenile(); }
            else if (e.Control && e.KeyCode == Keys.F) { e.SuppressKeyPress = true; if (txtAra11 != null) txtAra11.Focus(); }
            else if (e.Control && e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Uygula(); }
            else if (e.Control && e.KeyCode == Keys.S) { e.SuppressKeyPress = true; ProfilKaydet(); }
        };

        // surukle-birak: APK
        AllowDrop = true;
        DragEnter += delegate(object s, DragEventArgs de) { if (de.Data.GetDataPresent(DataFormats.FileDrop)) de.Effect = DragDropEffects.Copy; };
        DragDrop += delegate(object s, DragEventArgs de)
        {
            var d = de.Data.GetData(DataFormats.FileDrop) as string[];
            if (d == null || d.Length == 0) return;
            if (aktifEkran == "uygulamalar") ApkYukleSurukle(d[0]);
            else if (aktifEkran == "apkduzenle") ApkDuzenleSurukle(d[0]);
            else if (aktifEkran == "apkkutusu") KutuyaDosyaBirak(d);
            else if (aktifEkran == "dosyalar") DosyayaBirak(d);
            else if (aktifEkran == "romadbfix") RomFixDosyaEkle(d);
            else if (aktifEkran == "paketler") ApkKur(d[0]);
        };

        ProfilleriDoldur();
        EkranSec("cihazlar");
        DilGozcuBaslat();
        YedekTimerBaslat();
        Tema.Uygula(this);
        ResumeLayout();
        PerformLayout();
    }

    void MenuEkle(FlowLayoutPanel menu, string anahtar, string metin)
    {
        var b = new MenuButon { Text = "   " + Tema.Baslik(Dil.Cevir(metin)), Tag = anahtar, Width = 190, Margin = new Padding(0, 2, 0, 2) };
        b.Click += delegate
        {
            if (anahtar == "uygulamalar") { UygulamalarGom(); return; }
            if (anahtar == "hesaplar") { HesaplarGom(); return; }
            EkranSec(anahtar);
        };
        menu.Controls.Add(b);
        menuButonlari.Add(b);
    }

    void EkranSec(string ad)
    {
        aktifEkran = ad;
        foreach (var kv in ekranlar) kv.Value.Visible = kv.Key == ad;
        foreach (var b in menuButonlari)
        {
            b.Aktif = (b.Tag as string) == ad;
            b.Temala();
        }
        if (lblEkranBaslik != null)
        {
            string baslik = "Paketler";
            if (ad == "cihazlar") baslik = "Cihazlar";
            else if (ad == "araclar") baslik = "Araçlar";
            else if (ad == "ayarlar") baslik = "Ayarlar";
            else if (ad == "uygulamalar") baslik = "Uygulamalar (APK)";
            else if (ad == "apkduzenle") baslik = "APK Düzenle";
            else if (ad == "apkkutusu") baslik = "APK Kutusu";
            else if (ad == "recovery") baslik = "Recovery Yükle";
            else if (ad == "odin") baslik = "Download Modu (Odin)";
            else if (ad == "bootloader") baslik = "Bootloader";
            else if (ad == "bolumler") baslik = "Bölümler";
            else if (ad == "terminal") baslik = "Terminal / Logcat";
            else if (ad == "dosyalar") baslik = "Dosya Gezgini";
            else if (ad == "rootaraclari") baslik = "Root Araçları";
            else if (ad == "twrp") baslik = "TWRP Araçları";
            else if (ad == "romadbfix") baslik = "ROM ADB No-Auth";
            else if (ad == "twrpkimlik") baslik = "Cihaz Kimliği Değiştir";
            else if (ad == "yedekler") baslik = "Yedek Yönetimi";
            else if (ad == "islemler") baslik = "İşlem Geçmişi";
            else if (ad == "moduller") baslik = "Modüller";
            else if (ad == "performans") baslik = "Performans";
            else if (ad == "hesaplar") baslik = "Hesaplar";
            lblEkranBaslik.Text = Tema.Baslik(Dil.Cevir(baslik));
        }
        if (sagYerlesim != null)
        {
            bool eylemGoster = ad == "paketler" || (ad == "uygulamalar" && apkBekleyen.Length > 0);
            sagYerlesim.RowStyles[2].Height = eylemGoster ? 52 : 0;
            sagYerlesim.RowStyles[3].Height = ad == "paketler" ? 58 : 0;
            sagYerlesim.RowStyles[4].Height = ad == "romadbfix" || ad == "twrpkimlik" ? 112 : 150;
        }
        if (btnUygula != null)
        {
            if (ad == "uygulamalar" && apkBekleyen.Length > 0) btnUygula.Text = "APK'yı Uygula";
            else
            {
                int deg = entries.Count(x => x.Hedef != x.On);
                btnUygula.Text = deg > 0 ? "Uygula (" + deg + ")" : "Uygula";
            }
        }
        if (btnReklam != null) btnReklam.Visible = ad == "paketler";
        if (ad == "cihazlar") { CihazKartlariniDoldur(); PanoGuncelle(); }
        if (ad == "apkkutusu") KutuYenile();
        if (ad == "recovery") RecoveryTara(true);
        if (ad == "twrp") { TwrpDurumGuncelle(); TwrpBolumListele(); }
        if (ad == "bootloader") BootDurumOku();
        if (ad == "bolumler") BolumleriYukle();
        if (ad == "dosyalar") DosyaBaslat();
        if (ad == "rootaraclari") RootCihazBilgi();
        if (ad == "yedekler") YedekleriTara();
        if (ad == "islemler") IslemListele();
        if (ad == "moduller") ModulleriYukle();
        if (ad == "performans") PerformansTest();
        if (ad == "romadbfix") RomFixBilgiGuncelle();
        if (ad == "twrpkimlik") KimlikDurumGuncelle(true);
        if (ad == "araclar") HizliBildirimiGuncelle();
    }

    // =====================================================================
    //  PAKET EKRANI
    // =====================================================================
    void KurPaketEkrani()
    {
        var p = ekranlar["paketler"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 82));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.Controls.Add(yer);

        var filtre = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = true, Padding = new Padding(0, 2, 0, 0) };
        txtAra11 = new IpucuKutusu { Width = 210, Ipucu = "Paket ara...", Margin = new Padding(0, 6, 8, 4) };
        txtAra11.TextChanged += delegate { PaketleriDoldur11(); };
        filtre.Controls.Add(txtAra11);
        CipEkle(filtre, "Tümü", "tumu");
        CipEkle(filtre, "Reklam", "reklam");
        CipEkle(filtre, "Uygulama", "uygulama");
        CipEkle(filtre, "Değişenler", "degisen");
        CipEkle(filtre, "Riskli", "riskli");
        CipEkle(filtre, "Kaldırılan", "kaldirilan");
        cbProfil = new ComboBox { Width = 130, DropDownStyle = ComboBoxStyle.DropDownList, Margin = new Padding(8, 7, 4, 4) };
        btnProfilKaydet = new IkincilButon { Text = "Kaydet", Width = 64, Height = 26, Margin = new Padding(2, 7, 2, 4) };
        btnProfilKaydet.Click += delegate { ProfilKaydet(); };
        btnProfilYukle = new IkincilButon { Text = "Yükle", Width = 60, Height = 26, Margin = new Padding(2, 7, 2, 4) };
        btnProfilYukle.Click += delegate { ProfilYukle(); };
        btnProfilSil = new IkincilButon { Text = "Sil", Width = 44, Height = 26, Margin = new Padding(2, 7, 2, 4) };
        btnProfilSil.Click += delegate { ProfilSil(); };
        var btnDisa = new IkincilButon { Text = "Dışa aktar", Width = 80, Height = 26, Margin = new Padding(8, 7, 2, 4) };
        btnDisa.Click += delegate { PaketleriDisaAktar(); };
        filtre.Controls.Add(cbProfil);
        filtre.Controls.Add(btnProfilKaydet);
        filtre.Controls.Add(btnProfilYukle);
        filtre.Controls.Add(btnProfilSil);
        filtre.Controls.Add(btnDisa);
        yer.Controls.Add(filtre, 0, 0);

        bolPaket = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        yer.Controls.Add(bolPaket, 0, 1);

        lvPaketler = new ListView
        {
            Dock = DockStyle.Fill,
            View = View.Details,
            CheckBoxes = true,
            FullRowSelect = true,
            HideSelection = false,
            Font = Tema.FontGovde,
            BorderStyle = BorderStyle.None,
            HeaderStyle = ColumnHeaderStyle.Nonclickable
        };
        lvPaketler.Columns.Add("Paket", 300);
        lvPaketler.Columns.Add("Grup", 76);
        lvPaketler.Columns.Add("Durum", 82);
        lvPaketler.Columns.Add("Risk", 120);
        paketIkonlari = new ImageList { ImageSize = new Size(16, 16), ColorDepth = ColorDepth.Depth32Bit };
        lvPaketler.SmallImageList = paketIkonlari;
        lvPaketler.ItemChecked += LvItemChecked;
        lvPaketler.ColumnClick += delegate(object s, ColumnClickEventArgs e)
        {
            if (siralaKolon == e.Column) siralaArtan = !siralaArtan;
            else { siralaKolon = e.Column; siralaArtan = true; }
            PaketListesiniSirala();
        };
        lvPaketler.SelectedIndexChanged += delegate { if (!dolduruyor) { DetayGoster11(); UyariGuncelle11(); } };
        lvPaketler.AllowDrop = true;
        lvPaketler.DragEnter += delegate(object s, DragEventArgs de) { if (de.Data.GetDataPresent(DataFormats.FileDrop)) de.Effect = DragDropEffects.Copy; };
        lvPaketler.DragDrop += delegate(object s, DragEventArgs de)
        {
            var d = de.Data.GetData(DataFormats.FileDrop) as string[];
            if (d != null && d.Length > 0) ApkKur(d[0]);
        };
        bolPaket.Panel1.Controls.Add(lvPaketler);

        var detayKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 0), BackColor = Tema.Yuzey, Padding = new Padding(10) };
        var detayYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        detayYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        detayYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        detayYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 72));
        lblRiskSeviye = new Label { Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9f, FontStyle.Bold), Padding = new Padding(8, 0, 0, 0), Tag = "risk", AutoEllipsis = true };
        lblDetay = new Label { Dock = DockStyle.Fill, AutoSize = false, Font = Tema.FontKucuk, Padding = new Padding(2) };
        var detayAlt = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var btnAc = new IkincilButon { Text = "Aç", Width = 70, Height = 26 };
        btnAc.Click += delegate { SeciliHedef(true); };
        var btnKapat = new IkincilButon { Text = "Devre Dışı", Width = 80, Height = 26 };
        btnKapat.Click += delegate { SeciliHedef(false); };
        var btnDondur = new IkincilButon { Text = "Dondur", Width = 70, Height = 26 };
        btnDondur.Click += delegate { SeciliDondur(true); };
        var btnCoz = new IkincilButon { Text = "Çöz", Width = 60, Height = 26 };
        btnCoz.Click += delegate { SeciliDondur(false); };
        var btnIzin = new IkincilButon { Text = "İzinler", Width = 70, Height = 26 };
        btnIzin.Click += delegate { IzinleriYonet(); };
        detayAlt.Controls.Add(btnAc);
        detayAlt.Controls.Add(btnKapat);
        detayAlt.Controls.Add(btnDondur);
        detayAlt.Controls.Add(btnCoz);
        detayAlt.Controls.Add(btnIzin);
        detayYer.Controls.Add(lblRiskSeviye, 0, 0);
        detayYer.Controls.Add(lblDetay, 0, 1);
        detayYer.Controls.Add(detayAlt, 0, 2);
        detayKart.Controls.Add(detayYer);
        bolPaket.Panel2.Controls.Add(detayKart);

        Shown += delegate
        {
            try
            {
                bolPaket.SplitterDistance = Math.Max(320, (bolPaket.Width * 62) / 100);
                bolPaket.Panel1MinSize = 300;
                bolPaket.Panel2MinSize = 240;
            }
            catch { }
        };
    }

    void CipEkle(FlowLayoutPanel pnl, string metin, string anahtar)
    {
        var c = new Cip { Text = metin, Tag = anahtar, Height = 26, Margin = new Padding(2, 7, 2, 4), Aktif = (anahtar == "tumu") };
        c.Width = Tema.CipGenisligi(metin, c.Font);
        c.Temala();
        c.Click += delegate { CipTikla(c); };
        cipler.Add(c);
        pnl.Controls.Add(c);
    }

    void CipTikla(Cip c)
    {
        string k = c.Tag as string;
        if (k == "tumu") { cipGrup = "tumu"; cipDegisen = false; cipRiskli = false; cipKaldirilan = false; }
        else if (k == "degisen") cipDegisen = !cipDegisen;
        else if (k == "riskli") cipRiskli = !cipRiskli;
        else if (k == "kaldirilan") cipKaldirilan = !cipKaldirilan;
        else cipGrup = (cipGrup == k ? "tumu" : k);
        CipleriGuncelle();
        PaketleriDoldur11();
    }

    void CipleriGuncelle()
    {
        foreach (var c in cipler)
        {
            string k = c.Tag as string;
            if (k == "tumu") c.Aktif = cipGrup == "tumu" && !cipDegisen && !cipRiskli && !cipKaldirilan;
            else if (k == "degisen") c.Aktif = cipDegisen;
            else if (k == "riskli") c.Aktif = cipRiskli;
            else if (k == "kaldirilan") c.Aktif = cipKaldirilan;
            else c.Aktif = cipGrup == k;
            c.Temala();
        }
    }

    void PaketleriDoldur11()
    {
        if (lvPaketler == null) return;
        if (secilen == null)
        {
            dolduruyor = true;
            lvPaketler.Items.Clear();
            dolduruyor = false;
            if (lblDetay != null) lblDetay.Text = "Cihaz bağlı değil.\n\nCihazlar bölümünden cihaz seçip \"Yenile\" deyin.";
            if (lblRiskSeviye != null) { lblRiskSeviye.Text = "BİLGİ · cihaz bağlı değil"; lblRiskSeviye.BackColor = Tema.Yuzey; lblRiskSeviye.ForeColor = Tema.AltMetin; }
            if (durumLabel != null) durumLabel.Text = "Cihaz bağlı değil";
            return;
        }
        dolduruyor = true;
        lvPaketler.BeginUpdate();
        lvPaketler.Items.Clear();
        if (paketIkonlari != null)
        {
            foreach (Image img in paketIkonlari.Images) img.Dispose();
            paketIkonlari.Images.Clear();
        }
        ikonOnbellek.Clear();
        string metin = txtAra11 == null ? "" : (txtAra11.Text ?? "").Trim();
        var sirali = entries.Where(x => x.Grup == "reklam").Concat(entries.Where(x => x.Grup != "reklam"));
        foreach (var e in sirali)
        {
            if (!FiltreUygun(e, metin)) continue;
            var it = new ListViewItem(e.Label);
            it.SubItems.Add(e.Grup == "reklam" ? "Reklam" : "Uygulama");
            it.SubItems.Add(e.Durum == "kaldirildi" ? "KALDIRILDI" : (e.On ? "Açık" : "Kapalı"));
            it.SubItems.Add(Etki.Kisa(e));
            it.Tag = e;
            it.Checked = e.Hedef;
            it.ImageIndex = IkonEkle(e);
            it.ForeColor = EntRenk(e);
            lvPaketler.Items.Add(it);
        }
        lvPaketler.EndUpdate();
        dolduruyor = false;
        int deg = entries.Count(x => x.Hedef != x.On);
        if (btnUygula != null) btnUygula.Text = deg > 0 ? "Uygula (" + deg + ")" : "Uygula";
        if (durumLabel != null) durumLabel.Text = entries.Count + " paket" + (deg > 0 ? ", " + deg + " değişiklik bekliyor" : "");
        DetayGoster11();
        UyariGuncelle11();
    }

    bool FiltreUygun(GuiEnt e, string metin)
    {
        if (metin.Length > 0 &&
            e.Label.IndexOf(metin, StringComparison.OrdinalIgnoreCase) < 0 &&
            e.PkgName.IndexOf(metin, StringComparison.OrdinalIgnoreCase) < 0) return false;
        if (cipGrup != "tumu" && e.Grup != cipGrup) return false;
        if (cipDegisen && e.Hedef == e.On) return false;
        if (cipRiskli && Etki.Analiz(e).Derece < 2) return false;
        if (cipKaldirilan && e.Durum != "kaldirildi") return false;
        return true;
    }

    Color EntRenk(GuiEnt e)
    {
        if (e.Hedef != e.On) return Tema.Uyari;
        if (e.Durum == "kaldirildi") return Tema.Karistir(Tema.Metin, Color.Magenta, 0.45);
        if (e.Grup == "reklam") return Tema.Karistir(Tema.Metin, Color.Magenta, 0.45);
        if (!string.IsNullOrEmpty(e.Risk)) return Tema.Hata;
        return Tema.Metin;
    }

    Color GrupRengi(GuiEnt e)
    {
        if (e.Grup == "reklam") return Color.Magenta;
        if (!string.IsNullOrEmpty(e.Risk)) return Tema.Hata;
        if (e.Durum == "kaldirildi") return Color.Purple;
        return Tema.Vurgu;
    }

    int IkonEkle(GuiEnt e)
    {
        string harf = e.Label.Length > 0 ? e.Label.Substring(0, 1).ToUpperInvariant() : "?";
        string anahtar = (e.Grup ?? "") + "|" + harf;
        int idx;
        if (ikonOnbellek.TryGetValue(anahtar, out idx)) return idx;
        Color renk = GrupRengi(e);
        var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(Color.FromArgb(48, renk))) g.FillEllipse(b, 0, 0, 15, 15);
            using (var b = new SolidBrush(renk))
            using (var f = new Font("Segoe UI", 8f, FontStyle.Bold))
            {
                var boy = g.MeasureString(harf, f);
                g.DrawString(harf, f, b, (16 - boy.Width) / 2f, (16 - boy.Height) / 2f);
            }
        }
        paketIkonlari.Images.Add(bmp);
        idx = paketIkonlari.Images.Count - 1;
        ikonOnbellek[anahtar] = idx;
        return idx;
    }

    void LvItemChecked(object sender, ItemCheckedEventArgs e)
    {
        if (dolduruyor) return;
        var ent = e.Item.Tag as GuiEnt;
        if (ent == null) return;
        ent.Hedef = e.Item.Checked;
        e.Item.ForeColor = EntRenk(ent);
        int deg = entries.Count(x => x.Hedef != x.On);
        if (btnUygula != null) btnUygula.Text = deg > 0 ? "Uygula (" + deg + ")" : "Uygula";
        if (durumLabel != null) durumLabel.Text = entries.Count + " paket" + (deg > 0 ? ", " + deg + " değişiklik bekliyor" : "");
        UyariGuncelle11();
    }

    void SeciliHedef(bool acik)
    {
        if (lvPaketler == null || lvPaketler.SelectedItems.Count == 0) return;
        var it = lvPaketler.SelectedItems[0];
        var e = it.Tag as GuiEnt;
        if (e == null) return;
        e.Hedef = acik;
        dolduruyor = true;
        it.Checked = acik;
        dolduruyor = false;
        it.ForeColor = EntRenk(e);
        int deg = entries.Count(x => x.Hedef != x.On);
        if (btnUygula != null) btnUygula.Text = deg > 0 ? "Uygula (" + deg + ")" : "Uygula";
        UyariGuncelle11();
    }

    void DetayGoster11()
    {
        if (lblDetay == null) return;
        if (lvPaketler == null || lvPaketler.SelectedItems.Count == 0)
        {
            if (lblRiskSeviye != null) { lblRiskSeviye.Text = "BİLGİ · bir paket seçin"; lblRiskSeviye.BackColor = Tema.Yuzey; lblRiskSeviye.ForeColor = Tema.AltMetin; }
            lblDetay.Text = "Detay için soldaki listeden bir paket seçin.\n\nİpucu: APK/APKS dosyasını listeye sürükleyip bırakarak kurabilirsiniz.";
            return;
        }
        var e = lvPaketler.SelectedItems[0].Tag as GuiEnt;
        if (e == null) return;
        var etki = Etki.Analiz(e);
        if (lblRiskSeviye != null)
        {
            lblRiskSeviye.Text = Etki.Baslik(etki);
            lblRiskSeviye.ForeColor = etki.Renk;
            lblRiskSeviye.BackColor = Tema.Karistir(Tema.Yuzey, etki.Renk, 0.16);
        }
        var sb = new StringBuilder();
        sb.AppendLine(e.Label);
        sb.AppendLine("Paket: " + e.PkgName);
        sb.AppendLine("Grup: " + (e.Grup == "reklam" ? "Reklam / takip" : "Uygulama")
            + "    Durum: " + (e.Durum == "kaldirildi" ? "Kaldırıldı" : e.On ? "Açık" : "Kapalı")
            + "    Hedef: " + (e.Hedef ? "Açık" : "Kapalı"));
        sb.AppendLine();
        if (!string.IsNullOrEmpty(etki.Aciklama))
        {
            sb.AppendLine("NE ETKİLENİR");
            foreach (var satir in etki.Aciklama.Split('\n'))
                if (satir.Trim().Length > 0) sb.AppendLine("  " + satir.Trim());
            sb.AppendLine();
        }
        sb.AppendLine("ETKİLENECEK SERVİSLER");
        foreach (var s in etki.Servisler) sb.AppendLine("  • " + s);
        sb.AppendLine();
        sb.AppendLine("GERİ ALMA");
        sb.AppendLine("  " + etki.GeriAlma);
        lblDetay.Text = sb.ToString();
    }

    void UyariGuncelle11()
    {
        if (lblUyari == null) return;
        var kapatilacak = entries.Where(x => x.Hedef != x.On && !x.Hedef).ToList();
        int acilacak = entries.Count(x => x.Hedef != x.On && x.Hedef);
        var sb = new StringBuilder();
        if (kapatilacak.Count == 0 && acilacak == 0)
        {
            sb.Append("Değişiklik yok. Kutu İŞARETLİ = paket açık kalır; işareti kaldır = kapatılır. Uygula öncesi otomatik yedek alınır.");
        }
        else
        {
            sb.Append(kapatilacak.Count + " paket KAPATILACAK");
            if (acilacak > 0) sb.Append(", " + acilacak + " paket AÇILACAK");
            sb.Append(". Uygula öncesi otomatik yedek alınır.");
            var riskli = kapatilacak.Where(x => Etki.Analiz(x).Derece >= 2).ToList();
            if (riskli.Count > 0) sb.Append("   DİKKAT: " + riskli.Count + " riskli paket seçili (" + riskli[0].Label + "...).");
        }
        lblUyari.Text = sb.ToString();
    }

    // =====================================================================
    //  CIHAZ EKRANI
    // =====================================================================
    void KurCihazEkrani()
    {
        var p = ekranlar["cihazlar"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 320));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.Controls.Add(yer);

        // Ekran yansitma seridi (en ustte)
        var yansitKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey, Cursor = Cursors.Hand };
        var lYansitIkon = new Label { Text = Tema.IkonUygulama, Font = new Font("Segoe MDL2 Assets", 16f), AutoSize = true, Location = new Point(16, 14), ForeColor = Tema.Vurgu, BackColor = Color.Transparent };
        var lYansitBas = new Label { Text = "Ekranı Yansıt (scrcpy)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(52, 10), BackColor = Color.Transparent };
        var lYansitAck = new Label { Text = "Telefon ekranını bilgisayarda göster ve kontrol et.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(52, 33), Tag = "alt", BackColor = Color.Transparent };
        var yansitSag = new Panel { Dock = DockStyle.Right, Width = 132, Padding = new Padding(0, 12, 16, 8) };
        btnYansit = new VurguButon { Text = "Başlat", Dock = DockStyle.Fill };
        btnYansit.Click += delegate { ScrcpyCalistir(); };
        yansitSag.Controls.Add(btnYansit);
        yansitKart.Controls.Add(yansitSag);
        yansitKart.Controls.Add(lYansitIkon);
        yansitKart.Controls.Add(lYansitBas);
        yansitKart.Controls.Add(lYansitAck);
        Action yansitTikla = delegate { ScrcpyCalistir(); };
        yansitKart.Click += delegate { yansitTikla(); };
        lYansitIkon.Click += delegate { yansitTikla(); };
        lYansitBas.Click += delegate { yansitTikla(); };
        lYansitAck.Click += delegate { yansitTikla(); };
        yer.Controls.Add(yansitKart, 0, 0);

        var pano = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        panoTablo = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, Padding = new Padding(12, 36, 12, 8) };
        panoTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        panoTablo.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var panoBaslik = new Label { Text = "Cihaz bilgileri", Font = new Font("Segoe UI", 12f, FontStyle.Bold), AutoSize = true, Location = new Point(14, 8) };
        pano.Controls.Add(panoTablo);
        pano.Controls.Add(panoBaslik);

        string[] alanlar = { "Model", "Cihaz", "Üretici", "Marka", "Android sürümü", "SDK", "Build", "Seri No (SN)", "ADB bağlantısı", "Bağlantı türü", "Donanım", "Bootloader", "Çözünürlük", "Yoğunluk", "Depolama /data", "RAM", "CPU ABI", "Batarya", "Şarj / sıcaklık", "Pil sağlığı", "IP adresi", "Çekirdek", "Güvenlik yaması", "Boot durumu", "ADB kullanıcısı", "Root" };
        int satirSay = (alanlar.Length + 1) / 2;
        panoTablo.RowCount = satirSay;
        for (int r = 0; r < satirSay; r++) panoTablo.RowStyles.Add(new RowStyle(SizeType.Percent, 100f / satirSay));
        for (int i = 0; i < alanlar.Length; i++)
        {
            int sutun = i / satirSay;
            int satirIdx = i % satirSay;
            var l = new Label { Text = alanlar[i] + ": -", AutoSize = false, Dock = DockStyle.Fill, Font = Tema.FontKucuk, AutoEllipsis = true, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0) };
            panoTablo.Controls.Add(l, sutun, satirIdx);
            panoAlanlari[alanlar[i]] = l;
        }
        yer.Controls.Add(pano, 0, 1);

        var orta = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        orta.Controls.Add(new Label { Text = "Bağlı cihazlar", Font = Tema.FontAltBaslik, AutoSize = true, Margin = new Padding(0, 8, 16, 0) });
        var btnBagla = new IkincilButon { Text = "Yeni cihaz bağla", Width = 140, Height = 28 };
        btnBagla.Click += delegate { YeniCihazBagla(); };
        orta.Controls.Add(btnBagla);
        yer.Controls.Add(orta, 0, 2);

        pnlCihazKartlari = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 6, 0, 0) };
        yer.Controls.Add(pnlCihazKartlari, 0, 3);
    }

    void CihazKartlariniDoldur()
    {
        if (pnlCihazKartlari == null) return;
        pnlCihazKartlari.SuspendLayout();
        while (pnlCihazKartlari.Controls.Count > 0) pnlCihazKartlari.Controls[0].Dispose();
        for (int i = 0; i < cihazlar.Count; i++)
        {
            var c = cihazlar[i];
            int idx = i;
            string fab = FabrikaModel(c.Serial);
            string ana = fab.Length > 0 ? fab : (c.Model.Length > 0 ? c.Model : c.Device);
            bool aktif = secilen != null && string.Equals(c.Serial, secilen.Serial, StringComparison.OrdinalIgnoreCase);
            KartPanel kart;
            if (aktif) kart = new CihazKartPanel { VurguOrani = 0.26, SeritGenisligi = 6 };
            else kart = new KartPanel();
            kart.Width = 268;
            kart.Height = 98;
            kart.Margin = new Padding(0, 0, 10, 10);
            kart.BackColor = Tema.Yuzey;
            var bas = new Label { Text = Tema.Baslik(ana), Font = Tema.FontAltBaslik, AutoSize = false, Width = 244, Height = 20, Location = new Point(12, 10), AutoEllipsis = true, BackColor = Color.Transparent };
            var alt = new Label { Text = Tema.Baslik(c.Serial + (fab.Length > 0 && c.Model.Length > 0 && !fab.Equals(c.Model, StringComparison.OrdinalIgnoreCase) ? "  ·  ROM: " + c.Model : "")), Font = Tema.FontKucuk, AutoSize = false, Width = 244, Height = 16, Location = new Point(12, 32), Tag = "alt", BackColor = Color.Transparent };
            var r = new Rozet { Location = new Point(12, 54) };
            if (c.AdbDurum == "unauthorized") r.Ayarla("YETKİSİZ", Tema.Hata);
            else r.Ayarla(c.Tur, BaglantiRengi(c.Tur));
            kart.Controls.Add(bas);
            kart.Controls.Add(alt);
            kart.Controls.Add(r);
            if (aktif)
                kart.Controls.Add(new Label { Text = "✓ Seçili", Font = new Font("Segoe UI", 8f, FontStyle.Bold), AutoSize = false, Width = 64, Height = 18, TextAlign = ContentAlignment.MiddleRight, Location = new Point(190, 60), ForeColor = Tema.Vurgu, BackColor = Color.Transparent });
            // kartın herhangi bir yerine tıklayınca cihazı seç
            kart.Cursor = Cursors.Hand;
            kart.Click += delegate { if (idx < cbCihaz.Items.Count) cbCihaz.SelectedIndex = idx; };
            foreach (Control cocuk in kart.Controls)
            {
                cocuk.Cursor = Cursors.Hand;
                cocuk.Click += delegate { if (idx < cbCihaz.Items.Count) cbCihaz.SelectedIndex = idx; };
            }
            pnlCihazKartlari.Controls.Add(kart);
        }
        if (cihazlar.Count == 0)
        {
            var bos = new BosDurum(Tema.IkonCihaz, "Bağlı cihaz yok", "USB kablosuyla bağlayın veya \"Yeni cihaz bağla\" ile Wi-Fi ADB kullanın.");
            bos.Width = 520; bos.Height = 180;
            pnlCihazKartlari.Controls.Add(bos);
        }
        pnlCihazKartlari.ResumeLayout();
    }

    void YeniCihazBagla()
    {
        var f = new Form
        {
            Text = "Kablosuz Cihaz Bağla",
            Width = 500,
            Height = 245,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var l1 = new Label { Left = 14, Top = 12, Width = 460, Height = 40, BackColor = Color.Transparent, Text = Tema.Baslik("1) Telefonda: Geliştirici seçenekleri > Kablosuz hata ayıklama > \"Cihazları eşleştir\"\nEkrandaki IP:port ve 6 haneli kodu girin:") };
        var txtPair = new TextBox { Left = 14, Top = 58, Width = 280, Text = "192.168.1.10:41234" };
        var txtKod = new TextBox { Left = 304, Top = 58, Width = 90 };
        var bPair = new Button { Text = "Eşleştir", Left = 404, Top = 57, Width = 80, Height = 24 };
        bPair.Click += delegate
        {
            string c = string.Join(" ", RunAdb("pair", txtPair.Text.Trim(), txtKod.Text.Trim())).Trim();
            Log("adb pair -> " + c);
            Toast(c.Length > 0 ? c : "Eşleştirme denendi.", c.ToLowerInvariant().Contains("success") ? Tema.Basari : Tema.Uyari);
        };
        var l2 = new Label { Left = 14, Top = 100, Width = 460, Height = 20, BackColor = Color.Transparent, Text = Tema.Baslik("2) Kablosuz hata ayıklama ana ekranındaki IP:port ile bağlan:") };
        var txtConn = new TextBox { Left = 14, Top = 126, Width = 280, Text = "192.168.1.10:5555" };
        var bConn = new Button { Text = "Bağlan", Left = 304, Top = 125, Width = 90, Height = 24 };
        bConn.Click += delegate
        {
            string c = string.Join(" ", RunAdb("connect", txtConn.Text.Trim())).Trim();
            Log("adb connect -> " + c);
            Toast(c.Length > 0 ? c : "Bağlantı denendi.", c.ToLowerInvariant().Contains("connected") ? Tema.Basari : Tema.Uyari);
            CihazlariYenile();
        };
        var kapat = new Button { Text = "Kapat", Left = 380, Top = 170, Width = 90, Height = 28, DialogResult = DialogResult.Cancel };
        f.Controls.Add(l1);
        f.Controls.Add(txtPair);
        f.Controls.Add(txtKod);
        f.Controls.Add(bPair);
        f.Controls.Add(l2);
        f.Controls.Add(txtConn);
        f.Controls.Add(bConn);
        f.Controls.Add(kapat);
        f.CancelButton = kapat;
        f.ShowDialog(this);
    }

    void PanoAyarla(string anahtar, string deger)
    {
        Label l;
        if (!panoAlanlari.TryGetValue(anahtar, out l)) return;
        l.Text = Tema.Baslik(anahtar) + ": " + (string.IsNullOrEmpty(deger) ? "-" : deger);
    }

    string Bolum(Dictionary<string, string> b, string k)
    {
        string v;
        return b.TryGetValue(k, out v) ? v.Trim() : "";
    }

    string TekSatir(string s)
    {
        if (string.IsNullOrEmpty(s)) return "-";
        return Regex.Replace(s.Replace("\r", "").Replace("\n", " | "), "\\s+", " ").Trim(' ', '|');
    }

    void PanoGuncelle()
    {
        if (panoTablo == null) return;
        if (secilen == null)
        {
            foreach (var k in panoAlanlari.Keys.ToList()) PanoAyarla(k, "-");
            PanoAyarla("Model", "cihaz seçilmedi");
            return;
        }
        PanoAyarla("Model", "okunuyor...");
        string komut = "getprop; echo '---DF---'; df -h /data 2>/dev/null; " +
                       "echo '---BAT---'; dumpsys battery 2>/dev/null; " +
                       "echo '---WM---'; wm size 2>/dev/null; wm density 2>/dev/null; " +
                       "echo '---MEM---'; head -1 /proc/meminfo 2>/dev/null; " +
                       "echo '---IP---'; ip addr show wlan0 2>/dev/null | grep 'inet '; " +
                       "echo '---KERNEL---'; cat /proc/version 2>/dev/null; " +
                       "echo '---ID---'; id";
        string ham = Shell(komut);
        var bolum = new Dictionary<string, string>();
        var props = new Dictionary<string, string>();
        string aktif = "PROP";
        var sb = new StringBuilder();
        foreach (var satir in ham.Split('\n'))
        {
            string s = satir.Trim();
            if (s.StartsWith("---") && s.EndsWith("---") && s.Length > 6)
            {
                bolum[aktif] = sb.ToString();
                aktif = s.Trim('-');
                sb = new StringBuilder();
                continue;
            }
            if (aktif == "PROP")
            {
                var m = Regex.Match(s, @"^\[([^\]]+)\]: \[(.*)\]$");
                if (m.Success) props[m.Groups[1].Value] = m.Groups[2].Value;
            }
            else sb.AppendLine(s);
        }
        bolum[aktif] = sb.ToString();

        Func<string, string> pr = delegate(string k)
        {
            string v;
            return props.TryGetValue(k, out v) && v.Trim().Length > 0 ? v.Trim() : "-";
        };

        string pModel = pr("ro.boot.em.model");
        if (pModel == "-") pModel = pr("ro.product.vendor.model");
        if (pModel == "-") pModel = pr("ro.product.model");
        string pAd = PazarlamaAdi(pModel);
        PanoAyarla("Model", pModel + (pAd.Length > 0 && !pAd.Equals(pModel, StringComparison.OrdinalIgnoreCase) ? "  (" + pAd + ")" : ""));
        PanoAyarla("Cihaz", pr("ro.product.device"));
        PanoAyarla("Üretici", pr("ro.product.manufacturer"));
        PanoAyarla("Marka", pr("ro.product.brand"));
        PanoAyarla("Android sürümü", pr("ro.build.version.release"));
        PanoAyarla("SDK", pr("ro.build.version.sdk"));
        PanoAyarla("Build", pr("ro.build.display.id"));
        PanoAyarla("Seri No (SN)", pr("ro.serialno"));
        PanoAyarla("ADB bağlantısı", secilen.Serial);
        PanoAyarla("Bağlantı türü", secilen.Tur);
        PanoAyarla("Donanım", pr("ro.hardware"));
        PanoAyarla("Bootloader", pr("ro.bootloader"));

        var wm = Bolum(bolum, "WM").Split('\n').Where(x => x.Trim().Length > 0).ToList();
        PanoAyarla("Çözünürlük", TekSatir(string.Join(" | ", wm.Where(x => x.Contains("size")).Select(x => x.Trim()).ToArray())));
        PanoAyarla("Yoğunluk", TekSatir(string.Join(" | ", wm.Where(x => x.Contains("density")).Select(x => x.Trim()).ToArray())));

        var df = Bolum(bolum, "DF").Split('\n').FirstOrDefault(x => x.Contains("/data"));
        PanoAyarla("Depolama /data", df == null ? "-" : Regex.Replace(df.Trim(), "\\s+", " "));

        var mem = Regex.Match(Bolum(bolum, "MEM"), "MemTotal:\\s*(\\d+)");
        PanoAyarla("RAM", mem.Success ? (Math.Round(int.Parse(mem.Groups[1].Value) / 1024.0 / 1024.0, 1) + " GB") : "-");
        PanoAyarla("CPU ABI", pr("ro.product.cpu.abi"));

        var bat = Bolum(bolum, "BAT");
        var lvl = Regex.Match(bat, "level:\\s*(\\d+)");
        var st = Regex.Match(bat, "status:\\s*(\\d+)");
        var temp = Regex.Match(bat, "temperature:\\s*(\\d+)");
        string stAd = st.Success ? (st.Groups[1].Value == "2" ? "şarj oluyor" : st.Groups[1].Value == "5" ? "dolu" : st.Groups[1].Value == "3" ? "boşalıyor" : st.Groups[1].Value) : "-";
        PanoAyarla("Batarya", lvl.Success ? "%" + lvl.Groups[1].Value : "-");
        PanoAyarla("Şarj / sıcaklık", stAd + (temp.Success ? " · " + (int.Parse(temp.Groups[1].Value) / 10.0).ToString("0.#") + "°C" : ""));
        string saglik = Shell("cat /sys/class/power_supply/battery/health").Trim();
        if (saglik.Length == 0) saglik = "-";
        string dongu = Shell("cat /sys/class/power_supply/battery/cycle_count").Trim();
        PanoAyarla("Pil sağlığı", saglik + (dongu.Length > 0 ? " · " + dongu + " döngü" : ""));

        var ip = Regex.Match(Bolum(bolum, "IP"), "inet (\\S+)");
        PanoAyarla("IP adresi", ip.Success ? ip.Groups[1].Value : "-");
        PanoAyarla("Çekirdek", TekSatir(Bolum(bolum, "KERNEL")));
        PanoAyarla("Güvenlik yaması", pr("ro.build.version.security_patch"));

        string twrp = pr("ro.twrp.version");
        string boot = pr("sys.boot.completed");
        PanoAyarla("Boot durumu", twrp != "-" ? "TWRP recovery " + twrp : (boot == "1" ? "normal (tamamlandı)" : "kurtarma / download / fastboot olabilir"));
        PanoAyarla("ADB kullanıcısı", TekSatir(Bolum(bolum, "ID")));
        PanoAyarla("Root", RootDurumu(secilen.Serial) ? "VAR (su çalışıyor)" : "YOK");
    }

    // USB = mavi, Wi-Fi = mor
    Color BaglantiRengi(string tur)
    {
        if (!string.IsNullOrEmpty(tur) && tur.IndexOf("Wi", StringComparison.OrdinalIgnoreCase) >= 0) return Color.FromArgb(123, 97, 255);
        return Tema.Vurgu;
    }

    // Root durumu (onbellekli - cihaz taramasinda bir kez sorgulanir)
    bool RootDurumu(string serial)
    {
        bool hazir;
        if (rootOnbellek.TryGetValue(serial, out hazir)) return hazir;
        bool root = RunAdbSure(4000, "-s", serial, "shell", "id -u").Any(x => x.Trim() == "0")
                    || RunAdbSure(6000, "-s", serial, "shell", "su -c 'id -u'").Any(x => x.Trim() == "0");
        rootOnbellek[serial] = root;
        return root;
    }

    // Herhangi bir telefon icin fabrika modeli (bootloader -> vendor -> product); oturum boyunca onbellek
    string FabrikaModel(string serial)
    {
        if (string.IsNullOrEmpty(serial)) return "";
        string hazir;
        if (fabrikaModelOnbellek.TryGetValue(serial, out hazir)) return hazir;
        string sonuc = "";
        foreach (var s in RunAdbSure(5000, "-s", serial, "shell", "getprop ro.boot.em.model; getprop ro.product.vendor.model; getprop ro.product.model"))
        {
            string v = (s ?? "").Trim();
            if (v.Length > 0) { sonuc = v; break; }
        }
        fabrikaModelOnbellek[serial] = sonuc;
        return sonuc;
    }

    // Telefonun şarj yüzdesi (sysfs, olmazsa dumpsys)
    string PilYuzdesi(string serial)
    {
        foreach (var s in RunAdb("-s", serial, "shell", "cat /sys/class/power_supply/battery/capacity"))
        {
            int v;
            if (int.TryParse((s ?? "").Trim(), out v) && v >= 0 && v <= 100) return "%" + v;
        }
        foreach (var s in RunAdb("-s", serial, "shell", "dumpsys battery"))
        {
            var m = Regex.Match(s ?? "", "level:\\s*(\\d+)");
            if (m.Success) return "%" + m.Groups[1].Value;
        }
        return "-";
    }

    // Model kodundan pazarlama adi (SM-G973F -> Galaxy S10)
    string PazarlamaAdi(string model)
    {
        if (string.IsNullOrEmpty(model)) return "";
        string hazir;
        if (modelAdOnbellek.TryGetValue(model, out hazir)) return hazir;
        string sonuc = "";
        foreach (var x in GuiDb.Cihazlar)
            if (GuiDb.StrArr(x, "modeller").Any(m => string.Equals(m, model, StringComparison.OrdinalIgnoreCase)))
            {
                sonuc = GuiDb.Str(x, "ad");
                if (sonuc.Length > 0) break;
            }
        if (sonuc.Length == 0)
        {
            if (modelAdTablosu == null) modelAdTablosu = CsvModelAdlari();
            string ad;
            if (modelAdTablosu.TryGetValue(model, out ad)) sonuc = ad;
        }
        modelAdOnbellek[model] = sonuc;
        return sonuc;
    }

    Dictionary<string, string> CsvModelAdlari()
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string yol = Path.Combine(KOK, "cache", "supported_devices.csv");
        if (!File.Exists(yol)) return d;
        try
        {
            string icerik = File.ReadAllText(yol, Encoding.Unicode);
            foreach (var satir in icerik.Split('\n'))
            {
                var m = Regex.Match(satir.Trim(), "^\"([^\"]*)\",\"([^\"]*)\",\"([^\"]*)\",\"([^\"]*)\"$");
                if (!m.Success) continue;
                string ad = m.Groups[2].Value.Trim();
                string model = m.Groups[4].Value.Trim();
                if (ad.Length == 0 || model.Length == 0) continue;
                if (!d.ContainsKey(model)) d[model] = ad;
            }
        }
        catch { }
        return d;
    }

    void YansitDurum(bool aktif)
    {
        if (btnYansit == null) return;
        btnYansit.Enabled = true;
        btnYansit.BackColor = aktif ? Tema.Vurgu : Tema.Yuzey2;
        btnYansit.ForeColor = aktif ? Color.White : Tema.AltMetin;
    }

    void CihazKartiGuncelle()
    {
        if (lblCihazKartModel == null) return;
        if (secilen == null)
        {
            lblCihazKartModel.Text = "-";
            lblCihazKartAlt.Text = "cihaz yok";
            if (lblCihazKartPazar != null) lblCihazKartPazar.Text = "";
            if (lblCihazKartRom != null) lblCihazKartRom.Text = "";
            if (lblCihazKartPil != null) lblCihazKartPil.Text = "";
            if (pilCihaz != null) { pilCihaz.Yuzde = -1; pilCihaz.Visible = false; pilCihaz.Invalidate(); }
            YansitDurum(false);
            rozetCihaz.Ayarla("YOK", Tema.AltMetin);
            return;
        }
        var props = TumProplar();
        string fabrika = Prop(props, "ro.boot.em.model");
        if (fabrika.Length == 0) fabrika = Prop(props, "ro.product.vendor.model");
        string rom = Prop(props, "ro.product.model");
        if (fabrika.Length == 0) fabrika = rom;
        if (fabrika.Length == 0) fabrika = secilen.Model.Length > 0 ? secilen.Model : secilen.Device;
        lblCihazKartModel.Text = fabrika;
        lblCihazKartPazar.Text = PazarlamaAdi(fabrika) + "  ·  ROOT: " + (RootDurumu(secilen.Serial) ? "VAR" : "YOK");
        lblCihazKartAlt.Text = secilen.Serial + "  ·  " + secilen.Tur + (secilen.AdbDurum == "unauthorized" ? "  ·  telefonda izin verin" : "");
        string fp = Prop(props, "ro.build.fingerprint");
        string romIzi = "";
        if (rom.Length > 0 && !rom.Equals(fabrika, StringComparison.OrdinalIgnoreCase)) romIzi = "ROM: " + rom;
        else
        {
            var fpM = Regex.Match(fp, "/([A-Z]\\d{3})[A-Z0-9]*:");
            string fpKod = fpM.Success ? fpM.Groups[1].Value : "";
            string bootKod = Regex.Match(fabrika, "([A-Z]\\d{3})").Groups[1].Value;
            if (fpKod.Length > 0 && bootKod.Length > 0 && !fpKod.Equals(bootKod, StringComparison.OrdinalIgnoreCase)) romIzi = "ROM yapısı: " + fpKod;
        }
        lblCihazKartRom.Text = romIzi;
        YansitDurum(true);
        if (lblCihazKartPil != null)
        {
            string pil = PilYuzdesi(secilen.Serial);
            lblCihazKartPil.Text = pil;
            int v = 0;
            var pm = Regex.Match(pil ?? "", "(\\d+)");
            if (pm.Success) v = int.Parse(pm.Groups[1].Value);
            lblCihazKartPil.ForeColor = pil == "-" ? Tema.AltMetin : (v <= 20 ? Tema.Hata : (v <= 50 ? Tema.Uyari : Tema.Basari));
            if (pilCihaz != null) { pilCihaz.Visible = true; pilCihaz.Yuzde = pil == "-" ? -1 : v; pilCihaz.Invalidate(); }
        }
        if (secilen.AdbDurum == "unauthorized") rozetCihaz.Ayarla("YETKİSİZ", Tema.Hata);
        else rozetCihaz.Ayarla(secilen.Tur.ToUpperInvariant(), BaglantiRengi(secilen.Tur));
    }

    // =====================================================================
    //  ARACLAR EKRANI
    // =====================================================================
    void KurAraclarEkrani()
    {
        var p = ekranlar["araclar"];
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        p.Controls.Add(akis);
        aracIpucu = new ToolTip();
        aracIpucu.AutoPopDelay = 15000;
        aracIpucu.InitialDelay = 400;
        aracIpucu.ReshowDelay = 100;

        // Son Hizli Temizlik geri alinabilir bildirimi
        hizliBildirim = new KartPanel { Width = 760, Height = 62, Margin = new Padding(0, 0, 10, 10), BackColor = Tema.Yuzey, Visible = false };
        lblHizliBildirim = new Label { Left = 14, Top = 12, Width = 500, Height = 18, Text = "", Tag = "alt" };
        var bGeri = new IkincilButon { Text = "Geri al", Width = 90, Height = 26, Left = 520, Top = 10 };
        bGeri.Click += delegate { if (hizliSonKayit != null) { IslemGeriAl(hizliSonKayit); HizliBildirimiGuncelle(); } };
        var bGecmis = new IkincilButon { Text = "Geçmiş", Width = 90, Height = 26, Left = 616, Top = 10 };
        bGecmis.Click += delegate { EkranSec("islemler"); };
        var bKapat = new IkincilButon { Text = "Gizle", Width = 60, Height = 26, Left = 690, Top = 10 };
        bKapat.Click += delegate { hizliBildirim.Visible = false; };
        hizliBildirim.Controls.Add(lblHizliBildirim);
        hizliBildirim.Controls.Add(bGeri);
        hizliBildirim.Controls.Add(bGecmis);
        hizliBildirim.Controls.Add(bKapat);
        akis.Controls.Add(hizliBildirim);

        AracKarti(akis, Tema.IkonTamam, "Hızlı Temizlik", "Önizleme gösterir; onaylarsan reklam paketlerini kapatır, DNS engellemeyi açar, animasyonları 0.5x yapar. Geri alınabilir.", delegate { HizliTemizlik(); });
        AracKarti(akis, Tema.IkonArac, "Çözünürlük", "Fabrika ve aktif çözünürlüğü gösterir; panel/ölçek modunu seçip uygular (wm size + density).", delegate { CozunurlukDialog(); });
        AracKarti(akis, Tema.IkonAyar, "Yazı boyutu", "Sistem yazı ölçeğini seçerek uygular (font_scale).", delegate { YaziDialog(); });
        AracKarti(akis, Tema.IkonUygulama, "AOD aç/kapat", "AOD paketini açar/kapatır. Kapalıyken Always On Display çalışmaz.", delegate { AodDress(true); });
        AracKarti(akis, Tema.IkonUygulama, "Dressroom aç/kapat", "Dressroom (tema/duvar kağıdı) servisini açar/kapatır. Kapalıyken tema değiştirilemez.", delegate { AodDress(false); });
        AracKarti(akis, Tema.IkonCihaz, "Cihaz Durumu", "Telefonun normal / recovery / download / fastboot modunu tespit edip log'a yazar.", delegate { CihazDurumu(); });
        AracKarti(akis, Tema.IkonYenile, "Yeniden başlat", "Menü açar: Normal, Recovery, Download, Fastboot ve TWRP eylemleri.", delegate { YenidenBaslatMenu(); });
        AracKarti(akis, Tema.IkonYenile, "Reklam Engelleme (DNS)", "Mevcut özel DNS durumunu gösterir; tıklayınca açar (dns.adguard.com) veya kapatır.", delegate { DnsToggle(); });
        AracKarti(akis, Tema.IkonDosya, "Sparse imaj dönüştür", "Sparse <-> ham imaj (simg2img / img2simg).", delegate { SparseDonustur(); });
        AracKarti(akis, Tema.IkonDosya, "Boot imajı incele", "boot/recovery img aç: kernel, ramdisk, dtb (boot editor).", delegate { BootImajIncele(); });
        AracKarti(akis, Tema.IkonDosya, "Boot imajı paketle", "Düzenlenen imajı yeniden paketle (boot editor).", delegate { BootImajPaketle(); });
        AracKarti(akis, Tema.IkonDosya, "Payload.bin çıkar (OTA)", "OTA payload.bin içindeki bölümleri çıkar.", delegate { PayloadCikar(); });
        AracKarti(akis, Tema.IkonDosya, "TWRP: Yedekle", "TWRP nandroid yedeğini bulup PC'ye çeker (TWRP modu gerekir).", delegate { KurtarmaYedekle(); });
        AracKarti(akis, Tema.IkonDosya, "TWRP: Cache temizle", "Recovery modunda /cache içeriğini siler.", delegate { KurtarmaCacheTemizle(); });
        AracKarti(akis, Tema.IkonDosya, "TWRP: Dosya yükle", "ZIP/IMG seçer; IMG ise boot/recovery hedefini sorar, /sdcard/Download'a gönderir.", delegate { KurtarmaDosyaYukle(); });
        AracKarti(akis, Tema.IkonPaket, "Uygulamalar (APK)", "Kurulu uygulamalar: APK/veri yedekle, ikonlar, detay, toplu yedek.", delegate { Uygulamalar(); });
        AracKarti(akis, Tema.IkonHesap, "Hesaplar", "Hesap listesi; root ile hesap veritabanını yedekle/geri yükle.", delegate { Hesaplar(); });
        AracKarti(akis, Tema.IkonArac, "Gizli kodlar", "Test/diagnostik kodlarını (ör. *#0*#) telefonun arama ekranına gönderir.", delegate { GizliKodlar(); });
        AracKarti(akis, Tema.IkonUygulama, "Ekran görüntüsü al", "Ekranı PNG olarak kaydeder ve açar.", delegate { EkranGoruntusu(); });
        AracKarti(akis, Tema.IkonUygulama, "Ekran yansıt (scrcpy)", "Telefon ekranını PC'de gösterir/kontrol eder (projede scrcpy hazır).", delegate { ScrcpyCalistir(); });
        AracKarti(akis, Tema.IkonCihaz, "Firmware bilgisi sorgula", "FUS'tan son firmware sürümünü sorgular (ağ erişimi gerekir).", delegate { FirmwareBilgi(); });
        AracKarti(akis, Tema.IkonCihaz, "USB hata ayıklama rehberi", "Cihaz görünmüyorsa adım adım çözüm.", delegate { UsbRehberi(); });
        AracKarti(akis, Tema.IkonDosya, "samfw.com'da firmware ara", "Tarayıcıda samfw.com firmware sayfasını açar.", delegate { FirmwareSiteAc(); });
        AracKarti(akis, Tema.IkonYenile, "Animasyonları kapat (0x)", "Animasyon ölçeğini 0x yapar (en hızlı, animasyon yok).", delegate { AnimasyonAyarla(0); });
        AracKarti(akis, Tema.IkonYenile, "Animasyonları hızlandır (0.5x)", "Animasyon ölçeğini 0.5x yapar (daha çevik his).", delegate { AnimasyonAyarla(0.5); });
        AracKarti(akis, Tema.IkonYenile, "Animasyonları fabrikaya döndür (1x)", "Animasyon ölçeğini 1x yapar (varsayılan).", delegate { AnimasyonAyarla(1); });
    }

    int aracRenkSayac = 0;
    Color[] aracRenkleri = { Tema.Vurgu, Tema.Basari, Tema.Uyari, Tema.Hata, Color.FromArgb(123, 97, 255), Color.FromArgb(0, 150, 136) };
    ToolTip aracIpucu;

    void AracKarti(FlowLayoutPanel pnl, string ikon, string baslik, string aciklama, Action islem)
    {
        Color renk = aracRenkleri[aracRenkSayac++ % aracRenkleri.Length];
        var kart = new KartPanel { Width = 246, Height = 126, Margin = new Padding(0, 0, 10, 10), BackColor = Tema.Yuzey, Cursor = Cursors.Hand };
        var lIkon = new Label { Text = ikon, Font = Tema.FontIkon, AutoSize = true, Location = new Point(14, 14), ForeColor = renk, BackColor = Color.Transparent };
        var lBas = new Label { Text = Dil.Cevir(baslik), Font = Tema.FontAltBaslik, AutoSize = false, Width = 210, Height = 20, Location = new Point(44, 12), AutoEllipsis = true, BackColor = Color.Transparent };
        var lAck = new Label { Text = aciklama, Font = Tema.FontKucuk, AutoSize = false, Width = 214, Height = 60, Location = new Point(14, 44), Tag = "alt", BackColor = Color.Transparent };
        kart.Controls.Add(lIkon);
        kart.Controls.Add(lBas);
        kart.Controls.Add(lAck);
        kart.Paint += delegate(object s, PaintEventArgs pe)
        {
            pe.Graphics.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
            using (var b = new SolidBrush(renk))
            using (var yol = Tema.Yuvarlak(new Rectangle(14, kart.Height - 10, kart.Width - 28, 3), 1))
                pe.Graphics.FillPath(b, yol);
        };
        Action tikla = delegate { try { islem(); } catch (Exception ex) { Log("HATA: " + ex.Message); } };
        kart.Click += delegate { tikla(); };
        foreach (Control k in kart.Controls)
        {
            k.Cursor = Cursors.Hand;
            k.Click += delegate { tikla(); };
            if (aracIpucu != null) aracIpucu.SetToolTip(k, aciklama);
        }
        if (aracIpucu != null) aracIpucu.SetToolTip(kart, aciklama);
        pnl.Controls.Add(kart);
    }

    // =====================================================================
    //  AYARLAR EKRANI
    // =====================================================================
    void KurAyarlarEkrani()
    {
        var p = ekranlar["ayarlar"];
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        p.Controls.Add(akis);

        var gorunum = new KartPanel { Width = 620, Height = 170, Margin = new Padding(0, 0, 0, 10), BackColor = Tema.Yuzey };
        gorunum.Controls.Add(new Label { Text = "Görünüm", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 12) });
        rbAcik = new RadioButton { Text = "Açık tema", Location = new Point(18, 44), AutoSize = true, Checked = !Tema.Koyu };
        rbKoyu = new RadioButton { Text = "Koyu tema", Location = new Point(18, 72), AutoSize = true, Checked = Tema.Koyu };
        var cbOtoCoz = new CheckBox { Text = "Cihaz bağlanınca son çözünürlüğü uygula", Location = new Point(18, 102), AutoSize = true, Checked = (Tema.Ayarlar.ContainsKey("otoCoz") && Tema.Ayarlar["otoCoz"] == "1") };
        cbOtoCoz.CheckedChanged += delegate
        {
            Tema.Ayarlar["otoCoz"] = cbOtoCoz.Checked ? "1" : "0";
            Tema.AyarlariKaydet(KOK);
            Toast(cbOtoCoz.Checked ? "Otomatik çözünürlük açık." : "Otomatik çözünürlük kapalı.", Tema.Vurgu);
        };
        rbAcik.CheckedChanged += delegate { if (rbAcik.Checked) TemaDegistir(false); };
        rbKoyu.CheckedChanged += delegate { if (rbKoyu.Checked) TemaDegistir(true); };
        gorunum.Controls.Add(rbAcik);
        gorunum.Controls.Add(rbKoyu);
        gorunum.Controls.Add(cbOtoCoz);
        akis.Controls.Add(gorunum);

        var dilKart = new KartPanel { Width = 620, Height = 118, Margin = new Padding(0, 0, 0, 10), BackColor = Tema.Yuzey };
        dilKart.Controls.Add(new Label { Text = "Dil / Language", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 12) });
        var rbTr = new RadioButton { Text = "Türkçe", Left = 18, Top = 44, AutoSize = true, Checked = Dil.Secili == "tr" };
        var rbEn = new RadioButton { Text = "English", Left = 110, Top = 44, AutoSize = true, Checked = Dil.Secili == "en" };
        dilKart.Controls.Add(rbTr);
        dilKart.Controls.Add(rbEn);
        dilKart.Controls.Add(new Label { Text = "Değişiklik yeniden başlatınca uygulanır.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(18, 76), Tag = "alt" });
        rbTr.CheckedChanged += delegate { if (rbTr.Checked) DilDegistir("tr"); };
        rbEn.CheckedChanged += delegate { if (rbEn.Checked) DilDegistir("en"); };
        akis.Controls.Add(dilKart);

        var hakkinda = new KartPanel { Width = 620, Height = 168, Margin = new Padding(0, 0, 0, 10), BackColor = Tema.Yuzey };
        hakkinda.Controls.Add(new Label { Text = Surum.Etiket, Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 12) });
        hakkinda.Controls.Add(new Label { Text = "C# WinForms · .NET Framework 4.x · adb tabanlı", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 38), Tag = "alt" });
        hakkinda.Controls.Add(new Label { Text = "Geliştirici: skizilisik   ·   Lisans: GPL-3.0", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 58), Tag = "alt" });
        hakkinda.Controls.Add(new Label { Text = "Geliştirme aşamasında - deneysel özellikler var; işlem öncesi yedek alın.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 78), Tag = "risk", ForeColor = Tema.Uyari });
        hakkinda.Controls.Add(new Label { Text = "Klasör: " + KOK, Font = Tema.FontKucuk, AutoSize = false, Width = 560, Height = 18, Location = new Point(14, 98), AutoEllipsis = true, Tag = "alt" });
        var btnKlasor = new IkincilButon { Text = "Klasörü aç", Width = 90, Height = 28, Location = new Point(14, 124) };
        btnKlasor.Click += delegate { try { Process.Start("explorer.exe", KOK); } catch { } };
        hakkinda.Controls.Add(btnKlasor);
        var btnGuncelle = new IkincilButon { Text = "Güncelleme kontrolü", Width = 130, Height = 28, Location = new Point(110, 124) };
        btnGuncelle.Click += delegate { KendiniGuncelleKontrol(); };
        hakkinda.Controls.Add(btnGuncelle);
        akis.Controls.Add(hakkinda);

        var veri = new KartPanel { Width = 620, Height = 152, Margin = new Padding(0, 0, 0, 10), BackColor = Tema.Yuzey };
        veri.Controls.Add(new Label { Text = "Veri ve yedekler", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 12) });
        veri.Controls.Add(new Label { Text = "Yedekler: " + Path.Combine(KOK, "backup"), Font = Tema.FontKucuk, AutoSize = false, Width = 560, Height = 18, Location = new Point(14, 38), AutoEllipsis = true, Tag = "alt" });
        veri.Controls.Add(new Label { Text = "Profiller: " + Path.Combine(KOK, "profiles"), Font = Tema.FontKucuk, AutoSize = false, Width = 560, Height = 18, Location = new Point(14, 58), AutoEllipsis = true, Tag = "alt" });
        var cbHatirlat = new CheckBox { Text = "Günlük yedek hatırlatıcısı", Left = 18, Top = 80, AutoSize = true, Checked = (Tema.Ayarlar.ContainsKey("yedekHatirlat") && Tema.Ayarlar["yedekHatirlat"] == "1") };
        cbHatirlat.CheckedChanged += delegate
        {
            Tema.Ayarlar["yedekHatirlat"] = cbHatirlat.Checked ? "1" : "0";
            Tema.AyarlariKaydet(KOK);
            Toast(cbHatirlat.Checked ? "Günlük yedek hatırlatıcısı açık." : "Günlük yedek hatırlatıcısı kapalı.", Tema.Vurgu);
        };
        veri.Controls.Add(cbHatirlat);
        var btnYedek = new IkincilButon { Text = "Yedek klasörünü aç", Width = 150, Height = 28, Location = new Point(14, 108) };
        btnYedek.Click += delegate { try { Directory.CreateDirectory(Path.Combine(KOK, "backup")); Process.Start("explorer.exe", Path.Combine(KOK, "backup")); } catch { } };
        veri.Controls.Add(btnYedek);
        akis.Controls.Add(veri);
    }

    void DilDegistir(string dil)
    {
        Dil.Ayarla(dil, KOK);
        Toast(dil == "en" ? "Language saved - restart to apply." : "Dil kaydedildi - yeniden başlatınca uygulanır.", Tema.Vurgu);
    }

    void TemaDegistir(bool koyu)
    {
        if (temaIsleniyor) return;
        temaIsleniyor = true;
        try
        {
            Tema.Koyu = koyu;
            Tema.AyarlariKaydet(KOK);
            Tema.Uygula(this);
            if (rbAcik != null) rbAcik.Checked = !koyu;
            if (rbKoyu != null) rbKoyu.Checked = koyu;
            if (btnTema != null) btnTema.Text = koyu ? "Açık tema" : "Koyu tema";
            if (lblUyari != null)
            {
                lblUyari.BackColor = koyu ? Color.FromArgb(54, 45, 18) : Color.FromArgb(255, 250, 230);
                lblUyari.ForeColor = koyu ? Color.FromArgb(255, 210, 120) : Color.FromArgb(140, 40, 20);
            }
            if (durumLabel != null) durumLabel.ForeColor = Tema.Metin;
            if (pnlIcerik != null) pnlIcerik.Invalidate(true);
            DetayGoster11();
            Invalidate(true);
        }
        finally { temaIsleniyor = false; }
    }

    // =====================================================================
    //  TOAST
    // =====================================================================
    void Toast(string mesaj, Color renk)
    {
        if (pnlToast == null) return;
        lblToast.Text = Tema.Baslik(mesaj);
        int gen = TextRenderer.MeasureText(lblToast.Text, lblToast.Font).Width + 34;
        pnlToast.Width = Math.Max(220, Math.Min(640, gen));
        pnlToast.BackColor = Tema.Karistir(Tema.Yuzey, renk, 0.22);
        lblToast.ForeColor = renk;
        pnlToast.Visible = true;
        pnlToast.BringToFront();
        KonumlanToast();
        toastTimer.Stop();
        toastTimer.Start();
    }

    void KonumlanToast()
    {
        if (pnlToast == null) return;
        pnlToast.Location = new Point(Math.Max(8, ClientSize.Width - pnlToast.Width - 26), 14);
    }

    // =====================================================================
    //  PROFIL SABLONLARI
    // =====================================================================
    void ProfilleriDoldur()
    {
        if (cbProfil == null) return;
        cbProfil.Items.Clear();
        string dir = Path.Combine(KOK, "profiles");
        if (Directory.Exists(dir))
            foreach (var d in Directory.GetFiles(dir, "*.json").OrderBy(x => x))
                cbProfil.Items.Add(Path.GetFileNameWithoutExtension(d));
        if (cbProfil.Items.Count > 0) cbProfil.SelectedIndex = 0;
    }

    void ProfilKaydet()
    {
        var isaret = entries.Where(e => e.Hedef != e.On).ToList();
        if (isaret.Count == 0) { Toast("Kaydedilecek işaret yok.", Tema.Uyari); return; }
        string ad = InputBox("Profil adı:", "Profil kaydet", "profil");
        if (string.IsNullOrEmpty(ad)) return;
        string dir = Path.Combine(KOK, "profiles");
        Directory.CreateDirectory(dir);
        var liste = isaret.Select(e => new Dictionary<string, object> { { "pkg", e.PkgName }, { "hedef", e.Hedef } }).ToList();
        string dosya = Path.Combine(dir, Regex.Replace(ad, "[^\\w\\s-]+", "_").Trim() + ".json");
        File.WriteAllText(dosya, new JavaScriptSerializer().Serialize(liste), new UTF8Encoding(false));
        ProfilleriDoldur();
        Toast("Profil kaydedildi: " + ad, Tema.Basari);
    }

    void ProfilYukle()
    {
        string ad = cbProfil == null ? null : cbProfil.SelectedItem as string;
        if (ad == null) { Toast("Kayıtlı profil yok.", Tema.Uyari); return; }
        string dosya = Path.Combine(KOK, "profiles", ad + ".json");
        if (!File.Exists(dosya)) { Toast("Profil bulunamadı: " + ad, Tema.Hata); return; }
        var veri = new JavaScriptSerializer().Deserialize<List<Dictionary<string, object>>>(File.ReadAllText(dosya, Encoding.UTF8));
        int adet = 0;
        foreach (var v in veri)
        {
            string pkg = v["pkg"].ToString();
            bool hedef = Convert.ToBoolean(v["hedef"]);
            foreach (var e in entries)
                if (e.PkgName == pkg && e.On != hedef) { e.Hedef = hedef; adet++; }
        }
        PaketleriDoldur11();
        Toast(adet + " paket işaretlendi. Uygula ile uygula.", Tema.Vurgu);
    }

    void ProfilSil()
    {
        string ad = cbProfil == null ? null : cbProfil.SelectedItem as string;
        if (ad == null) return;
        if (MessageBox.Show("\"" + ad + "\" profili silinsin mi?", "Profil sil", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try { File.Delete(Path.Combine(KOK, "profiles", ad + ".json")); } catch { }
        ProfilleriDoldur();
        Toast("Profil silindi: " + ad, Tema.Uyari);
    }

    // =====================================================================
    //  KOMUT PALETI
    // =====================================================================
    void KomutlariKur()
    {
        komutlar = new List<Komut>();
        komutlar.Add(new Komut("Cihazları yenile (F5)", CihazlariYenile));
        komutlar.Add(new Komut("Değişiklikleri uygula (Ctrl+Enter)", Uygula));
        komutlar.Add(new Komut("Tüm reklamları kapat", TumReklamlar));
        komutlar.Add(new Komut("Seçim kaydet (eski)", SecimKaydet));
        komutlar.Add(new Komut("Seçim yükle (eski)", SecimYukle));
        komutlar.Add(new Komut("Çözünürlük ayarla", CozunurlukDialog));
        komutlar.Add(new Komut("Yazı boyutu", YaziDialog));
        komutlar.Add(new Komut("AOD aç/kapat", delegate { AodDress(true); }));
        komutlar.Add(new Komut("Dressroom aç/kapat", delegate { AodDress(false); }));
        komutlar.Add(new Komut("Cihaz durumu", CihazDurumu));
        komutlar.Add(new Komut("Yeniden başlat menüsü", YenidenBaslatMenu));
        komutlar.Add(new Komut("TWRP: dosya yükle", KurtarmaDosyaYukle));
        komutlar.Add(new Komut("TWRP: yedekle", KurtarmaYedekle));
        komutlar.Add(new Komut("TWRP: cache temizle", KurtarmaCacheTemizle));
        komutlar.Add(new Komut("Uygulamalar (APK)", UygulamalarGom));
        komutlar.Add(new Komut("Hesaplar", HesaplarGom));
        komutlar.Add(new Komut("Ekran: Cihazlar", delegate { EkranSec("cihazlar"); }));
        komutlar.Add(new Komut("Ekran: Paketler", delegate { EkranSec("paketler"); }));
        komutlar.Add(new Komut("Ekran: Araçlar", delegate { EkranSec("araclar"); }));
        komutlar.Add(new Komut("Ekran: Cihaz Kimliği Değiştir", delegate { EkranSec("twrpkimlik"); }));
        komutlar.Add(new Komut("Kimlik: hedefi uygula (onaylı)", KimUygula));
        komutlar.Add(new Komut("Tema değiştir", delegate { TemaDegistir(!Tema.Koyu); }));
        komutlar.Add(new Komut("Logu temizle", delegate { txtLog.Clear(); }));
        komutlar.Add(new Komut("Logu kopyala", delegate { try { Clipboard.SetText(txtLog.Text); } catch { } }));
        komutlar.Add(new Komut("Profil kaydet", ProfilKaydet));
        komutlar.Add(new Komut("Profil yükle", ProfilYukle));
    }

    void KomutPaletiAc()
    {
        if (komutlar == null) KomutlariKur();
        var f = new Form
        {
            Text = "Komut Paleti",
            Width = 540,
            Height = 420,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            ShowInTaskbar = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin,
            KeyPreview = true
        };
        var tb = new TextBox { Dock = DockStyle.Top, Font = new Font("Segoe UI", 11f), BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        var lb = new ListBox { Dock = DockStyle.Fill, BorderStyle = BorderStyle.None, Font = Tema.FontGovde, IntegralHeight = false, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        f.Controls.Add(lb);
        f.Controls.Add(tb);
        Action doldur = delegate
        {
            string q = tb.Text.Trim().ToLowerInvariant();
            lb.BeginUpdate();
            lb.Items.Clear();
            foreach (var k in komutlar)
                if (q.Length == 0 || k.Ad.ToLowerInvariant().Contains(q)) lb.Items.Add(k);
            lb.EndUpdate();
            if (lb.Items.Count > 0) lb.SelectedIndex = 0;
        };
        tb.TextChanged += delegate { doldur(); };
        Action calistir = delegate
        {
            var k = lb.SelectedItem as Komut;
            if (k == null) return;
            f.Close();
            try { k.Islem(); } catch (Exception ex) { Log("HATA: " + ex.Message); }
        };
        tb.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; calistir(); }
            else if (e.KeyCode == Keys.Down)
            {
                e.SuppressKeyPress = true;
                if (lb.Items.Count > 0) lb.SelectedIndex = Math.Min(lb.SelectedIndex + 1, lb.Items.Count - 1);
            }
            else if (e.KeyCode == Keys.Up)
            {
                e.SuppressKeyPress = true;
                if (lb.Items.Count > 0) lb.SelectedIndex = Math.Max(lb.SelectedIndex - 1, 0);
            }
            else if (e.KeyCode == Keys.Escape) f.Close();
        };
        lb.DoubleClick += delegate { calistir(); };
        doldur();
        f.ShowDialog(this);
    }

    // =====================================================================
    //  APK SURUKLE-BIRAK / KUR
    // =====================================================================
    bool ApkKur(string dosya)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Hata); Log("APK kurulum: cihaz seçilmedi."); return false; }
        bool apk = dosya.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);
        bool apks = dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase);
        if (!apk && !apks) { Toast("Yalnızca .apk / .apks sürükleyebilirsiniz.", Tema.Uyari); return false; }
        if (MessageBox.Show(Path.GetFileName(dosya) + "\n\n" + secilen.Serial + " cihazına kurulsun mu?", "APK kur", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return false;
        string ozet = "";
        if (apks)
        {
            string gecici = Path.Combine(Path.GetTempPath(), "gsm_apks_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(gecici);
            try
            {
                ZipFile.ExtractToDirectory(dosya, gecici);
                var apklar = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).ToList();
                if (apklar.Count == 0) { Toast("APKS içinde APK yok.", Tema.Hata); return false; }
                var args = new List<string> { "-s", secilen.Serial, "install-multiple" };
                args.AddRange(apklar);
                ozet = string.Join(" | ", RunAdb(args.ToArray()).Where(x => !string.IsNullOrEmpty(x)));
            }
            catch (Exception ex) { Toast("APKS açma hatası.", Tema.Hata); Log("APKS açma hatası: " + ex.Message); return false; }
            finally { try { Directory.Delete(gecici, true); } catch { } }
        }
        else
        {
            ozet = string.Join(" | ", RunAdb("-s", secilen.Serial, "install", "-r", dosya).Where(x => !string.IsNullOrEmpty(x)));
        }
        Log("APK kurulum: " + ozet);
        bool tamam = ozet.ToLowerInvariant().Contains("success");
        Toast(tamam ? "APK kuruldu." : "Kurulum tamamlanmadı (logu kontrol et).", tamam ? Tema.Basari : Tema.Uyari);
        PaketleriYukle();
        return tamam;
    }

    // =====================================================================
    //  YEDEK ONIZLEME
    // =====================================================================
    bool YedekOnizle(List<GuiEnt> plan)
    {
        var f = new Form
        {
            Text = "Değişiklik önizlemesi",
            Width = 560,
            Height = 500,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(12) };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        f.Controls.Add(yer);

        var ust = new Label
        {
            Dock = DockStyle.Fill,
            BackColor = Color.Transparent,
            Text = "Aşağıdaki " + plan.Count + " paket değişecek. Uygula öncesi otomatik yedek alınacak.\nYedek: yedek\\<Marka>\\<SN>_<Model>\\paket_degisikligi_<zaman>.txt"
        };
        yer.Controls.Add(ust, 0, 0);

        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        lv.Columns.Add("Paket", 380);
        lv.Columns.Add("İşlem", 130);
        foreach (var e in plan)
        {
            var it = new ListViewItem(e.Label);
            it.SubItems.Add(e.Hedef ? "AÇILACAK" : "KAPATILACAK");
            it.ForeColor = e.Hedef ? Tema.Basari : Tema.Uyari;
            lv.Items.Add(it);
        }
        yer.Controls.Add(lv, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 8, 0, 0) };
        var evet = new VurguButon { Text = "Yedekle ve uygula", Width = 150, DialogResult = DialogResult.OK };
        var hayir = new IkincilButon { Text = "Vazgeç", Width = 90, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(evet);
        alt.Controls.Add(hayir);
        yer.Controls.Add(alt, 0, 2);
        f.AcceptButton = evet;
        f.CancelButton = hayir;
        return f.ShowDialog(this) == DialogResult.OK;
    }

    // =====================================================================
    //  GOMULU EKRANLAR (ayri pencere yerine icerik alaninda, sekme gibi)
    // =====================================================================
    void UygulamalarGom()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (gomuluApp == null || gomuluApp.IsDisposed || gomuluAppSeri != secilen.Serial)
        {
            GomuluTemizle("uygulamalar", ref gomuluApp, ref gomuluAppSeri);
            var f = new AppForm(KOK, secilen.Serial, ApkYukleSurukle);
            Gom(f, "uygulamalar");
            gomuluApp = f;
            gomuluAppSeri = secilen.Serial;
        }
        EkranSec("uygulamalar");
    }

    void HesaplarGom()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (gomuluHesap == null || gomuluHesap.IsDisposed || gomuluHesapSeri != secilen.Serial)
        {
            GomuluTemizle("hesaplar", ref gomuluHesap, ref gomuluHesapSeri);
            var f = new HesapForm(KOK, secilen.Serial);
            Gom(f, "hesaplar");
            gomuluHesap = f;
            gomuluHesapSeri = secilen.Serial;
        }
        EkranSec("hesaplar");
    }

    void Gom(Form f, string ekran)
    {
        f.TopLevel = false;
        f.FormBorderStyle = FormBorderStyle.None;
        f.Dock = DockStyle.Fill;
        f.FormClosed += delegate
        {
            try { var y = GomYer(ekran); if (y != null) y.Controls.Remove(f); } catch { }
            if (gomuluApp == f) { gomuluApp = null; gomuluAppSeri = null; }
            if (gomuluHesap == f) { gomuluHesap = null; gomuluHesapSeri = null; }
        };
        var yer = GomYer(ekran);
        if (yer == null) return;
        yer.Controls.Add(f);
        f.Show();
        Tema.Uygula(f);
        if (ekran == "uygulamalar")
        {
            SurukleBirak(f, ApkYukleSurukle);
            foreach (Control k in TumKontroller(f)) SurukleBirak(k, ApkYukleSurukle);
        }
    }

    void GomuluTemizle(string ekran, ref Form gomulu, ref string seri)
    {
        if (gomulu != null)
        {
            try { gomulu.Dispose(); } catch { }
            gomulu = null;
        }
        seri = null;
        var yer = GomYer(ekran);
        if (yer != null)
        {
            while (yer.Controls.Count > 0) yer.Controls[0].Dispose();
        }
    }

    Panel GomYer(string ekran)
    {
        if (ekran == "uygulamalar" && pnlUygulamaGom != null) return pnlUygulamaGom;
        Panel p;
        return ekranlar.TryGetValue(ekran, out p) ? p : null;
    }

    void GomuluCihazDegisti()
    {
        bool uyg = aktifEkran == "uygulamalar";
        bool hes = aktifEkran == "hesaplar";
        GomuluTemizle("uygulamalar", ref gomuluApp, ref gomuluAppSeri);
        GomuluTemizle("hesaplar", ref gomuluHesap, ref gomuluHesapSeri);
        if (uyg) UygulamalarGom();
        else if (hes) HesaplarGom();
    }

    // =====================================================================
    //  APK YUKLEME ALANI (Uygulamalar ekraninin ustu)
    // =====================================================================
    void KurUygulamaEkrani()
    {
        var p = ekranlar["uygulamalar"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.Controls.Add(yer);

        apkKarti = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var baslik = new Label { Text = "APK Yükle", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) };
        var ipucu = new Label { Text = "APK/APKS dosyasını bu alana sürükleyip bırakın; ardından Uygula ile kurun.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 32), Tag = "alt" };
        lblApkBekleyen = new Label { Text = "Bekleyen dosya yok.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 56), ForeColor = Tema.AltMetin };
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 200, Padding = new Padding(0, 10, 8, 0) };
        btnApkSec = new IkincilButon { Text = "Gözat", Width = 86, Height = 28 };
        btnApkSec.Click += delegate { ApkSecDialog(); };
        btnApkTemizle = new IkincilButon { Text = "Temizle", Width = 80, Height = 28, Enabled = false };
        btnApkTemizle.Click += delegate { apkBekleyen = ""; ApkAlaniniGuncelle(); };
        sag.Controls.Add(btnApkSec);
        sag.Controls.Add(btnApkTemizle);
        apkKarti.Controls.Add(sag);
        apkKarti.Controls.Add(baslik);
        apkKarti.Controls.Add(ipucu);
        apkKarti.Controls.Add(lblApkBekleyen);
        SurukleBirak(apkKarti, ApkYukleSurukle);
        SurukleBirak(lblApkBekleyen, ApkYukleSurukle);
        yer.Controls.Add(apkKarti, 0, 0);

        pnlUygulamaGom = new Panel { Dock = DockStyle.Fill, BackColor = Color.Transparent };
        yer.Controls.Add(pnlUygulamaGom, 0, 1);
    }

    void ApkSecDialog()
    {
        var ofd = new OpenFileDialog { Filter = "APK / APKS|*.apk;*.apks|Tüm dosyalar|*.*", Title = "Kurulacak APK/APKS seçin" };
        if (ofd.ShowDialog(this) == DialogResult.OK) ApkYukleSurukle(ofd.FileName);
    }

    void ApkYukleSurukle(string dosya)
    {
        if (string.IsNullOrEmpty(dosya)) return;
        bool apk = dosya.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);
        bool apks = dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase);
        if (!apk && !apks) { Toast("Yalnızca .apk / .apks bırakabilirsiniz.", Tema.Uyari); return; }
        apkBekleyen = dosya;
        ApkAlaniniGuncelle();
        Toast("APK hazır: " + Path.GetFileName(dosya) + " · Uygula ile kur.", Tema.Vurgu);
    }

    void ApkAlaniniGuncelle()
    {
        if (lblApkBekleyen != null)
        {
            lblApkBekleyen.Text = apkBekleyen.Length == 0 ? "Bekleyen dosya yok." : "Bekleyen: " + Path.GetFileName(apkBekleyen) + "   ·   Uygula ile kur";
            lblApkBekleyen.ForeColor = apkBekleyen.Length == 0 ? Tema.AltMetin : Tema.Vurgu;
        }
        if (btnApkTemizle != null) btnApkTemizle.Enabled = apkBekleyen.Length > 0;
        EkranSec(aktifEkran);
    }

    void SurukleBirak(Control c, Action<string> islem)
    {
        if (c == null) return;
        c.AllowDrop = true;
        c.DragEnter += delegate(object s, DragEventArgs de)
        {
            de.Effect = de.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
        };
        c.DragDrop += delegate(object s, DragEventArgs de)
        {
            var d = de.Data.GetData(DataFormats.FileDrop) as string[];
            if (d != null && d.Length > 0) islem(d[0]);
        };
    }

    IEnumerable<Control> TumKontroller(Control c)
    {
        foreach (Control k in c.Controls)
        {
            yield return k;
            foreach (var alt in TumKontroller(k)) yield return alt;
        }
    }

    // Acilan tum diyaloglari Ingilizce'ye cevir (her form icin bir kez)
    void DilGozcuBaslat()
    {
        Application.Idle += delegate
        {
            if (Dil.Secili != "en") return;
            foreach (Form f in Application.OpenForms)
            {
                if (f == this) continue;
                if ((f.Tag as string) == "dil_ok") continue;
                f.Tag = "dil_ok";
                CevirForm(f);
            }
        };
    }

    void CevirForm(Form f)
    {
        foreach (Control c in TumKontroller(f))
        {
            if ((c is Button || c is Label || c is CheckBox || c is RadioButton) && !string.IsNullOrEmpty(c.Text))
                c.Text = Dil.Cevir(c.Text);
            var lv = c as ListView;
            if (lv != null)
                foreach (ColumnHeader ch in lv.Columns) ch.Text = Dil.Cevir(ch.Text);
        }
        f.Text = Dil.Cevir(f.Text);
    }

    // =====================================================================
    //  APK DUZENLE / ANALIZ EKRANI
    // =====================================================================
    void KurApkDuzenleEkrani()
    {
        var p = ekranlar["apkduzenle"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var baslik = new Label { Text = "APK Düzenle / Analiz", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) };
        var ipucu = new Label { Text = "APK/APKS seçin veya sürükleyip bırakın: izinler, reklam SDK'ları, izleyiciler, ABI ve imza bilgisi çıkar.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 32), Tag = "alt" };
        lblDuzenlenenApk = new Label { Text = "Dosya seçilmedi.", Font = Tema.FontKucuk, AutoSize = false, Width = 600, Height = 18, Location = new Point(14, 56), ForeColor = Tema.AltMetin, AutoEllipsis = true };
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 200, Padding = new Padding(0, 10, 8, 0) };
        var btnSec = new IkincilButon { Text = "Gözat", Width = 86, Height = 28 };
        btnSec.Click += delegate { ApkDuzenleSecDialog(); };
        var btnTemizle = new IkincilButon { Text = "Temizle", Width = 80, Height = 28 };
        btnTemizle.Click += delegate
        {
            duzenlenenApk = "";
            if (lblDuzenlenenApk != null) lblDuzenlenenApk.Text = "Dosya seçilmedi.";
            if (txtApkRapor != null) txtApkRapor.Text = "Bir APK seçin veya sürükleyip bırakın.";
        };
        sag.Controls.Add(btnSec);
        sag.Controls.Add(btnTemizle);
        kart.Controls.Add(sag);
        kart.Controls.Add(baslik);
        kart.Controls.Add(ipucu);
        kart.Controls.Add(lblDuzenlenenApk);
        SurukleBirak(kart, ApkDuzenleSurukle);
        SurukleBirak(lblDuzenlenenApk, ApkDuzenleSurukle);
        yer.Controls.Add(kart, 0, 0);

        var raporKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey, Padding = new Padding(10) };
        txtApkRapor = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None, Text = "Bir APK seçin veya sürükleyip bırakın." };
        raporKart.Controls.Add(txtApkRapor);
        SurukleBirak(txtApkRapor, ApkDuzenleSurukle);
        yer.Controls.Add(raporKart, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0) };
        var btnKur = new IkincilButon { Text = "Cihaza kur", Width = 90, Height = 28 };
        btnKur.Click += delegate { if (duzenlenenApk.Length > 0) ApkKur(duzenlenenApk); else Toast("Önce APK seçin.", Tema.Uyari); };
        var btnDuzenle = new IkincilButon { Text = "Düzenle (APKEditor)", Width = 120, Height = 28 };
        btnDuzenle.Click += delegate { ApkEditorAc(); };
        var btnDerle = new IkincilButon { Text = "Derle", Width = 60, Height = 28 };
        btnDerle.Click += delegate { ApkEditorDerle(); };
        var btnSmaliAc = new IkincilButon { Text = "Smali aç", Width = 84, Height = 28 };
        btnSmaliAc.Click += delegate { SmaliAc(); };
        var btnSmaliDerle = new IkincilButon { Text = "Smali derle", Width = 96, Height = 28 };
        btnSmaliDerle.Click += delegate { SmaliDerle(); };
        var btnImzala = new IkincilButon { Text = "İmzala", Width = 64, Height = 28 };
        btnImzala.Click += delegate { Imzala(); };
        var btnGeri = new IkincilButon { Text = "APKS geri yükle", Width = 110, Height = 28 };
        btnGeri.Click += delegate { ApksGeriYukle(); };
        var btnKlasor = new IkincilButon { Text = "Klasörü aç", Width = 86, Height = 28 };
        btnKlasor.Click += delegate
        {
            if (sonDuzenlemeKlasoru.Length > 0 && Directory.Exists(sonDuzenlemeKlasoru)) { try { Process.Start("explorer.exe", sonDuzenlemeKlasoru); } catch { } }
            else Toast("Henüz düzenleme klasörü yok - önce Düzenle/Smali aç.", Tema.Uyari);
        };
        var btnKopyala = new IkincilButon { Text = "Raporu kopyala", Width = 100, Height = 28 };
        btnKopyala.Click += delegate { try { Clipboard.SetText(txtApkRapor.Text); Toast("Rapor kopyalandı.", Tema.Basari); } catch { } };
        var btnImza = new IkincilButon { Text = "İmza karşılaştır", Width = 110, Height = 28 };
        btnImza.Click += delegate { ImzaKarsilastir(); };
        var btnJadx = new IkincilButon { Text = "Dekompile (jadx)", Width = 120, Height = 28 };
        btnJadx.Click += delegate { JadxDekompile(); };
        var btnKars = new IkincilButon { Text = "APK karşılaştır", Width = 110, Height = 28 };
        btnKars.Click += delegate { ApkKarsilastir(); };
        alt.Controls.Add(btnKur);
        alt.Controls.Add(btnDuzenle);
        alt.Controls.Add(btnDerle);
        alt.Controls.Add(btnSmaliAc);
        alt.Controls.Add(btnSmaliDerle);
        alt.Controls.Add(btnImzala);
        alt.Controls.Add(btnGeri);
        alt.Controls.Add(btnKlasor);
        alt.Controls.Add(btnKopyala);
        alt.Controls.Add(btnImza);
        alt.Controls.Add(btnJadx);
        alt.Controls.Add(btnKars);
        yer.Controls.Add(alt, 0, 2);
    }

    void ApkDuzenleSecDialog()
    {
        var ofd = new OpenFileDialog { Filter = "APK / APKS|*.apk;*.apks|Tüm dosyalar|*.*", Title = "İncelenecek APK/APKS seçin" };
        if (ofd.ShowDialog(this) == DialogResult.OK) ApkDuzenleSurukle(ofd.FileName);
    }

    void ApkDuzenleSurukle(string dosya)
    {
        if (string.IsNullOrEmpty(dosya) || !File.Exists(dosya)) return;
        bool apk = dosya.EndsWith(".apk", StringComparison.OrdinalIgnoreCase);
        bool apks = dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase);
        if (!apk && !apks) { Toast("Yalnızca .apk / .apks inceleyebilirsiniz.", Tema.Uyari); return; }
        duzenlenenApk = dosya;
        if (lblDuzenlenenApk != null) lblDuzenlenenApk.Text = Path.GetFileName(dosya);
        ApkDuzenleRapor();
    }

    void ApkDuzenleRapor()
    {
        if (txtApkRapor == null) return;
        if (duzenlenenApk.Length == 0 || !File.Exists(duzenlenenApk)) { txtApkRapor.Text = "Bir APK seçin veya sürükleyip bırakın."; return; }
        Cursor = Cursors.WaitCursor;
        try
        {
            string incelenecek = duzenlenenApk;
            string gecici = null;
            if (duzenlenenApk.EndsWith(".apks", StringComparison.OrdinalIgnoreCase))
            {
                gecici = Path.Combine(Path.GetTempPath(), "gsm_analiz_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(gecici);
                ZipFile.ExtractToDirectory(duzenlenenApk, gecici);
                var ilk = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).FirstOrDefault();
                if (ilk != null) incelenecek = ilk;
            }
            var r = ApkAnaliz.Incele(incelenecek);
            txtApkRapor.Text = RaporMetni(r);
            if (gecici != null) { try { Directory.Delete(gecici, true); } catch { } }
        }
        catch (Exception ex) { txtApkRapor.Text = "HATA: " + ex.Message; }
        finally { Cursor = Cursors.Default; }
    }

    static bool TehlikeliIzin(string iz)
    {
        string[] t = { "CAMERA", "RECORD_AUDIO", "READ_SMS", "SEND_SMS", "RECEIVE_SMS", "READ_CONTACTS", "WRITE_CONTACTS", "ACCESS_FINE_LOCATION", "ACCESS_BACKGROUND_LOCATION", "READ_PHONE_STATE", "READ_CALL_LOG", "MANAGE_EXTERNAL_STORAGE", "SYSTEM_ALERT_WINDOW", "REQUEST_INSTALL_PACKAGES", "BIND_ACCESSIBILITY_SERVICE", "QUERY_ALL_PACKAGES", "POST_NOTIFICATIONS", "READ_MEDIA" };
        return t.Any(x => iz.IndexOf(x, StringComparison.OrdinalIgnoreCase) >= 0);
    }

    string RaporMetni(ApkRapor r)
    {
        var sb = new StringBuilder();
        sb.AppendLine("DOSYA");
        sb.AppendLine("  " + Path.GetFileName(r.Dosya));
        sb.AppendLine("  " + (r.Boyut / 1024.0 / 1024.0).ToString("0.0") + " MB · " + r.DosyaSayisi + " dosya · " + r.DexSayisi + " dex" + (r.KaynakVar ? " · resources.arsc" : ""));
        if (r.Hata.Length > 0) { sb.AppendLine(); sb.AppendLine("HATA: " + r.Hata); }
        sb.AppendLine();
        sb.AppendLine("PAKET");
        sb.AppendLine("  Ad: " + r.PaketAdi);
        sb.AppendLine("  Sürüm: " + r.SurumAdi + " (" + r.SurumKodu + ")");
        sb.AppendLine("  Min SDK: " + (r.MinSdk < 0 ? "-" : r.MinSdk.ToString()) + "   Hedef SDK: " + (r.TargetSdk < 0 ? "-" : r.TargetSdk.ToString()));
        sb.AppendLine("  İmza: " + (r.Imzalar.Count == 0 ? "META-INF imzası yok (v2/v3 imzalı olabilir)" : string.Join(", ", r.Imzalar.ToArray())));
        sb.AppendLine("  ABI: " + (r.AbiListesi.Count == 0 ? "-" : string.Join(", ", r.AbiListesi.ToArray())));
        sb.AppendLine();
        sb.AppendLine("İZİNLER (" + r.Izinler.Count + ")");
        if (r.Izinler.Count == 0) sb.AppendLine("  okunamadı / izin yok");
        foreach (var iz in r.Izinler)
            sb.AppendLine("  " + (TehlikeliIzin(iz) ? "[!] " : "    ") + iz.Replace("android.permission.", ""));
        sb.AppendLine();
        sb.AppendLine("REKLAM SDK'LARI (" + r.ReklamSdk.Count + ")");
        if (r.ReklamSdk.Count == 0) sb.AppendLine("  tespit edilmedi");
        foreach (var s in r.ReklamSdk) sb.AppendLine("  • " + s);
        sb.AppendLine();
        sb.AppendLine("İZLEME / ANALİTİK (" + r.Izleyici.Count + ")");
        if (r.Izleyici.Count == 0) sb.AppendLine("  tespit edilmedi");
        foreach (var s in r.Izleyici) sb.AppendLine("  • " + s);
        sb.AppendLine();
        sb.AppendLine("DÜZENLEME ARAÇLARI");
        sb.AppendLine("  Java: " + (KomutVar("java") ? "VAR" : "yok"));
        sb.AppendLine("  APKEditor.jar: " + (ApkEditorJar() != null ? "VAR" : "yok"));
        sb.AppendLine("  apktool (smali açma): " + (ApktoolJar() != null ? "VAR (jar)" : (KomutVar("apktool") ? "VAR" : "yok")));
        sb.AppendLine("  apksigner / uber-apk-signer (imzalama): " + (UberApkSigner() != null ? "VAR (jar)" : (KomutVar("apksigner") ? "VAR" : "yok")));
        sb.AppendLine();
        sb.AppendLine("NOTLAR");
        sb.AppendLine("  • [!] = hassas izin (kamera, mikrofon, SMS, konum vb.)");
        sb.AppendLine("  • Reklam SDK'sını kaldırmak smali düzenleme + yeniden imzalama gerektirir.");
        sb.AppendLine("  • Ücretli özellik / lisans kısıtlamalarını aşma desteği verilmez.");
        sb.AppendLine("  • En etkili reklam çözümü: Araçlar > Reklam engelleme (DNS).");
        return sb.ToString();
    }

    // =====================================================================
    //  DNS REKLAM ENGELLEME
    // =====================================================================
    void DnsToggle()
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        string mod = Shell("settings get global private_dns_mode").Trim();
        string host = Shell("settings get global private_dns_specifier").Trim();
        bool acik = mod.Equals("hostname", StringComparison.OrdinalIgnoreCase) && host.IndexOf("adguard", StringComparison.OrdinalIgnoreCase) >= 0;
        Log("DNS durumu: " + (acik ? "AÇIK" : "KAPALI") + "  (" + mod + (host.Length > 0 ? " / " + host : "") + ")");
        DnsAyarla(!acik);
    }

    void DnsAyarla(bool ac)
    {
        if (secilen == null) { Log("Önce cihaz seçin."); return; }
        string mod = Shell("settings get global private_dns_mode").Trim();
        string host = Shell("settings get global private_dns_specifier").Trim();
        string mevcut = "Mevcut: " + (mod.Length > 0 ? mod : "-") + (host.Length > 0 ? " / " + host : "");
        string soru = ac
            ? "Özel DNS ile reklam engelleme AÇILSIN mı?\ndns.adguard.com\n\n" + mevcut
            : "Özel DNS reklam engelleme KAPATILSIN mı?\n\n" + mevcut;
        if (MessageBox.Show(soru, "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Yedekle(ac ? "dns_ac" : "dns_kapat");
        if (ac)
        {
            var r1 = Invoke("settings put global private_dns_mode hostname");
            var r2 = Invoke("settings put global private_dns_specifier dns.adguard.com");
            if (r1.Ok && r2.Ok) { Log("Özel DNS açıldı: dns.adguard.com (reklam engelleme)."); Toast("Reklam engelleme açıldı (özel DNS).", Tema.Basari); }
            else
            {
                Log("HATA: DNS ayarı uygulanamadı - " + r1.Text);
                if (MessageBox.Show("DNS ayarı uygulanamadı. Telefondaki Özel DNS ayarlarını açayım mı?", "İzin reddedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    AyarlarEkraniAc("dns");
            }
        }
        else
        {
            var r = Invoke("settings put global private_dns_mode off");
            if (r.Ok) { Log("Özel DNS kapatıldı."); Toast("Reklam engelleme kapatıldı.", Tema.Uyari); }
            else
            {
                Log("HATA: DNS kapatılamadı - " + r.Text);
                if (MessageBox.Show("DNS ayarı değiştirilemedi. Telefondaki Özel DNS ayarlarını açayım mı?", "İzin reddedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                    AyarlarEkraniAc("dns");
            }
        }
    }

    // Telefonda ilgili ayar ekranini ac (izin yoksa kullanici elle degistirsin)
    void AyarlarEkraniAc(string tur)
    {
        if (secilen == null) return;
        string a = "android.settings.SETTINGS";
        if (tur == "font") a = "android.settings.DISPLAY_SETTINGS";
        else if (tur == "anim") a = "android.settings.APPLICATION_DEVELOPMENT_SETTINGS";
        else if (tur == "dns") a = "android.settings.WIRELESS_SETTINGS";
        RunAdb("-s", secilen.Serial, "shell", "am start -a " + a);
        Log("Telefonda ayar ekranı açıldı: " + a);
    }

    // =====================================================================
    //  APK DUZENLEME ARACLARI (APKEditor)
    // =====================================================================
    bool AracCalistir(string dosya, string argumanlar, out string cikti)
    {
        cikti = "";
        try
        {
            var psi = new ProcessStartInfo(dosya, argumanlar);
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            var p = Process.Start(psi);
            var tOut = p.StandardOutput.ReadToEndAsync();
            var tErr = p.StandardError.ReadToEndAsync();
            p.WaitForExit();
            string o = "", e = "";
            try { o = tOut.Result; } catch { }
            try { e = tErr.Result; } catch { }
            cikti = (o + "\n" + e).Trim();
            return p.ExitCode == 0;
        }
        catch (Exception ex) { cikti = ex.Message; return false; }
    }

    bool KomutVar(string ad)
    {
        string cikti;
        return AracCalistir("where.exe", ad, out cikti);
    }

    string ApkEditorJar()
    {
        string j = Path.Combine(KOK, "apks", "APKEditor.jar");
        if (File.Exists(j)) return j;
        j = Path.Combine(Path.GetDirectoryName(KOK) ?? "", "apks", "APKEditor.jar");
        return File.Exists(j) ? j : null;
    }

    string UberApkSigner()
    {
        string j = Path.Combine(KOK, "apks", "uber-apk-signer.jar");
        return File.Exists(j) ? j : null;
    }

    void ApkEditorAc()
    {
        if (duzenlenenApk.Length == 0 || !File.Exists(duzenlenenApk)) { Toast("Önce APK seçin.", Tema.Uyari); return; }
        string jar = ApkEditorJar();
        if (jar == null) { Toast("APKEditor.jar bulunamadı.", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        string hedef = Path.Combine(Path.GetDirectoryName(duzenlenenApk), Path.GetFileNameWithoutExtension(duzenlenenApk) + "_duzenle");
        if (Directory.Exists(hedef))
        {
            if (MessageBox.Show("Düzenleme klasörü zaten var:\n" + hedef + "\n\nÜzerine yazılsın mı?", "APKEditor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { Directory.Delete(hedef, true); } catch (Exception ex) { Toast("Klasör silinemedi: " + ex.Message, Tema.Hata); return; }
        }
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" d -i \"" + duzenlenenApk + "\" -o \"" + hedef + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("APKEditor aç: " + (ok ? "tamam" : "HATA") + " -> " + hedef);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (!ok) { Toast("APKEditor ile açılamadı (log).", Tema.Hata); return; }
        sonDuzenlemeKlasoru = hedef;
        Toast("Düzenleme klasörü hazır.", Tema.Basari);
        try { Process.Start("explorer.exe", hedef); } catch { }
    }

    void ApkEditorDerle()
    {
        if (sonDuzenlemeKlasoru.Length == 0 || !Directory.Exists(sonDuzenlemeKlasoru)) { Toast("Önce 'Düzenle' ile klasör oluşturun.", Tema.Uyari); return; }
        string jar = ApkEditorJar();
        if (jar == null) { Toast("APKEditor.jar bulunamadı.", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        string hedef = sonDuzenlemeKlasoru.TrimEnd('\\') + "_yeni.apk";
        if (File.Exists(hedef) && MessageBox.Show("Çıktı zaten var:\n" + hedef + "\n\nÜzerine yazılsın mı?", "APKEditor", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" b -i \"" + sonDuzenlemeKlasoru + "\" -o \"" + hedef + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("APKEditor derle: " + (ok ? "tamam" : "HATA") + " -> " + hedef);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (!ok) { Toast("Derleme başarısız (log).", Tema.Hata); return; }
        sonUretilenApk = hedef;
        ImzalaDosya(hedef);
    }

    string ApktoolJar()
    {
        string j = Path.Combine(KOK, "apks", "apktool.jar");
        if (File.Exists(j)) return j;
        j = Path.Combine(Path.GetDirectoryName(KOK) ?? "", "apks", "apktool.jar");
        return File.Exists(j) ? j : null;
    }

    void SmaliAc()
    {
        if (duzenlenenApk.Length == 0 || !File.Exists(duzenlenenApk)) { Toast("Önce APK seçin.", Tema.Uyari); return; }
        string jar = ApktoolJar();
        if (jar == null) { Toast("apktool.jar bulunamadı.", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        string hedef = Path.Combine(Path.GetDirectoryName(duzenlenenApk), Path.GetFileNameWithoutExtension(duzenlenenApk) + "_smali");
        if (Directory.Exists(hedef))
        {
            if (MessageBox.Show("Smali klasörü zaten var:\n" + hedef + "\n\nÜzerine yazılsın mı?", "apktool", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { Directory.Delete(hedef, true); } catch (Exception ex) { Toast("Klasör silinemedi: " + ex.Message, Tema.Hata); return; }
        }
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" d -f -o \"" + hedef + "\" \"" + duzenlenenApk + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("Smali aç: " + (ok ? "tamam" : "HATA") + " -> " + hedef);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (!ok) { Toast("apktool ile açılamadı (log).", Tema.Hata); return; }
        sonDuzenlemeKlasoru = hedef;
        sonUretilenApk = "";
        Toast("Smali klasörü hazır. Reklam kodunu burada düzenleyin.", Tema.Basari);
        try { Process.Start("explorer.exe", hedef); } catch { }
    }

    void SmaliDerle()
    {
        if (sonDuzenlemeKlasoru.Length == 0 || !Directory.Exists(sonDuzenlemeKlasoru)) { Toast("Önce 'Smali aç' ile klasör oluşturun.", Tema.Uyari); return; }
        string jar = ApktoolJar();
        if (jar == null) { Toast("apktool.jar bulunamadı.", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        string hedef = sonDuzenlemeKlasoru.TrimEnd('\\') + "_smali.apk";
        if (File.Exists(hedef) && MessageBox.Show("Çıktı zaten var:\n" + hedef + "\n\nÜzerine yazılsın mı?", "apktool", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" b -o \"" + hedef + "\" \"" + sonDuzenlemeKlasoru + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("Smali derle: " + (ok ? "tamam" : "HATA") + " -> " + hedef);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (!ok) { Toast("Derleme başarısız (log).", Tema.Hata); return; }
        sonUretilenApk = hedef;
        ImzalaDosya(hedef);
    }

    void Imzala()
    {
        if (sonUretilenApk.Length == 0 || !File.Exists(sonUretilenApk))
        {
            if (duzenlenenApk.Length > 0 && File.Exists(duzenlenenApk)) sonUretilenApk = duzenlenenApk;
            else { Toast("İmzalanacak APK yok - önce Derle / Smali derle.", Tema.Uyari); return; }
        }
        ImzalaDosya(sonUretilenApk);
    }

    void ImzalaDosya(string apk)
    {
        string jar = UberApkSigner();
        if (jar == null) { Toast("uber-apk-signer.jar bulunamadı.", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" -a \"" + apk + "\" -o \"" + Path.GetDirectoryName(apk) + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("İmzalama: " + (ok ? "tamam" : "HATA") + " -> " + apk);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (ok) Toast("APK imzalandı - imzalı dosya log'da.", Tema.Basari);
        else Toast("İmzalama başarısız (log).", Tema.Hata);
    }

    // Yedek listesini goster; secilen yedegi APK + veri olarak geri yukle
    void ApksGeriYukle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var girdiler = new List<YedekGirdi>();
        string kok = Path.Combine(KOK, "backup");
        if (Directory.Exists(kok))
        {
            foreach (var apks in Directory.GetFiles(kok, "*.apks", SearchOption.AllDirectories))
            {
                string klasor = Path.GetDirectoryName(apks);
                string veri = VeriDosyasiBul(Path.Combine(klasor, "data"));
                girdiler.Add(new YedekGirdi { Uygulama = Path.GetFileName(klasor), Apks = apks, Veri = veri, Tarih = File.GetLastWriteTime(apks) });
            }
        }
        girdiler = girdiler.OrderByDescending(x => x.Tarih).ToList();
        if (girdiler.Count == 0) { Toast("yedek klasöründe .apks yedeği bulunamadı.", Tema.Uyari); return; }

        var f = new Form
        {
            Text = "Yedekten Geri Yükle",
            Width = 760,
            Height = 480,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        f.Controls.Add(yer);

        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        lv.Columns.Add("Uygulama", 320);
        lv.Columns.Add("APK", 60);
        lv.Columns.Add("Veri", 190);
        lv.Columns.Add("Tarih", 130);
        foreach (var g in girdiler)
        {
            var it = new ListViewItem(g.Uygulama);
            it.SubItems.Add("var");
            it.SubItems.Add(g.Veri != null ? Path.GetFileName(g.Veri) : "-");
            it.SubItems.Add(g.Tarih.ToString("dd.MM.yyyy HH:mm"));
            it.Tag = g;
            lv.Items.Add(it);
        }
        if (lv.Items.Count > 0) lv.Items[0].Selected = true;
        yer.Controls.Add(lv, 0, 0);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var btnGeri = new VurguButon { Text = "Geri yükle", Width = 110 };
        var btnGozat = new IkincilButon { Text = "Gözat...", Width = 90 };
        var btnIptal = new IkincilButon { Text = "Vazgeç", Width = 90, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(btnGeri);
        alt.Controls.Add(btnGozat);
        alt.Controls.Add(btnIptal);
        yer.Controls.Add(alt, 0, 1);
        f.CancelButton = btnIptal;

        Action<string, bool, string> islem = delegate(string apks, bool otomatik, string veri)
        {
            f.Hide();
            try { ApksGeriYukleDosya(apks, otomatik, veri); }
            finally { f.Close(); }
        };
        btnGeri.Click += delegate
        {
            if (lv.SelectedItems.Count == 0) { Toast("Listeden bir yedek seçin.", Tema.Uyari); return; }
            var g = lv.SelectedItems[0].Tag as YedekGirdi;
            if (g == null) return;
            string mesaj = g.Uygulama + "\n\nAPK geri yüklenecek";
            mesaj += g.Veri != null ? " ve uygulama verisi de (root ile) geri yüklenecek." : " (veri yedeği yok).";
            mesaj += "\n\nDevam edilsin mi?";
            if (MessageBox.Show(mesaj, "Geri yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            islem(g.Apks, true, g.Veri);
        };
        lv.DoubleClick += delegate { btnGeri.PerformClick(); };
        btnGozat.Click += delegate
        {
            var ofd = new OpenFileDialog { Filter = "APKS arşivi|*.apks|Tüm dosyalar|*.*", Title = "Geri yüklenecek .apks seçin" };
            if (ofd.ShowDialog(f) == DialogResult.OK) islem(ofd.FileName, false, null);
        };
        f.ShowDialog(this);
    }

    // Tek bir .apks dosyasini (imza korunarak) geri yukle. otomatik=true: onay sorulmadan, hazir veri varsa veriyi de yukle.
    void ApksGeriYukleDosya(string apksDosya, bool otomatik, string hazirVeri)
    {
        string gecici = Path.Combine(Path.GetTempPath(), "gsm_restore_" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(gecici);
            ZipFile.ExtractToDirectory(apksDosya, gecici);
            var tumu = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).ToList();
            if (tumu.Count == 0) { Toast("Arşivde APK yok.", Tema.Hata); return; }
            var apklar = CihazaUygunApklar(tumu);
            string baseApk = tumu.FirstOrDefault(x => Path.GetFileName(x).Equals("base.apk", StringComparison.OrdinalIgnoreCase)) ?? tumu[0];
            string pkg = ApkAnaliz.Incele(baseApk).PaketAdi;
            if (!otomatik && MessageBox.Show(apklar.Count + " parça " + secilen.Serial + " cihazına geri yüklensin mi?\n\n(İmza korunur; aynı imzalı sürüm üzerine kurulur)", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            Cursor = Cursors.WaitCursor;
            var args = new List<string> { "-s", secilen.Serial, "install-multiple", "-r" };
            args.AddRange(apklar);
            string cikti = string.Join(" | ", RunAdb(args.ToArray()).Where(x => !string.IsNullOrEmpty(x)));
            bool ok = cikti.ToLowerInvariant().Contains("success");
            if (!ok && cikti.IndexOf("VERSION_DOWNGRADE", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (MessageBox.Show("Sürüm düşürme reddedildi. Zorla (downgrade) denenensin mi?\n\nVeri kaybı / uyumsuzluk riski var.", "Sürüm düşürme", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                {
                    var args2 = new List<string> { "-s", secilen.Serial, "install-multiple", "-r", "-d" };
                    args2.AddRange(apklar);
                    cikti = string.Join(" | ", RunAdb(args2.ToArray()).Where(x => !string.IsNullOrEmpty(x)));
                    ok = cikti.ToLowerInvariant().Contains("success");
                }
            }
            if (!ok && cikti.IndexOf("UPDATE_INCOMPATIBLE", StringComparison.OrdinalIgnoreCase) >= 0)
                Log("İmza uyuşmuyor: cihazdaki sürüm farklı imzalı. Aynı imzalı sürümü geri kurun veya uygulamayı kaldırın (veri kaybı).");
            if (ok && pkg.Length > 0)
            {
                string tgz = hazirVeri;
                if (!otomatik)
                {
                    tgz = VeriDosyasiBul(Path.Combine(Path.GetDirectoryName(apksDosya), "data"));
                    if (tgz != null && MessageBox.Show("Yedekten veriler de yüklensin mi?\n\n" + Path.GetFileName(tgz), "Veri geri yükleme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) tgz = null;
                }
                if (tgz != null) VeriYedeginiGeriYukle(pkg, tgz);
            }
            Cursor = Cursors.Default;
            Log("APKS geri yükle: " + cikti);
            Toast(ok ? "Geri yükleme tamam." : "Geri yükleme tamamlanmadı (log).", ok ? Tema.Basari : Tema.Uyari);
        }
        catch (Exception ex) { Cursor = Cursors.Default; Toast("APKS açma hatası.", Tema.Hata); Log("APKS açma hatası: " + ex.Message); }
        finally { try { Directory.Delete(gecici, true); } catch { } }
    }

    // Arşivdeki parçalardan cihaza uymayan ABI / yoğunluk parçalarını ele
    List<string> CihazaUygunApklar(List<string> apklar)
    {
        string abiList = Shell("getprop ro.product.cpu.abilist").Trim();
        if (abiList.Length == 0) abiList = Shell("getprop ro.product.cpu.abi").Trim();
        var abiler = abiList.Split(',').Select(x => x.Trim().ToLowerInvariant().Replace('-', '_')).Where(x => x.Length > 0).ToList();
        var m = Regex.Match(Shell("wm density"), "(\\d+)");
        int dpi = m.Success ? int.Parse(m.Groups[1].Value) : 0;
        string bucket = dpi >= 560 ? "xxxhdpi" : dpi >= 400 ? "xxhdpi" : dpi >= 280 ? "xhdpi" : dpi >= 200 ? "hdpi" : "mdpi";
        string[] abiToken = { "arm64_v8a", "armeabi_v7a", "armeabi", "x86_64", "x86" };
        string[] yogToken = { "ldpi", "mdpi", "hdpi", "xhdpi", "xxhdpi", "xxxhdpi", "tvdpi" };
        var sonuc = new List<string>();
        int atilan = 0;
        foreach (var a in apklar)
        {
            string ad = Path.GetFileNameWithoutExtension(a).ToLowerInvariant().Replace('-', '_');
            string abi = abiToken.FirstOrDefault(x => Regex.IsMatch(ad, "(^|_)" + Regex.Escape(x) + "($|_)"));
            if (abi != null && !abiler.Contains(abi)) { atilan++; continue; }
            string yog = yogToken.FirstOrDefault(x => Regex.IsMatch(ad, "(^|_)" + Regex.Escape(x) + "($|_)"));
            if (yog != null && yog != bucket) { atilan++; continue; }
            sonuc.Add(a);
        }
        if (sonuc.Count == 0) return apklar;
        if (atilan > 0) Log("Geri yükleme: cihaza uymayan " + atilan + " parça atlandı (ABI/yoğunluk). Cihaz: " + (abiler.Count > 0 ? string.Join(",", abiler.ToArray()) : "?") + " / " + bucket);
        return sonuc;
    }

    string VeriDosyasiBul(string veriKlasor)
    {
        if (!Directory.Exists(veriKlasor)) return null;
        return Directory.GetFiles(veriKlasor)
            .Where(x => x.EndsWith(".tgz", StringComparison.OrdinalIgnoreCase) || x.EndsWith(".enc", StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(x => File.GetLastWriteTime(x)).FirstOrDefault();
    }

    // Sifreli olabilecek veri yedegini geri yukle
    void VeriYedeginiGeriYukle(string pkg, string tgz)
    {
        if (!RootVar()) { Log("Veri geri yükleme atlandı: root yok."); return; }
        string cozulen = tgz;
        string gecici = null;
        try
        {
            if (YedekSifre.SifreliMi(tgz))
            {
                string sifre = YedekSifre.SifreSor("Yedek şifresi");
                if (string.IsNullOrEmpty(sifre)) { Log("Veri geri yükleme: şifre girilmedi."); return; }
                gecici = Path.Combine(Path.GetTempPath(), "gsm_coz_" + Guid.NewGuid().ToString("N") + ".tgz");
                if (!YedekSifre.SifreCoz(tgz, sifre, gecici)) { Toast("Şifre yanlış veya dosya bozuk.", Tema.Hata); return; }
                cozulen = gecici;
            }
            VeriDosyasindanGeriYukle(pkg, cozulen);
        }
        finally { if (gecici != null) try { File.Delete(gecici); } catch { } }
    }

    // Veri tgz dosyasini root ile geri yukle (force-stop + tar + restorecon)
    void VeriDosyasindanGeriYukle(string pkg, string tgz)
    {
        if (!RootVar()) { Toast("Veri geri yükleme için root gerekir.", Tema.Uyari); Log("Veri geri yükleme: root yok."); return; }
        string uzak = "/sdcard/GSMTuner_restore_" + Guid.NewGuid().ToString("N") + ".tgz";
        RunAdb("-s", secilen.Serial, "push", tgz, uzak);
        RunAdb("-s", secilen.Serial, "shell", "am force-stop " + pkg);
        var r = RunAdb("-s", secilen.Serial, "shell", SuKomut("tar -xzf " + uzak + " -C /"));
        RunAdb("-s", secilen.Serial, "shell", SuKomut("restorecon -R /data/data/" + pkg + " /data/user_de/0/" + pkg));
        RunAdb("-s", secilen.Serial, "shell", "rm -f " + uzak);
        Log("Veri geri yükleme tamam: " + pkg + "  (" + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x)).Take(3)) + ")");
        Toast("Veri geri yükleme tamam.", Tema.Basari);
    }

    // =====================================================================
    //  APK KUTUSU (yerel klasordeki APK/APKS/ZIP dosyalarini telefona kur)
    // =====================================================================
    string ApkKutusuKlasoru()
    {
        string ayar;
        if (Tema.Ayarlar.TryGetValue("apkKutu", out ayar) && ayar.Length > 0 && Directory.Exists(ayar)) return ayar;
        string ust = Path.Combine(Path.GetDirectoryName(KOK) ?? "", "Apk-Ksu-vs");
        string ic = Path.Combine(KOK, "Apk-Ksu-vs");
        if (Directory.Exists(ust)) return ust;
        if (Directory.Exists(ic)) return ic;
        try { Directory.CreateDirectory(ust); return ust; } catch { }
        return ic;
    }

    void KurKutuEkrani()
    {
        var p = ekranlar["apkkutusu"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var baslik = new Label { Text = "APK Kutusu", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) };
        lblKutuYol = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = false, Width = 620, Height = 18, Location = new Point(14, 34), Tag = "alt", AutoEllipsis = true };
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 400, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Yenile", Width = 72, Height = 28 };
        bYenile.Click += delegate { KutuYenile(); };
        var bAc = new IkincilButon { Text = "Klasörü aç", Width = 100, Height = 28 };
        bAc.Click += delegate { try { Process.Start("explorer.exe", ApkKutusuKlasoru()); } catch { } };
        var bKlasor = new IkincilButon { Text = "Klasör seç", Width = 96, Height = 28 };
        bKlasor.Click += delegate
        {
            var fbd = new FolderBrowserDialog { Description = "APK Kutusu klasörünü seçin" };
            if (fbd.ShowDialog(this) != DialogResult.OK) return;
            Tema.Ayarlar["apkKutu"] = fbd.SelectedPath;
            Tema.AyarlariKaydet(KOK);
            KutuYenile();
        };
        var bTum = new IkincilButon { Text = "Tümünü seç", Width = 96, Height = 28 };
        bTum.Click += delegate { KutuSecim(true); };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bAc);
        sag.Controls.Add(bKlasor);
        sag.Controls.Add(bTum);
        kart.Controls.Add(sag);
        kart.Controls.Add(baslik);
        kart.Controls.Add(lblKutuYol);
        yer.Controls.Add(kart, 0, 0);

        lvKutu = new ListView { Dock = DockStyle.Fill, View = View.Details, CheckBoxes = true, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvKutu.Columns.Add("Dosya", 360);
        lvKutu.Columns.Add("Tür", 90);
        lvKutu.Columns.Add("Boyut", 90);
        lvKutu.Columns.Add("Tarih", 130);
        lvKutu.AllowDrop = true;
        lvKutu.DragEnter += delegate(object s, DragEventArgs de) { if (de.Data.GetDataPresent(DataFormats.FileDrop)) de.Effect = DragDropEffects.Copy; };
        lvKutu.DragDrop += delegate(object s, DragEventArgs de)
        {
            var d = de.Data.GetData(DataFormats.FileDrop) as string[];
            if (d != null) KutuyaDosyaBirak(d);
        };
        lvKutu.SelectedIndexChanged += delegate { KutuBilgiGoster(); };
        bolKutu = new SplitContainer { Dock = DockStyle.Fill, Orientation = Orientation.Vertical };
        yer.Controls.Add(bolKutu, 0, 1);
        bolKutu.Panel1.Controls.Add(lvKutu);
        var bilgiKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(8, 0, 0, 0), BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtKutuBilgi = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None, Text = "Bir dosya seçin: içerik bilgisi burada görünür." };
        pbKutuIkon = new PictureBox { Dock = DockStyle.Top, Height = 56, SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.Transparent };
        bilgiKart.Controls.Add(txtKutuBilgi);
        bilgiKart.Controls.Add(pbKutuIkon);
        bolKutu.Panel2.Controls.Add(bilgiKart);
        Shown += delegate
        {
            try
            {
                bolKutu.SplitterDistance = Math.Max(320, (bolKutu.Width * 64) / 100);
                bolKutu.Panel1MinSize = 280;
                bolKutu.Panel2MinSize = 240;
            }
            catch { }
        };

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        btnKutuUygula = new VurguButon { Text = "Seçilenleri uygula", Width = 150 };
        btnKutuUygula.Click += delegate { KutuUygula(); };
        var bHic = new IkincilButon { Text = "Hiçbirini seçme", Width = 120 };
        bHic.Click += delegate { KutuSecim(false); };
        var bGuncelle = new IkincilButon { Text = "Güncelleme kontrolü", Width = 140 };
        bGuncelle.Click += delegate { GuncellemeKontrol(); };
        var bIpu = new Label { Text = "APK/APKS kurulur · ZIP/MP3 /sdcard/Download'a gönderilir", Font = Tema.FontKucuk, AutoSize = true, Margin = new Padding(12, 8, 0, 0), Tag = "alt" };
        alt.Controls.Add(btnKutuUygula);
        alt.Controls.Add(bHic);
        alt.Controls.Add(bGuncelle);
        alt.Controls.Add(bIpu);
        lblKutuIslem = new Label { Text = "", AutoSize = true, Margin = new Padding(10, 8, 4, 0), Tag = "alt" };
        pbKutu = new ProgressBar { Width = 180, Height = 18, Visible = false, Margin = new Padding(4, 6, 0, 0) };
        cbTumCihazlarKutu = new CheckBox { Text = "Tüm cihazlara uygula", AutoSize = true, Margin = new Padding(10, 7, 0, 0) };
        alt.Controls.Add(lblKutuIslem);
        alt.Controls.Add(pbKutu);
        alt.Controls.Add(cbTumCihazlarKutu);
        yer.Controls.Add(alt, 0, 2);
    }

    void KutuYenile()
    {
        if (lvKutu == null) return;
        string klasor = ApkKutusuKlasoru();
        if (lblKutuYol != null) lblKutuYol.Text = klasor;
        lvKutu.BeginUpdate();
        lvKutu.Items.Clear();
        if (Directory.Exists(klasor))
        {
            foreach (var d in Directory.GetFiles(klasor).OrderByDescending(x => File.GetLastWriteTime(x)))
            {
                string ext = Path.GetExtension(d).ToLowerInvariant();
                if (ext != ".apk" && ext != ".apks" && ext != ".zip" && ext != ".mp3") continue;
                var it = new ListViewItem(Path.GetFileName(d));
                it.SubItems.Add(ext == ".apk" ? "APK" : (ext == ".apks" ? "APKS" : (ext == ".mp3" ? "MP3" : "ZIP (TWRP)")));
                it.SubItems.Add((new FileInfo(d).Length / 1024.0 / 1024.0).ToString("0.0") + " MB");
                it.SubItems.Add(File.GetLastWriteTime(d).ToString("dd.MM.yyyy HH:mm"));
                it.Tag = d;
                lvKutu.Items.Add(it);
            }
        }
        lvKutu.EndUpdate();
    }

    void KutuSecim(bool hepsi)
    {
        if (lvKutu == null) return;
        foreach (ListViewItem it in lvKutu.Items) it.Checked = hepsi;
    }

    void KutuUygula()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var dosyalar = lvKutu.CheckedItems.Cast<ListViewItem>().Select(x => x.Tag as string).Where(x => x != null).ToList();
        if (dosyalar.Count == 0) { Toast("Listeden seçim yapın.", Tema.Uyari); return; }
        bool tumCihazlar = cbTumCihazlarKutu != null && cbTumCihazlarKutu.Checked;
        var hedefler = tumCihazlar ? cihazlar.Select(x => x.Serial).ToList() : new List<string> { secilen.Serial };
        if (hedefler.Count == 0) { Toast("Bağlı cihaz yok.", Tema.Uyari); return; }
        string liste = string.Join("\n", dosyalar.Select(Path.GetFileName).Take(12).ToArray()) + (dosyalar.Count > 12 ? "\n..." : "");
        if (MessageBox.Show(dosyalar.Count + " dosya, " + hedefler.Count + " cihazda işlenecek:\n\n" + liste + "\n\nAPK/APKS kurulacak, ZIP/MP3 /sdcard/Download'a gönderilecek. Devam?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        int ok = 0, fail = 0;
        int toplamIs = dosyalar.Count * hedefler.Count;
        Cursor = Cursors.WaitCursor;
        if (btnKutuUygula != null) btnKutuUygula.Enabled = false;
        if (pbKutu != null) { pbKutu.Visible = true; pbKutu.Minimum = 0; pbKutu.Maximum = toplamIs; pbKutu.Value = 0; }
        int sira = 0;
        foreach (var seri in hedefler)
        {
            foreach (var d in dosyalar)
            {
                sira++;
                string onek = hedefler.Count > 1 ? "[" + seri + "] " : "";
                if (lblKutuIslem != null) lblKutuIslem.Text = sira + "/" + toplamIs + ": " + onek + Path.GetFileName(d);
                if (pbKutu != null) pbKutu.Value = sira - 1;
                Application.DoEvents();
                string ext = Path.GetExtension(d).ToLowerInvariant();
                if (ext == ".zip" || ext == ".mp3")
                {
                    RunAdb("-s", seri, "shell", "mkdir -p /sdcard/Download");
                    var r = RunAdb("-s", seri, "push", d, "/sdcard/Download/");
                    bool z = r.Any(x => x.IndexOf("pushed", StringComparison.OrdinalIgnoreCase) >= 0);
                    if (z) ok++; else fail++;
                    Log(onek + (z ? "Gönderildi" : "HATA") + ": " + Path.GetFileName(d) + " -> /sdcard/Download/ " + (z ? "" : string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x)).Take(2))));
                }
                else
                {
                    string ozet;
                    if (pbKutu != null) pbKutu.Style = ProgressBarStyle.Marquee;
                    bool b = KurArkaPlanda(seri, d, out ozet);
                    if (!b && ozet.IndexOf("VERIFICATION_FAILURE", StringComparison.OrdinalIgnoreCase) >= 0)
                    {
                        if (MessageBox.Show("Cihaz kurulumu doğrulama (Play Protect) nedeniyle reddetti.\n\nDoğrulama geçici kapatılıp yeniden denensin mi?", "Doğrulama engeli", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                        {
                            string eski = DogrulamaDegeri(seri);
                            RunAdb("-s", seri, "shell", "settings put global verifier_verify_adb_installs 0");
                            b = KurArkaPlanda(seri, d, out ozet);
                            if (eski == "null") RunAdb("-s", seri, "shell", "settings delete global verifier_verify_adb_installs");
                            else RunAdb("-s", seri, "shell", "settings put global verifier_verify_adb_installs " + eski);
                        }
                    }
                    if (pbKutu != null) pbKutu.Style = ProgressBarStyle.Blocks;
                    if (b) ok++; else fail++;
                    Log(onek + (b ? "Kuruldu" : "HATA") + ": " + Path.GetFileName(d) + " - " + ozet);
                }
                if (pbKutu != null) pbKutu.Value = sira;
            }
        }
        if (pbKutu != null) pbKutu.Visible = false;
        if (lblKutuIslem != null) lblKutuIslem.Text = "";
        if (btnKutuUygula != null) btnKutuUygula.Enabled = true;
        Cursor = Cursors.Default;
        Toast(ok + " başarılı, " + fail + " hatalı.", fail == 0 ? Tema.Basari : Tema.Uyari);
        PaketleriYukle();
    }

    // Tek APK/APKS dosyasini kur (onaysiz, toplu islem icin)
    bool ApkDosyasiKur(string dosya, out string ozet)
    {
        return ApkDosyasiKur(secilen.Serial, dosya, out ozet);
    }

    // Belirtilen cihaza kur (coklu cihaz icin)
    bool ApkDosyasiKur(string serial, string dosya, out string ozet)
    {
        ozet = "";
        if (dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase))
        {
            string gecici = Path.Combine(Path.GetTempPath(), "gsm_kutu_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(gecici);
            try
            {
                ZipFile.ExtractToDirectory(dosya, gecici);
                var apklar = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).ToList();
                if (apklar.Count == 0) { ozet = "arşivde APK yok"; return false; }
                var args = new List<string> { "-s", serial, "install-multiple", "-r" };
                args.AddRange(apklar);
                ozet = string.Join(" | ", RunAdb(args.ToArray()).Where(x => !string.IsNullOrEmpty(x)));
            }
            catch (Exception ex) { ozet = ex.Message; return false; }
            finally { try { Directory.Delete(gecici, true); } catch { } }
        }
        else
        {
            ozet = string.Join(" | ", RunAdb("-s", serial, "install", "-r", dosya).Where(x => !string.IsNullOrEmpty(x)));
        }
        return ozet.ToLowerInvariant().Contains("success");
    }

    void KutuyaDosyaBirak(string[] dosyalar)
    {
        if (dosyalar == null || dosyalar.Length == 0) return;
        string klasor = ApkKutusuKlasoru();
        foreach (var d in dosyalar)
        {
            try
            {
                string hedef = Path.Combine(klasor, Path.GetFileName(d));
                if (File.Exists(hedef) && MessageBox.Show(Path.GetFileName(d) + " zaten var. Üzerine yazılsın mı?", "APK Kutusu", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) continue;
                File.Copy(d, hedef, true);
                Log("APK Kutusu'na eklendi: " + hedef);
            }
            catch (Exception ex) { Log("Kopyalama hatası: " + ex.Message); }
        }
        KutuYenile();
    }

    void KutuBilgiGoster()
    {
        if (txtKutuBilgi == null) return;
        if (lvKutu.SelectedItems.Count == 0)
        {
            txtKutuBilgi.Text = "Bir dosya seçin: içerik bilgisi burada görünür.";
            return;
        }
        string yol = lvKutu.SelectedItems[0].Tag as string;
        if (yol == null || !File.Exists(yol)) return;
        if (pbKutuIkon != null) pbKutuIkon.Image = IkonGetir(yol);
        string anahtar = yol + "|" + File.GetLastWriteTime(yol).Ticks + "|" + new FileInfo(yol).Length;
        string hazir;
        if (kutuBilgiOnbellek.TryGetValue(anahtar, out hazir)) { txtKutuBilgi.Text = hazir; return; }
        Cursor = Cursors.WaitCursor;
        string bilgi;
        try { bilgi = DosyaBilgisi(yol); }
        catch (Exception ex) { bilgi = "Bilgi alınamadı: " + ex.Message; }
        Cursor = Cursors.Default;
        kutuBilgiOnbellek[anahtar] = bilgi;
        txtKutuBilgi.Text = bilgi;
    }

    string DosyaBilgisi(string yol)
    {
        var sb = new StringBuilder();
        var fi = new FileInfo(yol);
        string ext = fi.Extension.ToLowerInvariant();
        sb.AppendLine(fi.Name);
        sb.AppendLine("Tür: " + (ext == ".apk" ? "APK" : ext == ".apks" ? "APKS (split arşivi)" : ext == ".zip" ? "ZIP" : ext == ".mp3" ? "MP3 (ses)" : ext));
        sb.AppendLine("Boyut: " + (fi.Length / 1024.0 / 1024.0).ToString("0.00") + " MB");
        sb.AppendLine("Tarih: " + fi.LastWriteTime.ToString("yyyy-MM-dd HH:mm"));
        sb.AppendLine("Yol: " + yol);
        sb.AppendLine();
        if (ext == ".apk" || ext == ".apks")
        {
            string gecici = null;
            try
            {
                string incelenecek = yol;
                if (ext == ".apks")
                {
                    gecici = Path.Combine(Path.GetTempPath(), "gsm_kutubilgi_" + Guid.NewGuid().ToString("N"));
                    Directory.CreateDirectory(gecici);
                    ZipFile.ExtractToDirectory(yol, gecici);
                    var ilk = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).FirstOrDefault();
                    if (ilk != null) incelenecek = ilk;
                }
                var r = ApkAnaliz.Incele(incelenecek);
                sb.AppendLine("Paket: " + r.PaketAdi);
                sb.AppendLine("Sürüm: " + r.SurumAdi + " (" + r.SurumKodu + ")");
                sb.AppendLine("SDK: min " + (r.MinSdk < 0 ? "-" : r.MinSdk.ToString()) + " / hedef " + (r.TargetSdk < 0 ? "-" : r.TargetSdk.ToString()));
                sb.AppendLine("İzin: " + r.Izinler.Count);
                sb.AppendLine("Reklam SDK: " + (r.ReklamSdk.Count == 0 ? "yok" : string.Join(", ", r.ReklamSdk.ToArray())));
                sb.AppendLine("İzleyici: " + (r.Izleyici.Count == 0 ? "yok" : string.Join(", ", r.Izleyici.ToArray())));
            }
            catch (Exception ex) { sb.AppendLine("Analiz hatası: " + ex.Message); }
            finally { if (gecici != null) { try { Directory.Delete(gecici, true); } catch { } } }
        }
        else if (ext == ".zip")
        {
            try
            {
                using (var z = ZipFile.OpenRead(yol))
                {
                    var girisler = z.Entries.Select(x => x.FullName).ToList();
                    sb.AppendLine("İçerik: " + girisler.Count + " dosya");
                    bool twrp = girisler.Any(x => x.StartsWith("META-INF/com/google/android/", StringComparison.OrdinalIgnoreCase));
                    bool magisk = girisler.Any(x => x.EndsWith("module.prop", StringComparison.OrdinalIgnoreCase));
                    string adKucuk = fi.Name.ToLowerInvariant();
                    bool ksu = girisler.Any(x => x.IndexOf("kernelsu", StringComparison.OrdinalIgnoreCase) >= 0) || adKucuk.Contains("ksu") || adKucuk.Contains("kernelsu");
                    bool boot = girisler.Any(x => x.EndsWith("boot.img", StringComparison.OrdinalIgnoreCase));
                    if (twrp) sb.AppendLine("Tür: Recovery (TWRP) ile kurulabilir zip");
                    if (magisk) sb.AppendLine("Tür: Magisk / KernelSU modülü olabilir");
                    if (ksu) sb.AppendLine("İçinde KernelSU izleri var");
                    if (boot) sb.AppendLine("İçinde boot.img var (boot yamalama - dikkat)");
                    sb.AppendLine();
                    sb.AppendLine("İlk dosyalar:");
                    foreach (var g in girisler.Take(15)) sb.AppendLine("  " + g);
                    if (girisler.Count > 15) sb.AppendLine("  ... (+" + (girisler.Count - 15) + ")");
                    var modProp = z.Entries.FirstOrDefault(x => x.FullName.EndsWith("module.prop", StringComparison.OrdinalIgnoreCase));
                    if (modProp != null)
                    {
                        sb.AppendLine();
                        sb.AppendLine("module.prop:");
                        using (var s = modProp.Open())
                        using (var sr = new StreamReader(s))
                        {
                            for (int i = 0; i < 10; i++)
                            {
                                string satir = sr.ReadLine();
                                if (satir == null) break;
                                if (satir.Trim().Length > 0) sb.AppendLine("  " + satir.Trim());
                            }
                        }
                    }
                    if (magisk)
                    {
                        sb.AppendLine();
                        sb.AppendLine("KURULUM NOTU (KSU / Magisk modülü)");
                        sb.AppendLine("  TWRP yerine telefondaki KernelSU uygulamasından ekleyin:");
                        sb.AppendLine("  KernelSU > Modüller > \"Depolamadan yükle\" > bu zip.");
                        sb.AppendLine("  Zip'i telefona göndermek için listede seçip \"Seçilenleri uygula\" deyin.");
                    }
                }
            }
            catch (Exception ex) { sb.AppendLine("ZIP okunamadı: " + ex.Message); }
        }
        else if (ext == ".mp3")
        {
            sb.AppendLine("MP3 ses dosyası.");
            sb.AppendLine("Seçip uygularsan telefonda /sdcard/Download klasörüne kopyalanır.");
            try
            {
                using (var fs = File.OpenRead(yol))
                {
                    var bas = new byte[10];
                    if (fs.Read(bas, 0, 10) == 10 && bas[0] == (byte)'I' && bas[1] == (byte)'D' && bas[2] == (byte)'3')
                        sb.AppendLine("ID3 etiketi: var (v2." + bas[3] + ")");
                    else
                        sb.AppendLine("ID3 etiketi: yok (eski MPEG formatı olabilir)");
                }
            }
            catch { }
        }
        return sb.ToString();
    }

    // =====================================================================
    //  GUNCELLEME KONTROLU (APK: telefonla karsilastir, ZIP/KSU modul: updateJson)
    // =====================================================================
    void GuncellemeKontrol()
    {
        if (lvKutu == null) return;
        var sonuc = new List<GuncellemeGirdi>();
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (ListViewItem it in lvKutu.Items)
            {
                string yol = it.Tag as string;
                if (yol == null || !File.Exists(yol)) continue;
                string ext = Path.GetExtension(yol).ToLowerInvariant();
                var g = new GuncellemeGirdi { Dosya = yol, Ad = Path.GetFileName(yol) };
                if (ext == ".apk" || ext == ".apks")
                {
                    string gecici = null;
                    try
                    {
                        string incelenecek = yol;
                        if (ext == ".apks")
                        {
                            gecici = Path.Combine(Path.GetTempPath(), "gsm_gunc_" + Guid.NewGuid().ToString("N"));
                            Directory.CreateDirectory(gecici);
                            ZipFile.ExtractToDirectory(yol, gecici);
                            var ilk = Directory.GetFiles(gecici, "*.apk", SearchOption.AllDirectories).OrderBy(x => x).FirstOrDefault();
                            if (ilk != null) incelenecek = ilk;
                        }
                        var r = ApkAnaliz.Incele(incelenecek);
                        g.Yerel = "kutu: " + r.SurumAdi + " (" + r.SurumKodu + ")";
                        int kurulu = CihazdakiSurum(r.PaketAdi);
                        g.Uzak = kurulu >= 0 ? "telefon: " + kurulu : "telefonda yok";
                        g.Durum = kurulu < 0 ? "kurulabilir" : (r.SurumKodu > kurulu ? "güncelleme var" : (r.SurumKodu < kurulu ? "kutu eski" : "güncel"));
                        g.Guncelle = kurulu >= 0 && r.SurumKodu > kurulu;
                        // GitHub'da daha yeni sürüm var mı?
                        string repo = RepoBul(r.PaketAdi, incelenecek);
                        if (repo != null)
                        {
                            string indir, tag;
                            tag = GithubSurum(repo, out indir, out tag);
                            if (tag != null)
                            {
                                g.Uzak = (g.Uzak ?? "-") + " · GitHub " + repo + ": " + tag;
                                if (SurumKiyas(r.SurumAdi, tag) < 0)
                                {
                                    g.Durum = "GitHub: güncelleme var";
                                    g.Guncelle = true;
                                    g.Indir = indir;
                                }
                                else if (g.Durum == "güncel") g.Durum = "güncel (GitHub)";
                            }
                        }
                    }
                    catch (Exception ex) { g.Durum = "hata: " + ex.Message; }
                    finally { if (gecici != null) { try { Directory.Delete(gecici, true); } catch { } } }
                }
                else if (ext == ".zip")
                {
                    var mp = ModulePropOku(yol);
                    string yerelV, yerelC, ad, updateJson;
                    mp.TryGetValue("version", out yerelV);
                    mp.TryGetValue("versionCode", out yerelC);
                    mp.TryGetValue("name", out ad);
                    mp.TryGetValue("updateJson", out updateJson);
                    g.Yerel = ((ad ?? "-") + " " + (yerelV ?? "") + (yerelC != null ? " (" + yerelC + ")" : "")).Trim();
                    if (string.IsNullOrEmpty(updateJson)) g.Durum = "güncelleme kaynağı yok";
                    else
                    {
                        string indir, uzakV, uzakC;
                        uzakC = UzakModuleSurum(updateJson, out indir, out uzakV);
                        g.Uzak = "uzak: " + (uzakV ?? uzakC ?? "-");
                        g.Indir = indir;
                        string cmp = uzakC ?? uzakV;
                        if (cmp == null) g.Durum = "kontrol edilemedi (ağ?)";
                        else
                        {
                            int k = SurumKiyas(yerelC ?? yerelV ?? "0", cmp);
                            g.Durum = k < 0 ? "güncelleme var" : "güncel";
                            g.Guncelle = k < 0 && !string.IsNullOrEmpty(indir);
                        }
                    }
                }
                else continue;
                sonuc.Add(g);
            }
        }
        finally { Cursor = Cursors.Default; }

        if (sonuc.Count == 0) { Toast("Kontrol edilecek APK/modül yok.", Tema.Uyari); return; }

        var f = new Form
        {
            Text = "Güncelleme Kontrolü",
            Width = 820,
            Height = 460,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        f.Controls.Add(yer);
        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.FixedSingle, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        lv.Columns.Add("Dosya", 260);
        lv.Columns.Add("Yerel", 200);
        lv.Columns.Add("Uzak / Telefon", 170);
        lv.Columns.Add("Durum", 140);
        foreach (var g in sonuc)
        {
            var it = new ListViewItem(g.Ad);
            it.SubItems.Add(g.Yerel ?? "-");
            it.SubItems.Add(g.Uzak ?? "-");
            it.SubItems.Add(g.Durum ?? "-");
            if (g.Guncelle) it.ForeColor = Tema.Basari;
            else if ((g.Durum ?? "").StartsWith("hata") || (g.Durum ?? "").Contains("edilemedi")) it.ForeColor = Tema.Hata;
            else if (g.Durum == "kutu eski") it.ForeColor = Tema.Uyari;
            it.Tag = g;
            lv.Items.Add(it);
        }
        yer.Controls.Add(lv, 0, 0);
        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill };
        var btnUyg = new VurguButon { Text = "Güncelle", Width = 100 };
        var btnKapat = new IkincilButon { Text = "Kapat", Width = 90, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(btnUyg);
        alt.Controls.Add(btnKapat);
        yer.Controls.Add(alt, 0, 1);
        f.CancelButton = btnKapat;
        btnUyg.Click += delegate
        {
            var gunceller = sonuc.Where(x => x.Guncelle).ToList();
            if (gunceller.Count == 0) { Toast("Uygulanacak güncelleme yok.", Tema.Uyari); return; }
            string not = gunceller.Any(x => x.Dosya.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                ? "\n\nNot: KSU/Magisk modülleri telefonda KernelSU uygulamasından kurulmalıdır (TWRP önerilmez)."
                : "";
            if (MessageBox.Show(gunceller.Count + " güncelleme bulundu. Şimdi güncellensin mi?\n\n" + string.Join("\n", gunceller.Select(x => x.Ad).Take(10).ToArray()) + not, "Güncelleme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            f.Hide();
            try { GuncellemeleriUygula(gunceller); }
            finally { f.Close(); }
        };
        f.ShowDialog(this);
    }

    int CihazdakiSurum(string pkg)
    {
        if (secilen == null || string.IsNullOrEmpty(pkg)) return -1;
        foreach (var s in RunAdb("-s", secilen.Serial, "shell", "dumpsys package " + pkg))
        {
            var m = Regex.Match(s, "versionCode=(\\d+)");
            if (m.Success) return int.Parse(m.Groups[1].Value);
        }
        return -1;
    }

    Dictionary<string, string> ModulePropOku(string zipYolu)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        try
        {
            using (var z = ZipFile.OpenRead(zipYolu))
            {
                var e = z.Entries.FirstOrDefault(x => x.FullName.EndsWith("module.prop", StringComparison.OrdinalIgnoreCase));
                if (e == null) return d;
                using (var s = e.Open())
                using (var sr = new StreamReader(s))
                {
                    string satir;
                    while ((satir = sr.ReadLine()) != null)
                    {
                        int i = satir.IndexOf('=');
                        if (i <= 0) continue;
                        d[satir.Substring(0, i).Trim()] = satir.Substring(i + 1).Trim();
                    }
                }
            }
        }
        catch { }
        return d;
    }

    // updateJson'dan uzak versionCode/version ve zipUrl oku
    string UzakModuleSurum(string updateJson, out string indirUrl, out string uzakSurum)
    {
        indirUrl = null; uzakSurum = null;
        if (string.IsNullOrEmpty(updateJson)) return null;
        try
        {
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "GSMTuner");
                string json = wc.DownloadString(updateJson);
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                object v;
                if (d.TryGetValue("zipUrl", out v) && v != null) indirUrl = v.ToString();
                if (d.TryGetValue("version", out v) && v != null) uzakSurum = v.ToString();
                if (d.TryGetValue("versionCode", out v) && v != null) return v.ToString();
            }
        }
        catch { }
        return uzakSurum;
    }

    void GuncellemeleriUygula(List<GuncellemeGirdi> gunceller)
    {
        int ok = 0, fail = 0;
        Cursor = Cursors.WaitCursor;
        foreach (var g in gunceller)
        {
            try
            {
                if (g.Dosya.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(g.Dosya, g.Dosya + ".eski", true);
                    using (var wc = new System.Net.WebClient())
                    {
                        wc.Headers.Add("User-Agent", "GSMTuner");
                        wc.DownloadFile(g.Indir, g.Dosya);
                    }
                    ok++;
                    Log("Modül güncellendi: " + g.Ad + "  (eski: .eski uzantılı)");
                }
                else if (!string.IsNullOrEmpty(g.Indir))
                {
                    string yeni = Path.Combine(Path.GetDirectoryName(g.Dosya), Path.GetFileNameWithoutExtension(g.Dosya) + "_github.apk");
                    File.Copy(g.Dosya, g.Dosya + ".eski", true);
                    using (var wc = new System.Net.WebClient())
                    {
                        wc.Headers.Add("User-Agent", "GSMTuner");
                        wc.DownloadFile(g.Indir, yeni);
                    }
                    ok++;
                    Log("GitHub güncellemesi indirildi: " + yeni);
                    if (secilen != null)
                    {
                        string ozet2;
                        if (ApkDosyasiKur(yeni, out ozet2)) Log("Kuruldu: " + ozet2);
                        else Log("Kurulum başarısız: " + ozet2);
                    }
                }
                else
                {
                    string ozet;
                    if (ApkDosyasiKur(g.Dosya, out ozet)) ok++;
                    else fail++;
                    Log("APK güncelleme: " + g.Ad + " - " + ozet);
                }
            }
            catch (Exception ex) { fail++; Log("Güncelleme hatası: " + g.Ad + " - " + ex.Message); }
        }
        Cursor = Cursors.Default;
        Toast(ok + " güncellendi, " + fail + " hatalı.", fail == 0 ? Tema.Basari : Tema.Uyari);
        KutuYenile();
    }

    // Paket adina gore bilinen depo; yoksa APK icindeki github adresinden tahmin
    string RepoBul(string paketAdi, string apkYolu)
    {
        string repo;
        if (!string.IsNullOrEmpty(paketAdi) && repoEsleme.TryGetValue(paketAdi, out repo)) return repo;
        try
        {
            foreach (var aday in ApkAnaliz.GithubDepolari(apkYolu))
            {
                if (yokSayRepo.Contains(aday)) continue;
                return aday;
            }
        }
        catch { }
        return null;
    }

    // GitHub son release: tag + (varsa) APK asset baglantisi
    string GithubSurum(string repo, out string indirUrl, out string tag)
    {
        indirUrl = null;
        tag = null;
        try
        {
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "GSMTuner");
                string json = wc.DownloadString("https://api.github.com/repos/" + repo + "/releases/latest");
                var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                object v;
                if (d.TryGetValue("tag_name", out v) && v != null) tag = v.ToString();
                if (d.TryGetValue("assets", out v) && v != null)
                {
                    var liste = v as IEnumerable;
                    if (liste != null)
                        foreach (var o in liste)
                        {
                            var ad = o as Dictionary<string, object>;
                            if (ad == null) continue;
                            object nm, du;
                            if (ad.TryGetValue("name", out nm) && ad.TryGetValue("browser_download_url", out du) && nm != null && du != null)
                            {
                                if (nm.ToString().ToLowerInvariant().EndsWith(".apk")) { indirUrl = du.ToString(); break; }
                            }
                        }
                }
            }
        }
        catch { }
        return tag;
    }

    // "v1.2.3" / "1.2.3 (456)" gibi sürümleri sayısal parça bazında karşılaştır
    int SurumKiyas(string a, string b)
    {
        if (a == null) a = "0";
        if (b == null) b = "0";
        var pa = Regex.Matches(a, "\\d+").Cast<Match>().Select(x => long.Parse(x.Value)).ToList();
        var pb = Regex.Matches(b, "\\d+").Cast<Match>().Select(x => long.Parse(x.Value)).ToList();
        int n = Math.Max(pa.Count, pb.Count);
        for (int i = 0; i < n; i++)
        {
            long x = i < pa.Count ? pa[i] : 0;
            long y = i < pb.Count ? pb[i] : 0;
            if (x != y) return x.CompareTo(y);
        }
        return 0;
    }

    // =====================================================================
    //  RECOVERY (TWRP) YUKLEME EKRANI
    // =====================================================================
    void KurRecoveryEkrani()
    {
        var p = ekranlar["recovery"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 132));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        lblRecModel = new Label { Text = "Cihaz seçilmedi", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 10) };
        lblRecDurum = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 38) };
        lblRecPart = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = false, Width = 900, Height = 18, Location = new Point(14, 62), Tag = "alt", AutoEllipsis = true };
        kart.Controls.Add(lblRecModel);
        kart.Controls.Add(lblRecDurum);
        kart.Controls.Add(lblRecPart);
        kart.Controls.Add(new Label { Text = "Yerel görseller GSMTuner ve üst klasörde aranır · Resmi: dl.twrp.me · yoksa GitHub.\nÇift tık = indir · Odin'siz yazma için Heimdall: " + (HeimdallExe() != null ? "hazır (apks\\heimdall)" : "yok"), Font = Tema.FontKucuk, AutoSize = false, Width = 920, Height = 36, Location = new Point(14, 86), Tag = "alt" });
        yer.Controls.Add(kart, 0, 0);

        lvRecovery = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvRecovery.Columns.Add("Dosya", 300);
        lvRecovery.Columns.Add("Sürüm", 180);
        lvRecovery.Columns.Add("Kaynak", 160);
        lvRecovery.Columns.Add("Boyut", 80);
        lvRecovery.Columns.Add("Durum", 160);
        lvRecovery.DoubleClick += delegate { RecoveryIndir(); };
        var lvMenu = new ContextMenuStrip();
        lvMenu.Items.Add(new ToolStripMenuItem("Seçili dosyayı sil", null, delegate { RecoveryDosyaSil(); }));
        lvRecovery.ContextMenuStrip = lvMenu;
        yer.Controls.Add(lvRecovery, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bYenile = new IkincilButon { Text = "Tara / Yenile", Width = 110, Height = 28 };
        bYenile.Click += delegate { RecoveryTara(true); };
        var bGozat = new IkincilButon { Text = "Gözat...", Width = 80, Height = 28 };
        bGozat.Click += delegate { RecoveryGozat(); };
        var bIndir = new IkincilButon { Text = "İndir", Width = 70, Height = 28 };
        bIndir.Click += delegate { RecoveryIndir(); };
        var bFast = new IkincilButon { Text = "Fastboot ile yükle", Width = 130, Height = 28 };
        bFast.Click += delegate { RecoveryFastboot(); };
        var bDd = new IkincilButon { Text = "Root ile yükle (dd)", Width = 130, Height = 28 };
        bDd.Click += delegate { RecoveryDd(); };
        var bSd = new IkincilButon { Text = "/sdcard'a gönder", Width = 120, Height = 28 };
        bSd.Click += delegate { RecoverySdcard(); };
        var bOdin = new IkincilButon { Text = "Odin .tar hazırla", Width = 120, Height = 28 };
        bOdin.Click += delegate { RecoveryOdinTar(); };
        var bYedek = new IkincilButon { Text = "Recovery'yi yedekle", Width = 130, Height = 28 };
        bYedek.Click += delegate { RecoveryYedekle(); };
        var bDownload = new IkincilButon { Text = "Download modu", Width = 110, Height = 28 };
        bDownload.Click += delegate { DownloadModunaAl(); };
        var bOdinAc = new IkincilButon { Text = "Odin'i aç", Width = 90, Height = 28 };
        bOdinAc.Click += delegate { OdinAc(); };
        alt.Controls.Add(bYenile);
        alt.Controls.Add(bGozat);
        alt.Controls.Add(bIndir);
        alt.Controls.Add(bFast);
        alt.Controls.Add(bDd);
        alt.Controls.Add(bSd);
        alt.Controls.Add(bOdin);
        alt.Controls.Add(bYedek);
        alt.Controls.Add(bDownload);
        alt.Controls.Add(bOdinAc);
        if (HeimdallExe() != null)
        {
            var bHeimdall = new IkincilButon { Text = "Heimdall ile yükle", Width = 130, Height = 28 };
            bHeimdall.Click += delegate { HeimdallYukle(); };
            alt.Controls.Add(bHeimdall);
        }
        cbTumYerel = new CheckBox { Text = "Farklı modelleri de göster", AutoSize = true, Margin = new Padding(10, 9, 0, 0) };
        cbTumYerel.CheckedChanged += delegate { RecoveryTara(sonTaramaOnline); };
        alt.Controls.Add(cbTumYerel);
        yer.Controls.Add(alt, 0, 2);
    }

    //  TWRP KOMUT PANELI
    // Ekran/dokunmatik arızalı telefonlar icin TWRP komut seti:
    // rom yukleme, data format, cache temizleme, factory reset,
    // reboot (system/recovery/download/fastboot) ve terminal.
    Label lblTwrpDurum;
    CheckedListBox clbTwrpBolumler;
    Label lblTwrpBolumBilgi;
    CheckBox cbTwrpRomReboot;
    ComboBox cbTwrpRomMod;
    Label lblTwrpIslem;
    ProgressBar prgTwrp;
    Button btnTwrpTusGonder;
    ComboBox cbTwrpTus;
    CheckBox cbTwrpOtoTus;
    Timer twrpIslemTimer;
    volatile bool twrpIslemAktif;
    volatile string twrpAsama = "";
    volatile int twrpYuzde = -1;
    volatile string twrpTuşNotu = "";
    volatile bool twrpSonBasarili = true;
    volatile string twrpSonMesaj = "";

    // TWRP: ekran/dokunmatik kullanmadan adb + twrp/root komutlariyla cihaz yonetimi
    void KurTwrpEkrani()
    {
        var p = ekranlar["twrp"];
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        p.Controls.Add(akis);

        // 1) Durum karti
        var durum = new KartPanel { Width = 920, Height = 86, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        durum.Controls.Add(new Label { Text = "TWRP (dokunmatiksiz komut merkezi)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        lblTwrpDurum = new Label { Text = "Cihaz seçilmedi", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 34), Tag = "alt" };
        durum.Controls.Add(lblTwrpDurum);
        durum.Controls.Add(new Label { Text = "Tüm komut çıktıları ve hatalar alttaki LOG paneline yazılır. Yazma/wipe işlemleri onay ister.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 56), Tag = "alt" });
        akis.Controls.Add(durum);

        // 1b) Islem durumu seridi (aktarim %, flash asamasi, tus bekleme)
        var islemKart = new KartPanel { Width = 920, Height = 82, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        lblTwrpIslem = new Label { Text = "İşlem yok · hazır", Font = Tema.FontGovde, AutoSize = false, Width = 890, Height = 20, Location = new Point(12, 8) };
        islemKart.Controls.Add(lblTwrpIslem);
        prgTwrp = new ProgressBar { Left = 12, Top = 34, Width = 500, Height = 16, Minimum = 0, Maximum = 100, Value = 0 };
        islemKart.Controls.Add(prgTwrp);
        cbTwrpOtoTus = new CheckBox { Text = "Tuş istenirse otomatik bas", AutoSize = true, Location = new Point(530, 32), Checked = true };
        islemKart.Controls.Add(cbTwrpOtoTus);
        cbTwrpTus = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Location = new Point(700, 30) };
        cbTwrpTus.Items.AddRange(new object[] { "Ses Açma", "Ses Kısma", "Enter", "Power", "Geri" });
        cbTwrpTus.SelectedIndex = 0;
        islemKart.Controls.Add(cbTwrpTus);
        btnTwrpTusGonder = new IkincilButon { Text = "Tuş gönder", Width = 100, Height = 26, Location = new Point(816, 28), Enabled = false };
        btnTwrpTusGonder.Click += delegate { TwrpTusGonder(); };
        islemKart.Controls.Add(btnTwrpTusGonder);
        akis.Controls.Add(islemKart);

        twrpIslemTimer = new Timer { Interval = 150 };
        twrpIslemTimer.Tick += delegate { TwrpIslemDurumGuncelle(); };
        twrpIslemTimer.Start();

        // 2) ROM yukleme karti
        string romYol = null;
        var romKart = new KartPanel { Width = 920, Height = 104, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        romKart.Controls.Add(new Label { Text = "ROM Yükleme (ZIP / paket)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        var lblRom = new Label { Text = "ROM seçilmedi", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 34), Tag = "alt" };
        romKart.Controls.Add(lblRom);
        var romAlt = new FlowLayoutPanel { Left = 12, Top = 58, Width = 890, Height = 36, WrapContents = false };
        var bRomSec = new IkincilButon { Text = "ROM Seç (.zip)...", Width = 140, Height = 28 };
        bRomSec.Click += delegate
        {
            var ofd = new OpenFileDialog { Filter = "TWRP ROM / ZIP|*.zip|Tüm dosyalar|*.*", Title = "Yüklenecek ROM ZIP seçin" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            romYol = ofd.FileName;
            lblRom.Text = Path.GetFileName(romYol) + "  (" + (new FileInfo(romYol).Length / 1024 / 1024) + " MB)";
        };
        var bRomYuk = new VurguButon { Text = "ROM'u Yükle", Width = 120, Height = 28 };
        bRomYuk.Click += delegate { TwrpRomYukle(romYol); };
        cbTwrpRomReboot = new CheckBox { Text = "Bittikten sonra restart et:", AutoSize = true, Margin = new Padding(14, 7, 4, 0) };
        cbTwrpRomMod = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 110, Margin = new Padding(0, 3, 0, 0) };
        cbTwrpRomMod.Items.AddRange(new object[] { "Sistem", "Recovery", "Download", "Fastboot" });
        cbTwrpRomMod.SelectedIndex = 0;
        romAlt.Controls.Add(bRomSec);
        romAlt.Controls.Add(bRomYuk);
        romAlt.Controls.Add(cbTwrpRomReboot);
        romAlt.Controls.Add(cbTwrpRomMod);
        romKart.Controls.Add(romAlt);
        akis.Controls.Add(romKart);

        // 3) dd ile bolum imaji yazma
        string ddImaj = null;
        var ddKart = new KartPanel { Width = 920, Height = 104, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        ddKart.Controls.Add(new Label { Text = "Bölüm İmajı Yaz (dd / system, vendor, boot...)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        var lblDd = new Label { Text = "İmaj seçilmedi · sparse imaj otomatik ham'a çevrilir", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 34), Tag = "alt" };
        ddKart.Controls.Add(lblDd);
        var ddAlt = new FlowLayoutPanel { Left = 12, Top = 58, Width = 890, Height = 36, WrapContents = false };
        var bDdSec = new IkincilButon { Text = "İmaj Seç (.img)...", Width = 140, Height = 28 };
        bDdSec.Click += delegate
        {
            var ofd = new OpenFileDialog { Filter = "Bölüm imajı|*.img|Tüm dosyalar|*.*", Title = "Yazılacak bölüm imajını seçin" };
            if (ofd.ShowDialog(this) != DialogResult.OK) return;
            ddImaj = ofd.FileName;
            lblDd.Text = Path.GetFileName(ddImaj) + "  (" + (new FileInfo(ddImaj).Length / 1024 / 1024) + " MB)" + (SparseMi(ddImaj) ? " [sparse]" : "");
        };
        var cbDdBolum = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 140, Margin = new Padding(0, 4, 6, 0) };
        cbDdBolum.Items.AddRange(new object[] { "system", "vendor", "boot", "init_boot", "recovery", "dtbo", "vbmeta", "vbmeta_system", "product", "system_ext", "odm", "modem", "efs", "persist", "cache", "userdata" });
        cbDdBolum.SelectedIndex = 0;
        var bDdYaz = new VurguButon { Text = "dd ile Yaz", Width = 110, Height = 28 };
        bDdYaz.Click += delegate { TwrpDdYaz(ddImaj, cbDdBolum.Text); };
        ddAlt.Controls.Add(bDdSec);
        ddAlt.Controls.Add(lblDd);
        ddAlt.Controls.Add(cbDdBolum);
        ddAlt.Controls.Add(bDdYaz);
        ddKart.Controls.Add(ddAlt);
        akis.Controls.Add(ddKart);

        // 4) Bolum yedekleme karti
        var yedKart = new KartPanel { Width = 920, Height = 210, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        yedKart.Controls.Add(new Label { Text = "Bölüm Yedekleme (dd → PC)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        lblTwrpBolumBilgi = new Label { Text = "Bölüm listesi için 'Yenile'ye basın", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 32), Tag = "alt" };
        yedKart.Controls.Add(lblTwrpBolumBilgi);
        clbTwrpBolumler = new CheckedListBox { Left = 12, Top = 56, Width = 890, Height = 108, CheckOnClick = true, BorderStyle = BorderStyle.None, Font = Tema.FontKucuk, MultiColumn = true, ColumnWidth = 180 };
        yedKart.Controls.Add(clbTwrpBolumler);
        var yedAlt = new FlowLayoutPanel { Left = 12, Top = 168, Width = 890, Height = 34, WrapContents = false };
        var bBolumYenile = new IkincilButon { Text = "Bölümleri Yenile", Width = 130, Height = 26 };
        bBolumYenile.Click += delegate { TwrpBolumListele(); };
        var bBolumTumu = new IkincilButon { Text = "Tümünü seç", Width = 100, Height = 26 };
        bBolumTumu.Click += delegate { for (int i = 0; i < clbTwrpBolumler.Items.Count; i++) clbTwrpBolumler.SetItemChecked(i, true); };
        var bBolumKritik = new IkincilButon { Text = "Kritik seç", Width = 100, Height = 26 };
        bBolumKritik.Click += delegate
        {
            string[] onemli = { "efs", "persist", "modem", "boot", "recovery", "param", "vbmeta", "dtbo", "keydata" };
            for (int i = 0; i < clbTwrpBolumler.Items.Count; i++)
            {
                string ad = (clbTwrpBolumler.Items[i] as string ?? "").ToLowerInvariant();
                clbTwrpBolumler.SetItemChecked(i, onemli.Any(x => ad.Contains(x)));
            }
        };
        var bBolumYedek = new VurguButon { Text = "Seçili Bölümleri Yedekle", Width = 180, Height = 26 };
        bBolumYedek.Click += delegate { TwrpBolumYedek(); };
        var bNandroid = new IkincilButon { Text = "TWRP nandroid çek", Width = 140, Height = 26 };
        bNandroid.Click += delegate { KurtarmaYedekle(); };
        yedAlt.Controls.Add(bBolumYenile);
        yedAlt.Controls.Add(bBolumTumu);
        yedAlt.Controls.Add(bBolumKritik);
        yedAlt.Controls.Add(bBolumYedek);
        yedAlt.Controls.Add(bNandroid);
        yedKart.Controls.Add(yedAlt);
        akis.Controls.Add(yedKart);

        // 5) Wipe / format karti
        var wipeKart = new KartPanel { Width = 920, Height = 84, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        wipeKart.Controls.Add(new Label { Text = "Temizleme / Format", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        var wipeAlt = new FlowLayoutPanel { Left = 12, Top = 38, Width = 890, Height = 36, WrapContents = false };
        var bWCache = new IkincilButon { Text = "Cache temizle", Width = 120, Height = 28 };
        bWCache.Click += delegate { TwrpOnayliKomut("TWRP cache temizlenecek. Devam edilsin mi?", "twrp wipe cache", "Cache temizleme"); };
        var bWDalvik = new IkincilButon { Text = "Dalvik / ART", Width = 120, Height = 28 };
        bWDalvik.Click += delegate { TwrpOnayliKomut("Dalvik / ART önbelleği temizlenecek. Devam edilsin mi?", "twrp wipe dalvik", "Dalvik temizleme"); };
        var bWData = new IkincilButon { Text = "Data formatla", Width = 120, Height = 28 };
        bWData.Click += delegate { TwrpOnayliKomut("DİKKAT: /data formatlanacak, TÜM VERİLER SİLİNECEK!\n\nDevam edilsin mi?", "twrp format data", "Data formatlama"); };
        var bWFactory = new IkincilButon { Text = "Fabrika sıfırla", Width = 130, Height = 28 };
        bWFactory.Click += delegate { TwrpOnayliKomut("DİKKAT: Data + Cache + Dalvik silinecek (fabrika sıfırlama).\n\nDevam edilsin mi?", "twrp wipe data; twrp wipe cache; twrp wipe dalvik", "Fabrika sıfırlama"); };
        wipeAlt.Controls.Add(bWCache);
        wipeAlt.Controls.Add(bWDalvik);
        wipeAlt.Controls.Add(bWData);
        wipeAlt.Controls.Add(bWFactory);
        wipeKart.Controls.Add(wipeAlt);
        akis.Controls.Add(wipeKart);

        // 6) Restart karti
        var rebKart = new KartPanel { Width = 920, Height = 84, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        rebKart.Controls.Add(new Label { Text = "Restart", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        var rebAlt = new FlowLayoutPanel { Left = 12, Top = 38, Width = 890, Height = 36, WrapContents = false };
        Action<string, string> rebEkle = delegate(string metin, string mod)
        {
            var b = new IkincilButon { Text = metin, Width = 110, Height = 28 };
            b.Click += delegate { YenidenBaslat(mod); };
            rebAlt.Controls.Add(b);
        };
        rebEkle("Sistem", "reboot");
        rebEkle("Recovery", "recovery");
        rebEkle("Download", "download");
        rebEkle("Fastboot", "fastboot");
        rebEkle("Kapat", "shutdown");
        rebKart.Controls.Add(rebAlt);
        akis.Controls.Add(rebKart);

        // 7) TWRP / Root komutlari + terminal
        var komutKart = new KartPanel { Width = 920, Height = 116, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        komutKart.Controls.Add(new Label { Text = "TWRP / Root Komutları", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        var k1 = new FlowLayoutPanel { Left = 12, Top = 38, Width = 890, Height = 32, WrapContents = false };
        var k2 = new FlowLayoutPanel { Left = 12, Top = 74, Width = 890, Height = 32, WrapContents = false };
        Action<FlowLayoutPanel, string, Action> kButon = delegate(FlowLayoutPanel pnl, string metin, Action islem)
        {
            var b = new IkincilButon { Text = metin, Width = 128, Height = 26 };
            b.Click += delegate { try { islem(); } catch (Exception ex) { Log("TWRP komut hatası: " + ex.Message); Toast("Hata: " + ex.Message, Tema.Hata); } };
            pnl.Controls.Add(b);
        };
        kButon(k1, "Root / TWRP kontrolü", delegate { TwrpDurumGuncelle(); });
        kButon(k1, "Mount system", delegate { TwrpKomut("twrp mount system"); });
        kButon(k1, "Unmount system", delegate { TwrpKomut("twrp unmount system"); });
        kButon(k1, "Mount data", delegate { TwrpKomut("twrp mount data"); });
        kButon(k1, "Veriyi şifre aç", delegate { TwrpDecrypt(); });
        kButon(k1, "ADB Sideload", delegate { TwrpSideload(); });
        kButon(k2, "TWRP sürümü", delegate { TwrpKomut("getprop ro.twrp.version"); });
        kButon(k2, "Bölüm listesi", delegate { TwrpKomut("ls -l /dev/block/by-name"); });
        kButon(k2, "Disk alanı (df)", delegate { TwrpKomut("df -h"); });
        kButon(k2, "Terminal'i aç", delegate { EkranSec("terminal"); });
        kButon(k2, "Komutları kopyala", delegate
        {
            try
            {
                Clipboard.SetText("twrp install /sdcard/rom.zip\r\ntwrp wipe cache\r\ntwrp wipe dalvik\r\ntwrp format data\r\n" +
                                  "dd if=/sdcard/system.img of=/dev/block/by-name/system bs=4M\r\nadb sideload rom.zip\r\nadb reboot system");
                Toast("Komutlar kopyalandı.", Tema.Basari);
            }
            catch { }
        });
        komutKart.Controls.Add(k1);
        komutKart.Controls.Add(k2);
        akis.Controls.Add(komutKart);

        // 8) ADB yetkisi / dokunmatiksiz otomatik yetkilendirme
        var adbKart = new KartPanel { Width = 920, Height = 116, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        adbKart.Controls.Add(new Label { Text = "ADB Yetkisi (Dokunmatiksiz Açılış)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        adbKart.Controls.Add(new Label { Text = "ROM sıfırladığında USB hata ayıklama kaybolmasın: PC anahtarı güvenilir listeye eklenir, adb_enabled=1 yazılır.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 30), Tag = "alt" });
        var a1 = new FlowLayoutPanel { Left = 12, Top = 54, Width = 890, Height = 30, WrapContents = false };
        var a2 = new FlowLayoutPanel { Left = 12, Top = 82, Width = 890, Height = 30, WrapContents = false };
        Action<FlowLayoutPanel, string, Action, bool> aButon = delegate(FlowLayoutPanel pnl, string metin, Action islem, bool vurgu)
        {
            var b = vurgu ? (Button)new VurguButon { Width = 190, Height = 26 } : new IkincilButon { Width = 160, Height = 26 };
            b.Text = metin;
            b.Click += delegate { try { islem(); } catch (Exception ex) { Log("[HATA] ADB yetkisi: " + ex.Message); Toast("Hata: " + ex.Message, Tema.Hata); } };
            pnl.Controls.Add(b);
        };
        aButon(a1, "ADB Durumunu Kontrol Et", delegate { TwrpAdbDurum(); }, false);
        aButon(a1, "Vendor + System Prop Aç (Samsung)", delegate { TwrpAdbSecureProp(); }, true);
        aButon(a1, "PC Anahtarını Ekle", delegate { TwrpAdbAnahtarEkle(); }, false);
        aButon(a2, "TEK TIK: ADB Yetkisini Tamir Et", delegate
        {
            Log("=== TEK TIK ADB YETKİ TAMİRİ ===");
            TwrpAdbSecureProp();
            TwrpAdbAnahtarEkle();
            TwrpAdbSettingsAc();
            Log("=== TAMİR BİTTİ · şimdi Restart > Sistem ===");
            Toast("ADB yetkisi tamir edildi · şimdi Sistem'e restart edin.", Tema.Basari);
        }, true);
        aButon(a2, "adb_keys İzin/SELinux Düzelt", delegate { bool ok = TwrpAdbAnahtarIzinleri(); Toast(ok ? "adb_keys izinleri düzeltildi." : "İzinler kontrol edilemedi - LOG'a bakın.", ok ? Tema.Basari : Tema.Uyari); }, false);
        aButon(a2, "build.prop Yedeğini Geri Yükle", delegate { TwrpAdbBuildPropGeriYukle(); }, false);
        aButon(a2, "Yetkisiz Cihaz Tanılama", delegate { TwrpYetkisizTani(); }, false);
        adbKart.Controls.Add(a1);
        adbKart.Controls.Add(a2);
        akis.Controls.Add(adbKart);
    }

    // adb shell komutunu calistirir; her satiri LOG'a, hata satirlarini [HATA] ile yazar
    bool TwrpCalistir(string etiket, string komut)
    {
        var r = RunAdb("-s", secilen.Serial, "shell", komut);
        bool hata = false;
        foreach (var s in r)
        {
            string sat = (s ?? "").Trim();
            if (sat.Length == 0) continue;
            bool hataSatiri = sat.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                           || sat.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                           || sat.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                           || sat.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                           || sat.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;
            if (hataSatiri) hata = true;
            Log((hataSatiri ? "[HATA] " : "") + etiket + ": " + sat);
        }
        // TWRP ekranindaki islem mesajlari recovery.log'da tutulur
        TwrpRecoveryLogOku(35);
        Log((hata ? "[HATA] " : "[TAMAM] ") + etiket + " -> " + komut);
        return !hata;
    }

    void TwrpKomut(string komut)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        bool ok = TwrpCalistir("TWRP", komut);
        Toast(ok ? komut + " tamam (çıktı LOG'da)." : komut + " hata verdi - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
    }

    void TwrpOnayliKomut(string soru, string komut, string etiket)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show(soru, etiket, MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        bool ok = TwrpCalistir(etiket, komut);
        Toast(ok ? etiket + " tamam (çıktı LOG'da)." : etiket + " hata verdi - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
    }

    void TwrpDurumGuncelle()
    {
        if (lblTwrpDurum == null) return;
        if (secilen == null) { lblTwrpDurum.Text = "Cihaz seçilmedi"; return; }
        string twrp = Shell("getprop ro.twrp.version").Trim();
        string uid = Shell("id -u").Trim();
        string durum = twrp.Length > 0 ? "TWRP " + twrp : (uid == "0" ? "root kabuk (TWRP/root)" : "normal sistem (root yok)");
        lblTwrpDurum.Text = "Cihaz: " + secilen.Serial + "   ·   " + durum + "   ·   uid=" + (uid.Length > 0 ? uid : "?");
        Log("TWRP durumu: " + lblTwrpDurum.Text);
    }

    // TWRP / Samsung / AOSP farkli bolum yollarini deneyip gercek bolum adlarini listeler
    void TwrpBolumListele()
    {
        if (clbTwrpBolumler == null) return;
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var dizinler = new List<string> { "/dev/block/by-name", "/dev/block/bootdevice/by-name", "/dev/block/mapper" };
        var aday = RunAdbSure(8000, "-s", secilen.Serial, "shell", "ls -d /dev/block/platform/*/by-name /dev/block/*/by-name 2>/dev/null");
        foreach (var s in aday)
        {
            string t = (s ?? "").Trim();
            if (t.StartsWith("/dev/block/") && !dizinler.Contains(t)) dizinler.Add(t);
        }
        var adlar = new List<string>();
        string kaynak = "";
        foreach (var dir in dizinler)
        {
            var cikti = RunAdbSure(8000, "-s", secilen.Serial, "shell", "ls -1 " + dir + " 2>/dev/null");
            var yerel = new List<string>();
            foreach (var s in cikti)
            {
                string t = (s ?? "").Trim();
                if (t.Length == 0 || t.StartsWith("/") || t.StartsWith("total ") || t.Contains(":") || t.StartsWith("ls:")) continue;
                if (!Regex.IsMatch(t, "^[A-Za-z0-9._-]+$")) continue;
                if (t == "by-name" || t == "mapper" || t == "block") continue;
                if (!yerel.Contains(t, StringComparer.OrdinalIgnoreCase)) yerel.Add(t);
            }
            if (yerel.Count > adlar.Count) { adlar = yerel; kaynak = dir; }
        }
        // son care: /proc/partitions
        if (adlar.Count == 0)
        {
            var parc = RunAdbSure(8000, "-s", secilen.Serial, "shell", "cat /proc/partitions");
            foreach (var s in parc)
            {
                var m = Regex.Match((s ?? "").Trim(), "^\\d+\\s+\\d+\\s+(\\d+)\\s+(\\S+)$");
                if (m.Success && !adlar.Contains(m.Groups[2].Value)) adlar.Add(m.Groups[2].Value);
            }
            kaynak = "/proc/partitions";
        }
        clbTwrpBolumler.Items.Clear();
        foreach (var ad in adlar.OrderBy(x => x)) clbTwrpBolumler.Items.Add(ad, false);
        if (lblTwrpBolumBilgi != null)
            lblTwrpBolumBilgi.Text = adlar.Count > 0 ? adlar.Count + " bölüm · " + kaynak : "Bölüm bulunamadı (TWRP/root gerekir)";
        Log("TWRP bölüm listesi (" + kaynak + "): " + adlar.Count + " bölüm" + (adlar.Count > 0 ? " -> " + string.Join(", ", adlar.Take(12).ToArray()) : ""));
        if (adlar.Count == 0) Toast("Bölüm listesi okunamadı - LOG'a bakın.", Tema.Uyari);
    }

    // TWRP'nin kendi ekranina yazdigi install/wipe mesajlarini recovery.log'dan alip LOG'a yazar
    void TwrpRecoveryLogOku(int satir)
    {
        if (secilen == null) return;
        var kaynaklar = new[] { "/tmp/recovery.log", "/cache/recovery/log", "/sdcard/TWRP/recovery.log" };
        foreach (var dosya in kaynaklar)
        {
            var c = RunAdbSure(8000, "-s", secilen.Serial, "shell", "tail -n " + satir + " " + dosya + " 2>/dev/null");
            var satirlar = c.Where(x => !string.IsNullOrWhiteSpace(x) && !x.StartsWith("tail:") && !x.Contains("No such file")).ToList();
            if (satirlar.Count == 0) continue;
            int n = 0;
            foreach (var s in satirlar)
            {
                string t = s.Trim();
                if (t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                    || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                    || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                    || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                    || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0)
                    Log("[TWRP HATA] " + t);
                else
                    Log("[TWRP] " + t);
                if (++n >= 50) break;
            }
            return;
        }
    }

    // Arka planda adb calistirir, her satiri LOG'a yazar, yuzdeyi yakalar
    // satirHata varsa o satir hata olarak isaretlenir; donus: hata var mi
    bool TwrpAkisliCalistir(string etiket, string[] argumanlar, bool yuzdeTakip)
    {
        try
        {
            var psi = new ProcessStartInfo("adb");
            foreach (var a in argumanlar) psi.Arguments += (psi.Arguments.Length > 0 ? " " : "") + "\"" + a.Replace("\"", "\\\"") + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.StandardOutputEncoding = Encoding.UTF8;
            psi.StandardErrorEncoding = Encoding.UTF8;
            using (var p = Process.Start(psi))
            {
                var tErr = p.StandardError.ReadToEndAsync();
                string sat;
                bool hata = false;
                int sonYuzde = -1;
                while ((sat = p.StandardOutput.ReadLine()) != null)
                {
                    string t = sat.Trim();
                    if (t.Length == 0) continue;
                    if (yuzdeTakip)
                    {
                        var m = Regex.Match(t, "\\[\\s*(\\d{1,3})%\\]");
                        if (m.Success)
                        {
                            int y = Math.Min(100, int.Parse(m.Groups[1].Value));
                            if (y != sonYuzde)
                            {
                                sonYuzde = y;
                                twrpYuzde = y;
                                if (y % 10 == 0 || y == 100) Log("[" + etiket + "] %" + y);
                            }
                            continue;
                        }
                    }
                    bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (h) hata = true;
                    Log((h ? "[HATA] " : "") + "[" + etiket + "] " + t);
                    // TWRP ekraninda tus onayi isteyen mesajlar
                    if (t.IndexOf("press ", StringComparison.OrdinalIgnoreCase) >= 0
                        || t.IndexOf("volume", StringComparison.OrdinalIgnoreCase) >= 0
                        || t.IndexOf("swipe", StringComparison.OrdinalIgnoreCase) >= 0
                        || t.IndexOf("confirm", StringComparison.OrdinalIgnoreCase) >= 0)
                        twrpTuşNotu = t;
                }
                p.WaitForExit(300000);
                if (p.ExitCode != 0) hata = true;
                string err = "";
                try { err = tErr.Result ?? ""; } catch { }
                foreach (var s in err.Replace("\r", "").Split('\n'))
                {
                    string t = s.Trim();
                    if (t.Length == 0) continue;
                    bool eh = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                          || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (eh) { hata = true; Log("[HATA] [" + etiket + "] " + t); }
                    else Log("[" + etiket + "] " + t);
                }
                return !hata;
            }
        }
        catch (Exception ex) { Log("[HATA] [" + etiket + "] " + ex.Message); return false; }
    }

    // ROM kurulumundan ONCE cihaz durumunu ayrintili raporla
    void TwrpOnKontrol(string yol, long zipBoy)
    {
        Log("=== ROM ÖN KONTROL ===");
        string twrp = Shell("getprop ro.twrp.version").Trim();
        string uid = Shell("id -u").Trim();
        Log("Cihaz: " + secilen.Serial + "   ·   Mod: " + (twrp.Length > 0 ? "TWRP " + twrp : "TWRP tespit edilemedi") + "   ·   root uid=" + (uid.Length > 0 ? uid : "?"));
        if (twrp.Length == 0 && uid != "0")
            Log("[UYARI] TWRP/root görünmüyor; kurulum komutu çalışmayabilir.");

        string crypto = Shell("getprop ro.crypto.state").Trim();
        string cryptoType = Shell("getprop ro.crypto.type").Trim();
        bool sifreli = crypto.Equals("encrypted", StringComparison.OrdinalIgnoreCase);
        Log("Data şifreleme: " + (sifreli ? "ŞİFRELİ" : (crypto.Length > 0 ? "ŞİFRESİZ (" + crypto + ")" : "bilinmiyor")) + (cryptoType.Length > 0 ? " · tip=" + cryptoType : ""));
        var mount = RunAdb("-s", secilen.Serial, "shell", "mount");
        bool dataBagli = mount.Any(x => Regex.IsMatch(x ?? "", "\\son\\s+/data\\s"));
        Log("Data bölümü: " + (dataBagli ? "bağlı (mounted)" : "bağlı DEĞİL / wipe veya şifreli olabilir"));
        var dataIcerik = RunAdb("-s", secilen.Serial, "shell", "ls -A /data 2>/dev/null");
        int dosyaSay = dataIcerik.Count(x => !string.IsNullOrWhiteSpace(x));
        Log("Data içeriği: " + (dosyaSay == 0 ? "BOŞ (wipe/format yapılmış)" : dosyaSay + " kayıt (veriler mevcut, wipe yapılmadı)"));
        if (sifreli && !dataBagli)
            Log("[UYARI] /data şifreli ve açılmamış → 'Veriyi şifre aç' veya 'Data formatla' gerekir.");

        var df = RunAdb("-s", secilen.Serial, "shell", "df -m /sdcard 2>/dev/null");
        string dfSat = df.FirstOrDefault(x => (x ?? "").Trim().StartsWith("/dev/")) ?? "";
        var m = Regex.Match(dfSat, "\\s+(\\d+)\\s+(\\d+)\\s+(\\d+)\\s+\\d+%");
        if (m.Success)
        {
            long bosMB = long.Parse(m.Groups[3].Value);
            long gerekliMB = zipBoy / 1024 / 1024;
            Log("Depolama: /sdcard boş " + bosMB + " MB · ROM " + gerekliMB + " MB" + (bosMB < gerekliMB + 100 ? "  [UYARI: yetersiz alan!]" : "  [yeterli]"));
        }
        Log("=== ÖN KONTROL BİTTİ ===");
    }

    void TwrpIslemDurumGuncelle()
    {
        if (lblTwrpIslem == null) return;
        string metin = twrpAsama;
        if (twrpYuzde >= 0) metin += "   ·   %" + twrpYuzde;
        if (twrpTuşNotu.Length > 0) metin += "   ·   TUŞ: " + twrpTuşNotu;
        lblTwrpIslem.Text = metin.Length > 0 ? metin : "İşlem yok · hazır";
        lblTwrpIslem.ForeColor = twrpTuşNotu.Length > 0 ? Tema.Uyari : (twrpIslemAktif ? Tema.Vurgu : Tema.Metin);
        prgTwrp.Value = twrpYuzde >= 0 ? Math.Min(100, Math.Max(0, twrpYuzde)) : 0;
        if (btnTwrpTusGonder != null) btnTwrpTusGonder.Enabled = twrpIslemAktif;
        if (!twrpIslemAktif && twrpSonMesaj.Length > 0)
        {
            string msg = twrpSonMesaj;
            bool ok = twrpSonBasarili;
            twrpSonMesaj = "";
            Toast(msg, ok ? Tema.Basari : Tema.Hata);
        }
    }

    void TwrpTusGonder()
    {
        if (secilen == null) return;
        string[] kod = { "24", "25", "66", "26", "4" }; // VOL_UP, VOL_DOWN, ENTER, POWER, BACK
        int idx = cbTwrpTus != null ? cbTwrpTus.SelectedIndex : 0;
        if (idx < 0 || idx >= kod.Length) idx = 0;
        var r = RunAdbSure(8000, "-s", secilen.Serial, "shell", "input keyevent " + kod[idx]);
        Log("[TUŞ] " + (cbTwrpTus != null ? cbTwrpTus.Text : "") + " gönderildi (keyevent " + kod[idx] + "): " + string.Join(" ", r.Where(x => !string.IsNullOrWhiteSpace(x))));
        twrpTuşNotu = "";
    }

    // TWRP'nin flashlayabilecegi ZIP mi? TWRP, META-INF/com/google/android/update-binary
    // olmayan ZIP'lerde "Invalid Zip File Format!" hatasi verir; bunu telefondan once yakala.
    bool TwrpZipUygunMu(string yol, out string hata)
    {
        hata = "";
        try
        {
            using (var z = new AdbZipOkuyucu(yol))
            {
                AdbZipGirdi ub = z.Dizin.Bul("META-INF/com/google/android/update-binary");
                if (ub == null)
                {
                    hata = "META-INF/com/google/android/update-binary bulunamadı (TWRP bu ZIP'i flashlayamaz)";
                    return false;
                }
                if (ub.Acilmis <= 0)
                {
                    hata = "META-INF/com/google/android/update-binary boş";
                    return false;
                }
                if (z.Dizin.Bul("META-INF/com/google/android/updater-script") == null)
                    Log("[UYARI] ZIP'te updater-script yok; TWRP yalnızca update-binary ile deneyecek: " + Path.GetFileName(yol));
                return true;
            }
        }
        catch (Exception ex)
        {
            hata = "ZIP bozuk veya okunamadı: " + ex.Message;
            return false;
        }
    }

    long TwrpBosAlanMB(string komut)
    {
        string cikti = Shell(komut);
        foreach (var sat in cikti.Split('\n'))
        {
            var m = Regex.Match((sat ?? "").Trim(), @"\s+(\d+)\s+(\d+)\s+(\d+)\s+\d+%");
            if (m.Success)
            {
                long v;
                if (long.TryParse(m.Groups[3].Value, out v)) return v;
            }
        }
        return -1;
    }

    // Aktarim hedefini GERCEK duruma gore secer:
    // 1) /data bagli ve /sdcard yazilabiliyor + yer varsa -> /sdcard
    // 2) degilse (data acilmamis/sifreli) /cache yazilabiliyor + yer varsa -> /cache
    // ro.crypto.state=encrypted tek basina olcut degildir; FBE cihazlarda /data bagli olsa bile
    // "encrypted" gorunur ve /cache rom icin genelde cok kucuktur.
    string TwrpHedefSec(long boy, out string aciklama)
    {
        aciklama = "";
        string seri = secilen.Serial;
        long sdGerekliMB = boy / 1024 / 1024 + 64;
        string mounts = string.Join("\n", RunAdbSure(15000, "-s", seri, "shell", "cat /proc/mounts 2>/dev/null"));
        bool dataBagli = Regex.IsMatch(mounts, @"\s/data\s");
        string sdTest = string.Join("\n", RunAdbSure(15000, "-s", seri, "shell", "[ -d /sdcard ] && touch /sdcard/.gsmtuner_yazma_test 2>/dev/null && rm -f /sdcard/.gsmtuner_yazma_test && echo YAZILIR || echo YAZILAMAZ")).Trim();
        long sdBos = TwrpBosAlanMB("df -m /sdcard 2>/dev/null");
        bool sdYazilir = sdTest.IndexOf("YAZILIR", StringComparison.Ordinal) >= 0;
        Log("[HEDEF] /data bağlı=" + (dataBagli ? "evet" : "hayır") + " · /sdcard yazılabilir=" + (sdYazilir ? "evet" : "hayır") + " · /sdcard boş=" + (sdBos >= 0 ? sdBos + " MB" : "?") + " · gerekli=" + sdGerekliMB + " MB");
        if (dataBagli && sdYazilir)
        {
            if (sdBos >= 0 && sdBos < sdGerekliMB)
            {
                aciklama = "/sdcard boş alanı yetersiz (" + (sdBos >= 0 ? sdBos.ToString() : "?") + " MB boş, " + sdGerekliMB + " MB gerekli)";
                return null;
            }
            aciklama = "/data bağlı ve /sdcard yazılabilir";
            return "/sdcard";
        }
        bool cacheBagli = Regex.IsMatch(mounts, @"\s/cache\s");
        string cacheTest = string.Join("\n", RunAdbSure(15000, "-s", seri, "shell", "[ -d /cache ] && touch /cache/.gsmtuner_yazma_test 2>/dev/null && rm -f /cache/.gsmtuner_yazma_test && echo YAZILIR || echo YAZILAMAZ")).Trim();
        long cacheBos = TwrpBosAlanMB("df -m /cache 2>/dev/null");
        long cacheGerekliMB = boy / 1024 / 1024 + 8;
        bool cacheYazilir = cacheTest.IndexOf("YAZILIR", StringComparison.Ordinal) >= 0;
        Log("[HEDEF] /sdcard kullanılamıyor · /cache bağlı=" + (cacheBagli ? "evet" : "hayır") + " · /cache yazılabilir=" + (cacheYazilir ? "evet" : "hayır") + " · /cache boş=" + (cacheBos >= 0 ? cacheBos + " MB" : "?") + " · gerekli=" + cacheGerekliMB + " MB");
        if (cacheBagli && cacheYazilir)
        {
            if (cacheBos >= 0 && cacheBos < cacheGerekliMB)
            {
                aciklama = "/sdcard yazılamıyor (data şifreli/açılmamış) ve /cache boş alanı yetersiz (" + (cacheBos >= 0 ? cacheBos.ToString() : "?") + " MB boş, " + cacheGerekliMB + " MB gerekli). TWRP'de 'Veriyi şifre aç' deneyin veya OTG/SD kart kullanın.";
                return null;
            }
            aciklama = "/sdcard yazılamıyor (data şifreli/açılmamış); /cache yazılabilir ve alan yeterli";
            return "/cache";
        }
        aciklama = "/sdcard ve /cache yazılabilir değil (data şifreli/açılmamış olabilir). TWRP'de 'Veriyi şifre aç' deneyin veya OTG/SD kart kullanın.";
        return null;
    }

    // TWRP'de ROM ZIP kurulumu: on kontrol -> ZIP dogrulama -> hedef secimi -> aktarim (%) -> boyut dogrulama -> flash -> tus/success/hata
    void TwrpRomYukle(string yol)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (twrpIslemAktif) { Toast("Başka bir TWRP işlemi sürüyor.", Tema.Uyari); return; }
        if (string.IsNullOrEmpty(yol) || !File.Exists(yol)) { Toast("Önce ROM ZIP seçin.", Tema.Uyari); return; }
        if (!yol.EndsWith(".zip", StringComparison.OrdinalIgnoreCase))
            Toast("Uyarı: TWRP install genelde .zip bekler; seçilen dosya " + Path.GetExtension(yol), Tema.Uyari);
        string ad = Path.GetFileName(yol).Replace(" ", "_");
        long boy = new FileInfo(yol).Length;

        // 0) ZIP daha telefondan once kontrol edilir: gecersiz ZIP'i push edip TWRP'de hata almaktansa burada dur.
        string zipHata;
        if (!TwrpZipUygunMu(yol, out zipHata))
        {
            Log("[HATA] TWRP ZIP ön kontrolü: " + zipHata + " -> " + yol);
            MessageBox.Show("Bu dosya TWRP'de flashlanamaz:\n\n" + zipHata + "\n\nDosya: " + yol + "\n\nTWRP ZIP'lerinde META-INF/com/google/android/update-binary bulunmalıdır.", "ROM Yükleme", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Toast("TWRP ZIP'i geçersiz: " + zipHata, Tema.Hata);
            return;
        }

        bool otoTus = cbTwrpOtoTus != null && cbTwrpOtoTus.Checked;
        string seri = secilen.Serial;
        TwrpOnKontrol(yol, boy);
        string hedefAciklama;
        string hedefKok = TwrpHedefSec(boy, out hedefAciklama);
        if (hedefKok == null)
        {
            Log("[HATA] Aktarım hedefi bulunamadı: " + hedefAciklama);
            MessageBox.Show("ROM telefona aktarılamıyor:\n\n" + hedefAciklama, "ROM Yükleme", MessageBoxButtons.OK, MessageBoxIcon.Error);
            Toast("Aktarım hedefi bulunamadı - LOG'a bakın.", Tema.Hata);
            return;
        }
        string uzak = hedefKok + "/" + ad;
        string hedefNot = hedefKok == "/cache"
            ? "\n\nNot: /sdcard yazılamıyor → ROM /cache üzerinden kurulacak."
            : "\n\nHedef /sdcard yazılabilir durumda.";
        if (MessageBox.Show("ROM kurulumu başlatılsın mı?\n\nDosya: " + ad + " (" + (boy / 1024 / 1024) + " MB)\nHedef: " + hedefKok + " → TWRP install" + hedefNot, "ROM Yükleme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        twrpIslemAktif = true;
        twrpAsama = "Telefona aktarılıyor: " + ad;
        twrpYuzde = 0;
        twrpTuşNotu = "";
        twrpSonMesaj = "";
        Log("ROM aktarımı başladı: " + ad + " (" + (boy / 1024 / 1024) + " MB) -> " + uzak + " [" + hedefAciklama + "]");

        var islemIs = new System.Threading.Thread(delegate()
        {
            string neden = "";
            bool basarili = false;
            try
            {
                try
                {
                    // 1) AKTARIM
                    bool pushOk = TwrpAkisliCalistir("Aktarım", new[] { "-s", seri, "push", yol, uzak }, true);
                    if (!pushOk) neden = "Telefona aktarma (adb push) başarısız oldu - LOG'a bakın.";
                    else
                    {
                        // 1b) Aktarim sonrasi uzak dosya boyutu dogrulanir.
                        string boyCikti = string.Join("\n", RunAdbSure(15000, "-s", seri, "shell", "wc -c < \"" + uzak + "\" 2>/dev/null")).Trim();
                        long uzakBoy = -1;
                        long.TryParse(boyCikti, out uzakBoy);
                        if (uzakBoy != boy)
                        {
                            neden = "Aktarım doğrulanamadı: telefondaki dosya " + (uzakBoy >= 0 ? uzakBoy.ToString() : "?") + " bayt, beklenen " + boy + " bayt.";
                            Log("[HATA] " + neden);
                        }
                        else
                        {
                            twrpAsama = "Telefona aktarıldı %100 · TWRP flash işlemi başladı";
                            twrpYuzde = 100;
                            Log("[TAMAM] Telefona aktarım bitti (" + uzakBoy + " bayt doğrulandı). TWRP flash işlemi başlıyor: " + uzak);

                            // 2) FLASH
                            bool tusBeklendi = false;
                            var psi = new ProcessStartInfo("adb");
                            foreach (var a in new[] { "-s", seri, "shell", "twrp install " + uzak })
                                psi.Arguments += (psi.Arguments.Length > 0 ? " " : "") + "\"" + a.Replace("\"", "\\\"") + "\"";
                            psi.UseShellExecute = false;
                            psi.CreateNoWindow = true;
                            psi.RedirectStandardOutput = true;
                            psi.RedirectStandardError = true;
                            psi.StandardOutputEncoding = Encoding.UTF8;
                            psi.StandardErrorEncoding = Encoding.UTF8;
                            using (var p = Process.Start(psi))
                            {
                                var tErr = p.StandardError.ReadToEndAsync();
                                string sat;
                                bool flashHata = false;
                                bool flashBitti = false;
                                bool gecersizZip = false;
                                while ((sat = p.StandardOutput.ReadLine()) != null)
                                {
                                    string t = sat.Trim();
                                    if (t.Length == 0) continue;
                                    bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("invalid zip", StringComparison.OrdinalIgnoreCase) >= 0
                                          || t.IndexOf("zip file is corrupt", StringComparison.OrdinalIgnoreCase) >= 0;
                                    if (t.IndexOf("invalid zip file format", StringComparison.OrdinalIgnoreCase) >= 0) gecersizZip = true;
                                    if (t.IndexOf("Done Processing Script File", StringComparison.OrdinalIgnoreCase) >= 0
                                        || t.IndexOf("Script Succeeded", StringComparison.OrdinalIgnoreCase) >= 0)
                                        flashBitti = true;
                                    if (h) flashHata = true;
                                    Log((h ? "[HATA] " : "[TWRP FLASH] ") + t);
                                    if (t.IndexOf("press ", StringComparison.OrdinalIgnoreCase) >= 0
                                        || t.IndexOf("volume", StringComparison.OrdinalIgnoreCase) >= 0
                                        || t.IndexOf("swipe", StringComparison.OrdinalIgnoreCase) >= 0
                                        || t.IndexOf("confirm", StringComparison.OrdinalIgnoreCase) >= 0)
                                    {
                                        twrpTuşNotu = t;
                                        tusBeklendi = true;
                                        Log("[TUŞ BEKLENİYOR] " + t);
                                        if (otoTus)
                                        {
                                            RunAdbSure(8000, "-s", seri, "shell", "input keyevent 24");
                                            Log("[TUŞ] Otomatik 'Ses Açma' (keyevent 24) gönderildi.");
                                            twrpTuşNotu = "";
                                        }
                                    }
                                }
                                p.WaitForExit(300000);
                                if (p.ExitCode != 0) flashHata = true;
                                string err = "";
                                try { err = tErr.Result ?? ""; } catch { }
                                foreach (var s in err.Replace("\r", "").Split('\n'))
                                    if (s.Trim().Length > 0)
                                    {
                                        string tf = s.Trim();
                                        bool fh = tf.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                                              || tf.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0
                                              || tf.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0
                                              || tf.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0
                                              || tf.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0
                                              || tf.IndexOf("invalid zip", StringComparison.OrdinalIgnoreCase) >= 0;
                                        if (fh) { flashHata = true; Log("[HATA] [TWRP FLASH] " + tf); }
                                        else Log("[TWRP FLASH] " + tf);
                                    }
                                if (flashHata)
                                    neden = gecersizZip
                                        ? "TWRP ZIP'i geçersiz saydı (Invalid Zip File Format!). ZIP'te META-INF/com/google/android/update-binary olduğundan ve dosyanın bozuk olmadığından emin olun."
                                        : "TWRP flash komutu hata döndürdü - ayrıntı LOG'da.";
                                else if (!flashBitti)
                                    neden = "TWRP flash çıktısında başarı onayı görülmedi (Done Processing Script File / Script Succeeded yok).";
                                else
                                    Log("[TAMAM] TWRP flash çıktısı doğrulandı.");
                            }
                            TwrpRecoveryLogOku(80);
                            if (neden.Length == 0)
                            {
                                basarili = true;
                                Log("[BAŞARILI] ROM kurulumu tamamlandı: " + ad + (tusBeklendi ? " (tuş onayı geçildi)" : ""));
                            }
                            else Log("[BAŞARISIZ] " + neden);
                        }
                    }
                }
                finally
                {
                    // Gecici ZIP her durumda telefondan silinir ve silindigi dogrulanir.
                    string silTest = string.Join("\n", RunAdbSure(15000, "-s", seri, "shell", "rm -f \"" + uzak + "\"; [ ! -e \"" + uzak + "\" ] && echo SILINDI || echo KALDI")).Trim();
                    if (silTest.IndexOf("SILINDI", StringComparison.Ordinal) >= 0)
                        Log("[TEMİZLEME] Telefondaki geçici ZIP silindi: " + uzak);
                    else
                        Log("[UYARI] Telefondaki geçici ZIP silinemedi: " + uzak);
                }
            }
            catch (Exception ex) { neden = "Beklenmeyen hata: " + ex.Message; Log("[HATA] ROM yükleme: " + ex.Message); }
            finally
            {
                twrpTuşNotu = "";
                twrpAsama = basarili ? "ROM kurulumu tamamlandı" : "ROM kurulumu başarısız";
                twrpSonBasarili = basarili;
                twrpSonMesaj = basarili ? "ROM başarıyla kuruldu." : (neden.Length > 0 ? neden : "ROM kurulumu başarısız - LOG'a bakın.");
                twrpIslemAktif = false;
            }
            if (basarili && cbTwrpRomReboot != null && cbTwrpRomReboot.Checked && cbTwrpRomMod != null)
            {
                string[] modlar = { "reboot", "recovery", "download", "fastboot" };
                int idx = cbTwrpRomMod.SelectedIndex;
                string mod = idx >= 0 && idx < modlar.Length ? modlar[idx] : "reboot";
                Log("ROM sonrası otomatik restart: " + mod);
                BeginInvoke((Action)delegate { YenidenBaslat(mod); });
            }
        });
        islemIs.IsBackground = true;
        islemIs.Start();
    }

    // Secili bolumleri adb exec-out cat ile PC'ye yedekler (TWRP/root)
    void TwrpBolumYedek()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (clbTwrpBolumler == null) return;
        var secili = new List<string>();
        for (int i = 0; i < clbTwrpBolumler.Items.Count; i++)
            if (clbTwrpBolumler.GetItemChecked(i)) secili.Add(clbTwrpBolumler.Items[i] as string);
        if (secili.Count == 0) { Toast("Yedeklenecek bölüm seçin.", Tema.Uyari); return; }
        if (MessageBox.Show(secili.Count + " bölüm yedeklenecek:\n\n" + string.Join(", ", secili.Take(8).ToArray()) + (secili.Count > 8 ? " ..." : "") + "\n\nDevam edilsin mi?", "Bölüm Yedeği", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        string klasor = Path.Combine(KOK, "backup", "twrp_partitions", Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_"));
        Directory.CreateDirectory(klasor);
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        int ok = 0, hata = 0;
        Cursor = Cursors.WaitCursor;
        try
        {
            foreach (var bolum in secili)
            {
                string dosya = Path.Combine(klasor, bolum + "_" + ts + ".img");
                long beklenen;
                bolumBoyutlari.TryGetValue(bolum, out beklenen);
                bool alindi = BolumOku(bolum, dosya);
                long boy = File.Exists(dosya) ? new FileInfo(dosya).Length : 0;
                if (alindi && boy > 0 && (beklenen <= 0 || boy == beklenen))
                {
                    ok++;
                    Log("[YEDEK] " + bolum + " -> " + dosya + " (" + (boy / 1024 / 1024) + " MB)");
                }
                else
                {
                    hata++;
                    Log("[HATA] Bölüm yedeği başarısız: " + bolum + " (" + boy + " / " + beklenen + " bayt)");
                    try { if (File.Exists(dosya)) File.Delete(dosya); } catch { }
                }
            }
        }
        finally { Cursor = Cursors.Default; }
        Log("TWRP bölüm yedeği: " + ok + " tamam, " + hata + " hatalı -> " + klasor);
        Toast(ok + " bölüm yedeklendi" + (hata > 0 ? ", " + hata + " hatalı (LOG)" : "."), hata == 0 ? Tema.Basari : Tema.Uyari);
    }

    void TwrpDecrypt()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string parola = InputBox("Şifreli /data bölümünün parolasını girin:", "TWRP veri şifresini aç", "");
        if (parola == null) return;
        bool ok = TwrpCalistir("TWRP decrypt", "twrp decrypt \"" + parola.Replace("\"", "\\\"") + "\"");
        Toast(ok ? "Decrypt komutu gönderildi (LOG'a bakın)." : "Decrypt hatası - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
    }

    void TwrpSideload()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var ofd = new OpenFileDialog { Filter = "ZIP paket|*.zip|Tüm dosyalar|*.*", Title = "Sideload edilecek ZIP seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            Log("ADB sideload başlıyor: " + Path.GetFileName(ofd.FileName));
            var r = RunAdbSure(300000, "-s", secilen.Serial, "sideload", ofd.FileName);
            bool ok = true;
            foreach (var s in r)
            {
                string t = (s ?? "").Trim();
                if (t.Length == 0) continue;
                bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;
                if (h) ok = false;
                Log((!h ? "[TAMAM] " : "[HATA] ") + "sideload: " + t);
            }
            Log(ok ? "[TAMAM] ADB sideload bitti." : "[HATA] ADB sideload hata verdi.");
            Toast(ok ? "Sideload tamam." : "Sideload hatası - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
        }
        finally { Cursor = Cursors.Default; }
    }

    // Samsung OneUI'da ro.adb.secure=1 genelde /vendor/build.prop veya /vendor/default.prop'da
    // tanimlidir ve /system/build.prop'u ezer. Tum prop dosyalarindaki degeri 0 yapariz.
    void TwrpAdbSecureProp()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Sistem ve vendor prop dosyalarında ro.adb.secure=0 ayarlanacak.\n\n" +
                            "Bu, dokunmatik kullanmadan sistem açılışında ADB yetkisini zorlar (RSA onayı kapanır).\n" +
                            "Her dosya değiştirilmeden önce /sdcard/GSMTuner ve PC'ye yedeklenir.\n\nDevam edilsin mi?",
                            "Kalıcı ADB Yetkisi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            // sistem ve vendor'u yazilabilir bagla
            TwrpAdbShell("twrp mount system 2>/dev/null; twrp mount vendor 2>/dev/null; twrp mount data 2>/dev/null", 15000);
            TwrpAdbShell("mount -o remount,rw /system_root 2>/dev/null; mount -o remount,rw /system_root/vendor 2>/dev/null; mount -o remount,rw /vendor 2>/dev/null", 12000);
            // yazilabilirlik testi: gecici dosya acabiliyor muyuz?
            string vYaz = TwrpAdbShell("touch /vendor/.gsmtuner_rw 2>/dev/null && rm -f /vendor/.gsmtuner_rw && echo YAZILABILIR", 6000);
            bool vRw = vYaz.IndexOf("YAZILABILIR", StringComparison.OrdinalIgnoreCase) >= 0;
            Log("Yazılabilirlik: /vendor=" + (vRw ? "EVET" : "HAYIR (read-only)"));
            if (!vRw)
            {
                // son care: twrp mount vendor + remount rw (vendor montajli degilse olmaz)
                TwrpAdbShell("twrp unmount vendor 2>/dev/null; twrp mount vendor 2>/dev/null; mount -o rw,remount /vendor 2>/dev/null", 15000);
                // blok cihazi uzerinden dogrudan rw remount (ext4 ise; erofs ise yazilamaz)
                TwrpAdbShell("B=$(readlink -f /dev/block/by-name/vendor 2>/dev/null); [ -n \"$B\" ] && mount -o rw,remount -t ext4 $B /vendor 2>/dev/null", 12000);
                vYaz = TwrpAdbShell("touch /vendor/.gsmtuner_rw 2>/dev/null && rm -f /vendor/.gsmtuner_rw && echo YAZILABILIR", 6000);
                vRw = vYaz.IndexOf("YAZILABILIR", StringComparison.OrdinalIgnoreCase) >= 0;
                Log("Vendor tekrar denendi: " + (vRw ? "yazılabilir" : "hâlâ read-only"));
            }
            if (!vRw) Log("[UYARI] /vendor yazılamıyor (EROFS/read-only) - vendor'a yazılamaz; ancak system/build.prop'taki ro.adb.secure=0 açılışta vendor değerini ezer, bu yüzden sorun değil.");
            Log("Bağlama: " + TwrpAdbShell("mount | grep -E ' /vendor | /system_root ' | head -n 4", 6000).Replace("\n", " | "));
            string[] aday = {
                "/vendor/default.prop", "/vendor/build.prop",
                "/system_root/vendor/default.prop", "/system_root/vendor/build.prop",
                "/system_root/system/build.prop", "/system/build.prop",
                "/system_root/product/build.prop", "/system_root/system/product/build.prop",
                "/system_root/odm/build.prop"
            };
            var bulunan = new List<string>();
            foreach (var p in aday)
            {
                string l = TwrpAdbShell("ls -l " + p + " 2>/dev/null", 5000);
                if (!bulunan.Contains(p) && l.Contains("prop") && !l.StartsWith("ls:")) bulunan.Add(p);
            }
            Log("Prop dosyaları: " + (bulunan.Count > 0 ? string.Join(", ", bulunan.ToArray()) : "(yok)"));
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string pcKlasor = Path.Combine(KOK, "backup", "twrp_buildprop");
            Directory.CreateDirectory(pcKlasor);
            int degistirilen = 0, eklenen = 0, basarisiz = 0;
            foreach (var p in bulunan)
            {
                string ic = TwrpAdbShell("cat " + p + " 2>/dev/null", 8000);
                var satirlar = ic.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries)
                                 .Where(x => Regex.IsMatch(x.Trim(), @"^\s*ro\.adb\.secure\s*=")).ToList();
                if (satirlar.Count == 0 && !p.EndsWith("build.prop")) continue;
                bool zaten0 = satirlar.Count > 0 && satirlar.All(x => Regex.IsMatch(x, @"^\s*ro\.adb\.secure\s*=\s*0\s*$"));
                bool persistYok = !Regex.IsMatch(ic, @"(?m)^\s*persist\.service\.adb\.enable\s*=") || !Regex.IsMatch(ic, @"(?m)^\s*persist\.adb\.notify\s*=");
                if (zaten0 && !persistYok) continue;
                // yedek (cihaz + PC)
                string yedek = "/sdcard/GSMTuner/" + p.Replace('/', '_').TrimStart('_') + "_" + ts + ".bak";
                TwrpAdbShell("mkdir -p /sdcard/GSMTuner && cp " + p + " " + yedek, 8000);
                RunAdbSure(12000, "-s", secilen.Serial, "pull", yedek, Path.Combine(pcKlasor, Path.GetFileName(yedek)));
                Log("Yedek: " + yedek);
                string c;
                bool duzeltme = satirlar.Count > 0 && !zaten0;
                if (duzeltme)
                {
                    // mevcut ro.adb.secure=1 satirini 0 yap
                    c = TwrpAdbShell("sed -i 's/^\\s*ro\\.adb\\.secure\\s*=.*/ro.adb.secure=0/' " + p + " && sync", 10000);
                }
                else
                {
                    c = TwrpAdbShell("printf '\\nro.adb.secure=0\\npersist.service.adb.enable=1\\npersist.adb.notify=0\\n' >> " + p + " && sync", 10000);
                }
                // gercek sonuc: dosyayi tekrar oku (read-only ise sed/printf hata verir ama cikti bos olabilir)
                string son = TwrpAdbShell("cat " + p + " 2>/dev/null", 8000);
                bool yazildi = Regex.IsMatch(son, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$");
                bool cHata = c.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("can't", StringComparison.OrdinalIgnoreCase) >= 0;
                if (yazildi)
                {
                    if (duzeltme) degistirilen++; else eklenen++;
                    Log("[TAMAM] " + p + " -> ro.adb.secure=0");
                }
                else
                {
                    basarisiz++;
                    Log("[HATA] " + p + " -> ro.adb.secure=0 YAZILAMADI" + (cHata && c.Length > 0 ? " (" + c.Replace("\n", " | ") + ")" : " (dosya read-only)"));
                }
            }
            // dogrulama
            foreach (var p in bulunan)
            {
                string ic = TwrpAdbShell("cat " + p + " 2>/dev/null", 8000);
                string deger = Regex.Match(ic, @"(?m)^\s*ro\.adb\.secure\s*=\s*(\S+)").Groups[1].Value;
                if (deger.Length > 0) Log("[DOĞRULAMA] " + p + " : ro.adb.secure=" + deger);
                else Log("[DOĞRULAMA] " + p + " : ro.adb.secure YOK (yazılamadı / read-only)");
            }
            TwrpAdbShell("mount -o remount,ro /vendor 2>/dev/null; mount -o remount,ro /system_root/vendor 2>/dev/null; mount -o remount,ro /system_root 2>/dev/null", 8000);
            Log("Prop tamiri: " + degistirilen + " dosyada düzeltildi, " + eklenen + " dosyaya eklendi" + (basarisiz > 0 ? ", " + basarisiz + " dosyaya YAZILAMADI (read-only)" : "") + ".");
            Log("[NOT] Bu TWRP 'No Crypto Support' verdiği için /data/misc/adb/adb_keys yazımı FBE'de sistem açılışında geçerli olmayabilir; asıl çözüm ro.adb.secure=0 prop ayarıdır.");
            Toast(basarisiz > 0 ? "Bazı prop dosyaları read-only - LOG'a bakın." : (degistirilen + eklenen > 0 ? "Prop ayarları yazıldı · Restart > Sistem." : "Tüm prop dosyalarında zaten ro.adb.secure=0."), basarisiz > 0 ? Tema.Uyari : Tema.Basari);
        }
        finally { Cursor = Cursors.Default; }
    }

    void TwrpYetkisizTani()
    {
        Log("=== YETKİSİZ CİHAZ TANILAMA ===");
        var cihaz = RunAdbSure(8000, "devices", "-l");
        foreach (var s in cihaz) if (!string.IsNullOrWhiteSpace(s)) Log("adb: " + s.Trim());
        if (secilen == null) { Log("Seçili cihaz yok."); return; }
        string pcKey = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".android", "adbkey.pub");
        string pc = File.Exists(pcKey) ? File.ReadAllText(pcKey).Trim() : "";
        string tel = TwrpAdbShell("cat /data/misc/adb/adb_keys 2>/dev/null", 6000).Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault() ?? "";
        Log("PC anahtarı: " + pc.Length + " bayt · cihazdaki ilk anahtar: " + tel.Length + " bayt · BİREBİR AYNI: " + (pc.Length > 0 && pc == tel.Trim() ? "EVET" : "HAYIR"));
        Log("Yetki dosyası: " + TwrpAdbShell("ls -lZ /data/misc/adb/adb_keys 2>/dev/null; getenforce 2>/dev/null", 6000).Replace("\n", " | "));
        string prop = TwrpBuildPropYolu();
        if (prop != null)
        {
            string ic = TwrpAdbShell("cat " + prop + " 2>/dev/null", 8000);
            Log("build.prop (" + prop + "): ro.adb.secure=0=" + (Regex.IsMatch(ic, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$") ? "VAR" : "YOK")
                + " · persist.service.adb.enable=1=" + (Regex.IsMatch(ic, @"(?m)^\s*persist\.service\.adb\.enable\s*=\s*1\s*$") ? "VAR" : "YOK"));
        }
        Log("Yorum: Anahtar birebir aynı, izinler shell:shell 0644 ve SELinux adb_keys_file ise TWRP bu PC'yi tanır.");
        Log("TWRP kripto desteği: " + TwrpAdbShell("twrp decrypt 2>&1 | head -n 2", 6000).Replace("\n", " | "));
        Log("Sistem açılınca yine 'unauthorized' oluyorsa: bu TWRP FBE/şifre çözme desteklemediği için /data/misc/adb/adb_keys sistem açılışında okunmayabilir.");
        Log("Çözüm: 'Vendor + System Prop Aç (Samsung)' ile /vendor/build.prop içinde ro.adb.secure=0 zorla → Restart > Sistem.");
        Log("=== TANILAMA BİTTİ ===");
        Toast("Yetkisiz cihaz tanılama LOG'da.", Tema.Vurgu);
    }

    // ---------- ADB YETKISI (DOKUNMATIKSIZ) ----------
    string TwrpAdbShell(string komut, int zamanAsimiMs)
    {
        return string.Join("\n", RunAdbSure(zamanAsimiMs, "-s", secilen.Serial, "shell", komut)).Trim();
    }

    // Samsung system-as-root (/system_root) ve klasik /system yollarini otomatik bul
    string TwrpBuildPropYolu()
    {
        var aday = new List<string> {
            "/system/build.prop",
            "/system/system/build.prop",
            "/system_root/system/build.prop",
            "/system_root/build.prop"
        };
        var bul = RunAdbSure(8000, "-s", secilen.Serial, "shell", "find /system /system_root -maxdepth 4 -name build.prop 2>/dev/null");
        foreach (var s in bul)
        {
            string t = (s ?? "").Trim();
            if (t.StartsWith("/") && t.EndsWith("/build.prop") && !aday.Contains(t)) aday.Add(t);
        }
        foreach (var p in aday)
        {
            string t = TwrpAdbShell("ls -l " + p + " 2>/dev/null", 6000);
            if (t.Contains("build.prop") && !t.StartsWith("ls:")) return p;
        }
        return null;
    }

    string TwrpSettingsDbYolu()
    {
        var aday = new List<string> {
            "/data/data/com.android.providers.settings/databases/settings.db",
            "/data/user_de/0/com.android.providers.settings/databases/settings.db",
            "/data/user/0/com.android.providers.settings/databases/settings.db"
        };
        foreach (var p in aday)
        {
            string t = TwrpAdbShell("ls -l " + p + " 2>/dev/null", 6000);
            if (t.Contains("settings.db") && !t.StartsWith("ls:")) return p;
        }
        var bul = RunAdbSure(9000, "-s", secilen.Serial, "shell", "find /data/data /data/user_de /data/user -maxdepth 6 -name settings.db 2>/dev/null");
        foreach (var s in bul)
        {
            string t = (s ?? "").Trim();
            // sadece sistem ayar veritabani; baska uygulamalarin settings.db'si (orn. com.sec.android.sdhms) kullanilmaz
            if (t.StartsWith("/") && t.EndsWith("settings.db") && t.IndexOf("com.android.providers.settings", StringComparison.OrdinalIgnoreCase) >= 0) return t;
        }
        return null;
    }

    // system-as-root cihazlarda /system_root ve /system'i yazilabilir hale getir
    bool TwrpSystemRw()
    {
        Log("System mount ediliyor...");
        string m1 = TwrpAdbShell("twrp mount system 2>/dev/null", 12000);
        string m2 = TwrpAdbShell("mount -o remount,rw /system_root 2>/dev/null; mount -o remount,rw /system 2>/dev/null", 12000);
        string c = TwrpAdbShell("mount | grep -E ' /system| /system_root'", 8000);
        Log("System mount: " + (m1 + " " + m2 + " " + c).Replace("\n", " | ").Trim());
        string yol = TwrpBuildPropYolu();
        if (yol == null)
        {
            // son care: dogrudan bilinen yollar
            foreach (var p in new[] { "/system_root/system/build.prop", "/system/system/build.prop", "/system/build.prop" })
            {
                string t = TwrpAdbShell("ls -l " + p + " 2>/dev/null", 6000);
                if (t.Contains("build.prop") && !t.StartsWith("ls:")) { yol = p; break; }
            }
        }
        if (yol == null) { Log("[HATA] build.prop bulunamadı."); return false; }
        string dir = yol.Substring(0, yol.LastIndexOf('/'));
        string test = dir + "/.gsmtuner_rw";
        string rwCikti = TwrpAdbShell("touch " + test + " 2>/dev/null && rm -f " + test + " && echo YAZILABILIR", 6000);
        bool rw = rwCikti.IndexOf("YAZILABILIR", StringComparison.OrdinalIgnoreCase) >= 0;
        Log("System yazılabilirlik (" + dir + "): " + (rw ? "EVET" : "HAYIR"));
        return rw;
    }

    void TwrpAdbDurum()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        Log("=== ADB YETKİ DURUMU ===");
        string propYolu = TwrpBuildPropYolu();
        string propIcerik = propYolu != null ? TwrpAdbShell("cat " + propYolu + " 2>/dev/null", 8000) : "";
        string secure = Regex.Match(propIcerik, @"(?m)^\s*ro\.adb\.secure\s*=\s*(\S+)").Groups[1].Value;
        string enable = Regex.Match(propIcerik, @"(?m)^\s*persist\.service\.adb\.enable\s*=\s*(\S+)").Groups[1].Value;
        string notify = Regex.Match(propIcerik, @"(?m)^\s*persist\.adb\.notify\s*=\s*(\S+)").Groups[1].Value;
        string keys = TwrpAdbShell("cat /data/misc/adb/adb_keys 2>/dev/null", 6000);
        Log("build.prop ADB: ro.adb.secure=" + (secure.Length > 0 ? secure : "(yok)")
            + "   ·   persist.service.adb.enable=" + (enable.Length > 0 ? enable : "(yok)")
            + "   ·   persist.adb.notify=" + (notify.Length > 0 ? notify : "(yok)"));
        int anahtar = keys.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries).Length;
        Log("Güvenilen PC anahtarı (/data/misc/adb/adb_keys): " + anahtar + " adet");
        Log("adb_keys izinleri: " + TwrpAdbShell("ls -ldZ /data/misc/adb; ls -lZ /data/misc/adb/adb_keys 2>/dev/null; getenforce 2>/dev/null", 6000).Replace("\n", " | "));
        string pcKey = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        pcKey = Path.Combine(pcKey, ".android", "adbkey.pub");
        Log("Bu PC'nin anahtarı: " + (File.Exists(pcKey) ? "hazır (" + pcKey + ")" : "BULUNAMADI (" + pcKey + ")"));
        string db = TwrpSettingsDbYolu();
        string adbEnabled = "";
        if (db != null) adbEnabled = TwrpAdbShell("sqlite3 " + db + " \"select value from global where name='adb_enabled';\" 2>/dev/null", 8000);
        Log("settings.db: " + (db ?? "bulunamadı (/data FBE şifreli olabilir → 'Veriyi şifre aç' gerekir)") + "   ·   adb_enabled=" + (adbEnabled.Length > 0 ? adbEnabled : "okunamadı"));
        Log("build.prop: " + (propYolu ?? "bulunamadı (system mount edilmemiş)"));
        if (propYolu != null)
        {
            bool secure0 = Regex.IsMatch(propIcerik, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$");
            bool adbEn = Regex.IsMatch(propIcerik, @"(?m)^\s*persist\.service\.adb\.enable\s*=\s*1\s*$");
            bool notify0 = Regex.IsMatch(propIcerik, @"(?m)^\s*persist\.adb\.notify\s*=\s*0\s*$");
            Log("build.prop ADB ayarları: ro.adb.secure=0 [" + (secure0 ? "VAR" : "YOK") + "] · persist.service.adb.enable=1 [" + (adbEn ? "VAR" : "YOK") + "] · persist.adb.notify=0 [" + (notify0 ? "VAR" : "YOK") + "]");
        }
        Log("Öneri: PC anahtarı + system build.prop'ta ro.adb.secure=0 yeterli (vendor EROFS olsa bile system prop'u vendor'u ezer); settings.db için önce 'Veriyi şifre aç'.");
        Log("=== ADB DURUMU BİTTİ ===");
        Toast("ADB yetki durumu LOG'da.", Tema.Vurgu);
    }

    // PC'nin adbkey.pub anahtarini TWRP'den /data/misc/adb/adb_keys'e ekler
    // Boylece sistem açildiginda telefonda 'Izin ver' penceresi cikmadan bu PC baglanir
    void TwrpAdbAnahtarEkle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string pcKey = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".android", "adbkey.pub");
        if (!File.Exists(pcKey))
        {
            string envKey = Environment.GetEnvironmentVariable("ADB_VENDOR_KEYS");
            if (!string.IsNullOrEmpty(envKey))
                foreach (var k in envKey.Split(';', ','))
                    if (File.Exists(k.Trim())) { pcKey = k.Trim(); break; }
        }
        if (!File.Exists(pcKey))
        {
            Toast("PC adb anahtarı bulunamadı: " + pcKey, Tema.Hata);
            Log("[HATA] adbkey.pub yok: " + pcKey + "  (adb start-server ile oluşturulabilir)");
            return;
        }
        string anahtar = File.ReadAllText(pcKey).Trim().Replace("\r", "").Replace("\n", "");
        if (anahtar.Length == 0 || anahtar.Contains("'") || anahtar.Contains("\""))
        { Toast("Anahtar içeriği geçersiz.", Tema.Hata); return; }
        string mevcut = TwrpAdbShell("cat /data/misc/adb/adb_keys 2>/dev/null", 6000);
        if (mevcut.IndexOf(anahtar, StringComparison.OrdinalIgnoreCase) >= 0)
        {
            Log("[TAMAM] Bu PC'nin adb anahtarı zaten güvenilen listede; izinler düzeltiliyor.");
            TwrpAdbAnahtarIzinleri();
            return;
        }
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string yedek = "/sdcard/GSMTuner/adb_keys_" + ts + ".bak";
        TwrpAdbShell("mkdir -p /sdcard/GSMTuner", 6000);
        if (mevcut.Length > 0)
        {
            TwrpAdbShell("cp /data/misc/adb/adb_keys " + yedek, 8000);
            Log("Mevcut adb_keys yedeklendi: " + yedek);
        }
        // adbd Android'de 'shell' kullanicisyla calisir: dosya shell:shell 0644 olmali!
        string komut = "mkdir -p /data/misc/adb && echo '" + anahtar + "' >> /data/misc/adb/adb_keys && chown shell:shell /data/misc/adb /data/misc/adb/adb_keys && chmod 755 /data/misc/adb && chmod 644 /data/misc/adb/adb_keys && sync";
        string cikti = TwrpAdbShell(komut, 10000);
        bool hata = cikti.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0
                 || cikti.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0
                 || cikti.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0;
        Log((hata ? "[HATA] " : "[TAMAM] ") + "adb_keys güncellendi: " + (cikti.Length > 0 ? cikti : "tamam"));
        bool ekli = TwrpAdbAnahtarIzinleri();
        Toast(ekli ? "PC anahtarı eklendi ve izinler düzeltildi." : "Anahtar eklenemedi - LOG'a bakın.", ekli ? Tema.Basari : Tema.Hata);
        if (ekli) TwrpAdbSettingsAc();
    }

    // /data/misc/adb ve adb_keys sahipligini shell:shell / 0755+0644 + SELinux adb_keys_file yapar
    // (root:root 0600 veya yanlis SELinux baglami olursa adbd anahtarlari OKUYAMAZ -> 'unauthorized')
    bool TwrpAdbAnahtarIzinleri()
    {
        if (secilen == null) return false;
        string sepol = TwrpAdbShell("getenforce 2>/dev/null", 5000);
        string c = TwrpAdbShell("chown -R shell:shell /data/misc/adb 2>/dev/null; chmod 755 /data/misc/adb 2>/dev/null; chmod 644 /data/misc/adb/adb_keys 2>/dev/null; "
                              + "restorecon -R /data/misc/adb 2>/dev/null; chcon u:object_r:adb_keys_file:s0 /data/misc/adb/adb_keys 2>/dev/null; sync; "
                              + "ls -ldZ /data/misc/adb; ls -lZ /data/misc/adb/adb_keys 2>/dev/null", 12000);
        Log("SELinux: " + (sepol.Length > 0 ? sepol : "bilinmiyor"));
        Log("adb_keys izinleri:\n" + c);
        bool iyi = c.IndexOf("shell shell", StringComparison.OrdinalIgnoreCase) >= 0
                || c.IndexOf("shell  shell", StringComparison.OrdinalIgnoreCase) >= 0;
        Log(iyi ? "[TAMAM] adb_keys izinleri düzeltildi (shell:shell 0644 + SELinux)." : "[UYARI] sahiplik 'shell' görünmüyor - LOG'daki ls çıktısını kontrol edin.");
        return iyi;
    }

    // settings.db icinde adb_enabled=1 yapar (ROM developer options sifirlasa da acik kalir)
    void TwrpAdbSettingsAc()
    {
        // once system'i bagla: TWRP'de settings/sqlite3 binary'si /system_altinda olabilir
        TwrpAdbShell("twrp mount system 2>/dev/null; twrp mount data 2>/dev/null; mount -o remount,rw /system_root 2>/dev/null", 10000);
        string db = TwrpSettingsDbYolu();
        string sqlVar = TwrpAdbShell("which sqlite3 || ls -l /sbin/sqlite3 /system_root/system/bin/sqlite3 /system/bin/sqlite3 2>/dev/null", 6000);
        bool sqlite = sqlVar.IndexOf("sqlite3", StringComparison.OrdinalIgnoreCase) >= 0;
        // 'which settings' gercek bir PATH binary'si varsa dogrudur;
        // /system_root/system/bin/settings dosyasi TWRP'de 'cmd' kutuphaneleri olmadigi icin calismaz
        string setBin = TwrpAdbShell("which settings 2>/dev/null", 5000);
        bool settingsVar = setBin.IndexOf("/settings", StringComparison.OrdinalIgnoreCase) >= 0;
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string yedek = "/sdcard/GSMTuner/settings_db_" + ts + ".bak";
        if (db != null)
        {
            TwrpAdbShell("mkdir -p /sdcard/GSMTuner && cp " + db + " " + yedek, 8000);
            Log("settings.db yedeklendi: " + yedek + "  (" + db + ")");
        }
        string cikti;
        if (db != null && sqlite)
        {
            cikti = TwrpAdbShell("sqlite3 " + db + " \"INSERT OR REPLACE INTO global (name,value) VALUES ('adb_enabled','1'); INSERT OR REPLACE INTO secure (name,value) VALUES ('adb_install_need_confirm','0');\"", 10000);
        }
        else if (settingsVar)
        {
            cikti = TwrpAdbShell("settings put global adb_enabled 1; settings put secure adb_install_need_confirm 0", 10000);
        }
        else
        {
            cikti = "";
            if (db != null)
            {
                Log("[BİLGİ] settings.db bulundu (" + db + ") ve yedeklendi; ancak TWRP'de sqlite3/settings aracı yok, adb_enabled değiştirilemedi.");
                Log("[BİLGİ] Bu adım atlanabilir: cihaz 'unauthorized' görüyorsa adbd zaten çalışıyor, yani adb_enabled=1.");
            }
            else
            {
                Log("[BİLGİ] TWRP'de settings.db görünmüyor (/data FBE şifreli) ve çalışan 'settings' aracı yok.");
                Log("[BİLGİ] Bu adım atlanabilir: cihaz 'unauthorized' görüyorsa adbd zaten çalışıyor, yani adb_enabled=1.");
                Log("[BİLGİ] settings.db'yi değiştirmek için önce 'Veriyi şifre aç' (TWRP decrypt) çalıştırın.");
            }
        }
        string sonuc = (db != null && sqlite) ? TwrpAdbShell("sqlite3 " + db + " \"select value from global where name='adb_enabled';\"", 6000) : "";
        bool ok;
        if (db != null && sqlite) ok = sonuc == "1";
        else if (settingsVar) ok = !(cikti.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0);
        else ok = true; // atlandi / atlanabilir
        if (db == null && !settingsVar) Toast("settings.db FBE kilitli - anahtar + build.prop yöntemi yeterli.", Tema.Uyari);
        Log(((ok || db == null && !settingsVar) ? "[TAMAM] " : "[HATA] ") + "adb_enabled=1 (" + (db != null && sqlite ? "sqlite3" : (settingsVar ? "settings" : "atlandı")) + "): " + (cikti.Length > 0 ? cikti : "ok") + (sonuc.Length > 0 ? " · okunan=" + sonuc : ""));
        Toast(ok ? "ADB açıldı (yedek alındı)." : "ADB açılamadı - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
    }

    // /system/build.prop'a ro.adb.secure=0 ekler: RSA onay penceresi cikmadan adb yetkili olur
    void TwrpAdbBuildProp()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("DİKKAT: /system/build.prop değiştirilecek.\n\n" +
                            "ro.adb.secure=0 eklendiğinde telefon açıldığında 'USB hata ayıklamaya izin ver' penceresi çıkmadan ADB otomatik yetkili olur (dokunmatik arızalı cihaz için).\n\n" +
                            "Not: System bölümü değiştiği için dm-verity / bazı OTA güncellemeleri etkilenebilir. Önce yedek alınır.\n\nDevam edilsin mi?",
                            "ADB kalıcı yetki", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            // system'i yazilabilir bagla (/system_root dahil)
            if (!TwrpSystemRw())
            {
                Log("[HATA] /system yazılabilir değil veya build.prop bulunamadı.");
                Toast("System yazılabilir değil - TWRP'de 'Mount system' gerekir.", Tema.Hata);
                return;
            }
            string prop = TwrpBuildPropYolu();
            string icerik = TwrpAdbShell("cat " + prop + " 2>/dev/null", 10000);
            if (icerik.Length == 0 || icerik.StartsWith("cat:"))
            {
                Log("[HATA] build.prop okunamadı: " + prop);
                Toast("build.prop okunamadı - LOG'a bakın.", Tema.Hata);
                return;
            }
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string yedek = "/sdcard/GSMTuner/build.prop_" + ts + ".bak";
            TwrpAdbShell("mkdir -p /sdcard/GSMTuner && cp " + prop + " " + yedek, 10000);
            // PC'ye de yedek al
            string pcYedekKlasor = Path.Combine(KOK, "backup", "twrp_buildprop");
            Directory.CreateDirectory(pcYedekKlasor);
            string pcYedek = Path.Combine(pcYedekKlasor, "build.prop_" + Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") + "_" + ts + ".bak");
            var pull = RunAdbSure(15000, "-s", secilen.Serial, "pull", yedek, pcYedek);
            Log("build.prop yedekleri: " + yedek + (File.Exists(pcYedek) ? " + " + pcYedek : ""));

            bool secure0 = Regex.IsMatch(icerik, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$");
            bool adbEn = Regex.IsMatch(icerik, @"(?m)^\s*persist\.service\.adb\.enable\s*=\s*1\s*$");
            bool notify0 = Regex.IsMatch(icerik, @"(?m)^\s*persist\.adb\.notify\s*=\s*0\s*$");
            if (secure0 && adbEn && notify0)
            {
                Log("[TAMAM] build.prop içinde tüm kalıcı ADB ayarları zaten etkin (ro.adb.secure=0, persist.service.adb.enable=1, persist.adb.notify=0). Yedek alındı.");
                Toast("Kalıcı ADB ayarları zaten tam.", Tema.Basari);
                return;
            }
            var eksik = new StringBuilder();
            if (!adbEn) eksik.Append("\\npersist.service.adb.enable=1");
            if (!secure0) eksik.Append("\\nro.adb.secure=0");
            if (!notify0) eksik.Append("\\npersist.adb.notify=0");
            eksik.Append("\\n");
            string cikti = TwrpAdbShell("printf '" + eksik.ToString() + "' >> " + prop + " && sync", 10000);
            string dogr = TwrpAdbShell("cat " + prop + " 2>/dev/null", 8000);
            bool ok = Regex.IsMatch(dogr, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$");
            Log((ok ? "[TAMAM] " : "[HATA] ") + "build.prop güncellendi: " + (cikti.Length > 0 ? cikti : "ok")
                + " · ro.adb.secure=0=" + (secure0 ? "zaten vardı" : "eklendi")
                + " · persist.service.adb.enable=1=" + (adbEn ? "zaten vardı" : "eklendi"));
            TwrpAdbShell("mount -o remount,ro /system_root 2>/dev/null; mount -o remount,ro /system 2>/dev/null; twrp unmount system 2>/dev/null", 8000);
            Toast(ok ? "Kalıcı ADB yetkisi yazıldı · sistem açılınca otomatik yetkili." : "Yazılamadı - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
            if (ok) TwrpAdbSettingsAc();
        }
        finally { Cursor = Cursors.Default; }
    }

    void TwrpAdbBuildPropGeriYukle()
    {
        var ofd = new OpenFileDialog { Filter = "build.prop yedeği|*.bak|Tüm dosyalar|*.*", Title = "Geri yüklenecek build.prop yedeğini seçin", InitialDirectory = Path.Combine(KOK, "backup", "twrp_buildprop") };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        if (MessageBox.Show("Seçilen yedek /system/build.prop üzerine yazılacak.\n\n" + Path.GetFileName(ofd.FileName) + "\n\nDevam edilsin mi?", "Geri Yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            if (!TwrpSystemRw()) { Toast("System yazılabilir değil.", Tema.Hata); return; }
            string prop = TwrpBuildPropYolu();
            string uzak = "/sdcard/GSMTuner/build.prop_restore";
            var p1 = RunAdbSure(20000, "-s", secilen.Serial, "push", ofd.FileName, uzak);
            string c = TwrpAdbShell("cp " + uzak + " " + prop + " && chmod 0644 " + prop + " && rm -f " + uzak + " && sync && mount -o remount,ro /system_root 2>/dev/null; mount -o remount,ro /system 2>/dev/null", 15000);
            string son = TwrpAdbShell("cat " + prop + " 2>/dev/null", 8000);
            bool ok = !Regex.IsMatch(son, @"(?m)^\s*ro\.adb\.secure\s*=\s*0\s*$");
            Log((ok ? "[HATA] " : "[TAMAM] ") + "build.prop geri yüklendi: " + (c.Length > 0 ? c : "ok"));
            Toast(ok ? "build.prop yedeği geri yüklendi." : "Geri yükleme doğrulanamadı - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
        }
        finally { Cursor = Cursors.Default; }
    }

    // TWRP'de (veya root'lu sistemde) dd ile bolum yazma:
    // once onay, sonra /sdcard'a push, sonra dd, sonra sil + dogrulama
    void TwrpDdYaz(string imaj, string bolum)
    {
        if (string.IsNullOrEmpty(imaj) || !File.Exists(imaj)) { Toast("Önce imaj seçin.", Tema.Uyari); return; }
        if (string.IsNullOrEmpty(bolum)) { Toast("Hedef bölüm seçin.", Tema.Uyari); return; }
        long boyut = new FileInfo(imaj).Length;
        if (MessageBox.Show("dd ile yazılacak:\n\nBölüm: " + bolum + "\nDosya: " + Path.GetFileName(imaj) + " (" + (boyut / 1024 / 1024) + " MB)\n\nYanlış bölüm yazmak cihazı tuğlayabilir. Devam edilsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        string hedef = BolumYolu(bolum);
        var kontrol = RunAdbSure(6000, "-s", secilen.Serial, "shell", "ls -l " + hedef + " 2>/dev/null");
        if (!kontrol.Any(x => x.Trim().StartsWith("-") || x.Trim().StartsWith("b") || x.Trim().Contains(hedef)))
        { Toast("Bölüm bulunamadı: " + bolum, Tema.Hata); Log("[HATA] TWRP dd: bölüm yok: " + bolum + " (" + hedef + ")"); return; }
        Cursor = Cursors.WaitCursor;
        string gecici = null;
        try
        {
            // sparse imajlari once PC'de ham imaja cevir (dd sparse yazamaz)
            string yazilacak = imaj;
            if (SparseMi(imaj))
            {
                gecici = Path.Combine(Path.GetTempPath(), "gsmtuner_raw_" + Guid.NewGuid().ToString("N") + ".img");
                Log("Sparse imaj tespit edildi, ham'a çevriliyor...");
                SparseToRaw(imaj, gecici);
                yazilacak = gecici;
                Log("Sparse -> ham tamam: " + (new FileInfo(gecici).Length / 1024 / 1024) + " MB");
            }
            string uzak = "/sdcard/gsmtuner_dd.img";
            Log("TWRP dd: push " + Path.GetFileName(yazilacak) + " (" + (new FileInfo(yazilacak).Length / 1024 / 1024) + " MB) ...");
            var p1 = RunAdb("-s", secilen.Serial, "push", yazilacak, uzak);
            bool hata = false;
            foreach (var s in p1)
            {
                string t = (s ?? "").Trim();
                if (t.Length == 0) continue;
                bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;
                if (h) hata = true;
                Log((h ? "[HATA] " : "") + "push: " + t);
            }
            if (!hata)
            {
                var dd = RunAdb("-s", secilen.Serial, "shell", "dd if=" + uzak + " of=" + hedef + " bs=4M");
                foreach (var s in dd)
                {
                    string t = (s ?? "").Trim();
                    if (t.Length == 0) continue;
                    bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0;
                    if (h) hata = true;
                    Log((h ? "[HATA] " : "") + "dd: " + t);
                }
            }
            RunAdb("-s", secilen.Serial, "shell", "rm -f " + uzak);
            var dogr = RunAdb("-s", secilen.Serial, "shell", "dd if=" + hedef + " bs=4096 count=1 2>/dev/null | md5sum");
            string ozet = dogr.FirstOrDefault(x => x.Trim().Length > 0);
            Log(hata ? "[HATA] TWRP dd: " + bolum : "[TAMAM] TWRP dd: " + bolum + " (" + (ozet != null ? ozet.Trim() : "doğrulama yok") + ")");
            Toast(hata ? "dd hatası - LOG'a bakın." : bolum + " yazıldı.", hata ? Tema.Hata : Tema.Basari);
        }
        catch (Exception ex) { Log("[HATA] TWRP dd: " + ex.Message); Toast("dd hatası: " + ex.Message, Tema.Hata); }
        finally
        {
            Cursor = Cursors.Default;
            try { if (gecici != null && File.Exists(gecici)) File.Delete(gecici); } catch { }
        }
    }

    Dictionary<string, string> TumProplar()
    {
        var d = new Dictionary<string, string>();
        if (secilen == null) return d;
        foreach (var s in RunAdb("-s", secilen.Serial, "shell", "getprop"))
        {
            var m = Regex.Match(s.Trim(), "^\\[([^\\]]+)\\]: \\[(.*)\\]$");
            if (m.Success) d[m.Groups[1].Value] = m.Groups[2].Value;
        }
        return d;
    }

    string Prop(Dictionary<string, string> d, string ad)
    {
        string v;
        return d.TryGetValue(ad, out v) ? v.Trim() : "";
    }

    // Orijinal donanim kod adi: once tam model eslemesi, sonra fabrika/vendor bolumu
    List<string> CihazKodAdaylari(Dictionary<string, string> props, bool internet)
    {
        var l = new List<string>();
        string model = Prop(props, "ro.boot.em.model");
        if (model.Length == 0) model = Prop(props, "ro.product.vendor.model");
        if (model.Length == 0) model = Prop(props, "ro.product.model");
        string modelden = ModeldenKod(model, internet);
        if (GecerliKod(modelden)) l.Add(modelden);
        if (l.Count == 0)
        {
            string vendor = Prop(props, "ro.product.vendor.device");
            if (!GecerliKod(vendor)) vendor = Prop(props, "ro.product.vendor_dlkm.device");
            if (GecerliKod(vendor)) l.Add(vendor);
        }
        if (l.Count == 0)
        {
            string[] yedek = { "ro.product.odm.device", "ro.product.device", "ro.product.system.device", "ro.product.product.device", "ro.boot.device" };
            foreach (var pr in yedek)
            {
                string v = Prop(props, pr);
                if (GecerliKod(v) && !l.Contains(v, StringComparer.OrdinalIgnoreCase)) l.Add(v);
            }
        }
        if (l.Count == 0 && secilen != null && GecerliKod(secilen.Device)) l.Add(secilen.Device);
        return l;
    }

    bool GecerliKod(string v)
    {
        return !string.IsNullOrEmpty(v) && !Regex.IsMatch(v, "^(generic|unknown|default)$", RegexOptions.IgnoreCase);
    }

    string CihazKodAdi()
    {
        var l = CihazKodAdaylari(TumProplar(), false);
        return l.Count > 0 ? l[0] : "";
    }

    // TWRP bazen kod adinin lte/qlte varyantini kullanir (beyond1 -> beyond1lte)
    List<string> KodVaryantlari(List<string> kodlar)
    {
        var l = new List<string>();
        foreach (var k in kodlar)
        {
            VaryantEkle(l, k);
            VaryantEkle(l, k + "lte");
            VaryantEkle(l, k + "qlte");
            VaryantEkle(l, k + "q");
            if (k.EndsWith("lte", StringComparison.OrdinalIgnoreCase)) VaryantEkle(l, k.Substring(0, k.Length - 3));
        }
        return l;
    }

    void VaryantEkle(List<string> l, string v)
    {
        if (v.Length > 0 && !l.Contains(v, StringComparer.OrdinalIgnoreCase)) l.Add(v);
    }

    // Dosya adini parcalayip kod adini TAM parca olarak arar (alt dize degil):
    // "20261210_d1_recovery.img" -> d1 eslesir; baska telefonun yedegi eslesmez.
    bool AdEslesti(string dosyaAdi, List<string> kodlar)
    {
        return EslestirilenKod(dosyaAdi, kodlar) != null;
    }

    string EslestirilenKod(string dosyaAdi, List<string> kodlar)
    {
        var tokenlar = Regex.Split(dosyaAdi.ToLowerInvariant(), "[^a-z0-9]+").ToList();
        foreach (var k in kodlar)
            if (k.Length > 0 && tokenlar.Contains(k.ToLowerInvariant())) return k;
        return null;
    }

    // Yeni baglanan cihazi otomatik sec; yoksa onceki secimi koru
    void CihazSeciminiAyarla()
    {
        if (cihazlar == null || cihazlar.Count == 0) { sonCihazSerileri.Clear(); return; }
        int secIndex = -1;
        string yeni = null;
        foreach (var c in cihazlar)
            if (!sonCihazSerileri.Contains(c.Serial, StringComparer.OrdinalIgnoreCase)) { yeni = c.Serial; break; }
        if (yeni != null) secIndex = cihazlar.FindIndex(x => x.Serial == yeni);
        else if (sonSecilenSeri.Length > 0) secIndex = cihazlar.FindIndex(x => x.Serial == sonSecilenSeri);
        if (secIndex < 0) secIndex = 0;
        sonCihazSerileri = cihazlar.Select(x => x.Serial).ToList();
        cbCihaz.SelectedIndex = secIndex;
        sonSecilenSeri = cihazlar[secIndex].Serial;
        Log("Seçilen cihaz: " + sonSecilenSeri + "  (toplam " + cihazlar.Count + ")");
    }

    string CihazModu()
    {
        if (secilen == null) return "cihaz yok";
        string twrp = Shell("getprop ro.twrp.version").Trim();
        if (twrp.Length > 0) return "TWRP " + twrp;
        string boot = Shell("getprop sys.boot.completed").Trim();
        if (boot == "1") return "normal sistem";
        return "recovery / download / fastboot olabilir";
    }

    string RecoveryBolumu()
    {
        if (secilen == null) return null;
        string p = Shell("readlink -f /dev/block/by-name/recovery").Trim();
        if (p.Length > 0 && p.StartsWith("/dev/block/")) return p;
        foreach (var s in RunAdb("-s", secilen.Serial, "shell", "ls -l /dev/block/by-name/recovery"))
        {
            var m = Regex.Match(s, "->\\s*(\\S+)");
            if (m.Success) return m.Groups[1].Value.Trim();
        }
        return null;
    }

    List<string> RecoveryKlasorleri()
    {
        var l = new List<string>();
        l.Add(KOK);
        string rec = Path.Combine(KOK, "recovery");
        l.Add(rec);
        if (Directory.Exists(rec))
            foreach (var d in Directory.GetDirectories(rec)) l.Add(d);
        l.Add(Path.Combine(KOK, "backup", "recovery"));
        string ust = Path.GetDirectoryName(KOK);
        if (!string.IsNullOrEmpty(ust))
        {
            l.Add(ust);
            l.Add(Path.Combine(ust, "recovery"));
        }
        return l.Distinct().ToList();
    }

    string HttpGet(string url)
    {
        try
        {
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "GSMTuner");
                return wc.DownloadString(url);
            }
        }
        catch { return null; }
    }

    void RecoveryTara(bool online)
    {
        if (lvRecovery == null) return;
        sonTaramaOnline = online;
        recoveryler = new List<RecoveryGirdi>();
        if (secilen == null)
        {
            if (lblRecModel != null) lblRecModel.Text = "Cihaz seçilmedi";
            if (lblRecDurum != null) lblRecDurum.Text = "";
            if (lblRecPart != null) lblRecPart.Text = "";
            RecoveryListeDoldur();
            return;
        }
        var props = TumProplar();
        var kodlar = CihazKodAdaylari(props, online);
        var aramaKodlari = KodVaryantlari(kodlar);
        string kod = kodlar.Count > 0 ? kodlar[0] : "";
        string romKod = Prop(props, "ro.product.device");
        string emModel = Prop(props, "ro.boot.em.model");
        if (emModel.Length == 0) emModel = Prop(props, "ro.product.vendor.model");
        string gosterModel = emModel.Length > 0 ? emModel : secilen.Model;
        string gosterAd = PazarlamaAdi(gosterModel);
        if (lblRecModel != null) lblRecModel.Text = "Model: " + gosterModel + (gosterAd.Length > 0 ? " (" + gosterAd + ")" : "") + (emModel.Length > 0 && !emModel.Equals(secilen.Model, StringComparison.OrdinalIgnoreCase) ? "   (ROM: " + secilen.Model + ")" : "")
            + "   ·   ADB: " + secilen.Serial + "   ·   Kod adı: " + (kod.Length > 0 ? kod + " (sistem)" : "-")
            + (romKod.Length > 0 && !romKod.Equals(kod, StringComparison.OrdinalIgnoreCase) ? "   ·   ROM kod: " + romKod : "");
        if (lblRecDurum != null) lblRecDurum.Text = "Durum: " + CihazModu();
        string recPart = RecoveryBolumu();
        if (lblRecPart != null) lblRecPart.Text = "Recovery bölümü: " + (recPart ?? "okunamadı") + "   ·   TWRP adı: aranıyor...";
        Log("Kod adı adayları: " + (aramaKodlari.Count > 0 ? string.Join(", ", aramaKodlari.ToArray()) : "-"));

        // 1) yerel .img dosyalari
        foreach (var klasor in RecoveryKlasorleri())
        {
            if (!Directory.Exists(klasor)) continue;
            foreach (var img in Directory.GetFiles(klasor, "*.img"))
            {
                string ad = Path.GetFileName(img);
                string adk = ad.ToLowerInvariant();
                if (!adk.Contains("twrp") && !adk.Contains("recovery")) continue;
                long boyut = new FileInfo(img).Length;
                string neden;
                bool gecerli = RecoveryDosyaGecerli(img, out neden);
                bool uygun = gecerli && AdEslesti(ad, aramaKodlari);
                // gecersiz dosyalar her zaman gorunur (silinebilsin), uymayanlar ise secime bagli
                if (!uygun && gecerli && !(cbTumYerel != null && cbTumYerel.Checked)) continue;
                bool yedekKlasor = klasor.EndsWith(Path.Combine("backup", "recovery"), StringComparison.OrdinalIgnoreCase);
                recoveryler.Add(new RecoveryGirdi
                {
                    Dosya = ad,
                    Surum = ad,
                    Kaynak = yedekKlasor ? "Yerel yedek" : "Yerel",
                    Boyut = boyut,
                    Durum = !gecerli ? "geçersiz (" + neden + ")" : (uygun ? (yedekKlasor ? "uygun (yedek)" : "uygun") : "farklı model olabilir"),
                    YerelYol = img,
                    Kod = EslestirilenKod(ad, aramaKodlari)
                });
            }
        }

        // 2) resmi / GitHub - aday kod adlarini sirayla dene
        string eslesenKod = null;
        if (online && kodlar.Count > 0)
        {
            Cursor = Cursors.WaitCursor;
            try
            {
                string eslesen = null;
                var adaylar = new List<string>();
                foreach (var k in aramaKodlari)
                {
                    string html = HttpGet("https://dl.twrp.me/" + k + "/");
                    if (html == null) continue;
                    foreach (Match m in Regex.Matches(html, "twrp-[0-9][^\"'<>\\s]*"))
                    {
                        string s = m.Value;
                        if (s.EndsWith(".img") && !adaylar.Contains(s)) adaylar.Add(s);
                    }
                    if (adaylar.Count > 0) { eslesen = k; eslesenKod = k; break; }
                }
                foreach (var s in adaylar.Take(15))
                    recoveryler.Add(new RecoveryGirdi
                    {
                        Dosya = s,
                        Surum = s,
                        Kaynak = "Resmi (dl.twrp.me/" + eslesen + ")",
                        Durum = "indirilebilir",
                        IndirUrl = "https://dl.twrp.me/" + eslesen + "/" + s,
                        Kod = eslesen
                    });
                if (adaylar.Count == 0)
                {
                    foreach (var k in aramaKodlari)
                    {
                        var gh = RecoveryGithub(k);
                        if (gh.Count == 0) continue;
                        Log("GitHub sonuçları: " + k);
                        eslesenKod = k;
                        foreach (var g in gh)
                        {
                            var par = g.Split('|');
                            if (par.Length < 3) continue;
                            recoveryler.Add(new RecoveryGirdi
                            {
                                Dosya = par[1],
                                Surum = par[1],
                                Kaynak = "GitHub: " + par[0],
                                Durum = "indirilebilir (resmi değil)",
                                IndirUrl = par[2],
                                Kod = k
                            });
                        }
                        break;
                    }
                }
            }
            finally { Cursor = Cursors.Default; }
        }
        if (lblRecPart != null)
            lblRecPart.Text = "Recovery bölümü: " + (recPart ?? "okunamadı") + (eslesenKod == null && online ? "   ·   TWRP adı bulunamadı" : "");
        if (lblRecModel != null && eslesenKod != null)
        {
            string temel = "Model: " + gosterModel + (gosterAd.Length > 0 ? " (" + gosterAd + ")" : "") + "   ·   ADB: " + secilen.Serial + "   ·   Kod adı: " + eslesenKod;
            if (!eslesenKod.Equals(kod, StringComparison.OrdinalIgnoreCase)) temel += "   (sistem: " + kod + ")";
            lblRecModel.Text = temel;
        }
        RecoveryListeDoldur();
    }

    List<string> RecoveryGithub(string kod)
    {
        var sonuc = new List<string>();
        try
        {
            string json = HttpGet("https://api.github.com/search/repositories?q=twrp+" + kod + "&sort=stars&per_page=4");
            if (json == null) return sonuc;
            var d = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
            object v;
            if (!d.TryGetValue("items", out v) || v == null) return sonuc;
            var liste = v as IEnumerable;
            if (liste == null) return sonuc;
            int say = 0;
            foreach (var o in liste)
            {
                if (say++ >= 3) break;
                var repo = o as Dictionary<string, object>;
                if (repo == null) continue;
                object fn;
                if (!repo.TryGetValue("full_name", out fn) || fn == null) continue;
                string tam = fn.ToString();
                string rel = HttpGet("https://api.github.com/repos/" + tam + "/releases/latest");
                if (rel == null) continue;
                var rd = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(rel);
                object assets;
                if (!rd.TryGetValue("assets", out assets) || assets == null) continue;
                var al = assets as IEnumerable;
                if (al == null) continue;
                foreach (var a in al)
                {
                    var aa = a as Dictionary<string, object>;
                    if (aa == null) continue;
                    object nm, du;
                    if (aa.TryGetValue("name", out nm) && aa.TryGetValue("browser_download_url", out du) && nm != null && du != null
                        && nm.ToString().ToLowerInvariant().EndsWith(".img"))
                        sonuc.Add(tam + "|" + nm + "|" + du);
                }
            }
        }
        catch { }
        return sonuc;
    }

    void RecoveryListeDoldur()
    {
        if (lvRecovery == null) return;
        lvRecovery.BeginUpdate();
        lvRecovery.Items.Clear();
        foreach (var g in recoveryler)
        {
            var it = new ListViewItem(g.Dosya);
            it.SubItems.Add(g.Surum);
            it.SubItems.Add(g.Kaynak);
            it.SubItems.Add(g.Boyut > 0 ? (g.Boyut / 1024 / 1024) + " MB" : "-");
            it.SubItems.Add(g.Durum);
            if (g.Durum != null && g.Durum.StartsWith("geçersiz")) it.ForeColor = Tema.Hata;
            else if (g.Durum != null && g.Durum.StartsWith("uygun")) it.ForeColor = Tema.Basari;
            else if (g.Durum != null && g.Durum.StartsWith("farklı")) it.ForeColor = Tema.Uyari;
            else if (g.IndirUrl != null) it.ForeColor = Tema.Vurgu;
            it.Tag = g;
            lvRecovery.Items.Add(it);
        }
        lvRecovery.EndUpdate();
    }

    RecoveryGirdi SeciliRecovery()
    {
        if (lvRecovery == null || lvRecovery.SelectedItems.Count == 0) return null;
        return lvRecovery.SelectedItems[0].Tag as RecoveryGirdi;
    }

    void RecoveryIndir()
    {
        var g = SeciliRecovery();
        if (g == null) { Toast("Listeden bir görsel seçin.", Tema.Uyari); return; }
        if (string.IsNullOrEmpty(g.IndirUrl)) { Toast("Bu satır yerel / indirilemez.", Tema.Uyari); return; }
        string model = !string.IsNullOrEmpty(g.Kod) ? g.Kod : CihazKodAdi();
        if (model.Length == 0) model = "bilinmeyen";
        model = Regex.Replace(model, "[^A-Za-z0-9._-]+", "_");
        string klasor = Path.Combine(KOK, "recovery", model);
        Directory.CreateDirectory(klasor);
        string dosya = Path.Combine(klasor, g.Dosya);
        if (File.Exists(dosya) && MessageBox.Show("Zaten var:\n" + dosya + "\n\nÜzerine indirilsin mi?", "İndir", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        bool basarili = false;
        try
        {
            using (var wc = new System.Net.WebClient())
            {
                // TWRP sunucusu düz istekte HTML sayfası döndürür; doğru başlıklar gerekir
                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36");
                wc.Headers.Add("Referer", g.IndirUrl + ".html");
                wc.DownloadFile(g.IndirUrl, dosya);
            }
            var fi = new FileInfo(dosya);
            bool html = false;
            if (fi.Length < 1024 * 1024)
            {
                string bas = File.ReadAllText(dosya, Encoding.ASCII);
                html = bas.IndexOf("<html", StringComparison.OrdinalIgnoreCase) >= 0 || bas.IndexOf("<!DOCTYPE", StringComparison.OrdinalIgnoreCase) >= 0;
            }
            if (html || fi.Length < 1024)
            {
                try { File.Delete(dosya); } catch { }
                Toast("İndirme geçersiz (HTML sayfası geldi).", Tema.Hata);
                Log("İndirme geçersiz: sunucu dosya yerine sayfa döndürdü.");
            }
            else
            {
                string hashSonuc = HashDogrula(dosya, g.IndirUrl);
                if (hashSonuc == "HASH UYUŞMUYOR")
                {
                    try { File.Delete(dosya); } catch { }
                    Toast("HASH UYUŞMUYOR - indirilen dosya silindi.", Tema.Hata);
                    Log("HASH UYUŞMUYOR: " + dosya + " silindi.");
                }
                else
                {
                    basarili = true;
                    g.YerelYol = dosya;
                    g.Durum = "indirildi" + (hashSonuc != null ? " (" + hashSonuc + ")" : " (hash kaynağı yok)");
                    Toast("İndirildi: " + g.Dosya + " (" + (fi.Length / 1024 / 1024) + " MB)", Tema.Basari);
                    Log("Recovery indirildi: " + dosya + (hashSonuc != null ? "  [" + hashSonuc + "]" : ""));
                }
            }
        }
        catch (Exception ex) { Toast("İndirme hatası: " + ex.Message, Tema.Hata); Log("İndirme hatası: " + ex.Message); }
        finally { Cursor = Cursors.Default; }
        if (basarili)
        {
            if (!recoveryler.Any(x => x.YerelYol == dosya))
                recoveryler.Insert(0, new RecoveryGirdi { Dosya = g.Dosya, Surum = g.Surum, Kaynak = "İndirilen", Boyut = new FileInfo(dosya).Length, Durum = "uygun", YerelYol = dosya, Kod = model });
            try { Process.Start("explorer.exe", klasor); } catch { }
        }
        RecoveryListeDoldur();
        foreach (ListViewItem it in lvRecovery.Items)
            if (it.Tag == g) { it.Selected = true; it.EnsureVisible(); break; }
    }

    bool RecoveryKodAdiUygun(string dosya)
    {
        string neden;
        if (!RecoveryDosyaGecerli(dosya, out neden))
        {
            MessageBox.Show("Seçilen dosya geçerli bir recovery imajı değil:\n\n" + neden + "\n\nYazma işlemi yapılmaz.", "Geçersiz dosya", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
        var kodlar = KodVaryantlari(CihazKodAdaylari(TumProplar(), false));
        if (kodlar.Count == 0) return true;
        string ad = Path.GetFileName(dosya).ToLowerInvariant();
        if (AdEslesti(dosya, kodlar)) return true;
        return MessageBox.Show("DİKKAT: Dosya adında cihaz kod adlarından biri (" + string.Join(", ", kodlar.ToArray()) + ") yok.\n\nYanlış model için yazmak cihazı bozabilir. Yine de devam edilsin mi?", "Model kontrolü", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes;
    }

    void RecoveryFastboot()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol)) { Toast("Önce bir görsel seçin/indirin.", Tema.Uyari); return; }
        if (!KomutVar("fastboot")) { Toast("fastboot bulunamadı.", Tema.Hata); return; }
        if (!RecoveryKodAdiUygun(g.YerelYol)) return;
        if (MessageBox.Show("Cihaz fastboot moduna alınıp recovery yazılacak.\n\nDosya: " + Path.GetFileName(g.YerelYol) + "\n\nDevam?", "Fastboot ile yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Log("Fastboot: cihaz bootloader'a alınıyor...");
        RunAdb("-s", secilen.Serial, "reboot", "bootloader");
        Cursor = Cursors.WaitCursor;
        bool hazir = false;
        for (int i = 0; i < 15; i++)
        {
            System.Threading.Thread.Sleep(2000);
            string c;
            AracCalistir("fastboot", "devices", out c);
            if (c.IndexOf("fastboot", StringComparison.OrdinalIgnoreCase) >= 0) { hazir = true; break; }
        }
        if (!hazir)
        {
            Cursor = Cursors.Default;
            Toast("Fastboot cihazı bulunamadı (Samsung'da genellikle Download/Odin gerekir).", Tema.Hata);
            Log("Fastboot: cihaz bulunamadı. Samsung cihazlarda fastboot yoktur; Odin .tar kullanın.");
            return;
        }
        string cikti;
        bool ok = AracCalistir("fastboot", "flash recovery \"" + g.YerelYol + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("Fastboot flash: " + (ok ? "tamam" : "HATA") + "  " + (cikti.Length > 400 ? cikti.Substring(0, 400) : cikti));
        Toast(ok ? "Recovery yazıldı." : "Fastboot yazma başarısız (log).", ok ? Tema.Basari : Tema.Hata);
        if (ok && MessageBox.Show("Recovery yazıldı. Telefon recovery moduna yeniden başlatılsın mı?", "Recovery'den başlat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
        {
            string c2;
            AracCalistir("fastboot", "reboot recovery", out c2);
            Log("fastboot reboot recovery: " + c2);
        }
    }

    void RecoveryDd()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol)) { Toast("Önce bir görsel seçin/indirin.", Tema.Uyari); return; }
        string part = RecoveryBolumu();
        if (part == null) { Toast("Recovery bölümü okunamadı.", Tema.Hata); return; }
        if (!RootVar()) { Toast("Root gerekir (su erişimi yok).", Tema.Hata); return; }
        if (!RecoveryKodAdiUygun(g.YerelYol)) return;
        string uyari = "DİKKAT - GERİ DÖNÜŞÜ ZOR:\n\n" + Path.GetFileName(g.YerelYol) + "\n-> " + part + "\n\nÖnce mevcut recovery yedeklenecek. Devam edilsin mi?";
        if (CihazModu().IndexOf("TWRP", StringComparison.OrdinalIgnoreCase) >= 0)
            uyari += "\n\nŞu an TWRP çalışıyor: çalışırken recovery yazmak risklidir.";
        if (MessageBox.Show(uyari, "Recovery yaz (dd)", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;

        Cursor = Cursors.WaitCursor;
        try
        {
            MevcutRecoveryYedekle();
            RunAdb("-s", secilen.Serial, "push", g.YerelYol, "/sdcard/GSMTuner_twrp_yeni.img");
            var r = RunAdb("-s", secilen.Serial, "shell", "su -c 'dd if=/sdcard/GSMTuner_twrp_yeni.img of=" + part + " bs=4M'");
            RunAdb("-s", secilen.Serial, "shell", "su -c 'sync'");
            RunAdb("-s", secilen.Serial, "shell", "rm -f /sdcard/GSMTuner_twrp_yeni.img");
            Log("Recovery yazma: " + string.Join(" ", r.Where(x => !string.IsNullOrEmpty(x)).Take(3)));
            Toast("Recovery yazıldı. Yeniden başlatıp recovery'e girerek doğrula.", Tema.Basari);
            if (MessageBox.Show("Telefon recovery moduna yeniden başlatılsın mı?", "Recovery'den başlat", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            {
                RunAdb("-s", secilen.Serial, "reboot", "recovery");
                Log("Recovery moduna yeniden başlatma komutu gönderildi.");
            }
        }
        catch (Exception ex) { Toast("Yazma hatası: " + ex.Message, Tema.Hata); Log("Recovery yazma hatası: " + ex.Message); }
        finally { Cursor = Cursors.Default; }
    }

    void RecoverySdcard()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol)) { Toast("Önce bir görsel seçin/indirin.", Tema.Uyari); return; }
        if (!RecoveryKodAdiUygun(g.YerelYol)) return;
        RunAdb("-s", secilen.Serial, "shell", "mkdir -p /sdcard/Download");
        RunAdb("-s", secilen.Serial, "push", g.YerelYol, "/sdcard/Download/");
        Log("Gönderildi: /sdcard/Download/" + Path.GetFileName(g.YerelYol));
        Toast("Recovery görseli telefona gönderildi.", Tema.Basari);
    }

    void RecoveryOdinTar()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol)) { Toast("Önce bir görsel seçin/indirin.", Tema.Uyari); return; }
        string klasor = Path.Combine(KOK, "recovery");
        Directory.CreateDirectory(klasor);
        string gecici = Path.Combine(Path.GetTempPath(), "gsm_odin_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(gecici);
        try
        {
            File.Copy(g.YerelYol, Path.Combine(gecici, "recovery.img"), true);
            string tar = Path.Combine(klasor, Path.GetFileNameWithoutExtension(g.YerelYol) + ".tar");
            string cikti;
            bool ok = AracCalistir("tar", "-cf \"" + tar + "\" -C \"" + gecici + "\" recovery.img", out cikti);
            if (ok)
            {
                Log("Odin tar hazır: " + tar);
                Toast("Odin .tar hazırlandı.", Tema.Basari);
                try { Process.Start("explorer.exe", klasor); } catch { }
            }
            else { Toast("tar oluşturulamadı.", Tema.Hata); Log("tar hatası: " + cikti); }
        }
        catch (Exception ex) { Toast("Odin tar hatası: " + ex.Message, Tema.Hata); }
        finally { try { Directory.Delete(gecici, true); } catch { } }
    }

    void DownloadModunaAl()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Telefon Download (Odin) moduna alınsın mı?\n\nBu modda adb bağlantısı kesilir.", "Download modu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "reboot", "download");
        Log("Download moduna alınıyor: " + secilen.Serial);
        Toast("Download moduna alınıyor...", Tema.Vurgu);
    }

    string OdinExe()
    {
        if (!string.IsNullOrEmpty(odinOnbellek) && File.Exists(odinOnbellek)) return odinOnbellek;
        var adaylar = new List<string>();
        foreach (var k in new string[] { @"D:\1GSMTuner", @"D:\S8", Path.GetDirectoryName(KOK), KOK })
        {
            if (string.IsNullOrEmpty(k) || !Directory.Exists(k)) continue;
            try { adaylar.AddRange(Directory.GetFiles(k, "Odin*.exe", SearchOption.AllDirectories)); } catch { }
        }
        odinOnbellek = adaylar.OrderByDescending(x => x).FirstOrDefault();
        return odinOnbellek;
    }

    void OdinAc()
    {
        string o = OdinExe();
        if (o == null) { Toast("Odin bulunamadı.", Tema.Hata); return; }
        try
        {
            Process.Start(o);
            Log("Odin açıldı: " + o);
            Toast("Odin açıldı. AP kutusuna hazırlanan .tar dosyasını seçin.", Tema.Vurgu);
        }
        catch (Exception ex) { Toast("Odin açılamadı: " + ex.Message, Tema.Hata); }
    }

    void HeimdallYukle()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol)) { Toast("Önce bir görsel seçin/indirin.", Tema.Uyari); return; }
        if (!RecoveryKodAdiUygun(g.YerelYol)) return;
        if (MessageBox.Show("Cihaz Download modunda olmalı.\n\nHeimdall ile recovery yazılsın mı?\n" + Path.GetFileName(g.YerelYol), "Heimdall", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        string h = HeimdallExe();
        if (h == null) { Toast("Heimdall bulunamadı.", Tema.Hata); return; }
        string cikti;
        bool ok = AracCalistir(h, "flash --RECOVERY \"" + g.YerelYol + "\"", out cikti);
        Log("Heimdall flash: " + (ok ? "tamam" : "HATA") + "  " + (cikti.Length > 400 ? cikti.Substring(0, 400) : cikti));
        Toast(ok ? "Recovery yazıldı (Heimdall)." : "Heimdall yazma başarısız (log).", ok ? Tema.Basari : Tema.Hata);
    }

    string HeimdallExe()
    {
        string yol = Path.Combine(KOK, "apks", "heimdall", "Heimdall Suite", "heimdall.exe");
        if (File.Exists(yol)) return yol;
        yol = Path.Combine(KOK, "apks", "heimdall", "heimdall.exe");
        if (File.Exists(yol)) return yol;
        return KomutVar("heimdall") ? "heimdall" : null;
    }

    // Farklı cihaz seçildiğinde recovery listesini yenile
    void RecoveryCihazDegisti()
    {
        if (aktifEkran == "recovery" && ekranlar.ContainsKey("recovery")) RecoveryTara(true);
    }

    // Farklı cihaz seçildiğinde root araçları bilgisini yenile
    void RootCihazDegisti()
    {
        if (aktifEkran == "rootaraclari" && ekranlar.ContainsKey("rootaraclari")) RootCihazBilgi();
    }

    // Yerel diskten herhangi bir .img seç; uyumsuzsa uyar
    void RecoveryGozat()
    {
        var ofd = new OpenFileDialog { Filter = "Recovery görseli (*.img)|*.img|Tüm dosyalar|*.*", Title = "TWRP / recovery .img seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string ad = Path.GetFileName(ofd.FileName);
        string adk = ad.ToLowerInvariant();
        var kodlar = KodVaryantlari(CihazKodAdaylari(TumProplar(), false));
        string neden;
        if (!RecoveryDosyaGecerli(ofd.FileName, out neden))
        {
            MessageBox.Show("Seçilen dosya geçerli bir recovery imajı değil:\n\n" + neden, "Geçersiz dosya", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }
        bool uygun = kodlar.Count == 0 || AdEslesti(ad, kodlar);
        var g = new RecoveryGirdi
        {
            Dosya = ad,
            Surum = ad,
            Kaynak = "Seçilen dosya",
            Boyut = new FileInfo(ofd.FileName).Length,
            Durum = uygun ? "uygun" : "farklı model olabilir",
            YerelYol = ofd.FileName,
            Kod = EslestirilenKod(ad, kodlar)
        };
        recoveryler.Insert(0, g);
        RecoveryListeDoldur();
        if (uygun)
        {
            Toast("Recovery görseli eklendi: " + ad, Tema.Basari);
            Log("Recovery görseli seçildi: " + ofd.FileName);
        }
        else
        {
            Toast("UYARI: Dosya adında cihaz kod adı yok - yanlış model olabilir!", Tema.Uyari);
            Log("UYARI: " + ad + " cihazla eşleşmiyor olabilir. Aday kod adları: " + (kodlar.Count > 0 ? string.Join(", ", kodlar.ToArray()) : "-"));
            MessageBox.Show("Seçilen dosya bu cihazla uyumlu olmayabilir.\n\nDosya: " + ad + "\nCihaz kod adları: " + (kodlar.Count > 0 ? string.Join(", ", kodlar.ToArray()) : "-") + "\n\nYanlış model için yazmak cihazı bozabilir.", "Uyumsuz olabilir", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
    }

    // Mevcut recovery bolumunu yedekle; yedek dosyasinin yolunu dondur
    string MevcutRecoveryYedekle()
    {
        if (secilen == null) return null;
        string part = RecoveryBolumu();
        if (part == null) { Toast("Recovery bölümü okunamadı.", Tema.Hata); return null; }
        if (!RootVar()) { Toast("Root gerekir (su erişimi yok).", Tema.Hata); Log("Recovery yedeği: root yok."); return null; }
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        string yedekKlasor = Path.Combine(KOK, "backup", "recovery");
        Directory.CreateDirectory(yedekKlasor);
        string hedef = Path.Combine(yedekKlasor, ts + "_" + CihazKodAdi() + "_recovery.img");
        RunAdb("-s", secilen.Serial, "shell", SuKomut("dd if=" + part + " of=/sdcard/GSMTuner_recovery_yedek.img"));
        RunAdb("-s", secilen.Serial, "pull", "/sdcard/GSMTuner_recovery_yedek.img", hedef);
        RunAdb("-s", secilen.Serial, "shell", "rm -f /sdcard/GSMTuner_recovery_yedek.img");
        if (File.Exists(hedef) && new FileInfo(hedef).Length > 0)
        {
            Log("Recovery yedeği alındı: " + hedef);
            Toast("Mevcut recovery yedeklendi.", Tema.Basari);
            return hedef;
        }
        try { File.Delete(hedef); } catch { }
        Toast("Recovery yedeği alınamadı.", Tema.Hata);
        return null;
    }

    void RecoveryYedekle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Mevcut recovery bölümü yedeklensin mi?\n\n" + (RecoveryBolumu() ?? "-") + "  ->  yedek\\recovery\\", "Recovery yedekle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try { MevcutRecoveryYedekle(); }
        finally { Cursor = Cursors.Default; }
    }

    // Recovery imaji gercek mi? (kucuk/HTML dosyalari bozuk indirme sayilir)
    bool RecoveryDosyaGecerli(string yol, out string neden)
    {
        neden = "";
        try
        {
            var fi = new FileInfo(yol);
            if (!fi.Exists) { neden = "dosya yok"; return false; }
            if (fi.Length < 1024 * 1024) { neden = "boyut çok küçük (" + fi.Length + " bayt) - bozuk indirme"; return false; }
            using (var fs = File.OpenRead(yol))
            {
                var b = new byte[16];
                int n = fs.Read(b, 0, 16);
                string bas = Encoding.ASCII.GetString(b, 0, n);
                if (bas.StartsWith("<")) { neden = "HTML sayfası (gerçek imaj değil)"; return false; }
            }
            return true;
        }
        catch (Exception ex) { neden = ex.Message; return false; }
    }

    void RecoveryDosyaSil()
    {
        var g = SeciliRecovery();
        if (g == null || string.IsNullOrEmpty(g.YerelYol) || !File.Exists(g.YerelYol)) { Toast("Silinecek yerel dosya seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Silinsin mi?\n\n" + g.YerelYol, "Dosyayı sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        try
        {
            File.Delete(g.YerelYol);
            recoveryler.Remove(g);
            RecoveryListeDoldur();
            Toast("Silindi: " + g.Dosya, Tema.Basari);
        }
        catch (Exception ex) { Toast("Silinemedi: " + ex.Message, Tema.Hata); }
    }

    // TWRP'nin yayinladigi sha256/md5 ile indirilen dosyayi dogrula (null = hash kaynagi yok)
    string HashDogrula(string dosya, string indirUrl)
    {
        try
        {
            string uzak = HashMetni(indirUrl + ".sha256");
            bool md5 = false;
            if (string.IsNullOrEmpty(uzak)) { uzak = HashMetni(indirUrl + ".md5"); md5 = true; }
            if (string.IsNullOrEmpty(uzak)) return null;
            string beklenen = uzak.Trim().Split(new char[] { ' ', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries).FirstOrDefault();
            if (string.IsNullOrEmpty(beklenen)) return null;
            string yerel;
            using (var fs = File.OpenRead(dosya))
            {
                if (md5)
                {
                    using (var md = System.Security.Cryptography.MD5.Create())
                        yerel = BitConverter.ToString(md.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                }
                else
                {
                    using (var sh = System.Security.Cryptography.SHA256.Create())
                        yerel = BitConverter.ToString(sh.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                }
            }
            if (yerel.Equals(beklenen, StringComparison.OrdinalIgnoreCase)) return (md5 ? "md5" : "sha256") + " doğrulandı";
            Log("Hash uyuşmuyor: beklenen " + beklenen + " / yerel " + yerel);
            return "HASH UYUŞMUYOR";
        }
        catch (Exception ex) { return "hash kontrol edilemedi: " + ex.Message; }
    }

    string HashMetni(string url)
    {
        try
        {
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36");
                int i = url.LastIndexOf('.');
                if (i > 0) wc.Headers.Add("Referer", url.Substring(0, i) + ".html");
                return wc.DownloadString(url);
            }
        }
        catch { return null; }
    }

    // Model -> kod adi: once yerel cihaz veritabani, sonra Google desteklenen cihaz listesi
    string ModeldenKod(string model, bool internet)
    {
        if (string.IsNullOrEmpty(model)) return null;
        model = model.Trim();
        foreach (var x in GuiDb.Cihazlar)
            if (GuiDb.StrArr(x, "modeller").Any(m => string.Equals(m, model, StringComparison.OrdinalIgnoreCase)))
            {
                var l = GuiDb.StrArr(x, "cihazlar");
                if (l.Count > 0) return l[0];
            }
        var tablo = ModelKodTablosu(internet);
        string kod;
        if (tablo.TryGetValue(model, out kod)) return kod;
        foreach (var kv in tablo)
            if (kv.Key.StartsWith(model, StringComparison.OrdinalIgnoreCase) || model.StartsWith(kv.Key, StringComparison.OrdinalIgnoreCase))
                return kv.Value;
        return null;
    }

    Dictionary<string, string> ModelKodTablosu(bool internet)
    {
        if (modelKodOnbellek != null) return modelKodOnbellek;
        string yol = Path.Combine(KOK, "cache", "supported_devices.csv");
        if (!File.Exists(yol) && internet)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(yol));
                using (var wc = new System.Net.WebClient())
                {
                    wc.Headers.Add("User-Agent", "GSMTuner");
                    wc.DownloadFile("https://storage.googleapis.com/play_public/supported_devices.csv", yol);
                }
                Log("Cihaz model listesi indirildi: " + yol);
            }
            catch (Exception ex) { Log("Model listesi indirilemedi: " + ex.Message); }
        }
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        if (File.Exists(yol))
        {
            try
            {
                string icerik = File.ReadAllText(yol, Encoding.Unicode);
                foreach (var satir in icerik.Split('\n'))
                {
                    var m = Regex.Match(satir.Trim(), "^\"([^\"]*)\",\"([^\"]*)\",\"([^\"]*)\",\"([^\"]*)\"$");
                    if (!m.Success) continue;
                    string cihaz = m.Groups[3].Value.Trim();
                    string model = m.Groups[4].Value.Trim();
                    if (cihaz.Length == 0 || model.Length == 0) continue;
                    if (!d.ContainsKey(model)) d[model] = cihaz;
                }
            }
            catch (Exception ex) { Log("Model listesi okunamadı: " + ex.Message); }
        }
        modelKodOnbellek = d;
        return d;
    }

    // Cihaz kutusu acilinca: olu kayitlari temizle (secimi koru, agir islem tetikleme)
    void CihazlariHizliKontrol()
    {
        if (cihazlar == null || cihazlar.Count == 0) return;
        bool degisti = false;
        for (int i = cihazlar.Count - 1; i >= 0; i--)
        {
            var c = cihazlar[i];
            var r = RunAdbSure(4000, "-s", c.Serial, "get-state");
            string d = r.Select(x => (x ?? "").Trim()).FirstOrDefault(x => x.Length > 0) ?? "";
            if (d == "offline" || d == "unknown" || d.Length == 0 || d.StartsWith("error"))
            {
                cihazlar.RemoveAt(i);
                degisti = true;
            }
        }
        if (!degisti) return;
        string seri = secilen != null ? secilen.Serial : null;
        comboGuncelleniyor = true;
        try
        {
            cbCihaz.Items.Clear();
            foreach (var c in cihazlar) cbCihaz.Items.Add(c.ToString() + "   ROOT: " + (RootDurumu(c.Serial) ? "VAR" : "YOK"));
            int idx = seri == null ? -1 : cihazlar.FindIndex(x => x.Serial == seri);
            if (idx < 0 && cihazlar.Count > 0) idx = 0;
            if (idx >= 0) cbCihaz.SelectedIndex = idx;
            else { secilen = null; entries.Clear(); if (lvPaketler != null) lvPaketler.Items.Clear(); }
            Log("Cihaz listesi güncellendi: " + cihazlar.Count + " cihaz.");
        }
        finally { comboGuncelleniyor = false; }
    }

    // =====================================================================
    //  BOOTLOADER EKRANI
    // =====================================================================
    void KurBootEkrani()
    {
        var p = ekranlar["bootloader"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        lblBootModel = new Label { Text = "Cihaz seçilmedi", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 10) };
        lblBootDurum = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 38) };
        lblBootOem = new Label { Text = "", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 60) };
        kart.Controls.Add(lblBootModel);
        kart.Controls.Add(lblBootDurum);
        kart.Controls.Add(lblBootOem);
        kart.Controls.Add(new Label { Text = "DİKKAT: Riskli işlem - yanlış dosya/model seçimi cihazı açılmaz hale getirebilir, veriler silinebilir.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 86), Tag = "risk", ForeColor = Tema.Hata });
        kart.Controls.Add(new Label { Text = "Kilit açma verileri siler. Önce yedek alın (Smart Switch / Google yedekleme).", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 112), Tag = "alt" });
        yer.Controls.Add(kart, 0, 0);

        var rehberKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey, Padding = new Padding(10) };
        txtBootAdimlar = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontGovde, BorderStyle = BorderStyle.None, Text = "Cihaz bağlayıp Yenile deyin." };
        rehberKart.Controls.Add(txtBootAdimlar);
        yer.Controls.Add(rehberKart, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bDurum = new IkincilButon { Text = "Durumu oku", Width = 100, Height = 28 };
        bDurum.Click += delegate { BootDurumOku(); };
        var bMod = new IkincilButon { Text = "Download / Fastboot modu", Width = 165, Height = 28 };
        bMod.Click += delegate { BootModunaAl(); };
        var bGel = new IkincilButon { Text = "Geliştirici ayarları", Width = 130, Height = 28 };
        bGel.Click += delegate { BootGelistiriciAyarlari(); };
        var bUnlock = new IkincilButon { Text = "Fastboot ile kilidi aç", Width = 140, Height = 28 };
        bUnlock.Click += delegate { BootFastbootUnlock(); };
        alt.Controls.Add(bDurum);
        alt.Controls.Add(bMod);
        alt.Controls.Add(bGel);
        alt.Controls.Add(bUnlock);
        yer.Controls.Add(alt, 0, 2);
    }

    void BootDurumOku()
    {
        if (lblBootModel == null) return;
        if (secilen == null)
        {
            lblBootModel.Text = "Cihaz seçilmedi";
            lblBootDurum.Text = "";
            lblBootOem.Text = "";
            txtBootAdimlar.Text = "Cihaz bağlayıp Yenile deyin.";
            return;
        }
        var props = TumProplar();
        string uretici = Prop(props, "ro.product.manufacturer");
        string marka = Prop(props, "ro.product.brand");
        if (marka.Length == 0) marka = uretici;
        bootMarka = (uretici + " " + marka).ToLowerInvariant();
        string kod = CihazKodAdaylari(props, false).FirstOrDefault();
        if (kod == null) kod = Prop(props, "ro.product.device");
        string model = Prop(props, "ro.product.model");
        string em = Prop(props, "ro.boot.em.model");
        string gosterModel = em.Length > 0 ? em : model;

        string vbmeta = Prop(props, "ro.boot.vbmeta.device_state");
        string flash = Prop(props, "ro.boot.flash.locked");
        string verified = Prop(props, "ro.boot.verifiedbootstate");
        string oemProp = Prop(props, "sys.oem_unlock_allowed");
        string oemAyar = Shell("settings get global oem_unlock_allowed").Trim();
        bool kilitliProp = !(flash == "0" || vbmeta.Equals("unlocked", StringComparison.OrdinalIgnoreCase));

        // Prop'lar özel ROM'larda maskelenebilir: fingerprint modeli ile bootloader modelini karsilastir + root izi
        string fingerprint = Prop(props, "ro.build.fingerprint");
        string bootKod = Regex.Match(gosterModel, "([A-Z]\\d{3})").Groups[1].Value;
        var fpM = Regex.Match(fingerprint, "/([A-Z]\\d{3})[A-Z0-9]*:");
        string fpKod = fpM.Success ? fpM.Groups[1].Value : "";
        bool romUyumsuz = bootKod.Length > 0 && fpKod.Length > 0 && !bootKod.Equals(fpKod, StringComparison.OrdinalIgnoreCase);
        string su = Shell("which su").Trim();
        bool rootIz = su.Length > 0 && !su.ToLowerInvariant().Contains("not found");
        bool ozelDurum = romUyumsuz || rootIz;

        string kilitMetin = kilitliProp ? "KAPALI (prop)" : "AÇIK (prop)";
        if (kilitliProp && ozelDurum) kilitMetin = "KAPALI görünüyor ama büyük olasılıkla AÇIK";

        lblBootModel.Text = "Model: " + (gosterModel.Length > 0 ? gosterModel : "-") + "   ·   Kod adı: " + (kod.Length > 0 ? kod : "-") + "   ·   " + (uretici.Length > 0 ? uretici : "Marka?");
        lblBootDurum.Text = "Bootloader: " + kilitMetin + "   ·   vbmeta: " + (vbmeta.Length > 0 ? vbmeta : "-") + "   ·   verified boot: " + (verified.Length > 0 ? verified : "-")
            + (ozelDurum ? "   ·   Özel ROM/root: " + (romUyumsuz ? "fp " + fpKod + "≠" + bootKod : "") + (rootIz ? " su:" + su : "") : "");
        string oemTxt = oemProp.Length > 0 ? oemProp : oemAyar;
        string knox = Prop(props, "ro.boot.warranty_bit");
        lblBootOem.Text = "OEM kilidi açma izni: " + (oemTxt == "1" ? "AÇIK" : (oemTxt == "0" ? "KAPALI" : "-"))
            + (bootMarka.Contains("samsung") && knox.Length > 0 ? "   ·   Knox warranty: " + knox : "");
        txtBootAdimlar.Text = BootAdimlar(bootMarka);
        if (ozelDurum)
            txtBootAdimlar.Text = "NOT: Özel ROM / root izi var; bu yüzden kilit durumu prop'lardan kesin okunamaz.\nÖzel ROM yüklüyse bootloader büyük olasılıkla AÇIKTIR (prop'lar maskelenmiş olabilir).\n\n" + txtBootAdimlar.Text;
        Log("Bootloader: " + kilitMetin + " · " + (gosterModel.Length > 0 ? gosterModel : "-") + " · " + kod + (ozelDurum ? "  [özel ROM/root]" : ""));
    }

    string BootAdimlar(string marka)
    {
        var sb = new StringBuilder();
        if (marka.Contains("samsung"))
        {
            sb.AppendLine("SAMSUNG - OEM KİLİDİNİ AÇMA");
            sb.AppendLine("1) Ayarlar > Telefon hakkında > Yazılım bilgileri > 'Derleme numarası'na 7 kez dokun.");
            sb.AppendLine("2) Ayarlar > Geliştirici seçenekleri > 'OEM kilidi açma' seçeneğini AÇ.");
            sb.AppendLine("3) Telefonu kapat. Download modu: USB takılı, Ses Aşağı + Bixby/Home + Güç (yeni modeller: Ses Aşağı + Güç).");
            sb.AppendLine("4) Uyarı ekranında Ses Açma tuşuna UZUN bas → kilit açılır.");
            sb.AppendLine("5) Cihaz verileri SİLİNİR ve yeniden başlar.");
            sb.AppendLine();
            sb.AppendLine("UYARI: Kilidi açınca Knox warranty bit 0x1 olur; Samsung Pay/Pass, Secure Folder, Samsung Health çalışmayabilir.");
            sb.AppendLine("TWRP yazmak için Download modu + Odin: Recovery Yükle ekranındaki '.tar hazırla' kullanılabilir.");
        }
        else if (marka.Contains("xiaomi") || marka.Contains("redmi") || marka.Contains("poco"))
        {
            sb.AppendLine("XIAOMI / REDMI / POCO - KİLİT AÇMA");
            sb.AppendLine("1) Mi hesabı ekle; Geliştirici seçenekleri > 'OEM kilidi' ve 'USB hata ayıklama' aç.");
            sb.AppendLine("2) Geliştirici seçenekleri > 'Mi Kilit Açma Durumu' > hesap ekle (SIM takılı, mobil veri).");
            sb.AppendLine("3) Bekleme süresi (genelde 168 saat / 7 gün) dolmalı.");
            sb.AppendLine("4) PC'de resmi 'Mi Unlock Tool' ile fastboot modunda kilidi aç.");
            sb.AppendLine("5) Veriler SİLİNİR.");
        }
        else if (marka.Contains("google") || marka.Contains("pixel"))
        {
            sb.AppendLine("GOOGLE / PIXEL - KİLİT AÇMA");
            sb.AppendLine("1) Geliştirici seçenekleri > 'OEM kilidini aç' seçeneğini AÇ.");
            sb.AppendLine("2) adb reboot bootloader");
            sb.AppendLine("3) fastboot flashing unlock  (ekranda Ses tuşları ile onayla)");
            sb.AppendLine("4) Veriler SİLİNİR.");
        }
        else if (marka.Contains("huawei") || marka.Contains("honor"))
        {
            sb.AppendLine("HUAWEI / HONOR");
            sb.AppendLine("Resmi bootloader kilit açma 2018'den beri kapalıdır.");
            sb.AppendLine("Üçüncü taraf ücretli hizmetler risklidir; cihazı bozabilir. Önerilmez.");
            sb.AppendLine("Resmi TWRP/recovery desteği varsa download modu ile stok firmware yüklenebilir.");
        }
        else
        {
            sb.AppendLine("GENEL - KİLİT AÇMA (OnePlus, OPPO, Realme, Sony, Motorola, LG, HTC...)");
            sb.AppendLine("1) Geliştirici seçenekleri > 'OEM kilidini aç' iznini AÇ.");
            sb.AppendLine("2) USB hata ayıklama aç, cihazı bağla.");
            sb.AppendLine("3) 'Download / Fastboot modu' butonu ile fastboot'a al (veya Ses Aşağı + Güç).");
            sb.AppendLine("4) fastboot devices  -> cihaz görünmeli");
            sb.AppendLine("5) fastboot flashing unlock   (bazı modellerde: fastboot oem unlock)");
            sb.AppendLine("6) Telefonda Ses tuşlarıyla onayla. Veriler SİLİNİR.");
            sb.AppendLine();
            sb.AppendLine("Sony/Motorola gibi üreticilerde önce üretici sitesinden unlock kodu gerekebilir: fastboot oem unlock <KOD>");
        }
        sb.AppendLine();
        sb.AppendLine("Not: kilit açma 'bypass' edilmez; yalnızca üreticinin izin verdiği resmi yol kullanılır.");
        return sb.ToString();
    }

    void BootModunaAl()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        bool samsung = bootMarka.Contains("samsung");
        string mod = samsung ? "download" : "bootloader";
        if (MessageBox.Show((samsung ? "Download" : "Fastboot") + " moduna alınsın mı?\n\nBu modda adb bağlantısı kesilir.", "Mod", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "reboot", mod);
        Log("Cihaz " + mod + " moduna alınıyor: " + secilen.Serial);
        Toast((samsung ? "Download" : "Fastboot") + " moduna alınıyor...", Tema.Vurgu);
    }

    void BootGelistiriciAyarlari()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        RunAdb("-s", secilen.Serial, "shell", "am start -a android.settings.APPLICATION_DEVELOPMENT_SETTINGS");
        Log("Geliştirici ayarları ekranı açıldı. 'OEM kilidini aç' seçeneğini açın.");
        Toast("Geliştirici ayarları açıldı.", Tema.Vurgu);
    }

    void BootFastbootUnlock()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!KomutVar("fastboot")) { Toast("fastboot bulunamadı.", Tema.Hata); return; }
        if (bootMarka.Contains("samsung"))
        {
            MessageBox.Show("Samsung cihazlarda fastboot modu yoktur.\n\nDownload modu + Odin kullanılır; kilit açma Download modunda Ses Açma ile onaylanır.", "Samsung", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        if (MessageBox.Show("DİKKAT: Bootloader kilidi açılınca cihazdaki TÜM VERİLER SİLİNİR.\n\nYedek aldınız mı?\n\nDevam edilsin mi?", "Kilidi aç", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (MessageBox.Show("Son onay: cihaz fastboot modunda olmalı.\n\nŞimdi denenecek. Emin misiniz?", "Son onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        string c;
        AracCalistir("fastboot", "devices", out c);
        if (c.IndexOf("fastboot", StringComparison.OrdinalIgnoreCase) < 0)
        {
            Cursor = Cursors.Default;
            Toast("Fastboot modunda cihaz yok. Önce 'Download / Fastboot modu' butonunu kullanın.", Tema.Hata);
            return;
        }
        bool ok = AracCalistir("fastboot", "flashing unlock", out c);
        if (!ok) ok = AracCalistir("fastboot", "oem unlock", out c);
        Cursor = Cursors.Default;
        Log("Kilidi aç: " + (ok ? "komut gönderildi (telefonda onay gerekebilir)" : "başarısız") + "  " + (c.Length > 300 ? c.Substring(0, 300) : c));
        Toast(ok ? "Kilit açma komutu gönderildi - telefonda onayla." : "Kilit açma başarısız (log).", ok ? Tema.Basari : Tema.Hata);
    }

    // =====================================================================
    //  BOLUMLER (PARTITION) YEDEK / GERI YUKLE
    // =====================================================================
    void KurBolumEkrani()
    {
        var p = ekranlar["bolumler"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 98));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Bölümler (Partition)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        lblBolumCihaz = new Label { Text = "Cihaz seçilmedi.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 34), Tag = "alt" };
        kart.Controls.Add(lblBolumCihaz);
        kart.Controls.Add(new Label { Text = "Root gerekir. EFS/modem bölümlerini yedeklemeden yazmayın!", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 60), Tag = "risk", ForeColor = Tema.Hata });
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 260, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Listeyi yenile", Width = 110, Height = 28 };
        bYenile.Click += delegate { BolumleriYukle(); };
        var bTum = new IkincilButon { Text = "Tümünü seç", Width = 90, Height = 28 };
        bTum.Click += delegate { foreach (ListViewItem it in lvBolumler.Items) it.Checked = true; };
        var bKritik = new IkincilButon { Text = "Kritik seç", Width = 90, Height = 28 };
        bKritik.Click += delegate
        {
            string[] onemli = { "efs", "persist", "modem", "boot", "recovery", "param", "vbmeta", "dtbo", "keydata" };
            foreach (ListViewItem it in lvBolumler.Items)
            {
                string ad = ((it.Tag as string) ?? "").ToLowerInvariant();
                it.Checked = onemli.Any(x => ad.Contains(x));
            }
            Toast("Kritik bölümler seçildi (EFS, persist, modem, boot, recovery...).", Tema.Vurgu);
        };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bTum);
        sag.Controls.Add(bKritik);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        lvBolumler = new ListView { Dock = DockStyle.Fill, View = View.Details, CheckBoxes = true, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvBolumler.Columns.Add("Bölüm", 260);
        lvBolumler.Columns.Add("Boyut", 140);
        lvBolumler.Columns.Add("Durum", 120);
        yer.Controls.Add(lvBolumler, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bYedek = new VurguButon { Text = "Yedekle", Width = 110 };
        bYedek.Click += delegate { BolumYedekle(); };
        var bGeri = new IkincilButon { Text = "Seçili bölümü geri yükle", Width = 170 };
        bGeri.Click += delegate { BolumGeriYukle(); };
        var bKlasor = new IkincilButon { Text = "Yedek klasörünü aç", Width = 140 };
        bKlasor.Click += delegate
        {
            try { string k = Path.Combine(KOK, "backup", "partitions"); Directory.CreateDirectory(k); Process.Start("explorer.exe", k); } catch { }
        };
        alt.Controls.Add(bYedek);
        alt.Controls.Add(bGeri);
        alt.Controls.Add(bKlasor);
        lblBolumIslem = new Label { Text = "", AutoSize = true, Margin = new Padding(12, 8, 4, 0), Tag = "alt" };
        pbBolum = new ProgressBar { Width = 180, Height = 18, Visible = false, Margin = new Padding(4, 6, 0, 0) };
        alt.Controls.Add(lblBolumIslem);
        alt.Controls.Add(pbBolum);
        yer.Controls.Add(alt, 0, 2);
    }

    void BolumleriYukle()
    {
        if (lvBolumler == null) return;
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        Cursor = Cursors.WaitCursor;
        try
        {
            var byName = RunAdb("-s", secilen.Serial, "shell", "ls -l /dev/block/by-name");
            var parc = RunAdb("-s", secilen.Serial, "shell", "cat /proc/partitions");
            var boyutlar = new Dictionary<string, long>();
            foreach (var s in parc)
            {
                var m = Regex.Match((s ?? "").Trim(), "^\\d+\\s+\\d+\\s+(\\d+)\\s+(\\S+)$");
                if (m.Success) boyutlar[m.Groups[2].Value] = long.Parse(m.Groups[1].Value) * 1024L;
            }
            var girdiler = new List<string[]>();
            foreach (var s in byName)
            {
                var m = Regex.Match(s ?? "", "(\\S+)\\s+->\\s+(\\S+)");
                if (!m.Success) continue;
                string ad = Path.GetFileName(m.Groups[1].Value.Trim());
                string hedef = Path.GetFileName(m.Groups[2].Value.Trim());
                long boy;
                boyutlar.TryGetValue(hedef, out boy);
                girdiler.Add(new string[] { ad, boy.ToString() });
            }
            lvBolumler.BeginUpdate();
            lvBolumler.Items.Clear();
            foreach (var g in girdiler.OrderBy(x => x[0]))
            {
                long boy = 0;
                long.TryParse(g[1], out boy);
                bolumBoyutlari[g[0]] = boy;
                var it = new ListViewItem(g[0]);
                it.SubItems.Add(boy > 0 ? (boy / 1024 / 1024) + " MB" : "-");
                it.SubItems.Add("-");
                it.Tag = g[0];
                lvBolumler.Items.Add(it);
            }
            lvBolumler.EndUpdate();
            if (lblBolumCihaz != null) lblBolumCihaz.Text = secilen.Serial + "   ·   " + lvBolumler.Items.Count + " bölüm";
            Log("Bölüm listesi: " + lvBolumler.Items.Count + " bölüm okundu.");
        }
        finally { Cursor = Cursors.Default; }
    }

    List<string> SeciliBolumler()
    {
        return lvBolumler.CheckedItems.Cast<ListViewItem>().Select(x => x.Tag as string).Where(x => x != null).ToList();
    }

    ListViewItem BolumSatiri(string bolum)
    {
        if (lvBolumler == null) return null;
        foreach (ListViewItem it in lvBolumler.Items)
            if ((it.Tag as string) == bolum) return it;
        return null;
    }

    void BolumDurum(string bolum, string metin, Color renk)
    {
        var it = BolumSatiri(bolum);
        if (it == null || it.SubItems.Count < 3) return;
        it.SubItems[2].Text = metin;
        it.ForeColor = renk;
    }

    void BolumYedekle()
    {
        if (bolumIslemSuruyor) { Toast("İşlem sürüyor, bitmesini bekleyin.", Tema.Uyari); return; }
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Bu cihazda root erişimi yok - bölüm yedeği alınamaz.", Tema.Hata); Log("Bölüm yedeği: root erişimi yok (adb uid root değil ve su yok)."); return; }
        var liste = SeciliBolumler();
        if (liste.Count == 0) { Toast("Listeden bölüm seçin.", Tema.Uyari); return; }
        if (MessageBox.Show(liste.Count + " bölüm yedeklenecek:\n\n" + string.Join(", ", liste.Take(8).ToArray()) + (liste.Count > 8 ? " ..." : "") + "\n\nDevam edilsin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        string klasor = Path.Combine(KOK, "backup", "partitions", Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_"));
        Directory.CreateDirectory(klasor);
        string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        Cursor = Cursors.WaitCursor;
        int ok = 0, hata = 0;
        try
        {
            foreach (var bolum in liste)
            {
                string dosya = Path.Combine(klasor, bolum + "_" + ts + ".img");
                long beklenen;
                bolumBoyutlari.TryGetValue(bolum, out beklenen);
                bool okundu = BolumOku(bolum, dosya);
                long yerelBoy = File.Exists(dosya) ? new FileInfo(dosya).Length : 0;
                if (okundu && yerelBoy > 0 && (beklenen <= 0 || yerelBoy == beklenen))
                {
                    ok++;
                    BolumDurum(bolum, "✓ %100", Tema.Basari);
                    Log("Bölüm yedeklendi: " + bolum + " (" + (yerelBoy / 1024 / 1024) + " MB) [boyut doğrulandı] -> " + dosya);
                }
                else
                {
                    hata++;
                    BolumDurum(bolum, "✗ hata", Tema.Hata);
                    Log("[HATA] Bölüm yedeği doğrulanamadı: " + bolum + "  (boyut " + yerelBoy + " / beklenen " + beklenen + ")");
                    try { if (File.Exists(dosya)) File.Delete(dosya); } catch { }
                }
            }
        }
        finally { Cursor = Cursors.Default; }
        Toast(ok + " bölüm yedeklendi, " + hata + " hatalı.", hata == 0 ? Tema.Basari : Tema.Uyari);
    }

    void BolumGeriYukle()
    {
        if (bolumIslemSuruyor) { Toast("İşlem sürüyor, bitmesini bekleyin.", Tema.Uyari); return; }
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var liste = SeciliBolumler();
        if (liste.Count != 1) { Toast("Geri yükleme için TAM OLARAK bir bölüm seçin.", Tema.Uyari); return; }
        string bolum = liste[0];
        string klasor = Path.Combine(KOK, "backup", "partitions", Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_"));
        var ofd = new OpenFileDialog { Filter = "Bölüm yedeği (*.img)|*.img|Tüm dosyalar|*.*", Title = bolum + " için yedek dosya seçin", InitialDirectory = Directory.Exists(klasor) ? klasor : KOK };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        // 1) Dosya boyutu bölüm boyutuyla uyuşmalı (yanlış veri = brick riski)
        long beklenen;
        bolumBoyutlari.TryGetValue(bolum, out beklenen);
        long imgBoy = new FileInfo(ofd.FileName).Length;
        if (imgBoy <= 0) { Toast("Seçilen dosya boş.", Tema.Hata); return; }
        if (beklenen > 0 && imgBoy != beklenen)
        {
            if (MessageBox.Show("UYARI: Dosya boyutu bölüm boyutuyla uyuşmuyor!\n\nDosya: " + imgBoy + " bayt\nBölüm: " + beklenen + " bayt\n\nYanlış dosya BRICK'e neden olabilir.", "Boyut uyuşmuyor", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
            if (MessageBox.Show("SON ŞANS: Yanlış boyutlu bir imaj yazmak cihazı açılmaz hale getirebilir.\n\nYine de yazılsın mı?", "Son onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        }
        // 2) Kritik bölümlerde yazılı onay
        string bolumKucuk = bolum.ToLowerInvariant();
        if (bolumKucuk.Contains("efs") || bolumKucuk.Contains("modem") || bolumKucuk.Contains("bootloader") || bolumKucuk.Contains("param"))
        {
            string onay = InputBox("ÇOK RİSKLİ bölüm: " + bolum + "\n\nDevam etmek için ONAY yazın (iptal için boş bırakın):", "Kritik bölüm", "");
            if (onay == null || onay.Trim().ToUpperInvariant() != "ONAY") { Toast("İptal edildi.", Tema.Uyari); Log("Kritik bölüm geri yükleme iptal edildi: " + bolum); return; }
        }
        string uyari = "ÇOK RİSKLİ: " + bolum + " bölümüne yazılacak.\n\nDosya: " + Path.GetFileName(ofd.FileName) + "\n\nÖnce mevcut bölüm yedeklenecek. Devam edilsin mi?";
        if (bolumKucuk.Contains("efs") || bolumKucuk.Contains("modem"))
            uyari += "\n\nDİKKAT: EFS/modem bölümü - IMEI/şebeke kaybı riski!";
        if (MessageBox.Show(uyari, "Bölüm geri yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (MessageBox.Show("Son onay: " + bolum + " bölümü değiştirilecek. Emin misiniz?", "Son onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            Directory.CreateDirectory(klasor);
            RunAdb("-s", secilen.Serial, "shell", SuKomut("dd if=/dev/block/by-name/" + bolum + " of=/sdcard/GSM_onceki.img"));
            RunAdb("-s", secilen.Serial, "pull", "/sdcard/GSM_onceki.img", Path.Combine(klasor, bolum + "_ONCEKI_" + ts + ".img"));
            RunAdb("-s", secilen.Serial, "shell", "rm -f /sdcard/GSM_onceki.img");
            Log("Mevcut bölüm yedeklendi: " + bolum);
            bool yazildi = BolumYaz(bolum, ofd.FileName);
            RunAdb("-s", secilen.Serial, "shell", SuKomut("sync"));
            Log(yazildi ? "Bölüm geri yüklendi: " + bolum : "Bölüm geri yüklenemedi: " + bolum);
            BolumDurum(bolum, yazildi ? "✓ %100" : "✗ hata", yazildi ? Tema.Basari : Tema.Hata);
            if (yazildi) Toast("Geri yükleme tamam: " + bolum, Tema.Basari);
        }
        catch (Exception ex) { Toast("Geri yükleme hatası: " + ex.Message, Tema.Hata); Log("Bölüm geri yükleme hatası: " + ex.Message); }
        finally { Cursor = Cursors.Default; }
    }

    // =====================================================================
    //  TERMINAL / LOGCAT
    // =====================================================================
    void KurTerminalEkrani()
    {
        var p = ekranlar["terminal"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        p.Controls.Add(yer);

        var girisKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        txtKomut = new TextBox { Left = 14, Top = 12, Width = 640, Font = Tema.FontMono, Anchor = AnchorStyles.Left | AnchorStyles.Top | AnchorStyles.Right };
        var bCalistir = new IkincilButon { Text = "Çalıştır", Width = 80, Height = 26, Left = 664, Top = 11, Anchor = AnchorStyles.Top | AnchorStyles.Right };
        bCalistir.Click += delegate { TerminalCalistir(); };
        txtKomut.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TerminalCalistir(); } };
        girisKart.Controls.Add(txtKomut);
        girisKart.Controls.Add(bCalistir);
        yer.Controls.Add(girisKart, 0, 0);

        var logcatKart = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0) };
        txtLogcatFiltre = new IpucuKutusu { Width = 220, Ipucu = "Logcat filtre...", Margin = new Padding(0, 2, 6, 0) };
        var bLogcat = new IkincilButon { Text = "Logcat al", Width = 100, Height = 26 };
        bLogcat.Click += delegate { LogcatAl(); };
        btnLogcatAkis = new IkincilButon { Text = "Canlı akış", Width = 100, Height = 26 };
        btnLogcatAkis.Click += delegate { LogcatAkisDegistir(); };
        var bTemizle = new IkincilButon { Text = "Temizle", Width = 80, Height = 26 };
        bTemizle.Click += delegate { txtTerminalCikti.Clear(); };
        cbTerminalTum = new CheckBox { Text = "Tüm cihazlarda", AutoSize = true, Margin = new Padding(10, 5, 0, 0) };
        logcatKart.Controls.Add(txtLogcatFiltre);
        logcatKart.Controls.Add(bLogcat);
        logcatKart.Controls.Add(btnLogcatAkis);
        logcatKart.Controls.Add(bTemizle);
        logcatKart.Controls.Add(cbTerminalTum);
        yer.Controls.Add(logcatKart, 0, 1);

        var ciktiKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtTerminalCikti = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None };
        ciktiKart.Controls.Add(txtTerminalCikti);
        yer.Controls.Add(ciktiKart, 0, 2);
    }

    void TerminalCalistir()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string komut = txtKomut.Text.Trim();
        if (komut.Length == 0) return;
        bool tum = cbTerminalTum != null && cbTerminalTum.Checked;
        var hedefler = tum ? cihazlar.Select(x => x.Serial).ToList() : new List<string> { secilen.Serial };
        foreach (var seri in hedefler)
        {
            string onek = hedefler.Count > 1 ? "[" + seri + "] " : "";
            CiktiEkle(onek + "$ " + komut);
            var r = RunAdb("-s", seri, "shell", komut);
            foreach (var s in r) if (!string.IsNullOrEmpty(s)) CiktiEkle(onek + s);
            CiktiEkle("");
        }
        txtKomut.Clear();
    }

    void LogcatAl()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        Cursor = Cursors.WaitCursor;
        var r = RunAdb("-s", secilen.Serial, "logcat", "-t", "400", "-d");
        Cursor = Cursors.Default;
        string filtre = txtLogcatFiltre.Text.Trim();
        int n = 0;
        foreach (var s in r)
        {
            if (string.IsNullOrEmpty(s)) continue;
            if (filtre.Length > 0 && s.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) < 0) continue;
            CiktiEkle(s);
            n++;
        }
        CiktiEkle("--- logcat: " + n + " satır ---");
    }

    void LogcatAkisDegistir()
    {
        if (logcatProcess != null) LogcatAkisDurdur();
        else LogcatAkisBaslat();
    }

    void LogcatAkisBaslat()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        try
        {
            var psi = new ProcessStartInfo("adb");
            psi.Arguments = "-s \"" + secilen.Serial + "\" logcat -v time";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            logcatProcess = new Process { StartInfo = psi };
            logcatProcess.OutputDataReceived += delegate(object s, DataReceivedEventArgs e)
            {
                if (e.Data == null) return;
                // UI'ya her satrida mesaj atmak kuyrugu tikar; tampona al
                lock (logcatKilit)
                {
                    logcatKuyruk.Enqueue(e.Data);
                    while (logcatKuyruk.Count > 3000) logcatKuyruk.Dequeue();
                }
            };
            logcatProcess.Start();
            logcatProcess.BeginOutputReadLine();
            lock (logcatKilit) logcatKuyruk.Clear();
            logcatTimer = new Timer { Interval = 250 };
            logcatTimer.Tick += delegate { LogcatKuyrukBosalt(); };
            logcatTimer.Start();
            if (btnLogcatAkis != null) btnLogcatAkis.Text = "Akışı durdur";
            Log("Canlı logcat başladı: " + secilen.Serial);
        }
        catch (Exception ex) { Toast("Logcat başlatılamadı: " + ex.Message, Tema.Hata); logcatProcess = null; }
    }

    void LogcatAkisDurdur()
    {
        try { if (logcatProcess != null && !logcatProcess.HasExited) logcatProcess.Kill(); } catch { }
        logcatProcess = null;
        if (logcatTimer != null) { logcatTimer.Stop(); logcatTimer.Dispose(); logcatTimer = null; }
        lock (logcatKilit) logcatKuyruk.Clear();
        if (btnLogcatAkis != null) btnLogcatAkis.Text = "Canlı akış";
        Log("Canlı logcat durduruldu.");
    }

    // Tampondaki logcat satirlarini topluca UI'ya bosalt (en fazla 300/tick)
    void LogcatKuyrukBosalt()
    {
        var satirlar = new List<string>();
        lock (logcatKilit)
        {
            while (logcatKuyruk.Count > 0 && satirlar.Count < 300) satirlar.Add(logcatKuyruk.Dequeue());
            while (logcatKuyruk.Count > 1500) logcatKuyruk.Dequeue(); // birikimi at
        }
        if (satirlar.Count == 0 || txtTerminalCikti == null) return;
        string filtre = txtLogcatFiltre.Text.Trim();
        var sb = new StringBuilder();
        foreach (var s in satirlar)
            if (filtre.Length == 0 || s.IndexOf(filtre, StringComparison.OrdinalIgnoreCase) >= 0) sb.AppendLine(s);
        if (sb.Length == 0) return;
        txtTerminalCikti.AppendText(sb.ToString());
        if (txtTerminalCikti.TextLength > 400000) txtTerminalCikti.Text = txtTerminalCikti.Text.Substring(200000);
    }

    void CiktiEkle(string s)
    {
        if (txtTerminalCikti == null) return;
        txtTerminalCikti.AppendText(s + Environment.NewLine);
    }

    // Uygulama kapaninca degisiklikleri otomatik commit et (git deposuysa)
    void GitOtomatikKaydet()
    {
        try
        {
            if (!Directory.Exists(Path.Combine(KOK, ".git"))) return;
            string cikti;
            AracCalistir("git", "-C \"" + KOK + "\" add -A", out cikti);
            bool ok = AracCalistir("git", "-C \"" + KOK + "\" commit -m \"Otomatik kayit " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "\"", out cikti);
            if (ok) Log("Git: otomatik commit atıldı.");
        }
        catch { }
    }

    // =====================================================================
    //  GIZLI KODLAR / EKRAN GORUNTUSU / SCRCPY
    // =====================================================================
    void GizliKodlar()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var f = new Form
        {
            Text = "Gizli Kodlar",
            Width = 380,
            Height = 250,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(10) };
        f.Controls.Add(akis);
        string[,] kodlar = {
            { "*#0*#", "Samsung donanım testi" },
            { "*#06#", "IMEI / seri no" },
            { "*#1234#", "Yazılım sürümü (AP/CP/CSC)" },
            { "*#*#4636#*#*", "Telefon bilgisi / pil" },
            { "*#*#232339#*#*", "Wi-Fi testi" }
        };
        for (int i = 0; i < kodlar.GetLength(0); i++)
        {
            string kod = kodlar[i, 0];
            string aciklama = kodlar[i, 1];
            var b = new IkincilButon { Text = kod + "   -   " + aciklama, Width = 330, Height = 30, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 3, 0, 3) };
            b.Click += delegate
            {
                RunAdb("-s", secilen.Serial, "shell", "am start -a android.intent.action.DIAL -d tel:" + kod.Replace("#", "%23"));
                Log("Gizli kod açıldı: " + kod);
                f.Close();
            };
            akis.Controls.Add(b);
        }
        f.ShowDialog(this);
    }

    void EkranGoruntusu()
    {
        string klasor = Path.Combine(KOK, "screenshots");
        Directory.CreateDirectory(klasor);
        string dosya = Path.Combine(klasor, "ekran_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        try
        {
            var psi = new ProcessStartInfo("adb");
            psi.Arguments = "-s \"" + secilen.Serial + "\" exec-out screencap -p";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            var p = Process.Start(psi);
            using (var fs = File.Create(dosya)) p.StandardOutput.BaseStream.CopyTo(fs);
            p.WaitForExit();
            int exitCode = p.ExitCode;
            if (exitCode != 0){
                Log("[HATA] Ekran gördüğü dosya oluşturulamadı: adb process exited with code " + exitCode);
            }
            else{
                Log("[TAMAM] Ekran görüntüsü başarıyla alınan.");
            }
            if (File.Exists(dosya) && new FileInfo(dosya).Length > 1000)
            {
                Log("Ekran görüntüsü: " + dosya);
                try { Process.Start(dosya); } catch { }
            }
            else { Toast("Ekran görüntüsü alınamadı.", Tema.Hata); }
        }
        catch (Exception ex) { Toast("Ekran görüntüsü hatası: " + ex.Message, Tema.Hata); }
    }

    string ScrcpyExe()
    {
        string[] yerler = new string[] { Path.Combine(KOK, "apks", "scrcpy"), @"D:\1GSMTuner\apks\scrcpy\scrcpy-win64-v5.2" };
        foreach (var k in yerler)
        {
            if (!Directory.Exists(k)) continue;
            var bul = Directory.GetFiles(k, "scrcpy.exe", SearchOption.AllDirectories).FirstOrDefault();
            if (bul != null) return bul;
        }
        string c;
        return AracCalistir("where.exe", "scrcpy", out c) ? "scrcpy" : null;
    }

    void ScrcpyCalistir()
    {
        BaslatScrcpy(secilen);
    }

    void BaslatScrcpy(GuiCihaz c)
    {
        string exe = ScrcpyExe();
        if (exe == null)
        {
            MessageBox.Show("scrcpy bulunamadı.\n\nKurulum: https://github.com/Genymobile/scrcpy\n(scrcpy.exe'yi PATH'e ekleyin veya GSMTuner klasörüne koyun.)", "scrcpy", MessageBoxButtons.OK, MessageBoxIcon.Information);
            return;
        }
        try
        {
            var psi = new ProcessStartInfo(exe, "-s \"" + c.Serial + "\"");
            psi.UseShellExecute = false;
            if (exe != "scrcpy") psi.WorkingDirectory = Path.GetDirectoryName(exe);
            Process.Start(psi);
            Log("scrcpy başlatıldı: " + c.Serial + "  (" + exe + ")");
        }
        catch (Exception ex) { Toast("scrcpy çalıştırılamadı: " + ex.Message, Tema.Hata); }
    }

    // =====================================================================
    //  DOSYA YONETICISI
    // =====================================================================
    void KurDosyaEkrani()
    {
        var p = ekranlar["dosyalar"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Dosya Gezgini", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        txtDosyaYol = new TextBox { Left = 14, Top = 36, Width = 420, Font = Tema.FontMono };
        txtDosyaYol.Text = dosyaYol;
        var bGit = new IkincilButon { Text = "Git", Width = 70, Height = 26, Left = 444, Top = 35 };
        bGit.Click += delegate
        {
            dosyaYol = txtDosyaYol.Text.Trim();
            if (dosyaYol.Length == 0) dosyaYol = "/";
            DosyaListele();
        };
        var bDepo = new IkincilButon { Text = "Depolama", Width = 90, Height = 26, Left = 524, Top = 35 };
        bDepo.Click += delegate { dosyaYol = "/sdcard"; DosyaListele(); };
        var bKok = new IkincilButon { Text = "Kök", Width = 60, Height = 26, Left = 624, Top = 35 };
        bKok.Click += delegate { dosyaYol = "/"; DosyaListele(); };
        txtDosyaYol.KeyDown += delegate(object s, KeyEventArgs e) { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; bGit.PerformClick(); } };
        kart.Controls.Add(txtDosyaYol);
        kart.Controls.Add(bGit);
        kart.Controls.Add(bDepo);
        kart.Controls.Add(bKok);
        yer.Controls.Add(kart, 0, 0);

        lvDosyalar = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvDosyalar.Columns.Add("Ad", 340);
        lvDosyalar.Columns.Add("Tür", 70);
        lvDosyalar.Columns.Add("Boyut", 90);
        lvDosyalar.Columns.Add("Tarih", 140);
        lvDosyalar.DoubleClick += delegate { DosyaCiftTikla(); };
        yer.Controls.Add(lvDosyalar, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bUst = new IkincilButon { Text = "Yukarı", Width = 70, Height = 28 };
        bUst.Click += delegate { DosyaUst(); };
        var bCek = new IkincilButon { Text = "PC'ye çek", Width = 90, Height = 28 };
        bCek.Click += delegate { DosyaCek(); };
        var bGonder = new IkincilButon { Text = "Telefona gönder", Width = 120, Height = 28 };
        bGonder.Click += delegate { DosyaGonder(); };
        var bKlasor = new IkincilButon { Text = "Yeni klasör", Width = 100, Height = 28 };
        bKlasor.Click += delegate { DosyaKlasorOlustur(); };
        var bAd = new IkincilButon { Text = "Yeniden adlandır", Width = 120, Height = 28 };
        bAd.Click += delegate { DosyaYenidenAdlandir(); };
        var bSil = new IkincilButon { Text = "Sil", Width = 60, Height = 28 };
        bSil.Click += delegate { DosyaSil(); };
        alt.Controls.Add(bUst);
        alt.Controls.Add(bCek);
        alt.Controls.Add(bGonder);
        alt.Controls.Add(bKlasor);
        alt.Controls.Add(bAd);
        alt.Controls.Add(bSil);
        yer.Controls.Add(alt, 0, 2);
    }

    string UzakAd(string yol)
    {
        if (string.IsNullOrEmpty(yol)) return "";
        int i = yol.LastIndexOf('/');
        return i >= 0 ? yol.Substring(i + 1) : yol;
    }

    string UzakUzanti(string ad)
    {
        if (string.IsNullOrEmpty(ad)) return "";
        int i = ad.LastIndexOf('.');
        return i > 0 ? ad.Substring(i + 1) : "";
    }

    int DosyaListele()
    {
        if (lvDosyalar == null) return 0;
        if (txtDosyaYol != null) txtDosyaYol.Text = dosyaYol;
        Cursor = Cursors.WaitCursor;
        try
        {
            var r = RunAdb("-s", secilen.Serial, "shell", "ls -la \"" + dosyaYol + "\"");
            lvDosyalar.BeginUpdate();
            lvDosyalar.Items.Clear();
            var ust = new ListViewItem("..");
            ust.SubItems.Add("üst");
            ust.SubItems.Add("");
            ust.SubItems.Add("");
            ust.Tag = DosyaUstYolu();
            lvDosyalar.Items.Add(ust);
            foreach (var satir in r)
            {
                if (string.IsNullOrEmpty(satir)) continue;
                string s = satir.TrimEnd();
                if (s.Length == 0 || s.StartsWith("total")) continue;
                var m = Regex.Match(s, "^(?<izin>[dl-][rwxsStT-]{9})\\s+\\d+\\s+\\S+\\s+\\S+\\s+(?<boy>\\d+)\\s+(?<tarih>\\d{4}-\\d{2}-\\d{2})\\s+(?<saat>\\d{2}:\\d{2})\\s+(?<ad>.+)$");
                string ad, tur, boy, tarih;
                bool dizin;
                if (m.Success)
                {
                    ad = m.Groups["ad"].Value;
                    dizin = m.Groups["izin"].Value.StartsWith("d") || m.Groups["izin"].Value.StartsWith("l");
                    tur = dizin ? "klasör" : UzakUzanti(ad).ToUpperInvariant();
                    if (tur.Length == 0) tur = "dosya";
                    long bb;
                    long.TryParse(m.Groups["boy"].Value, out bb);
                    boy = dizin ? "-" : (bb / 1024) + " KB";
                    tarih = m.Groups["tarih"].Value + " " + m.Groups["saat"].Value;
                }
                else
                {
                    var par = Regex.Split(s, "\\s+");
                    if (par.Length < 8) continue;
                    ad = string.Join(" ", par.Skip(7).ToArray());
                    dizin = false;
                    tur = UzakUzanti(ad).ToUpperInvariant();
                    boy = par[4];
                    tarih = par[5] + " " + par[6];
                }
                if (ad == "." || ad == "..") continue;
                var it = new ListViewItem(ad);
                it.SubItems.Add(dizin ? "klasör" : tur);
                it.SubItems.Add(boy);
                it.SubItems.Add(tarih);
                it.Tag = dosyaYol.TrimEnd('/') + "/" + ad;
                if (dizin) it.ForeColor = Tema.Vurgu;
                lvDosyalar.Items.Add(it);
            }
            lvDosyalar.EndUpdate();
            Log("Dosyalar: " + dosyaYol + " (" + (lvDosyalar.Items.Count - 1) + " öğe)");
            return lvDosyalar.Items.Count - 1;
        }
        finally { Cursor = Cursors.Default; }
    }

    // Dosya yoneticisini baslat: ilk dolu depolama yolunu sec
    void DosyaBaslat()
    {
        if (secilen == null) { DosyaListele(); return; }
        foreach (var aday in new string[] { "/sdcard", "/storage/emulated/0", "/data/media/0", "/external_sd" })
        {
            dosyaYol = aday;
            int adet = DosyaListele();
            if (adet > 0) { Log("Dosya Gezgini: " + aday + " açıldı (" + adet + " öğe)."); return; }
        }
        dosyaYol = "/";
        DosyaListele();
        Log("Dosya Gezgini: depolama boş/bağlı değil, kök dizin açıldı.");
    }

    string DosyaUstYolu()
    {
        string s = dosyaYol.TrimEnd('/');
        int i = s.LastIndexOf('/');
        if (i <= 0) return "/";
        return s.Substring(0, i);
    }

    void DosyaUst()
    {
        dosyaYol = DosyaUstYolu();
        DosyaListele();
    }

    void DosyaCiftTikla()
    {
        if (lvDosyalar.SelectedItems.Count == 0) return;
        var it = lvDosyalar.SelectedItems[0];
        string yol = it.Tag as string;
        if (yol == null) return;
        if (it.SubItems[1].Text == "klasör" || it.Text == "..") { dosyaYol = yol; DosyaListele(); }
        else Toast("Dosya: " + yol, Tema.Vurgu);
    }

    string DosyaSecili()
    {
        if (lvDosyalar.SelectedItems.Count == 0) return null;
        var it = lvDosyalar.SelectedItems[0];
        if (it.Text == "..") return null;
        return it.Tag as string;
    }

    void DosyaCek()
    {
        string yol = DosyaSecili();
        if (yol == null) { Toast("Bir dosya seçin.", Tema.Uyari); return; }
        var sfd = new SaveFileDialog { FileName = UzakAd(yol), Title = "PC'ye kaydedilecek yer" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            RunAdb("-s", secilen.Serial, "pull", yol, sfd.FileName);
            Log("PC'ye çekildi: " + sfd.FileName);
            Toast("Dosya çekildi.", Tema.Basari);
        }
        catch (Exception ex) { Toast("Çekme hatası: " + ex.Message, Tema.Hata); }
        finally { Cursor = Cursors.Default; }
    }

    void DosyaGonder()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var ofd = new OpenFileDialog { Filter = "Tüm dosyalar|*.*", Title = "Telefona gönderilecek dosya" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        RunAdb("-s", secilen.Serial, "push", ofd.FileName, dosyaYol.TrimEnd('/') + "/");
        Log("Telefona gönderildi: " + ofd.FileName + " -> " + dosyaYol);
        Toast("Dosya gönderildi.", Tema.Basari);
        DosyaListele();
    }

    void DosyaKlasorOlustur()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string ad = InputBox("Yeni klasör adı:", "Klasör oluştur", "");
        if (string.IsNullOrEmpty(ad)) return;
        RunAdb("-s", secilen.Serial, "shell", "mkdir -p \"" + dosyaYol.TrimEnd('/') + "/" + ad + "\"");
        Log("Klasör oluşturuldu: " + ad);
        DosyaListele();
    }

    void DosyaYenidenAdlandir()
    {
        string yol = DosyaSecili();
        if (yol == null) { Toast("Bir dosya seçin.", Tema.Uyari); return; }
        string ad = InputBox("Yeni ad:", "Yeniden adlandır", UzakAd(yol));
        if (string.IsNullOrEmpty(ad) || ad == UzakAd(yol)) return;
        RunAdb("-s", secilen.Serial, "shell", "mv \"" + yol + "\" \"" + dosyaYol.TrimEnd('/') + "/" + ad + "\"");
        Log("Yeniden adlandırıldı: " + ad);
        DosyaListele();
    }

    void DosyaSil()
    {
        string yol = DosyaSecili();
        if (yol == null) { Toast("Bir dosya seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Silinsin mi?\n\n" + yol, "Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "shell", "rm -rf \"" + yol + "\"");
        Log("Silindi: " + yol);
        DosyaListele();
    }

    // Dosyalar ekranina birakilan dosyalari telefona kopyala (kurmadan)
    void DosyayaBirak(string[] dosyalar)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (dosyalar == null || dosyalar.Length == 0) return;
        int ok = 0, hata = 0;
        foreach (var d in dosyalar)
        {
            try
            {
                var r = RunAdb("-s", secilen.Serial, "push", d, dosyaYol.TrimEnd('/') + "/");
                if (r.Any(x => x.IndexOf("pushed", StringComparison.OrdinalIgnoreCase) >= 0)) ok++;
                else hata++;
            }
            catch { hata++; }
        }
        Log("Dosya kopyalama (" + dosyaYol + "): " + ok + " tamam, " + hata + " hatalı.");
        Toast(ok + " dosya telefona kopyalandı.", hata == 0 ? Tema.Basari : Tema.Uyari);
        DosyaListele();
    }

    void PaketListesiniSirala()
    {
        if (lvPaketler == null) return;
        var items = lvPaketler.Items.Cast<ListViewItem>().ToList();
        Comparison<ListViewItem> kars = delegate(ListViewItem a, ListViewItem b)
        {
            var ea = a.Tag as GuiEnt;
            var eb = b.Tag as GuiEnt;
            int sonuc = 0;
            if (ea != null && eb != null)
            {
                if (siralaKolon == 0) sonuc = string.Compare(ea.Label, eb.Label, StringComparison.CurrentCultureIgnoreCase);
                else if (siralaKolon == 1) sonuc = string.Compare(ea.Grup, eb.Grup, StringComparison.CurrentCultureIgnoreCase);
                else if (siralaKolon == 2) sonuc = string.Compare(ea.Durum, eb.Durum, StringComparison.CurrentCultureIgnoreCase);
                else sonuc = Etki.Derece(Etki.Analiz(ea).Seviye).CompareTo(Etki.Derece(Etki.Analiz(eb).Seviye));
            }
            return siralaArtan ? sonuc : -sonuc;
        };
        items.Sort(kars);
        dolduruyor = true;
        lvPaketler.BeginUpdate();
        lvPaketler.Items.Clear();
        lvPaketler.Items.AddRange(items.ToArray());
        lvPaketler.EndUpdate();
        dolduruyor = false;
    }

    void PaketleriDisaAktar()
    {
        var sfd = new SaveFileDialog { Filter = "CSV|*.csv|Metin|*.txt", FileName = "paketler_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".csv" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        var sb = new StringBuilder();
        sb.AppendLine("Etiket;Paket;Grup;Durum;Hedef;Etki;Risk");
        foreach (var e in entries)
        {
            var etki = Etki.Analiz(e);
            sb.AppendLine((e.Label ?? "").Replace(";", ",") + ";" + e.PkgName + ";" + e.Grup + ";" + e.Durum + ";" + (e.Hedef ? "acik" : "kapali") + ";" + etki.Seviye + ";" + (e.Risk ?? "").Replace(";", ",").Replace("\n", " "));
        }
        File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(false));
        Toast("Dışa aktarıldı: " + Path.GetFileName(sfd.FileName), Tema.Basari);
        Log("Paket listesi dışa aktarıldı: " + sfd.FileName);
    }

    // Bir islemi arka planda calistir; UI mesaj dongusu islenmeye devam eder
    void ArkaPlanda(Action islem)
    {
        bool bitti = false;
        Exception hata = null;
        var t = new System.Threading.Thread(delegate()
        {
            try { islem(); }
            catch (Exception ex) { hata = ex; }
            bitti = true;
        });
        t.IsBackground = true;
        t.Start();
        while (!bitti)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(50);
        }
        if (hata != null) Log("HATA: " + hata.Message);
    }

    // UI donmadan kurulum: adb arka planda calisirken mesaj dongusu islenir
    bool KurArkaPlanda(string serial, string dosya, out string ozet)
    {
        string yerelOzet = "";
        bool yerelSonuc = false;
        bool bitti = false;
        var t = new System.Threading.Thread(delegate()
        {
            try { yerelSonuc = ApkDosyasiKur(serial, dosya, out yerelOzet); }
            catch (Exception ex) { yerelOzet = ex.Message; }
            bitti = true;
        });
        t.IsBackground = true;
        t.Start();
        while (!bitti)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(60);
        }
        ozet = yerelOzet;
        return yerelSonuc;
    }

    string DogrulamaDegeri(string serial)
    {
        var r = RunAdb("-s", serial, "shell", "settings get global verifier_verify_adb_installs");
        return r.Select(x => (x ?? "").Trim()).FirstOrDefault(x => x.Length > 0) ?? "null";
    }

    // Samsung FUS surum sorgusu (ag erisimi olan yerde calisir)
    void FirmwareBilgi()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string model = FabrikaModel(secilen.Serial);
        if (string.IsNullOrEmpty(model)) model = secilen.Model;
        string csc = Shell("getprop ro.csc.sales_code").Trim();
        if (csc.Length == 0) csc = Shell("getprop ro.boot.carrierid").Trim();
        if (csc.Length == 0) { Toast("CSC/bölge kodu okunamadı.", Tema.Uyari); return; }
        Log("Firmware sorgusu: " + model + " / " + csc + " ...");
        string url = "https://fota-cloud-dn.ospserver.net/firmware/" + csc + "/" + model + "/version.xml";
        string xml = HttpGetTarayici(url);
        if (string.IsNullOrEmpty(xml))
        {
            Log("Firmware bilgisi alınamadı: sunucu bu ağdan erişimi engelliyor olabilir (403). Tarayıcı seçeneğini deneyin.");
            Toast("Firmware sorgusu başarısız - tarayıcı seçeneğini deneyin.", Tema.Uyari);
            return;
        }
        string pda = Regex.Match(xml, "<pda>([^<]+)</pda>").Groups[1].Value;
        string cscS = Regex.Match(xml, "<csc>([^<]+)</csc>").Groups[1].Value;
        string phone = Regex.Match(xml, "<phone>([^<]+)</phone>").Groups[1].Value;
        string android = Regex.Match(xml, "<android[^>]*version=\"([^\"]+)\"").Groups[1].Value;
        Log("Son firmware: PDA " + (pda.Length > 0 ? pda : "-") + " · CSC " + (cscS.Length > 0 ? cscS : "-") + " · Phone " + (phone.Length > 0 ? phone : "-") + " · Android " + (android.Length > 0 ? android : "-"));
        Toast("Firmware bilgisi log'a yazıldı.", Tema.Basari);
    }

    void FirmwareSiteAc()
    {
        string model = secilen != null ? FabrikaModel(secilen.Serial) : "";
        if (string.IsNullOrEmpty(model) && secilen != null) model = secilen.Model;
        string csc = secilen != null ? Shell("getprop ro.csc.sales_code").Trim() : "";
        var f = new Form
        {
            Text = "Firmware Sitesi",
            Width = 400,
            Height = 195,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin,
            ShowIcon = false
        };
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, Padding = new Padding(12) };
        f.Controls.Add(akis);
        string[,] siteler = {
            { "samfw.com", "https://samfw.com/firmware/" + model + (csc.Length > 0 ? "/" + csc : "") },
            { "samfrew.com", "https://samfrew.com/model/" + model + "/" },
            { "sammobile.com", "https://www.sammobile.com/firmwares/" }
        };
        for (int i = 0; i < siteler.GetLength(0); i++)
        {
            string url = siteler[i, 1];
            var b = new IkincilButon { Text = siteler[i, 0] + "   -   " + url, Width = 360, Height = 32, TextAlign = ContentAlignment.MiddleLeft, Margin = new Padding(0, 4, 0, 4) };
            b.Click += delegate { try { Process.Start(url); f.Close(); } catch { } };
            akis.Controls.Add(b);
        }
        f.ShowDialog(this);
    }

    string HttpGetTarayici(string url)
    {
        try
        {
            try { System.Net.ServicePointManager.SecurityProtocol = (System.Net.SecurityProtocolType)3072; } catch { }
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 Chrome/120 Safari/537.36");
                return wc.DownloadString(url);
            }
        }
        catch { return null; }
    }

    // Cihazda root ise dogrudan, degilse su ile calistir
    string SuKomut(string cmd)
    {
        string id = Shell("id -u").Trim();
        return id == "0" ? cmd : "su -c '" + cmd + "'";
    }

    // Bolumun gercek blok yolunu bul (farkli cihazlarda by-name farkli dizinde olabilir)
    string BolumYolu(string bolum)
    {
        string[] aday = {
            "/dev/block/by-name/" + bolum,
            "/dev/block/bootdevice/by-name/" + bolum,
            "/dev/block/mapper/" + bolum
        };
        var platform = RunAdbSure(6000, "-s", secilen.Serial, "shell", "ls -d /dev/block/platform/*/by-name 2>/dev/null");
        foreach (var p in platform)
        {
            string d = (p ?? "").Trim();
            if (d.StartsWith("/dev/block/")) aday = aday.Concat(new[] { d + "/" + bolum }).ToArray();
        }
        foreach (var yol in aday)
        {
            var r = RunAdbSure(6000, "-s", secilen.Serial, "shell", "readlink -f " + yol + " 2>/dev/null");
            string t = r.FirstOrDefault(x => x.Trim().StartsWith("/dev/block/"));
            if (t != null) return t.Trim();
        }
        return "/dev/block/by-name/" + bolum;
    }

    // Bolumu PC'ye akit (adb exec-out) - cihazda ara dosya gerekmez, yuzde ekranda gosterilir
    bool BolumOku(string bolum, string hedef)
    {
        bolumIslemSuruyor = true;
        try
        {
            long beklenen;
            bolumBoyutlari.TryGetValue(bolum, out beklenen);
            string blokYolu = BolumYolu(bolum);
            var psi = new ProcessStartInfo("adb");
            // dd istatistik satirini stdout'a yazabilir; cat temiz veri verir
            psi.Arguments = "-s \"" + secilen.Serial + "\" exec-out \"" + SuKomut("cat " + blokYolu) + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            var p = Process.Start(psi);
            IlerlemeBaslat("Bölüm okunuyor: " + bolum);
            BolumDurum(bolum, "okunuyor...", Tema.Vurgu);
            using (var fs = File.Create(hedef))
            {
                var tampon = new byte[1024 * 1024];
                int n;
                long toplam = 0;
                while ((n = p.StandardOutput.BaseStream.Read(tampon, 0, tampon.Length)) > 0)
                {
                    fs.Write(tampon, 0, n);
                    toplam += n;
                    int yuzde = beklenen > 0 ? (int)(toplam * 100 / beklenen) : 0;
                    IlerlemeAyarla(yuzde, bolum + ": " + (toplam / 1024 / 1024) + " MB" + (beklenen > 0 ? " / " + (beklenen / 1024 / 1024) + " MB" : ""));
                    BolumDurum(bolum, "%" + yuzde, Tema.Vurgu);
                }
            }
            p.WaitForExit();
            return true;
        }
        catch (Exception ex) { Log("Bölüm okuma hatası: " + ex.Message); return false; }
        finally { IlerlemeBitir(); bolumIslemSuruyor = false; }
    }

    // Bolumu cihaza yaz (adb shell stdin'e akit) - yuzde ekranda gosterilir
    bool BolumYaz(string bolum, string dosya)
    {
        bolumIslemSuruyor = true;
        try
        {
            var psi = new ProcessStartInfo("adb");
            psi.Arguments = "-s \"" + secilen.Serial + "\" shell \"" + SuKomut("cat > " + BolumYolu(bolum)) + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardInput = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            var p = Process.Start(psi);
            long boy = new FileInfo(dosya).Length;
            IlerlemeBaslat("Bölüm yazılıyor: " + bolum);
            BolumDurum(bolum, "yazılıyor...", Tema.Vurgu);
            using (var fs = File.OpenRead(dosya))
            {
                var tampon = new byte[1024 * 1024];
                int n;
                long toplam = 0;
                while ((n = fs.Read(tampon, 0, tampon.Length)) > 0)
                {
                    p.StandardInput.BaseStream.Write(tampon, 0, n);
                    p.StandardInput.BaseStream.Flush();
                    toplam += n;
                    IlerlemeAyarla(boy > 0 ? (int)(toplam * 100 / boy) : 0, bolum + ": " + (toplam / 1024 / 1024) + " / " + (boy / 1024 / 1024) + " MB");
                    BolumDurum(bolum, "%" + (boy > 0 ? (int)(toplam * 100 / boy) : 0), Tema.Vurgu);
                }
            }
            p.StandardInput.Close();
            p.WaitForExit();
            bool yazildi = p.ExitCode == 0;
            if (!yazildi) return false;
            // Yazma sonrasi dogrulama: cihazdaki veriyi geri okuyup SHA256 karsilastir (salt okuma)
            IlerlemeAyarla(100, bolum + ": doğrulanıyor...");
            string yerelHash = DosyaSha256(dosya);
            string cihazHash = BolumSha256(bolum);
            if (yerelHash != null && cihazHash != null)
            {
                bool ayni = yerelHash.Equals(cihazHash, StringComparison.OrdinalIgnoreCase);
                Log("Yazma doğrulaması (" + bolum + "): " + (ayni ? "BAŞARILI (sha256 aynı)" : "BAŞARISIZ (yerel " + yerelHash + " / cihaz " + cihazHash + ")"));
                if (!ayni) MessageBox.Show("YAZMA DOĞRULAMASI BAŞARISIZ!\n\nCihazdaki veri yazılan dosyayla aynı değil.\nCihazı kapatmayın; yeniden yazmayı denemeyin, bir uzmana danışın.", "Doğrulama başarısız", MessageBoxButtons.OK, MessageBoxIcon.Stop);
                return ayni;
            }
            Log("Yazma doğrulaması yapılamadı (hash okunamadı).");
            return true;
        }
        catch (Exception ex) { Log("Bölüm yazma hatası: " + ex.Message); return false; }
        finally { IlerlemeBitir(); bolumIslemSuruyor = false; }
    }

    string DosyaSha256(string dosya)
    {
        try
        {
            using (var fs = File.OpenRead(dosya))
            using (var sha = System.Security.Cryptography.SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
        }
        catch { return null; }
    }

    string BolumSha256(string bolum)
    {
        try
        {
            var psi = new ProcessStartInfo("adb");
            psi.Arguments = "-s \"" + secilen.Serial + "\" exec-out \"" + SuKomut("cat /dev/block/by-name/" + bolum) + "\"";
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            var p = Process.Start(psi);
            using (var sha = System.Security.Cryptography.SHA256.Create())
            {
                var tampon = new byte[1024 * 1024];
                int n;
                while ((n = p.StandardOutput.BaseStream.Read(tampon, 0, tampon.Length)) > 0)
                    sha.TransformBlock(tampon, 0, n, null, 0);
                sha.TransformFinalBlock(new byte[0], 0, 0);
                p.WaitForExit();
                return BitConverter.ToString(sha.Hash).Replace("-", "").ToLowerInvariant();
            }
        }
        catch { return null; }
    }

    // Iki APK'nin imza sertifikalarini karsilastir (v1 imza: META-INF)
    void ImzaKarsilastir()
    {
        var ofd1 = new OpenFileDialog { Filter = "APK|*.apk|Tüm dosyalar|*.*", Title = "1. APK" };
        if (ofd1.ShowDialog(this) != DialogResult.OK) return;
        var ofd2 = new OpenFileDialog { Filter = "APK|*.apk|Tüm dosyalar|*.*", Title = "2. APK" };
        if (ofd2.ShowDialog(this) != DialogResult.OK) return;
        var s1 = ImzaParmakIzi(ofd1.FileName);
        var s2 = ImzaParmakIzi(ofd2.FileName);
        var sb = new StringBuilder();
        sb.AppendLine(Path.GetFileName(ofd1.FileName) + ":");
        if (s1.Count == 0) sb.AppendLine("  v1 imza bulunamadı (yalnız v2/v3 olabilir)");
        foreach (var x in s1) sb.AppendLine("  " + x);
        sb.AppendLine();
        sb.AppendLine(Path.GetFileName(ofd2.FileName) + ":");
        if (s2.Count == 0) sb.AppendLine("  v1 imza bulunamadı (yalnız v2/v3 olabilir)");
        foreach (var x in s2) sb.AppendLine("  " + x);
        sb.AppendLine();
        bool ayni = s1.Count > 0 && s2.Count > 0 && s1.OrderBy(x => x).SequenceEqual(s2.OrderBy(x => x));
        sb.AppendLine(ayni ? "SONUÇ: AYNI İMZA" : "SONUÇ: FARKLI İMZA (veya biri okunamadı)");
        MessageBox.Show(sb.ToString(), "İmza Karşılaştırma", MessageBoxButtons.OK, ayni ? MessageBoxIcon.Information : MessageBoxIcon.Warning);
        Log("İmza karşılaştırma: " + (ayni ? "aynı" : "farklı") + "  (" + Path.GetFileName(ofd1.FileName) + " / " + Path.GetFileName(ofd2.FileName) + ")");
    }

    List<string> ImzaParmakIzi(string apk)
    {
        var sonuc = new List<string>();
        try
        {
            using (var z = ZipFile.OpenRead(apk))
            {
                foreach (var e in z.Entries)
                {
                    string ad = e.FullName.ToUpperInvariant();
                    if (!ad.StartsWith("META-INF/")) continue;
                    if (!(ad.EndsWith(".RSA") || ad.EndsWith(".DSA") || ad.EndsWith(".EC"))) continue;
                    byte[] veri;
                    using (var s = e.Open())
                    using (var ms = new MemoryStream()) { s.CopyTo(ms); veri = ms.ToArray(); }
                    var cms = new System.Security.Cryptography.Pkcs.SignedCms();
                    cms.Decode(veri);
                    foreach (var cert in cms.Certificates)
                    {
                        using (var sha = System.Security.Cryptography.SHA256.Create())
                            sonuc.Add(cert.Subject + "  sha256:" + BitConverter.ToString(sha.ComputeHash(cert.RawData)).Replace("-", "").ToLowerInvariant());
                    }
                }
            }
        }
        catch (Exception ex) { sonuc.Add("HATA: " + ex.Message); }
        return sonuc;
    }

    // Kendi surumumuzu GitHub'daki son surumle karsilastir
    void KendiniGuncelleKontrol()
    {
        Cursor = Cursors.WaitCursor;
        string json = HttpGetTarayici("https://api.github.com/repos/skizilisik/gsmtuner/releases?per_page=1");
        Cursor = Cursors.Default;
        if (json == null) { Toast("Güncelleme kontrolü başarısız (ağ erişimi?).", Tema.Uyari); return; }
        string tag = System.Text.RegularExpressions.Regex.Match(json, "\"tag_name\"\\s*:\\s*\"([^\"]+)\"").Groups[1].Value;
        if (tag.Length == 0) { Toast("Henüz yayınlanmış sürüm yok - güncel.", Tema.Basari); return; }
        if (SurumKiyas("1.1", tag) < 0)
        {
            if (MessageBox.Show("Yeni sürüm var: " + tag + "\n\nTarayıcıda açılsın mı?", "Güncelleme", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
                try { Process.Start("https://github.com/skizilisik/gsmtuner/releases"); } catch { }
        }
        else Toast("Güncel sürüm: 1.1", Tema.Basari);
    }

    Timer yedekTimer;
    DateTime sonYedekHatirlatma = DateTime.MinValue;
    DateTime sonYedekTarama = DateTime.MinValue;

    // Gunluk yedek hatirlaticisi: son yedek 24 saatten eskiyse 6 saatte bir uyarir
    void YedekTimerBaslat()
    {
        yedekTimer = new Timer { Interval = 5 * 60 * 1000 };
        yedekTimer.Tick += delegate { YedekHatirlatKontrol(); };
        yedekTimer.Start();
        YedekHatirlatKontrol();
    }

    void YedekHatirlatKontrol()
    {
        string ayar;
        if (!Tema.Ayarlar.TryGetValue("yedekHatirlat", out ayar) || ayar != "1") return;
        if ((DateTime.Now - sonYedekHatirlatma).TotalHours < 6) return;
        // disk taramasini en fazla saatte bir yap (UI donmasin)
        if ((DateTime.Now - sonYedekTarama).TotalHours < 1) return;
        sonYedekTarama = DateTime.Now;
        DateTime son = DateTime.MinValue;
        try
        {
            string kok = Path.Combine(KOK, "backup");
            if (Directory.Exists(kok))
                foreach (var d in Directory.GetFiles(kok, "*", SearchOption.AllDirectories))
                {
                    var t = File.GetLastWriteTime(d);
                    if (t > son) son = t;
                }
        }
        catch { }
        if (son != DateTime.MinValue && (DateTime.Now - son).TotalHours < 24) return;
        sonYedekHatirlatma = DateTime.Now;
        Toast("Günlük yedek zamanı - Yedek Yönetimi'nden yedek alın.", Tema.Uyari);
        Log("Yedek hatırlatıcısı: son yedek " + (son == DateTime.MinValue ? "yok" : son.ToString("dd.MM.yyyy HH:mm")));
    }

    // Çözünürlük kalıcılık modülü: her açılışta wm size/density uygular
    void CozunurlukKaliciYap(string size, string dpi)
    {
        if (secilen == null) return;
        if (!RootVar()) { Toast("Kalıcı yapmak için root gerekir.", Tema.Uyari); return; }
        string gecici = Path.Combine(Path.GetTempPath(), "gsmtuner_resolution");
        try
        {
            if (Directory.Exists(gecici)) Directory.Delete(gecici, true);
            Directory.CreateDirectory(gecici);
            File.WriteAllText(Path.Combine(gecici, "module.prop"),
                "id=gsmtuner_resolution\nname=GSMTuner Resolution\nauthor=skizilisik\nversion=1.0\nversionCode=1\n" +
                "description=Ekran cozunurlugunu her acilista yeniden uygular (" + size + " @ " + dpi + " dpi).\n",
                new UTF8Encoding(false));
            string sh = "#!/system/bin/sh\nsleep 25\nwm size " + size + "\nwm density " + dpi + "\n";
            File.WriteAllText(Path.Combine(gecici, "service.sh"), sh.Replace("\r\n", "\n"), new UTF8Encoding(false));
            RunAdb("-s", secilen.Serial, "push", gecici, "/data/local/tmp/");
            RunAdb("-s", secilen.Serial, "shell", SuKomut("rm -rf /data/adb/modules/gsmtuner_resolution"));
            RunAdb("-s", secilen.Serial, "shell", SuKomut("cp -r /data/local/tmp/gsmtuner_resolution /data/adb/modules/"));
            RunAdb("-s", secilen.Serial, "shell", SuKomut("chmod 755 /data/adb/modules/gsmtuner_resolution/service.sh"));
            RunAdb("-s", secilen.Serial, "shell", SuKomut("restorecon -R /data/adb/modules/gsmtuner_resolution"));
            RunAdb("-s", secilen.Serial, "shell", "rm -rf /data/local/tmp/gsmtuner_resolution");
            var kontrol = RunAdb("-s", secilen.Serial, "shell", SuKomut("ls /data/adb/modules/gsmtuner_resolution"));
            bool kuruldu = kontrol.Any(x => !string.IsNullOrEmpty(x) && (x.Contains("module.prop") || x.Contains("service.sh")));
            Log("Çözünürlük kalıcılık modülü " + (kuruldu ? "kuruldu" : "KURULAMADI") + ": /data/adb/modules/gsmtuner_resolution (" + size + " @ " + dpi + ")");
            Toast(kuruldu ? "Kalıcı yapıldı - yeniden başlatınca otomatik uygulanır." : "Modül kurulamadı (root erişimi?).", kuruldu ? Tema.Basari : Tema.Hata);
        }
        catch (Exception ex) { Log("Kalıcılık modülü hatası: " + ex.Message); Toast("Kurulamadı (log).", Tema.Hata); }
        finally { try { Directory.Delete(gecici, true); } catch { } }
    }

    // Cihaz bağlanınca son uygulanan çözünürlüğü yeniden uygula (wm kalıcı değildir)
    void CozunurlukOtoUygula()
    {
        if (secilen == null) return;
        string oto;
        if (!Tema.Ayarlar.TryGetValue("otoCoz", out oto) || oto != "1") return;
        string kayit;
        if (!Tema.Ayarlar.TryGetValue("coz_" + secilen.Serial, out kayit) || string.IsNullOrEmpty(kayit)) return;
        var par = kayit.Split('@');
        if (par.Length != 2) return;
        string ham = Shell("wm size");
        if (ham.IndexOf("Override size: " + par[0], StringComparison.OrdinalIgnoreCase) >= 0) return;
        Invoke("wm size " + par[0]);
        Invoke("wm density " + par[1]);
        Log("Otomatik çözünürlük uygulandı: " + kayit);
        Toast("Çözünürlük yeniden uygulandı: " + kayit, Tema.Basari);
    }

    void IlerlemeBaslat(string mesaj)
    {
        if (pbBolum != null) { pbBolum.Visible = true; pbBolum.Value = 0; }
        if (lblBolumIslem != null) lblBolumIslem.Text = Tema.Baslik(mesaj);
        Application.DoEvents();
    }

    void IlerlemeAyarla(int yuzde, string mesaj)
    {
        if (yuzde < 0) yuzde = 0;
        if (yuzde > 100) yuzde = 100;
        if (pbBolum != null) pbBolum.Value = yuzde;
        if (lblBolumIslem != null) lblBolumIslem.Text = Tema.Baslik(mesaj);
        Application.DoEvents();
    }

    void IlerlemeBitir()
    {
        if (pbBolum != null) pbBolum.Visible = false;
        if (lblBolumIslem != null) lblBolumIslem.Text = "";
        Application.DoEvents();
    }

    // USB hata ayiklama rehberi
    void UsbRehberi()
    {
        MessageBox.Show(
            "Telefon bağlı ama uygulamada görünmüyorsa:\n\n" +
            "1) Ayarlar > Telefon hakkında > 'Derleme numarası'na 7 kez dokun\n" +
            "2) Geliştirici seçenekleri > USB hata ayıklama AÇIK\n" +
            "3) Xiaomi/MIUI: 'USB hata ayıklama (Güvenlik ayarları)' da AÇIK\n" +
            "4) USB modu: Dosya aktarımı (MTP)\n" +
            "5) Telefondaki 'USB hata ayıklamasına izin ver' onayını kabul et\n" +
            "6) Kabloyu/portu değiştir, uygulamada Yenile\n" +
            "7) Windows'ta Samsung/Google USB sürücüsü kurulu olmalı",
            "USB hata ayıklama rehberi", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Animasyon olcekleri: 0 = kapali, 0.5 = hizli, 1 = fabrika
    void AnimasyonAyarla(double olcek)
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string w = Shell("settings get global window_animation_scale").Trim();
        string t = Shell("settings get global transition_animation_scale").Trim();
        string a = Shell("settings get global animator_duration_scale").Trim();
        string mevcut = "window=" + w + "   transition=" + t + "   animator=" + a;
        string deger = olcek.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture);
        if (MessageBox.Show("Animasyon ölçeği " + deger + "x yapılsın mı?\n\nMevcut: " + mevcut, "Animasyon", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        try
        {
            string klasor = Path.Combine(KOK, "backup", "tweaks");
            Directory.CreateDirectory(klasor);
            string dosya = Path.Combine(klasor, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_animasyon.txt");
            File.WriteAllText(dosya,
                "GSMTuner animasyon yedeği - " + DateTime.Now + Environment.NewLine +
                mevcut + Environment.NewLine +
                "Geri almak için değerleri 'settings put global <ad> <değer>' ile yazın.",
                new UTF8Encoding(false));
            Log("Animasyon ayarları yedeklendi: " + dosya);
        }
        catch (Exception ex)
        {
            Log("Animasyon yedeği alınamadı: " + ex.Message);
            if (MessageBox.Show("Yedek alınamadı. Yine de devam edilsin mi?", "Uyarı", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        }
        var r1 = Invoke("settings put global window_animation_scale " + deger);
        var r2 = Invoke("settings put global transition_animation_scale " + deger);
        var r3 = Invoke("settings put global animator_duration_scale " + deger);
        bool hepsi = r1.Ok && r2.Ok && r3.Ok;
        Log(hepsi ? "Animasyon ölçeği: " + deger + "x" : "HATA: animasyon ayarı uygulanamadı - " + r1.Text);
        Toast(hepsi ? "Animasyon ölçeği " + deger + "x yapıldı." : "Animasyon ayarı uygulanamadı.", hepsi ? Tema.Basari : Tema.Uyari);
        if (!hepsi && MessageBox.Show("Animasyon ayarı uygulanamadı. Geliştirici seçeneklerini açayım mı?", "İzin reddedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
            AyarlarEkraniAc("anim");
    }

    // APK/APKS dosyasindan uygulama ikonunu cikar (ARSC cozumleyici ile)
    Image IkonGetir(string dosya)
    {
        Image hazir;
        if (kutuIkonOnbellek.TryGetValue(dosya, out hazir)) return hazir;
        try
        {
            string incelenecek = dosya;
            string gecici = null;
            if (dosya.EndsWith(".apks", StringComparison.OrdinalIgnoreCase))
            {
                gecici = Path.Combine(Path.GetTempPath(), "gsm_ikon_" + Guid.NewGuid().ToString("N"));
                Directory.CreateDirectory(gecici);
                using (var z = ZipFile.OpenRead(dosya))
                {
                    var e = z.Entries.Where(x => x.FullName.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
                        .OrderByDescending(x => x.FullName.EndsWith("base.apk", StringComparison.OrdinalIgnoreCase)).FirstOrDefault();
                    if (e != null)
                    {
                        string hedef = Path.Combine(gecici, "base.apk");
                        e.ExtractToFile(hedef, true);
                        incelenecek = hedef;
                    }
                }
            }
            if (incelenecek.EndsWith(".apk", StringComparison.OrdinalIgnoreCase))
            {
                var bayt = ApkAnaliz.IkonCikar(incelenecek);
                if (bayt != null && bayt.Length > 0)
                {
                    using (var ms = new MemoryStream(bayt))
                        hazir = new Bitmap(Image.FromStream(ms));
                    kutuIkonOnbellek[dosya] = hazir;
                }
            }
            if (gecici != null) { try { Directory.Delete(gecici, true); } catch { } }
        }
        catch { }
        return hazir;
    }

    // =====================================================================
    //  ROOT ARACLARI (KernelSU / Magisk / APatch / KernelSU Next surumleri)
    // =====================================================================
    void KurRootEkrani()
    {
        var p = ekranlar["rootaraclari"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Root Araçları", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        lblRootCihaz = new Label { Text = "Cihaz seçilmedi.", Font = Tema.FontKucuk, AutoSize = false, Width = 600, Height = 18, Location = new Point(14, 34), Tag = "alt", AutoEllipsis = true };
        kart.Controls.Add(lblRootCihaz);
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 250, Padding = new Padding(0, 12, 8, 0), WrapContents = false };
        var bGetir = new IkincilButon { Text = "Sürümleri getir", Width = 120, Height = 28 };
        bGetir.Click += delegate { RootSurumleriGetir(); };
        var bAc = new IkincilButon { Text = "Klasörü aç", Width = 100, Height = 28 };
        bAc.Click += delegate { try { Directory.CreateDirectory(ApkKutusuKlasoru()); Process.Start("explorer.exe", ApkKutusuKlasoru()); } catch { } };
        sag.Controls.Add(bGetir);
        sag.Controls.Add(bAc);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        var orta = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1 };
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 220));
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        orta.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.Controls.Add(orta, 0, 1);

        lvRootProjeler = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HeaderStyle = ColumnHeaderStyle.None, BorderStyle = BorderStyle.None, Font = Tema.FontGovde, Margin = new Padding(0, 0, 8, 0) };
        lvRootProjeler.Columns.Add("Proje", 205);
        lvRootProjeler.SelectedIndexChanged += delegate
        {
            if (lvRootProjeler.SelectedItems.Count == 0) return;
            seciliRootProje = (lvRootProjeler.SelectedItems[0].Tag as string) ?? "";
            RootListeDoldur();
        };
        orta.Controls.Add(lvRootProjeler, 0, 0);

        lvRoot = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvRoot.Columns.Add("Root Yöneticisi", 130);
        lvRoot.Columns.Add("Sürüm", 160);
        lvRoot.Columns.Add("Tarih", 100);
        lvRoot.Columns.Add("APK", 260);
        lvRoot.DoubleClick += delegate { RootIndir(); };
        orta.Controls.Add(lvRoot, 1, 0);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bIndir = new VurguButon { Text = "Seçileni indir", Width = 130 };
        bIndir.Click += delegate { RootIndir(); };
        alt.Controls.Add(bIndir);
        alt.Controls.Add(new Label { Text = "Not: Son sürüm her telefonun boot imajıyla uyumlu olmayabilir - listeden eski sürüm seçebilirsin.", Font = Tema.FontKucuk, AutoSize = true, Margin = new Padding(10, 8, 0, 0), Tag = "alt" });
        yer.Controls.Add(alt, 0, 2);
    }

    void RootCihazBilgi()
    {
        if (lblRootCihaz == null) return;
        if (secilen == null) { lblRootCihaz.Text = "Cihaz seçilmedi."; return; }
        var paketler = RunAdb("-s", secilen.Serial, "shell", "pm list packages");
        var eslesen = paketler.Where(x => x.Contains("kernelsu") || x.Contains("magisk") || x.Contains("apatch") || x.Contains("ksunext"))
            .Select(x => x.Replace("package:", "").Trim()).Distinct().ToList();
        kuruluRootProje = "";
        foreach (var pk in eslesen)
        {
            string pk2 = pk.ToLowerInvariant();
            if (pk2.Contains("ksunext") || pk2.Contains("kernelsu.next")) { kuruluRootProje = "KernelSU Next"; break; }
            if (pk2.Contains("magisk")) { kuruluRootProje = "Magisk"; break; }
            if (pk2.Contains("apatch")) { kuruluRootProje = "APatch"; break; }
            if (pk2.Contains("kernelsu")) kuruluRootProje = "KernelSU";
        }
        RootProjeleriDoldur();
        string metin = "Cihaz: " + secilen.Serial + "   ·   Root: " + (eslesen.Count == 0 ? (RootDurumu(secilen.Serial) ? "var (yönetici yok)" : "yok") : eslesen[0]);
        if (eslesen.Count > 0)
        {
            var d = RunAdb("-s", secilen.Serial, "shell", "dumpsys package " + eslesen[0]);
            var vm = d.Select(x => (x ?? "").Trim()).FirstOrDefault(x => x.StartsWith("versionName="));
            if (vm != null) { kuruluRootSurum = vm.Substring(vm.IndexOf('=') + 1).Trim(); metin += " " + vm.Replace("versionName=", "v"); }
        }
        else kuruluRootSurum = "";
        lblRootCihaz.Text = metin;
    }

    void RootSurumleriGetir()
    {
        if (lvRoot == null) return;
        if (secilen != null) RootCihazBilgi(); // root yoneticisi tespiti guncel olsun
        Cursor = Cursors.WaitCursor;
        rootSurumler = new List<RootSurum>();
        try
        {
            for (int i = 0; i < rootProjeler.GetLength(0); i++)
            {
                string proje = rootProjeler[i, 0];
                string depo = rootProjeler[i, 1];
                string json = HttpGetTarayici("https://api.github.com/repos/" + depo + "/releases?per_page=15");
                if (json == null) { Log("Sürümler alınamadı: " + depo); continue; }
                List<Dictionary<string, object>> liste;
                try
                {
                    var ser = new JavaScriptSerializer();
                    ser.MaxJsonLength = int.MaxValue; // uzun release notlari 2 MB sinirini asabiliyor
                    liste = ser.Deserialize<List<Dictionary<string, object>>>(json);
                }
                catch (Exception ex) { Log("Sürüm listesi okunamadı: " + depo + " - " + ex.Message); continue; }
                foreach (var rel in liste)
                {
                    object v;
                    string etiket = rel.TryGetValue("tag_name", out v) && v != null ? v.ToString() : "?";
                    DateTime tarih = DateTime.MinValue;
                    if (rel.TryGetValue("published_at", out v) && v != null) DateTime.TryParse(v.ToString(), out tarih);
                    IEnumerable assets = rel.TryGetValue("assets", out v) ? v as IEnumerable : null;
                    if (assets == null) continue;
                    foreach (var a in assets)
                    {
                        var aa = a as Dictionary<string, object>;
                        if (aa == null) continue;
                        object nm, du;
                        if (!aa.TryGetValue("name", out nm) || !aa.TryGetValue("browser_download_url", out du) || nm == null || du == null) continue;
                        string ad = nm.ToString();
                        if (!ad.EndsWith(".apk", StringComparison.OrdinalIgnoreCase)) continue;
                        if (ad.IndexOf("debug", StringComparison.OrdinalIgnoreCase) >= 0) continue;
                        rootSurumler.Add(new RootSurum { Proje = proje, Depo = depo, Etiket = etiket, Tarih = tarih, ApkAd = ad, ApkUrl = du.ToString() });
                        break;
                    }
                }
            }
        }
        finally { Cursor = Cursors.Default; }
        rootSurumler = rootSurumler.OrderBy(x => x.Proje).ThenByDescending(x => x.Tarih).ToList();
        RootProjeleriDoldur();
        RootListeDoldur();
        Log("Root sürümleri: " + rootSurumler.Count + " kayıt listelendi.");
    }

    void RootProjeleriDoldur()
    {
        if (lvRootProjeler == null) return;
        string oncekiSecim = seciliRootProje;
        lvRootProjeler.BeginUpdate();
        lvRootProjeler.Items.Clear();
        var tumu = new ListViewItem("Tümü (" + rootSurumler.Count + ")");
        tumu.Tag = "";
        lvRootProjeler.Items.Add(tumu);
        foreach (var grup in rootSurumler.GroupBy(x => x.Proje).OrderBy(x => x.Key))
        {
            bool yuklu = grup.Key == kuruluRootProje;
            var it = new ListViewItem((yuklu ? "● " : "") + grup.Key + " (" + grup.Count() + ")");
            it.Tag = grup.Key;
            if (yuklu) it.ForeColor = Tema.Basari;
            lvRootProjeler.Items.Add(it);
        }
        seciliRootProje = "";
        int hedef = 0;
        for (int i = 0; i < lvRootProjeler.Items.Count; i++)
            if (oncekiSecim.Length > 0 && (lvRootProjeler.Items[i].Tag as string) == oncekiSecim) { hedef = i; break; }
        if (lvRootProjeler.Items.Count > 0) lvRootProjeler.Items[hedef].Selected = true;
        lvRootProjeler.EndUpdate();
    }

    void RootListeDoldur()
    {
        if (lvRoot == null) return;
        lvRoot.BeginUpdate();
        lvRoot.Items.Clear();
        foreach (var r in rootSurumler)
        {
            if (seciliRootProje.Length > 0 && r.Proje != seciliRootProje) continue;
            var it = new ListViewItem(r.Proje);
            it.SubItems.Add(r.Etiket);
            it.SubItems.Add(r.Tarih > DateTime.MinValue ? r.Tarih.ToString("dd.MM.yyyy") : "-");
            it.SubItems.Add(r.ApkAd);
            it.Tag = r;
            if (r.Proje == kuruluRootProje) it.ForeColor = Tema.Basari;
            if (r.Proje == kuruluRootProje && kuruluRootSurum.Length > 0 && SurumKiyas(r.Etiket, kuruluRootSurum) == 0)
            {
                it.Font = new Font(lvRoot.Font, FontStyle.Bold);
                it.BackColor = Tema.Karistir(Tema.Yuzey, Tema.Basari, 0.18);
                it.SubItems[1].Text = r.Etiket + "   (yüklü)";
            }
            lvRoot.Items.Add(it);
        }
        lvRoot.EndUpdate();
    }

    void RootIndir()
    {
        if (lvRoot == null || lvRoot.SelectedItems.Count == 0) { Toast("Listeden bir sürüm seçin.", Tema.Uyari); return; }
        var r = lvRoot.SelectedItems[0].Tag as RootSurum;
        if (r == null) return;
        string klasor = ApkKutusuKlasoru();
        Directory.CreateDirectory(klasor);
        string hedef = Path.Combine(klasor, r.ApkAd);
        if (File.Exists(hedef) && MessageBox.Show("Zaten var:\n" + hedef + "\n\nÜzerine indirilsin mi?", "İndir", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "GSMTuner");
                wc.DownloadFile(r.ApkUrl, hedef);
            }
            Log("İndirildi: " + hedef);
            Toast("İndirildi: " + r.ApkAd, Tema.Basari);
        }
        catch (Exception ex) { Toast("İndirme hatası: " + ex.Message, Tema.Hata); Log("İndirme hatası: " + ex.Message); }
        finally { Cursor = Cursors.Default; }
    }

    // =====================================================================
    //  YEDEK YONETIMI
    // =====================================================================
    void KurYedekEkrani()
    {
        var p = ekranlar["yedekler"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Yedek Yönetimi", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        lblYedekOzet = new Label { Text = "Henüz taranmadı.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 36), Tag = "alt" };
        kart.Controls.Add(lblYedekOzet);
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 250, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Yenile", Width = 80, Height = 28 };
        bYenile.Click += delegate { YedekleriTara(); };
        var bAc = new IkincilButon { Text = "Klasörü aç", Width = 100, Height = 28 };
        bAc.Click += delegate { try { string k = Path.Combine(KOK, "backup"); Directory.CreateDirectory(k); Process.Start("explorer.exe", k); } catch { } };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bAc);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        lvYedekler = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvYedekler.Columns.Add("Tür", 110);
        lvYedekler.Columns.Add("Dosya", 280);
        lvYedekler.Columns.Add("Boyut", 90);
        lvYedekler.Columns.Add("Tarih", 120);
        lvYedekler.Columns.Add("Doğrulama", 220);
        yer.Controls.Add(lvYedekler, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bDogrula = new IkincilButon { Text = "Doğrula", Width = 90, Height = 28 };
        bDogrula.Click += delegate { YedekDogrula(false); };
        var bTumDogrula = new IkincilButon { Text = "Tümünü doğrula", Width = 120, Height = 28 };
        bTumDogrula.Click += delegate { YedekDogrula(true); };
        var bGeri = new IkincilButon { Text = "Geri yükle", Width = 100, Height = 28 };
        bGeri.Click += delegate { YedekGeriYukle(); };
        var bSil = new IkincilButon { Text = "Sil", Width = 60, Height = 28 };
        bSil.Click += delegate { YedekSil(); };
        alt.Controls.Add(bDogrula);
        alt.Controls.Add(bTumDogrula);
        alt.Controls.Add(bGeri);
        alt.Controls.Add(bSil);
        yer.Controls.Add(alt, 0, 2);
    }

    void YedekleriTara()
    {
        if (lvYedekler == null) return;
        string kok = Path.Combine(KOK, "backup");
        lvYedekler.BeginUpdate();
        lvYedekler.Items.Clear();
        long toplam = 0;
        if (Directory.Exists(kok))
        {
            foreach (var d in Directory.GetFiles(kok, "*", SearchOption.AllDirectories).OrderByDescending(x => File.GetLastWriteTime(x)))
            {
                var fi = new FileInfo(d);
                toplam += fi.Length;
                var it = new ListViewItem(YedekTuru(d));
                it.SubItems.Add(fi.Name);
                it.SubItems.Add((fi.Length / 1024.0 / 1024.0).ToString("0.0") + " MB");
                it.SubItems.Add(fi.LastWriteTime.ToString("dd.MM.yyyy HH:mm"));
                it.SubItems.Add("-");
                it.Tag = d;
                lvYedekler.Items.Add(it);
            }
        }
        lvYedekler.EndUpdate();
        if (lblYedekOzet != null) lblYedekOzet.Text = lvYedekler.Items.Count + " dosya   ·   " + (toplam / 1024.0 / 1024.0).ToString("0.0") + " MB";
        Log("Yedekler: " + lvYedekler.Items.Count + " dosya tarandı.");
    }

    string YedekTuru(string yol)
    {
        string y = yol.ToLowerInvariant();
        string ext = Path.GetExtension(y);
        if (ext == ".apks") return "APK arşivi";
        if (ext == ".apk") return "APK";
        if (ext == ".enc") return "Veri (şifreli)";
        if (ext == ".tgz" || ext == ".gz") return "Veri";
        if (ext == ".img") return y.Contains("\\recovery\\") ? "Recovery" : "Bölüm";
        if (ext == ".txt" || ext == ".json") return "Bilgi/Ayar";
        return "Diğer";
    }

    void YedekDogrula(bool tumu)
    {
        var hedefler = tumu ? lvYedekler.Items.Cast<ListViewItem>().ToList() : lvYedekler.SelectedItems.Cast<ListViewItem>().ToList();
        if (hedefler.Count == 0) { Toast("Listeden dosya seçin.", Tema.Uyari); return; }
        int ok = 0, hata = 0;
        Cursor = Cursors.WaitCursor;
        foreach (var it in hedefler)
        {
            string hash;
            string sonuc = YedekDogrulaDosya(it.Tag as string, out hash);
            it.SubItems[4].Text = sonuc;
            it.ForeColor = sonuc.StartsWith("OK") ? Tema.Basari : Tema.Hata;
            if (sonuc.StartsWith("OK")) ok++; else hata++;
            Application.DoEvents();
        }
        Cursor = Cursors.Default;
        Toast(ok + " doğrulandı, " + hata + " hatalı.", hata == 0 ? Tema.Basari : Tema.Uyari);
    }

    string YedekDogrulaDosya(string yol, out string hash)
    {
        hash = "-";
        try
        {
            var fi = new FileInfo(yol);
            if (!fi.Exists || fi.Length == 0) return "HATA: boş/yok";
            string ext = Path.GetExtension(yol).ToLowerInvariant();
            if (ext == ".apks" || ext == ".apk")
            {
                using (var z = System.IO.Compression.ZipFile.OpenRead(yol)) { int n = z.Entries.Count; }
            }
            else if (ext == ".tgz" || ext == ".gz")
            {
                using (var fs = File.OpenRead(yol))
                {
                    var b = new byte[2];
                    fs.Read(b, 0, 2);
                    if (b[0] != 0x1F || b[1] != 0x8B) return "HATA: gzip değil";
                }
            }
            else if (ext == ".enc")
            {
                if (!YedekSifre.SifreliMi(yol)) return "HATA: başlık yok";
            }
            else if (ext == ".img")
            {
                if (fi.Length < 1024 * 1024) return "HATA: çok küçük";
            }
            hash = DosyaSha256(yol);
            return "OK  sha256:" + hash.Substring(0, Math.Min(12, hash.Length));
        }
        catch (Exception ex) { return "HATA: " + ex.Message; }
    }

    void YedekSil()
    {
        if (lvYedekler.SelectedItems.Count == 0) { Toast("Listeden dosya seçin.", Tema.Uyari); return; }
        var secililer = lvYedekler.SelectedItems.Cast<ListViewItem>().ToList();
        if (MessageBox.Show(secililer.Count + " dosya kalıcı olarak silinecek. Emin misiniz?", "Sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        int n = 0;
        foreach (var it in secililer)
        {
            try { File.Delete(it.Tag as string); lvYedekler.Items.Remove(it); n++; }
            catch (Exception ex) { Log("Silinemedi: " + ex.Message); }
        }
        Toast(n + " dosya silindi.", Tema.Basari);
    }

    void YedekGeriYukle()
    {
        if (lvYedekler.SelectedItems.Count == 0) { Toast("Bir yedek seçin.", Tema.Uyari); return; }
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        string yol = lvYedekler.SelectedItems[0].Tag as string;
        string ext = Path.GetExtension(yol).ToLowerInvariant();
        if (ext == ".apks") ApksGeriYukleDosya(yol, false, null);
        else if (ext == ".tgz" || ext == ".enc")
        {
            string veriKlasor = Path.GetDirectoryName(yol);
            string pkg = Path.GetFileName(Path.GetDirectoryName(veriKlasor));
            if (string.IsNullOrEmpty(pkg)) { Toast("Paket adı belirlenemedi.", Tema.Hata); return; }
            if (MessageBox.Show(pkg + " uygulamasına veri geri yüklensin mi?", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            VeriYedeginiGeriYukle(pkg, yol);
        }
        else if (ext == ".img") Toast("Bölüm görselleri Bölümler ekranından geri yüklenir.", Tema.Uyari);
        else Toast("Bu dosya türü doğrudan geri yüklenemez.", Tema.Uyari);
    }

    // =====================================================================
    //  ISLEM GECMISI + HIZLI TEMIZLIK
    // =====================================================================
    string IslemDosyasi() { return Path.Combine(KOK, "operation_history.json"); }

    List<IslemKaydi> IslemleriOku()
    {
        try
        {
            string yol = IslemDosyasi();
            if (File.Exists(yol))
            {
                var l = new JavaScriptSerializer().Deserialize<List<IslemKaydi>>(File.ReadAllText(yol, Encoding.UTF8));
                if (l != null) return l;
            }
        }
        catch { }
        return new List<IslemKaydi>();
    }

    void IslemKaydet(IslemKaydi k)
    {
        var l = IslemleriOku();
        l.Insert(0, k);
        if (l.Count > 200) l = l.Take(200).ToList();
        try { File.WriteAllText(IslemDosyasi(), new JavaScriptSerializer().Serialize(l), new UTF8Encoding(false)); } catch { }
        IslemListele();
    }

    void KurIslemEkrani()
    {
        var p = ekranlar["islemler"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "İşlem Geçmişi", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        kart.Controls.Add(new Label { Text = "Telefonda yapılan değişiklikler, karşılaştırma ve geri alma.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 36), Tag = "alt" });
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 200, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Yenile", Width = 80, Height = 28 };
        bYenile.Click += delegate { IslemListele(); };
        var bDosya = new IkincilButon { Text = "Dosyayı aç", Width = 90, Height = 28 };
        bDosya.Click += delegate { try { if (File.Exists(IslemDosyasi())) Process.Start("notepad.exe", IslemDosyasi()); else Toast("Kayıt dosyası yok.", Tema.Uyari); } catch { } };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bDosya);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        lvIslemler = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvIslemler.Columns.Add("Zaman", 140);
        lvIslemler.Columns.Add("Cihaz", 150);
        lvIslemler.Columns.Add("Başlık", 150);
        lvIslemler.Columns.Add("Durum", 320);
        yer.Controls.Add(lvIslemler, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bGeri = new VurguButon { Text = "Geri al", Width = 100, Height = 28 };
        bGeri.Click += delegate { IslemGeriAl(); };
        var bKarsi = new IkincilButon { Text = "Telefonla karşılaştır", Width = 150, Height = 28 };
        bKarsi.Click += delegate { IslemKarsilastir(); };
        alt.Controls.Add(bGeri);
        alt.Controls.Add(bKarsi);
        yer.Controls.Add(alt, 0, 2);
    }

    void IslemListele()
    {
        if (lvIslemler == null) return;
        lvIslemler.BeginUpdate();
        lvIslemler.Items.Clear();
        foreach (var k in IslemleriOku())
        {
            var it = new ListViewItem(k.Zaman ?? "-");
            it.SubItems.Add(k.Cihaz ?? "-");
            it.SubItems.Add(k.Baslik ?? "-");
            it.SubItems.Add(k.Durum ?? "-");
            it.Tag = k;
            if ((k.Durum ?? "").Contains("GERİ ALINDI")) it.ForeColor = Tema.AltMetin;
            lvIslemler.Items.Add(it);
        }
        lvIslemler.EndUpdate();
    }

    IslemKaydi SeciliIslem()
    {
        if (lvIslemler == null || lvIslemler.SelectedItems.Count == 0) { Toast("Listeden bir kayıt seçin.", Tema.Uyari); return null; }
        return lvIslemler.SelectedItems[0].Tag as IslemKaydi;
    }

    Dictionary<string, string> Ayristir(string s)
    {
        var d = new Dictionary<string, string>();
        if (string.IsNullOrEmpty(s)) return d;
        foreach (var p in s.Split(';'))
        {
            int i = p.IndexOf('=');
            if (i <= 0) continue;
            d[p.Substring(0, i)] = p.Substring(i + 1);
        }
        return d;
    }

    // Tek onayla: reklam paketlerini kapat + DNS engelleme + animasyon hizlandirma
    void HizliTemizlik()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var props = TumProplar();
        if (Prop(props, "ro.twrp.version").Length > 0) { Toast("Normal sistem gerekli (recovery modunda çalışmaz).", Tema.Hata); return; }

        var reklamlar = entries.Where(x => x.Grup == "reklam" && x.On).ToList();
        string dnsMod = Shell("settings get global private_dns_mode").Trim();
        string dnsHost = Shell("settings get global private_dns_specifier").Trim();
        string a1 = Shell("settings get global window_animation_scale").Trim();
        string a2 = Shell("settings get global transition_animation_scale").Trim();
        string a3 = Shell("settings get global animator_duration_scale").Trim();

        if (!HizliTemizlikOnizle(dnsMod, dnsHost, a1, a2, a3, reklamlar.Count)) return;

        Yedekle("hizli_temizlik");
        try
        {
            string klasor = Path.Combine(KOK, "backup", "tweaks");
            Directory.CreateDirectory(klasor);
            File.WriteAllText(Path.Combine(klasor, DateTime.Now.ToString("yyyyMMdd_HHmmss") + "_hizli_temizlik.txt"),
                "window=" + a1 + Environment.NewLine + "transition=" + a2 + Environment.NewLine + "animator=" + a3 + Environment.NewLine +
                "dns_mode=" + dnsMod + Environment.NewLine + "dns_host=" + dnsHost, new UTF8Encoding(false));
        }
        catch { }

        int paketOk = 0, paketHata = 0;
        foreach (var e in reklamlar)
        {
            var r = Invoke("pm disable-user --user 0 " + e.PkgName);
            if (r.Ok) { paketOk++; e.On = false; e.Hedef = false; e.Durum = "kapalı"; }
            else paketHata++;
        }
        var rD1 = Invoke("settings put global private_dns_mode hostname");
        var rD2 = Invoke("settings put global private_dns_specifier dns.adguard.com");
        var rA1 = Invoke("settings put global window_animation_scale 0.5");
        var rA2 = Invoke("settings put global transition_animation_scale 0.5");
        var rA3 = Invoke("settings put global animator_duration_scale 0.5");
        bool dnsOk = rD1.Ok && rD2.Ok;
        bool animOk = rA1.Ok && rA2.Ok && rA3.Ok;

        IslemKaydet(new IslemKaydi
        {
            Zaman = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Cihaz = secilen.Serial,
            Baslik = "Hızlı Temizlik",
            Tur = "hizli_temizlik",
            Onceki = "paketler=" + string.Join(",", reklamlar.Select(x => x.PkgName).ToArray()) +
                     ";dns_mode=" + dnsMod + ";dns_host=" + dnsHost + ";anim1=" + a1 + ";anim2=" + a2 + ";anim3=" + a3,
            Sonraki = "dns_mode=" + (dnsOk ? "hostname" : dnsMod) + ";dns_host=" + (dnsOk ? "dns.adguard.com" : dnsHost) +
                      ";anim1=" + (animOk ? "0.5" : a1) + ";anim2=" + (animOk ? "0.5" : a2) + ";anim3=" + (animOk ? "0.5" : a3),
            Durum = "Paket " + paketOk + " kapalı, " + paketHata + " hatalı; DNS " + (dnsOk ? "açık" : "UYGULANAMADI") + "; animasyon " + (animOk ? "0.5x" : "UYGULANAMADI")
        });
        PaketleriDoldur();
        Toast("Hızlı Temizlik: " + paketOk + " paket kapalı · DNS " + (dnsOk ? "açık" : "uygulanamadı") + " · animasyon " + (animOk ? "0.5x" : "uygulanamadı"),
            dnsOk && animOk ? Tema.Basari : Tema.Uyari);
        if (!dnsOk || !animOk)
        {
            if (MessageBox.Show("Bazı ayarlar yazılamadı (cihaz izni). Telefondaki ilgili ayar ekranı açılsın mı?", "İzin reddedildi", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) == DialogResult.Yes)
                AyarlarEkraniAc(!dnsOk ? "dns" : "anim");
        }
        HizliBildirimiGuncelle();
    }

    // Hizli Temizlik onizlemesi: mevcut ayarlar vs uygulanacak ayarlar (normal etiket duzeni)
    bool HizliTemizlikOnizle(string dnsMod, string dnsHost, string a1, string a2, string a3, int reklam)
    {
        string mevcutDns = (dnsMod.Length > 0 ? dnsMod : "-") + (dnsHost.Length > 0 ? " / " + dnsHost : "");
        var f = new Form
        {
            Text = "Hızlı Temizlik - Önizleme",
            Width = 640,
            Height = 330,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 7, Padding = new Padding(16, 12, 16, 4) };
        yer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 30));
        yer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38));
        yer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32));
        for (int i = 0; i < 6; i++) yer.RowStyles.Add(new RowStyle(SizeType.Absolute, i == 0 ? 32 : 27));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

        Action<int, string, string, string, bool> satir = delegate(int r, string a, string b, string c, bool bas)
        {
            Font font = bas ? Tema.FontAltBaslik : Tema.FontKucuk;
            var l1 = new Label { Text = a, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = font, ForeColor = bas ? Tema.Vurgu : Tema.Metin };
            var l2 = new Label { Text = b, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = font, ForeColor = bas ? Tema.Vurgu : Tema.AltMetin };
            var l3 = new Label { Text = c, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = font, ForeColor = bas ? Tema.Vurgu : Tema.Basari };
            yer.Controls.Add(l1, 0, r);
            yer.Controls.Add(l2, 1, r);
            yer.Controls.Add(l3, 2, r);
        };

        satir(0, "AYAR", "ŞU AN", "UYGULANACAK", true);
        satir(1, "DNS", mevcutDns, "hostname / dns.adguard.com", false);
        satir(2, "Animasyon (pencere)", a1.Length > 0 ? a1 : "-", "0.5", false);
        satir(3, "Animasyon (geçiş)", a2.Length > 0 ? a2 : "-", "0.5", false);
        satir(4, "Animasyon (süre)", a3.Length > 0 ? a3 : "-", "0.5", false);
        satir(5, "Reklam paketleri", reklam + " açık", "kapatılacak", false);

        var not = new Label { Text = "Her adım öncesi yedek alınır; İşlem Geçmişi'nden geri alınabilir.", Dock = DockStyle.Fill, Font = Tema.FontKucuk, ForeColor = Tema.AltMetin, Padding = new Padding(0, 12, 0, 0) };
        yer.Controls.Add(not, 0, 6);
        yer.SetColumnSpan(not, 3);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 54, FlowDirection = FlowDirection.RightToLeft, Padding = new Padding(0, 10, 16, 0) };
        var ok = new VurguButon { Text = "Uygula", Width = 100, Height = 32, DialogResult = DialogResult.OK };
        var ipt = new IkincilButon { Text = "İptal", Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(ok);
        alt.Controls.Add(ipt);

        f.Controls.Add(yer);
        f.Controls.Add(alt);
        f.AcceptButton = ok;
        f.CancelButton = ipt;
        return f.ShowDialog(this) == DialogResult.OK;
    }

    // Son Hizli Temizlik geri alinabilir mi? Bildirim seridini guncelle
    void HizliBildirimiGuncelle()
    {
        if (hizliBildirim == null) return;
        var l = IslemleriOku();
        hizliSonKayit = l.FirstOrDefault(x => x.Tur == "hizli_temizlik");
        bool geriAlindi = false;
        if (hizliSonKayit != null)
            foreach (var x in l)
            {
                if (x == hizliSonKayit) break;
                if (x.Tur == "geri_alma") { geriAlindi = true; break; }
            }
        if (hizliSonKayit == null || geriAlindi)
        {
            hizliBildirim.Visible = false;
            return;
        }
        lblHizliBildirim.Text = "Son Hızlı Temizlik: " + hizliSonKayit.Zaman + "   ·   geri alınabilir.";
        hizliBildirim.Visible = true;
    }

    void IslemGeriAl()
    {
        var k = SeciliIslem();
        if (k != null) IslemGeriAl(k);
    }

    void IslemGeriAl(IslemKaydi k)
    {
        if (k == null) return;
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (k.Tur != "hizli_temizlik") { Toast("Bu kayıt geri alınamaz.", Tema.Uyari); return; }
        if ((k.Durum ?? "").Contains("GERİ ALINDI")) { Toast("Bu kayıt zaten geri alınmış.", Tema.Uyari); return; }
        if (MessageBox.Show("Bu işlem geri alınsın mı?\n\n" + k.Baslik + "  (" + k.Zaman + ")\n\nPaketler yeniden açılacak, DNS ve animasyon eski haline dönecek.", "Geri al", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;

        var d = Ayristir(k.Onceki);
        int paket = 0;
        string pk;
        if (d.TryGetValue("paketler", out pk) && pk.Length > 0)
            foreach (var p in pk.Split(','))
            {
                if (p.Length == 0) continue;
                Invoke("pm enable " + p);
                paket++;
            }
        string v;
        if (d.TryGetValue("dns_mode", out v)) { if (v.Length == 0 || v == "null") Invoke("settings delete global private_dns_mode"); else Invoke("settings put global private_dns_mode " + v); }
        if (d.TryGetValue("dns_host", out v)) { if (v.Length == 0 || v == "null") Invoke("settings delete global private_dns_specifier"); else Invoke("settings put global private_dns_specifier " + v); }
        if (d.TryGetValue("anim1", out v) && v.Length > 0) Invoke("settings put global window_animation_scale " + v);
        if (d.TryGetValue("anim2", out v) && v.Length > 0) Invoke("settings put global transition_animation_scale " + v);
        if (d.TryGetValue("anim3", out v) && v.Length > 0) Invoke("settings put global animator_duration_scale " + v);

        IslemKaydet(new IslemKaydi
        {
            Zaman = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"),
            Cihaz = secilen.Serial,
            Baslik = "Geri alma: Hızlı Temizlik",
            Tur = "geri_alma",
            Onceki = k.Sonraki,
            Sonraki = k.Onceki,
            Durum = "GERİ ALINDI - " + paket + " paket açıldı, DNS/animasyon eski değerine döndü"
        });
        Toast("Geri alındı: " + paket + " paket açıldı.", Tema.Basari);
        PaketleriYukle();
        HizliBildirimiGuncelle();
    }

    // Kayıttaki durumla telefonun şu anki durumunu karşılaştır
    void IslemKarsilastir()
    {
        var k = SeciliIslem();
        if (k == null) return;
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        var d = Ayristir(k.Sonraki);
        var sb = new StringBuilder();
        sb.AppendLine("Kayıt: " + k.Zaman + "  -  " + k.Baslik);
        string dnsMod = Shell("settings get global private_dns_mode").Trim();
        string dnsHost = Shell("settings get global private_dns_specifier").Trim();
        string a1 = Shell("settings get global window_animation_scale").Trim();
        sb.AppendLine("Kayıtlı son durum: DNS=" + (d.ContainsKey("dns_host") ? d["dns_host"] : "-") + "  animasyon=" + (d.ContainsKey("anim1") ? d["anim1"] : "-"));
        sb.AppendLine("Şu anki durum  : DNS=" + dnsMod + "/" + dnsHost + "  animasyon=" + a1);
        sb.AppendLine();
        int fark = 0;
        string beklenen;
        if (d.TryGetValue("dns_host", out beklenen) && beklenen != dnsHost) { sb.AppendLine("FARK: DNS host  " + beklenen + " -> " + dnsHost); fark++; }
        if (d.TryGetValue("anim1", out beklenen) && beklenen != a1) { sb.AppendLine("FARK: animasyon  " + beklenen + " -> " + a1); fark++; }
        string pk;
        if (d.TryGetValue("paketler", out pk) && pk.Length > 0)
        {
            var devreDisi = RunAdb("-s", secilen.Serial, "shell", "pm list packages -d")
                .Select(x => (x ?? "").Replace("package:", "").Trim()).ToList();
            foreach (var p in pk.Split(','))
            {
                if (p.Length == 0) continue;
                if (!devreDisi.Contains(p)) { sb.AppendLine("FARK: " + p + " artık ETKİN (kapalı değil)"); fark++; }
            }
        }
        if (fark == 0) sb.AppendLine("Değişiklik yok - kayıttaki durumla aynı.");
        else sb.AppendLine(fark + " fark bulundu.");
        MessageBox.Show(sb.ToString(), "Karşılaştırma", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Log("İşlem karşılaştırma: " + k.Baslik + " - " + fark + " fark.");
    }

    // ---------------- jadx: APK -> Java kaynak ----------------
    string JadxJar()
    {
        string kok = Path.Combine(KOK, "apks", "jadx");
        if (!Directory.Exists(kok)) return null;
        return Directory.GetFiles(kok, "jadx-*-all.jar", SearchOption.AllDirectories).FirstOrDefault();
    }

    void JadxDekompile()
    {
        if (duzenlenenApk.Length == 0 || !File.Exists(duzenlenenApk)) { Toast("Önce APK seçin.", Tema.Uyari); return; }
        string jar = JadxJar();
        if (jar == null) { Toast("jadx bulunamadı (apks\\jadx).", Tema.Hata); return; }
        if (!KomutVar("java")) { Toast("Java bulunamadı.", Tema.Hata); return; }
        string hedef = Path.Combine(Path.GetDirectoryName(duzenlenenApk), Path.GetFileNameWithoutExtension(duzenlenenApk) + "_jadx");
        if (Directory.Exists(hedef))
        {
            if (MessageBox.Show("Klasör zaten var:\n" + hedef + "\n\nÜzerine yazılsın mı?", "jadx", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
            try { Directory.Delete(hedef, true); } catch (Exception ex) { Toast("Klasör silinemedi: " + ex.Message, Tema.Hata); return; }
        }
        Cursor = Cursors.WaitCursor;
        string cikti;
        bool ok = AracCalistir("java", "-jar \"" + jar + "\" -d \"" + hedef + "\" \"" + duzenlenenApk + "\"", out cikti);
        Cursor = Cursors.Default;
        Log("jadx dekompile: " + (ok ? "tamam" : "HATA") + " -> " + hedef);
        if (cikti.Length > 0) Log(cikti.Length > 800 ? cikti.Substring(0, 800) : cikti);
        if (ok) { Toast("Dekompile edildi.", Tema.Basari); try { Process.Start("explorer.exe", hedef); } catch { } }
        else Toast("jadx başarısız (log'a bakın).", Tema.Hata);
    }

    // ---------------- boot editor (boot.img / payload.bin) ----------------
    string JdkBul()
    {
        string jh = Environment.GetEnvironmentVariable("JAVA_HOME");
        if (!string.IsNullOrEmpty(jh) && Directory.Exists(jh)) return jh;
        string pf = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Eclipse Adoptium");
        if (Directory.Exists(pf))
        {
            var jdk = Directory.GetDirectories(pf, "jdk*").OrderByDescending(x => x).FirstOrDefault();
            if (jdk != null) return jdk;
        }
        return null;
    }

    string BootEditorKlasoru()
    {
        string k = Path.Combine(KOK, "apks", "booteditor");
        if (!Directory.Exists(k)) return null;
        return Directory.GetDirectories(k, "boot_editor*", SearchOption.TopDirectoryOnly).FirstOrDefault();
    }

    bool BootEditorGorev(string gorev, string girdiDosya, string etiket)
    {
        string proje = BootEditorKlasoru();
        if (proje == null) { Toast("Boot editor bulunamadı (apks\\booteditor).", Tema.Hata); return false; }
        string jdk = JdkBul();
        if (jdk == null) { MessageBox.Show("JDK bulunamadı. Java JDK kurun (gradle derlemesi için).", "Hata", MessageBoxButtons.OK, MessageBoxIcon.Error); return false; }
        try
        {
            if (girdiDosya != null)
            {
                string ad = Path.GetFileName(girdiDosya).ToLowerInvariant();
                string hedef = Path.Combine(proje, ad.Contains("payload") ? "payload.bin" : "boot.img");
                File.Copy(girdiDosya, hedef, true);
            }
            var psi = new ProcessStartInfo("cmd.exe", "/c \"\"" + Path.Combine(proje, "gradlew.bat") + "\" " + gorev + "\"");
            psi.WorkingDirectory = proje;
            psi.UseShellExecute = false;
            psi.CreateNoWindow = true;
            psi.RedirectStandardOutput = true;
            psi.RedirectStandardError = true;
            psi.EnvironmentVariables["JAVA_HOME"] = jdk;
            psi.EnvironmentVariables["Path"] = Path.Combine(jdk, "bin") + ";" + Environment.GetEnvironmentVariable("Path");
            var p = Process.Start(psi);
            string o = p.StandardOutput.ReadToEnd();
            string e = p.StandardError.ReadToEnd();
            p.WaitForExit();
            string cikti = (o + "\n" + e).Trim();
            Log(etiket + " (boot editor): " + (cikti.Length > 800 ? cikti.Substring(cikti.Length - 800) : cikti));
            if (gorev == "pack")
            {
                string yeni = Path.Combine(proje, "boot.img");
                if (File.Exists(yeni))
                {
                    var sfd = new SaveFileDialog { FileName = "boot_yeni.img", Filter = "IMG|*.img" };
                    if (sfd.ShowDialog(this) == DialogResult.OK)
                    {
                        File.Copy(yeni, sfd.FileName, true);
                        Toast(etiket + " tamam: " + sfd.FileName, Tema.Basari);
                        return true;
                    }
                }
                Toast(etiket + " başarısız (log).", Tema.Hata);
                return false;
            }
            string ciktiKlasor = Path.Combine(proje, "build", "unzip_boot");
            if (Directory.Exists(ciktiKlasor))
            {
                Toast(etiket + " tamam.", Tema.Basari);
                try { Process.Start("explorer.exe", ciktiKlasor); } catch { }
                return true;
            }
            Toast(etiket + " başarısız (log).", Tema.Hata);
        }
        catch (Exception ex) { Log(etiket + " hatası: " + ex.Message); Toast(etiket + " hatası.", Tema.Hata); }
        return false;
    }

    void BootImajIncele()
    {
        var ofd = new OpenFileDialog { Filter = "Boot/Recovery imaj|*.img|Tüm dosyalar|*.*", Title = "boot/recovery imajı seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        Cursor = Cursors.WaitCursor;
        try { BootEditorGorev("unpack", ofd.FileName, "Boot imajı"); }
        finally { Cursor = Cursors.Default; }
    }

    void BootImajPaketle()
    {
        Cursor = Cursors.WaitCursor;
        try { BootEditorGorev("pack", null, "Boot paketleme"); }
        finally { Cursor = Cursors.Default; }
    }

    void PayloadCikar()
    {
        var ofd = new OpenFileDialog { Filter = "payload.bin|payload.bin;*.bin|Tüm dosyalar|*.*", Title = "payload.bin seçin (OTA)" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        Cursor = Cursors.WaitCursor;
        try { BootEditorGorev("unpack", ofd.FileName, "Payload"); }
        finally { Cursor = Cursors.Default; }
    }

    // Uygulamayi dondur / coz (pm suspend - veri korunur)
    void SeciliDondur(bool dondur)
    {
        if (lvPaketler == null || lvPaketler.SelectedItems.Count == 0) { Toast("Bir paket seçin.", Tema.Uyari); return; }
        var e = lvPaketler.SelectedItems[0].Tag as GuiEnt;
        if (e == null) return;
        if (MessageBox.Show((dondur ? "Dondurulsun mu: " : "Çözülsün mü: ") + e.PkgName + "\n\n(Dondurulan uygulama arka planda çalışmaz, verisi korunur)", "Onay", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Yedekle(dondur ? "dondur" : "coz");
        var r = Invoke("pm " + (dondur ? "suspend" : "unsuspend") + " --user 0 " + e.PkgName);
        Log(r.Ok ? e.Label + (dondur ? " donduruldu." : " çözüldü.") : "HATA: " + r.Text);
    }

    // Calisma zamani izinlerini goruntule / ver-kaldir (pm grant/revoke)
    void IzinleriYonet()
    {
        if (lvPaketler == null || lvPaketler.SelectedItems.Count == 0) { Toast("Bir paket seçin.", Tema.Uyari); return; }
        var e = lvPaketler.SelectedItems[0].Tag as GuiEnt;
        if (e == null) return;
        var d = RunAdb("-s", secilen.Serial, "shell", "dumpsys package " + e.PkgName);
        var izinler = new Dictionary<string, bool>();
        foreach (var s in d)
        {
            var m = Regex.Match(s ?? "", "^\\s*(android\\.permission\\.[A-Z_0-9]+): granted=(true|false)");
            if (m.Success) izinler[m.Groups[1].Value] = m.Groups[2].Value == "true";
        }
        if (izinler.Count == 0) { Toast("Değiştirilebilir izin bulunamadı.", Tema.Uyari); return; }
        var f = new Form
        {
            Text = "İzinler - " + e.Label,
            Width = 700,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, CheckBoxes = true, FullRowSelect = true, BorderStyle = BorderStyle.None, BackColor = Tema.Yuzey, ForeColor = Tema.Metin, Font = Tema.FontKucuk };
        lv.Columns.Add("İzin", 520);
        lv.Columns.Add("Durum", 120);
        foreach (var kv in izinler.OrderBy(x => x.Key))
        {
            var it = new ListViewItem(kv.Key);
            it.SubItems.Add(kv.Value ? "verildi" : "verilmedi");
            it.Checked = kv.Value;
            it.Tag = kv.Key;
            lv.Items.Add(it);
        }
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 46, Padding = new Padding(8) };
        var ok = new VurguButon { Text = "Uygula", Width = 100, Height = 30 };
        var kapat = new IkincilButon { Text = "Kapat", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
        ok.Click += delegate
        {
            int n = 0, hata = 0;
            foreach (ListViewItem it in lv.Items)
            {
                string izin = it.Tag as string;
                bool vardi;
                if (!izinler.TryGetValue(izin, out vardi) || it.Checked == vardi) continue;
                var r = Invoke("pm " + (it.Checked ? "grant" : "revoke") + " " + e.PkgName + " " + izin);
                if (r.Ok) n++;
                else { hata++; Log("İzin hatası: " + izin + " - " + r.Text); }
            }
            Log(n + " izin değiştirildi (" + e.PkgName + "), " + hata + " hatalı.");
            Toast(n + " izin güncellendi.", hata == 0 ? Tema.Basari : Tema.Uyari);
            f.Close();
        };
        alt.Controls.Add(ok);
        alt.Controls.Add(kapat);
        f.Controls.Add(lv);
        f.Controls.Add(alt);
        f.CancelButton = kapat;
        f.ShowDialog(this);
    }
}

