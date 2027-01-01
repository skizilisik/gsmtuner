# GSMTuner GUI derleme betigi (taşınabilir - her PC'de çalışır)
# Kullanım: powershell -ExecutionPolicy Bypass -File .\derle.ps1
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path

# Yapi numarasi: her derlemede artar (build.number dosyasinda tutulur)
$noDosya = Join-Path $kok 'build.number'
$yapiNo = 0
if (Test-Path $noDosya) { [void][int]::TryParse((Get-Content $noDosya -Raw).Trim(), [ref]$yapiNo) }
$yapiNo++
[IO.File]::WriteAllText($noDosya, $yapiNo.ToString(), (New-Object Text.UTF8Encoding($false)))
$yapiKaynak = Join-Path $kok 'cs\YapiNo.cs'
[IO.File]::WriteAllText($yapiKaynak, "// build.ps1 tarafindan otomatik olusturulur`r`nstatic class YapiNo { public const string Deger = `"$yapiNo`"; }`r`n", (New-Object Text.UTF8Encoding($false)))
'Yapi no: ' + $yapiNo

$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
$ico = Join-Path $kok 'icon.ico'
$out = Join-Path $kok 'GSMTunerGUI.exe'
$orta = Join-Path $kok 'cs'
$refs = @('System.Windows.Forms.dll','System.Drawing.dll','System.Web.Extensions.dll','System.IO.Compression.dll','System.IO.Compression.FileSystem.dll','System.Security.dll')
$argList = @('/nologo','/target:winexe','/codepage:65001')
$argList += ('/win32icon:"' + $ico + '"')
$manifest = Join-Path $kok 'cs\app.manifest'
if (Test-Path $manifest) { $argList += ('/win32manifest:"' + $manifest + '"') }
$argList += ('/out:"' + $out + '"')
foreach ($r in $refs) { $argList += ('/r:' + $r) }
$argList += (Join-Path $orta 'GSMTunerGui.cs')
$argList += (Join-Path $orta 'Catalogs.cs')
$argList += (Join-Path $orta 'Tema.cs')
$argList += (Join-Path $orta 'AnaEkran11.cs')
$argList += (Join-Path $orta 'Etki.cs')
$argList += (Join-Path $orta 'ApkAnaliz.cs')
$argList += (Join-Path $orta 'SurumBilgisi.cs')
$argList += (Join-Path $orta 'Dil.cs')
$argList += $yapiKaynak
$argList += (Join-Path $orta 'Surum.cs')
$argList += (Join-Path $orta 'OdinEkrani.cs')
$argList += (Join-Path $orta 'ModulEkrani.cs')
$argList += (Join-Path $orta 'PerformansEkrani.cs')
$argList += (Join-Path $orta 'SparseImaj.cs')
$argList += (Join-Path $orta 'ApkKarsilastir.cs')
$argList += (Join-Path $orta 'RomAdbNoAuth.cs')
$argList += (Join-Path $orta 'RomAdbNoAuthEkrani.cs')
$argList += (Join-Path $orta 'CihazKimlik.cs')
$argList += (Join-Path $orta 'CihazKimlikEkrani.cs')
$argList += (Join-Path $orta 'TwrpAddonZip.cs')
$argList += (Join-Path $orta 'TwrpAddonZipEkrani.cs')
$argList += (Join-Path $orta 'WifiSifre.cs')
$argList += (Join-Path $orta 'WifiSifreEkrani.cs')
$argList += (Join-Path $orta 'WifiAdb.cs')
$argList += (Join-Path $orta 'WifiAdbEkrani.cs')
$brotliDec = Join-Path $kok 'brotlidec.dll'
$brotliCommon = Join-Path $kok 'brotlicommon.dll'
if (Test-Path $brotliDec) { $argList += ('/resource:"' + $brotliDec + '",brotlidec.dll') }
if (Test-Path $brotliCommon) { $argList += ('/resource:"' + $brotliCommon + '",brotlicommon.dll') }
$odinDll = Join-Path $kok 'apks\sharpodin\SharpOdinClient.dll'
if (Test-Path $odinDll) {
    $argList += ('/r:"' + $odinDll + '"')
    Copy-Item $odinDll $kok -Force
}
$o = & $csc $argList 2>&1
if ($o) {
    $o
    if ($o -match 'error CS') { exit 1 }
    'UYARILAR VAR (hata yok)'
} else { 'DERLEME HATASIZ' }
