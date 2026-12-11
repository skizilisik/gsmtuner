# AGENTS.md - Notes for AI developers

This project: **GSMTuner** - a Windows WinForms (C# 5, .NET Framework 4.x) toolkit for Android/Samsung devices.
Purpose: adb-based package management, backup, APK editing, recovery/bootloader operations, partition backup, terminal, file manager.

## Build
```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```
Expected: `DERLEME HATASIZ`. The script exits with code 1 on compile errors.

## Mandatory rules
- **C# 5 only:** no string interpolation `$""`, no `?.`, `nameof`, expression-bodied members, pattern matching, tuples, `out var`, local functions.
- **Encoding:** all `.cs` files are UTF-8 (no BOM). Never use `Get-Content` / `Set-Content` in PowerShell; use:
  `[IO.File]::ReadAllText($path, [Text.Encoding]::UTF8)` and `[IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false)))`
- **Never translate logic values:** `"kaldirildi"`, `"açık"`, `"kapalı"`, `"device"`, `"recovery"`, `"offline"`, `"unauthorized"` are compared in code; changing them breaks the app.
- **Before building** stop the running app: `Get-Process GSMTunerGUI -ErrorAction SilentlyContinue | Stop-Process -Force`
- **New .cs file?** Add it to `derle.ps1` as well.

## Source map
- `cs/GSMTunerGui.cs` - adb core, `AppForm` (apps screen), `HesapForm`, `GuiDb`, `MainForm` (partial), `GuiProgram.Main`
- `cs/AnaEkran11.cs` - `MainForm` (partial): 1.1 UI and all new modules/screens
- `cs/Tema.cs` - theme colors + custom controls (KartPanel, Rozet, Cip, PilKontrol...)
- `cs/Etki.cs` - package impact analysis
- `cs/ApkAnaliz.cs` - APK analysis (AXML manifest reader, ARSC resolver, DEX scanning)
- `cs/Catalogs.cs` - 144-package catalog
- `cs/Dil.cs` - lightweight i18n layer (TR -> EN dictionary)

## More details
- `DEV_NOTLARI.md` - new-PC setup, architecture, pitfalls
- `DURUM.md` - chronological changelog
- `GSM_TOOL_PLAN.md` - remaining features / roadmap

## Test
1. `derle.ps1` -> `DERLEME HATASIZ`
2. Start the exe, wait 9 s -> window title `GSMTuner 1.1`
3. With a phone connected: `adb devices -l` and Devices > Refresh

## User rules
- Ask the user before every phone operation.
- Take a backup before every change.
