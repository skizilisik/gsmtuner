// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using SharpOdinClient;
using SharpOdinClient.structs;

partial class MainForm
{
    Odin odin;
    Label lblOdinDurum;
    TextBox txtOdinLog;
    ProgressBar pbOdin;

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
        var bBul = new IkincilButon { Text = "Cihazı bul", Width = 100, Height = 28 };
        bBul.Click += delegate { OdinBul(); };
        var bPit = new IkincilButon { Text = "PIT oku", Width = 90, Height = 28 };
        bPit.Click += delegate { OdinPitOku(); };
        sag.Controls.Add(bBul);
        sag.Controls.Add(bPit);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        var logKart = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtOdinLog = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None };
        logKart.Controls.Add(txtOdinLog);
        yer.Controls.Add(logKart, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bNormal = new IkincilButon { Text = "Normal moda döndür", Width = 150, Height = 28 };
        bNormal.Click += delegate { OdinNormal(); };
        pbOdin = new ProgressBar { Width = 220, Height = 18, Visible = false, Margin = new Padding(10, 6, 0, 0) };
        alt.Controls.Add(bNormal);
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
        ItypePort port = default(ItypePort);
        ArkaPlanda(delegate
        {
            var t = o.FindDownloadModePort();
            t.Wait(15000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) port = t.Result;
        });
        string com = port.COM;
        if (string.IsNullOrEmpty(com))
        {
            OdinLog("Download modunda cihaz bulunamadı. USB sürücüsü (Samsung) kurulu mu? Telefon 'Downloading...' ekranında mı?");
            if (lblOdinDurum != null) lblOdinDurum.Text = "Cihaz bulunamadı";
            return;
        }
        OdinLog("Port bulundu: " + com + "   tip: " + port.Type + "   VID:PID " + port.VID + ":" + port.PID);
        if (lblOdinDurum != null) lblOdinDurum.Text = "Cihaz: " + com + "  ·  " + port.Type;
    }

    void OdinPitOku()
    {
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
        if (sonuc.data != null && sonuc.data.Length > 0)
        {
            try
            {
                string klasor = Path.Combine(KOK, "yedek", "pit");
                Directory.CreateDirectory(klasor);
                string dosya = Path.Combine(klasor, "pit_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".pit");
                File.WriteAllBytes(dosya, sonuc.data);
                OdinLog("PIT kaydedildi: " + dosya);
            }
            catch (Exception ex) { OdinLog("PIT kaydedilemedi: " + ex.Message); }
        }
    }

    void OdinNormal()
    {
        var o = OdinHazir();
        bool ok = false;
        OdinLog("Normal moda döndürülüyor...");
        ArkaPlanda(delegate
        {
            var t = o.PDAToNormal();
            t.Wait(15000);
            if (t.Status == System.Threading.Tasks.TaskStatus.RanToCompletion) ok = t.Result;
        });
        OdinLog(ok ? "Komut gönderildi - cihaz yeniden başlıyor." : "Normal moda döndürülemedi.");
    }
}
