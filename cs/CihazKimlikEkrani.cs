// SPDX-License-Identifier: GPL-3.0-only
// Cihaz Kimligi Degistirme ekrani (TWRP modu)
// Cihazin kimligini (ro.product.* / ro.build.*) hedef modele cevirir.
// Her degisiklik oncesi yedek alinir; yazma sonrasi geri okunup dogrulanir.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;

partial class MainForm
{
    Label lblKimDurum, lblKimHedefOzet, lblKimFp, lblKimIslem;
    ComboBox cbKimAile, cbKimModel, cbKimVaryant;
    CheckBox cbKimOzel;
    TextBox txtKimModelNo, txtKimDevice, txtKimName;
    Button btnKimTara, btnKimYedek, btnKimUygula, btnKimGeri, btnKimIptal;
    TextBox txtKimMevcut;
    volatile bool kimCalisiyor;
    volatile bool kimIptal;
    Thread kimIslemIs;

    // tarama sonucu
    class KimDosya
    {
        public string Yol;      // cihazdaki yol
        public string Part;     // system / vendor / product / odm / system_ext / vendor_dlkm / odm_dlkm / system_dlkm
        public bool Var;
        public bool Yazilabilir;
        public string[] Satirlar;
        public string Izin;     // stat -c %a
    }
    List<KimDosya> kimDosyalar = new List<KimDosya>();

    // =====================================================================
    //  Cihaz Kimligi Degistirme EKRANI
    // =====================================================================
    void KurCihazKimlikEkrani()
    {
        var p = ekranlar["twrpkimlik"];
        var akis = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(0, 4, 0, 0) };
        p.Controls.Add(akis);

        // 1) durum karti
        var durum = new KartPanel { Width = 920, Height = 110, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        durum.Controls.Add(new Label { Text = "Cihaz Kimliği Değiştir · TWRP", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        lblKimDurum = new Label { Text = "Cihaz seçilmedi · Tara'ya basın", Font = Tema.FontKucuk, AutoSize = false, Width = 880, Height = 34, Location = new Point(12, 34), Tag = "alt" };
        durum.Controls.Add(lblKimDurum);
        btnKimTara = new IkincilButon { Text = "Tara", Width = 90, Height = 28, Location = new Point(12, 72) };
        btnKimTara.Click += delegate { KimlikDurumGuncelle(true); };
        durum.Controls.Add(btnKimTara);
        akis.Controls.Add(durum);

        // 2) hedef karti
        var hedef = new KartPanel { Width = 920, Height = 150, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        hedef.Controls.Add(new Label { Text = "Hedef Model", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        cbKimAile = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Location = new Point(12, 34) };
        cbKimAile.SelectedIndexChanged += delegate { KimAileSecildi(); };
        cbKimModel = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 200, Location = new Point(230, 34) };
        cbKimModel.SelectedIndexChanged += delegate { KimModelSecildi(); };
        cbKimVaryant = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Width = 160, Location = new Point(450, 34) };
        cbKimVaryant.SelectedIndexChanged += delegate { KimOzetGuncelle(); };
        cbKimOzel = new CheckBox { Text = "Özel (elle gir)", AutoSize = true, Location = new Point(640, 36) };
        cbKimOzel.CheckedChanged += delegate { KimOzelDegisti(); };
        hedef.Controls.Add(cbKimAile);
        hedef.Controls.Add(cbKimModel);
        hedef.Controls.Add(cbKimVaryant);
        hedef.Controls.Add(cbKimOzel);
        hedef.Controls.Add(new Label { Text = "Model No:", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(12, 66), Tag = "alt" });
        txtKimModelNo = new TextBox { Width = 130, Location = new Point(76, 64), Enabled = false };
        hedef.Controls.Add(txtKimModelNo);
        hedef.Controls.Add(new Label { Text = "Device:", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(230, 66), Tag = "alt" });
        txtKimDevice = new TextBox { Width = 110, Location = new Point(282, 64), Enabled = false };
        hedef.Controls.Add(txtKimDevice);
        hedef.Controls.Add(new Label { Text = "Name:", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(410, 66), Tag = "alt" });
        txtKimName = new TextBox { Width = 110, Location = new Point(452, 64), Enabled = false };
        hedef.Controls.Add(txtKimName);
        lblKimHedefOzet = new Label { Text = "Hedef seçilmedi", Font = Tema.FontKucuk, AutoSize = false, Width = 880, Height = 16, Location = new Point(12, 96), Tag = "alt" };
        hedef.Controls.Add(lblKimHedefOzet);
        lblKimFp = new Label { Text = "", Font = new Font("Consolas", 8f), AutoSize = false, Width = 880, Height = 30, Location = new Point(12, 114), Tag = "alt" };
        hedef.Controls.Add(lblKimFp);
        akis.Controls.Add(hedef);

        // 3) mevcut kimlik karti
        var mevcut = new KartPanel { Width = 920, Height = 150, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        mevcut.Controls.Add(new Label { Text = "Mevcut Kimlik", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(12, 8) });
        txtKimMevcut = new TextBox { ReadOnly = true, Multiline = true, ScrollBars = ScrollBars.Vertical, BorderStyle = BorderStyle.None, Font = new Font("Consolas", 8f), Left = 12, Top = 32, Width = 890, Height = 104 };
        mevcut.Controls.Add(txtKimMevcut);
        akis.Controls.Add(mevcut);

        // 4) butonlar
        var alt = new FlowLayoutPanel { Width = 920, Padding = new Padding(0, 4, 0, 8), WrapContents = false };
        btnKimYedek = new IkincilButon { Text = "Yedek Al", Width = 100, Height = 30, Margin = new Padding(0, 0, 8, 0) };
        btnKimYedek.Click += delegate { KimYedekAl(); };
        btnKimUygula = new VurguButon { Text = "Uygula", Width = 110, Height = 34, Margin = new Padding(0, 0, 8, 0) };
        btnKimUygula.Click += delegate { KimUygula(); };
        btnKimGeri = new IkincilButon { Text = "Geri Yükle", Width = 100, Height = 30, Margin = new Padding(0, 0, 8, 0) };
        btnKimGeri.Click += delegate { KimGeriYukle(); };
        btnKimIptal = new IkincilButon { Text = "İptal", Width = 84, Height = 30 };
        btnKimIptal.Click += delegate { kimIptal = true; };
        alt.Controls.Add(btnKimYedek);
        alt.Controls.Add(btnKimUygula);
        alt.Controls.Add(btnKimGeri);
        alt.Controls.Add(btnKimIptal);
        akis.Controls.Add(alt);

        // 5) islem seridi
        var islemKart = new KartPanel { Width = 920, Height = 46, BackColor = Tema.Yuzey, Margin = new Padding(0, 0, 0, 10), Padding = new Padding(12) };
        lblKimIslem = new Label { Text = "İşlem yok · hazır", Font = Tema.FontGovde, AutoSize = false, Width = 890, Height = 20, Location = new Point(12, 10) };
        islemKart.Controls.Add(lblKimIslem);
        akis.Controls.Add(islemKart);

        KimAileDoldur();
    }

    string KimYedekKok()
    {
        if (KimDataDurum().IndexOf("açık") >= 0) return "/sdcard/GSMTuner/kimlik";
        return "/cache/gsmtuner_kimlik";
    }

    // ---------------------------------------------------------------- katalog / secim
    List<CihazKimlikKatalog.Aile> kimAileler = new List<CihazKimlikKatalog.Aile>();

    void KimAileDoldur()
    {
        kimAileler.Clear();
        cbKimAile.Items.Clear();
        foreach (var a in CihazKimlikKatalog.Aileler()) { kimAileler.Add(a); cbKimAile.Items.Add(a.Ad); }
        if (cbKimAile.Items.Count > 0) cbKimAile.SelectedIndex = 0;
    }

    void KimAileSecildi()
    {
        cbKimModel.Items.Clear();
        cbKimVaryant.Items.Clear();
        cbKimVaryant.Items.Add("(önce model)");
        cbKimVaryant.SelectedIndex = 0;
        int i = cbKimAile.SelectedIndex;
        if (i < 0 || i >= kimAileler.Count) return;
        foreach (var m in kimAileler[i].Modeller) cbKimModel.Items.Add(m.Ad);
        if (cbKimModel.Items.Count > 0) cbKimModel.SelectedIndex = 0;
    }

    void KimModelSecildi()
    {
        cbKimVaryant.Items.Clear();
        var m = KimSeciliModel();
        if (m == null) { cbKimVaryant.Items.Add("(yok)"); cbKimVaryant.SelectedIndex = 0; return; }
        foreach (var v in m.Varyantlar) cbKimVaryant.Items.Add(v.Ad);
        if (cbKimVaryant.Items.Count > 0) cbKimVaryant.SelectedIndex = 0;
        KimOzetGuncelle();
    }

    CihazKimlikKatalog.Model KimSeciliModel()
    {
        int a = cbKimAile.SelectedIndex;
        int m = cbKimModel.SelectedIndex;
        if (a < 0 || a >= kimAileler.Count || m < 0) return null;
        var modeller = kimAileler[a].Modeller;
        if (m >= modeller.Length) return null;
        return modeller[m];
    }

    void KimOzelDegisti()
    {
        bool ozel = cbKimOzel.Checked;
        cbKimAile.Enabled = !ozel;
        cbKimModel.Enabled = !ozel;
        cbKimVaryant.Enabled = !ozel;
        txtKimModelNo.Enabled = ozel;
        txtKimDevice.Enabled = ozel;
        txtKimName.Enabled = ozel;
        if (ozel)
        {
            txtKimModelNo.Text = "";
            txtKimDevice.Text = "";
            txtKimName.Text = "";
        }
        KimOzetGuncelle();
    }

    CihazKimlik.HedefModel KimHedef()
    {
        var h = new CihazKimlik.HedefModel();
        h.Brand = "samsung";
        h.Manufacturer = "samsung";
        if (cbKimOzel.Checked)
        {
            h.Ozel = true;
            h.ModelNo = txtKimModelNo.Text.Trim();
            h.Device = txtKimDevice.Text.Trim();
            h.Name = txtKimName.Text.Trim();
            h.ModelAd = "Özel";
            h.VaryantAd = "Özel";
            h.AileAd = "Özel";
            return h;
        }
        var m = KimSeciliModel();
        int v = cbKimVaryant.SelectedIndex;
        if (m == null || v < 0 || v >= m.Varyantlar.Length) return null;
        var vr = m.Varyantlar[v];
        h.AileAd = kimAileler[cbKimAile.SelectedIndex].Ad;
        h.ModelAd = m.Ad;
        h.VaryantAd = vr.Ad;
        h.ModelNo = m.ModelNoGovde + vr.Ek;
        h.Device = m.Device;
        h.Name = m.Name;
        return h;
    }

    void KimOzetGuncelle()
    {
        if (lblKimHedefOzet == null) return;
        var h = KimHedef();
        if (h == null) { lblKimHedefOzet.Text = "Hedef seçilmedi"; lblKimFp.Text = ""; return; }
        lblKimHedefOzet.Text = h.ModelAd + " · " + h.ModelNo + " · device=" + h.Device + " · name=" + h.Name + (h.Ozel ? " [ÖZEL]" : " · varyant: " + h.VaryantAd);
        var mevcut = KimMevcutHarita();
        if (mevcut == null) { lblKimFp.Text = ""; return; }
        var d = CihazKimlik.HedefPropDegerleri(h, mevcut);
        string fp;
        d.TryGetValue("ro.build.fingerprint", out fp);
        string fl, ds;
        d.TryGetValue("ro.build.flavor", out fl);
        d.TryGetValue("ro.build.description", out ds);
        lblKimFp.Text = "fingerprint: " + fp + "\r\ndescription: " + ds + "  ·  flavor: " + fl;
    }

    string KimTmpMountKok()
    {
        foreach (var d in kimDosyalar)
            if (d.Var && d.Yol.StartsWith("/tmp/gsm_sys2", StringComparison.Ordinal)) return "/tmp/gsm_sys2";
        return null;
    }

    // ---------------------------------------------------------------- tarama (salt okuma)
    void KimlikDurumGuncelle(bool tara)
    {
        if (lblKimDurum == null) return;
        if (secilen == null) { lblKimDurum.Text = "Cihaz seçilmedi"; return; }
        string twrp = Shell("getprop ro.twrp.version").Trim();
        string uid = Shell("id -u").Trim();
        bool twrpVar = twrp.Length > 0;
        Log("[KIMLIK] Durum taraması: " + secilen.Serial + " · TWRP=" + (twrpVar ? twrp : "yok") + " · uid=" + uid);
        if (!twrpVar && uid != "0")
        {
            lblKimDurum.Text = "TWRP/root görünmüyor - bu ekran TWRP modunda çalışır.";
            Log("[KIMLIK] [UYARI] TWRP modunda değil.");
            return;
        }
        if (!tara) return;
        kimDosyalar.Clear();
        try { KimDosyaTara(); }
        catch (Exception ex) { Log("[KIMLIK] Tarama hatası: " + ex.Message); }
        string dataDurum = KimDataDurum();
        int yaz = 0, ro = 0;
        var yazList = new List<string>();
        var roList = new List<string>();
        foreach (var d in kimDosyalar)
        {
            if (!d.Var) continue;
            if (d.Yazilabilir) { yaz++; yazList.Add(d.Part); }
            else { ro++; roList.Add(d.Part); }
        }
        lblKimDurum.Text = secilen.Serial + " · " + (twrpVar ? "TWRP " + twrp : "root") + " · data: " + dataDurum
            + " · yazılabilir: " + (yazList.Count > 0 ? string.Join(", ", yazList.ToArray()) : "yok")
            + " · salt-okunur: " + (roList.Count > 0 ? string.Join(", ", roList.ToArray()) : "yok");
        KimMevcutOzetYaz();
        Log("[KIMLIK] Prop dosyaları: " + kimDosyalar.Count + " aday · " + yaz + " yazılabilir · " + ro + " salt-okunur");
        if (roList.Count > 0) Log("[KIMLIK] [UYARI] Salt-okunur bölümler: " + string.Join(", ", roList.ToArray()) + " - bu bölümlerdeki part prop'ları eski kalır; base kimlik system'den gelir.");
    }

    string KimDataDurum()
    {
        string m = TwrpAdbShell("ls /data/media/0 2>/dev/null | head -3", 6000);
        if (m.Trim().Length > 0) return "açık (decrypt)";
        string c = TwrpAdbShell("ls /data 2>/dev/null | head -3", 6000);
        if (c.Trim().Length > 0) return "bağlı ama içerik kapalı";
        return "görünmüyor";
    }

    void KimDosyaTara()
    {
        string sysYol = TwrpBuildPropYolu();
        string sysMnt = MountNoktasi(sysYol ?? "/system");
        bool tmpMount = false;
        if (sysYol == null)
        {
            // TWRP system-as-root: system_root boş olabilir -> blok cihazdan ro mount
            string ro = TwrpAdbShell("mkdir -p /tmp/gsm_sys2 && mount -o ro $(readlink -f /dev/block/by-name/system 2>/dev/null) /tmp/gsm_sys2 2>/dev/null; find /tmp/gsm_sys2 -maxdepth 4 -name build.prop 2>/dev/null | head -5", 12000);
            foreach (var l in ro.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string t = l.Trim();
                if (t.EndsWith("/build.prop") && (t.Contains("/system/build.prop") || t == "/tmp/gsm_sys2/build.prop"))
                {
                    sysYol = t;
                    tmpMount = true;
                    break;
                }
            }
        }
        if (sysYol == null) { Log("[KIMLIK] [HATA] system build.prop bulunamadı (system mount ve /dev/block/by-name/system kontrol edilir)."); return; }
        string sysDir = sysYol.Substring(0, sysYol.LastIndexOf('/'));
        if (tmpMount) sysMnt = "/tmp/gsm_sys2";
        var aday = new List<KimAday>();
        aday.Add(new KimAday("system", sysYol, sysMnt));
        aday.Add(new KimAday("system_ext", sysDir + "/system_ext/etc/build.prop", sysMnt));
        aday.Add(new KimAday("system_dlkm", sysDir + "/system_dlkm/etc/build.prop", sysMnt));
        aday.Add(new KimAday("vendor", "/vendor/build.prop", "/vendor"));
        aday.Add(new KimAday("vendor_dlkm", "/vendor/vendor_dlkm/etc/build.prop", "/vendor"));
        aday.Add(new KimAday("odm_dlkm", "/vendor/odm_dlkm/etc/build.prop", "/vendor"));
        aday.Add(new KimAday("product", "/product/etc/build.prop", "/product"));
        aday.Add(new KimAday("odm", "/odm/etc/build.prop", "/odm"));
        string mountCikti = TwrpAdbShell("mount", 8000);
        foreach (var a in aday)
        {
            string l = TwrpAdbShell("ls -l " + a.Yol + " 2>/dev/null", 5000);
            bool varMi = l.Contains("prop") && !l.StartsWith("ls:");
            var d = new KimDosya();
            d.Yol = a.Yol;
            d.Part = a.Part;
            d.Var = varMi;
            d.Yazilabilir = false;
            d.Izin = "";
            if (varMi)
            {
                string ic = TwrpAdbShell("cat " + a.Yol + " 2>/dev/null", 8000);
                d.Satirlar = ic.Split(new[] { '\n' }, StringSplitOptions.None);
                var mline = Regex.Match(l, @"^\S+\s+\S+\s+(\S+)\s+(\d+)");
                if (mline.Success) d.Izin = mline.Groups[1].Value;
                d.Yazilabilir = (tmpMount && d.Part == "system") ? true : MountRw(mountCikti, a.Mount);
                if (tmpMount && d.Part == "system") Log("[KIMLIK] [BİLGİ] /system /tmp/gsm_sys2 üzerinden ro mount ile okundu; yazma sırasında remount,rw yapılacak (dosya değişmez).");
            }
            kimDosyalar.Add(d);
        }
    }

    class KimAday
    {
        public string Part, Yol, Mount;
        public KimAday(string part, string yol, string mount) { Part = part; Yol = yol; Mount = mount; }
    }

    string MountNoktasi(string yol)
    {
        if (yol.StartsWith("/system_root")) return "/system_root";
        if (yol.StartsWith("/system")) return "/system";
        return "/";
    }

    bool MountRw(string mountCikti, string nokta)
    {
        foreach (var s in mountCikti.Split(new[] { '\n' }, StringSplitOptions.RemoveEmptyEntries))
        {
            if (s.IndexOf(" on " + nokta + " ", StringComparison.Ordinal) < 0) continue;
            var m = Regex.Match(s, @"\(([^)]*)\)");
            if (!m.Success) continue;
            string f = m.Groups[1].Value;
            if (f.IndexOf("ro,", StringComparison.Ordinal) >= 0 || f == "ro" || f.StartsWith("ro")) return false;
            return true;
        }
        return false;
    }

    Dictionary<string, string> KimMevcutHarita()
    {
        var birlesik = new List<string>();
        foreach (var d in kimDosyalar) if (d.Var && d.Satirlar != null) birlesik.AddRange(d.Satirlar);
        return CihazKimlik.PropHaritasi(birlesik.ToArray());
    }

    void KimMevcutOzetYaz()
    {
        if (txtKimMevcut == null) return;
        var m = KimMevcutHarita();
        var sb = new StringBuilder();
        string[] anahtar = new string[] { "ro.product.model", "ro.product.device", "ro.product.name", "ro.product.brand", "ro.product.manufacturer",
            "ro.product.device_for_attestation", "ro.product.name_for_attestation",
            "ro.build.fingerprint", "ro.build.flavor", "ro.build.description", "ro.build.product",
            "ro.build.version.release", "ro.build.id", "ro.build.version.incremental", "ro.build.type", "ro.build.tags",
            "ro.product.property_source_order", "ro.boot.em.model", "ro.product.board", "ro.hardware" };
        foreach (var k in anahtar)
        {
            string v;
            string g = m.TryGetValue(k, out v) && v.Length > 0 ? v : "(yok)";
            sb.AppendLine(k + "=" + g);
        }
        sb.AppendLine("-- part prop'ları --");
        string[] partlar = new string[] { "system", "vendor", "product", "odm", "system_ext", "vendor_dlkm", "odm_dlkm", "system_dlkm" };
        foreach (var p in partlar)
        {
            string dm, dn;
            string dmv = "", dnv = "";
            m.TryGetValue("ro.product." + p + ".device", out dm); if (dm != null) dmv = dm;
            m.TryGetValue("ro.product." + p + ".name", out dn); if (dn != null) dnv = dn;
            sb.AppendLine("ro.product." + p + ".device=" + (dmv.Length > 0 ? dmv : "-") + "  name=" + (dnv.Length > 0 ? dnv : "-"));
        }
        txtKimMevcut.Text = sb.ToString();
    }

    // ---------------------------------------------------------------- yedek
    void KimYedekAl()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (kimCalisiyor) { Toast("İşlem sürüyor.", Tema.Uyari); return; }
        if (MessageBox.Show("Prop dosyalarının yedeği cihazda (" + KimYedekKok() + ") ve PC'ye alınacak.\n\nDevam edilsin mi?", "Yedek Al", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string uzakKok = KimYedekKok() + "/" + ts;
            TwrpAdbShell("mkdir -p " + uzakKok, 8000);
            string pcKlasor = Path.Combine(KOK, "backup", "device_identity", Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") + "_" + ts);
            Directory.CreateDirectory(pcKlasor);
            int ok = 0;
            foreach (var d in kimDosyalar)
            {
                if (!d.Var) continue;
                string uzak = uzakKok + "/" + d.Part + ".prop.bak";
                string c = TwrpAdbShell("cp " + d.Yol + " " + uzak + " && sync", 10000);
                bool hata = c.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0;
                if (hata) { Log("[KIMLIK] [HATA] Yedek cp başarısız: " + d.Yol + " -> " + uzak + " (" + c + ")"); continue; }
                var pull = RunAdbSure(20000, "-s", secilen.Serial, "pull", uzak, Path.Combine(pcKlasor, d.Part + ".prop.bak"));
                if (File.Exists(Path.Combine(pcKlasor, d.Part + ".prop.bak"))) { ok++; Log("[KIMLIK] Yedek: " + d.Part + " -> " + Path.Combine(pcKlasor, d.Part + ".prop.bak")); }
                else Log("[KIMLIK] [HATA] Yedek PC'ye çekilemedi: " + d.Part);
            }
            Log("[KIMLIK] Yedek tamam: " + ok + " dosya -> " + pcKlasor + " (+ cihazda " + uzakKok + ")");
            Toast(ok + " prop dosyası yedeklendi.", ok > 0 ? Tema.Basari : Tema.Hata);
        }
        catch (Exception ex) { Log("[KIMLIK] [HATA] Yedek hatası: " + ex.Message); Toast("Yedek hatası - LOG'a bakın.", Tema.Hata); }
        finally { Cursor = Cursors.Default; }
    }

    // ---------------------------------------------------------------- uygula
    void KimUygula()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (kimCalisiyor) { Toast("İşlem sürüyor.", Tema.Uyari); return; }
        var h = KimHedef();
        if (h == null) { Toast("Önce hedef model/varyant seçin (veya Özel doldurun).", Tema.Uyari); return; }
        if (cbKimOzel.Checked && (h.ModelNo.Length == 0 || h.Device.Length == 0 || h.Name.Length == 0))
        { Toast("Özel hedef için Model No / Device / Name doldurun.", Tema.Uyari); return; }
        if (kimDosyalar.Count == 0) KimlikDurumGuncelle(true);
        int yazSay = 0;
        foreach (var d in kimDosyalar) if (d.Var && d.Yazilabilir) yazSay++;
        string roListesi = "";
        foreach (var d in kimDosyalar) if (d.Var && !d.Yazilabilir) roListesi += " " + d.Part;
        if (MessageBox.Show("Cihaz kimliği şu hedefe çevrilecek:\n\n" + h.ModelNo + " (device=" + h.Device + ", name=" + h.Name + ")\n\n"
            + "Yazılabilir prop dosyası: " + yazSay + "\nSalt-okunur (EROFS, atlanacak):" + (roListesi.Length > 0 ? roListesi : " yok")
            + "\n\nÖnce yedek alınır; her dosya yazıldıktan sonra geri okunup doğrulanır.\nSystem bölümü değişeceği için dm-verity/OTA etkilenebilir.\n\nDevam edilsin mi?",
            "Cihaz Kimliği Değiştir", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        kimIptal = false;
        kimCalisiyor = true;
        btnKimUygula.Enabled = false;
        btnKimIptal.Enabled = true;
        kimIslemIs = new Thread(delegate() { KimUygulaThread(h); });
        kimIslemIs.IsBackground = true;
        kimIslemIs.Start();
    }

    void KimUygulaThread(CihazKimlik.HedefModel h)
    {
        try
        {
            KimIslem("Yedek alınıyor...");
            string ts = DateTime.Now.ToString("yyyyMMdd_HHmmss");
            string uzakKok = KimYedekKok() + "/" + ts;
            TwrpAdbShell("mkdir -p " + uzakKok, 8000);
            string pcKlasor = Path.Combine(KOK, "backup", "device_identity", Regex.Replace(secilen.Serial, "[^A-Za-z0-9_-]+", "_") + "_" + ts);
            Directory.CreateDirectory(pcKlasor);
            foreach (var d in kimDosyalar)
            {
                if (!d.Var) continue;
                string uzak = uzakKok + "/" + d.Part + ".prop.bak";
                string c = TwrpAdbShell("cp " + d.Yol + " " + uzak + " && sync", 10000);
                bool hata = c.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0;
                if (hata) Log("[KIMLIK] [UYARI] Yedek cp sorunu: " + d.Part + " (" + c + ")");
                RunAdbSure(20000, "-s", secilen.Serial, "pull", uzak, Path.Combine(pcKlasor, d.Part + ".prop.bak"));
            }
            Log("[KIMLIK] Yedek: " + pcKlasor + " (+ cihazda " + uzakKok + ")");
            if (kimIptal) { Log("[KIMLIK] [IPTAL] Kullanıcı iptal etti."); return; }
            KimIslem("System mount (rw)...");
            string tmpKok = KimTmpMountKok();
            if (tmpKok == null)
            {
                // tarama /tmp mountu bırakmış olabilir: sonra kullanılan mount'u temizle
                TwrpAdbShell("umount /tmp/gsm_sys2 2>/dev/null; umount /tmp/gsm_sys 2>/dev/null", 8000);
            }
            bool sysRw;
            if (tmpKok != null)
            {
                string c = TwrpAdbShell("mount -o remount,rw " + tmpKok + " 2>/dev/null; touch " + tmpKok + "/system/.gsmtuner_rw 2>/dev/null && rm -f " + tmpKok + "/system/.gsmtuner_rw && echo YAZILABILIR", 10000);
                sysRw = c.IndexOf("YAZILABILIR", StringComparison.OrdinalIgnoreCase) >= 0;
                Log("System remount,rw (" + tmpKok + "): " + (sysRw ? "EVET" : "HAYIR"));
            }
            else
            {
                sysRw = TwrpSystemRw();
            }
            if (!sysRw)
            {
                Log("[KIMLIK] [HATA] /system yazılabilir değil; işlem durduruldu.");
                Toast("System yazılabilir değil.", Tema.Hata);
                return;
            }
            var mevcutHarita = KimMevcutHarita();
            var hedef = CihazKimlik.HedefPropDegerleri(h, mevcutHarita);
            int tamam = 0, hatali = 0, atlanan = 0;
            foreach (var d in kimDosyalar)
            {
                if (!d.Var) continue;
                if (!d.Yazilabilir) { Log("[KIMLIK] [ATLANDI] " + d.Part + " salt-okunur (EROFS) - part prop'ları eski kalır."); atlanan++; continue; }
                KimIslem("Yazılıyor: " + d.Part + "...");
                bool ok = KimDosyaYaz(d, hedef, pcKlasor, ts);
                if (ok) { Log("[KIMLIK] [TAMAM] " + d.Part + " güncellendi (doğrulandı)."); tamam++; }
                else { Log("[KIMLIK] [HATA] " + d.Part + " güncellenemedi/doğrulanamadı."); hatali++; }
                if (kimIptal) { Log("[KIMLIK] [IPTAL] Kullanıcı iptal etti."); break; }
            }
            TwrpAdbShell("mount -o remount,ro /system_root 2>/dev/null; mount -o remount,ro /system 2>/dev/null; twrp unmount system 2>/dev/null", 8000);
            KimIslem("Bitti: " + tamam + " tamam · " + hatali + " hatalı · " + atlanan + " atlandı");
            Log("[KIMLIK] Kimlik değişimi: " + tamam + " dosya [TAMAM], " + hatali + " [HATA], " + atlanan + " [ATLANDI].");
            if (hatali == 0 && tamam > 0)
            {
                Log("[KIMLIK] [TAMAM] Hedef kimlik yazıldı: " + h.ModelNo + " / " + h.Device + " / " + h.Name + " - değişiklikler sistem yeniden başlatılınca etkili olur.");
                Toast("Kimlik yazıldı · restart > Sistem.", Tema.Basari);
            }
            else Toast(hatali > 0 ? "Bazı dosyalar yazılamadı - LOG'a bakın." : "Hiçbir dosya güncellenmedi.", hatali > 0 ? Tema.Hata : Tema.Uyari);
        }
        catch (Exception ex) { Log("[KIMLIK] [HATA] İşlem hatası: " + ex.Message); Toast("İşlem hatası - LOG'a bakın.", Tema.Hata); }
        finally
        {
            kimCalisiyor = false;
            BeginInvoke((Action)delegate { btnKimUygula.Enabled = true; btnKimIptal.Enabled = false; KimIslem("İşlem yok · hazır"); });
        }
    }

    bool KimDosyaYaz(KimDosya d, Dictionary<string, string> hedef, string pcKlasor, string ts)
    {
        try
        {
            bool ekle = d.Part == "system";
            string[] yeni = CihazKimlik.Uygula(d.Satirlar, hedef, ekle);
            var sb = new StringBuilder();
            foreach (var s in yeni) sb.AppendLine(s);
            string geciciPc = Path.Combine(pcKlasor, "tmp_" + d.Part + ".prop");
            File.WriteAllText(geciciPc, sb.ToString(), new UTF8Encoding(false));
            string uzakGecici = "/cache/gsmtuner_kimlik_tmp_" + d.Part + ".prop";
            var push = RunAdbSure(20000, "-s", secilen.Serial, "push", geciciPc, uzakGecici);
            string izin = d.Izin.Length > 0 ? d.Izin : "644";
            string c = TwrpAdbShell("cat " + uzakGecici + " > " + d.Yol + " && chmod " + izin + " " + d.Yol + " && rm -f " + uzakGecici + " && sync", 20000);
            bool hata = c.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("denied", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("read-only", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0;
            if (hata) { Log("[KIMLIK] Yazma komutu sorunu (" + d.Part + "): " + c.Replace("\n", " | ")); }
            // dogrulama: geri oku
            string son = TwrpAdbShell("cat " + d.Yol + " 2>/dev/null", 10000);
            var satirlar = son.Split(new[] { '\n' }, StringSplitOptions.None);
            var harita = CihazKimlik.PropHaritasi(satirlar);
            int kontrol = 0, eksik = 0;
            foreach (var kv in hedef)
            {
                string v;
                bool varMi = harita.TryGetValue(kv.Key, out v);
                if (!varMi) { if (ekle) eksik++; continue; }
                if (v == kv.Value) kontrol++;
                else eksik++;
            }
            bool ok = eksik == 0;
            Log("[KIMLIK] Doğrulama " + d.Part + ": " + kontrol + " prop doğru · eksik/hatalı " + eksik);
            try { if (File.Exists(geciciPc)) File.Delete(geciciPc); } catch { }
            return ok;
        }
        catch (Exception ex) { Log("[KIMLIK] [HATA] " + d.Part + " yazma hatası: " + ex.Message); return false; }
    }

    void KimIslem(string metin)
    {
        try { BeginInvoke((Action)delegate { if (lblKimIslem != null) lblKimIslem.Text = metin; }); }
        catch { }
    }

    void KimGeriYukle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (kimCalisiyor) { Toast("İşlem sürüyor.", Tema.Uyari); return; }
        string bas = Path.Combine(KOK, "backup", "device_identity");
        var ofd = new OpenFileDialog { Filter = "Kimlik yedeği|*.bak|Tüm dosyalar|*.*", Title = "Geri yüklenecek yedek dosyasını seçin", InitialDirectory = Directory.Exists(bas) ? bas : KOK };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string ad = Path.GetFileName(ofd.FileName);
        if (!ad.EndsWith(".prop.bak")) { Toast("Geçersiz yedek dosyası.", Tema.Uyari); return; }
        string part = ad.Substring(0, ad.Length - ".prop.bak".Length);
        KimDosya hedefD = null;
        foreach (var d in kimDosyalar) if (d.Part == part) hedefD = d;
        if (hedefD == null || !hedefD.Var) { Toast("Bu bölümün prop dosyası cihazda bulunamadı - önce Tara.", Tema.Uyari); return; }
        if (MessageBox.Show("Seçilen yedek " + hedefD.Yol + " üzerine yazılacak.\n\n" + ad + "\n\nDevam edilsin mi?", "Geri Yükle", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes) return;
        Cursor = Cursors.WaitCursor;
        try
        {
            if (!TwrpSystemRw()) { Toast("System yazılabilir değil.", Tema.Hata); return; }
            string uzak = "/cache/gsmtuner_kimlik_restore";
            RunAdbSure(20000, "-s", secilen.Serial, "push", ofd.FileName, uzak);
            string izin = hedefD.Izin.Length > 0 ? hedefD.Izin : "644";
            string c = TwrpAdbShell("cat " + uzak + " > " + hedefD.Yol + " && chmod " + izin + " " + hedefD.Yol + " && rm -f " + uzak + " && sync", 20000);
            string son = TwrpAdbShell("cat " + hedefD.Yol + " 2>/dev/null | head -3", 8000);
            bool ok = son.Trim().Length > 0;
            Log((ok ? "[KIMLIK] [TAMAM] " : "[KIMLIK] [HATA] ") + "Geri yükleme: " + hedefD.Yol + " <- " + ad + (ok ? "" : " (" + c.Replace("\n", " | ") + ")"));
            Toast(ok ? "Yedek geri yüklendi · restart > Sistem." : "Geri yükleme doğrulanamadı - LOG'a bakın.", ok ? Tema.Basari : Tema.Hata);
            TwrpAdbShell("mount -o remount,ro /system_root 2>/dev/null; mount -o remount,ro /system 2>/dev/null", 8000);
        }
        catch (Exception ex) { Log("[KIMLIK] [HATA] Geri yükleme hatası: " + ex.Message); Toast("Geri yükleme hatası - LOG'a bakın.", Tema.Hata); }
        finally { Cursor = Cursors.Default; }
    }
}