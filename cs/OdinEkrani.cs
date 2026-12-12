// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SharpOdinClient;
using SharpOdinClient.Pit;
using SharpOdinClient.structs;

partial class MainForm
{
    Odin odin;
    Label lblOdinDurum;
    TextBox txtOdinLog;
    ProgressBar pbOdin;
    List<TPIT_Entry> sonPit;
    bool odinPortHazir;
    bool odinLokeHazir;
    string odinCom = "";

    // =====================================================================
    //  DOWNLOAD MODU (ODIN) - A asama: cihaz bul, PIT oku, normal moda don
    // =====================================================================
    void KurOdinEkrani()
    {
        var p = ekranlar["odin"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Download Modu (Odin)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        lblOdinDurum = new Label { Text = "Cihazı Download moduna alıp 'Cihazı bul'a basın.", Font = Tema.FontKucuk, AutoSize = false, Width = 700, Height = 18, Location = new Point(14, 34), Tag = "alt", AutoEllipsis = true };
        kart.Controls.Add(lblOdinDurum);
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 260, Padding = new Padding(0, 10, 8, 0) };
        var bIndir = new IkincilButon { Text = "Download moduna al", Width = 130, Height = 28 };
        bIndir.Click += delegate { OdinDownloadModunaAl(); };
        var bBul = new IkincilButon { Text = "Cihazı bul", Width = 100, Height = 28 };
        bBul.Click += delegate { OdinBul(); };
        sag.Controls.Add(bIndir);
        sag.Controls.Add(bBul);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        var logKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtOdinLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None };
        logKart.Controls.Add(txtOdinLog);
        yer.Controls.Add(logKart, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bPit = new IkincilButon { Text = "PIT oku", Width = 90, Height = 28 };
        bPit.Click += delegate { OdinPitOku(); };
        var bReboot = new IkincilButon { Text = "Yeniden başlat...", Width = 140, Height = 28 };
        bReboot.Click += delegate { OdinRebootMenu(); };
        var bYaz = new IkincilButon { Text = "IMG yaz...", Width = 100, Height = 28 };
        bYaz.Click += delegate { OdinImgYaz(); };
        pbOdin = new ProgressBar { Width = 220, Height = 18, Visible = false, Margin = new Padding(10, 6, 0, 0) };
        alt.Controls.Add(bPit);
        alt.Controls.Add(bReboot);
        alt.Controls.Add(bYaz);
        alt.Controls.Add(pbOdin);
        yer.Controls.Add(alt, 0, 2);
    }

    void OdinLog(string s)
    {
        if (txtOdinLog == null) return;
        if (txtOdinLog.InvokeRequired) { txtOdinLog.BeginInvoke((MethodInvoker)delegate { OdinLog(s); }); return; }
        txtOdinLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        if (txtOdinLog.TextLength > 200000) txtOdinLog.Text = txtOdinLog.Text.Substring(100000);
    }

    Odin OdinHazir()
    {
        if (odin != null) return odin;
        odin = new Odin();
        odin.Log += (text, tip) => OdinLog(text + "   [" + tip + "]");
        odin.ProgressChanged += (dosya, max, deger, yazilan) =>
        {
            if (pbOdin == null) return;
            if (pbOdin.InvokeRequired) { pbOdin.BeginInvoke((MethodInvoker)delegate { OdinIlerleme(dosya, max, deger); }); return; }
            OdinIlerleme(dosya, max, deger);
        };
        return odin;
    }

    void OdinIlerleme(string dosya, long max, long deger)
    {
        if (pbOdin == null) return;
        pbOdin.Visible = true;
        pbOdin.Maximum = 100;
        pbOdin.Value = max > 0 ? (int)Math.Min(100, deger * 100 / max) : 0;
    }

    void OdinBul()
    {
        var o = OdinHazir();
        OdinLog("Cihaz aranıyor (Download modu, COM port)...");
        var portlar = ComPortlari();
        if (portlar.Count > 0) OdinLog("Seri portlar: " + string.Join(", ", portlar.ToArray()));
        ItypePort port = default(ItypePort);
        bool ayarlandi = false;
        ArkaPlanda(delegate
        {
            var t = o.FindDownloadModePort();
            t.Wait(15000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) port = t.Result;
            if (string.IsNullOrEmpty(port.COM) && portlar.Count > 0)
            {
                // Kutuphane PnP adinda (COMx) bulamazsa: kayit defterindeki portu (Samsung modem) kullan
                port = new ItypePort { COM = portlar[0], Type = PortType.COM_LPT, VID = "04E8", Name = "Samsung Modem" };
            }
            if (!string.IsNullOrEmpty(port.COM)) ayarlandi = o.SetDownloadMode(port);
        });
        string com = port.COM;
        if (string.IsNullOrEmpty(com))
        {
            odinPortHazir = false;
            OdinLog("Download modunda cihaz bulunamadı. USB sürücüsü (Samsung) kurulu mu? Telefon 'Downloading...' ekranında mı?");
            if (lblOdinDurum != null) lblOdinDurum.Text = "Cihaz bulunamadı";
            return;
        }
        odinPortHazir = ayarlandi;
        odinCom = com;
        OdinLog("Port bulundu: " + com + "   tip: " + port.Type + "   VID:PID " + port.VID + ":" + port.PID + "   bağlantı: " + (ayarlandi ? "HAZIR" : "KURULAMADI"));
        if (lblOdinDurum != null) lblOdinDurum.Text = "Cihaz: " + com + "  ·  " + port.Type + (ayarlandi ? "  ·  hazır" : "  ·  bağlantı kurulamadı");
    }

    // Windows'a tanitilmis seri portlar (Samsung modem portu once)
    List<string> ComPortlari()
    {
        var l = new List<string>();
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
            {
                if (k == null) return l;
                foreach (var ad in k.GetValueNames())
                {
                    string deger = k.GetValue(ad) as string;
                    if (string.IsNullOrEmpty(deger)) continue;
                    if (ad.IndexOf("ssudmdm", StringComparison.OrdinalIgnoreCase) >= 0) l.Insert(0, deger);
                    else if (!l.Contains(deger)) l.Add(deger);
                }
            }
        }
        catch { }
        return l;
    }

    // Odin protokolunu hazirla: IsOdin() + LOKE_Initialize (yazarken toplam boyut verilir)
    bool OdinLokeHazirla(long toplamBoy)
    {
        var o = OdinHazir();
        bool isOdin = false, loke = false;
        ArkaPlanda(delegate
        {
            var ti = o.IsOdin();
            ti.Wait(15000);
            if (ti.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) isOdin = ti.Result;
            if (!isOdin) return;
            var tl = o.LOKE_Initialize(toplamBoy);
            tl.Wait(20000);
            if (tl.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) loke = tl.Result;
        });
        OdinLog("Odin protokolü: " + (isOdin ? "EVET" : "HAYIR") + "   LOKE: " + (loke ? "HAZIR" : "BAŞARISIZ"));
        odinLokeHazir = isOdin && loke;
        return odinLokeHazir;
    }

    void OdinPitOku()
    {
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun (port atanmamış)."); return; }
        if (!OdinLokeHazirla(0)) { OdinLog("LOKE başlatılamadı - PIT okunamadı."); return; }
        var o = OdinHazir();
        OdinLog("PIT okunuyor...");
        ReadPitResult sonuc = default(ReadPitResult);
        bool sonucVar = false;
        ArkaPlanda(delegate
        {
            var t = o.Read_Pit();
            t.Wait(30000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) { sonuc = t.Result; sonucVar = true; }
        });
        if (!sonucVar) { OdinLog("PIT okunamadı (cihaz bulundu mu?)."); return; }
        OdinLog("PIT: sonuç=" + sonuc.Result + "   hata=" + (sonuc.error ?? "-") + "   boyut=" + (sonuc.data == null ? 0 : sonuc.data.Length) + "   bölüm=" + (sonuc.Pit == null ? 0 : sonuc.Pit.Count));
        if (sonuc.Pit != null)
        {
            sonPit = sonuc.Pit;
            OdinLog("PIT bölümleri: " + string.Join(", ", sonPit.Take(12).Select(x => x.MpartitionName).ToArray()) + (sonPit.Count > 12 ? " ..." : ""));
        }
        if (sonuc.data != null && sonuc.data.Length > 0)
        {
            try
            {
                string klasor = Path.Combine(KOK, "backup", "pit");
                Directory.CreateDirectory(klasor);
                string etiket = secilen != null
                    ? System.Text.RegularExpressions.Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_")
                    : (odinCom.Length > 0 ? odinCom : "cihaz");
                string dosya = Path.Combine(klasor, "pit_" + etiket + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pit");
                File.WriteAllBytes(dosya, sonuc.data);
                OdinLog("PIT kaydedildi: " + dosya);
            }
            catch (Exception ex) { OdinLog("PIT kaydedilemedi: " + ex.Message); }
        }
    }

    // Cihaz Download modunda degilse: adb varsa moda al, yoksa tus kombinasyonunu goster
    void OdinDownloadModunaAl()
    {
        if (secilen != null)
        {
            if (MessageBox.Show(secilen.Serial + " cihazı Download moduna alınsın mı?\n\nBu modda adb bağlantısı kesilir.", "Download modu", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
            RunAdb("-s", secilen.Serial, "reboot", "download");
            OdinLog("Download moduna alınıyor: " + secilen.Serial);
            if (lblOdinDurum != null) lblOdinDurum.Text = "Download moduna alınıyor...";
            return;
        }
        MessageBox.Show(
            "Cihazı kapatın, USB kablosunu takıp şu tuşlara basın:\n\n" +
            "• Yeni modeller: Ses Aşağı + Güç\n" +
            "• S8/S9/Note9: Ses Aşağı + Bixby/Home + Güç\n\n" +
            "Uyarı ekranı çıkınca Ses Yukarı'ya basarak Download modunu açın.",
            "Download modu", MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    // Yeniden baslatma hedefi sorulur (flash sonrasi da bu kullanilacak)
    void OdinRebootMenu()
    {
        var ctx = new ContextMenuStrip();
        ctx.Items.Add(new ToolStripMenuItem("Sistem Yeniden Başlat", null, delegate { OdinYenidenBaslat("normal"); }));
        ctx.Items.Add(new ToolStripMenuItem("Kurtarma Yeniden Başlat", null, delegate { OdinYenidenBaslat("recovery"); }));
        ctx.Items.Add(new ToolStripMenuItem("Download Yeniden Başlat", null, delegate { OdinYenidenBaslat("download"); }));
        ctx.Show(Cursor.Position);
    }

    void OdinYenidenBaslat(string hedef)
    {
        odinLokeHazir = false;
        var o = OdinHazir();
        bool ok = false;
        OdinLog("Download modundan çıkılıyor (" + hedef + " hedefi)...");
        ArkaPlanda(delegate
        {
            var t = o.PDAToNormal();
            t.Wait(15000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) ok = t.Result;
        });
        OdinLog(ok ? "Çıkış komutu gönderildi." : "Çıkış komutu başarısız veya yanıt yok.");
        if (hedef == "normal") return;
        string hedefKomut = hedef == "recovery" ? "recovery" : "download";
        string seri = secilen != null ? secilen.Serial : null;
        OdinLog("Cihazın açılması bekleniyor, sonra " + hedefKomut + " moduna geçilecek...");
        for (int i = 0; i < 60; i++)
        {
            Application.DoEvents();
            System.Threading.Thread.Sleep(1000);
            var liste = RunAdbSure(3000, "devices");
            string bulunan = seri;
            if (bulunan == null)
            {
                var satir = liste.FirstOrDefault(x => x.Contains("\tdevice"));
                if (satir != null) bulunan = satir.Split('\t')[0].Trim();
            }
            if (bulunan != null && liste.Any(x => x.StartsWith(bulunan) && x.Contains("device")))
            {
                RunAdb("-s", bulunan, "reboot", hedefKomut);
                OdinLog("Komut gönderildi: reboot " + hedefKomut);
                return;
            }
        }
        OdinLog("Cihaz zamanında açılmadı - hedef moda geçilemedi.");
    }

    // Bölüm adı seçtirme diyaloğu
    string BolumSecDialog(List<string> adlar)
    {
        var f = new Form
        {
            Text = "Hedef Bölüm",
            Width = 420,
            Height = 130,
            StartPosition = FormStartPosition.CenterParent,
            FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false,
            MinimizeBox = false,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin,
            ShowIcon = false
        };
        var cb = new ComboBox { Left = 12, Top = 12, Width = 380, DropDownStyle = ComboBoxStyle.DropDownList };
        foreach (var a in adlar) cb.Items.Add(a);
        if (cb.Items.Count > 0) cb.SelectedIndex = 0;
        var ok = new Button { Text = "Tamam", Left = 230, Top = 48, Width = 75, DialogResult = DialogResult.OK };
        var ipt = new Button { Text = "İptal", Left = 315, Top = 48, Width = 75, DialogResult = DialogResult.Cancel };
        f.Controls.Add(cb);
        f.Controls.Add(ok);
        f.Controls.Add(ipt);
        f.AcceptButton = ok;
        f.CancelButton = ipt;
        return f.ShowDialog(this) == DialogResult.OK ? cb.SelectedItem as string : null;
    }

    // Tek IMG dosyasini secilen bolume yazar. Cok katmanli onay; gelistirici bu akisi test etmez.
    void OdinImgYaz()
    {
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun."); return; }
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        var ofd = new OpenFileDialog { Filter = "IMG (*.img)|*.img|Tüm dosyalar|*.*", Title = "Yazılacak IMG dosyasını seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string dosyaAdi = Path.GetFileNameWithoutExtension(ofd.FileName).ToLowerInvariant();
        var tahminler = sonPit.Where(x => x.MpartitionName != null && dosyaAdi.Contains(x.MpartitionName.ToLowerInvariant()))
            .OrderByDescending(x => x.MpartitionName.Length).ToList();
        TPIT_Entry hedef = tahminler.Count > 0 ? tahminler[0] : null;
        if (hedef != null)
        {
            if (MessageBox.Show("Hedef bölüm tahmini: " + hedef.MpartitionName + "\n\nDoğru mu?", "Hedef bölüm", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) hedef = null;
        }
        if (hedef == null)
        {
            var adlar = sonPit.Where(x => x.MpartitionName != null).Select(x => x.MpartitionName).OrderBy(x => x).ToList();
            string secilenAd = BolumSecDialog(adlar);
            if (secilenAd == null) return;
            hedef = sonPit.First(x => x.MpartitionName == secilenAd);
        }
        string onay = InputBox("DİKKAT - GERİ DÖNÜŞÜ YOK:\n\n" + Path.GetFileName(ofd.FileName) + "  ->  " + hedef.MpartitionName + "\n\nYazmayı onaylamak için YAZ yazın:", "Son onay", "");
        if (onay == null || onay.Trim().ToUpperInvariant() != "YAZ") { OdinLog("Yazma iptal edildi."); return; }
        if (!OdinLokeHazirla(new FileInfo(ofd.FileName).Length)) { OdinLog("LOKE başlatılamadı - yazma yapılmadı."); return; }
        var ff = new FileFlash
        {
            FileName = Path.GetFileName(ofd.FileName),
            FilePath = ofd.FileName,
            RawSize = new FileInfo(ofd.FileName).Length,
            Enable = true
        };
        bool ok = false;
        OdinLog("Yazılıyor: " + Path.GetFileName(ofd.FileName) + " -> " + hedef.MpartitionName);
        ArkaPlanda(delegate
        {
            var t = odin.FlashSingleFile(ff, sonPit, 0, 0, false);
            t.Wait(600000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) ok = t.Result;
        });
        OdinLog(ok ? "Yazma tamamlandı: " + hedef.MpartitionName : "Yazma başarısız.");
        if (ok && MessageBox.Show("Yazma tamamlandı.\n\nCihaz yeniden başlatılsın mı?", "Tamam", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            OdinRebootMenu();
    }
}
