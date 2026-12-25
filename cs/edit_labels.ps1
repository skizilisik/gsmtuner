$src = [System.IO.File]::ReadAllText("D:\1GSMTuner\cs\AnaEkran11.cs")
function Rep($old,$new,$expected){
  $n = @([regex]::Matches($src, [regex]::Escape($old))).Count
  if($n -ne $expected){ throw "Beklenen $expected, bulundu $n : $old" }
  $src = $src.Replace($old,$new)
}
$nl = [Environment]::NewLine

# 1) tek satirlik hata tespiti: 5 keyword
$old1 = 't.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0;'
$new1 = 't.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;'
Rep $old1 $new1 2

# 2) "permission" -> "permission denied"
$old2 = 't.IndexOf("permission", StringComparison.OrdinalIgnoreCase) >= 0;'
$new2 = 't.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0;'
Rep $old2 $new2 1

# 3) flash stdout hata tespiti (N4031 bloðu)
$old3 = '                            bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0;'
$new3 = '                            bool h = t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                  || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;'
Rep $old3 $new3 1

# 4) flash stderr hata tespiti (N4060 bloðu)
$old4 = '                                bool fh = tf.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0;'
$new4 = '                                bool fh = tf.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                                      || tf.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;'
Rep $old4 $new4 1

# 5) prop guncelleme log etiketi (N4233): komutun hata keyword'i varsa [HATA], yoksa [TAMAM]
$old5 = 'Log((c.Length > 0 ? "[HATA] " : "[TAMAM] ") + p + " -> ro.adb.secure=0");'
$new5 = 'bool cHata = c.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || c.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0;' + $nl + '                Log((cHata ? "[HATA] " : "[TAMAM] ") + p + " -> ro.adb.secure=0");'
Rep $old5 $new5 1

# 6) adb_enabled ok mantigi (N4492)
$old6 = 'bool ok = sonuc == "1" || (db == null && !settingsVar);'
$new6 = 'bool ok;' + $nl + '        if (db != null && sqlite) ok = sonuc == "1";' + $nl + '        else if (settingsVar) ok = !(cikti.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0 || cikti.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0);' + $nl + '        else ok = true; // atlandi / atlanabilir'
Rep $old6 $new6 1

# 7) TWRP HATA etiketi bloðu (N3822)
$old7 = '                if (t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                    || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0)'
$new7 = '                if (t.IndexOf("error", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                    || t.IndexOf("failed", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                    || t.IndexOf("permission denied", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                    || t.IndexOf("no such", StringComparison.OrdinalIgnoreCase) >= 0' + $nl + '                    || t.IndexOf("cannot ", StringComparison.OrdinalIgnoreCase) >= 0)'
Rep $old7 $new7 1

[IO.File]::WriteAllText("D:\1GSMTuner\cs\AnaEkran11.cs", $src)
Write-Output "OK: duzeltme tamamlandi."
