// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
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
        kart.Controls.Add(new Label { Text = "/data/adb/modules · root gerekir · değişiklikler yeniden başlatınca etkili olur", Font = Tema.FontKucuk, AutoSize = true, MaximumSize = new Size(300, 0), Location = new Point(14, 36), Tag = "alt" });
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 470, Padding = new Padding(0, 10, 8, 0) };
        var bYenile = new IkincilButon { Text = "Yenile", Width = 80, Height = 28 };
        bYenile.Click += delegate { ModulleriYukle(); };
        var bAc = new IkincilButon { Text = "PC'ye yedekle", Width = 110, Height = 28 };
        bAc.Click += delegate { ModulYedekAc(); };
        var bZip = new IkincilButon { Text = "ZIP'e yedekle", Width = 104, Height = 28 };
        bZip.Click += delegate { ModulZipYedekle(); };
        var bZipAc = new IkincilButon { Text = "ZIP'ten geri yükle...", Width = 136, Height = 28 };
        bZipAc.Click += delegate { ModulZipYukle(); };
        sag.Controls.Add(bYenile);
        sag.Controls.Add(bAc);
        sag.Controls.Add(bZip);
        sag.Controls.Add(bZipAc);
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

    // /data/adb yalniz root tarafindan okunabilir; adb pull shell kullanıcısı olarak
    // çalıştığı için doğrudan çekemez (Permission denied -> boş klasör açılıyordu).
    // Önce su ile /data/local/tmp altına okunabilir bir kopya oluşturulur, pull
    // oradan yapılır, ardından geçici kopya cihazdan silinir. [TAMAM] yalnız
    // cihazdaki modül listesi PC'ye düşen klasörlerle doğrulanınca yazılır.
    string ModulYedekle(string etiket)
    {
        string hedef;
        return ModulYedekleInternal(etiket, out hedef) ? hedef : "";
    }

    bool ModulYedekleInternal(string etiket, out string hedef)
    {
        hedef = "";
        string seri = secilen.Serial;
        string zaman = DateTime.Now.ToString("yyyyMMdd_HHmmss");

        // 1) cihazdaki modül klasörleri (root ile)
        var cihazListe = RunAdbSure(30000, "-s", seri, "shell", SuKomut("ls -d /data/adb/modules/*/ 2>/dev/null"))
            .Select(x => (x ?? "").Trim())
            .Where(x => x.StartsWith("/data/adb/modules/") && x.EndsWith("/"))
            .Select(x => x.TrimEnd('/').Substring("/data/adb/modules/".Length))
            .Where(x => x.Length > 0)
            .ToList();
        if (cihazListe.Count == 0)
        {
            Log("[MODUL] [HATA] Yedek alınamadı: /data/adb/modules okunamadı (root yok veya modül yüklü değil).");
            return false;
        }
        Log("[MODUL] Cihazda " + cihazListe.Count + " modül klasörü: " + string.Join(", ", cihazListe.ToArray()));

        // 2) su ile okunabilir geçici kopya oluştur (adb pull shell olarak okur)
        string gecici = "/data/local/tmp/gsm_modul_yedek_" + zaman;
        RunAdbSure(30000, "-s", seri, "shell", SuKomut("rm -rf " + gecici + " 2>/dev/null"));
        string kopyaKomut = "mkdir -p " + gecici + " && cp -a /data/adb/modules " + gecici + "/modules";
        string cp = string.Join("\n", RunAdbSure(180000, "-s", seri, "shell", SuKomut(kopyaKomut))).Trim();
        RunAdbSure(120000, "-s", seri, "shell", SuKomut("chmod -R 777 " + gecici));

        // geçici kopya gerçekten oluştu mu? (chmod sonrası shell okuyabilmeli)
        string kontrol = string.Join("\n", RunAdbSure(20000, "-s", seri, "shell", "ls " + gecici + "/modules")).Trim();
        bool kopyaVar = cihazListe.All(delegate(string m) { return kontrol.IndexOf(m, StringComparison.Ordinal) >= 0; });
        if (!kopyaVar)
        {
            Log("[MODUL] [HATA] Root kopyası doğrulanamadı (cp/chmod başarısız olabilir)" +
                (cp.Length > 0 ? ": " + cp : " (çıktı yok)"));
            ModulGeciciTemizle(seri, gecici);
            return false;
        }

        // 3) pull
        hedef = Path.Combine(KOK, "backup", "modules_" + etiket + "_" + zaman);
        Directory.CreateDirectory(hedef);
        Cursor = Cursors.WaitCursor;
        string pullMetin = "";
        try { pullMetin = string.Join("\n", RunAdbSure(600000, "-s", seri, "pull", gecici + "/modules", hedef)); }
        finally { Cursor = Cursors.Default; }
        string modulesYerel = Path.Combine(hedef, "modules");
        if (!Directory.Exists(modulesYerel))
        {
            // Bazı adb sürümleri hedef önceden varken "modules" alt klasörü yerine
            // içeriği doğrudan hedefe koyabilir; modül klasörleri hedefte mi bak.
            string hedefKopya = hedef;  // out parametresi anonim metodda yakalanamaz (C# 5)
            bool hepsiHedefte = cihazListe.TrueForAll(delegate(string m) { return Directory.Exists(Path.Combine(hedefKopya, m)); });
            if (hepsiHedefte) modulesYerel = hedef;
        }
        bool bozuk = pullMetin.IndexOf("Permission denied", StringComparison.Ordinal) >= 0
                  || pullMetin.IndexOf("failed to stat", StringComparison.Ordinal) >= 0
                  || pullMetin.IndexOf("adb: error", StringComparison.Ordinal) >= 0
                  || pullMetin.IndexOf("No such file", StringComparison.Ordinal) >= 0
                  || pullMetin.IndexOf("0 files pulled", StringComparison.Ordinal) >= 0;
        if (bozuk || !Directory.Exists(modulesYerel))
        {
            Log("[MODUL] [HATA] adb pull başarısız: " + (pullMetin.Trim().Length > 0 ? pullMetin.Trim() : "(çıktı yok)"));
            ModulGeciciTemizle(seri, gecici);
            hedef = "";
            return false;
        }

        // 4) doğrulama: cihazdaki her modül klasörü PC'de dolu olarak var mı?
        var yerel = new List<string>();
        try { foreach (var d in Directory.GetDirectories(modulesYerel)) yerel.Add(Path.GetFileName(d)); }
        catch { }
        var eksikler = cihazListe.Where(delegate(string m) { return !yerel.Contains(m, StringComparer.OrdinalIgnoreCase); }).ToList();
        int dosyaSayisi = 0;
        try { dosyaSayisi = Directory.GetFiles(modulesYerel, "*", SearchOption.AllDirectories).Length; }
        catch { }
        ModulGeciciTemizle(seri, gecici);
        if (eksikler.Count > 0 || dosyaSayisi == 0)
        {
            Log("[MODUL] [HATA] Yedek doğrulaması başarısız: eksik modül " + eksikler.Count + "/" + cihazListe.Count
                + (eksikler.Count > 0 ? " (" + string.Join(", ", eksikler.ToArray()) + ")" : "")
                + " · çekilen toplam dosya: " + dosyaSayisi);
            hedef = "";
            return false;
        }

        // 5) manifest
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("# GSMTuner modül yedeği");
            sb.AppendLine("# cihaz: " + seri);
            sb.AppendLine("# etiket: " + etiket);
            sb.AppendLine("# tarih: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
            sb.AppendLine("# toplam dosya: " + dosyaSayisi);
            foreach (string m in cihazListe) sb.AppendLine("modul\t" + m);
            File.WriteAllText(Path.Combine(hedef, "manifest.txt"), sb.ToString(), new UTF8Encoding(false));
        }
        catch { }

        Log("[MODUL] [TAMAM] Modüller yedeklendi ve doğrulandı: " + cihazListe.Count + " modül · " + dosyaSayisi + " dosya · " + hedef);
        return true;
    }

    void ModulGeciciTemizle(string seri, string gecici)
    {
        try
        {
            string r = string.Join("", RunAdbSure(60000, "-s", seri, "shell", SuKomut("rm -rf " + gecici))).Trim();
            if (r.Length > 0)
                Log("[MODUL] [UYARI] Geçici kopya cihazdan silinemedi: " + gecici + " (" + r + ")");
            else
                Log("[MODUL] Geçici kopya cihazdan silindi: " + gecici);
        }
        catch (Exception ex) { Log("[MODUL] [UYARI] Geçici kopya silinemedi: " + ex.Message); }
    }

    void ModulYedekAc()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Root gerekir.", Tema.Hata); return; }
        string hedef;
        bool ok = ModulYedekleInternal("backup", out hedef);
        if (!ok)
        {
            Toast("Modüller yedeklenemedi - LOG'a bakın.", Tema.Hata);
            return;
        }
        Toast("Modüller PC'ye yedeklendi.", Tema.Basari);
        try { Process.Start("explorer.exe", hedef); } catch { }
    }

    // =====================================================================
    //  MODUL ZIP YEDEKLEME / GERI YUKLEME
    //  Kurulmus modul klasorleri orijinal kurulum zip'inin META-INF kurucu
    //  scriptini icermedigi icin bu zip Magisk/KSU uygulamasindan kurulmaz;
    //  GSMTuner "ZIP'ten geri yukle" ile baska bir rooted telefona kurulur.
    // =====================================================================

    // .NET Framework ZipFile.CreateFromDirectory girdileri ters egik cizgiyle
    // yazar; Android unzip bunlari duz dosya adi olarak cikarir (klasor yapisi
    // kaybolur). Bu yuzden zip elle, ileri egik cizgili girdi adlariyla kurulur.
    void ModulZipYaz(string kaynakKlasor, string zipYol)
    {
        using (var fs = new FileStream(zipYol, FileMode.Create, FileAccess.Write))
        using (var zip = new ZipArchive(fs, ZipArchiveMode.Create))
        {
            foreach (string dosya in Directory.GetFiles(kaynakKlasor, "*", SearchOption.AllDirectories))
            {
                string rel = dosya.Substring(kaynakKlasor.Length).TrimStart('\\', '/').Replace('\\', '/');
                if (rel.Length == 0) continue;
                var entry = zip.CreateEntry(rel, CompressionLevel.Optimal);
                using (var es = entry.Open())
                using (var ks = File.OpenRead(dosya))
                    ks.CopyTo(es);
            }
        }
    }

    void ModulZipYedekle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Root gerekir.", Tema.Hata); return; }
        string hazirlik;
        if (!ModulYedekleInternal("zip", out hazirlik)) { Toast("Modüller yedeklenemedi - LOG'a bakın.", Tema.Hata); return; }
        string modulesKlasor = Directory.Exists(Path.Combine(hazirlik, "modules")) ? Path.Combine(hazirlik, "modules") : hazirlik;
        try
        {
            // manifest zip kokune gelsin
            string manifestKaynak = Path.Combine(hazirlik, "manifest.txt");
            if (File.Exists(manifestKaynak) && !File.Exists(Path.Combine(modulesKlasor, "manifest.txt")))
                File.Copy(manifestKaynak, Path.Combine(modulesKlasor, "manifest.txt"));

            string zipKlasor = Path.Combine(KOK, "backup", "modules_zip");
            Directory.CreateDirectory(zipKlasor);
            string zipYol = Path.Combine(zipKlasor, "modules_" + Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".zip");
            if (File.Exists(zipYol)) File.Delete(zipYol);
            Cursor = Cursors.WaitCursor;
            ModulZipYaz(modulesKlasor, zipYol);
            Cursor = Cursors.Default;

            // dogrulama: zip icindeki <id>/module.prop sayisi klasor sayisiyla odesin
            var zipIdler = new List<string>();
            bool manifestVar = false;
            using (var z = ZipFile.OpenRead(zipYol))
            {
                foreach (var e in z.Entries)
                {
                    string p = e.FullName.Replace('\\', '/');
                    if (p == "manifest.txt") { manifestVar = true; continue; }
                    int i = p.IndexOf('/');
                    if (i <= 0) continue;
                    if (p.Substring(i + 1) == "module.prop" && !zipIdler.Contains(p.Substring(0, i)))
                        zipIdler.Add(p.Substring(0, i));
                }
            }
            int propSayisi = 0;
            foreach (string d in Directory.GetDirectories(modulesKlasor))
                if (File.Exists(Path.Combine(d, "module.prop"))) propSayisi++;
            if (!manifestVar) Log("[MODUL] [UYARI] ZIP içinde manifest.txt bulunamadı.");
            if (zipIdler.Count < propSayisi)
            {
                Log("[MODUL] [HATA] ZIP doğrulaması başarısız: " + zipIdler.Count + "/" + propSayisi + " modül");
                Toast("ZIP doğrulaması başarısız - LOG'a bakın.", Tema.Hata);
                return;
            }
            // hazirlik klasorunu sil; kalan yalniz zip
            try { Directory.Delete(hazirlik, true); } catch { }
            Log("[MODUL] [TAMAM] Modüller ZIP'e alındı ve doğrulandı: " + zipIdler.Count + " modül · " + new FileInfo(zipYol).Length + " bayt · " + zipYol);
            Toast("Modül ZIP'i hazır: " + Path.GetFileName(zipYol), Tema.Basari);
            try { Process.Start("explorer.exe", "/select,\"" + zipYol + "\""); } catch { }
        }
        catch (Exception ex)
        {
            Cursor = Cursors.Default;
            Log("[MODUL] [HATA] ZIP oluşturulamadı: " + ex.Message);
            Toast("ZIP oluşturulamadı - LOG'a bakın.", Tema.Hata);
        }
    }

    void ModulZipYukle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (!RootVar()) { Toast("Modül geri yüklemek için root gerekir.", Tema.Hata); return; }
        var ofd = new OpenFileDialog { Filter = "Modül yedeği ZIP|*.zip|Tüm dosyalar|*.*", Title = "Geri yüklenecek modül ZIP'i (GSMTuner yedeği)" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        var idler = new List<string>();
        string manifestSeri = "";
        try
        {
            using (var z = ZipFile.OpenRead(ofd.FileName))
            {
                foreach (var e in z.Entries)
                {
                    string p = e.FullName;
                    if (p.IndexOf('\\') >= 0)
                    {
                        // Windows bicimli girdiler cihazda klasor yapisi bozup duz dosya adlari uretir
                        Log("[MODUL] [HATA] ZIP girdileri Windows biçiminde (ters eğik çizgi); bu ZIP cihazda doğru açılamaz: " + p);
                        Toast("ZIP Windows biçimli - geri yüklenemez.", Tema.Hata);
                        return;
                    }
                    p = p.Replace('\\', '/');
                    int i = p.IndexOf('/');
                    if (i <= 0) continue;
                    string id = p.Substring(0, i);
                    if (p.Substring(i + 1) == "module.prop" && !idler.Contains(id)) idler.Add(id);
                }
                var me = z.Entries.FirstOrDefault(x => x.FullName == "manifest.txt");
                if (me != null)
                {
                    using (var r = new StreamReader(me.Open(), Encoding.UTF8))
                    {
                        string satir;
                        while ((satir = r.ReadLine()) != null)
                        {
                            if (satir.StartsWith("# cihaz:")) { manifestSeri = satir.Substring(9).Trim(); break; }
                        }
                    }
                }
            }
        }
        catch (Exception ex) { Toast("ZIP okunamadı: " + ex.Message, Tema.Hata); return; }
        if (idler.Count == 0)
        {
            Log("[MODUL] [HATA] ZIP doğrulanamadı (kökte <modül>/module.prop yok): " + ofd.FileName);
            Toast("Bu ZIP bir GSMTuner modül yedeği değil.", Tema.Hata);
            return;
        }
        string farkliCihaz = manifestSeri.Length > 0 && manifestSeri != secilen.Serial
            ? "\n\nUYARI: Yedek farklı bir cihazdan (" + manifestSeri + ") geliyor; bazı modüller cihaza/ROM'a özgü olabilir."
            : "";
        if (MessageBox.Show("Modüller /data/adb/modules altına geri yüklenecek:\n\n" + string.Join(", ", idler.ToArray())
            + farkliCihaz
            + "\n\nAynı adlı mevcut modüllerin ÜZERİNE yazılacak; yeniden başlatınca etkili olur.\n\nDevam edilsin mi?",
            "Modül yedeğini geri yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
        {
            Log("[MODUL] [IPTAL] ZIP geri yükleme kullanıcı tarafından iptal edildi: " + Path.GetFileName(ofd.FileName));
            return;
        }
        ModulZipKur(ofd.FileName, idler);
    }

    void ModulZipKur(string zip, List<string> idler)
    {
        string seri = secilen.Serial;
        string uzak = "/data/local/tmp/gsm_modul_geri_" + DateTime.Now.ToString("HHmmss") + ".zip";
        Cursor = Cursors.WaitCursor;
        try
        {
            var push = RunAdbSure(300000, "-s", seri, "push", zip, uzak);
            string pushMetin = string.Join("\n", push);
            if (pushMetin.IndexOf("file pushed", StringComparison.Ordinal) < 0
                || pushMetin.IndexOf("error", StringComparison.Ordinal) >= 0)
            {
                Log("[MODUL] [HATA] ZIP telefona gönderilemedi: " + pushMetin.Trim());
                Toast("ZIP telefona gönderilemedi - LOG'a bakın.", Tema.Hata);
                return;
            }
            string unzipYolu = string.Join("\n", RunAdbSure(10000, "-s", seri, "shell", SuKomut("which unzip"))).Trim();
            bool unzipYok = unzipYolu.Length == 0 || unzipYolu.IndexOf("not found", StringComparison.Ordinal) >= 0;
            if (!unzipYok)
            {
                string c = string.Join("\n", RunAdbSure(300000, "-s", seri, "shell",
                    SuKomut("unzip -o " + uzak + " -d /data/adb/modules"))).Trim();
                if (c.Length > 0 && (c.IndexOf("cannot", StringComparison.Ordinal) >= 0 || c.IndexOf("error", StringComparison.Ordinal) >= 0))
                    Log("[MODUL] [UYARI] unzip çıktısında uyarı var: " + c);
            }
            else
            {
                // cihazda unzip yoksa: PC'de ac, klasor olarak push et, su ile kopyala
                Log("[MODUL] Cihazda unzip yok; PC'de açılıp klasör olarak kopyalanacak.");
                string geciciPc = Path.Combine(Path.GetTempPath(), "gsm_modul_geri_" + DateTime.Now.ToString("HHmmss"));
                if (Directory.Exists(geciciPc)) try { Directory.Delete(geciciPc, true); } catch { }
                ZipFile.ExtractToDirectory(zip, geciciPc);
                string uzakKlasor = "/data/local/tmp/gsm_modul_geri_klasor";
                RunAdbSure(30000, "-s", seri, "shell", SuKomut("rm -rf " + uzakKlasor + " 2>/dev/null"));
                var p2 = RunAdbSure(600000, "-s", seri, "push", geciciPc, uzakKlasor);
                string p2m = string.Join("\n", p2);
                if (p2m.IndexOf("error", StringComparison.Ordinal) >= 0)
                {
                    Log("[MODUL] [HATA] Klasör telefona gönderilemedi: " + p2m.Trim());
                    Toast("Klasör gönderilemedi - LOG'a bakın.", Tema.Hata);
                    try { Directory.Delete(geciciPc, true); } catch { }
                    return;
                }
                RunAdbSure(300000, "-s", seri, "shell", SuKomut("cp -a " + uzakKlasor + "/* /data/adb/modules/"));
                RunAdbSure(60000, "-s", seri, "shell", SuKomut("rm -rf " + uzakKlasor));
                try { Directory.Delete(geciciPc, true); } catch { }
            }
            // temizlik + izinler: zip manifest'i, 'remove' bayragi, mod/label
            RunAdbSure(20000, "-s", seri, "shell", SuKomut("rm -f /data/adb/modules/manifest.txt 2>/dev/null"));
            foreach (string id in idler)
            {
                RunAdbSure(20000, "-s", seri, "shell", SuKomut("rm -f /data/adb/modules/" + id + "/remove 2>/dev/null"));
                RunAdbSure(120000, "-s", seri, "shell", SuKomut("chmod -R 755 /data/adb/modules/" + id));
                RunAdbSure(30000, "-s", seri, "shell", SuKomut("restorecon -R /data/adb/modules/" + id + " 2>/dev/null"));
            }
            RunAdbSure(30000, "-s", seri, "shell", SuKomut("rm -f " + uzak));
            // dogrulama: cihaz listesinde her id var mi?
            var liste = RunAdbSure(30000, "-s", seri, "shell", SuKomut("ls -d /data/adb/modules/*/ 2>/dev/null"))
                .Select(x => (x ?? "").Trim()).Where(x => x.StartsWith("/data/adb/modules/"))
                .Select(x => x.TrimEnd('/').Substring("/data/adb/modules/".Length)).ToList();
            var eksik = idler.Where(x => !liste.Contains(x, StringComparer.OrdinalIgnoreCase)).ToList();
            if (eksik.Count > 0)
            {
                Log("[MODUL] [HATA] Geri yükleme doğrulaması başarısız; eksik: " + string.Join(", ", eksik.ToArray()));
                Toast("Bazı modüller geri yüklenemedi - LOG'a bakın.", Tema.Hata);
                return;
            }
            Log("[MODUL] [TAMAM] " + idler.Count + " modül geri yüklendi ve doğrulandı: " + string.Join(", ", idler.ToArray()));
            Log("[MODUL] [UYARI] Modüllerin devreye girmesi için cihazı yeniden başlatın.");
            Toast("Modüller geri yüklendi - cihazı yeniden başlatın.", Tema.Basari);
            ModulleriYukle();
        }
        finally { Cursor = Cursors.Default; }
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
        string yedek = ModulYedekle("pre_install");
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
