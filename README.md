# GSMTuner

A modern Android/Samsung device toolkit for Windows (WinForms, C# 5, .NET Framework 4.x).

> **⚠️ Development status:** This project is under active development and is **not fully stable yet**. Some features - especially Download-mode/Odin flashing, recovery and partition tools - are experimental or untested on every device. Use at your own risk and always back up before modifying your device.

## Features (1.1)

- **Device management:** USB/Wi-Fi adb, liveness checks, factory model + marketing name + codename + battery %, multi-device selection
- **Packages:** 144-package catalog, enable/disable, filters, impact analysis (risk level, affected services, undo command), save/load profiles, CSV export
- **APK backup/restore:** split-APK merge + signing, signature-preserving `.apks` archive, SHA256 verification, ABI/density filtering, backup browser with verify/restore
- **App data backup/restore:** databases/settings/files via root, optional AES-256 encryption
- **APK editor:** manifest analysis, permissions, ad SDK/tracker detection, icon extraction (ARSC resolver), APKEditor, apktool (smali), uber-apk-signer
- **APK Box:** local APK/APKS/ZIP/MP3 list, info panel with real app icons, batch install with progress, GitHub release checks, multi-device
- **Recovery:** find/download/flash TWRP (fastboot, dd, Heimdall, Odin tar), recovery backup
- **Bootloader:** lock state (with custom-ROM detection), OEM unlock toggle, per-brand guides, fastboot unlock
- **Partitions:** list, backup with per-row % and size verification, guarded restore (size check, typed confirmation, post-write SHA256)
- **Extras:** Terminal/Logcat (live stream), File Explorer, Root Tools (Magisk/KernelSU/KernelSU Next/APatch version history), Backup Manager, Operation History with undo, Quick Clean, DNS ad blocking, animation scales, secret codes, screenshot, scrcpy integration

## Requirements

- Windows 10/11
- Android platform-tools (`adb`, `fastboot`) in PATH
- Java 17 (for APKEditor / apktool / uber-apk-signer)

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\derle.ps1
```

Output: `GSMTunerGUI.exe` (expected: `DERLEME HATASIZ`)

## Run

```powershell
Start-Process .\GSMTunerGUI.exe
```

## Documentation

- [DEV_NOTLARI.md](DEV_NOTLARI.md) - handoff guide for continuing development on another PC
- [AGENTS.md](AGENTS.md) - rules for AI developers
- [DURUM.md](DURUM.md) - changelog
- [GSM_TOOL_PLAN.md](GSM_TOOL_PLAN.md) - roadmap
- [ODIN_PLAN.md](ODIN_PLAN.md) - Download-mode integration plan
- [HEIMDALL_PLAN.md](HEIMDALL_PLAN.md) - Heimdall setup plan
- [README.tr.md](README.tr.md) - Türkçe README

## Open-source tools used

APKEditor (REAndroid), apktool (iBotPeaches), uber-apk-signer (patrickfav), Heimdall (Benjamin-Dobell), Zadig, scrcpy (Genymobile), SharpOdinClient (Alephgsm).

## License

GSMTuner is licensed under the **GNU GPL v3** (`GPL-3.0-only`) - see [LICENSE](LICENSE).
Copyright (C) 2026 [skizilisik](https://github.com/skizilisik)
Third-party licenses: [THIRD_PARTY.md](THIRD_PARTY.md).

GPL note: when the application is distributed, the source code must be available as well. Repository: https://github.com/skizilisik/gsmtuner
