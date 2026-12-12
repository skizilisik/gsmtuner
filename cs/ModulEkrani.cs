// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class MainForm
{
    ListView lvModuller;

    // =====================================================================
    //  MODULLER (Magisk / KernelSU / APatch) - /data/adb/modules
    // =====================================================================
    void KurModulEkrani()
    {
        var p = ekranlar["moduller"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 76));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Modüller (Magisk / KernelSU / APatch)", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        kart.Controls.Add(new Label { Text = "/data/adb/modules · root gerekir · değişiklikler yeniden başlatınca etkili olur", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 36), Tag = "alt" });
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 190, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Yenile", Width = 80, Height = 28 };
        bYenile.Click += delegate { ModulleriYukle(); };
        var bAc = new IkincilButon { Text = "PC'ye yedekle", Width = 100, Height = 28 };
        bAc.Click += delegate { ModulKlasoruAc(); };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bAc);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        lvModuller = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvModuller.Columns.Add("Modül", 220);
        lvModuller.Columns.Add("Sürüm", 120);
        lvModuller.Columns.Add("Durum", 90);
        lvModuller.Columns.Add("Açıklama", 380);
        lvModuller.DoubleClick += delegate { ModulDurumDegistir(); };
        yer.Controls.Add(lvModuller, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bDegistir = new VurguButon { Text = "Aç / Kapat", Width = 110, Height = 28 };
        bDegistir.Click += delegate { ModulDurumDegistir(); };
        var bSil = new IkincilButon { Text = "Sil", Width = 70, Height = 28 };
        bSil.Click += delegate { ModulSil(); };
        var bReboot = new IkincilButon { Text = "Yeniden başlat", Width = 120, Height = 28 };
        bReboot.Click += delegate { YenidenBaslatMenu(); };
        alt.Controls.Add(bDegistir);
        alt.Controls.Add(bSil);
        alt.Controls.Add(bReboot);
        yer.Controls.Add(alt, 0, 2);
    }

    void ModulleriYukle()
    {
        if (lvModuller == null) return;
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Modül yönetimi için root gerekir.", Tema.Hata); Log("Modüller: root erişimi yok."); return; }
        Cursor = Cursors.WaitCursor;
        lvModuller.BeginUpdate();
        lvModuller.Items.Clear();
        try
        {
            var klasorler = RunAdb("-s", secilen.Serial, "shell", SuKomut("ls /data/adb/modules"))
                .Select(x => (x ?? "").Trim())
                .Where(x => x.Length > 0 && !x.Contains(":") && !x.Contains("denied")).ToList();
            foreach (var ad in klasorler)
            {
                string dizin = "/data/adb/modules/" + ad;
                var icerik = RunAdb("-s", secilen.Serial, "shell", SuKomut("ls " + dizin)).Select(x => (x ?? "").Trim()).ToList();
                string durum = icerik.Contains("remove") ? "SİLİNECEK" : (icerik.Contains("disable") ? "Kapalı" : "Açık");
                var prop = RunAdb("-s", secilen.Serial, "shell", SuKomut("cat " + dizin + "/module.prop"));
                string modAd = ad, surum = "-", aciklama = "";
                foreach (var s in prop)
                {
                    string t = (s ?? "").Trim();
                    if (t.StartsWith("name=")) modAd = t.Substring(5);
                    else if (t.StartsWith("version=")) surum = t.Substring(8);
                    else if (t.StartsWith("description=")) aciklama = t.Substring(12);
                }
                var it = new ListViewItem(modAd);
                it.SubItems.Add(surum);
                it.SubItems.Add(durum);
                it.SubItems.Add(aciklama);
                it.Tag = ad;
                if (durum == "Kapalı") it.ForeColor = Tema.Uyari;
                else if (durum == "SİLİNECEK") it.ForeColor = Tema.Hata;
                else it.ForeColor = Tema.Basari;
                lvModuller.Items.Add(it);
                Application.DoEvents();
            }
            Log("Modüller: " + lvModuller.Items.Count + " modül bulundu.");
        }
        finally
        {
            lvModuller.EndUpdate();
            Cursor = Cursors.Default;
        }
    }

    void ModulDurumDegistir()
    {
        if (lvModuller.SelectedItems.Count == 0) { Toast("Bir modül seçin.", Tema.Uyari); return; }
        var it = lvModuller.SelectedItems[0];
        string ad = it.Tag as string;
        bool kapali = it.SubItems[2].Text == "Kapalı";
        if (MessageBox.Show((kapali ? "Açılsın mı: " : "Kapatılsın mı: ") + ad + "\n\n(Yeniden başlatınca etkili olur)", "Modül", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        if (kapali) RunAdb("-s", secilen.Serial, "shell", SuKomut("rm -f /data/adb/modules/" + ad + "/disable"));
        else RunAdb("-s", secilen.Serial, "shell", SuKomut("touch /data/adb/modules/" + ad + "/disable"));
        Log("Modül " + (kapali ? "açıldı" : "kapatıldı") + ": " + ad);
        ModulleriYukle();
    }

    void ModulSil()
    {
        if (lvModuller.SelectedItems.Count == 0) { Toast("Bir modül seçin.", Tema.Uyari); return; }
        string ad = lvModuller.SelectedItems[0].Tag as string;
        if (MessageBox.Show("Kalıcı olarak silinsin mi?\n\n" + ad, "Modül sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (MessageBox.Show("Son onay: " + ad + " klasörü tamamen silinecek.", "Son onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "shell", SuKomut("rm -rf /data/adb/modules/" + ad));
        Log("Modül silindi: " + ad);
        ModulleriYukle();
    }

    void ModulKlasoruAc()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Root gerekir.", Tema.Hata); return; }
        string hedef = Path.Combine(KOK, "backup", "moduller_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(hedef);
        Cursor = Cursors.WaitCursor;
        RunAdb("-s", secilen.Serial, "pull", "/data/adb/modules", hedef);
        Cursor = Cursors.Default;
        Toast("Modüller PC'ye çekildi.", Tema.Basari);
        Log("Modüller PC'ye çekildi: " + hedef);
        try { Process.Start("explorer.exe", hedef); } catch { }
    }
}
