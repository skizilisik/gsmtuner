// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

partial class MainForm
{
    // Iki APK'yi karsilastir: paket bilgisi, izinler, dosyalar, dex, imza
    void ApkKarsilastir()
    {
        var ofd1 = new OpenFileDialog { Filter = "APK|*.apk|Tüm dosyalar|*.*", Title = "1. APK" };
        if (ofd1.ShowDialog(this) != DialogResult.OK) return;
        var ofd2 = new OpenFileDialog { Filter = "APK|*.apk|Tüm dosyalar|*.*", Title = "2. APK" };
        if (ofd2.ShowDialog(this) != DialogResult.OK) return;
        Cursor = Cursors.WaitCursor;
        var sb = new StringBuilder();
        sb.AppendLine("=== " + Path.GetFileName(ofd1.FileName) + "   vs   " + Path.GetFileName(ofd2.FileName) + " ===");
        sb.AppendLine();
        try
        {
            var r1 = ApkAnaliz.Incele(ofd1.FileName);
            var r2 = ApkAnaliz.Incele(ofd2.FileName);
            sb.AppendLine("PAKET");
            sb.AppendLine("  1: " + r1.PaketAdi + "   " + r1.SurumAdi + " (" + r1.SurumKodu + ")   SDK " + r1.MinSdk + "/" + r1.TargetSdk);
            sb.AppendLine("  2: " + r2.PaketAdi + "   " + r2.SurumAdi + " (" + r2.SurumKodu + ")   SDK " + r2.MinSdk + "/" + r2.TargetSdk);
            sb.AppendLine("  aynı paket adı: " + (r1.PaketAdi == r2.PaketAdi));
            sb.AppendLine();
            sb.AppendLine("İZİNLER");
            var kaldirilan = r1.Izinler.Except(r2.Izinler).ToList();
            var eklenen = r2.Izinler.Except(r1.Izinler).ToList();
            foreach (var i in kaldirilan) sb.AppendLine("  - kaldırılan: " + i);
            foreach (var i in eklenen) sb.AppendLine("  + eklenen: " + i);
            if (kaldirilan.Count == 0 && eklenen.Count == 0) sb.AppendLine("  fark yok (" + r1.Izinler.Count + " izin)");
            sb.AppendLine();
            sb.AppendLine("DOSYALAR");
            var e1 = ZipListesi(ofd1.FileName);
            var e2 = ZipListesi(ofd2.FileName);
            int ek = 0, kal = 0, deg = 0;
            foreach (var ad in e1.Keys.Union(e2.Keys))
            {
                long b1, b2;
                bool v1 = e1.TryGetValue(ad, out b1);
                bool v2 = e2.TryGetValue(ad, out b2);
                if (v1 && !v2) kal++;
                else if (!v1 && v2) ek++;
                else if (b1 != b2) deg++;
            }
            sb.AppendLine("  1: " + e1.Count + " dosya   2: " + e2.Count + " dosya");
            sb.AppendLine("  eklenen: " + ek + "   kaldırılan: " + kal + "   boyutu değişen: " + deg);
            sb.AppendLine();
            sb.AppendLine("DEX (classes*.dex)");
            var d1 = DexHash(ofd1.FileName);
            var d2 = DexHash(ofd2.FileName);
            bool dexFark = false;
            foreach (var ad in d1.Keys.Union(d2.Keys).OrderBy(x => x))
            {
                string v1, v2;
                d1.TryGetValue(ad, out v1);
                d2.TryGetValue(ad, out v2);
                bool ayni = v1 == v2;
                if (!ayni) dexFark = true;
                sb.AppendLine("  " + ad + ": " + (ayni ? "aynı" : "FARKLI"));
            }
            if (d1.Count == 0 && d2.Count == 0) sb.AppendLine("  dex yok");
            sb.AppendLine();
            sb.AppendLine("İMZA (v1)");
            var s1 = ImzaParmakIzi(ofd1.FileName);
            var s2 = ImzaParmakIzi(ofd2.FileName);
            sb.AppendLine("  1: " + (s1.Count == 0 ? "yok (v2/v3 olabilir)" : string.Join("; ", s1.ToArray())));
            sb.AppendLine("  2: " + (s2.Count == 0 ? "yok (v2/v3 olabilir)" : string.Join("; ", s2.ToArray())));
            sb.AppendLine("  aynı imza: " + (s1.Count > 0 && s2.Count > 0 && s1.OrderBy(x => x).SequenceEqual(s2.OrderBy(x => x))));
            sb.AppendLine();
            bool degisiklik = r1.PaketAdi != r2.PaketAdi || r1.SurumKodu != r2.SurumKodu || kaldirilan.Count > 0 || eklenen.Count > 0 || ek > 0 || kal > 0 || deg > 0 || dexFark;
            sb.AppendLine("SONUÇ: " + (degisiklik ? "APK'lar FARKLI" : "APK'lar AYNI görünüyor"));
        }
        catch (Exception ex) { sb.AppendLine("HATA: " + ex.Message); }
        finally { Cursor = Cursors.Default; }

        var f = new Form
        {
            Text = "APK Karşılaştırma",
            Width = 900,
            Height = 620,
            StartPosition = FormStartPosition.CenterParent,
            Font = Tema.FontGovde,
            BackColor = Tema.Yuzey,
            ForeColor = Tema.Metin
        };
        var tb = new TextBox
        {
            Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Both,
            WordWrap = false, Font = Tema.FontMono, BorderStyle = BorderStyle.None,
            Text = sb.ToString(), BackColor = Tema.Yuzey, ForeColor = Tema.Metin, TabStop = false
        };
        var alt = new FlowLayoutPanel { Dock = DockStyle.Bottom, Height = 42, Padding = new Padding(6) };
        var bKopyala = new IkincilButon { Text = "Kopyala", Width = 90 };
        bKopyala.Click += delegate { try { Clipboard.SetText(tb.Text); Toast("Rapor kopyalandı.", Tema.Basari); } catch { } };
        var bKapat = new IkincilButon { Text = "Kapat", Width = 80, DialogResult = DialogResult.Cancel };
        alt.Controls.Add(bKopyala);
        alt.Controls.Add(bKapat);
        f.Controls.Add(tb);
        f.Controls.Add(alt);
        f.CancelButton = bKapat;
        f.Shown += delegate { bKapat.Focus(); };
        f.ShowDialog(this);
    }

    Dictionary<string, long> ZipListesi(string apk)
    {
        var d = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
        using (var z = ZipFile.OpenRead(apk))
            foreach (var e in z.Entries) d[e.FullName] = e.Length;
        return d;
    }

    Dictionary<string, string> DexHash(string apk)
    {
        var d = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        using (var z = ZipFile.OpenRead(apk))
            foreach (var e in z.Entries.Where(x => x.FullName.StartsWith("classes") && x.FullName.EndsWith(".dex")))
            {
                using (var s = e.Open())
                using (var sha = SHA256.Create())
                    d[e.FullName] = BitConverter.ToString(sha.ComputeHash(s)).Replace("-", "").ToLowerInvariant();
            }
        return d;
    }
}
