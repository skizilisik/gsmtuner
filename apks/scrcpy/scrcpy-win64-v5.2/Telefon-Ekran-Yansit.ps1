# Tek tikla: bagli telefonlari listele, sec, ekrani PC'ye yansit (bagimsiz)
$ErrorActionPreference = 'SilentlyContinue'
$kok = Split-Path -Parent $MyInvocation.MyCommand.Path
$adb = Join-Path $kok 'adb.exe'
$scrcpy = Join-Path $kok 'scrcpy.exe'
[Console]::OutputEncoding = [System.Text.Encoding]::UTF8
$host.UI.RawUI.WindowTitle = 'Telefon Ekran Yansit'

function Yaz($renk, $metin) { Write-Host $metin -ForegroundColor $renk }

if (-not (Test-Path $adb)) { Yaz Red "adb.exe bulunamadi: $adb"; Read-Host 'Kapatmak icin Enter'; exit 1 }
if (-not (Test-Path $scrcpy)) { Yaz Red "scrcpy.exe bulunamadi: $scrcpy"; Read-Host 'Kapatmak icin Enter'; exit 1 }

while ($true) {
    Clear-Host
    Yaz Cyan '========================================='
    Yaz Cyan '   TELEFON EKRANINI PC''YE YANSIT (scrcpy)'
    Yaz Cyan '========================================='
    Write-Host ''

    # ADB sunucusunu bu klasorden baslat
    & $adb start-server 2>$null | Out-Null
    $ham = & $adb devices -l 2>$null

    $cihazlar = @()
    foreach ($sat in $ham) {
        $t = ('' + $sat).Trim()
        if ($t.Length -eq 0) { continue }
        if ($t -like 'List of devices*') { continue }
        $p = $t -split '\s+'
        if ($p.Count -lt 2) { continue }
        $seri = $p[0]
        $durum = $p[1]
        $model = ''
        $urun = ''
        foreach ($x in $p) {
            if ($x -like 'model:*') { $model = $x.Substring(6) }
            if ($x -like 'product:*') { $urun = $x.Substring(8) }
        }
        $cihazlar += [PSCustomObject]@{ Seri=$seri; Durum=$durum; Model=$model; Urun=$urun }
    }

    if ($cihazlar.Count -eq 0) {
        Yaz Yellow 'Bagli telefon bulunamadi.'
        Write-Host ''
        Write-Host 'Kontrol edin:'
        Write-Host ' - USB kablo takili mi?'
        Write-Host ' - Telefonda USB hata ayiklama (ADB) acik mi?'
        Write-Host ' - Telefonda "Bu bilgisayara izin ver" onaylandi mi?'
        Write-Host ''
        Yaz DarkGray '[R] Yenile    [Q] Cikis'
        $sec = Read-Host 'Secim'
        if ($sec -match '^[qQ]') { exit 0 }
        continue
    }

    Yaz Green ("Bagli cihazlar: " + $cihazlar.Count)
    Write-Host ''
    $i = 1
    foreach ($c in $cihazlar) {
        $ad = $c.Model
        if ([string]::IsNullOrWhiteSpace($ad)) { $ad = $c.Urun }
        if ([string]::IsNullOrWhiteSpace($ad)) { $ad = '(model bilinmiyor)' }
        $durumRenk = 'Gray'
        $durumNot = ''
        if ($c.Durum -eq 'device') { $durumRenk = 'Green'; $durumNot = 'HAZIR' }
        elseif ($c.Durum -eq 'unauthorized') { $durumRenk = 'Yellow'; $durumNot = 'YETKISIZ (telefonda izin ver)' }
        elseif ($c.Durum -eq 'offline') { $durumRenk = 'Red'; $durumNot = 'CEVRIMDISI' }
        elseif ($c.Durum -eq 'recovery') { $durumRenk = 'Cyan'; $durumNot = 'RECOVERY' }
        else { $durumNot = $c.Durum }

        Write-Host ("  [$i] ") -NoNewline -ForegroundColor White
        Write-Host ($ad + '  ') -NoNewline -ForegroundColor White
        Write-Host ($c.Seri + '  ') -NoNewline -ForegroundColor DarkGray
        Write-Host $durumNot -ForegroundColor $durumRenk
        $i++
    }

    Write-Host ''
    Yaz DarkGray 'Yansitilacak telefonun numarasini yazip ENTER''a basin.'
    Yaz DarkGray '[R] Yenile    [A] Tumunu ac (ayri pencereler)    [Q] Cikis'
    $sec = Read-Host 'Secim'
    if ($sec -match '^[qQ]') { exit 0 }
    if ($sec -match '^[rR]$' -or [string]::IsNullOrWhiteSpace($sec)) { continue }

    if ($sec -match '^[aA]$') {
        $hazir = @($cihazlar | Where-Object { $_.Durum -eq 'device' })
        if ($hazir.Count -eq 0) { Yaz Yellow 'Yansitilacak HAZIR cihaz yok.'; Start-Sleep -Seconds 2; continue }
        foreach ($c in $hazir) {
            Yaz Cyan ("Aciliyor: " + $c.Seri)
            Start-Process -FilePath $scrcpy -ArgumentList @('-s', $c.Seri) -WorkingDirectory $kok
        }
        Start-Sleep -Seconds 1
        continue
    }

    $no = 0
    if (-not [int]::TryParse($sec, [ref]$no) -or $no -lt 1 -or $no -gt $cihazlar.Count) {
        Yaz Red 'Gecersiz secim.'
        Start-Sleep -Seconds 1
        continue
    }

    $secilen = $cihazlar[$no - 1]
    if ($secilen.Durum -ne 'device') {
        Yaz Yellow ("Bu cihaz durumu '$($secilen.Durum)'. Yine de denensin mi? (E/H)")
        $eh = Read-Host
        if ($eh -notmatch '^[eEyY]') { continue }
    }

    Yaz Cyan ''
    Yaz Cyan ("Yansitiliyor: " + $secilen.Seri)
    Yaz DarkGray 'Kapatmak icin scrcpy penceresini kapatin.'
    Write-Host ''
    & $scrcpy -s $secilen.Seri
    if ($LASTEXITCODE -ne 0) {
        Yaz Red ("scrcpy hata kodu: " + $LASTEXITCODE)
        Read-Host 'Devam etmek icin Enter'
    }
    # scrcpy kapaninca listeye don
}
