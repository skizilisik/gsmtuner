$lines = [System.IO.File]::ReadAllLines("D:\1GSMTuner\cs\AnaEkran11.cs")
# 1) ScrcpyTelefonSecimForm sinifi (ve onu aciklayan yorum) kaldir
$start = -1; $gsmt = -1
for($i=0;$i -lt $lines.Count;$i++){
  if($lines[$i] -like "// scrcpy telefon secim penceresi*") { $start = $i }
  if($lines[$i] -like "// GSMTuner 1.1*") { $gsmt = $i; break }
}
if($start -lt 0 -or $gsmt -lt 0){ throw "sinif bloklari bulunamadý" }
$lines = $lines[0..($start-1)] + $lines[$gsmt..($lines.Count-1)]

# 2) AcScrcpyTelefonSecimi metodunu kaldýr
$start = -1; $bit = -1
for($i=0;$i -lt $lines.Count;$i++){
  if($lines[$i] -like "    void AcScrcpyTelefonSecimi()*") { $start = $i }
  if($lines[$i] -like "    void BaslatScrcpy(GuiCihaz c)*") { $bit = $i; break }
}
if($start -lt 0 -or $bit -lt 0){ throw "AcScrcpyTelefonSecimi bulunamadý" }
$lines = $lines[0..($start-1)] + $lines[$bit..($lines.Count-1)]

# 3) metin dogrulamasi
$src = [string]::Join("`n", $lines)
$old3 = "        AcScrcpyTelefonSecimi();`n    }"
$new3 = '        if (secilen == null) { Toast("Önce cihaz seçin.", Tema.Uyari); return; }' + [Environment]::NewLine + '        BaslatScrcpy(secilen);' + [Environment]::NewLine + '    }'
if($src.IndexOf($old3) -lt 0){ throw "ScrcpyCalistir bloku bulunamadý" }
$src = $src.Replace($old3, $new3)
if($src -notmatch "BaslatScrcpy\(secilen\);"){ throw "BaslatScrcpy(secilen) eklenmedi" }
$old4 = "        if (secilen == null) secilen = c;`n"
if($src.IndexOf($old4) -lt 0){ throw "BaslatScrcpy satir bulunamadý" }
$src = $src.Replace($old4, "")
[IO.File]::WriteAllLines("D:\1GSMTuner\cs\AnaEkran11.cs", $src)
Write-Output "OK scrcpy secim formu kaldýrýldý."
