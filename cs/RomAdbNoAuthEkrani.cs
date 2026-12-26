// SPDX-License-Identifier: GPL-3.0-only
// ROM Zip - ADB No-Auth ekrani (AddAdbNoAuth aracinin native karsiligi)
// Orijinal zip'e dokunmadan <ad>_ADB-noauth.zip uretir; cihaza yazmaz.

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Globalization;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

partial class MainForm
{
    ListView lvRomFix;
    TextBox txtRomFixBilgi;
    Label lblRomFixDurum, lblRomFixAlt;
    ProgressBar pbRomFix;
    CheckBox cbRomFixTus, cbRomFixTam, cbRomFixUzerine, cbRomFixKlasorAc;
    Button btnRomFixBaslat, btnRomFixIptal, btnRomFixEkle, btnRomFixKaldir, btnRomFixTemizle, btnRomFixKlasor;
    ToolTip romFixIpucu;
    volatile bool romFixCalisiyor;
    volatile bool romFixIptal;
    string romFixSonCikti = "";
    string romFixAsamaMetni = "";

    const string RomFixIntro =
        "ROM zip ekleyin (sürükleyip bırakabilirsiniz).\r\n" +
        "\r\n" +
        "Yöntem (Star7ROM ADB-noauth ile aynı):\r\n" +
        " • /system/build.prop çıkarılır; ro.adb.secure=0,\r\n" +
        "   ro.debuggable=1, ro.force.debuggable=1 yapılır.\r\n" +
        " • scripts/build.prop + scripts/adb_patch.sh zip'e eklenir.\r\n" +
        " • updater-script içine 4 satırlık ADB bloğu eklenir\r\n" +
        "   (bayt uzunluğu korunur).\r\n" +
        " • Orijinal zip'e dokunulmaz; çıktı: <ad>_ADB-noauth.zip\r\n" +
        "\r\n" +
        "Desteklenen system imajları:\r\n" +
        " • system(_N).new.dat.br + transfer.list\r\n" +
        " • system(_N).new.dat + transfer.list\r\n" +
        " • system.img / system.img.ext4\r\n" +
        "\r\n" +
        "Bu ekran telefona yazmaz/flashlamaz; yalnızca PC'de zip üretir.\r\n" +
        "Üretilen zip'i TWRP'den ROM gibi kurabilirsiniz.";

    // =====================================================================
    //  ROM ZIP - ADB NO-AUTH EKRANI
    // =====================================================================
    void KurRomAdbFixEkrani()
    {
        var p = ekranlar["romadbfix"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 48));
        p.Controls.Add(yer);

        // ---- ust kart ----
        var ust = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var ustYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        ustYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustYer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 300));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        var ustSol = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(14, 4, 6, 3), Margin = new Padding(0) };
        ustSol.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ustSol.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        ustSol.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        ustSol.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        ustSol.Controls.Add(new Label
        {
            Text = "ROM Zip - ADB No-Auth", Font = Tema.FontAltBaslik, Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0)
        }, 0, 0);
        ustSol.Controls.Add(new Label
        {
            Text = "ROM zip'in system/build.prop dosyasını düzenler: ro.adb.secure=0 · ro.debuggable=1 · ro.force.debuggable=1 (TWRP kurulumunda ADB yetki istemi olmadan bağlanır)",
            Font = Tema.FontKucuk, Dock = DockStyle.Fill, Tag = "alt", TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0)
        }, 0, 1);
        ustSol.Controls.Add(new Label
        {
            Text = "Orijinal zip'e dokunulmaz · çıktı: <ad>_ADB-noauth.zip (aynı klasöre) · işlem sırasında geçici olarak system imajı kadar disk alanı gerekir",
            Font = Tema.FontKucuk, Dock = DockStyle.Fill, Tag = "alt", TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0)
        }, 0, 2);
        var ustSag = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 12, 6, 0), WrapContents = false };
        btnRomFixEkle = new IkincilButon { Text = "ROM Zip Ekle...", Width = 134, Height = 30 };
        btnRomFixEkle.Click += delegate { RomFixDosyaEkleDialog(); };
        btnRomFixTemizle = new IkincilButon { Text = "Listeyi temizle", Width = 122, Height = 30 };
        btnRomFixTemizle.Click += delegate { RomFixListeyiTemizle(); };
        ustSag.Controls.Add(btnRomFixEkle);
        ustSag.Controls.Add(btnRomFixTemizle);
        ustYer.Controls.Add(ustSol, 0, 0);
        ustYer.Controls.Add(ustSag, 1, 0);
        ust.Controls.Add(ustYer);
        yer.Controls.Add(ust, 0, 0);

        // ---- liste + bilgi ----
        var orta = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 58));
        orta.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 42));
        orta.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.Controls.Add(orta, 0, 1);

        var listeKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 8, 8), BackColor = Tema.Yuzey, Padding = new Padding(8) };
        lvRomFix = new ListView
        {
            Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, HideSelection = false,
            BorderStyle = BorderStyle.None, Font = Tema.FontGovde, MultiSelect = false
        };
        lvRomFix.Columns.Add("Dosya", 196);
        lvRomFix.Columns.Add("Boyut", 68);
        lvRomFix.Columns.Add("Durum", 68);
        lvRomFix.Columns.Add("Çıktı", 150);
        lvRomFix.AllowDrop = true;
        lvRomFix.DragEnter += delegate(object s, DragEventArgs de) { if (de.Data.GetDataPresent(DataFormats.FileDrop)) de.Effect = DragDropEffects.Copy; };
        lvRomFix.DragDrop += delegate(object s, DragEventArgs de)
        {
            var d = de.Data.GetData(DataFormats.FileDrop) as string[];
            if (d != null) RomFixDosyaEkle(d);
        };
        lvRomFix.SelectedIndexChanged += delegate { RomFixBilgiGuncelle(); };
        lvRomFix.DoubleClick += delegate { RomFixKlasorAc(); };
        lvRomFix.KeyDown += delegate(object s, KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Delete) { e.SuppressKeyPress = true; RomFixSeciliKaldir(); }
        };
        var lvMenu = new ContextMenuStrip();
        lvMenu.Items.Add(new ToolStripMenuItem("Klasörü aç", null, delegate { RomFixKlasorAc(); }));
        lvMenu.Items.Add(new ToolStripMenuItem("Yeniden analiz et", null, delegate { RomFixBilgiGuncelle(); }));
        lvMenu.Items.Add(new ToolStripMenuItem("Seçileni kaldır", null, delegate { RomFixSeciliKaldir(); }));
        lvRomFix.ContextMenuStrip = lvMenu;
        listeKart.Controls.Add(lvRomFix);
        orta.Controls.Add(listeKart, 0, 0);

        var bilgiKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey, Padding = new Padding(10) };
        txtRomFixBilgi = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical,
            Font = new Font("Consolas", 8.5f), BorderStyle = BorderStyle.None, WordWrap = true, Text = RomFixIntro
        };
        bilgiKart.Controls.Add(txtRomFixBilgi);
        orta.Controls.Add(bilgiKart, 1, 0);

        // ---- secenek + ilerleme karti ----
        var secKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var secYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3, Padding = new Padding(8, 4, 8, 2), Margin = new Padding(0) };
        secYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        secYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        secYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 26));
        secYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 20));
        secKart.Controls.Add(secYer);
        var secAkis = new FlowLayoutPanel { Dock = DockStyle.Fill, WrapContents = false, Margin = new Padding(0) };
        cbRomFixTus = new CheckBox { Text = "Tuş istemini kaldır", AutoSize = true, Checked = true, Margin = new Padding(4, 6, 18, 0) };
        cbRomFixTam = new CheckBox { Text = "Tam doğrulama", AutoSize = true, Checked = true, Margin = new Padding(4, 6, 18, 0) };
        cbRomFixUzerine = new CheckBox { Text = "Hedef varsa üzerine yaz", AutoSize = true, Checked = false, Margin = new Padding(4, 6, 18, 0) };
        cbRomFixKlasorAc = new CheckBox { Text = "Bitince klasörü aç", AutoSize = true, Checked = true, Margin = new Padding(4, 6, 18, 0) };
        romFixIpucu = new ToolTip();
        romFixIpucu.AutoPopDelay = 15000;
        romFixIpucu.InitialDelay = 350;
        romFixIpucu.ReshowDelay = 100;
        romFixIpucu.SetToolTip(cbRomFixTus, "updater-script içindeki getevent / KEY_VOLUMEUP bekleyen ve \"Press Volume UP\" gibi tuş isteyen satırları kaldırır (DevandroidROM, EternityROM vb.). Kapalıysa dokunmatik kurulumda tuş bekleyen ROM'larda kurulum takılabilir.");
        romFixIpucu.SetToolTip(cbRomFixTam, "Açık: üretilen zip'in tüm girişleri baştan sona okunup CRC'si doğrulanır (yavaş, güvenli). Kapalı: yalnızca eklenen/yamalanan girişler ve .new.dat başlıkları okunur (hızlı).");
        romFixIpucu.SetToolTip(cbRomFixUzerine, "Hedef <ad>_ADB-noauth.zip zaten varsa üzerine yazar. Kapalıysa var olan çıktılar atlanır; orijinal ROM zip'e her zaman dokunulmaz.");
        romFixIpucu.SetToolTip(cbRomFixKlasorAc, "Başarılı işlemden sonra çıktı zip'inin bulunduğu klasörü Explorer'da açar.");
        secAkis.Controls.Add(cbRomFixTus);
        secAkis.Controls.Add(cbRomFixTam);
        secAkis.Controls.Add(cbRomFixUzerine);
        secAkis.Controls.Add(cbRomFixKlasorAc);
        secYer.Controls.Add(secAkis, 0, 0);
        var ilerlemeYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Margin = new Padding(0) };
        ilerlemeYer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 290));
        ilerlemeYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        ilerlemeYer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        pbRomFix = new ProgressBar { Dock = DockStyle.Fill, Margin = new Padding(2, 6, 12, 4), Minimum = 0, Maximum = 100, Value = 0 };
        lblRomFixDurum = new Label { Text = "İşlem yok · hazır", Font = Tema.FontGovde, Dock = DockStyle.Fill, AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(0) };
        ilerlemeYer.Controls.Add(pbRomFix, 0, 0);
        ilerlemeYer.Controls.Add(lblRomFixDurum, 1, 0);
        secYer.Controls.Add(ilerlemeYer, 0, 1);
        lblRomFixAlt = new Label { Text = "Sıra: build.prop çıkar → zip kopyala → updater-script + payload yamala → doğrula → <ad>_ADB-noauth.zip yaz", Font = Tema.FontKucuk, Dock = DockStyle.Fill, AutoSize = false, Tag = "alt", TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Margin = new Padding(2, 0, 0, 0) };
        secYer.Controls.Add(lblRomFixAlt, 0, 2);
        yer.Controls.Add(secKart, 0, 2);

        // ---- alt butonlar ----
        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 6, 0, 0), WrapContents = false };
        btnRomFixBaslat = new VurguButon { Text = "Başlat", Width = 140, Height = 34 };
        btnRomFixBaslat.Click += delegate { RomFixBaslat(); };
        btnRomFixIptal = new IkincilButon { Text = "İptal", Width = 84, Height = 32, Enabled = false };
        btnRomFixIptal.Click += delegate { RomFixIptalEt(); };
        btnRomFixKaldir = new IkincilButon { Text = "Seçileni kaldır", Width = 116, Height = 32 };
        btnRomFixKaldir.Click += delegate { RomFixSeciliKaldir(); };
        btnRomFixKlasor = new IkincilButon { Text = "Klasörü aç", Width = 100, Height = 32 };
        btnRomFixKlasor.Click += delegate { RomFixKlasorAc(); };
        alt.Controls.Add(btnRomFixBaslat);
        alt.Controls.Add(btnRomFixIptal);
        alt.Controls.Add(btnRomFixKaldir);
        alt.Controls.Add(btnRomFixKlasor);
        var ipucu = new Label
        {
            Text = "Orijinal dosyalara dokunulmaz · iptal edilirse geçici dosyalar silinir",
            Font = Tema.FontKucuk, AutoSize = true, Margin = new Padding(14, 10, 0, 0), Tag = "alt"
        };
        alt.Controls.Add(ipucu);
        yer.Controls.Add(alt, 0, 3);

        FormClosing += delegate { romFixIptal = true; };
    }

    static string RomFixGb(long bayt)
    {
        if (bayt >= 1000000000L) return (bayt / 1000000000.0).ToString("0.00", CultureInfo.CurrentCulture) + " GB";
        if (bayt >= 1000000L) return (bayt / 1000000.0).ToString("0.0", CultureInfo.CurrentCulture) + " MB";
        if (bayt >= 1000L) return (bayt / 1024.0).ToString("0.0", CultureInfo.CurrentCulture) + " KB";
        return bayt.ToString(CultureInfo.CurrentCulture) + " B";
    }

    void RomFixUi(Action a)
    {
        if (IsDisposed || Disposing) return;
        try
        {
            if (IsHandleCreated && InvokeRequired) BeginInvoke(a);
            else a();
        }
        catch (ObjectDisposedException) { }
        catch (InvalidOperationException) { }
    }

    void RomFixDosyaEkleDialog()
    {
        if (romFixCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        string bas = "";
        try
        {
            string v;
            if (Tema.Ayarlar.TryGetValue("romAdbKlasor", out v) && Directory.Exists(v)) bas = v;
        }
        catch { }
        var ofd = new OpenFileDialog
        {
            Filter = "ROM / ZIP dosyaları|*.zip|Tüm dosyalar|*.*",
            Title = "ADB no-auth uygulanacak ROM zip dosyalarını seçin",
            Multiselect = true
        };
        if (bas.Length > 0) ofd.InitialDirectory = bas;
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        try
        {
            string klasor = Path.GetDirectoryName(Path.GetFullPath(ofd.FileNames[0]));
            if (!string.IsNullOrEmpty(klasor))
            {
                Tema.Ayarlar["romAdbKlasor"] = klasor;
                Tema.AyarlariKaydet(KOK);
            }
        }
        catch { }
        RomFixDosyaEkle(ofd.FileNames);
    }

    bool RomFixListedeVar(string tam)
    {
        foreach (ListViewItem it in lvRomFix.Items)
        {
            string v = it.Tag as string;
            if (v != null && string.Equals(v, tam, StringComparison.OrdinalIgnoreCase)) return true;
        }
        return false;
    }

    void RomFixDosyaEkle(string[] dosyalar)
    {
        if (lvRomFix == null || dosyalar == null || dosyalar.Length == 0) return;
        if (romFixCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        int eklenen = 0, atlanan = 0, zipDegil = 0, yok = 0;
        ListViewItem ilkYeni = null;
        lvRomFix.BeginUpdate();
        try
        {
            foreach (var ham in dosyalar)
            {
                string tam;
                try { tam = Path.GetFullPath(ham); } catch { yok++; continue; }
                if (Directory.Exists(tam))
                {
                    string[] icindekiler = null;
                    try { icindekiler = Directory.GetFiles(tam, "*.zip", SearchOption.TopDirectoryOnly); } catch { }
                    if (icindekiler != null && icindekiler.Length > 0) { RomFixDosyaEkle(icindekiler); continue; }
                    zipDegil++;
                    continue;
                }
                if (!File.Exists(tam)) { yok++; continue; }
                if (!string.Equals(Path.GetExtension(tam), ".zip", StringComparison.OrdinalIgnoreCase)) { zipDegil++; continue; }
                if (RomFixListedeVar(tam)) { atlanan++; continue; }

                long boyut = 0;
                try { boyut = new FileInfo(tam).Length; } catch { }
                var it = new ListViewItem(Path.GetFileName(tam));
                it.SubItems.Add(RomFixGb(boyut));
                it.SubItems.Add("Bekliyor");
                string cikti = "";
                try { cikti = AdbNoAuthSabitler.CiktiYolu(tam); } catch { }
                string ciktiAd = cikti.Length > 0 ? Path.GetFileName(cikti) : "";
                bool varMi = cikti.Length > 0 && File.Exists(cikti);
                it.SubItems.Add(ciktiAd + (varMi ? "  (var)" : ""));
                it.Tag = tam;
                it.ForeColor = Tema.Metin;
                lvRomFix.Items.Add(it);
                eklenen++;
                if (ilkYeni == null) ilkYeni = it;
            }
        }
        finally { lvRomFix.EndUpdate(); }

        if (ilkYeni != null)
        {
            try { ilkYeni.Selected = true; ilkYeni.EnsureVisible(); } catch { }
        }
        else RomFixBilgiGuncelle();

        var not = new List<string>();
        if (eklenen > 0) not.Add(eklenen + " zip eklendi");
        if (atlanan > 0) not.Add(atlanan + " zaten listede");
        if (zipDegil > 0) not.Add(zipDegil + " zip değil");
        if (yok > 0) not.Add(yok + " bulunamadı");
        if (not.Count > 0)
        {
            string mesaj = string.Join(", ", not.ToArray());
            Log("[ROM ADB] " + mesaj + ".");
            Toast(mesaj, eklenen > 0 ? Tema.Basari : Tema.Uyari);
        }
    }

    void RomFixSeciliKaldir()
    {
        if (lvRomFix == null) return;
        if (romFixCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        if (lvRomFix.SelectedItems.Count == 0) { Toast("Kaldırmak için listeden bir zip seçin.", Tema.Uyari); return; }
        int idx = lvRomFix.SelectedIndices[0];
        lvRomFix.Items.RemoveAt(idx);
        if (lvRomFix.Items.Count > 0)
        {
            int yeni = Math.Min(idx, lvRomFix.Items.Count - 1);
            lvRomFix.Items[yeni].Selected = true;
        }
        else RomFixBilgiGuncelle();
    }

    void RomFixListeyiTemizle()
    {
        if (lvRomFix == null) return;
        if (romFixCalisiyor) { Toast("İşlem sürüyor; önce bitmesini bekleyin.", Tema.Uyari); return; }
        if (lvRomFix.Items.Count == 0) return;
        lvRomFix.Items.Clear();
        if (pbRomFix != null) pbRomFix.Value = 0;
        if (lblRomFixDurum != null) lblRomFixDurum.Text = "İşlem yok · hazır";
        RomFixBilgiGuncelle();
    }

    void RomFixBilgiGuncelle()
    {
        if (txtRomFixBilgi == null) return;
        if (lvRomFix == null || lvRomFix.SelectedItems.Count == 0)
        {
            txtRomFixBilgi.Text = RomFixIntro;
            return;
        }
        string yol = lvRomFix.SelectedItems[0].Tag as string;
        if (string.IsNullOrEmpty(yol)) return;
        AdbNoAuthAnaliz a = AdbNoAuthPatcher.Analiz(yol);
        var sb = new StringBuilder();
        sb.AppendLine("Dosya  : " + Path.GetFileName(yol));
        sb.AppendLine("Klasör : " + Path.GetDirectoryName(yol));
        sb.AppendLine("Boyut  : " + RomFixGb(a.KaynakBoyut));
        if (a.Cikti.Length > 0)
        {
            if (a.CiktiVar) sb.AppendLine("Çıktı  : VAR (" + RomFixGb(a.CiktiBoyut) + ") → " + Path.GetFileName(a.Cikti));
            else sb.AppendLine("Çıktı  : henüz yok → " + Path.GetFileName(a.Cikti));
        }
        if (a.ZatenYamali)
        {
            sb.AppendLine("Durum  : ZATEN YAMALI — atlanır");
            sb.AppendLine("         " + a.Hata);
        }
        else if (!a.Uygun)
        {
            sb.AppendLine("Durum  : UYGUN DEĞİL");
            sb.AppendLine("         " + a.Hata);
        }
        else
        {
            sb.AppendLine("System : " + (a.Duzen == "sdat" ? "sdat (new.dat)" : "ham imaj (ext4)") + " · geçici ~" + RomFixGb(a.TahminiHam));
            foreach (var parca in a.Parcalar) sb.AppendLine("         " + parca);
            sb.AppendLine("Updater: " + string.Join(", ", a.Updaterlar.ToArray()));
            if (a.TusIstemiSatir > 0) sb.AppendLine("Tuş    : " + a.TusIstemiSatir + " istem satırı bulundu (kaldırılabilir)");
            else sb.AppendLine("Tuş    : istem satırı yok");
            sb.AppendLine("Brotli : " + a.Brotli);
            if (a.BosAlan > 0)
            {
                long gerekli = Math.Max(a.TahminiHam, a.KaynakBoyut) + 512L * 1024 * 1024;
                sb.AppendLine("Disk   : boş " + RomFixGb(a.BosAlan) + " · gerekli ~" + RomFixGb(gerekli) + (a.BosAlan < gerekli ? " [YETERSİZ]" : " [yeterli]"));
            }
            sb.AppendLine("Durum  : HAZIR — Başlat'a basın");
        }
        txtRomFixBilgi.Text = sb.ToString();
    }

    void RomFixKlasorAc()
    {
        string hedef = null;
        if (lvRomFix != null && lvRomFix.SelectedItems.Count > 0)
        {
            string yol = lvRomFix.SelectedItems[0].Tag as string;
            if (!string.IsNullOrEmpty(yol))
            {
                string cikti = "";
                try { cikti = AdbNoAuthSabitler.CiktiYolu(yol); } catch { }
                if (cikti.Length > 0 && File.Exists(cikti)) { hedef = cikti; }
                else if (File.Exists(yol)) hedef = yol;
                else if (Directory.Exists(Path.GetDirectoryName(yol))) hedef = Path.GetDirectoryName(yol);
            }
        }
        if (hedef == null && !string.IsNullOrEmpty(romFixSonCikti) && File.Exists(romFixSonCikti)) hedef = romFixSonCikti;
        if (hedef == null) { Toast("Önce listeden bir ROM zip seçin.", Tema.Uyari); return; }
        try
        {
            if (File.Exists(hedef)) Process.Start("explorer.exe", "/select,\"" + hedef + "\"");
            else Process.Start("explorer.exe", "\"" + hedef + "\"");
        }
        catch (Exception ex) { Toast("Klasör açılamadı: " + ex.Message, Tema.Hata); }
    }

    void RomFixSatirDurum(ListViewItem it, string durum, Color renk)
    {
        if (it == null || it.SubItems.Count < 3) return;
        it.SubItems[2].Text = durum;
        it.ForeColor = renk;
        it.SubItems[3].Text = "";
        string yol = it.Tag as string;
        if (!string.IsNullOrEmpty(yol))
        {
            try
            {
                string cikti = AdbNoAuthSabitler.CiktiYolu(yol);
                it.SubItems[3].Text = Path.GetFileName(cikti) + (File.Exists(cikti) ? "  (var)" : "");
            }
            catch { }
        }
    }

    void RomFixIlerlemeGuncelle(double oran, string metin)
    {
        if (pbRomFix != null)
        {
            int v = (int)Math.Round(oran * 100.0);
            if (v < 0) v = 0;
            if (v > 100) v = 100;
            try { pbRomFix.Value = v; } catch { }
        }
        if (!string.IsNullOrEmpty(metin))
        {
            string m = metin.StartsWith("[") ? metin : Tema.Baslik(metin);
            romFixAsamaMetni = m;
        }
        if (lblRomFixDurum != null && romFixAsamaMetni.Length > 0)
        {
            string t = "%" + ((int)Math.Round(oran * 100.0)).ToString(CultureInfo.InvariantCulture) + " · " + romFixAsamaMetni;
            lblRomFixDurum.Text = t.Length > 150 ? t.Substring(0, 150) + "..." : t;
        }
    }

    void RomFixAsamaGuncelle(string s)
    {
        if (string.IsNullOrEmpty(s) || s.StartsWith("  ")) return;
        string m = Tema.Baslik(s);
        romFixAsamaMetni = m;
        if (lblRomFixDurum != null)
        {
            string t = "%" + ((int)pbRomFix.Value).ToString(CultureInfo.InvariantCulture) + " · " + m;
            lblRomFixDurum.Text = t.Length > 150 ? t.Substring(0, 150) + "..." : t;
        }
    }

    void RomFixBaslat()
    {
        if (romFixCalisiyor || lvRomFix == null) return;
        var dosyalar = new List<string>();
        foreach (ListViewItem it in lvRomFix.Items)
        {
            string yol = it.Tag as string;
            if (!string.IsNullOrEmpty(yol)) dosyalar.Add(yol);
        }
        if (dosyalar.Count == 0)
        {
            Toast("Önce ROM zip ekleyin.", Tema.Uyari);
            return;
        }
        bool tus = cbRomFixTus.Checked, tam = cbRomFixTam.Checked, uzerine = cbRomFixUzerine.Checked;
        // hedefi zaten olanlari basta bildir (uzerine yaz kapaliysa atlanacak)
        int mevcut = 0;
        if (!uzerine)
        {
            foreach (var d in dosyalar)
            {
                try { if (File.Exists(AdbNoAuthSabitler.CiktiYolu(d))) mevcut++; } catch { }
            }
        }

        romFixIptal = false;
        romFixCalisiyor = true;
        romFixSonCikti = "";
        romFixAsamaMetni = "";
        btnRomFixBaslat.Enabled = false;
        btnRomFixEkle.Enabled = false;
        btnRomFixTemizle.Enabled = false;
        btnRomFixKaldir.Enabled = false;
        btnRomFixIptal.Enabled = true;
        cbRomFixTus.Enabled = false;
        cbRomFixTam.Enabled = false;
        cbRomFixUzerine.Enabled = false;
        cbRomFixKlasorAc.Enabled = false;
        pbRomFix.Value = 0;
        lblRomFixDurum.Text = "Başlıyor...";
        foreach (ListViewItem it in lvRomFix.Items) RomFixSatirDurum(it, "Bekliyor", Tema.Metin);

        Log("[ROM ADB] Başlatıldı: " + dosyalar.Count + " zip · tuş istemi " + (tus ? "kaldırılacak" : "korunacak")
            + " · " + (tam ? "tam doğrulama" : "hızlı doğrulama") + (uzerine ? " · üzerine yaz" : " · var olan çıktılar atlanır"));
        if (mevcut > 0) Log("[ROM ADB] " + mevcut + " zip için çıktı zaten var; üzerine yaz kapalı olduğundan atlanacak.");

        var th = new Thread(delegate()
        {
            try
            {
                List<AdbNoAuthSonuc> sonuclar = AdbNoAuthPatcher.TopluIsle(
                    dosyalar, uzerine, tam, tus,
                    delegate(string s) { RomFixUi(delegate { Log(s); RomFixAsamaGuncelle(s); }); },
                    delegate(double f, string t) { RomFixUi(delegate { RomFixIlerlemeGuncelle(f, t); }); },
                    delegate() { return romFixIptal; });
                RomFixUi(delegate { RomFixBitti(sonuclar, dosyalar, uzerine); });
            }
            catch (Exception ex)
            {
                RomFixUi(delegate
                {
                    Log("[HATA] ROM ADB beklenmeyen hata: " + ex.Message);
                    RomFixBitti(null, dosyalar, uzerine);
                });
            }
        });
        th.IsBackground = true;
        th.Name = "GSMTuner-RomAdbNoAuth";
        th.Start();
    }

    void RomFixIptalEt()
    {
        if (!romFixCalisiyor) return;
        romFixIptal = true;
        btnRomFixIptal.Enabled = false;
        lblRomFixDurum.Text = "İptal ediliyor — geçerli adım bitince duracak...";
        Log("[ROM ADB] İptal istendi.");
    }

    void RomFixBitti(List<AdbNoAuthSonuc> sonuclar, List<string> dosyalar, bool uzerine)
    {
        bool iptalIstendi = romFixIptal;
        romFixCalisiyor = false;
        romFixIptal = false;
        btnRomFixBaslat.Enabled = true;
        btnRomFixEkle.Enabled = true;
        btnRomFixTemizle.Enabled = true;
        btnRomFixKaldir.Enabled = true;
        btnRomFixIptal.Enabled = false;
        cbRomFixTus.Enabled = true;
        cbRomFixTam.Enabled = true;
        cbRomFixUzerine.Enabled = true;
        cbRomFixKlasorAc.Enabled = true;

        int ok = 0, hata = 0, atlandi = 0, iptal = 0;
        string ilkCikti = "";
        if (sonuclar != null)
        {
            foreach (var s in sonuclar)
            {
                ListViewItem it = null;
                foreach (ListViewItem aday in lvRomFix.Items)
                {
                    string v = aday.Tag as string;
                    if (v != null && string.Equals(v, s.Kaynak, StringComparison.OrdinalIgnoreCase)) { it = aday; break; }
                }
                if (s.Durum == "ok")
                {
                    ok++;
                    if (ilkCikti.Length == 0) ilkCikti = s.Detay;
                    RomFixSatirDurum(it, "Tamam", Tema.Basari);
                    if (it != null) it.ToolTipText = "Çıktı: " + s.Detay;
                }
                else if (s.Durum == "error")
                {
                    hata++;
                    RomFixSatirDurum(it, "Hata", Tema.Hata);
                    if (it != null) it.ToolTipText = s.Detay;
                }
                else if (s.Durum == "skipped")
                {
                    atlandi++;
                    RomFixSatirDurum(it, "Atlandı", Tema.Uyari);
                    if (it != null) it.ToolTipText = s.Detay;
                }
                else if (s.Durum == "cancelled")
                {
                    iptal++;
                    RomFixSatirDurum(it, "İptal", Tema.AltMetin);
                }
            }
            foreach (ListViewItem it in lvRomFix.Items)
            {
                string durum = it.SubItems[2].Text;
                if (durum == "Bekliyor" && (iptal > 0 || iptalIstendi)) RomFixSatirDurum(it, "İptal", Tema.AltMetin);
            }
        }
        if (ok > 0) romFixSonCikti = ilkCikti;

        string ozet = "Bitti: " + ok + " tamam";
        if (hata > 0) ozet += " · " + hata + " hata";
        if (atlandi > 0) ozet += " · " + atlandi + " atlandı";
        if (iptal > 0) ozet += " · " + iptal + " iptal";
        if (pbRomFix != null && sonuclar != null && hata == 0 && iptal == 0 && ok > 0) pbRomFix.Value = 100;
        romFixAsamaMetni = "";
        if (lblRomFixDurum != null) lblRomFixDurum.Text = ozet;

        Log("[ROM ADB] " + ozet + ".");
        if (sonuclar == null) Toast("İşlem beklenmeyen bir hatayla durdu.", Tema.Hata);
        else if (hata > 0) Toast(ozet + " — ayrıntı LOG'da.", Tema.Hata);
        else if (iptal > 0 || (iptalIstendi && ok == 0 && atlandi == 0)) Toast("İşlem iptal edildi.", Tema.Uyari);
        else if (ok > 0) Toast(ozet + " — çıktı: " + (ilkCikti.Length > 0 ? Path.GetFileName(ilkCikti) : "hazır"), Tema.Basari);
        else if (atlandi > 0) Toast(ozet + " — üzerine yazmak için seçeneği açın.", Tema.Uyari);
        else Toast(ozet + ".", Tema.Uyari);

        RomFixBilgiGuncelle();
        if (ok > 0 && cbRomFixKlasorAc.Checked && ilkCikti.Length > 0 && File.Exists(ilkCikti))
        {
            try { Process.Start("explorer.exe", "/select,\"" + ilkCikti + "\""); } catch { }
        }
    }
}
