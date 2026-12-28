// SPDX-License-Identifier: GPL-3.0-only
// ROM Zip - ADB No-Auth (GSMTuner icin native C# portu)
// Orijinal arac: AddAdbNoAuth/add_adb_noauth.py (Star7ROM yontemi)
// - ROM zip'in system imajindan /system/build.prop cikarir
// - ro.adb.secure=0, ro.debuggable=1, ro.force.debuggable=1 yapar
// - scripts/build.prop + scripts/adb_patch.sh ekler, updater-script'lere
//   ayni bayt uzunlugunda 4 satirlik ADB blogu ekler
// - Orijinal zip'e dokunmaz: <ad>_ADB-noauth.zip uretir

using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;

// ---------------------------------------------------------------- hata / iptal
class AdbNoAuthHata : Exception
{
    public AdbNoAuthHata(string mesaj) : base(mesaj) { }
}

class AdbNoAuthIptal : Exception
{
    public AdbNoAuthIptal() : base("Iptal edildi") { }
}

// ---------------------------------------------------------------- CRC32 (zlib)
static class AdbNoAuthCrc
{
    static readonly uint[] Tablo = TabloYap();

    static uint[] TabloYap()
    {
        var t = new uint[256];
        for (uint i = 0; i < 256; i++)
        {
            uint c = i;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? (0xEDB88320u ^ (c >> 1)) : (c >> 1);
            t[i] = c;
        }
        return t;
    }

    public static uint Hesapla(byte[] veri, int konum, int uzunluk)
    {
        return Guncelle(0, veri, konum, uzunluk);
    }

    public static uint Guncelle(uint crc, byte[] veri, int konum, int uzunluk)
    {
        uint c = crc ^ 0xFFFFFFFFu;
        for (int i = 0; i < uzunluk; i++)
            c = Tablo[(c ^ veri[konum + i]) & 0xFF] ^ (c >> 8);
        return c ^ 0xFFFFFFFFu;
    }
}

// ---------------------------------------------------------------- Brotli (brotlidec.dll)
static class AdbBrotli
{
    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr BrotliDecoderCreateInstance(IntPtr allocFunc, IntPtr freeFunc, IntPtr opaque);

    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void BrotliDecoderDestroyInstance(IntPtr state);

    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int BrotliDecoderDecompressStream(IntPtr state, ref UIntPtr availableIn, ref IntPtr nextIn,
        ref UIntPtr availableOut, ref IntPtr nextOut, out UIntPtr totalOut);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern IntPtr LoadLibrary(string lpFileName);

    [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SetDllDirectory(string lpPathName);

    static bool yuklendi, denendi;

    public static bool Hazirla()
    {
        if (yuklendi) return true;
        if (denendi) return yuklendi;
        denendi = true;
        try
        {
            string dizin = Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location);
            string yerel = Path.Combine(dizin, "brotlidec.dll");
            if (File.Exists(yerel))
            {
                SetDllDirectory(dizin);
                if (LoadLibrary(yerel) != IntPtr.Zero) { yuklendi = true; return true; }
            }
            // Gomulu kaynaklardan gecici klasore cikar (exe tek basina tasinabilsin)
            string tmp = Path.Combine(Path.GetTempPath(), "GSMTuner_brotli");
            Directory.CreateDirectory(tmp);
            string cMon = Path.Combine(tmp, "brotlicommon.dll");
            string cDec = Path.Combine(tmp, "brotlidec.dll");
            if (Cikar("brotlicommon.dll", cMon) && Cikar("brotlidec.dll", cDec))
            {
                SetDllDirectory(tmp);
                LoadLibrary(cMon);
                if (LoadLibrary(cDec) != IntPtr.Zero) { yuklendi = true; return true; }
            }
        }
        catch { }
        return yuklendi;
    }

    static bool Cikar(string ad, string yol)
    {
        try
        {
            using (Stream s = Assembly.GetExecutingAssembly().GetManifestResourceStream(ad))
            {
                if (s == null) return false;
                try { if (File.Exists(yol) && new FileInfo(yol).Length == s.Length) return true; }
                catch { }
                string gecici = yol + "." + Guid.NewGuid().ToString("N").Substring(0, 8) + ".tmp";
                try
                {
                    using (var fs = File.Create(gecici)) s.CopyTo(fs);
                    if (File.Exists(yol)) { try { File.Delete(yol); } catch { } }
                    File.Move(gecici, yol);
                }
                catch
                {
                    try { if (File.Exists(gecici)) File.Delete(gecici); } catch { }
                }
                return File.Exists(yol);
            }
        }
        catch { return false; }
    }

    public static AdbBrotliAkis Olustur()
    {
        if (!Hazirla())
            throw new AdbNoAuthHata("Brotli kutuphanesi (brotlidec.dll) yuklenemedi. Bu ROM system.new.dat.br kullaniyor; brotli dosyalari exe yaninda veya gomulu olmalidir.");
        return new AdbBrotliAkis();
    }
}

class AdbBrotliAkis : IDisposable
{
    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern IntPtr BrotliDecoderCreateInstance(IntPtr allocFunc, IntPtr freeFunc, IntPtr opaque);

    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern void BrotliDecoderDestroyInstance(IntPtr state);

    [DllImport("brotlidec.dll", CallingConvention = CallingConvention.Cdecl)]
    static extern int BrotliDecoderDecompressStream(IntPtr state, ref UIntPtr availableIn, ref IntPtr nextIn,
        ref UIntPtr availableOut, ref IntPtr nextOut, out UIntPtr totalOut);

    const int GirisBoyut = 1024 * 1024;
    const int CikisBoyut = 4 * 1024 * 1024;

    IntPtr durum, girisTampon, cikisTampon;
    readonly byte[] cikisYonetim = new byte[CikisBoyut];

    public bool Tamamlandi;

    public AdbBrotliAkis()
    {
        durum = BrotliDecoderCreateInstance(IntPtr.Zero, IntPtr.Zero, IntPtr.Zero);
        if (durum == IntPtr.Zero) throw new AdbNoAuthHata("Brotli decoder olusturulamadi");
        girisTampon = Marshal.AllocHGlobal(GirisBoyut);
        cikisTampon = Marshal.AllocHGlobal(CikisBoyut);
    }

    // Sikistirilmis parcayi besler; acilan her parcayi cikti(byte[] tampon, int uzunluk) ile bildirir.
    public void Besle(byte[] veri, int uzunluk, Action<byte[], int> cikti)
    {
        int konum = 0, kalan = uzunluk;
        while (kalan > 0)
        {
            if (Tamamlandi) return;
            int parca = Math.Min(kalan, GirisBoyut);
            Marshal.Copy(veri, konum, girisTampon, parca);
            konum += parca;
            kalan -= parca;
            UIntPtr availIn = new UIntPtr((ulong)parca);
            IntPtr nextIn = girisTampon;
            while (true)
            {
                UIntPtr availOut = new UIntPtr((ulong)CikisBoyut);
                IntPtr nextOut = cikisTampon;
                UIntPtr toplam;
                int r = BrotliDecoderDecompressStream(durum, ref availIn, ref nextIn, ref availOut, ref nextOut, out toplam);
                int uretilen = CikisBoyut - (int)availOut.ToUInt64();
                if (uretilen > 0)
                {
                    Marshal.Copy(cikisTampon, cikisYonetim, 0, uretilen);
                    cikti(cikisYonetim, uretilen);
                }
                if (r == 0) throw new AdbNoAuthHata("Brotli acma hatasi (bozuk akis)");
                if (r == 1) { Tamamlandi = true; return; }
                if (r == 2) break; // daha fazla girdi gerekli
                // r == 3: daha fazla cikti alani gerekli -> dongu devam
            }
        }
    }

    public void Dispose()
    {
        if (durum != IntPtr.Zero) { BrotliDecoderDestroyInstance(durum); durum = IntPtr.Zero; }
        if (girisTampon != IntPtr.Zero) { Marshal.FreeHGlobal(girisTampon); girisTampon = IntPtr.Zero; }
        if (cikisTampon != IntPtr.Zero) { Marshal.FreeHGlobal(cikisTampon); cikisTampon = IntPtr.Zero; }
    }
}

// ---------------------------------------------------------------- sabitler
static class AdbNoAuthSabitler
{
    public const string SonEk = "_ADB-noauth";

    public const string AnkorSatiri = "ui_print(\"Executing post-install tasks...\");";
    public const string YedekOnceSatiri = "ui_print(\"Cleaning up...\");";
    public const string BosSatiri = "ui_print(\" \");";

    public static readonly string[] EkleSatirlari = {
        "ui_print(\"Enabling ADB without authorization dialog...\");",
        "package_extract_file(\"scripts/build.prop\", \"/tmp/build.prop\");",
        "package_extract_file(\"scripts/adb_patch.sh\", \"/tmp/adb_patch.sh\");",
        "run_program(\"/sbin/sh\", \"/tmp/adb_patch.sh\");"
    };

    public static readonly string[] UpdaterAdlari = {
        "updater-script",
        "META-INF/com/google/android/updater-script"
    };

    public static readonly string[] PropAnahtarlari = { "ro.adb.secure", "ro.debuggable", "ro.force.debuggable" };
    public static readonly string[] PropDegerleri = { "0", "1", "1" };

    // Referans Star7ROM zip'indeki scripts/adb_patch.sh (748 bayt)
    public static readonly byte[] PatchSh = new UTF8Encoding(false).GetBytes(
        "#!/sbin/sh\n" +
        "# Touchless ADB patch: writes modified build.prop into the system partition\n" +
        "# (ro.adb.secure=0 + ro.debuggable=1 -> adb connects without authorization dialog)\n" +
        "export PATH=/sbin:/system/bin:/bin\n" +
        "SYS=/dev/block/by-name/system\n" +
        "M=/tmp/sys_mnt\n" +
        "\n" +
        "umount /system_root 2>/dev/null\n" +
        "umount /system 2>/dev/null\n" +
        "umount $M 2>/dev/null\n" +
        "mkdir -p $M\n" +
        "\n" +
        "if mount -t ext4 -o rw $SYS $M; then\n" +
        "    F=$M/system/build.prop\n" +
        "    if [ -f \"$F\" ]; then\n" +
        "        cat /tmp/build.prop > $F\n" +
        "    fi\n" +
        "    sync\n" +
        "    umount $M\n" +
        "else\n" +
        "    # fallback: system already mounted somewhere\n" +
        "    for P in /system_root /system /mnt/system; do\n" +
        "        if [ -f $P/system/build.prop ]; then\n" +
        "            cat /tmp/build.prop > $P/system/build.prop\n" +
        "            sync\n" +
        "        fi\n" +
        "    done\n" +
        "fi\n" +
        "exit 0\n");

    public static string CiktiYolu(string kaynak)
    {
        string tam = Path.GetFullPath(kaynak);
        return Path.Combine(Path.GetDirectoryName(tam), Path.GetFileNameWithoutExtension(tam) + SonEk + ".zip");
    }
}

// ---------------------------------------------------------------- kucuk yardimcilar
static class AdbBayt
{
    public static ushort U16(byte[] b, int o) { return (ushort)(b[o] | (b[o + 1] << 8)); }
    public static uint U32(byte[] b, int o) { return (uint)(b[o] | (b[o + 1] << 8) | (b[o + 2] << 16) | (b[o + 3] << 24)); }
    public static ulong U64(byte[] b, int o) { return (ulong)U32(b, o) | ((ulong)U32(b, o + 4) << 32); }
    public static void PutU16(byte[] b, int o, int v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); }
    public static void PutU32(byte[] b, int o, uint v) { b[o] = (byte)v; b[o + 1] = (byte)(v >> 8); b[o + 2] = (byte)(v >> 16); b[o + 3] = (byte)(v >> 24); }
    public static void PutU64(byte[] b, int o, ulong v) { PutU32(b, o, (uint)v); PutU32(b, o + 4, (uint)(v >> 32)); }

    public static void OkuTam(Stream s, byte[] hedef, int konum, int uzunluk)
    {
        int alinan = 0;
        while (alinan < uzunluk)
        {
            int n = s.Read(hedef, konum + alinan, uzunluk - alinan);
            if (n <= 0) throw new AdbNoAuthHata("Beklenmedik dosya sonu (eksik okuma)");
            alinan += n;
        }
    }

    public static byte[] OkuTam(Stream s, int uzunluk)
    {
        byte[] b = new byte[uzunluk];
        OkuTam(s, b, 0, uzunluk);
        return b;
    }

    public static byte[] OkuKonum(Stream s, long konum, int uzunluk)
    {
        s.Seek(konum, SeekOrigin.Begin);
        return OkuTam(s, uzunluk);
    }

    public static bool Icerir(byte[] veri, int konum, int uzunluk, byte[] aranan)
    {
        int son = konum + uzunluk - aranan.Length;
        for (int i = konum; i <= son; i++)
        {
            bool esit = true;
            for (int k = 0; k < aranan.Length; k++)
                if (veri[i + k] != aranan[k]) { esit = false; break; }
            if (esit) return true;
        }
        return false;
    }

    public static bool Icerir(byte[] veri, byte[] aranan) { return Icerir(veri, 0, veri.Length, aranan); }

    public static int Bul(byte[] veri, int konum, int uzunluk, byte[] aranan)
    {
        int son = konum + uzunluk - aranan.Length;
        for (int i = konum; i <= son; i++)
        {
            bool esit = true;
            for (int k = 0; k < aranan.Length; k++)
                if (veri[i + k] != aranan[k]) { esit = false; break; }
            if (esit) return i;
        }
        return -1;
    }
}

// ---------------------------------------------------------------- ZIP (manuel, zip64)
class AdbZipGirdi
{
    public string Ad;
    public ushort Bayrak, Yontem, Saat, Tarih;
    public uint Crc, DisAttr;
    public long Sikistirilmis, Acilmis, YerelBaslik, CdKonum;
    public byte[] CdHam;
}

class AdbZipDizini
{
    public List<AdbZipGirdi> Girdiler = new List<AdbZipGirdi>();
    public long CdBaslangic, CdBoyut, EocdKonum;
    public bool Zip64;

    public AdbZipGirdi Bul(string ad)
    {
        foreach (var g in Girdiler) if (g.Ad == ad) return g;
        return null;
    }

    public bool Var(string ad) { return Bul(ad) != null; }

    public static AdbZipDizini Oku(string yol)
    {
        using (var fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
            return Oku(fs);
    }

    public static AdbZipDizini Oku(FileStream fs)
    {
        var d = new AdbZipDizini();
        {
            long uzunluk = fs.Length;
            if (uzunluk < 22) throw new AdbNoAuthHata("Zip dosyasi cok kucuk");
            int oku = (int)Math.Min(uzunluk, 65557 + 76);
            byte[] kuyruk = AdbBayt.OkuKonum(fs, uzunluk - oku, oku);
            int eocd = -1, yedekEocd = -1;
            for (int i = oku - 22; i >= 0; i--)
            {
                if (AdbBayt.U32(kuyruk, i) == 0x06054B50u)
                {
                    int yorum = AdbBayt.U16(kuyruk, i + 20);
                    if (i + 22 + yorum == oku) { eocd = i; break; }
                    if (yedekEocd < 0 && i + 22 + yorum <= oku) yedekEocd = i;
                }
            }
            if (eocd < 0) eocd = yedekEocd;
            if (eocd < 0) throw new AdbNoAuthHata("Zip merkezi dizini (EOCD) bulunamadi");
            long eocdKonum = uzunluk - oku + eocd;
            long toplamGirdi = AdbBayt.U16(kuyruk, eocd + 10);
            long cdBoyut = AdbBayt.U32(kuyruk, eocd + 12);
            long cdBas = AdbBayt.U32(kuyruk, eocd + 16);
            bool zip64 = false;
            bool gerek = toplamGirdi == 0xFFFF || cdBoyut == 0xFFFFFFFFL || cdBas == 0xFFFFFFFFL;
            if (eocdKonum >= 20)
            {
                byte[] loc = AdbBayt.OkuKonum(fs, eocdKonum - 20, 20);
                if (AdbBayt.U32(loc, 0) == 0x07064B50u)
                {
                    zip64 = true;
                    long z64 = (long)AdbBayt.U64(loc, 8);
                    if (z64 >= 0 && z64 + 56 <= uzunluk)
                    {
                        byte[] z = AdbBayt.OkuKonum(fs, z64, 56);
                        if (AdbBayt.U32(z, 0) == 0x06064B50u)
                        {
                            toplamGirdi = (long)AdbBayt.U64(z, 32);
                            cdBoyut = (long)AdbBayt.U64(z, 40);
                            cdBas = (long)AdbBayt.U64(z, 48);
                        }
                    }
                }
            }
            if (gerek && !zip64) throw new AdbNoAuthHata("Zip64 bilgisi bulunamadi");
            if (cdBoyut < 0 || cdBoyut > 512L * 1024 * 1024) throw new AdbNoAuthHata("Zip merkezi dizini beklenmedik boyutta: " + cdBoyut);
            byte[] cd = AdbBayt.OkuKonum(fs, cdBas, (int)cdBoyut);
            d.CdBaslangic = cdBas; d.CdBoyut = cdBoyut; d.EocdKonum = eocdKonum; d.Zip64 = zip64;
            int p = 0;
            while (p + 46 <= cd.Length)
            {
                if (AdbBayt.U32(cd, p) != 0x02014B50u) throw new AdbNoAuthHata("Zip merkezi dizin kaydi gecersiz (offset " + p + ")");
                var g = new AdbZipGirdi();
                g.Bayrak = AdbBayt.U16(cd, p + 8);
                g.Yontem = AdbBayt.U16(cd, p + 10);
                g.Saat = AdbBayt.U16(cd, p + 12);
                g.Tarih = AdbBayt.U16(cd, p + 14);
                g.Crc = AdbBayt.U32(cd, p + 16);
                long cs = AdbBayt.U32(cd, p + 20);
                long us = AdbBayt.U32(cd, p + 24);
                int nl = AdbBayt.U16(cd, p + 28);
                int el = AdbBayt.U16(cd, p + 30);
                int cl = AdbBayt.U16(cd, p + 32);
                int ds = AdbBayt.U16(cd, p + 34);
                g.DisAttr = AdbBayt.U32(cd, p + 38);
                long lo = AdbBayt.U32(cd, p + 42);
                int kayit = 46 + nl + el + cl;
                if (p + kayit > cd.Length) throw new AdbNoAuthHata("Zip merkezi dizin kaydi kesik");
                g.Ad = Encoding.UTF8.GetString(cd, p + 46, nl);
                if (cs == 0xFFFFFFFFL || us == 0xFFFFFFFFL || lo == 0xFFFFFFFFL || ds == 0xFFFF)
                {
                    int ep = p + 46 + nl, ee = ep + el;
                    while (ep + 4 <= ee)
                    {
                        int id = AdbBayt.U16(cd, ep);
                        int boy = AdbBayt.U16(cd, ep + 2);
                        ep += 4;
                        if (id == 1)
                        {
                            int q = ep;
                            if (us == 0xFFFFFFFFL && q + 8 <= ep + boy) { us = (long)AdbBayt.U64(cd, q); q += 8; }
                            if (cs == 0xFFFFFFFFL && q + 8 <= ep + boy) { cs = (long)AdbBayt.U64(cd, q); q += 8; }
                            if (lo == 0xFFFFFFFFL && q + 8 <= ep + boy) { lo = (long)AdbBayt.U64(cd, q); q += 8; }
                        }
                        ep += boy;
                    }
                }
                g.Sikistirilmis = cs; g.Acilmis = us; g.YerelBaslik = lo;
                g.CdKonum = cdBas + p;
                g.CdHam = new byte[kayit];
                Buffer.BlockCopy(cd, p, g.CdHam, 0, kayit);
                d.Girdiler.Add(g);
                p += kayit;
            }
        }
        return d;
    }
}

// Zip icindeki tek bir girdinin sinirli okuma akisi (FileStream'i kapatmaz)
class AdbParcaAkis : Stream
{
    readonly FileStream fs;
    readonly long bas, uzunluk;
    long konum;

    public AdbParcaAkis(FileStream fs, long bas, long uzunluk) { this.fs = fs; this.bas = bas; this.uzunluk = uzunluk; }

    public override bool CanRead { get { return true; } }
    public override bool CanSeek { get { return false; } }
    public override bool CanWrite { get { return false; } }
    public override long Length { get { return uzunluk; } }
    public override long Position { get { return konum; } set { throw new NotSupportedException(); } }
    public override void Flush() { }

    public override int Read(byte[] tampon, int offset, int sayi)
    {
        long kalan = uzunluk - konum;
        if (kalan <= 0) return 0;
        if (sayi > kalan) sayi = (int)kalan;
        fs.Seek(bas + konum, SeekOrigin.Begin);
        int n = fs.Read(tampon, offset, sayi);
        if (n > 0) konum += n;
        return n;
    }

    public override long Seek(long hedef, SeekOrigin koken) { throw new NotSupportedException(); }
    public override void SetLength(long deger) { throw new NotSupportedException(); }
    public override void Write(byte[] tampon, int offset, int sayi) { throw new NotSupportedException(); }
}

// ZIP okuyucu: merkezi dizin + yerel basliktan dogrudan akis (zip64 ve data descriptor destekler)
class AdbZipOkuyucu : IDisposable
{
    public FileStream Fs;
    public AdbZipDizini Dizin;
    public string Yol;

    public AdbZipOkuyucu(string yol)
    {
        Yol = yol;
        Fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        try { Dizin = AdbZipDizini.Oku(Fs); }
        catch { try { Fs.Dispose(); } catch { } Fs = null; throw; }
    }

    public void Dispose()
    {
        if (Fs != null) { try { Fs.Dispose(); } catch { } Fs = null; }
    }

    public Stream Akis(AdbZipGirdi g)
    {
        if (g == null) throw new AdbNoAuthHata("Zip girdisi bulunamadi");
        if (g.YerelBaslik < 0 || g.YerelBaslik + 30 > Fs.Length)
            throw new AdbNoAuthHata(g.Ad + ": yerel baslik konumu gecersiz");
        byte[] lh = AdbBayt.OkuKonum(Fs, g.YerelBaslik, 30);
        if (AdbBayt.U32(lh, 0) != 0x04034B50u)
            throw new AdbNoAuthHata(g.Ad + ": yerel baslik imzasi gecersiz");
        int nlen = AdbBayt.U16(lh, 26);
        int elen = AdbBayt.U16(lh, 28);
        long veri = g.YerelBaslik + 30 + nlen + elen;
        if (veri < 0 || veri + g.Sikistirilmis > Fs.Length)
            throw new AdbNoAuthHata(g.Ad + ": sikistirilmis veri dosya sinirini asiyor");
        var sinirli = new AdbParcaAkis(Fs, veri, g.Sikistirilmis);
        if (g.Yontem == 0) return sinirli;
        if (g.Yontem == 8) return new DeflateStream(sinirli, CompressionMode.Decompress, true);
        throw new AdbNoAuthHata(g.Ad + ": desteklenmeyen zip sikistirma yontemi (" + g.Yontem + ")");
    }

    public byte[] Oku(AdbZipGirdi g)
    {
        if (g == null) throw new AdbNoAuthHata("Zip girdisi bulunamadi");
        if (g.Acilmis < 0 || g.Acilmis > 64L * 1024 * 1024)
            throw new AdbNoAuthHata(g.Ad + ": zip girdisi okumak icin cok buyuk (" + g.Acilmis + " bayt)");
        byte[] veri = new byte[g.Acilmis];
        using (var s = Akis(g))
        {
            int alinan = 0;
            while (alinan < veri.Length)
            {
                int n = s.Read(veri, alinan, veri.Length - alinan);
                if (n <= 0) break;
                alinan += n;
            }
            if (alinan != veri.Length)
                throw new AdbNoAuthHata(g.Ad + ": zip girdisi kesik (" + alinan + " / " + veri.Length + " bayt)");
        }
        if (AdbNoAuthCrc.Hesapla(veri, 0, veri.Length) != g.Crc)
            throw new AdbNoAuthHata(g.Ad + ": zip girdisi CRC uyusmuyor (bozuk zip)");
        return veri;
    }

    public byte[] Oku(string ad)
    {
        AdbZipGirdi g = Dizin.Bul(ad);
        if (g == null) throw new AdbNoAuthHata("Zip girdisi bulunamadi: " + ad);
        return Oku(g);
    }
}

// ---------------------------------------------------------------- ilerleme / iptal
class AdbIlerleme
{
    readonly Action<double, string> cb;
    double son = -1.0;
    public AdbIlerleme(Action<double, string> geriBildirim) { cb = geriBildirim; }

    public void Bildir(double oran, string metin)
    {
        if (oran < 0) oran = 0;
        if (oran > 1) oran = 1;
        son = oran;
        if (cb != null) cb(oran, metin ?? "");
    }

    // Sik ilerleme guncellemelerini seyrelt (>= %0.5 fark)
    public void Kismi(double oran)
    {
        if (oran < 0) oran = 0;
        if (oran > 1) oran = 1;
        if (son < 0 || oran - son >= 0.005 || oran >= 1.0)
        {
            son = oran;
            if (cb != null) cb(oran, "");
        }
    }

    public static void Kontrol(Func<bool> iptal)
    {
        if (iptal != null && iptal()) throw new AdbNoAuthIptal();
    }
}

// ---------------------------------------------------------------- updater-script yamasi
static class AdbUpdaterScript
{
    public static bool TusIstemiSatiriMi(string satir)
    {
        string s = satir.Trim();
        if (s.Length == 0) return false;
        string low = s.ToLowerInvariant();
        if (low.IndexOf("getevent", StringComparison.Ordinal) >= 0) return true;
        if (Regex.IsMatch(low, @"\bkey_(?:volumeup|volumedown|volume_up|volume_down|power)\b")) return true;
        if (low.IndexOf("keyevent", StringComparison.Ordinal) >= 0
            && (low.IndexOf("while", StringComparison.Ordinal) >= 0 || low.IndexOf("sleep", StringComparison.Ordinal) >= 0 || low.IndexOf("repeat", StringComparison.Ordinal) >= 0)) return true;
        if (low.IndexOf("ui_print", StringComparison.Ordinal) >= 0)
        {
            if (low.IndexOf("volume", StringComparison.Ordinal) >= 0
                && (low.IndexOf("press", StringComparison.Ordinal) >= 0 || low.IndexOf("hold", StringComparison.Ordinal) >= 0 || low.IndexOf("button", StringComparison.Ordinal) >= 0)) return true;
            if (low.IndexOf("press", StringComparison.Ordinal) >= 0
                && (low.IndexOf("volume", StringComparison.Ordinal) >= 0 || low.IndexOf("power", StringComparison.Ordinal) >= 0 || low.IndexOf("button", StringComparison.Ordinal) >= 0 || low.IndexOf("key", StringComparison.Ordinal) >= 0)) return true;
            if (low.IndexOf("hold", StringComparison.Ordinal) >= 0 && low.IndexOf("volume", StringComparison.Ordinal) >= 0) return true;
            if (low.IndexOf("ses", StringComparison.Ordinal) >= 0
                && (low.IndexOf("tuş", StringComparison.Ordinal) >= 0 || low.IndexOf("tus", StringComparison.Ordinal) >= 0 || low.IndexOf("bas", StringComparison.Ordinal) >= 0
                    || low.IndexOf("artır", StringComparison.Ordinal) >= 0 || low.IndexOf("artir", StringComparison.Ordinal) >= 0)) return true;
        }
        return false;
    }

    static List<string> SatirlaraBol(string metin)
    {
        var liste = new List<string>();
        int bas = 0;
        for (int i = 0; i < metin.Length; i++)
        {
            char c = metin[i];
            if (c == '\n') { liste.Add(metin.Substring(bas, i - bas + 1)); bas = i + 1; }
            else if (c == '\r' && (i + 1 >= metin.Length || metin[i + 1] != '\n')) { liste.Add(metin.Substring(bas, i - bas + 1)); bas = i + 1; }
        }
        if (bas < metin.Length) liste.Add(metin.Substring(bas));
        return liste;
    }

    static int SatirBul(List<string> satirlar, string hedef)
    {
        for (int i = 0; i < satirlar.Count; i++) if (satirlar[i].Trim() == hedef) return i;
        return -1;
    }

    public static int TusIstemiSay(byte[] orig)
    {
        try
        {
            string metin = new UTF8Encoding(false, true).GetString(orig);
            int say = 0;
            foreach (var s in SatirlaraBol(metin)) if (TusIstemiSatiriMi(s)) say++;
            return say;
        }
        catch { return 0; }
    }

    public static byte[] Yamala(byte[] orig, string ad, bool tusIstemiKaldir, out int kaldirilanSatir, out List<string> ornekler)
    {
        string metin;
        try { metin = new UTF8Encoding(false, true).GetString(orig); }
        catch { throw new AdbNoAuthHata(ad + ": updater-script UTF-8 degil"); }
        if (metin.IndexOf("Enabling ADB without authorization dialog...", StringComparison.Ordinal) >= 0
            || metin.IndexOf("/tmp/adb_patch.sh", StringComparison.Ordinal) >= 0)
            throw new AdbNoAuthHata(ad + ": zaten ADB no-auth blogu iceriyor");

        string nl = metin.IndexOf("\r\n", StringComparison.Ordinal) >= 0 ? "\r\n" : "\n";
        List<string> satirlar = SatirlaraBol(metin);
        kaldirilanSatir = 0;
        ornekler = new List<string>();
        if (tusIstemiKaldir)
        {
            var kalan = new List<string>();
            foreach (var s in satirlar)
            {
                if (TusIstemiSatiriMi(s))
                {
                    kaldirilanSatir++;
                    if (ornekler.Count < 4) ornekler.Add(s.Trim());
                }
                else kalan.Add(s);
            }
            satirlar = kalan;
        }

        var eklenecek = new List<string>();
        foreach (var e in AdbNoAuthSabitler.EkleSatirlari) eklenecek.Add(e + nl);

        int ankor = SatirBul(satirlar, AdbNoAuthSabitler.AnkorSatiri);
        var yeni = new List<string>();
        if (ankor >= 0)
        {
            yeni.AddRange(satirlar.GetRange(0, ankor + 1));
            yeni.AddRange(eklenecek);
            yeni.AddRange(satirlar.GetRange(ankor + 1, satirlar.Count - ankor - 1));
        }
        else
        {
            int once = SatirBul(satirlar, AdbNoAuthSabitler.YedekOnceSatiri);
            if (once >= 0)
            {
                yeni.AddRange(satirlar.GetRange(0, once));
                yeni.AddRange(eklenecek);
                yeni.AddRange(satirlar.GetRange(once, satirlar.Count - once));
            }
            else
            {
                yeni.AddRange(satirlar);
                if (yeni.Count > 0)
                {
                    string sonSatir = yeni[yeni.Count - 1];
                    if (!sonSatir.EndsWith("\n") && !sonSatir.EndsWith("\r")) yeni[yeni.Count - 1] = sonSatir + nl;
                }
                yeni.AddRange(eklenecek);
            }
        }

        var kodlayici = new UTF8Encoding(false);
        string yeniMetin = string.Concat(yeni);
        byte[] yeniBayt = kodlayici.GetBytes(yeniMetin);
        string bos = AdbNoAuthSabitler.BosSatiri + nl;
        while (yeniBayt.Length > orig.Length)
        {
            int idx = yeniMetin.IndexOf(bos, StringComparison.Ordinal);
            if (idx < 0) break; // yeterli bos satir yoksa boyut buyuyebilir (zip yeniden yaziliyor)
            yeniMetin = yeniMetin.Remove(idx, bos.Length);
            yeniBayt = kodlayici.GetBytes(yeniMetin);
        }
        byte[] sonSatirBayt = kodlayici.GetBytes(AdbNoAuthSabitler.EkleSatirlari[3]);
        if (AdbBayt.Bul(yeniBayt, 0, yeniBayt.Length, sonSatirBayt) < 0)
            throw new AdbNoAuthHata(ad + ": eklenen ADB blogu dogrulanamadi");
        if (yeniBayt.Length >= orig.Length) return yeniBayt;
        byte[] sonuc = new byte[orig.Length];
        Buffer.BlockCopy(yeniBayt, 0, sonuc, 0, yeniBayt.Length);
        for (int i = yeniBayt.Length; i < sonuc.Length; i++) sonuc[i] = 0x20;
        return sonuc;
    }
}

// ---------------------------------------------------------------- build.prop yamasi
static class AdbBuildProp
{
    static List<byte[]> SatirlaraBol(byte[] veri)
    {
        var liste = new List<byte[]>();
        int bas = 0;
        for (int i = 0; i < veri.Length; i++)
        {
            if (veri[i] == (byte)'\n') { byte[] s = new byte[i - bas + 1]; Buffer.BlockCopy(veri, bas, s, 0, s.Length); liste.Add(s); bas = i + 1; }
            else if (veri[i] == (byte)'\r' && (i + 1 >= veri.Length || veri[i + 1] != (byte)'\n')) { byte[] s = new byte[i - bas + 1]; Buffer.BlockCopy(veri, bas, s, 0, s.Length); liste.Add(s); bas = i + 1; }
        }
        if (bas < veri.Length) { byte[] s = new byte[veri.Length - bas]; Buffer.BlockCopy(veri, bas, s, 0, s.Length); liste.Add(s); }
        return liste;
    }

    public static Dictionary<string, string> Bilgi(byte[] veri)
    {
        var info = new Dictionary<string, string>();
        string[] istenen = { "ro.product.system.model", "ro.product.system.device", "ro.product.system.name", "ro.build.display.id", "ro.adb.secure", "ro.debuggable", "ro.force.debuggable" };
        string metin = new UTF8Encoding(false).GetString(veri);
        foreach (string ham in metin.Split('\n'))
        {
            string satir = ham.TrimEnd('\r');
            if (satir.IndexOf('=') < 0 || satir.TrimStart().StartsWith("#")) continue;
            int e = satir.IndexOf('=');
            string k = satir.Substring(0, e), v = satir.Substring(e + 1);
            foreach (var iste in istenen) if (iste == k) { info[k] = v; break; }
        }
        return info;
    }

    public static byte[] Yamala(byte[] veri, out Dictionary<string, string> bilgi, out List<string> eklenenler)
    {
        var bulunan = new List<string>();
        var cikti = new MemoryStream(veri.Length + 128);
        foreach (var satir in SatirlaraBol(veri))
        {
            int icerikUz = satir.Length;
            while (icerikUz > 0 && (satir[icerikUz - 1] == (byte)'\n' || satir[icerikUz - 1] == (byte)'\r')) icerikUz--;
            int esit = -1;
            for (int i = 0; i < icerikUz; i++) if (satir[i] == (byte)'=') { esit = i; break; }
            string eslesen = null;
            if (esit >= 0)
            {
                for (int k = 0; k < AdbNoAuthSabitler.PropAnahtarlari.Length; k++)
                {
                    byte[] kb = Encoding.ASCII.GetBytes(AdbNoAuthSabitler.PropAnahtarlari[k]);
                    if (kb.Length != esit) continue;
                    bool esitMi = true;
                    for (int j = 0; j < kb.Length; j++) if (satir[j] != kb[j]) { esitMi = false; break; }
                    if (esitMi) { eslesen = AdbNoAuthSabitler.PropAnahtarlari[k]; break; }
                }
            }
            if (eslesen != null)
            {
                string deger = AdbNoAuthSabitler.PropDegerleri[Array.IndexOf(AdbNoAuthSabitler.PropAnahtarlari, eslesen)];
                cikti.Write(satir, 0, esit + 1);
                byte[] db = Encoding.ASCII.GetBytes(deger);
                cikti.Write(db, 0, db.Length);
                cikti.Write(satir, icerikUz, satir.Length - icerikUz);
                if (!bulunan.Contains(eslesen)) bulunan.Add(eslesen);
                continue;
            }
            cikti.Write(satir, 0, satir.Length);
        }
        if (bulunan.Count < AdbNoAuthSabitler.PropAnahtarlari.Length)
        {
            byte[] nl = Encoding.ASCII.GetBytes(AdbBayt.Bul(veri, 0, veri.Length, new byte[] { 13, 10 }) >= 0 ? "\r\n" : "\n");
            byte[] mevcut = cikti.ToArray();
            bool onekGerek = mevcut.Length > 0 && mevcut[mevcut.Length - 1] != (byte)'\n' && mevcut[mevcut.Length - 1] != (byte)'\r';
            for (int i = 0; i < AdbNoAuthSabitler.PropAnahtarlari.Length; i++)
            {
                string k = AdbNoAuthSabitler.PropAnahtarlari[i];
                if (bulunan.Contains(k)) continue;
                if (onekGerek) { cikti.Write(nl, 0, nl.Length); onekGerek = false; }
                byte[] kb = Encoding.ASCII.GetBytes(k + "=" + AdbNoAuthSabitler.PropDegerleri[i]);
                cikti.Write(kb, 0, kb.Length);
                cikti.Write(nl, 0, nl.Length);
            }
        }
        byte[] yeni = cikti.ToArray();
        bilgi = Bilgi(yeni);
        eklenenler = new List<string>();
        foreach (var k in AdbNoAuthSabitler.PropAnahtarlari) if (!bulunan.Contains(k)) eklenenler.Add(k);
        return yeni;
    }
}

// ---------------------------------------------------------------- transfer.list / sdat
class AdbAralik
{
    public string Cmd;
    public long Bas, Son;
}

class AdbSdatParca
{
    public string Baz, Dat, Transfer;
    public bool Sikistirilmis;
}

class AdbSystemDuzeni
{
    public string Tur; // "sdat" | "raw"
    public List<AdbSdatParca> Parcalar = new List<AdbSdatParca>();
    public string RawGirdi;
}

static class AdbSdat
{
    public static List<long[]> AraliklariCoz(string rest)
    {
        rest = rest.Trim();
        if (rest.Length == 0) throw new AdbNoAuthHata("Transfer list satirinda aralik yok");
        var degerler = new List<long>();
        if (rest.IndexOf(',') >= 0 && rest.IndexOf(' ') < 0)
        {
            foreach (var x in rest.Split(',')) if (x.Length > 0) degerler.Add(ParseSayi(x));
        }
        else
        {
            foreach (var x in rest.Replace(',', ' ').Split(new[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries)) degerler.Add(ParseSayi(x));
        }
        if (degerler.Count >= 3 && degerler[0] == degerler.Count - 1) degerler.RemoveAt(0);
        if (degerler.Count == 0 || degerler.Count % 2 != 0) throw new AdbNoAuthHata("Gecersiz transfer list araligi: " + rest);
        var sonuc = new List<long[]>();
        for (int i = 0; i < degerler.Count; i += 2)
        {
            long a = degerler[i], b = degerler[i + 1];
            if (a < 0 || b < a) throw new AdbNoAuthHata("Gecersiz blok araligi: " + a + "," + b);
            sonuc.Add(new[] { a, b });
        }
        return sonuc;
    }

    static long ParseSayi(string s)
    {
        long v;
        if (!long.TryParse(s.Trim(), out v)) throw new AdbNoAuthHata("Transfer list sayisi gecersiz: " + s);
        return v;
    }

    public static List<AdbAralik> TransferListCoz(string metin)
    {
        var satirlar = new List<string>();
        foreach (var ln in metin.Split('\n'))
        {
            string t = ln.Trim();
            if (t.Length > 0) satirlar.Add(t);
        }
        if (satirlar.Count < 2) throw new AdbNoAuthHata("Transfer list cok kisa");
        int surum;
        if (!int.TryParse(satirlar[0], out surum)) throw new AdbNoAuthHata("Transfer list surumu gecersiz");
        int baslik = surum >= 2 ? 4 : 2;
        if (satirlar.Count < baslik) throw new AdbNoAuthHata("Transfer list basliklari eksik");
        var sonuc = new List<AdbAralik>();
        for (int i = baslik; i < satirlar.Count; i++)
        {
            string satir = satirlar[i];
            int bos = -1;
            for (int k = 0; k < satir.Length; k++) if (char.IsWhiteSpace(satir[k])) { bos = k; break; }
            string cmd = bos < 0 ? satir : satir.Substring(0, bos);
            string rest = bos < 0 ? "" : satir.Substring(bos + 1);
            if (cmd == "new" || cmd == "zero" || cmd == "erase" || cmd == "free")
            {
                string tur = cmd == "new" ? "new" : "zero";
                foreach (var ar in AraliklariCoz(rest))
                    sonuc.Add(new AdbAralik { Cmd = tur, Bas = ar[0], Son = ar[1] });
            }
            else throw new AdbNoAuthHata("Bilinmeyen transfer komutu: " + satir);
        }
        return sonuc;
    }

    public static AdbSystemDuzeni DuzenBul(AdbZipDizini idx)
    {
        var parcalar = new List<AdbSdatParca>();
        foreach (var g in idx.Girdiler)
        {
            string ad = g.Ad;
            int egik = ad.LastIndexOf('/');
            string ust = egik >= 0 ? ad.Substring(0, egik) : "";
            string fn = egik >= 0 ? ad.Substring(egik + 1) : ad;
            Match m = Regex.Match(fn, @"^(system(?:_\d+)?)\.new\.dat(\.br)?$");
            if (!m.Success) continue;
            string baz = m.Groups[1].Value;
            bool br = m.Groups[2].Success;
            string tl = (ust.Length > 0 ? ust + "/" : "") + baz + ".transfer.list";
            if (!idx.Var(tl)) continue;
            parcalar.Add(new AdbSdatParca { Baz = baz, Dat = ad, Transfer = tl, Sikistirilmis = br });
        }
        if (parcalar.Count > 0)
        {
            parcalar.Sort(delegate(AdbSdatParca a, AdbSdatParca b)
            {
                int ia = ParcaIndeksi(a.Baz), ib = ParcaIndeksi(b.Baz);
                if (ia != ib) return ia.CompareTo(ib);
                return string.CompareOrdinal(a.Dat, b.Dat);
            });
            var tekil = new List<AdbSdatParca>();
            var gorulen = new HashSet<string>();
            foreach (var p in parcalar) { if (gorulen.Contains(p.Baz)) continue; gorulen.Add(p.Baz); tekil.Add(p); }
            var d = new AdbSystemDuzeni { Tur = "sdat" };
            d.Parcalar = tekil;
            return d;
        }
        string[] rawAdlar = { "system.img", "system.img.ext4", "system.ext4", "system.raw" };
        foreach (var istenen in rawAdlar)
        {
            foreach (var g in idx.Girdiler)
            {
                string fn = g.Ad;
                int egik = fn.LastIndexOf('/');
                if (egik >= 0) fn = fn.Substring(egik + 1);
                if (fn == istenen) return new AdbSystemDuzeni { Tur = "raw", RawGirdi = g.Ad };
            }
        }
        throw new AdbNoAuthHata("ROM zip icinde desteklenen system imaji bulunamadi. Desteklenenler: system.new.dat.br / system_N.new.dat.br (+transfer.list), system.new.dat (+transfer.list), system.img");
    }

    static int ParcaIndeksi(string baz)
    {
        Match m = Regex.Match(baz, @"^system_(\d+)$");
        int v;
        if (m.Success && int.TryParse(m.Groups[1].Value, out v)) return v;
        return 0;
    }

    public static List<long[]> YeniAraliklar(AdbZipOkuyucu z, AdbZipGirdi transferGirdi, out long maxSon)
    {
        if (transferGirdi == null) throw new AdbNoAuthHata("Transfer list zip icinde bulunamadi");
        byte[] ham = z.Oku(transferGirdi);
        string metin;
        try { metin = new UTF8Encoding(false, true).GetString(ham); }
        catch { throw new AdbNoAuthHata("Transfer list UTF-8 degil: " + transferGirdi.Ad); }
        var cmds = TransferListCoz(metin);
        var yeni = new List<long[]>();
        maxSon = 0;
        foreach (var c in cmds)
        {
            if (c.Son > maxSon) maxSon = c.Son;
            if (c.Cmd == "new") yeni.Add(new[] { c.Bas, c.Son });
        }
        return yeni;
    }
}

// ---------------------------------------------------------------- ext4 okuyucu (sadece build.prop icin)
class AdbExt4 : IDisposable
{
    class Inode { public uint Mode, Flags; public long Size; public byte[] IBlock = new byte[60]; }
    class Eslesme { public long Mantiksal, Fiziksel; public bool Kullanilmamis; }
    class Extent { public long Mantiksal, Fiziksel, Uzunluk; public bool Kullanilmamis; }

    FileStream fs;
    int blokBoyut;
    long inodesCount, inodesPerGroup;
    int inodeBoyut;
    long gdtKonum;
    bool altmisDort;
    int descBoyut;
    Dictionary<long, long> itableOnbellek = new Dictionary<long, long>();

    public AdbExt4(string yol)
    {
        fs = new FileStream(yol, FileMode.Open, FileAccess.Read, FileShare.Read);
        try
        {
            byte[] sb = OkuKonum(1024, 1024);
            if (AdbBayt.U16(sb, 56) != 0xEF53) throw new AdbNoAuthHata("System imaji ext4 degil (superblock magic uyusmuyor)");
            uint log2 = AdbBayt.U32(sb, 24);
            if (log2 > 6) throw new AdbNoAuthHata("Desteklenmeyen ext4 blok boyutu (log2=" + log2 + ")");
            blokBoyut = 1024 << (int)log2;
            inodesCount = AdbBayt.U32(sb, 0);
            inodesPerGroup = AdbBayt.U32(sb, 40);
            if (inodesPerGroup == 0) throw new AdbNoAuthHata("ext4 inodes_per_group sifir");
            uint rev = AdbBayt.U32(sb, 76);
            inodeBoyut = rev >= 1 ? AdbBayt.U16(sb, 88) : 128;
            if (inodeBoyut < 128) inodeBoyut = 128;
            uint featureIncompat = AdbBayt.U32(sb, 96);
            long firstDataBlock = AdbBayt.U32(sb, 20);
            altmisDort = (featureIncompat & 0x80u) != 0;
            descBoyut = altmisDort ? Math.Max(32, (int)AdbBayt.U16(sb, 254)) : 32;
            gdtKonum = (firstDataBlock + 1) * blokBoyut;
        }
        catch { fs.Dispose(); fs = null; throw; }
    }

    public void Dispose()
    {
        if (fs != null) { try { fs.Dispose(); } catch { } fs = null; }
    }

    byte[] OkuKonum(long konum, int boyut)
    {
        fs.Seek(konum, SeekOrigin.Begin);
        return AdbBayt.OkuTam(fs, boyut);
    }

    long InodeTabloBlogu(long grup)
    {
        long blok;
        if (itableOnbellek.TryGetValue(grup, out blok)) return blok;
        byte[] d = OkuKonum(gdtKonum + grup * descBoyut, descBoyut);
        long lo = AdbBayt.U32(d, 8);
        long hi = (altmisDort && d.Length >= 44) ? AdbBayt.U32(d, 40) : 0;
        blok = lo | (hi << 32);
        if (blok == 0) throw new AdbNoAuthHata("ext4 group " + grup + " inode tablosu gecersiz");
        itableOnbellek[grup] = blok;
        return blok;
    }

    Inode InodeOku(uint ino)
    {
        if (ino == 0 || ino > inodesCount) throw new AdbNoAuthHata("Gecersiz ext4 inode: " + ino);
        long grup = (ino - 1) / inodesPerGroup;
        long idx = (ino - 1) % inodesPerGroup;
        long tablo = InodeTabloBlogu(grup);
        byte[] d = OkuKonum(tablo * blokBoyut + idx * inodeBoyut, inodeBoyut);
        var sonuc = new Inode();
        sonuc.Mode = AdbBayt.U16(d, 0);
        long sizeLo = AdbBayt.U32(d, 4);
        long sizeHi = d.Length >= 112 ? AdbBayt.U32(d, 108) : 0;
        uint ftype = sonuc.Mode & 0xF000u;
        sonuc.Size = ftype == 0x8000u ? (sizeLo | (sizeHi << 32)) : sizeLo;
        sonuc.Flags = AdbBayt.U32(d, 32);
        Buffer.BlockCopy(d, 40, sonuc.IBlock, 0, 60);
        return sonuc;
    }

    void ExtentDugumuCoz(byte[] dugum, int seviye, List<Extent> cikti)
    {
        if (dugum.Length < 12 || seviye > 6) throw new AdbNoAuthHata("ext4 extent dugumu gecersiz");
        if (AdbBayt.U16(dugum, 0) != 0xF30A) throw new AdbNoAuthHata("ext4 extent basligi gecersiz");
        int girdi = AdbBayt.U16(dugum, 2);
        int derinlik = AdbBayt.U16(dugum, 6);
        if (derinlik == 0)
        {
            for (int i = 0; i < girdi; i++)
            {
                int off = 12 + i * 12;
                if (off + 12 > dugum.Length) throw new AdbNoAuthHata("ext4 extent girdisi tasiyor");
                long eeBlok = AdbBayt.U32(dugum, off);
                int eeUzunluk = AdbBayt.U16(dugum, off + 4);
                long eeHi = AdbBayt.U16(dugum, off + 6);
                long eeLo = AdbBayt.U32(dugum, off + 8);
                bool kullanilmamis = eeUzunluk > 32768;
                int uzunluk = kullanilmamis ? eeUzunluk - 32768 : eeUzunluk;
                if (uzunluk <= 0) continue;
                long fiziksel = (eeHi << 32) | eeLo;
                cikti.Add(new Extent { Mantiksal = eeBlok, Fiziksel = fiziksel, Uzunluk = uzunluk, Kullanilmamis = kullanilmamis });
            }
        }
        else
        {
            for (int i = 0; i < girdi; i++)
            {
                int off = 12 + i * 12;
                if (off + 12 > dugum.Length) throw new AdbNoAuthHata("ext4 extent index girdisi tasiyor");
                long leafLo = AdbBayt.U32(dugum, off + 4);
                long leafHi = AdbBayt.U16(dugum, off + 8);
                long leaf = (leafHi << 32) | leafLo;
                byte[] cocuk = OkuKonum(leaf * blokBoyut, blokBoyut);
                ExtentDugumuCoz(cocuk, seviye + 1, cikti);
            }
        }
    }

    List<Eslesme> BlokHaritasi(Inode inode, long maxBloklar)
    {
        var sonuc = new List<Eslesme>();
        if ((inode.Flags & 0x80000u) != 0)
        {
            var extentler = new List<Extent>();
            ExtentDugumuCoz(inode.IBlock, 0, extentler);
            extentler.Sort(delegate(Extent a, Extent b) { return a.Mantiksal.CompareTo(b.Mantiksal); });
            foreach (var e in extentler)
            {
                for (long i = 0; i < e.Uzunluk; i++)
                {
                    if (e.Mantiksal + i >= maxBloklar) break;
                    sonuc.Add(new Eslesme { Mantiksal = e.Mantiksal + i, Fiziksel = e.Fiziksel + i, Kullanilmamis = e.Kullanilmamis });
                }
            }
            return sonuc;
        }
        uint[] ptrs = new uint[15];
        for (int i = 0; i < 15; i++) ptrs[i] = AdbBayt.U32(inode.IBlock, i * 4);
        byte[] end = null;
        long dolayliSinir = 12 + blokBoyut / 4;
        for (long lb = 0; lb < maxBloklar; lb++)
        {
            long pb;
            if (lb < 12) pb = ptrs[lb];
            else if (lb < dolayliSinir)
            {
                uint indBlok = ptrs[12];
                if (indBlok == 0) continue;
                if (end == null) end = OkuKonum((long)indBlok * blokBoyut, blokBoyut);
                pb = AdbBayt.U32(end, (int)((lb - 12) * 4));
            }
            else throw new AdbNoAuthHata("Desteklenmeyen ext4 dolayli blok yapisi (cift dolayli)");
            if (pb != 0) sonuc.Add(new Eslesme { Mantiksal = lb, Fiziksel = pb, Kullanilmamis = false });
        }
        return sonuc;
    }

    byte[] InodeVerisi(Inode inode, long maxBoyut)
    {
        long boyut = inode.Size;
        if (boyut < 0 || boyut > maxBoyut) throw new AdbNoAuthHata("ext4 dosya boyutu desteklenmiyor: " + boyut + " bayt");
        int bs = blokBoyut;
        long maxBloklar = (boyut + bs - 1) / bs;
        byte[] buf = new byte[boyut];
        foreach (var m in BlokHaritasi(inode, maxBloklar))
        {
            if (m.Kullanilmamis) continue;
            long off = m.Mantiksal * bs;
            if (off >= boyut) continue;
            int n = (int)Math.Min((long)bs, boyut - off);
            byte[] parca = OkuKonum(m.Fiziksel * bs, n);
            Buffer.BlockCopy(parca, 0, buf, (int)off, n);
        }
        return buf;
    }

    static uint DizinAra(byte[] veri, string ad)
    {
        byte[] hedef = Encoding.ASCII.GetBytes(ad);
        int off = 0, n = veri.Length;
        while (off + 8 <= n)
        {
            uint ino = AdbBayt.U32(veri, off);
            int recLen = AdbBayt.U16(veri, off + 4);
            int nameLen = veri[off + 6];
            if (recLen < 8 || off + recLen > n) break;
            if (ino != 0 && nameLen > 0 && off + 8 + nameLen <= n && nameLen == hedef.Length)
            {
                bool esit = true;
                for (int i = 0; i < nameLen; i++) if (veri[off + 8 + i] != hedef[i]) { esit = false; break; }
                if (esit) return ino;
            }
            off += recLen;
        }
        return 0;
    }

    byte[] PropDosyasiOku(uint ino)
    {
        Inode prop = InodeOku(ino);
        if ((prop.Mode & 0xF000u) != 0x8000u) throw new AdbNoAuthHata("/system/build.prop normal dosya degil");
        byte[] veri = InodeVerisi(prop, 16L * 1024 * 1024);
        bool esitVar = false;
        for (int i = 0; i < veri.Length; i++) if (veri[i] == (byte)'=') { esitVar = true; break; }
        if (!esitVar) throw new AdbNoAuthHata("Cikarilan build.prop gecersiz gorunuyor");
        return veri;
    }

    static byte[] HamTaraBuildProp(string imajYolu)
    {
        // EROFS/sikistirilmis veya taninmayan FS: build.prop metnini ham imajda ara.
        byte[] needle = Encoding.ASCII.GetBytes("ro.build.version.incremental=");
        byte[] alt = Encoding.ASCII.GetBytes("ro.product.build.fingerprint=");
        byte[] bul = null;
        using (var fs = new FileStream(imajYolu, FileMode.Open, FileAccess.Read, FileShare.Read))
        {
            bul = HamBul(fs, needle);
            if (bul == null) bul = HamBul(fs, alt);
        }
        if (bul == null) return null;
        // bulunan noktadan geriye ve ileriye genislet
        // bul zaten prop blogu; dogrula
        bool esitVar = false;
        for (int i = 0; i < bul.Length; i++) if (bul[i] == (byte)'=') { esitVar = true; break; }
        if (!esitVar) return null;
        return bul;
    }

    static byte[] HamBul(FileStream fs, byte[] needle)
    {
        const int bufSize = 1024 * 1024;
        byte[] buf = new byte[bufSize + needle.Length];
        fs.Seek(0, SeekOrigin.Begin);
        int overlap = 0;
        while (true)
        {
            int okunan = fs.Read(buf, overlap, bufSize);
            if (okunan <= 0) break;
            int toplam = overlap + okunan;
            int idx = AdbBayt.Bul(buf, 0, toplam, needle);
            if (idx >= 0)
            {
                long bulunan = fs.Position - toplam + idx;
                long okuBas = Math.Max(0, bulunan - 64 * 1024);
                // satir basina hizala
                fs.Seek(Math.Max(0, okuBas - 512), SeekOrigin.Begin);
                byte[] hiz = new byte[(int)(okuBas - Math.Max(0, okuBas - 512))];
                int hizOk = fs.Read(hiz, 0, hiz.Length);
                for (int i = hizOk - 1; i >= 0; i--) { if (hiz[i] == (byte)'\n') { okuBas = Math.Max(0, okuBas - 512) + i + 1; break; } }
                long okuSon = Math.Min(fs.Length, bulunan + 128 * 1024);
                int boyut = (int)(okuSon - okuBas);
                byte[] sonuc = new byte[boyut];
                fs.Seek(okuBas, SeekOrigin.Begin);
                int r = 0; while (r < sonuc.Length) { int k = fs.Read(sonuc, r, sonuc.Length - r); if (k <= 0) break; r += k; }
                if (r != sonuc.Length) { byte[] k2 = new byte[r]; Buffer.BlockCopy(sonuc, 0, k2, 0, r); sonuc = k2; }
                // null veya belirgin copta kes
                int sonIyi = sonuc.Length;
                for (int i = 0; i < sonuc.Length; i++) { if (sonuc[i] == 0) { sonIyi = i; break; } }
                if (sonIyi != sonuc.Length) { byte[] k2 = new byte[sonIyi]; Buffer.BlockCopy(sonuc, 0, k2, 0, sonIyi); sonuc = k2; }
                int roSay = 0;
                for (int i = 0; i + 3 < sonuc.Length; i++) if (sonuc[i] == (byte)'r' && sonuc[i + 1] == (byte)'o' && sonuc[i + 2] == (byte)'.') roSay++;
                if (roSay < 5) return null;
                return sonuc;
            }
            if (toplam <= needle.Length - 1) { overlap = toplam; continue; }
            Buffer.BlockCopy(buf, toplam - (needle.Length - 1), buf, 0, needle.Length - 1);
            overlap = needle.Length - 1;
        }
        return null;
    }

    public static byte[] SystemBuildPropOku(string imajYolu)
    {
        try
        {
            using (var ex = new AdbExt4(imajYolu))
            {
                Inode kok = ex.InodeOku(2);
                if ((kok.Mode & 0xF000u) != 0x4000u) throw new AdbNoAuthHata("ext4 kok inode dizin degil");
                byte[] kokVeri = ex.InodeVerisi(kok, 8L * 1024 * 1024);

                uint sysIno = DizinAra(kokVeri, "system");
                if (sysIno != 0)
                {
                    Inode sysInode = ex.InodeOku(sysIno);
                    if ((sysInode.Mode & 0xF000u) == 0x4000u)
                    {
                        byte[] sysVeri = ex.InodeVerisi(sysInode, 64L * 1024 * 1024);
                        uint propIno = DizinAra(sysVeri, "build.prop");
                        if (propIno != 0) return ex.PropDosyasiOku(propIno);
                        // bazi system-as-root imajlarinda /system/system/build.prop
                        uint sys2 = DizinAra(sysVeri, "system");
                        if (sys2 != 0)
                        {
                            Inode sys2Inode = ex.InodeOku(sys2);
                            if ((sys2Inode.Mode & 0xF000u) == 0x4000u)
                            {
                                byte[] sys2Veri = ex.InodeVerisi(sys2Inode, 64L * 1024 * 1024);
                                uint p2 = DizinAra(sys2Veri, "build.prop");
                                if (p2 != 0) return ex.PropDosyasiOku(p2);
                            }
                        }
                    }
                }
                // klasik (system-as-root olmayan) imaj: /build.prop
                uint kokProp = DizinAra(kokVeri, "build.prop");
                if (kokProp != 0) return ex.PropDosyasiOku(kokProp);
                throw new AdbNoAuthHata("System imajinda /system/build.prop bulunamadi");
            }
        }
        catch (AdbNoAuthHata ex)
        {
            if (ex.Message.IndexOf("superblock", StringComparison.OrdinalIgnoreCase) < 0
                && ex.Message.IndexOf("ext4", StringComparison.OrdinalIgnoreCase) < 0)
                throw;
            // EROFS veya baska FS: ham tarama dene
            byte[] ham = HamTaraBuildProp(imajYolu);
            if (ham != null) return ham;
            string fsTur = "";
            try
            {
                using (var fs = new FileStream(imajYolu, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    byte[] sb = new byte[8];
                    fs.Seek(1024, SeekOrigin.Begin);
                    if (fs.Read(sb, 0, sb.Length) == sb.Length)
                    {
                        uint magic = (uint)(sb[0] | (sb[1] << 8) | (sb[2] << 16) | (sb[3] << 24));
                        if (magic == 0xE0F5E1E2) fsTur = "EROFS";
                    }
                }
            }
            catch { }
            if (fsTur == "EROFS")
                throw new AdbNoAuthHata("System imaji EROFS (salt-okunur). Bu araç build.prop'u ext4 imajdan okur/yazar; EROFS system imajı içindeki build.prop otomatik yamalanamaz. (adb_patch.sh da ext4 rw mount gerektirir.)");
            throw;
        }
    }
}

// ---------------------------------------------------------------- sdat -> ham imaj
class AdbSdatYazici
{
    readonly FileStream fs;
    readonly List<long[]> araliklar;
    int idx;
    long konum, kalan;

    public AdbSdatYazici(FileStream fs, List<long[]> araliklar)
    {
        this.fs = fs;
        this.araliklar = araliklar;
        if (araliklar.Count > 0)
        {
            konum = araliklar[0][0] * 4096L;
            kalan = (araliklar[0][1] - araliklar[0][0]) * 4096L;
        }
    }

    public void Yaz(byte[] veri, int uzunluk)
    {
        int pos = 0;
        while (pos < uzunluk)
        {
            if (idx >= araliklar.Count)
                throw new AdbNoAuthHata("decompress edilen veri transfer list'teki blok araliklarindan fazla");
            int al = (int)Math.Min((long)(uzunluk - pos), kalan);
            fs.Seek(konum, SeekOrigin.Begin);
            fs.Write(veri, pos, al);
            pos += al;
            konum += al;
            kalan -= al;
            if (kalan == 0)
            {
                idx++;
                if (idx < araliklar.Count)
                {
                    konum = araliklar[idx][0] * 4096L;
                    kalan = (araliklar[idx][1] - araliklar[idx][0]) * 4096L;
                }
            }
        }
    }

    public bool Tamam { get { return araliklar.Count == 0 || (idx == araliklar.Count && kalan == 0); } }
}

// ---------------------------------------------------------------- zip yama / dogrulama
static class AdbZipYama
{
    public static void GirdiYerindeYamala(string yol, AdbZipDizini idx, AdbZipGirdi g, byte[] yeniVeri)
    {
        // Deflate ile sikistirilmis (veya data descriptor kullanan stored) girdiler
        // yerinde yamalanamaz: yeni yerel kayit + guncel CD/EOCD dosya sonuna yazilir.
        if (g.Yontem != 0 || (g.Bayrak & 0x0008) != 0)
        {
            if (g.Yontem == 0 || g.Yontem == 8) { GirdiYenidenYaz(yol, idx, g, yeniVeri); return; }
            throw new AdbNoAuthHata(g.Ad + ": desteklenmeyen zip sikistirma yontemi (" + g.Yontem + ")");
        }
        if (yeniVeri.Length != g.Acilmis || g.Sikistirilmis != g.Acilmis)
            throw new AdbNoAuthHata(g.Ad + ": yeni veri boyutu uyusmuyor (" + yeniVeri.Length + " != " + g.Acilmis + ")");
        using (var fs = new FileStream(yol, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            byte[] lh = AdbBayt.OkuKonum(fs, g.YerelBaslik, 30);
            if (AdbBayt.U32(lh, 0) != 0x04034B50u) throw new AdbNoAuthHata(g.Ad + ": local header imzasi gecersiz");
            int flag = AdbBayt.U16(lh, 6);
            if ((flag & 0x08) != 0) throw new AdbNoAuthHata(g.Ad + ": data descriptor kullaniyor; desteklenmiyor");
            uint crc = AdbBayt.U32(lh, 14);
            int nlen = AdbBayt.U16(lh, 26), elen = AdbBayt.U16(lh, 28);
            long veriKonum = g.YerelBaslik + 30 + nlen + elen;
            byte[] mevcut = AdbBayt.OkuKonum(fs, veriKonum, (int)g.Acilmis);
            if (AdbNoAuthCrc.Hesapla(mevcut, 0, mevcut.Length) != crc)
                throw new AdbNoAuthHata(g.Ad + ": mevcut veri CRC'si uyusmuyor");
            uint yeniCrc = AdbNoAuthCrc.Hesapla(yeniVeri, 0, yeniVeri.Length);
            byte[] cb = new byte[4];
            AdbBayt.PutU32(cb, 0, yeniCrc);
            fs.Seek(veriKonum, SeekOrigin.Begin);
            fs.Write(yeniVeri, 0, yeniVeri.Length);
            fs.Seek(g.YerelBaslik + 14, SeekOrigin.Begin);
            fs.Write(cb, 0, 4);
            fs.Seek(g.CdKonum + 16, SeekOrigin.Begin);
            fs.Write(cb, 0, 4);
            AdbBayt.PutU32(g.CdHam, 16, yeniCrc);
            g.Crc = yeniCrc;
            fs.Flush();
        }
    }

    // Sikistirilmis (deflate) veya data descriptor'li girdiyi dosya sonuna yeni yerel
    // kayit olarak yazar; merkezi dizini guncel kayitla yeniden olusturur (zip64 farkinda).
    static void GirdiYenidenYaz(string yol, AdbZipDizini idx, AdbZipGirdi g, byte[] yeniVeri)
    {
        byte[] ad = Encoding.UTF8.GetBytes(g.Ad);
        if (ad.Length > 0xFFFF) throw new AdbNoAuthHata(g.Ad + ": ad cok uzun");
        uint crc = AdbNoAuthCrc.Hesapla(yeniVeri, 0, yeniVeri.Length);
        ushort bayrak = (ushort)((g.Bayrak | 0x0800) & ~0x0008);
        ushort yontem;
        byte[] veri;
        if (g.Yontem == 8)
        {
            yontem = 8;
            using (var ms = new MemoryStream())
            {
                using (var ds = new DeflateStream(ms, CompressionMode.Compress, true))
                    ds.Write(yeniVeri, 0, yeniVeri.Length);
                veri = ms.ToArray();
            }
        }
        else { yontem = 0; veri = yeniVeri; }
        if (veri.Length > 0x7FFFFFF0 || yeniVeri.Length > 0x7FFFFFF0)
            throw new AdbNoAuthHata(g.Ad + ": girdi boyutu desteklenen siniri asiyor");

        using (var fs = new FileStream(yol, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            long yaz = idx.CdBaslangic;
            fs.Seek(yaz, SeekOrigin.Begin);
            long yeniYerel = yaz;
            byte[] lh = new byte[30];
            AdbBayt.PutU32(lh, 0, 0x04034B50u);
            AdbBayt.PutU16(lh, 4, 20);
            AdbBayt.PutU16(lh, 6, bayrak);
            AdbBayt.PutU16(lh, 8, yontem);
            AdbBayt.PutU16(lh, 10, g.Saat);
            AdbBayt.PutU16(lh, 12, g.Tarih);
            AdbBayt.PutU32(lh, 14, crc);
            AdbBayt.PutU32(lh, 18, (uint)veri.Length);
            AdbBayt.PutU32(lh, 22, (uint)yeniVeri.Length);
            AdbBayt.PutU16(lh, 26, ad.Length);
            AdbBayt.PutU16(lh, 28, 0);
            fs.Write(lh, 0, lh.Length);
            fs.Write(ad, 0, ad.Length);
            fs.Write(veri, 0, veri.Length);
            yaz += 30 + ad.Length + veri.Length;

            bool z64 = yeniYerel > 0xFFFFFFFFL;
            byte[] ek = z64 ? new byte[12] : new byte[0];
            if (z64) { AdbBayt.PutU16(ek, 0, 1); AdbBayt.PutU16(ek, 2, 8); AdbBayt.PutU64(ek, 4, (ulong)yeniYerel); }
            byte[] cd = new byte[46 + ad.Length + ek.Length];
            AdbBayt.PutU32(cd, 0, 0x02014B50u);
            cd[4] = g.CdHam[4]; cd[5] = g.CdHam[5];
            AdbBayt.PutU16(cd, 6, 20);
            AdbBayt.PutU16(cd, 8, bayrak);
            AdbBayt.PutU16(cd, 10, yontem);
            AdbBayt.PutU16(cd, 12, g.Saat);
            AdbBayt.PutU16(cd, 14, g.Tarih);
            AdbBayt.PutU32(cd, 16, crc);
            AdbBayt.PutU32(cd, 20, (uint)veri.Length);
            AdbBayt.PutU32(cd, 24, (uint)yeniVeri.Length);
            AdbBayt.PutU16(cd, 28, ad.Length);
            AdbBayt.PutU16(cd, 30, ek.Length);
            AdbBayt.PutU16(cd, 32, 0);
            AdbBayt.PutU16(cd, 34, 0);
            AdbBayt.PutU16(cd, 36, 0);
            AdbBayt.PutU32(cd, 38, g.DisAttr);
            AdbBayt.PutU32(cd, 42, z64 ? 0xFFFFFFFFu : (uint)yeniYerel);
            Buffer.BlockCopy(ad, 0, cd, 46, ad.Length);
            if (ek.Length > 0) Buffer.BlockCopy(ek, 0, cd, 46 + ad.Length, ek.Length);

            long cdBas = yaz;
            long cdKonum = yaz;
            foreach (var x in idx.Girdiler)
            {
                byte[] kayit = x == g ? cd : x.CdHam;
                fs.Write(kayit, 0, kayit.Length);
                if (x == g) { x.CdKonum = cdKonum; x.CdHam = kayit; }
                yaz += kayit.Length;
                cdKonum += kayit.Length;
            }
            long cdBoyut = yaz - cdBas;
            long toplam = idx.Girdiler.Count;
            bool z64gerek = idx.Zip64 || toplam > 0xFFFEL || cdBas > 0xFFFFFFFFL || cdBoyut > 0xFFFFFFFFL;
            if (z64gerek)
            {
                byte[] z = new byte[56];
                AdbBayt.PutU32(z, 0, 0x06064B50u);
                AdbBayt.PutU64(z, 4, 44);
                AdbBayt.PutU16(z, 12, 45);
                AdbBayt.PutU16(z, 14, 45);
                AdbBayt.PutU32(z, 16, 0);
                AdbBayt.PutU32(z, 20, 0);
                AdbBayt.PutU64(z, 24, (ulong)toplam);
                AdbBayt.PutU64(z, 32, (ulong)toplam);
                AdbBayt.PutU64(z, 40, (ulong)cdBoyut);
                AdbBayt.PutU64(z, 48, (ulong)cdBas);
                long zKonum = yaz;
                fs.Write(z, 0, 56);
                yaz += 56;
                byte[] loc = new byte[20];
                AdbBayt.PutU32(loc, 0, 0x07064B50u);
                AdbBayt.PutU32(loc, 4, 0);
                AdbBayt.PutU64(loc, 8, (ulong)zKonum);
                AdbBayt.PutU32(loc, 16, 1);
                fs.Write(loc, 0, 20);
                yaz += 20;
            }
            byte[] eocd = new byte[22];
            AdbBayt.PutU32(eocd, 0, 0x06054B50u);
            AdbBayt.PutU16(eocd, 4, 0);
            AdbBayt.PutU16(eocd, 6, 0);
            AdbBayt.PutU16(eocd, 8, toplam > 0xFFFF ? 0xFFFF : (int)toplam);
            AdbBayt.PutU16(eocd, 10, toplam > 0xFFFF ? 0xFFFF : (int)toplam);
            AdbBayt.PutU32(eocd, 12, cdBoyut > 0xFFFFFFFFL ? 0xFFFFFFFFu : (uint)cdBoyut);
            AdbBayt.PutU32(eocd, 16, cdBas > 0xFFFFFFFFL ? 0xFFFFFFFFu : (uint)cdBas);
            AdbBayt.PutU16(eocd, 20, 0);
            fs.Write(eocd, 0, eocd.Length);
            yaz += eocd.Length;
            fs.SetLength(yaz);
            fs.Flush(true);

            g.Crc = crc; g.Sikistirilmis = veri.Length; g.Acilmis = yeniVeri.Length;
            g.YerelBaslik = yeniYerel; g.Bayrak = bayrak; g.Yontem = yontem;
        }
    }

    static void DosyaZamani(DateTime t, out int saat, out int tarih)
    {
        if (t.Year < 1980) t = new DateTime(1980, 1, 1);
        saat = (t.Hour << 11) | (t.Minute << 5) | (t.Second / 2);
        tarih = ((t.Year - 1980) << 9) | (t.Month << 5) | t.Day;
    }

    public static void PayloadEkle(string yol, AdbZipDizini idx, byte[] propVeri)
    {
        var adlar = new List<string>();
        var veriler = new List<byte[]>();
        var modlar = new List<uint>();
        if (!idx.Var("scripts/adb_patch.sh")) { adlar.Add("scripts/adb_patch.sh"); veriler.Add(AdbNoAuthSabitler.PatchSh); modlar.Add(0x81EDu); }
        if (!idx.Var("scripts/build.prop")) { adlar.Add("scripts/build.prop"); veriler.Add(propVeri); modlar.Add(0x81A4u); }
        if (adlar.Count == 0) return;

        using (var fs = new FileStream(yol, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
        {
            long yaz = idx.CdBaslangic;
            fs.Seek(yaz, SeekOrigin.Begin);
            var yeniCd = new List<byte[]>();
            int saat, tarih;
            DosyaZamani(DateTime.Now, out saat, out tarih);
            for (int i = 0; i < adlar.Count; i++)
            {
                byte[] ad = Encoding.UTF8.GetBytes(adlar[i]);
                byte[] veri = veriler[i];
                uint crc = AdbNoAuthCrc.Hesapla(veri, 0, veri.Length);
                long yerelKonum = yaz;
                byte[] lh = new byte[30];
                AdbBayt.PutU32(lh, 0, 0x04034B50u);
                AdbBayt.PutU16(lh, 4, 20);
                AdbBayt.PutU16(lh, 6, 0x0800);
                AdbBayt.PutU16(lh, 8, 0);
                AdbBayt.PutU16(lh, 10, saat);
                AdbBayt.PutU16(lh, 12, tarih);
                AdbBayt.PutU32(lh, 14, crc);
                AdbBayt.PutU32(lh, 18, (uint)veri.Length);
                AdbBayt.PutU32(lh, 22, (uint)veri.Length);
                AdbBayt.PutU16(lh, 26, ad.Length);
                AdbBayt.PutU16(lh, 28, 0);
                fs.Write(lh, 0, lh.Length);
                fs.Write(ad, 0, ad.Length);
                fs.Write(veri, 0, veri.Length);
                yaz += 30 + ad.Length + veri.Length;

                bool z64 = yerelKonum > 0xFFFFFFFFL;
                byte[] ek = z64 ? new byte[12] : new byte[0];
                if (z64) { AdbBayt.PutU16(ek, 0, 1); AdbBayt.PutU16(ek, 2, 8); AdbBayt.PutU64(ek, 4, (ulong)yerelKonum); }
                byte[] cd = new byte[46 + ad.Length + ek.Length];
                AdbBayt.PutU32(cd, 0, 0x02014B50u);
                AdbBayt.PutU16(cd, 4, 0x031E);
                AdbBayt.PutU16(cd, 6, 20);
                AdbBayt.PutU16(cd, 8, 0x0800);
                AdbBayt.PutU16(cd, 10, 0);
                AdbBayt.PutU16(cd, 12, saat);
                AdbBayt.PutU16(cd, 14, tarih);
                AdbBayt.PutU32(cd, 16, crc);
                AdbBayt.PutU32(cd, 20, (uint)veri.Length);
                AdbBayt.PutU32(cd, 24, (uint)veri.Length);
                AdbBayt.PutU16(cd, 28, ad.Length);
                AdbBayt.PutU16(cd, 30, ek.Length);
                AdbBayt.PutU16(cd, 32, 0);
                AdbBayt.PutU16(cd, 34, 0);
                AdbBayt.PutU16(cd, 36, 0);
                AdbBayt.PutU32(cd, 38, modlar[i] << 16);
                AdbBayt.PutU32(cd, 42, z64 ? 0xFFFFFFFFu : (uint)yerelKonum);
                Buffer.BlockCopy(ad, 0, cd, 46, ad.Length);
                if (ek.Length > 0) Buffer.BlockCopy(ek, 0, cd, 46 + ad.Length, ek.Length);
                yeniCd.Add(cd);
            }

            long cdBas = yaz;
            foreach (var g in idx.Girdiler) { fs.Write(g.CdHam, 0, g.CdHam.Length); yaz += g.CdHam.Length; }
            foreach (var cd in yeniCd) { fs.Write(cd, 0, cd.Length); yaz += cd.Length; }
            long cdBoyut = yaz - cdBas;
            long toplam = idx.Girdiler.Count + yeniCd.Count;
            bool z64gerek = idx.Zip64 || toplam > 0xFFFEL || cdBas > 0xFFFFFFFFL || cdBoyut > 0xFFFFFFFFL;
            if (z64gerek)
            {
                byte[] z = new byte[56];
                AdbBayt.PutU32(z, 0, 0x06064B50u);
                AdbBayt.PutU64(z, 4, 44);
                AdbBayt.PutU16(z, 12, 45);
                AdbBayt.PutU16(z, 14, 45);
                AdbBayt.PutU32(z, 16, 0);
                AdbBayt.PutU32(z, 20, 0);
                AdbBayt.PutU64(z, 24, (ulong)toplam);
                AdbBayt.PutU64(z, 32, (ulong)toplam);
                AdbBayt.PutU64(z, 40, (ulong)cdBoyut);
                AdbBayt.PutU64(z, 48, (ulong)cdBas);
                long zKonum = yaz;
                fs.Write(z, 0, 56);
                yaz += 56;
                byte[] loc = new byte[20];
                AdbBayt.PutU32(loc, 0, 0x07064B50u);
                AdbBayt.PutU32(loc, 4, 0);
                AdbBayt.PutU64(loc, 8, (ulong)zKonum);
                AdbBayt.PutU32(loc, 16, 1);
                fs.Write(loc, 0, 20);
                yaz += 20;
            }
            byte[] eocd = new byte[22];
            AdbBayt.PutU32(eocd, 0, 0x06054B50u);
            AdbBayt.PutU16(eocd, 4, 0);
            AdbBayt.PutU16(eocd, 6, 0);
            AdbBayt.PutU16(eocd, 8, toplam > 0xFFFF ? 0xFFFF : (int)toplam);
            AdbBayt.PutU16(eocd, 10, toplam > 0xFFFF ? 0xFFFF : (int)toplam);
            AdbBayt.PutU32(eocd, 12, cdBoyut > 0xFFFFFFFFL ? 0xFFFFFFFFu : (uint)cdBoyut);
            AdbBayt.PutU32(eocd, 16, cdBas > 0xFFFFFFFFL ? 0xFFFFFFFFu : (uint)cdBas);
            AdbBayt.PutU16(eocd, 20, 0);
            fs.Write(eocd, 0, eocd.Length);
            yaz += eocd.Length;
            fs.SetLength(yaz);
            fs.Flush(true);
        }
    }

    public static bool BaytEsit(byte[] a, byte[] b)
    {
        if (a == null || b == null || a.Length != b.Length) return false;
        for (int i = 0; i < a.Length; i++) if (a[i] != b[i]) return false;
        return true;
    }

    public static void Dogrula(string yol, List<KeyValuePair<string, byte[]>> yamalar, byte[] propVeri, bool tamDogrulama, Action<double> ilerleme, Func<bool> iptal)
    {
        using (var za = new AdbZipOkuyucu(yol))
        {
            AdbZipDizini idx = za.Dizin;
            if (!idx.Var("scripts/adb_patch.sh")) throw new AdbNoAuthHata("Dogrulama: scripts/adb_patch.sh zip icinde yok");
            if (!idx.Var("scripts/build.prop")) throw new AdbNoAuthHata("Dogrulama: scripts/build.prop zip icinde yok");
            if (!BaytEsit(za.Oku("scripts/adb_patch.sh"), AdbNoAuthSabitler.PatchSh))
                throw new AdbNoAuthHata("Dogrulama: scripts/adb_patch.sh icerigi uyusmuyor");
            if (!BaytEsit(za.Oku("scripts/build.prop"), propVeri))
                throw new AdbNoAuthHata("Dogrulama: scripts/build.prop icerigi uyusmuyor");
            foreach (var y in yamalar)
                if (!BaytEsit(za.Oku(y.Key), y.Value))
                    throw new AdbNoAuthHata("Dogrulama: " + y.Key + " beklenen icerikte degil");

            if (!tamDogrulama)
            {
                foreach (var g in idx.Girdiler)
                {
                    if (g.Ad.EndsWith(".new.dat.br") || g.Ad.EndsWith(".new.dat"))
                    {
                        try
                        {
                            using (var s = za.Akis(g))
                            {
                                byte[] t = new byte[4096];
                                int k = 0, n;
                                while (k < 4096 && (n = s.Read(t, k, 4096 - k)) > 0) k += n;
                            }
                        }
                        catch (AdbNoAuthHata)
                        {
                            throw;
                        }
                        catch (Exception ex)
                        {
                            throw new AdbNoAuthHata("Dogrulama: " + g.Ad + " okunamadi (" + ex.Message + ")");
                        }
                    }
                }
                ilerleme(1.0);
                return;
            }

            long toplam = 0;
            foreach (var g in idx.Girdiler) toplam += Math.Max(0L, g.Acilmis);
            if (toplam <= 0) toplam = 1;
            long yapilan = 0;
            double son = -1;
            byte[] tampon = new byte[4 * 1024 * 1024];
            foreach (var g in idx.Girdiler)
            {
                AdbIlerleme.Kontrol(iptal);
                uint crc = 0;
                long okunan = 0;
                using (var s = za.Akis(g))
                {
                    while (true)
                    {
                        AdbIlerleme.Kontrol(iptal);
                        int n = s.Read(tampon, 0, tampon.Length);
                        if (n <= 0) break;
                        crc = AdbNoAuthCrc.Guncelle(crc, tampon, 0, n);
                        okunan += n;
                        yapilan += n;
                        double oran = Math.Min(1.0, (double)yapilan / toplam);
                        if (oran - son >= 0.005 || oran >= 1.0) { ilerleme(oran); son = oran; }
                    }
                }
                if (okunan != g.Acilmis)
                    throw new AdbNoAuthHata("Dogrulama: boyut uyusmazligi (" + g.Ad + ": " + okunan + " != " + g.Acilmis + ")");
                if (crc != g.Crc) throw new AdbNoAuthHata("Dogrulama: CRC uyusmazligi (" + g.Ad + ")");
            }
            ilerleme(1.0);
        }
    }
}

// ---------------------------------------------------------------- ana yamalayici
class AdbParcaBilgi
{
    public AdbSdatParca Parca;
    public List<long[]> Araliklar;
    public long MaxSon, Boyut;
}

class AdbNoAuthSonuc
{
    public string Kaynak, Durum, Detay; // ok | error | skipped | cancelled
}

class AdbNoAuthAnaliz
{
    public bool Uygun, ZatenYamali, CiktiVar;
    public string Hata = "";
    public string Kaynak = "", Cikti = "";
    public string Duzen = "";
    public List<string> Parcalar = new List<string>();
    public List<string> Updaterlar = new List<string>();
    public int TusIstemiSatir;
    public long KaynakBoyut, TahminiHam, BosAlan, CiktiBoyut;
    public string Brotli = "";
}

static class AdbNoAuthPatcher
{
    static string Gb(long bayt)
    {
        return (bayt / 1000000000.0).ToString("0.00", System.Globalization.CultureInfo.InvariantCulture);
    }

    static void Kopyala(string kaynak, string hedef, Action<double> ilerleme, Func<bool> iptal)
    {
        long toplam = Math.Max(1L, new FileInfo(kaynak).Length);
        long yapilan = 0;
        double son = -1;
        byte[] tampon = new byte[8 * 1024 * 1024];
        using (var src = new FileStream(kaynak, FileMode.Open, FileAccess.Read, FileShare.Read))
        using (var dst = new FileStream(hedef, FileMode.Create, FileAccess.Write, FileShare.None))
        {
            while (true)
            {
                AdbIlerleme.Kontrol(iptal);
                int n = src.Read(tampon, 0, tampon.Length);
                if (n <= 0) break;
                dst.Write(tampon, 0, n);
                yapilan += n;
                double oran = Math.Min(1.0, (double)yapilan / toplam);
                if (oran - son >= 0.005 || oran >= 1.0) { ilerleme(oran); son = oran; }
            }
        }
    }

    static string HamSistemOlustur(string zipYolu, AdbZipDizini idx, AdbSystemDuzeni duzen, string geciciKlasor,
        Action<string> log, Action<double> ilerleme, Func<bool> iptal, out long hamBoyut)
    {
        string rawYol = Path.Combine(geciciKlasor, "system.raw");
        using (var za = new AdbZipOkuyucu(zipYolu))
        {
            if (duzen.Tur == "raw")
            {
                AdbZipGirdi g = za.Dizin.Bul(duzen.RawGirdi);
                if (g == null) throw new AdbNoAuthHata("System imaji zip icinde bulunamadi: " + duzen.RawGirdi);
                log("System imaji kopyalaniyor: " + duzen.RawGirdi);
                long toplam = Math.Max(1L, g.Acilmis);
                long yapilan = 0;
                double son = -1;
                try
                {
                    using (var src = za.Akis(g))
                    using (var dst = new FileStream(rawYol, FileMode.Create, FileAccess.Write, FileShare.None))
                    {
                        byte[] tampon = new byte[4 * 1024 * 1024];
                        while (true)
                        {
                            AdbIlerleme.Kontrol(iptal);
                            int n = src.Read(tampon, 0, tampon.Length);
                            if (n <= 0) break;
                            dst.Write(tampon, 0, n);
                            yapilan += n;
                            double oran = Math.Min(1.0, (double)yapilan / toplam);
                            if (oran - son >= 0.005 || oran >= 1.0) { ilerleme(oran); son = oran; }
                        }
                    }
                }
                catch (AdbNoAuthHata) { throw; }
                catch (Exception ex) { throw new AdbNoAuthHata("System imaji okunamadi (" + duzen.RawGirdi + "): " + ex.Message); }
                hamBoyut = g.Acilmis;
                return rawYol;
            }

            var bilgiler = new List<AdbParcaBilgi>();
            long toplamSik = 0, maxSonHepsi = 0;
            bool brGerek = false;
            foreach (var part in duzen.Parcalar)
            {
                AdbZipGirdi tl = za.Dizin.Bul(part.Transfer);
                if (tl == null) throw new AdbNoAuthHata("Transfer list bulunamadi: " + part.Transfer);
                long maxSon;
                List<long[]> araliklar = AdbSdat.YeniAraliklar(za, tl, out maxSon);
                AdbZipGirdi dat = za.Dizin.Bul(part.Dat);
                if (dat == null) throw new AdbNoAuthHata("System parcasi bulunamadi: " + part.Dat);
                toplamSik += Math.Max(0L, dat.Acilmis);
                if (maxSon > maxSonHepsi) maxSonHepsi = maxSon;
                if (part.Sikistirilmis) brGerek = true;
                bilgiler.Add(new AdbParcaBilgi { Parca = part, Araliklar = araliklar, MaxSon = maxSon, Boyut = dat.Acilmis });
            }
            if (toplamSik < 1) toplamSik = 1;
            if (brGerek && !AdbBrotli.Hazirla())
                throw new AdbNoAuthHata("Brotli kutuphanesi bulunamadi. Bu ROM .new.dat.br kullaniyor; brotlidec.dll exe yaninda veya gomulu olmalidir.");

            long yapilanSik = 0;
            double sonOran = -1;
            using (var outFs = new FileStream(rawYol, FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            {
                foreach (var b in bilgiler)
                {
                    AdbIlerleme.Kontrol(iptal);
                    log("System parcasi okunuyor: " + b.Parca.Dat + " (" + b.Araliklar.Count + " aralik)");
                    var yazici = new AdbSdatYazici(outFs, b.Araliklar);
                    AdbZipGirdi datGirdi = za.Dizin.Bul(b.Parca.Dat);
                    if (datGirdi == null) throw new AdbNoAuthHata("System parcasi zip icinde bulunamadi: " + b.Parca.Dat);
                    byte[] tampon = new byte[4 * 1024 * 1024];
                    using (var akis = za.Akis(datGirdi))
                    {
                        if (b.Parca.Sikistirilmis)
                        {
                            using (var br = AdbBrotli.Olustur())
                            {
                                while (true)
                                {
                                    AdbIlerleme.Kontrol(iptal);
                                    int n = akis.Read(tampon, 0, tampon.Length);
                                    if (n <= 0) break;
                                    br.Besle(tampon, n, yazici.Yaz);
                                    yapilanSik += n;
                                    double oran = Math.Min(1.0, (double)yapilanSik / toplamSik);
                                    if (oran - sonOran >= 0.005 || oran >= 1.0) { ilerleme(oran); sonOran = oran; }
                                }
                                if (!br.Tamamlandi) throw new AdbNoAuthHata(b.Parca.Dat + ": brotli akisi tamamlanmadi");
                            }
                        }
                        else
                        {
                            while (true)
                            {
                                AdbIlerleme.Kontrol(iptal);
                                int n = akis.Read(tampon, 0, tampon.Length);
                                if (n <= 0) break;
                                yazici.Yaz(tampon, n);
                                yapilanSik += n;
                                double oran = Math.Min(1.0, (double)yapilanSik / toplamSik);
                                if (oran - sonOran >= 0.005 || oran >= 1.0) { ilerleme(oran); sonOran = oran; }
                            }
                        }
                    }
                    if (b.Araliklar.Count > 0 && !yazici.Tamam)
                        throw new AdbNoAuthHata(b.Parca.Dat + ": veri transfer list'indeki araliklardan eksik");
                }
                outFs.SetLength(maxSonHepsi * 4096L);
                outFs.Flush();
            }
            hamBoyut = maxSonHepsi * 4096L;
            return rawYol;
        }
    }

    // Tek ROM zip'ini yamalar, olusan zip yolunu dondurur.
    public static string Yamala(string kaynak, string hedef, bool uzerineYaz, bool tamDogrulama, bool tusIstemiKaldir,
        Action<string> log, Action<double, string> ilerlemeCb, Func<bool> iptal)
    {
        if (log == null) log = delegate(string s) { };
        var prog = new AdbIlerleme(ilerlemeCb);
        kaynak = Path.GetFullPath(kaynak);
        if (!File.Exists(kaynak)) throw new AdbNoAuthHata("Kaynak dosya bulunamadi: " + kaynak);
        if (string.IsNullOrEmpty(hedef)) hedef = AdbNoAuthSabitler.CiktiYolu(kaynak);
        hedef = Path.GetFullPath(hedef);
        if (string.Equals(kaynak, hedef, StringComparison.OrdinalIgnoreCase)) throw new AdbNoAuthHata("Cikti dosyasi kaynakla ayni olamaz");
        if (File.Exists(hedef) && !uzerineYaz)
            throw new AdbNoAuthHata("Hedef zaten var: " + hedef + " (Uzerine yazmak icin 'Hedef varsa uzerine yaz' secenegini acin.)");
        string ciktiKlasor = Path.GetDirectoryName(hedef);
        if (string.IsNullOrEmpty(ciktiKlasor)) ciktiKlasor = Directory.GetCurrentDirectory();
        Directory.CreateDirectory(ciktiKlasor);
        long kaynakBoyut = new FileInfo(kaynak).Length;

        log("Kaynak: " + kaynak);
        log("Boyut : " + Gb(kaynakBoyut) + " GB");
        log("Hedef : " + hedef);

        var yamalar = new List<KeyValuePair<string, byte[]>>();
        byte[] propVeri = null;
        string geciciKlasor = null, geciciCikti = null;
        try
        {
            AdbZipDizini idx = AdbZipDizini.Oku(kaynak);
            if (idx.Var("scripts/adb_patch.sh") || idx.Var("scripts/build.prop"))
                throw new AdbNoAuthHata("Bu ROM zip zaten ADB no-auth eklenmis gorunuyor (scripts/adb_patch.sh veya scripts/build.prop mevcut).");

            var updaterAdlari = new List<string>();
            foreach (var u in AdbNoAuthSabitler.UpdaterAdlari) if (idx.Var(u)) updaterAdlari.Add(u);
            if (updaterAdlari.Count == 0)
                foreach (var g in idx.Girdiler)
                    if (g.Ad == "updater-script" || g.Ad.EndsWith("/updater-script")) updaterAdlari.Add(g.Ad);
            if (updaterAdlari.Count == 0) throw new AdbNoAuthHata("Zip icinde updater-script bulunamadi");

            using (var za = new AdbZipOkuyucu(kaynak))
            {
                foreach (var ad in updaterAdlari)
                {
                    byte[] orig;
                    try { orig = za.Oku(ad); }
                    catch (AdbNoAuthHata ex)
                    {
                        if (ex.Message.StartsWith("Zip girdisi bulunamadi")) throw;
                        throw new AdbNoAuthHata(ad + ": updater-script okunamadi (" + ex.Message + ")");
                    }
                    int kaldirilan;
                    List<string> ornekler;
                    byte[] yeni = AdbUpdaterScript.Yamala(orig, ad, tusIstemiKaldir, out kaldirilan, out ornekler);
                    yamalar.Add(new KeyValuePair<string, byte[]>(ad, yeni));
                    log("updater-script hazir: " + ad + " (" + orig.Length + " bayt, boyut korunuyor)");
                    if (tusIstemiKaldir)
                    {
                        if (kaldirilan > 0)
                        {
                            log("  tus kombinasyonu istemi kaldirildi: " + kaldirilan + " satir");
                            for (int i = 0; i < Math.Min(2, ornekler.Count); i++)
                            {
                                string o = ornekler[i];
                                if (o.Length > 140) o = o.Substring(0, 140);
                                log("    - " + o);
                            }
                        }
                        else log("  tus kombinasyonu istemi bulunamadi (0 satir)");
                    }
                    else log("  tus kombinasyonu istemi kaldirma kapali");
                }
            }

            AdbSystemDuzeni duzen = AdbSdat.DuzenBul(idx);
            long tahminiHam;
            if (duzen.Tur == "raw") tahminiHam = Math.Max(0L, idx.Bul(duzen.RawGirdi).Acilmis);
            else
            {
                tahminiHam = 0;
                using (var za = new AdbZipOkuyucu(kaynak))
                {
                    foreach (var p in duzen.Parcalar)
                    {
                        var tl = idx.Bul(p.Transfer);
                        long maxSon;
                        AdbSdat.YeniAraliklar(za, tl, out maxSon);
                        long b = maxSon * 4096L;
                        if (b > tahminiHam) tahminiHam = b;
                    }
                }
            }
            long bosAlan = 0;
            try
            {
                string kok = Path.GetPathRoot(hedef);
                bosAlan = new DriveInfo(kok).AvailableFreeSpace;
            }
            catch { }
            long gerekli = Math.Max(tahminiHam, kaynakBoyut) + 512L * 1024 * 1024;
            if (bosAlan > 0 && bosAlan < gerekli)
                throw new AdbNoAuthHata("Yetersiz bos disk alani: gerekli ~" + Gb(gerekli) + " GB, bos " + Gb(bosAlan) + " GB (" + ciktiKlasor + ")");
            log("System imaji: " + duzen.Tur + " | gecici alan ihtiyaci ~" + Gb(tahminiHam) + " GB (bos " + Gb(bosAlan) + " GB)");

            geciciKlasor = Path.Combine(ciktiKlasor, ".addadb_tmp_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Directory.CreateDirectory(geciciKlasor);
            prog.Bildir(0.0, "build.prop cikariliyor...");
            string rawYol = null;
            byte[] propVeriOrijinal;
            try
            {
                long hamBoyut;
                rawYol = HamSistemOlustur(kaynak, idx, duzen, geciciKlasor, log, delegate(double f) { prog.Kismi(f * 0.28); }, iptal, out hamBoyut);
                AdbIlerleme.Kontrol(iptal);
                log("ext4 imajindan /system/build.prop okunuyor...");
                propVeriOrijinal = AdbExt4.SystemBuildPropOku(rawYol);
            }
            finally
            {
                if (rawYol != null && File.Exists(rawYol)) { try { File.Delete(rawYol); } catch { } }
            }

            Dictionary<string, string> bilgi;
            List<string> eklenenler;
            propVeri = AdbBuildProp.Yamala(propVeriOrijinal, out bilgi, out eklenenler);
            log("build.prop: " + propVeriOrijinal.Length + " -> " + propVeri.Length + " bayt");
            string[] goster = { "ro.product.system.model", "ro.product.system.device", "ro.product.system.name", "ro.build.display.id" };
            foreach (var k in goster) { string v; if (bilgi.TryGetValue(k, out v)) log("  " + k + "=" + v); }
            for (int i = 0; i < AdbNoAuthSabitler.PropAnahtarlari.Length; i++)
            {
                string k = AdbNoAuthSabitler.PropAnahtarlari[i];
                log("  " + k + "=" + AdbNoAuthSabitler.PropDegerleri[i] + (eklenenler.Contains(k) ? " (eklendi)" : ""));
            }
            if (propVeri.Length == propVeriOrijinal.Length) log("  (build.prop boyutu degismedi)");

            prog.Bildir(0.30, "ROM zip kopyalaniyor...");
            geciciCikti = Path.Combine(ciktiKlasor, Path.GetFileName(hedef) + ".tmp_" + Guid.NewGuid().ToString("N").Substring(0, 8));
            Kopyala(kaynak, geciciCikti, delegate(double f) { prog.Kismi(0.30 + f * 0.42); }, iptal);

            AdbIlerleme.Kontrol(iptal);
            prog.Bildir(0.74, "updater-script dosyalari yamalaniyor...");
            // Kopya uzerindeki dizini tazele (CRC'ler ve CD konumu guncel olsun)
            foreach (var y in yamalar)
            {
                AdbZipDizini kopyaIdx = AdbZipDizini.Oku(geciciCikti);
                AdbZipGirdi g = kopyaIdx.Bul(y.Key);
                if (g == null) throw new AdbNoAuthHata("Kopyada girdi bulunamadi: " + y.Key);
                AdbZipYama.GirdiYerindeYamala(geciciCikti, kopyaIdx, g, y.Value);
            }
            log("updater-script dosyalari yamalandi");

            prog.Bildir(0.77, "scripts/build.prop ve scripts/adb_patch.sh ekleniyor...");
            AdbZipDizini payloadIdx = AdbZipDizini.Oku(geciciCikti);
            AdbZipYama.PayloadEkle(geciciCikti, payloadIdx, propVeri);
            log("Payload entry'leri eklendi");

            prog.Bildir(0.80, tamDogrulama ? "Dogrulama basliyor..." : "Hizli dogrulama...");
            AdbZipYama.Dogrula(geciciCikti, yamalar, propVeri, tamDogrulama,
                delegate(double f) { prog.Kismi(0.80 + f * 0.20); }, iptal);
            AdbIlerleme.Kontrol(iptal);

            if (File.Exists(hedef) && !uzerineYaz) throw new AdbNoAuthHata("Hedef zaten var: " + hedef);
            if (File.Exists(hedef)) File.Delete(hedef);
            File.Move(geciciCikti, hedef);
            geciciCikti = null;
            prog.Bildir(1.0, "Tamamlandi");
            log("[TAMAM] Olusturuldu: " + hedef);
            log("  boyut: " + new FileInfo(hedef).Length + " bayt (dogrulandi)");
            return hedef;
        }
        finally
        {
            if (geciciCikti != null && File.Exists(geciciCikti)) { try { File.Delete(geciciCikti); } catch { } }
            if (geciciKlasor != null && Directory.Exists(geciciKlasor)) { try { Directory.Delete(geciciKlasor, true); } catch { } }
        }
    }

    // Toplu islem (GUI ve disaridan cagri icin)
    public static List<AdbNoAuthSonuc> TopluIsle(List<string> dosyalar, bool uzerineYaz, bool tamDogrulama, bool tusIstemiKaldir,
        Action<string> log, Action<double, string> ilerleme, Func<bool> iptal)
    {
        if (log == null) log = delegate(string s) { };
        if (ilerleme == null) ilerleme = delegate(double f, string t) { };
        var sonuclar = new List<AdbNoAuthSonuc>();
        int toplam = dosyalar.Count;
        for (int i = 0; i < dosyalar.Count; i++)
        {
            if (iptal != null && iptal())
            {
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = dosyalar[i], Durum = "cancelled", Detay = "Iptal edildi" });
                break;
            }
            string src = dosyalar[i];
            string tam;
            try { tam = Path.GetFullPath(src); } catch { tam = src; }
            string dst = AdbNoAuthSabitler.CiktiYolu(tam);
            log("");
            log("=== [" + (i + 1) + "/" + toplam + "] " + Path.GetFileName(tam) + " ===");
            ilerleme(0.0, "[" + (i + 1) + "/" + toplam + "] " + Path.GetFileName(tam));
            if (!File.Exists(tam))
            {
                log("[HATA] Dosya bulunamadi: " + tam);
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "error", Detay = "Dosya bulunamadi" });
                continue;
            }
            if (File.Exists(dst) && !uzerineYaz)
            {
                log("[ATLANDI] Hedef zaten var: " + dst);
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "skipped", Detay = "Hedef zaten var: " + dst });
                continue;
            }
            try
            {
                string cikti = Yamala(tam, dst, uzerineYaz, tamDogrulama, tusIstemiKaldir, log, ilerleme, iptal);
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "ok", Detay = cikti });
            }
            catch (AdbNoAuthIptal)
            {
                log("[IPTAL] Islem kullanici tarafindan durduruldu.");
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "cancelled", Detay = "Iptal edildi" });
                break;
            }
            catch (AdbNoAuthHata ex)
            {
                log("[HATA] " + ex.Message);
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "error", Detay = ex.Message });
            }
            catch (Exception ex)
            {
                log("[HATA] Beklenmeyen hata: " + ex.GetType().Name + ": " + ex.Message);
                sonuclar.Add(new AdbNoAuthSonuc { Kaynak = tam, Durum = "error", Detay = ex.GetType().Name + ": " + ex.Message });
            }
        }
        ilerleme(1.0, "Bitti");
        return sonuclar;
    }

    // ------------------------------------------------------------------ analiz
    public static string BrotliDurum()
    {
        return AdbBrotli.Hazirla() ? "hazir (brotlidec.dll)" : "yok (brotlidec.dll yuklenemedi)";
    }

    // Zip'i degistirmeden hizli on kontrol: duzen, updater-script, tus istemi, hedef, disk alani
    public static AdbNoAuthAnaliz Analiz(string kaynak)
    {
        var a = new AdbNoAuthAnaliz();
        try { kaynak = Path.GetFullPath(kaynak); } catch { a.Hata = "Gecersiz dosya yolu"; return a; }
        a.Kaynak = kaynak;
        try { a.Cikti = AdbNoAuthSabitler.CiktiYolu(kaynak); } catch { a.Cikti = ""; }
        try
        {
            if (!File.Exists(kaynak)) { a.Hata = "Dosya bulunamadi"; return a; }
            a.KaynakBoyut = new FileInfo(kaynak).Length;
            if (a.Cikti.Length > 0 && File.Exists(a.Cikti))
            {
                a.CiktiVar = true;
                try { a.CiktiBoyut = new FileInfo(a.Cikti).Length; } catch { }
            }
            using (var z = new AdbZipOkuyucu(kaynak))
            {
                AdbZipDizini idx = z.Dizin;
                if (idx.Var("scripts/adb_patch.sh") || idx.Var("scripts/build.prop"))
                {
                    a.ZatenYamali = true;
                    a.Hata = "Bu ROM zip zaten ADB no-auth eklenmis (scripts/ mevcut)";
                    return a;
                }
                foreach (var u in AdbNoAuthSabitler.UpdaterAdlari) if (idx.Var(u)) a.Updaterlar.Add(u);
                if (a.Updaterlar.Count == 0)
                    foreach (var g in idx.Girdiler)
                        if (g.Ad == "updater-script" || g.Ad.EndsWith("/updater-script")) a.Updaterlar.Add(g.Ad);
                if (a.Updaterlar.Count == 0) { a.Hata = "Zip icinde updater-script bulunamadi"; return a; }
                bool adbBlogu = false;
                foreach (var ad in a.Updaterlar)
                {
                    AdbZipGirdi ug = idx.Bul(ad);
                    if (ug == null || ug.Acilmis > 32L * 1024 * 1024) continue;
                    byte[] veri = z.Oku(ug);
                    string metin = Encoding.UTF8.GetString(veri);
                    if (metin.IndexOf("Enabling ADB without authorization dialog...", StringComparison.Ordinal) >= 0
                        || metin.IndexOf("/tmp/adb_patch.sh", StringComparison.Ordinal) >= 0) adbBlogu = true;
                    else a.TusIstemiSatir += AdbUpdaterScript.TusIstemiSay(veri);
                }
                if (adbBlogu) { a.ZatenYamali = true; a.Hata = "updater-script zaten ADB no-auth blogu iceriyor"; return a; }

                AdbSystemDuzeni duzen = AdbSdat.DuzenBul(idx);
                a.Duzen = duzen.Tur;
                if (duzen.Tur == "raw")
                {
                    a.Parcalar.Add(duzen.RawGirdi);
                    AdbZipGirdi rg = idx.Bul(duzen.RawGirdi);
                    a.TahminiHam = rg != null ? rg.Acilmis : 0;
                    a.Brotli = "gerekmiyor";
                }
                else
                {
                    bool br = false;
                    foreach (var p in duzen.Parcalar)
                    {
                        a.Parcalar.Add(p.Dat + "  (+ " + p.Transfer + ")");
                        if (p.Sikistirilmis) br = true;
                        AdbZipGirdi tl = idx.Bul(p.Transfer);
                        if (tl == null) continue;
                        long maxSon;
                        AdbSdat.YeniAraliklar(z, tl, out maxSon);
                        long b = maxSon * 4096L;
                        if (b > a.TahminiHam) a.TahminiHam = b;
                    }
                    a.Brotli = br ? BrotliDurum() : "gerekmiyor (.new.dat sikistirilmamis)";
                }
            }
            try
            {
                string kok = Path.GetPathRoot(a.Cikti);
                if (!string.IsNullOrEmpty(kok)) a.BosAlan = new DriveInfo(kok).AvailableFreeSpace;
            }
            catch { }
            a.Uygun = true;
            return a;
        }
        catch (AdbNoAuthHata ex) { a.Hata = ex.Message; return a; }
        catch (Exception ex) { a.Hata = "Beklenmeyen hata: " + ex.Message; return a; }
    }
}
