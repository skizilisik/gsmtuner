$src = [System.IO.File]::ReadAllText("D:\1GSMTuner\cs\AnaEkran11.cs")
$out = @()

# 1) sideload log: c.Length>0 ? "[HATA] " : "[TAMAM] "
$old = 'Log((c.Length > 0 ? "[HATA] " : "[TAMAM] ") + p + " -> ro.adb.secure=0");'
$new = 'Log((c.Length > 0 ? "[TAMAM] " : "[HATA] ") + p + " -> ro.adb.secure=0");'
if($src -match $old){ $src = $src.Replace($old,$new); }

# 2) prop dosyalar log etiketi (N4219): "Prop dosyalar: (Yok)" etc. Actually check Log("Prop dosyalar: " + (bulunan.Count > 0 ? string.Join(", ", bulunan.ToArray()) : "(yok)")).
# Not needed maybe.

# 3) adb_enabled=1 log N4494: currently uses ok only partially. Replace whole line.
$old = 'Log((ok ? "[TAMAM] " : "[HATA] ") + "adb_enabled=1 (" + (db != null && sqlite ? "sqlite3" : (settingsVar ? "settings" : "atland�")) + "): " + (cikti.Length > 0 ? cikti : "ok") + (sonuc.Length > 0 ? " � okunan=" + sonuc : ""));'
$new = 'bool ok; if (db != null && sqlite) ok = sonuc == "1"; else if (settingsVar) { ok = !(cikti.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0); } else { ok = true; // atlandi / atlanabilir }' + [Environment]::NewLine + '        Log((ok ? "[TAMAM] " : "[HATA] ") + "adb_enabled=1 (" + (db != null && sqlite ? "sqlite3" : (settingsVar ? "settings" : "atland�")) + "): " + (cikti.Length > 0 ? cikti : "ok") + (sonuc.Length > 0 ? " okunan=" + sonuc : ""));'
if($src -match $old){ $src = $src.Replace($old,$new); }

# 4) BaslatScrcpy: remove "if (secilen == null) secilen = c;" line.
$old = 'void BaslatScrcpy(GuiCihaz c)\n    {\n        if (secilen == null) secilen = c;\n        string exe = ScrcpyExe();'
$new = 'void BaslatScrcpy(GuiCihaz c)\n    {\n        string exe = ScrcpyExe();'
if($src -match $old){ $src = $src.Replace($old,$new); }

# 5) ScrcpyCalistir: keep existing (it calls BaslatScrcpy(secilen)). Maybe fine.

# 6) EkranGoruntusu: add WaitForExit and exit code check.
$old = '            var psi = new ProcessStartInfo("adb");'
# find block around 6115-6133. Let's just replace "p.WaitForExit()" later after we locate.

# 7) cHata bool definitions: already added many. Need ensure all occurrences include "no such". Already done by previous edit? We wrote edit_labels2.ps1 but didn't apply. Let me just do a simple regex replace across file for each pattern.

# Simpler: use ReplaceAll for known old strings.

# Let me just do targeted replaces via multiple calls.

Write-Host "Script written"
