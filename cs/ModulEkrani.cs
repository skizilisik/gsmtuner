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
        bAc.Click += delegate { ModulYedekAc(); };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bAc);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        lvModuller = new ListView { Dock = DockStyle.Fill, View = View.Details, FullRowSelect = true, BorderStyle = BorderStyle.None, Font = Tema.FontGovde };
        lvModuller.Columns.Add("Modül", 220);
        lvModuller.Columns.Add("Sürüm", 120);
        lvModuller.Columns.Add("Durum", 90);
        lvModuller.Columns.Add("Açıklama", 300);
        lvModuller.Columns.Add("Güncelleme", 140);
        lvModuller.DoubleClick += delegate { ModulDurumDegistir(); };
        yer.Controls.Add(lvModuller, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bDegistir = new VurguButon { Text = "Aç / Kapat", Width = 110, Height = 28 };
        bDegistir.Click += delegate { ModulDurumDegistir(); };
        var bEkle = new IkincilButon { Text = "Modül ekle...", Width = 110, Height = 28 };
        bEkle.Click += delegate { ModulEkle(); };
        var bKontrol = new IkincilButon { Text = "Güncelleme kontrolü", Width = 140, Height = 28 };
        bKontrol.Click += delegate { ModulGuncellemeKontrol(); };
        var bGuncelle = new IkincilButon { Text = "Güncelle", Width = 90, Height = 28 };
        bGuncelle.Click += delegate { ModulGuncelle(); };
        var bSil = new IkincilButon { Text = "Sil", Width = 70, Height = 28 };
        bSil.Click += delegate { ModulSil(); };
        var bReboot = new IkincilButon { Text = "Yeniden başlat", Width = 120, Height = 28 };
        bReboot.Click += delegate { YenidenBaslatMenu(); };
        alt.Controls.Add(bDegistir);
        alt.Controls.Add(bEkle);
        alt.Controls.Add(bKontrol);
        alt.Controls.Add(bGuncelle);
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
                string prop = string.Join("\n", RunAdb("-s", secilen.Serial, "shell", SuKomut("cat " + dizin + "/module.prop")));
                var g = new ModulGirdi { Klasor = ad };
                foreach (var s in prop.Split('\n'))
                {
                    string t = (s ?? "").Trim();
                    if (t.StartsWith("name=")) g.Ad = t.Substring(5);
                    else if (t.StartsWith("version=")) g.Surum = t.Substring(8);
                    else if (t.StartsWith("versionCode=")) g.VersionCode = t.Substring(12);
                    else if (t.StartsWith("updateJson=")) g.UpdateJson = t.Substring(11);
                    else if (t.StartsWith("description=")) g.Aciklama = t.Substring(12);
                }
                if (string.IsNullOrEmpty(g.Ad)) g.Ad = ad;
                if (string.IsNullOrEmpty(g.Surum)) g.Surum = "-";
                var it = new ListViewItem(g.Ad);
                it.SubItems.Add(g.Surum);
                it.SubItems.Add(durum);
                it.SubItems.Add(g.Aciklama ?? "");
                it.SubItems.Add(g.UpdateJson == null ? "-" : "kontrol edilmedi");
                it.Tag = g;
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
        var g = it.Tag as ModulGirdi;
        if (g == null) return;
        string ad = g.Klasor;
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
        var it = lvModuller.SelectedItems[0];
        var g = it.Tag as ModulGirdi;
        if (g == null) return;
        string ad = g.Klasor;
        if (MessageBox.Show("Kalıcı olarak silinsin mi?\n\n" + ad, "Modül sil", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        if (MessageBox.Show("Son onay: " + ad + " klasörü tamamen silinecek.", "Son onay", MessageBoxButtons.YesNo, MessageBoxIcon.Stop) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "shell", SuKomut("rm -rf /data/adb/modules/" + ad));
        Log("Modül silindi: " + ad);
        ModulleriYukle();
    }

    string ModulYedekle(string etiket)
    {
        string hedef = Path.Combine(KOK, "backup", "moduller_" + etiket + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"));
        Directory.CreateDirectory(hedef);
        Cursor = Cursors.WaitCursor;
        try { RunAdb("-s", secilen.Serial, "pull", "/data/adb/modules", hedef); }
        finally { Cursor = Cursors.Default; }
        Log("Modüller yedeklendi: " + hedef);
        return hedef;
    }

    void ModulYedekAc()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Root gerekir.", Tema.Hata); return; }
        string hedef = ModulYedekle("yedek");
        Toast("Modüller PC'ye yedeklendi.", Tema.Basari);
        try { Process.Start("explorer.exe", hedef); } catch { }
    }

    // Modül zip'i kur (magisk/ksud/apd); once mevcut modüller yedeklenir
    void ModulEkle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Modül kurmak için root gerekir.", Tema.Hata); return; }
        var ofd = new OpenFileDialog { Filter = "Modül zip|*.zip|Tüm dosyalar|*.*", Title = "Kurulacak modül zip'i" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        if (MessageBox.Show("Modül kurulsun mu?\n\n" + Path.GetFileName(ofd.FileName) + "\n\nÖnce mevcut modüller otomatik yedeklenir.", "Modül ekle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        ModulKurZip(ofd.FileName);
    }

    string BulModulKurucu()
    {
        foreach (var a in new string[] { "magisk --install-module", "ksud module install", "apd module install" })
        {
            string bin = a.Split(' ')[0];
            var w = RunAdb("-s", secilen.Serial, "shell", SuKomut("which " + bin));
            if (w.Any(x => { string t = (x ?? "").Trim(); return t.Length > 0 && t.Contains(bin) && !t.Contains("not found"); })) return a;
        }
        return "";
    }

    void ModulKurZip(string zip)
    {
        string yedek = ModulYedekle("ekleme_oncesi");
        Log("Kurulum öncesi modül yedeği: " + yedek);
        string uzak = "/data/local/tmp/gsm_modul_" + DateTime.Now.ToString("HHmmss") + ".zip";
        RunAdb("-s", secilen.Serial, "push", zip, uzak);
        string arac = BulModulKurucu();
        if (arac.Length == 0)
        {
            MessageBox.Show("Telefonda modül kurucu bulunamadı (magisk / ksud / apd).\n\nModül yedeği alındı: " + yedek, "Modül ekle", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            RunAdb("-s", secilen.Serial, "shell", "rm -f " + uzak);
            return;
        }
        Cursor = Cursors.WaitCursor;
        var r = RunAdb("-s", secilen.Serial, "shell", SuKomut(arac + " " + uzak));
        Cursor = Cursors.Default;
        RunAdb("-s", secilen.Serial, "shell", "rm -f " + uzak);
        string cikti = string.Join(" | ", r.Where(x => !string.IsNullOrEmpty(x)).Take(4).ToArray());
        Log("Modül kurulum (" + arac + "): " + cikti);
        Toast("Modül kuruldu (yeniden başlatınca etkili).", Tema.Basari);
        ModulleriYukle();
    }

    // module.prop updateJson adreslerinden guncelleme kontrolu
    void ModulGuncellemeKontrol()
    {
        int kontrol = 0, guncel = 0;
        Cursor = Cursors.WaitCursor;
        foreach (ListViewItem it in lvModuller.Items)
        {
            var g = it.Tag as ModulGirdi;
            if (g == null || string.IsNullOrEmpty(g.UpdateJson)) { it.SubItems[4].Text = "-"; continue; }
            kontrol++;
            string json = HttpGetTarayici(g.UpdateJson);
            if (json == null) { it.SubItems[4].Text = "kontrol edilemedi"; continue; }
            try
            {
                var d = new System.Web.Script.Serialization.JavaScriptSerializer().Deserialize<Dictionary<string, object>>(json);
                object v;
                string uzakSurum = d.TryGetValue("version", out v) && v != null ? v.ToString() : "";
                string uzakKod = d.TryGetValue("versionCode", out v) && v != null ? v.ToString() : "";
                string zip = d.TryGetValue("zipUrl", out v) && v != null ? v.ToString() : "";
                g.UzakSurum = uzakSurum;
                g.ZipUrl = zip;
                string karsilastir = uzakKod.Length > 0 ? uzakKod : uzakSurum;
                if (karsilastir.Length > 0 && SurumKiyas(g.VersionCode ?? "0", karsilastir) < 0)
                {
                    it.SubItems[4].Text = "Güncelleme: " + (uzakSurum.Length > 0 ? uzakSurum : uzakKod);
                    it.SubItems[4].ForeColor = Tema.Basari;
                    guncel++;
                }
                else it.SubItems[4].Text = "güncel";
            }
            catch { it.SubItems[4].Text = "hata"; }
            Application.DoEvents();
        }
        Cursor = Cursors.Default;
        Toast(kontrol + " modül kontrol edildi, " + guncel + " güncelleme.", guncel > 0 ? Tema.Basari : Tema.Vurgu);
    }

    void ModulGuncelle()
    {
        if (lvModuller.SelectedItems.Count == 0) { Toast("Bir modül seçin.", Tema.Uyari); return; }
        var g = lvModuller.SelectedItems[0].Tag as ModulGirdi;
        if (g == null || string.IsNullOrEmpty(g.ZipUrl)) { Toast("Güncelleme bilgisi yok - önce 'Güncelleme kontrolü'.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Root gerekir.", Tema.Hata); return; }
        string hedef = Path.Combine(Path.GetTempPath(), Path.GetFileName(new Uri(g.ZipUrl).AbsolutePath));
        Cursor = Cursors.WaitCursor;
        try
        {
            using (var wc = new System.Net.WebClient())
            {
                wc.Headers.Add("User-Agent", "GSMTuner");
                wc.DownloadFile(g.ZipUrl, hedef);
            }
        }
        catch (Exception ex) { Cursor = Cursors.Default; Toast("İndirme hatası: " + ex.Message, Tema.Hata); return; }
        Cursor = Cursors.Default;
        if (MessageBox.Show(g.Ad + " güncellensin mi?\n\n" + g.Surum + " -> " + (g.UzakSurum ?? "yeni"), "Modül güncelle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        ModulKurZip(hedef);
    }
}

class ModulGirdi
{
    public string Klasor;
    public string Ad;
    public string Surum;
    public string VersionCode;
    public string UpdateJson;
    public string ZipUrl;
    public string UzakSurum;
    public string Aciklama;
}
