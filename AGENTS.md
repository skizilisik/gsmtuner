# AGENTS.md - Notes for AI developers

This project: **GSMTuner** - a Windows WinForms (C# 5, .NET Framework 4.x) toolkit for Android/Samsung devices.
Purpose: adb-based package management, backup, APK editing, recovery/bootloader operations, partition backup, terminal, file manager.

## Build
```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```
Expected: `DERLEME HATASIZ`. The script exits with code 1 on compile errors.

## Mandatory rules
- **C# 5 only:** no string interpolation `$""`, no `?.`, `nameof`, expression-bodied members, pattern matching, tuples, `out var`, local functions.
- **Encoding:** all `.cs` files are UTF-8 (no BOM). Never use `Get-Content` / `Set-Content` in PowerShell; use:
  `[IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)` and `[IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))`
- **Never translate logic values:** `"kaldirildi"`, `"açık"`, `"kapalı"`, `"device"`, `"recovery"`, `"offline"`, `"unauthorized"` are compared in code; changing them breaks the app.
- **Before building** stop the running app: `Get-Process GSMTunerGUI -ErrorAction SilentlyContinue | Stop-Process -Force`
- **New .cs file?** Add it to `build.ps1` as well.

## Source map
- `cs/GSMTunerGui.cs` - adb core, `AppForm` (apps screen), `HesapForm`, `GuiDb`, `MainForm` (partial), `GuiProgram.Main`
- `cs/AnaEkran11.cs` - `MainForm` (partial): 1.1 UI and all new modules/screens
- `cs/Tema.cs` - theme colors + custom controls (KartPanel, Rozet, Cip, PilKontrol...)
- `cs/Etki.cs` - package impact analysis
- `cs/ApkAnaliz.cs` - APK analysis (AXML manifest reader, ARSC resolver, DEX scanning)
- `cs/Catalogs.cs` - 144-package catalog
- `cs/Dil.cs` - lightweight i18n layer (TR -> EN dictionary)
- `cs/RomAdbNoAuth.cs` - native engine: ROM zip ADB no-auth patcher (manual zip64 reader/writer, sdat/brotli, ext4 build.prop reader, updater-script patcher, verification, analysis). Brotli P/Invoke via `brotlidec.dll` + `brotlicommon.dll` (side files AND embedded resources in the exe).
- `cs/RomAdbNoAuthEkrani.cs` - `MainForm` partial: "ROM ADB No-Auth" screen (`romadbfix` key, `KurRomAdbFixEkrani`).
- `cs/CihazKimlik.cs` - native TWRP device-identity engine: catalog (S26 family, variants) + pure prop transform (`HedefPropDegerleri`, `Uygula`) + fingerprint/description/flavor derivation (AOSP `property_service.cpp` rules). Safe to unit-test standalone.
- `cs/CihazKimlikEkrani.cs` - `MainForm` partial: "Cihaz Kimliği Değiştir" screen (`twrpkimlik` key, `KurCihazKimlikEkrani`): read-only scan of writable/system and EROFS read-only props, family/model/variant + custom fields, backup-first apply with read-back verification, restore from `backup/cihaz_kimlik/<serial>_<ts>`.
- Other partial screens: `OdinEkrani.cs`, `ModulEkrani.cs`, `PerformansEkrani.cs`, `ApkKarsilastir.cs`, `SparseImaj.cs`.

## More details
- `DEV_NOTES.md` - new-PC setup, architecture, pitfalls
- `CHANGELOG.md` - chronological changelog
- `ROADMAP.md` - remaining features / roadmap

## Test
1. `build.ps1` -> `DERLEME HATASIZ` (also embeds `brotlidec.dll` / `brotlicommon.dll` as resources when present in the repo root)
2. Start the exe, wait 9 s -> window title `GSMTuner 1.2`
3. With a phone connected: `adb devices -l` and Devices > Refresh

## User rules
- Ask the user before every phone operation.
- Take a backup before every change.
