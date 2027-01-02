// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Windows.Forms;

// GSMTuner 1.1 - tema ve modern kontroller (C# 5 uyumlu)
static class Tema
{
    public static bool Koyu = false;

    // Goz yormayan, yumusak tonlar: acik temada kagit hissi veren notr mavi-gri,
    // koyu temada saf siyah yerine mavi tonlu komur; vurgular gozu yormayan doygunlukta.
    public static Color Zemin { get { return Koyu ? Color.FromArgb(23, 25, 29) : Color.FromArgb(243, 245, 248); } }
    public static Color Yuzey { get { return Koyu ? Color.FromArgb(32, 35, 41) : Color.White; } }
    public static Color Yuzey2 { get { return Koyu ? Color.FromArgb(42, 46, 54) : Color.FromArgb(233, 237, 243); } }
    public static Color Metin { get { return Koyu ? Color.FromArgb(231, 234, 240) : Color.FromArgb(35, 42, 51); } }
    public static Color AltMetin { get { return Koyu ? Color.FromArgb(154, 164, 178) : Color.FromArgb(102, 112, 125); } }
    public static Color Kenar { get { return Koyu ? Color.FromArgb(51, 57, 69) : Color.FromArgb(217, 223, 232); } }
    public static Color Vurgu { get { return Koyu ? Color.FromArgb(107, 160, 255) : Color.FromArgb(47, 111, 237); } }
    public static Color VurguSoluk { get { return Koyu ? Color.FromArgb(31, 48, 78) : Color.FromArgb(228, 238, 254); } }
    public static Color Basari { get { return Koyu ? Color.FromArgb(76, 195, 138) : Color.FromArgb(46, 158, 91); } }
    public static Color Uyari { get { return Koyu ? Color.FromArgb(224, 169, 62) : Color.FromArgb(185, 121, 15); } }
    public static Color Hata { get { return Koyu ? Color.FromArgb(240, 106, 106) : Color.FromArgb(210, 69, 69); } }

    public static Font FontBaslik { get { return new Font("Segoe UI", 14f, FontStyle.Bold); } }
    public static Font FontAltBaslik { get { return new Font("Segoe UI", 10f, FontStyle.Bold); } }
    public static Font FontGovde { get { return new Font("Segoe UI", 9.5f); } }
    public static Font FontKucuk { get { return new Font("Segoe UI", 8.5f); } }
    public static Font FontMono { get { return new Font("Consolas", 9f); } }
    public static Font FontIkon { get { return new Font("Segoe MDL2 Assets", 11f); } }

    // Glyph yardimcilari (Segoe MDL2 Assets)
    public const string IkonCihaz = "\uE7F4";      // cihaz/telefon benzeri
    public const string IkonPaket = "\uE7B8";      // uygulama listesi
    public const string IkonUygulama = "\uE71D";   // uygulama
    public const string IkonHesap = "\uE77B";      // kisi
    public const string IkonArac = "\uE713";       // ayar/donanim
    public const string IkonLog = "\uE756";        // terminal
    public const string IkonAyar = "\uE713";       // disli
    public const string IkonYenile = "\uE72C";     // yenile
    public const string IkonAra = "\uE721";        // buyutec
    public const string IkonUyari = "\uE7BA";      // uyari
    public const string IkonTamam = "\uE73E";      // onay
    public const string IkonHata = "\uEA39";       // hata
    public const string IkonTelefon = "\uE8EA";    // telefon
    public const string IkonDosya = "\uE8A5";      // dosya
    public const string IkonGeri = "\uE72B";       // geri
    public const string IkonWifi = "\uE701";       // wifi
    public const string IkonKilit = "\uE72E";      // kilit
    public const string IkonKlasor = "\uE8B7";     // klasor
    public const string IkonIndir = "\uE896";      // indir
    public const string IkonGuc = "\uE7E8";        // guc
    public const string IkonKaydet = "\uE74E";     // kaydet
    public const string IkonGecmis = "\uE81C";     // gecmis
    public const string IkonHiz = "\uE945";        // performans/hiz
    public const string IkonDil = "\uE774";        // dil/globe
    public const string IkonDuzenle = "\uE70F";    // duzenle/kalem

    // ---- ayar kaliciligi ----
    public static Dictionary<string, string> Ayarlar = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

    public static void AyarlariYukle(string kok)
    {
        Ayarlar.Clear();
        try
        {
            string yol = Path.Combine(kok, "gui_settings.txt");
            if (!File.Exists(yol)) return;
            foreach (var satir in File.ReadAllLines(yol, Encoding.UTF8))
            {
                int i = satir.IndexOf('=');
                if (i <= 0) continue;
                string k = satir.Substring(0, i).Trim();
                string v = satir.Substring(i + 1).Trim();
                if (k == "tema") Koyu = v == "koyu";
                else Ayarlar[k] = v;
            }
        }
        catch { }
    }

    public static void AyarlariKaydet(string kok)
    {
        try
        {
            var sb = new StringBuilder();
            sb.AppendLine("tema=" + (Koyu ? "koyu" : "acik"));
            foreach (var kv in Ayarlar) sb.AppendLine(kv.Key + "=" + kv.Value);
            File.WriteAllText(Path.Combine(kok, "gui_settings.txt"), sb.ToString(), new UTF8Encoding(false));
        }
        catch { }
    }

    // ---- temayi tum kontrollere uygula ----
    public static void Uygula(Control c)
    {
        if (c is Form)
        {
            c.BackColor = Zemin; c.ForeColor = Metin;
        }
        else if (c is KartPanel)
        {
            c.BackColor = Yuzey; c.ForeColor = Metin;
        }
        else if (c is VurguButon)
        {
            ((VurguButon)c).Temala();
        }
        else if (c is IkincilButon)
        {
            ((IkincilButon)c).Temala();
        }
        else if (c is MenuButon)
        {
            ((MenuButon)c).Temala();
        }
        else if (c is Cip)
        {
            ((Cip)c).Temala();
        }
        else if (c is Rozet)
        {
            ((Rozet)c).Temala();
        }
        else if (c is Button)
        {
            c.Text = Baslik(c.Text);
            c.BackColor = Yuzey2; c.ForeColor = Metin;
        }
        else if (c is TextBox || c is ComboBox || c is ListView || c is ListBox)
        {
            c.BackColor = Yuzey; c.ForeColor = Metin;
        }
        else if (c is Label)
        {
            c.Text = Baslik(c.Text);
            string t = c.Tag as string;
            if (t == "risk") { /* renk DetayGoster11 tarafindan yonetilir */ }
            else if (t == "uyari")
            {
                c.BackColor = Koyu ? Color.FromArgb(54, 45, 18) : Color.FromArgb(255, 250, 230);
                c.ForeColor = Koyu ? Color.FromArgb(255, 210, 120) : Color.FromArgb(140, 40, 20);
            }
            else
            {
                c.BackColor = Color.Transparent;
                c.ForeColor = t == "alt" ? AltMetin : Metin;
            }
        }
        else if (c is RadioButton || c is CheckBox)
        {
            c.ForeColor = Metin;
            c.BackColor = Color.Transparent;
        }
        else if (c is Panel || c is TableLayoutPanel || c is FlowLayoutPanel || c is SplitContainer)
        {
            string t = c.Tag as string;
            c.BackColor = t == "yuzey" ? Yuzey : (t == "yuzey2" ? Yuzey2 : Color.Transparent);
        }
        else if (c is StatusStrip)
        {
            c.BackColor = Yuzey2; c.ForeColor = Metin;
        }
        // Ingilizce seciliyse gorunur metinleri sozlukten gecir (veri metinleri sozlukte yoksa degismez)
        if ((c is Button || c is Label || c is CheckBox || c is RadioButton) && !string.IsNullOrEmpty(c.Text))
            c.Text = Dil.Cevir(c.Text);
        foreach (Control cocuk in c.Controls) Uygula(cocuk);
        if (c is Form) ((Form)c).Invalidate(true);
    }

    public static GraphicsPath Yuvarlak(Rectangle r, int yaricap)
    {
        var p = new GraphicsPath();
        int d = yaricap * 2;
        if (d > r.Width) d = r.Width;
        if (d > r.Height) d = r.Height;
        if (d < 1) d = 1;
        if (r.Width <= 0 || r.Height <= 0)
        {
            p.AddRectangle(new Rectangle(r.X, r.Y, Math.Max(1, r.Width), Math.Max(1, r.Height)));
            return p;
        }
        p.AddArc(r.X, r.Y, d, d, 180, 90);
        p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
        p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
        p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
        p.CloseFigure();
        return p;
    }

    public static Color Karistir(Color a, Color b, double oran)
    {
        return Color.FromArgb(
            (int)Math.Round(a.A + (b.A - a.A) * oran),
            (int)Math.Round(a.R + (b.R - a.R) * oran),
            (int)Math.Round(a.G + (b.G - a.G) * oran),
            (int)Math.Round(a.B + (b.B - a.B) * oran));
    }

    // Baslik bicimlendirmede asla degistirilmeyecek ozel adlar
    static string[] KorunanAdlar = { "skizilisik", "gsmtuner", "opencode", "github", "adb", "twrp" };

    // Basligi guzel bicime cevir: her sozcugun (bastaki noktalama korunarak) ilk harfi buyuk.
    // Korunanlar: yol/URL/adres (/ \ : @), alan adi - paket adi - surum (nokta iceren),
    // ve teknik kimlikler (sayi iceren: model kodu, kod adi, hash).
    public static string Baslik(string s)
    {
        if (string.IsNullOrEmpty(s)) return s;
        var kelimeler = s.Split(' ');
        for (int i = 0; i < kelimeler.Length; i++)
        {
            string k = kelimeler[i];
            if (k.Length == 0) continue;
            var m = Regex.Match(k, "^([^\\p{L}\\p{N}]*)(.*)$");
            string onek = m.Groups[1].Value;
            string govde = m.Groups[2].Value;
            if (govde.Length == 0) continue;
            if (!Regex.IsMatch(govde, "^[a-zçğıöşü]")) continue;
            string kontrol = govde.TrimEnd('.', ',', ';', ':', '!', '?', ')', ']', '}', '\'', '"');
            if (KorunanAdlar.Any(x => string.Equals(x, kontrol, StringComparison.OrdinalIgnoreCase))) continue;
            if (Regex.IsMatch(kontrol, "[\\\\/:@]")) continue;
            if (kontrol.IndexOf('.') >= 0) continue;
            if (Regex.IsMatch(kontrol, "\\d")) continue;
            kelimeler[i] = onek + TurkBuyuk(govde[0]) + govde.Substring(1);
        }
        return string.Join(" ", kelimeler);
    }

    // Turkce buyuk harf: i -> İ, digerleri degismez
    static char TurkBuyuk(char c)
    {
        if (c == 'i') return 'İ';
        return char.ToUpperInvariant(c);
    }

    // Metne gore buton genisligi (ic bosluk dahil, sagda gereksiz bosluk kalmaz)
    public static int CipGenisligi(string metin, Font font)
    {
        return TextRenderer.MeasureText(metin ?? "", font).Width + 26;
    }
}

// Yuvarlatilmis kose kapli kart paneli
class KartPanel : Panel
{
    public int Yaricap = 10;
    public bool Kenarlik = true;

    public KartPanel()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
    }

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Color arka = Tema.Zemin;
        Control p = Parent;
        while (p != null)
        {
            if (p.BackColor != Color.Transparent) { arka = p.BackColor; break; }
            p = p.Parent;
        }
        using (var b = new SolidBrush(arka)) e.Graphics.FillRectangle(b, ClientRectangle);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        Color temel = BackColor == Color.Transparent ? Tema.Yuzey : BackColor;
        using (var yol = Tema.Yuvarlak(r, Yaricap))
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var firca = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
                Tema.Karistir(temel, Tema.Vurgu, 0.05),
                temel,
                LinearGradientMode.Horizontal))
                e.Graphics.FillPath(firca, yol);
            if (Kenarlik)
                using (var k = new Pen(Tema.Kenar))
                    e.Graphics.DrawPath(k, yol);
        }
    }
}

// Bagli cihaz karti: yumusak vurgu gradyani + sol renk seridi (modern, goz yormaz)
class CihazKartPanel : KartPanel
{
    public double VurguOrani = 0.10;
    public int SeritGenisligi = 4;

    protected override void OnPaintBackground(PaintEventArgs e)
    {
        Color arka = Tema.Zemin;
        Control p = Parent;
        while (p != null)
        {
            if (p.BackColor != Color.Transparent) { arka = p.BackColor; break; }
            p = p.Parent;
        }
        using (var b = new SolidBrush(arka)) e.Graphics.FillRectangle(b, ClientRectangle);
        var r = new Rectangle(0, 0, Width - 1, Height - 1);
        using (var yol = Tema.Yuvarlak(r, Yaricap))
        {
            e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
            using (var firca = new LinearGradientBrush(
                new Rectangle(0, 0, Math.Max(1, Width), Math.Max(1, Height)),
                Tema.Karistir(Tema.Yuzey, Tema.Vurgu, VurguOrani),
                Tema.Yuzey,
                LinearGradientMode.Horizontal))
                e.Graphics.FillPath(firca, yol);
            using (var k = new Pen(Tema.Kenar)) e.Graphics.DrawPath(k, yol);
            if (Height > 40)
            {
                using (var firca = new SolidBrush(Tema.Vurgu))
                using (var serit = Tema.Yuvarlak(new Rectangle(0, 16, SeritGenisligi, Height - 32), 2))
                    e.Graphics.FillPath(firca, serit);
            }
        }
    }
}

// Yuvarlatilmis koseli buton tabani
class YuvarlakButon : Button
{
    public int Yaricap = 8;

    protected override void OnResize(EventArgs e)
    {
        base.OnResize(e);
        if (Width > 4 && Height > 4)
        {
            var eski = Region;
            using (var yol = Tema.Yuvarlak(new Rectangle(0, 0, Width, Height), Yaricap))
                Region = new Region(yol);
            if (eski != null) eski.Dispose();
        }
    }
}

// Birincil eylem butonu
class VurguButon : YuvarlakButon
{
    public VurguButon()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Height = 34;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 9.5f, FontStyle.Bold);
        Temala();
    }

    public void Temala()
    {
        Text = Tema.Baslik(Text);
        BackColor = Tema.Vurgu;
        ForeColor = Color.White;
    }
}

// Ikincil eylem butonu
class IkincilButon : YuvarlakButon
{
    public IkincilButon()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 1;
        Height = 32;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 9f);
        Temala();
    }

    public void Temala()
    {
        Text = Tema.Baslik(Text);
        BackColor = Tema.Yuzey2;
        ForeColor = Tema.Metin;
        FlatAppearance.BorderColor = Tema.Kenar;
    }
}

// Sol menu butonu (ikon + metin)
class MenuButon : Button
{
    public bool Aktif;
    public MenuButon()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 0;
        Height = 40;
        TextAlign = ContentAlignment.MiddleLeft;
        Padding = new Padding(14, 0, 0, 0);
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 9.5f);
        Temala();
    }

    public void Temala()
    {
        BackColor = Aktif ? Tema.VurguSoluk : Tema.Yuzey;
        ForeColor = Aktif ? Tema.Vurgu : Tema.Metin;
        if (Aktif) ForeColor = Tema.Vurgu;
    }
}

// Filtre cipi
class Cip : YuvarlakButon
{
    public bool Aktif;
    public Cip()
    {
        FlatStyle = FlatStyle.Flat;
        FlatAppearance.BorderSize = 1;
        Height = 26;
        Cursor = Cursors.Hand;
        Font = new Font("Segoe UI", 8.75f);
        Temala();
    }

    public void Temala()
    {
        BackColor = Aktif ? Tema.Vurgu : Tema.Yuzey;
        ForeColor = Aktif ? Color.White : Tema.Metin;
        FlatAppearance.BorderColor = Aktif ? Tema.Vurgu : Tema.Kenar;
    }
}

// Renkli rozet etiketi
class Rozet : Label
{
    public Color Renk = Tema.AltMetin;

    public Rozet()
    {
        AutoSize = true;
        Font = new Font("Segoe UI", 8f, FontStyle.Bold);
        Padding = new Padding(7, 2, 7, 3);
        Temala();
    }

    public void Ayarla(string metin, Color renk)
    {
        Text = metin; Renk = renk; Temala();
    }

    public void Temala()
    {
        BackColor = Tema.Karistir(Tema.Yuzey, Renk, 0.18);
        ForeColor = Renk;
    }
}

// Yer tutucu metinli arama kutusu
class IpucuKutusu : TextBox
{
    string ipucu = "";
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, string lParam);
    const int EM_SETCUEBANNER = 0x1501;

    public string Ipucu
    {
        get { return ipucu; }
        set
        {
            ipucu = value ?? "";
            if (IsHandleCreated) SendMessage(Handle, EM_SETCUEBANNER, (IntPtr)1, ipucu);
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        if (ipucu.Length > 0) SendMessage(Handle, EM_SETCUEBANNER, (IntPtr)1, ipucu);
    }
}

// Kucuk pil gostergesi (yuzdeye gore dolar; seviye rengi)
class PilKontrol : Control
{
    public int Yuzde = -1;

    public PilKontrol()
    {
        SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        Width = 24;
        Height = 12;
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        var g = e.Graphics;
        g.SmoothingMode = SmoothingMode.AntiAlias;
        Color renk = Tema.Metin;
        if (Yuzde >= 0) renk = Yuzde <= 20 ? Tema.Hata : (Yuzde <= 50 ? Tema.Uyari : Tema.Basari);
        using (var k = new Pen(renk))
        {
            var govde = new Rectangle(0, 1, Width - 5, Height - 2);
            g.DrawRectangle(k, govde);
            if (Yuzde > 0)
            {
                int dolgu = (int)((govde.Width - 4) * Math.Min(100, Yuzde) / 100.0);
                if (dolgu > 0)
                    using (var b = new SolidBrush(renk))
                        g.FillRectangle(b, new Rectangle(govde.X + 2, govde.Y + 2, dolgu, govde.Height - 4));
            }
            using (var b = new SolidBrush(renk))
                g.FillRectangle(b, new Rectangle(Width - 4, Height / 2 - 3, 3, 6));
        }
    }
}

// Bos durum paneli
class BosDurum : Panel
{
    public BosDurum(string ikon, string baslik, string aciklama)
    {
        var lIkon = new Label { Text = ikon, Font = new Font("Segoe MDL2 Assets", 26f), AutoSize = true, ForeColor = Tema.AltMetin, BackColor = Color.Transparent };
        var lBaslik = new Label { Text = Tema.Baslik(baslik), Font = new Font("Segoe UI", 11f, FontStyle.Bold), AutoSize = true, ForeColor = Tema.Metin, BackColor = Color.Transparent };
        var lAciklama = new Label { Text = Tema.Baslik(aciklama), Font = new Font("Segoe UI", 9f), AutoSize = true, ForeColor = Tema.AltMetin, MaximumSize = new Size(420, 0), BackColor = Color.Transparent };
        Controls.Add(lIkon); Controls.Add(lBaslik); Controls.Add(lAciklama);
        Resize += delegate
        {
            int x = Math.Max(8, (Width - 420) / 2);
            int y = Math.Max(8, (Height - 110) / 2);
            lIkon.Location = new Point(x, y);
            lBaslik.Location = new Point(x + 2, y + 48);
            lAciklama.Location = new Point(x + 2, y + 76);
        };
    }
}
