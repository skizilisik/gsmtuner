// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Windows.Forms;
using SharpOdinClient;
using SharpOdinClient.Pit;
using SharpOdinClient.structs;
using SharpOdinClient.util;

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
    bool odinMesgul;
    Timer odinTimer;
    string sonGorulenPort = "";
    string odinLogDosyasi;
    TextBox[] odinSlot = new TextBox[5];
    string[] odinSlotAd = { "BL", "AP", "CP", "CSC", "USERDATA" };

    // =====================================================================
    //  DOWNLOAD MODU (ODIN) - A asama: cihaz bul, PIT oku, normal moda don
    // =====================================================================
    void KurOdinEkrani()
    {
        var p = ekranlar["odin"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 4 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 176));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Download Modu (Odin)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        lblOdinDurum = new Label { Text = "Cihazı Download moduna alıp 'Cihazı bul'a basın.", Font = Tema.FontKucuk, AutoSize = false, Width = 700, Height = 18, Location = new Point(14, 34), Tag = "alt", AutoEllipsis = true };
        kart.Controls.Add(lblOdinDurum);
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 370, Padding = new Padding(0, 10, 8, 0) };
        var bIndir = new IkincilButon { Text = "Download moduna al", Width = 130, Height = 28 };
        bIndir.Click += delegate { OdinDownloadModunaAl(); };
        var bBul = new IkincilButon { Text = "Cihazı bul", Width = 100, Height = 28 };
        bBul.Click += delegate { OdinBul(); };
        var bBilgi = new IkincilButon { Text = "Cihaz bilgisi", Width = 110, Height = 28 };
        bBilgi.Click += delegate { OdinCihazBilgi(); };
        sag.Controls.Add(bIndir);
        sag.Controls.Add(bBul);
        sag.Controls.Add(bBilgi);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        // Odin tarzi yazma yuvalari: BL / AP / CP / CSC / USERDATA
        var slotKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        slotKart.Controls.Add(new Label { Text = "Yazma yuvaları (Odin tarzı)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 6) });
        for (int i = 0; i < odinSlotAd.Length; i++)
        {
            int idx = i;
            slotKart.Controls.Add(new Label { Text = odinSlotAd[i], Left = 14, Top = 32 + i * 26, Width = 70, AutoSize = false, Height = 18 });
            odinSlot[i] = new TextBox { Left = 90, Top = 30 + i * 26, Width = 620, ReadOnly = true, Font = Tema.FontMono };
            var bSec = new IkincilButon { Text = "Seç...", Left = 718, Top = 29 + i * 26, Width = 60, Height = 24 };
            bSec.Click += delegate
            {
                var ofd = new OpenFileDialog { Filter = "Odin dosyaları|*.tar;*.tar.md5;*.img;*.bin|Tüm dosyalar|*.*", Title = odinSlotAd[idx] + " yuvası için dosya" };
                if (ofd.ShowDialog(this) == DialogResult.OK) odinSlot[idx].Text = ofd.FileName;
            };
            slotKart.Controls.Add(odinSlot[i]);
            slotKart.Controls.Add(bSec);
        }
        yer.Controls.Add(slotKart, 0, 1);

        var logKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtOdinLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None };
        logKart.Controls.Add(txtOdinLog);
        yer.Controls.Add(logKart, 0, 2);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bPit = new IkincilButon { Text = "PIT oku", Width = 90, Height = 28 };
        bPit.Click += delegate { OdinPitOku(); };
        var bReboot = new IkincilButon { Text = "Yeniden başlat...", Width = 140, Height = 28 };
        bReboot.Click += delegate { OdinRebootMenu(); };
        var bYaz = new IkincilButon { Text = "IMG yaz...", Width = 100, Height = 28 };
        bYaz.Click += delegate { OdinImgYaz(); };
        var bIcerik = new IkincilButon { Text = "İçeriği göster", Width = 110, Height = 28 };
        bIcerik.Click += delegate { OdinYuvalariGoster(); };
        var bYuva = new IkincilButon { Text = "Yuvaları yaz...", Width = 120, Height = 28 };
        bYuva.Click += delegate { OdinYuvalariYaz(); };
        var bPitTablo = new IkincilButon { Text = "PIT tablosu", Width = 100, Height = 28 };
        bPitTablo.Click += delegate { OdinPitTablosu(); };
        var bPitDisa = new IkincilButon { Text = "PIT dışa aktar", Width = 110, Height = 28 };
        bPitDisa.Click += delegate { OdinPitDisaAktar(); };
        var bPitKarsi = new IkincilButon { Text = "PIT karşılaştır", Width = 110, Height = 28 };
        bPitKarsi.Click += delegate { OdinPitKarsilastir(); };
        var bTar = new IkincilButon { Text = "Tar içeriği", Width = 100, Height = 28 };
        bTar.Click += delegate { OdinTarIcerik(); };
        var bMd5 = new IkincilButon { Text = "MD5 doğrula", Width = 100, Height = 28 };
        bMd5.Click += delegate { OdinMd5Dogrula(); };
        var bTarYap = new IkincilButon { Text = "Tar oluştur", Width = 100, Height = 28 };
        bTarYap.Click += delegate { OdinTarOlustur(); };
        pbOdin = new ProgressBar { Width = 220, Height = 18, Visible = false, Margin = new Padding(10, 6, 0, 0) };
        alt.Controls.Add(bPit);
        alt.Controls.Add(bReboot);
        alt.Controls.Add(bYaz);
        alt.Controls.Add(bIcerik);
        alt.Controls.Add(bTar);
        alt.Controls.Add(bYuva);
        alt.Controls.Add(bPitTablo);
        alt.Controls.Add(bPitDisa);
        alt.Controls.Add(bPitKarsi);
        alt.Controls.Add(bMd5);
        alt.Controls.Add(bTarYap);
        alt.Controls.Add(pbOdin);
        yer.Controls.Add(alt, 0, 3);
        OdinTimerBaslat();
    }

    // Resmi Odin gibi: USB takilinca otomatik algila, cikinca portu temizle
    void OdinTimerBaslat()
    {
        odinTimer = new Timer { Interval = 4000 };
        odinTimer.Tick += delegate { OdinTimerTick(); };
        odinTimer.Start();
        sonGorulenPort = SamsungPortu();
    }

    // Registry'deki Samsung modem (Download modu) COM portu
    string SamsungPortu()
    {
        try
        {
            using (var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DEVICEMAP\SERIALCOMM"))
            {
                if (k == null) return "";
                foreach (var ad in k.GetValueNames())
                    if (ad.IndexOf("ssudmdm", StringComparison.OrdinalIgnoreCase) >= 0)
                        return (k.GetValue(ad) as string) ?? "";
            }
        }
        catch { }
        return "";
    }

    void OdinTimerTick()
    {
        string port = SamsungPortu();
        if (port == sonGorulenPort) return;
        sonGorulenPort = port;
        if (port.Length == 0)
        {
            if (odin != null || odinPortHazir)
            {
                OdinLog("USB bağlantısı kesildi - COM portu temizlendi.");
                try { if (odin != null && !odinMesgul) odin.StopOperations(); } catch { }
                try { SharpOdinClient.util.utils.Stop = false; } catch { }
                odin = null;
                odinPortHazir = false;
                odinLokeHazir = false;
                sonPit = null;
                if (lblOdinDurum != null) lblOdinDurum.Text = "Cihaz bağlı değil.";
            }
            return;
        }
        if (odinMesgul) return;
        var liste = RunAdbSure(2500, "devices");
        bool adbCihaz = liste.Any(x => { string t = (x ?? "").Trim(); return t.Length > 0 && !t.StartsWith("List of devices") && !t.StartsWith("adb"); });
        if (adbCihaz)
        {
            OdinLog("COM portu göründü (" + port + ") ama adb cihazı var - otomatik bağlanılmadı.");
            return;
        }
        if (aktifEkran != "odin") return;
        OdinLog("Download modu algılandı (" + port + ") - otomatik bağlanılıyor...");
        OdinBul();
    }

    void OdinLog(string s)
    {
        if (txtOdinLog == null) return;
        if (txtOdinLog.InvokeRequired) { txtOdinLog.BeginInvoke((MethodInvoker)delegate { OdinLog(s); }); return; }
        txtOdinLog.AppendText(DateTime.Now.ToString("HH:mm:ss") + "  " + s + Environment.NewLine);
        if (txtOdinLog.TextLength > 200000) txtOdinLog.Text = txtOdinLog.Text.Substring(100000);
        try
        {
            if (odinLogDosyasi == null)
            {
                string klasor = Path.Combine(KOK, "backup", "odin");
                Directory.CreateDirectory(klasor);
                odinLogDosyasi = Path.Combine(klasor, "odin_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".log");
            }
            File.AppendAllText(odinLogDosyasi, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + s + Environment.NewLine, new UTF8Encoding(false));
        }
        catch { }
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
        if (odinMesgul) { OdinLog("Başka bir Odin işlemi sürüyor, bekleyin."); return; }
        odinMesgul = true;
        try
        {
        // onceki LOKE oturumu takili kalmasin: durdur ve taze nesne olustur
        if (odin != null) { try { odin.StopOperations(); } catch { } }
        try { SharpOdinClient.util.utils.Stop = false; } catch { } // statik bayrak sifirlanmali
        sonPit = null; // yeni cihaz icin PIT yeniden okunmali
        odin = null;
        odinLokeHazir = false;
        GC.Collect();
        GC.WaitForPendingFinalizers();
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
        finally { odinMesgul = false; }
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
            System.Threading.Thread.Sleep(500); // port acildiktan sonra bootloader'a zaman tan
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    var ti = o.IsOdin();
                    ti.Wait(15000);
                    if (ti.Status == System.Threading.Tasks.TaskStatus.RanToCompletion && ti.Result) { isOdin = true; break; }
                }
                catch { }
                System.Threading.Thread.Sleep(700);
            }
            if (!isOdin) return;
            try
            {
                var tl = o.LOKE_Initialize(toplamBoy);
                tl.Wait(20000);
                if (tl.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) loke = tl.Result;
            }
            catch { }
        });
        OdinLog("Odin protokolü: " + (isOdin ? "EVET" : "HAYIR") + "   LOKE: " + (loke ? "HAZIR" : "BAŞARISIZ"));
        if (!isOdin) OdinLog("İpucu: telefonu Download modundan çıkarıp yeniden girin (Güç + Ses Aşağı, sonra Ses Yukarı) ve USB'yi söküp takın.");
        odinLokeHazir = isOdin && loke;
        return odinLokeHazir;
    }

    void OdinPitOku()
    {
        if (odinMesgul) { OdinLog("Başka bir Odin işlemi sürüyor, bekleyin."); return; }
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun (port atanmamış)."); return; }
        odinMesgul = true;
        try
        {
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
        finally { odinMesgul = false; }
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
        if (hedef == "download")
        {
            var liste0 = RunAdbSure(3000, "devices");
            string seri0 = secilen != null ? secilen.Serial : null;
            if (seri0 != null && liste0.Any(x => x.StartsWith(seri0) && x.Contains("device")))
            {
                RunAdb("-s", seri0, "reboot", "download");
                OdinLog("Komut gönderildi: reboot download");
                return;
            }
            OdinLog("adb cihazı yok - Download modundan çıkılıp yeniden Download'a alınacak.");
        }
        var o = OdinHazir();
        if (odinPortHazir) OdinLokeHazirla(0);
        bool ok = false;
        OdinLog("Download modundan çıkılıyor (" + hedef + " hedefi)...");
        ArkaPlanda(delegate
        {
            var t = o.PDAToNormal();
            t.Wait(15000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) ok = t.Result;
        });
        odinLokeHazir = false;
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

    // Yazmadan once eslesme ve boyut kontrolu; kritik bolumler icin ek onay
    TPIT_Entry EslesenBolum(FileFlash ff)
    {
        if (sonPit == null) return null;
        string filename = ff.FileName;
        string ext = Path.GetExtension(filename);
        if (!string.IsNullOrEmpty(ext) && ext.ToLower() == ".lz4") filename = filename.Substring(0, filename.Length - 4);
        else if (filename.Contains("/")) filename = filename.Substring(filename.IndexOf("/"));
        foreach (var p in sonPit)
            if (filename == p.MflashFilename) return p;
        return null;
    }

    bool OdinYazmaOnizle(List<FileFlash> dosyalar, long toplamBoy)
    {
        var f = new Form
        {
            Text = "Yazma Önizlemesi",
            Width = 880,
            Height = 480,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, BackColor = Tema.Yuzey, ForeColor = Tema.Metin, Font = Tema.FontKucuk };
        lv.Columns.Add("Dosya", 280);
        lv.Columns.Add("Hedef bölüm", 130);
        lv.Columns.Add("Dosya MB", 80);
        lv.Columns.Add("Bölüm MB", 80);
        lv.Columns.Add("Durum", 220);
        int engel = 0;
        var kritik = new List<string>();
        foreach (var ff in dosyalar)
        {
            var pit = EslesenBolum(ff);
            var it = new ListViewItem(ff.FileName);
            if (pit == null)
            {
                it.SubItems.Add("-");
                it.SubItems.Add((ff.RawSize / 1024.0 / 1024.0).ToString("0.0"));
                it.SubItems.Add("-");
                it.SubItems.Add("EŞLEŞME YOK - atlanır");
                it.ForeColor = Tema.Uyari;
            }
            else
            {
                string durum = "uygun";
                if (pit.MfileSize > 0 && ff.RawSize > pit.MfileSize) { durum = "ENGELLENDİ: dosya bölümden büyük"; engel++; it.BackColor = Tema.Karistir(Tema.Yuzey, Tema.Hata, 0.2); }
                else if (pit.MfileSize > 0 && ff.RawSize < pit.MfileSize * 0.5) { durum = "uyarı: çok küçük"; it.ForeColor = Tema.Uyari; }
                else it.ForeColor = Tema.Basari;
                it.SubItems.Add(pit.MpartitionName);
                it.SubItems.Add((ff.RawSize / 1024.0 / 1024.0).ToString("0.0"));
                it.SubItems.Add((pit.MfileSize / 1024.0 / 1024.0).ToString("0.0"));
                it.SubItems.Add(durum);
                string pn = (pit.MpartitionName ?? "").ToLowerInvariant();
                if ((pn.Contains("bootloader") || pn.Contains("param") || pn.Contains("efs") || pn.Contains("modem") || pn.Contains("vbmeta")) && !kritik.Contains(pit.MpartitionName))
                    kritik.Add(pit.MpartitionName);
            }
            lv.Items.Add(it);
        }
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 78, Padding = new Padding(10) };
        var lbl = new Label { Width = 560, Height = 22, Text = "Toplam: " + (toplamBoy / 1024 / 1024) + " MB · " + (engel > 0 ? "ENGELLENEN: " + engel : "boyut kontrolleri geçti"), ForeColor = engel > 0 ? Tema.Hata : Tema.AltMetin };
        var ok = new VurguButon { Text = "Devam", Width = 100, Height = 32 };
        var ipt = new IkincilButon { Text = "İptal", Width = 90, Height = 32, DialogResult = DialogResult.Cancel };
        var uyari = new Label { Width = 840, Height = 20, ForeColor = Tema.Hata, Text = "Yazma sırasında kabloyu çıkarmayın · pili %50 üzerinde tutun · kesinti cihazı tuğlaya çevirebilir" };
        ok.Click += delegate { f.DialogResult = DialogResult.OK; f.Close(); };
        alt.Controls.Add(lbl);
        alt.Controls.Add(ok);
        alt.Controls.Add(ipt);
        alt.Controls.Add(uyari);
        f.Controls.Add(lv);
        f.Controls.Add(alt);
        f.AcceptButton = ipt;
        f.CancelButton = ipt;
        if (engel > 0)
        {
            MessageBox.Show("Bazı dosyalar hedef bölümden büyük - yazma engellendi.\nYanlış dosya/model seçilmiş olabilir.", "Engellendi", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            return false;
        }
        if (f.ShowDialog(this) != DialogResult.OK) return false;
        if (kritik.Count > 0)
        {
            string cevap = InputBox("KRİTİK bölümler yazılacak:\n\n" + string.Join(", ", kritik.ToArray()) + "\n\nOnaylamak için bölüm adını yazın:", "Kritik Bölüm Onayı", "");
            if (cevap == null) return false;
            string c = cevap.Trim().ToLowerInvariant();
            if (!kritik.Any(x => x.ToLowerInvariant() == c)) { OdinLog("Kritik bölüm onayı verilmedi - iptal."); return false; }
        }
        string son = InputBox("Son onay: yazmayı başlatmak için YAZ yazın:", "Son Onay", "");
        return son != null && son.Trim().ToUpperInvariant() == "YAZ";
    }

    // Android boot imajinin basligindaki ad (boot / recovery); okunamazsa bos
    string ImajAdi(string yol)
    {
        try
        {
            using (var fs = File.OpenRead(yol))
            {
                var b = new byte[64];
                if (fs.Read(b, 0, 64) < 64) return "";
                if (Encoding.ASCII.GetString(b, 0, 8) != "ANDROID!") return "";
                uint surum = BitConverter.ToUInt32(b, 40);
                if (surum > 2) return "";
                return Encoding.ASCII.GetString(b, 48, 16).TrimEnd('\0', ' ');
            }
        }
        catch { return ""; }
    }

    // Tek IMG dosyasini secilen bolume yazar. Cok katmanli onay; gelistirici bu akisi test etmez.
    void OdinImgYaz()
    {
        if (odinMesgul) { OdinLog("Başka bir Odin işlemi sürüyor, bekleyin."); return; }
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun."); return; }
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        odinMesgul = true;
        try
        {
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
        long imgBoy = new FileInfo(ofd.FileName).Length;
        string imajAd = ImajAdi(ofd.FileName);
        if (imajAd.Length > 0 && imajAd.IndexOf(hedef.MpartitionName, StringComparison.OrdinalIgnoreCase) < 0 && hedef.MpartitionName.IndexOf(imajAd, StringComparison.OrdinalIgnoreCase) < 0)
        {
            if (MessageBox.Show("DİKKAT: İmaj başlığı '" + imajAd + "' ama hedef bölüm '" + hedef.MpartitionName + "'.\n\nYanlış imaj olabilir. Yine de devam edilsin mi?", "Başlık uyuşmuyor", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        }
        if (hedef.MfileSize > 0 && imgBoy > hedef.MfileSize)
        {
            MessageBox.Show("Seçilen dosya hedef bölümden büyük!\n\nDosya: " + imgBoy + " bayt\nBölüm: " + hedef.MfileSize + " bayt\n\nYazma engellendi.", "Boyut hatası", MessageBoxButtons.OK, MessageBoxIcon.Stop);
            return;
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
        if (!ok)
            MessageBox.Show("Yazma tamamlanmadı!\n\nCihazı KAPATMAYIN, kabloyu çıkarmayın.\nDownload moduna dönüp yeniden yazmayı deneyin; gerekirse resmi Odin ile kurtarın.", "Kesinti / başarısızlık", MessageBoxButtons.OK, MessageBoxIcon.Stop);
        if (ok && MessageBox.Show("Yazma tamamlandı.\n\nCihaz yeniden başlatılsın mı?", "Tamam", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            OdinRebootMenu();
        }
        finally { odinMesgul = false; }
    }

    // Yuvalardaki dosyalarin icerigini (tar uyeleri) log'a yaz
    void OdinYuvalariGoster()
    {
        for (int i = 0; i < odinSlotAd.Length; i++)
        {
            string yol = odinSlot[i] == null ? "" : odinSlot[i].Text;
            if (string.IsNullOrEmpty(yol) || !File.Exists(yol)) continue;
            OdinLog("[" + odinSlotAd[i] + "] " + Path.GetFileName(yol) + "   " + (new FileInfo(yol).Length / 1024 / 1024) + " MB");
            if (yol.EndsWith(".tar", StringComparison.OrdinalIgnoreCase) || yol.EndsWith(".md5", StringComparison.OrdinalIgnoreCase))
            {
                try
                {
                    var liste = new Tar().TarInformation(yol);
                    foreach (cListFileData x in liste) OdinLog("     - " + x.Filename + "   " + (x.Filesize / 1024) + " KB");
                }
                catch (Exception ex) { OdinLog("     tar okunamadı: " + ex.Message); }
            }
        }
    }

    // Yuvalardaki tar/img dosyalarini PIT ile esleyerek yazar (Odin tarzi)
    void OdinYuvalariYaz()
    {
        if (odinMesgul) { OdinLog("Başka bir Odin işlemi sürüyor, bekleyin."); return; }
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun."); return; }
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        odinMesgul = true;
        try
        {
        var secili = new List<string>();
        for (int i = 0; i < odinSlotAd.Length; i++)
            if (odinSlot[i] != null && !string.IsNullOrEmpty(odinSlot[i].Text) && File.Exists(odinSlot[i].Text)) secili.Add(odinSlot[i].Text);
        if (secili.Count == 0) { OdinLog("Hiç yuva seçili değil."); return; }
        // tar.md5 ise once butunluk dogrula
        foreach (var yol in secili)
            if (yol.EndsWith(".md5", StringComparison.OrdinalIgnoreCase))
            {
                string mesaj;
                if (!TarMd5Dogrula(yol, out mesaj)) { OdinLog("MD5 doğrulaması başarısız: " + Path.GetFileName(yol) + " - " + mesaj); return; }
            }
        long toplam = secili.Sum(x => new FileInfo(x).Length);
        string onay = InputBox("DİKKAT - GERİ DÖNÜŞÜ YOK:\n\n" + string.Join("\n", secili.Select(Path.GetFileName).ToArray()) +
            "\n\nToplam " + (toplam / 1024 / 1024) + " MB yazılacak.\nOnaylamak için YAZ yazın:", "Son onay", "");
        if (onay == null || onay.Trim().ToUpperInvariant() != "YAZ") { OdinLog("Yazma iptal edildi."); return; }
        if (!OdinLokeHazirla(toplam)) { OdinLog("LOKE başlatılamadı - yazma yapılmadı."); return; }

        var o = OdinHazir();
        var tar = new Tar();
        int ok = 0, hata = 0;
        foreach (var yol in secili)
        {
            try
            {
                if (yol.EndsWith(".img", StringComparison.OrdinalIgnoreCase) || yol.EndsWith(".bin", StringComparison.OrdinalIgnoreCase))
                {
                    var ff = new FileFlash { FileName = Path.GetFileName(yol), FilePath = yol, RawSize = new FileInfo(yol).Length, Enable = true };
                    if (!OdinYazmaOnizle(new List<FileFlash> { ff }, ff.RawSize)) continue;
                    bool b = false;
                    ArkaPlanda(delegate
                    {
                        var t = o.FlashSingleFile(ff, sonPit, 0, 0, true);
                        t.Wait(600000);
                        if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) b = t.Result;
                    });
                    if (b) ok++; else hata++;
                    OdinLog((b ? "OK: " : "HATA: ") + Path.GetFileName(yol));
                }
                else
                {
                    var liste = tar.TarInformation(yol).Cast<cListFileData>().ToList();
                    var ffListe = liste.Select(x => new FileFlash { FileName = x.Filename, FilePath = yol, RawSize = x.Filesize, Enable = true }).ToList();
                    if (!OdinYazmaOnizle(ffListe, ffListe.Sum(x => x.RawSize))) continue;
                    bool b = false;
                    ArkaPlanda(delegate
                    {
                        var t = o.FlashFirmware(ffListe, sonPit, 0, 0, true);
                        t.Wait(1800000);
                        if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) b = t.Result;
                    });
                    if (b) ok++; else hata++;
                    OdinLog((b ? "OK: " : "HATA: ") + Path.GetFileName(yol) + "  (" + ffListe.Count + " dosya)");
                }
            }
            catch (Exception ex) { hata++; OdinLog("HATA: " + Path.GetFileName(yol) + " - " + ex.Message); }
        }
        OdinLog("Yuva yazma bitti: " + ok + " tamam, " + hata + " hatalı.");
        if (hata > 0)
            MessageBox.Show("Yazma tamamlanmadı!\n\nCihazı KAPATMAYIN, kabloyu çıkarmayın.\nDownload moduna dönüp aynı dosyayı yeniden yazmayı deneyin; gerekirse resmi Odin ile kurtarın.", "Kesinti / başarısızlık", MessageBoxButtons.OK, MessageBoxIcon.Stop);
        if (ok > 0 && MessageBox.Show("Yazma bitti.\n\nYeniden başlatılsın mı?", "Tamam", MessageBoxButtons.YesNo, MessageBoxIcon.Question) == DialogResult.Yes)
            OdinRebootMenu();
        }
        finally { odinMesgul = false; }
    }

    // Download modundaki cihaz bilgisi (salt okuma)
    void OdinCihazBilgi()
    {
        if (!odinPortHazir) { OdinLog("Önce 'Cihazı bul' ile bağlantı kurun."); return; }
        if (!OdinLokeHazirla(0)) { OdinLog("LOKE başlatılamadı - cihaz bilgisi alınamadı."); return; }
        var o = OdinHazir();
        Dictionary<string, string> bilgi = null;
        ArkaPlanda(delegate
        {
            for (int i = 0; i < 3; i++)
            {
                try
                {
                    var t = o.DVIF();
                    t.Wait(15000);
                    if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) bilgi = t.Result;
                }
                catch (Exception ex) { OdinLog("DVIF hatası: " + ex.Message); }
                if (bilgi != null && bilgi.Count > 0) break;
                System.Threading.Thread.Sleep(500);
            }
        });
        if (bilgi != null && bilgi.Count > 0)
        {
            OdinLog("Cihaz bilgisi (" + bilgi.Count + " alan):");
            foreach (var kv in bilgi) OdinLog("  " + kv.Key + ": " + kv.Value);
            var f = new Form
            {
                Text = "Cihaz Bilgisi",
                Width = 620,
                Height = 420,
                StartPosition = FormStartPosition.CenterParent,
                Font = Tema.FontGovde,
                BackColor = Tema.Yuzey,
                ForeColor = Tema.Metin
            };
            var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
            lv.Columns.Add("Alan", 200);
            lv.Columns.Add("Değer", 380);
            foreach (var kv in bilgi)
            {
                var it = new ListViewItem(kv.Key);
                it.SubItems.Add(kv.Value);
                lv.Items.Add(it);
            }
            var kapat = new IkincilButon { Text = "Kapat", Dock = DockStyle.Bottom, Height = 34, DialogResult = DialogResult.Cancel };
            f.Controls.Add(lv);
            f.Controls.Add(kapat);
            f.CancelButton = kapat;
            f.ShowDialog(this);
        }
        else OdinLog("Cihaz bilgisi alınamadı - bootloader DVIF yanıtı vermedi (tekrar deneyin).");
    }

    // PIT tablosunu liste halinde goster (salt okuma)
    void OdinPitTablosu()
    {
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        var f = new Form
        {
            Text = "PIT Tablosu (" + sonPit.Count + " bölüm)",
            Width = 760,
            Height = 520,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde, BackColor = Tema.Yuzey, ForeColor = Tema.Metin };
        lv.Columns.Add("Bölüm", 200);
        lv.Columns.Add("Blok sayısı", 110);
        lv.Columns.Add("Boyut (MB)", 110);
        lv.Columns.Add("Dosya adı", 240);
        foreach (var x in sonPit.OrderByDescending(x => x.MfileSize))
        {
            var it = new ListViewItem(x.MpartitionName ?? "-");
            it.SubItems.Add(x.MblockCount.ToString());
            it.SubItems.Add((x.MfileSize / 1024.0 / 1024.0).ToString("0.0"));
            it.SubItems.Add(x.MflashFilename ?? "-");
            lv.Items.Add(it);
        }
        var ipt = new IkincilButon { Text = "Kapat", Dock = DockStyle.Bottom, Height = 34, DialogResult = DialogResult.Cancel };
        f.Controls.Add(lv);
        f.Controls.Add(ipt);
        f.CancelButton = ipt;
        f.ShowDialog(this);
    }

    // Yuvalardaki .tar.md5 dosyalarinin bütünlüğünü doğrula
    void OdinMd5Dogrula()
    {
        int say = 0, ok = 0, hata = 0;
        for (int i = 0; i < odinSlotAd.Length; i++)
        {
            string yol = odinSlot[i] == null ? "" : odinSlot[i].Text;
            if (string.IsNullOrEmpty(yol) || !File.Exists(yol) || !yol.EndsWith(".md5", StringComparison.OrdinalIgnoreCase)) continue;
            say++;
            string mesaj;
            bool b = TarMd5Dogrula(yol, out mesaj);
            if (b) ok++; else hata++;
            OdinLog("MD5 [" + odinSlotAd[i] + "] " + Path.GetFileName(yol) + ": " + mesaj);
        }
        if (say == 0) OdinLog("Doğrulanacak .tar.md5 dosyası yok.");
        else Toast(ok + " doğru, " + hata + " hatalı.", hata == 0 ? Tema.Basari : Tema.Hata);
    }

    // tar.md5: son 32 bayt md5 metnidir; kalan verinin md5'i ile karşılaştır
    bool TarMd5Dogrula(string yol, out string mesaj)
    {
        mesaj = "";
        try
        {
            var fi = new FileInfo(yol);
            if (fi.Length < 100) { mesaj = "dosya çok küçük"; return false; }
            using (var fs = File.OpenRead(yol))
            using (var md = System.Security.Cryptography.MD5.Create())
            {
                long kalan = fi.Length - 32;
                var tampon = new byte[1024 * 1024];
                while (kalan > 0)
                {
                    int n = fs.Read(tampon, 0, (int)Math.Min(tampon.Length, kalan));
                    if (n <= 0) break;
                    md.TransformBlock(tampon, 0, n, null, 0);
                    kalan -= n;
                }
                md.TransformFinalBlock(new byte[0], 0, 0);
                string hesaplanan = BitConverter.ToString(md.Hash).Replace("-", "").ToLowerInvariant();
                var son = new byte[32];
                fs.Read(son, 0, 32);
                string beklenen = System.Text.Encoding.ASCII.GetString(son).Trim().ToLowerInvariant();
                bool ayni = hesaplanan == beklenen;
                mesaj = ayni ? "doğru" : ("UYUŞMUYOR (hesaplanan " + hesaplanan + " / dosyada " + beklenen + ")");
                return ayni;
            }
        }
        catch (Exception ex) { mesaj = "kontrol hatası: " + ex.Message; return false; }
    }

    // ---------------- PIT disa aktarma / karsilastirma ----------------
    void OdinPitDisaAktar()
    {
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        var sfd = new SaveFileDialog { Filter = "CSV|*.csv|Metin|*.txt", FileName = "pit_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".csv" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Partition;Blocks;SizeBytes;FlashFilename;FotaFilename");
        foreach (var x in sonPit)
            sb.AppendLine(x.MpartitionName + ";" + x.MblockCount + ";" + x.MfileSize + ";" + x.MflashFilename + ";" + x.MfotaFilename);
        File.WriteAllText(sfd.FileName, sb.ToString(), new UTF8Encoding(false));
        OdinLog("PIT dışa aktarıldı: " + sfd.FileName);
        Toast("PIT dışa aktarıldı.", Tema.Basari);
    }

    // Ikili PIT dosyasini coz (8 veya 0 bayt baslik varsayimi, gecerli olani secilir)
    List<string[]> PitOku(byte[] d)
    {
        var enIyi = new List<string[]>();
        foreach (var bas in new int[] { 8, 0 })
        {
            var liste = new List<string[]>();
            bool bozuk = false;
            for (int p = bas; p + 132 <= d.Length; p += 132)
            {
                string ad = Encoding.ASCII.GetString(d, p + 36, 32).TrimEnd('\0', ' ');
                if (ad.Length == 0) continue;
                if (ad.Any(ch => ch < 32 || ch >= 127)) { bozuk = true; break; }
                uint blok = BitConverter.ToUInt32(d, p + 24);
                uint boy = BitConverter.ToUInt32(d, p + 32);
                liste.Add(new string[] { ad, blok.ToString(), boy.ToString() });
            }
            if (!bozuk && liste.Count > enIyi.Count) enIyi = liste;
        }
        return enIyi;
    }

    void OdinPitKarsilastir()
    {
        if (sonPit == null || sonPit.Count == 0) { OdinLog("Önce PIT oku."); return; }
        var ofd = new OpenFileDialog { Filter = "PIT|*.pit|Tüm dosyalar|*.*", Title = "Karşılaştırılacak PIT dosyası" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        var eski = PitOku(File.ReadAllBytes(ofd.FileName));
        if (eski.Count == 0) { OdinLog("PIT dosyası okunamadı: " + ofd.FileName); return; }
        var yeni = sonPit.Select(x => new string[] { x.MpartitionName, x.MblockCount.ToString(), x.MfileSize.ToString() }).ToList();
        var eskiAd = eski.Select(x => x[0]).ToList();
        var yeniAd = yeni.Select(x => x[0]).ToList();
        var sb = new System.Text.StringBuilder();
        foreach (var x in eski) if (!yeniAd.Contains(x[0])) sb.AppendLine("KALDIRILMIŞ: " + x[0]);
        foreach (var x in yeni) if (!eskiAd.Contains(x[0])) sb.AppendLine("YENİ: " + x[0]);
        foreach (var x in yeni)
        {
            var e = eski.FirstOrDefault(y => y[0] == x[0]);
            if (e == null) continue;
            if (e[2] != x[2]) sb.AppendLine("BOYUT FARKLI: " + x[0] + "   " + e[2] + " -> " + x[2]);
        }
        if (sb.Length == 0) sb.AppendLine("Fark yok - PIT'ler aynı görünüyor.");
        MessageBox.Show(sb.ToString(), "PIT Karşılaştırma (" + Path.GetFileName(ofd.FileName) + ")", MessageBoxButtons.OK, MessageBoxIcon.Information);
        Log("PIT karşılaştırma tamamlandı.");
    }

    // ---------------- Tar icerigi: listele, ozet, uye cikar ----------------
    void OdinTarIcerik()
    {
        var ofd = new OpenFileDialog { Filter = "Tar / md5|*.tar;*.md5|Tüm dosyalar|*.*", Title = "Firmware tar seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        List<cListFileData> liste;
        try { liste = new Tar().TarInformation(ofd.FileName).Cast<cListFileData>().ToList(); }
        catch (Exception ex) { OdinLog("Tar okunamadı: " + ex.Message); return; }
        if (liste.Count == 0) { OdinLog("Tar boş: " + ofd.FileName); return; }

        var f = new Form
        {
            Text = "Tar İçeriği - " + Path.GetFileName(ofd.FileName),
            Width = 760,
            Height = 500,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var lv = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, BackColor = Tema.Yuzey, ForeColor = Tema.Metin, Font = Tema.FontKucuk };
        lv.Columns.Add("Üye", 440);
        lv.Columns.Add("Boyut (MB)", 120);
        foreach (var x in liste)
        {
            var it = new ListViewItem(x.Filename);
            it.SubItems.Add((x.Filesize / 1024.0 / 1024.0).ToString("0.0"));
            it.Tag = x;
            lv.Items.Add(it);
        }
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 48, Padding = new Padding(10) };
        var lbl = new Label { Width = 400, Text = liste.Count + " üye · toplam " + (liste.Sum(x => x.Filesize) / 1024 / 1024) + " MB", ForeColor = Tema.AltMetin };
        var bCikar = new VurguButon { Text = "Seçileni çıkar", Width = 120, Height = 30 };
        var bKapat = new IkincilButon { Text = "Kapat", Width = 90, Height = 30, DialogResult = DialogResult.Cancel };
        bCikar.Click += delegate
        {
            if (lv.SelectedItems.Count == 0) return;
            var x = lv.SelectedItems[0].Tag as cListFileData;
            var sfd = new SaveFileDialog { FileName = Path.GetFileName(x.Filename) };
            if (sfd.ShowDialog(f) != DialogResult.OK) return;
            Cursor = Cursors.WaitCursor;
            try
            {
                var t = new Tar().ExtractFileFromTar(ofd.FileName, x.Filename);
                t.Wait(120000);
                File.WriteAllBytes(sfd.FileName, t.Result);
                Toast("Çıkarıldı: " + sfd.FileName, Tema.Basari);
            }
            catch (Exception ex) { Toast("Çıkarma hatası: " + ex.Message, Tema.Hata); }
            finally { Cursor = Cursors.Default; }
        };
        alt.Controls.Add(lbl);
        alt.Controls.Add(bCikar);
        alt.Controls.Add(bKapat);
        f.Controls.Add(lv);
        f.Controls.Add(alt);
        f.CancelButton = bKapat;
        f.ShowDialog(this);
    }

    // Secilen IMG/BIN dosyalarindan Odin uyumlu tar veya tar.md5 olustur
    void OdinTarOlustur()
    {
        var ofd = new OpenFileDialog { Filter = "IMG/BIN|*.img;*.bin|Tüm dosyalar|*.*", Multiselect = true, Title = "Tar'a eklenecek dosyalar" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        var sfd = new SaveFileDialog { Filter = "Odin tar.md5|*.tar.md5|Tar|*.tar", FileName = "firmware_" + DateTime.Now.ToString("yyyyMMdd_HHmm") + ".tar.md5" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        string gecici = Path.Combine(Path.GetTempPath(), "gsm_tar_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(gecici);
        try
        {
            foreach (var d in ofd.FileNames) File.Copy(d, Path.Combine(gecici, Path.GetFileName(d)), true);
            bool md5Ekle = sfd.FileName.EndsWith(".md5", StringComparison.OrdinalIgnoreCase);
            string tar = md5Ekle ? Path.ChangeExtension(sfd.FileName, ".tar") : sfd.FileName;
            string adlar = string.Join(" ", ofd.FileNames.Select(x => "\"" + Path.GetFileName(x) + "\"").ToArray());
            string cikti;
            bool ok = AracCalistir("tar", "-cf \"" + tar + "\" -C \"" + gecici + "\" " + adlar, out cikti);
            if (!ok) { OdinLog("Tar oluşturulamadı: " + cikti); return; }
            OdinLog("Tar oluşturuldu: " + tar);
            if (md5Ekle)
            {
                string md5;
                using (var fs = File.OpenRead(tar))
                using (var md = System.Security.Cryptography.MD5.Create())
                    md5 = BitConverter.ToString(md.ComputeHash(fs)).Replace("-", "").ToLowerInvariant();
                using (var hedef = File.Open(sfd.FileName, FileMode.Create))
                {
                    using (var kaynak = File.OpenRead(tar)) kaynak.CopyTo(hedef);
                    var b = Encoding.ASCII.GetBytes(md5);
                    hedef.Write(b, 0, b.Length);
                }
                File.Delete(tar);
                OdinLog("md5 eklendi: " + md5);
            }
            Toast("Odin paketi hazır: " + Path.GetFileName(sfd.FileName), Tema.Basari);
        }
        catch (Exception ex) { OdinLog("Tar hatası: " + ex.Message); }
        finally { try { Directory.Delete(gecici, true); } catch { } }
    }
}
