# GSMTuner GUI derleme betigi (taşınabilir - her PC'de çalışır)
# Kullanım: powershell -ExecutionPolicy Bypass -File .\derle.ps1
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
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
$argList += (Join-Path $orta 'OdinEkrani.cs')
$argList += (Join-Path $orta 'ModulEkrani.cs')
$argList += (Join-Path $orta 'PerformansEkrani.cs')
$argList += (Join-Path $orta 'SparseImaj.cs')
$argList += (Join-Path $orta 'ApkKarsilastir.cs')
$odinDll = Join-Path $kok 'apks\sharpodin\SharpOdinClient.dll'
if (Test-Path $odinDll) {
    $argList += ('/r:"' + $odinDll + '"')
    Copy-Item $odinDll $kok -Force
}
$o = & $csc $argList 2>&1
if ($o) {
    $o
    if ($o -match ': error ') { exit 1 }
    'UYARILAR VAR (hata yok)'
} else { 'DERLEME HATASIZ' }
