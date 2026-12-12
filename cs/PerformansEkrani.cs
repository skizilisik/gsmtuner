// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

partial class MainForm
{
    TextBox txtPerformans;

    // =====================================================================
    //  PERFORMANS TESTI: RAM/CPU/depolama/termal + oneriler
    // =====================================================================
    void KurPerformansEkrani()
    {
        var p = ekranlar["performans"];
        var yer = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3 };
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 84));
        yer.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        yer.RowStyles.Add(new RowStyle(SizeType.Absolute, 50));
        p.Controls.Add(yer);

        var kart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey };
        kart.Controls.Add(new Label { Text = "Performans Testi", Font = Tema.FontAltBaslik, AutoSize = true, Location = new Point(14, 8) });
        kart.Controls.Add(new Label { Text = "Telefonu ölçer, neyin kastığını ve neyi etkileyeceğini gösterir.", Font = Tema.FontKucuk, AutoSize = true, Location = new Point(14, 36), Tag = "alt" });
        var sag = new FlowLayoutPanel { Dock = DockStyle.Right, Width = 250, Padding = new Padding(0, 12, 8, 0), WrapContents = false };
        var bTest = new IkincilButon { Text = "Test et", Width = 90, Height = 28 };
        bTest.Click += delegate { PerformansTest(); };
        var bKopyala = new IkincilButon { Text = "Raporu kopyala", Width = 120, Height = 28 };
        bKopyala.Click += delegate { try { Clipboard.SetText(txtPerformans.Text); Toast("Rapor kopyalandı.", Tema.Basari); } catch { } };
        sag.Controls.Add(bTest);
        sag.Controls.Add(bKopyala);
        kart.Controls.Add(sag);
        yer.Controls.Add(kart, 0, 0);

        var raporKart = new KartPanel { Dock = DockStyle.Fill, Margin = new Padding(0, 0, 0, 8), BackColor = Tema.Yuzey, Padding = new Padding(8) };
        txtPerformans = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = Tema.FontMono, BorderStyle = BorderStyle.None, Text = "Cihaz bağlayıp 'Test et' deyin." };
        raporKart.Controls.Add(txtPerformans);
        yer.Controls.Add(raporKart, 0, 1);

        var alt = new FlowLayoutPanel { Dock = DockStyle.Fill, Padding = new Padding(0, 8, 0, 0) };
        var bCache = new VurguButon { Text = "Önbelleği temizle", Width = 130, Height = 28 };
        bCache.Click += delegate { OnbellekleriTemizle(); };
        var bKill = new IkincilButon { Text = "Arka planı durdur", Width = 130, Height = 28 };
        bKill.Click += delegate { ArkaPlaniDurdur(); };
        var bAnim = new IkincilButon { Text = "Animasyonları 0.5x", Width = 140, Height = 28 };
        bAnim.Click += delegate { AnimasyonAyarla(0.5); };
        var bPaket = new IkincilButon { Text = "Paketler ekranı", Width = 120, Height = 28 };
        bPaket.Click += delegate { EkranSec("paketler"); };
        alt.Controls.Add(bCache);
        alt.Controls.Add(bKill);
        alt.Controls.Add(bAnim);
        alt.Controls.Add(bPaket);
        yer.Controls.Add(alt, 0, 2);
    }

    void PerformansTest()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (txtPerformans == null) return;
        Cursor = Cursors.WaitCursor;
        var sb = new StringBuilder();
        try
        {
            string sn = secilen.Serial;
            // ---- bellek ----
            long ramToplam = 0, ramBos = 0, swapToplam = 0, swapBos = 0;
            foreach (var s in RunAdb("-s", sn, "shell", "cat /proc/meminfo"))
            {
                var m = Regex.Match(s ?? "", "^(MemTotal|MemAvailable|SwapTotal|SwapFree):\\s+(\\d+) kB");
                if (!m.Success) continue;
                long v = long.Parse(m.Groups[2].Value) * 1024;
                if (m.Groups[1].Value == "MemTotal") ramToplam = v;
                else if (m.Groups[1].Value == "MemAvailable") ramBos = v;
                else if (m.Groups[1].Value == "SwapTotal") swapToplam = v;
                else swapBos = v;
            }
            sb.AppendLine("=== BELLEK (RAM) ===");
            if (ramToplam > 0)
            {
                sb.AppendLine("Toplam: " + (ramToplam / 1024 / 1024) + " MB   Kullanılabilir: " + (ramBos / 1024 / 1024) + " MB   (" + ((ramToplam - ramBos) * 100 / ramToplam) + "% dolu)");
                sb.AppendLine("Swap/ZRAM: " + (swapToplam / 1024 / 1024) + " MB (boş " + (swapBos / 1024 / 1024) + " MB)");
            }
            bool dusukRam = ramToplam > 0 && ramToplam < 3L * 1024 * 1024 * 1024;
            if (dusukRam) sb.AppendLine(">> DÜŞÜK RAM cihaz (< 3 GB): arka planı sınırlamak en çok burada fark yaratır.");
            sb.AppendLine();

            // ---- CPU ----
            sb.AppendLine("=== İŞLEMCİ (en yoğun süreçler) ===");
            var cpuListe = new List<string>();
            int cpuSay = 0;
            foreach (var s in RunAdb("-s", sn, "shell", "dumpsys cpuinfo"))
            {
                var m = Regex.Match(s ?? "", "^\\s*([\\d.]+)%\\s+\\d+/([^:\\s]+)");
                if (!m.Success) continue;
                string ad = m.Groups[2].Value;
                if (ad.Equals("TOTAL", StringComparison.OrdinalIgnoreCase)) continue;
                sb.AppendLine("  %" + m.Groups[1].Value.PadLeft(4) + "   " + ad);
                if (!cpuListe.Contains(ad)) cpuListe.Add(ad);
                if (++cpuSay >= 6) break;
            }
            if (cpuSay == 0) sb.AppendLine("  okunamadı");
            sb.AppendLine();

            // ---- bellek tüketen uygulamalar ----
            sb.AppendLine("=== BELLEK (en çok tüketen uygulamalar) ===");
            bool bolumBasla = false;
            int memSay = 0;
            foreach (var s in RunAdb("-s", sn, "shell", "dumpsys meminfo"))
            {
                string t = s ?? "";
                if (t.Contains("Total PSS by process")) { bolumBasla = true; continue; }
                if (!bolumBasla) continue;
                var m = Regex.Match(t, "^\\s*([\\d,]+)K:\\s+(\\S+)");
                if (!m.Success) { if (t.Trim().Length == 0 && memSay > 0) break; continue; }
                sb.AppendLine("  " + m.Groups[1].Value + "K   " + m.Groups[2].Value);
                if (!cpuListe.Contains(m.Groups[2].Value)) cpuListe.Add(m.Groups[2].Value);
                if (++memSay >= 6) break;
            }
            if (memSay == 0) sb.AppendLine("  okunamadı");
            sb.AppendLine();

            // ---- depolama ----
            sb.AppendLine("=== DEPOLAMA ===");
            var dfSatir = Shell("df -h /data").Split('\n').FirstOrDefault(x => x.Contains("/data"));
            sb.AppendLine("  " + (dfSatir == null ? "okunamadı" : Regex.Replace(dfSatir.Trim(), "\\s+", " ")));
            sb.AppendLine();

            // ---- termal / pil ----
            sb.AppendLine("=== ISI / PİL ===");
            string sicaklik = "";
            foreach (var s in RunAdb("-s", sn, "shell", "dumpsys thermalservice"))
            {
                var m = Regex.Match(s ?? "", "Temperature\\{mValue=([\\d.]+)");
                if (m.Success) { sicaklik = m.Groups[1].Value + "°C"; break; }
            }
            var batTemp = Regex.Match(Shell("dumpsys battery"), "temperature:\\s*(\\d+)");
            sb.AppendLine("  Termal servis: " + (sicaklik.Length > 0 ? sicaklik : "-") +
                (batTemp.Success ? "   Pil: " + (int.Parse(batTemp.Groups[1].Value) / 10.0).ToString("0.#") + "°C" : ""));
            sb.AppendLine();

            // ---- servis sayısı ----
            int servis = RunAdb("-s", sn, "shell", "dumpsys activity services").Count(x => (x ?? "").Contains("ServiceRecord{"));
            sb.AppendLine("=== SİSTEM ===");
            sb.AppendLine("  Çalışan servis kaydı: " + servis);
            sb.AppendLine();

            // ---- öneriler ----
            sb.AppendLine("=== ÖNERİLER ===");
            if (dusukRam) sb.AppendLine("• Düşük RAM: 'Arka planı durdur' + animasyonları 0.5x yap.");
            sb.AppendLine("• 'Önbelleği temizle' güvenlidir (uygulama verilerine dokunmaz).");
            if (cpuListe.Count > 0)
            {
                var k = Katalog.Liste().FirstOrDefault(x => cpuListe.Any(pr => pr.IndexOf(x.PkgName, StringComparison.OrdinalIgnoreCase) >= 0));
                if (k != null)
                {
                    var etki = Etki.Analiz(new GuiEnt { PkgName = k.PkgName });
                    sb.AppendLine("• Kaynak tüketen katalog paketi: " + k.Label + " - kapatılırsa: " + etki.Seviye +
                        (etki.Servisler.Count > 0 ? " (" + string.Join(", ", etki.Servisler.Take(2).ToArray()) + ")" : ""));
                }
            }
            sb.AppendLine("• Sistem bölümlerine dokunulmaz; tüm işlemler geri alınabilir.");
            txtPerformans.Text = sb.ToString();
        }
        catch (Exception ex) { txtPerformans.Text = "HATA: " + ex.Message; }
        finally { Cursor = Cursors.Default; }
    }

    void OnbellekleriTemizle()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Uygulama önbellekleri temizlensin mi? (Verilere dokunmaz)", "Önbellek temizle", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        var r = Invoke("pm trim-caches 999G");
        Log("Önbellek temizliği: " + (r.Ok ? "tamam" : r.Text));
        Toast(r.Ok ? "Önbellekler temizlendi." : "Temizlenemedi (log).", r.Ok ? Tema.Basari : Tema.Uyari);
        PerformansTest();
    }

    void ArkaPlaniDurdur()
    {
        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }
        if (MessageBox.Show("Arka plan uygulamaları durdurulsun mu? (Sistem yeniden başlatır)", "Arka plan", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes) return;
        RunAdb("-s", secilen.Serial, "shell", "am kill-all");
        Log("Arka plan uygulamaları durduruldu (am kill-all).");
        Toast("Arka plan uygulamaları durduruldu.", Tema.Basari);
        PerformansTest();
    }
}
