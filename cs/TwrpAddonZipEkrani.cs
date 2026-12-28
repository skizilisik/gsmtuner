// SPDX-License-Identifier: GPL-3.0-only
// TWRP Addon Zip ekrani: TR/locale varsayilanini ayarlayan flashlanabilir addon zip uretir.
// PC'de zip uretir; cihaza yazmaz.

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

partial class MainForm
{
    TextBox txtAddonRom, txtAddonCikis, txtAddonLocale;
    CheckBox cbAddonProduct, cbAddonSystem, cbAddonSystemRoot, cbAddonVendor, cbAddonSystemExt;
    Label lblAddonDurum;
    Button btnAddonUret, btnAddonRomSec, btnAddonCikisSec;

    void KurTwrpAddonZipEkrani()
    {
        var p = ekranlar["twrpaddon"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 78));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));
        p.Controls.Add(yer);

        var ust = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var ustYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(14, 4, 10, 4) };
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        ustYer.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
        ustYer.Controls.Add(new Label
        {
            Text = "TWRP Addon Zip (Dil / Locale)",
            Font = Tema.FontAltBaslik,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            AutoEllipsis = true,
            Margin = new Padding(0)
        }, 0, 0);
        ustYer.Controls.Add(new Label
        {
            Text = "ROM zip'ine dokunmadan, TWRP'den ROM'dan sonra flashlanacak küçük bir addon zip üretir. Varsayılan locale'i (ör. tr-TR) build.prop'a yazar. dm-verity açıksa dosya değişikliği bootloop riski taşıyabilir.",
            Font = Tema.FontKucuk,
            Dock = DockStyle.Fill,
            Tag = "alt",
            TextAlign = ContentAlignment.MiddleLeft,
            Margin = new Padding(0)
        }, 0, 1);
        ust.Controls.Add(ustYer);
        yer.Controls.Add(ust, 0, 0);

        var orta = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        var govde = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 3, RowCount = 8, Padding = new Padding(14, 12, 14, 8) };
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        govde.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110));
        for (int i = 0; i < 7; i++) govde.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        govde.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        orta.Controls.Add(govde);
        yer.Controls.Add(orta, 0, 1);

        Func<string, Label> et = delegate(string t)
        {
            return new Label { Text = t, Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.AltMetin, Margin = new Padding(0) };
        };

        txtAddonRom = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 0) };
        btnAddonRomSec = new IkincilButon { Text = "Seç", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 2) };
        btnAddonRomSec.Click += delegate
        {
            using (var dlg = new OpenFileDialog())
            {
                dlg.Filter = "ROM zip (*.zip)|*.zip|Tüm dosyalar (*.*)|*.*";
                dlg.Title = "ROM zip seç (opsiyonel)";
                if (dlg.ShowDialog(this) == DialogResult.OK)
                {
                    txtAddonRom.Text = dlg.FileName;
                    if (string.IsNullOrWhiteSpace(txtAddonCikis.Text))
                    {
                        string dir = Path.GetDirectoryName(dlg.FileName) ?? "";
                        string ad = Path.GetFileNameWithoutExtension(dlg.FileName) ?? "rom";
                        txtAddonCikis.Text = Path.Combine(dir, ad + "_TR-locale-addon.zip");
                    }
                }
            }
        };
        govde.Controls.Add(et("ROM zip (opsiyonel)"), 0, 0);
        govde.Controls.Add(txtAddonRom, 1, 0);
        govde.Controls.Add(btnAddonRomSec, 2, 0);

        txtAddonLocale = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 0), Text = "tr-TR" };
        govde.Controls.Add(et("Varsayılan locale"), 0, 1);
        govde.Controls.Add(txtAddonLocale, 1, 1);
        govde.Controls.Add(new Label { Text = "örn: tr-TR", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.AltMetin, Margin = new Padding(0) }, 2, 1);

        txtAddonCikis = new TextBox { Dock = DockStyle.Fill, Margin = new Padding(0, 6, 6, 0) };
        btnAddonCikisSec = new IkincilButon { Text = "Kaydet", Dock = DockStyle.Fill, Margin = new Padding(0, 4, 0, 2) };
        btnAddonCikisSec.Click += delegate
        {
            using (var dlg = new SaveFileDialog())
            {
                dlg.Filter = "Flashlanabilir zip (*.zip)|*.zip";
                dlg.Title = "Addon zip çıkışı";
                dlg.FileName = string.IsNullOrWhiteSpace(txtAddonCikis.Text) ? "TR-locale-addon.zip" : Path.GetFileName(txtAddonCikis.Text);
                if (dlg.ShowDialog(this) == DialogResult.OK) txtAddonCikis.Text = dlg.FileName;
            }
        };
        govde.Controls.Add(et("Çıkış addon zip"), 0, 2);
        govde.Controls.Add(txtAddonCikis, 1, 2);
        govde.Controls.Add(btnAddonCikisSec, 2, 2);

        cbAddonProduct = new CheckBox { Text = "/product/etc/build.prop", Checked = true, Dock = DockStyle.Fill, ForeColor = Tema.Metin, Margin = new Padding(0, 6, 0, 0) };
        cbAddonSystem = new CheckBox { Text = "/system/build.prop", Checked = true, Dock = DockStyle.Fill, ForeColor = Tema.Metin, Margin = new Padding(0, 6, 0, 0) };
        cbAddonSystemRoot = new CheckBox { Text = "/system_root/system/build.prop", Checked = true, Dock = DockStyle.Fill, ForeColor = Tema.Metin, Margin = new Padding(0, 6, 0, 0) };
        cbAddonSystemExt = new CheckBox { Text = "/system_ext/etc/build.prop", Checked = false, Dock = DockStyle.Fill, ForeColor = Tema.Metin, Margin = new Padding(0, 6, 0, 0) };
        cbAddonVendor = new CheckBox { Text = "/vendor/build.prop (isteğe bağlı)", Checked = false, Dock = DockStyle.Fill, ForeColor = Tema.Metin, Margin = new Padding(0, 6, 0, 0) };
        govde.Controls.Add(et("Patchlenecek prop'lar"), 0, 3);
        govde.Controls.Add(cbAddonProduct, 1, 3);
        govde.Controls.Add(cbAddonSystem, 1, 4);
        govde.Controls.Add(cbAddonSystemRoot, 1, 5);
        govde.Controls.Add(cbAddonSystemExt, 1, 6);
        govde.Controls.Add(cbAddonVendor, 1, 7);
        govde.SetColumnSpan(cbAddonProduct, 2);
        govde.SetColumnSpan(cbAddonSystem, 2);
        govde.SetColumnSpan(cbAddonSystemRoot, 2);
        govde.SetColumnSpan(cbAddonSystemExt, 2);
        govde.SetColumnSpan(cbAddonVendor, 2);

        var alt = new KartPanel { Dock = DockStyle.Fill, BackColor = Tema.Yuzey };
        var altYer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 1, Padding = new Padding(10, 8, 10, 8) };
        altYer.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        altYer.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190));
        lblAddonDurum = new Label { Text = "Hazır. Bu işlem PC'de zip üretir; cihaza yazmaz.", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Tema.AltMetin, AutoEllipsis = true, Margin = new Padding(0) };
        btnAddonUret = new VurguButon { Text = "Addon Zip Oluştur", Dock = DockStyle.Fill, Margin = new Padding(0) };
        btnAddonUret.Click += delegate { AddonZipUret(); };
        altYer.Controls.Add(lblAddonDurum, 0, 0);
        altYer.Controls.Add(btnAddonUret, 1, 0);
        alt.Controls.Add(altYer);
        yer.Controls.Add(alt, 0, 2);
    }

    void AddonZipUret()
    {
        try
        {
            string locale = (txtAddonLocale.Text ?? "").Trim();
            if (string.IsNullOrEmpty(locale)) locale = "tr-TR";
            string cikis = (txtAddonCikis.Text ?? "").Trim();
            if (string.IsNullOrEmpty(cikis))
            {
                string masa = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
                cikis = Path.Combine(masa, "TR-locale-addon.zip");
                txtAddonCikis.Text = cikis;
            }
            if (!cikis.EndsWith(".zip", StringComparison.OrdinalIgnoreCase)) cikis += ".zip";

            var yollar = new List<string>();
            if (cbAddonProduct.Checked) yollar.Add("/product/etc/build.prop");
            if (cbAddonSystem.Checked) yollar.Add("/system/build.prop");
            if (cbAddonSystemRoot.Checked) yollar.Add("/system_root/system/build.prop");
            if (cbAddonSystemExt.Checked) yollar.Add("/system_ext/etc/build.prop");
            if (cbAddonVendor.Checked) yollar.Add("/vendor/build.prop");
            if (yollar.Count == 0)
            {
                Toast("En az bir build.prop yolu seçin.", Tema.Uyari);
                return;
            }

            string script = TwrpAddonZip.LocaleAddonScript(locale, yollar);
            TwrpAddonZip.YazZip(cikis, script, delegate(string m) { Log("[ADDON] " + m); });
            lblAddonDurum.Text = "Oluşturuldu: " + cikis;
            lblAddonDurum.ForeColor = Tema.Basari;
            Log("[ADDON] [TAMAM] Locale addon zip hazır: " + cikis);
            Log("[ADDON] [BILGI] Kullanım: önce ROM'u flashla, sonra bu zip'i flashla, ardından yeniden başlat.");
            Log("[ADDON] [UYARI] dm-verity/AVB açıksa system/product dosya değişikliği bootloop riski taşıyabilir.");
            Toast("Addon zip oluşturuldu.", Tema.Basari);
        }
        catch (Exception ex)
        {
            lblAddonDurum.Text = "Hata: " + ex.Message;
            lblAddonDurum.ForeColor = Tema.Hata;
            Log("[ADDON] [HATA] " + ex.Message);
            Toast("Addon zip oluşturulamadı.", Tema.Hata);
        }
    }
}
