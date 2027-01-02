// SPDX-License-Identifier: GPL-3.0-only

// SURUM NUMARASININ TEK KAYNAGI
// Taban surumu burada degistir; yapi numarasi (YapiNo) her derlemede build.ps1 tarafindan artirilir.
static class Surum
{
    public const string Ana = "1.2.1";

    public static string Tam { get { return Ana + "." + YapiNo.Deger; } }

    public static string Etiket { get { return "GSMTuner " + Tam; } }
}
