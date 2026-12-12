// SPDX-License-Identifier: GPL-3.0-only

using System;
using System.IO;
using System.Linq;
using System.Windows.Forms;

partial class MainForm
{
    const uint SPARSE_MAGIC = 0xED26FF3A;

    // Sparse <-> ham imaj donusturucu (simg2img / img2simg)
    void SparseDonustur()
    {
        var ofd = new OpenFileDialog { Filter = "İmaj (*.img)|*.img|Tüm dosyalar|*.*", Title = "Sparse veya ham imaj seçin" };
        if (ofd.ShowDialog(this) != DialogResult.OK) return;
        string girdi = ofd.FileName;
        bool sparse = SparseMi(girdi);
        var sfd = new SaveFileDialog { Filter = "İmaj (*.img)|*.img", FileName = Path.GetFileNameWithoutExtension(girdi) + (sparse ? "_raw" : "_sparse") + ".img" };
        if (sfd.ShowDialog(this) != DialogResult.OK) return;
        if (Path.GetFullPath(sfd.FileName).Equals(Path.GetFullPath(girdi), StringComparison.OrdinalIgnoreCase)) { Toast("Kaynak ve hedef aynı olamaz.", Tema.Uyari); return; }
        Cursor = Cursors.WaitCursor;
        try
        {
            if (sparse) SparseToRaw(girdi, sfd.FileName);
            else RawToSparse(girdi, sfd.FileName);
            long boy = new FileInfo(sfd.FileName).Length;
            Log((sparse ? "Sparse -> ham" : "Ham -> sparse") + " tamam: " + sfd.FileName + "  (" + (boy / 1024 / 1024) + " MB)");
            Toast("Dönüştürme tamam.", Tema.Basari);
        }
        catch (Exception ex) { Log("Dönüştürme hatası: " + ex.Message); Toast("Dönüştürme hatası (log).", Tema.Hata); }
        finally { Cursor = Cursors.Default; }
    }

    bool SparseMi(string yol)
    {
        try
        {
            using (var fs = File.OpenRead(yol))
            {
                var b = new byte[4];
                if (fs.Read(b, 0, 4) < 4) return false;
                return BitConverter.ToUInt32(b, 0) == SPARSE_MAGIC;
            }
        }
        catch { return false; }
    }

    void SparseToRaw(string girdi, string cikti)
    {
        using (var fs = File.OpenRead(girdi))
        using (var o = File.Create(cikti))
        {
            var br = new BinaryReader(fs);
            if (br.ReadUInt32() != SPARSE_MAGIC) throw new Exception("Sparse başlığı değil");
            br.ReadUInt16();
            br.ReadUInt16();
            ushort fhs = br.ReadUInt16();
            br.ReadUInt16();
            uint blk = br.ReadUInt32();
            uint totalBlk = br.ReadUInt32();
            uint chunks = br.ReadUInt32();
            br.ReadUInt32();
            if (fhs > 28) fs.Seek(fhs - 28, SeekOrigin.Current);
            var tampon = new byte[1024 * 1024];
            for (uint c = 0; c < chunks; c++)
            {
                long bas = fs.Position;
                ushort tip = br.ReadUInt16();
                br.ReadUInt16();
                uint cs = br.ReadUInt32();
                uint ts = br.ReadUInt32();
                long kalan = (long)cs * blk;
                if (tip == 0xCAC1)
                {
                    while (kalan > 0)
                    {
                        int n = (int)Math.Min(tampon.Length, kalan);
                        int ok = fs.Read(tampon, 0, n);
                        if (ok <= 0) throw new Exception("Beklenmedik dosya sonu");
                        o.Write(tampon, 0, ok);
                        kalan -= ok;
                    }
                }
                else if (tip == 0xCAC2)
                {
                    var desen = br.ReadBytes(4);
                    for (int i = 0; i < tampon.Length; i++) tampon[i] = desen[i % 4];
                    while (kalan > 0)
                    {
                        int n = (int)Math.Min(tampon.Length, kalan);
                        o.Write(tampon, 0, n);
                        kalan -= n;
                    }
                }
                else if (tip == 0xCAC3)
                {
                    Array.Clear(tampon, 0, tampon.Length);
                    while (kalan > 0)
                    {
                        int n = (int)Math.Min(tampon.Length, kalan);
                        o.Write(tampon, 0, n);
                        kalan -= n;
                    }
                }
                else if (tip == 0xCAC4) br.ReadUInt32();
                else throw new Exception("Bilinmeyen chunk tipi: " + tip);
                long tuketilen = fs.Position - bas;
                if (ts > tuketilen) fs.Seek(ts - tuketilen, SeekOrigin.Current);
            }
            long beklenen = (long)totalBlk * blk;
            if (o.Length < beklenen) o.SetLength(beklenen);
        }
    }

    void RawToSparse(string girdi, string cikti)
    {
        const uint blk = 4096;
        using (var fs = File.OpenRead(girdi))
        using (var o = File.Create(cikti))
        {
            var bw = new BinaryWriter(o);
            long boy = fs.Length;
            uint totalBlk = (uint)((boy + blk - 1) / blk);
            bw.Write(SPARSE_MAGIC);
            bw.Write((ushort)1);
            bw.Write((ushort)0);
            bw.Write((ushort)28);
            bw.Write((ushort)12);
            bw.Write(blk);
            bw.Write(totalBlk);
            bw.Write((uint)0); // chunk sayisi sonra
            bw.Write((uint)0);
            var tampon = new byte[blk * 128];
            uint kalan = totalBlk;
            uint chunkSay = 0;
            while (kalan > 0)
            {
                int grup = (int)Math.Min(128, kalan);
                int hedefBayt = grup * (int)blk;
                Array.Clear(tampon, 0, hedefBayt);
                int okunan = 0;
                while (okunan < hedefBayt)
                {
                    int n = fs.Read(tampon, okunan, hedefBayt - okunan);
                    if (n <= 0) break;
                    okunan += n;
                }
                int blokSay = (okunan + (int)blk - 1) / (int)blk;
                if (blokSay == 0) break;
                bool sifir = true;
                for (int i = 0; i < okunan; i++) if (tampon[i] != 0) { sifir = false; break; }
                if (sifir)
                {
                    bw.Write((ushort)0xCAC3);
                    bw.Write((ushort)0);
                    bw.Write((uint)blokSay);
                    bw.Write((uint)12);
                }
                else
                {
                    bw.Write((ushort)0xCAC1);
                    bw.Write((ushort)0);
                    bw.Write((uint)blokSay);
                    bw.Write((uint)(12 + blokSay * (int)blk));
                    bw.Write(tampon, 0, blokSay * (int)blk);
                }
                chunkSay++;
                kalan -= (uint)blokSay;
            }
            bw.Flush();
            o.Position = 20;
            bw.Write(chunkSay);
            bw.Flush();
        }
    }
}
