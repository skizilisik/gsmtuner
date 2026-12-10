# AGENTS.md - AI geliştirici notları

Bu proje: **GSMTuner** - Windows WinForms (C# 5, .NET Framework 4.x) Android/Samsung cihaz aracı.
Amaç: adb tabanlı paket yönetimi, yedekleme, APK düzenleme, recovery/bootloader işlemleri, bölüm yedeği, terminal, dosya yöneticisi.

## Derleme
```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```
Beklenen çıktı: `DERLEME HATASIZ`

## Zorunlu kurallar
- **C# 5:** string interpolation `$""`, `?.`, `nameof`, expression-bodied üyeler, pattern matching, tuples, `out var`, local functions YASAK.
- **Kodlama:** Tüm `.cs` dosyaları UTF-8 (BOM'suz). PowerShell'de `Get-Content` / `Set-Content` KULLANMA; şunu kullan:
  `[IO.File]::ReadAllText($yol, [Text.Encoding]::UTF8)` ve `[IO.File]::WriteAllText($yol, $m, (New-Object Text.UTF8Encoding($false)))`
- **Mantık değerlerini çevirme:** `"kaldirildi"`, `"açık"`, `"kapalı"`, `"device"`, `"recovery"`, `"offline"`, `"unauthorized"` gibi değerler kod içinde karşılaştırılır; ekranda gösterilse bile değiştirilirse program bozulur.
- **Derlemeden önce** çalışan uygulamayı kapat: `Get-Process GSMTunerGUI -ErrorAction SilentlyContinue | Stop-Process -Force`
- **Yeni .cs dosyası** eklediysen `derle.ps1`'e de ekle.

## Kaynak haritası
- `cs/GSMTunerGui.cs` - adb çekirdeği, `AppForm` (uygulamalar ekranı), `HesapForm`, `GuiDb`, `MainForm` (partial), `GuiProgram.Main`
- `cs/AnaEkran11.cs` - `MainForm` (partial): 1.1 arayüzü ve tüm yeni modüller/ekranlar
- `cs/Tema.cs` - tema renkleri + özel kontroller (KartPanel, Rozet, Cip, PilKontrol...)
- `cs/Etki.cs` - paket etki analizi
- `cs/ApkAnaliz.cs` - APK analizi (AXML manifest okuyucu, DEX tarama)
- `cs/Catalogs.cs` - 144 paketlik katalog

## Detaylar
- `DEV_NOTLARI.md` - yeni PC kurulumu, mimari, tuzaklar
- `DURUM.md` - kronolojik değişiklik günlüğü
- `GSM_TOOL_PLAN.md` - kalan özellikler / yol haritası

## Test
1. `derle.ps1` -> `DERLEME HATASIZ`
2. Exe'yi başlat, 9 sn bekle -> pencere başlığı `GSMTuner 1.1`
3. Telefon bağlıysa `adb devices -l` ve Cihazlar > Yenile

## Kullanıcı kuralları
- Her telefon işleminden önce kullanıcıya sorulur.
- Her değişiklikten önce yedek alınır.
