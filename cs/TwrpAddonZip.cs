// SPDX-License-Identifier: GPL-3.0-only
// TWRP addon zip uretici (bagimsiz flashlanabilir zip).
// Locale varsayilanini ayarlayan minimal updater-script uretir.

using System;
using System.Collections.Generic;
using System.IO;
using System.Text;

static class TwrpAddonZip
{
    public static string VarsayilanLocale = "tr-TR";

    public static string LocaleAddonScript(string locale, IList<string> propYollar)
    {
        if (string.IsNullOrEmpty(locale)) locale = VarsayilanLocale;
        var sb = new StringBuilder();
        sb.AppendLine("#!/sbin/sh");
        sb.AppendLine("# GSMTuner addon zip - varsayilan locale");
        sb.AppendLine("OUTFD=${2:-1}");
        sb.AppendLine("ui_print() { echo \"ui_print $1\" >> /proc/self/fd/$OUTFD; echo \"ui_print\" >> /proc/self/fd/$OUTFD; }");
        sb.AppendLine("ui_print \"GSMTuner: varsayilan locale = " + locale + "\"");
        sb.AppendLine("LOCALE=\"" + locale + "\"");
        sb.AppendLine("LANG=\"" + locale.Split('-')[0] + "\"");
        sb.AppendLine("patch_prop() {");
        sb.AppendLine("  f=\"$1\"");
        sb.AppendLine("  if [ -f \"$f\" ]; then");
        sb.AppendLine("    cp -f \"$f\" \"${f}.gsmtuner.bak\" 2>/dev/null || true");
        sb.AppendLine("    if grep -q '^ro.product.locale=' \"$f\"; then sed -i \"s/^ro.product.locale=.*/ro.product.locale=$LOCALE/\" \"$f\"; else echo \"ro.product.locale=$LOCALE\" >> \"$f\"; fi");
        sb.AppendLine("    if grep -q '^persist.sys.locale=' \"$f\"; then sed -i \"s/^persist.sys.locale=.*/persist.sys.locale=$LOCALE/\" \"$f\"; else echo \"persist.sys.locale=$LOCALE\" >> \"$f\"; fi");
        sb.AppendLine("    if grep -q '^ro.product.locale.language=' \"$f\"; then sed -i \"s/^ro.product.locale.language=.*/ro.product.locale.language=$LANG/\" \"$f\"; fi");
        sb.AppendLine("    if grep -q '^ro.product.locale.region=' \"$f\"; then sed -i \"s/^ro.product.locale.region=.*/ro.product.locale.region=TR/\" \"$f\"; fi");
        sb.AppendLine("    if grep -q '^ro.product.system.locale=' \"$f\"; then sed -i \"s/^ro.product.system.locale=.*/ro.product.system.locale=$LOCALE/\" \"$f\"; fi");
        sb.AppendLine("    ui_print \"[TAMAM] $f\"");
        sb.AppendLine("  else");
        sb.AppendLine("    ui_print \"[ATLANDI] $f (yok)\"");
        sb.AppendLine("  fi");
        sb.AppendLine("}");
        sb.AppendLine("mount_part() {");
        sb.AppendLine("  p=\"$1\"; mnt=\"$2\"; blk=\"/dev/block/by-name/$p\"");
        sb.AppendLine("  mkdir -p \"$mnt\" 2>/dev/null || true");
        sb.AppendLine("  mount \"$mnt\" 2>/dev/null || mount -o rw \"$blk\" \"$mnt\" 2>/dev/null || mount -t ext4 \"$blk\" \"$mnt\" 2>/dev/null || mount -t erofs -o ro \"$blk\" \"$mnt\" 2>/dev/null || true");
        sb.AppendLine("  mount -o remount,rw \"$mnt\" 2>/dev/null || mount -o remount,rw \"$blk\" \"$mnt\" 2>/dev/null || true");
        sb.AppendLine("}");
        sb.AppendLine("ui_print \"Mount...\"");
        sb.AppendLine("mount_part system /system_root");
        sb.AppendLine("mount_part product /product");
        sb.AppendLine("mount_part vendor /vendor");
        sb.AppendLine("mount_part system_ext /system_ext");
        sb.AppendLine("mount /system 2>/dev/null || true");
        sb.AppendLine("mount -o remount,rw /system 2>/dev/null || true");
        sb.AppendLine("ui_print \"Patch...\"");
        if (propYollar != null)
        {
            foreach (var p in propYollar)
            {
                if (string.IsNullOrEmpty(p)) continue;
                sb.AppendLine("patch_prop \"" + p.Replace("\"", "") + "\"");
            }
        }
        sb.AppendLine("sync");
        sb.AppendLine("ui_print \"GSMTuner: tamam. Yeniden baslatin.\"");
        sb.AppendLine("exit 0");
        return sb.ToString().Replace("\r\n", "\n");
    }

    public static void YazZip(string cikisZip, string updateBinaryIcerik, Action<string> log)
    {
        if (log == null) log = delegate { };
        string dir = Path.GetDirectoryName(cikisZip);
        if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);

        var entries = new List<ZipEntry>();
        entries.Add(new ZipEntry("META-INF/com/google/android/update-binary", Encoding.UTF8.GetBytes(updateBinaryIcerik ?? "")));
        entries.Add(new ZipEntry("META-INF/com/google/android/updater-script", Encoding.UTF8.GetBytes("# GSMTuner addon zip\nui_print \"GSMTuner addon\"\n")));

        using (var fs = new FileStream(cikisZip, FileMode.Create, FileAccess.Write, FileShare.None))
        using (var bw = new BinaryWriter(fs))
        {
            var merkez = new List<byte[]>();
            foreach (var e in entries)
            {
                byte[] name = Encoding.UTF8.GetBytes(e.Ad);
                byte[] data = e.Data ?? new byte[0];
                uint crc = Crc32(data);
                uint size = (uint)data.Length;
                long localOfs = fs.Position;

                bw.Write((uint)0x04034b50);
                bw.Write((ushort)20);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write((ushort)0);
                bw.Write(crc);
                bw.Write(size);
                bw.Write(size);
                bw.Write((ushort)name.Length);
                bw.Write((ushort)0);
                bw.Write(name);
                bw.Write(data);

                var ms = new MemoryStream();
                var cw = new BinaryWriter(ms);
                cw.Write((uint)0x02014b50);
                ushort madeBy = e.Ad.EndsWith("update-binary", StringComparison.Ordinal) ? (ushort)((3 << 8) | 20) : (ushort)20;
                cw.Write(madeBy);
                cw.Write((ushort)20);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                cw.Write(crc);
                cw.Write(size);
                cw.Write(size);
                cw.Write((ushort)name.Length);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                cw.Write((ushort)0);
                uint extAttr = e.Ad.EndsWith("update-binary", StringComparison.Ordinal) ? (uint)(Convert.ToInt32("100755", 8) << 16) : (uint)0;
                cw.Write(extAttr);
                cw.Write((uint)localOfs);
                cw.Write(name);
                cw.Flush();
                merkez.Add(ms.ToArray());
            }

            long merkezOfs = fs.Position;
            foreach (var ch in merkez) bw.Write(ch);
            long merkezBoy = fs.Position - merkezOfs;

            bw.Write((uint)0x06054b50);
            bw.Write((ushort)0);
            bw.Write((ushort)0);
            bw.Write((ushort)entries.Count);
            bw.Write((ushort)entries.Count);
            bw.Write((uint)merkezBoy);
            bw.Write((uint)merkezOfs);
            bw.Write((ushort)0);
        }
        log("[TAMAM] Addon zip: " + cikisZip);
    }

    static uint Crc32(byte[] data)
    {
        uint crc = 0xFFFFFFFF;
        for (int i = 0; i < data.Length; i++)
        {
            crc ^= data[i];
            for (int j = 0; j < 8; j++)
                crc = (crc & 1) != 0 ? (crc >> 1) ^ 0xEDB88320u : (crc >> 1);
        }
        return crc ^ 0xFFFFFFFF;
    }

    class ZipEntry
    {
        public string Ad;
        public byte[] Data;
        public ZipEntry(string ad, byte[] data) { Ad = ad; Data = data; }
    }
}
