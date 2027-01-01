# GSMTuner

A modern Android/Samsung device toolkit for Windows (WinForms, C# 5, .NET Framework 4.x).

> **⚠️ Development status:** This project is under active development and is **not fully stable yet**. Some features - especially Download-mode/Odin flashing, recovery and partition tools - are experimental or untested on every device. Use at your own risk and always back up before modifying your device.

## Download

- **Latest release:** [GitHub Releases — GSMTuner v1.2](https://github.com/skizilisik/gsmtuner/releases/latest)
- Download `GSMTuner-v1.2.zip`, extract it and run `GSMTunerGUI.exe` (Windows 10/11, .NET Framework 4.x).
- The app checks GitHub Releases for newer versions from the in-app update check.

## Features (1.2)

- **Device management:** USB/Wi-Fi adb, liveness checks, factory model + marketing name + codename + battery %, multi-device selection
- **Packages:** 144-package catalog, enable/disable, filters, impact analysis (risk level, affected services, undo command), save/load profiles, CSV export
- **APK backup/restore:** split-APK merge + signing, signature-preserving `.apks` archive, SHA256 verification, ABI/density filtering, backup browser with verify/restore
- **App data backup/restore:** databases/settings/files via root, optional AES-256 encryption
- **APK editor:** manifest analysis, permissions, ad SDK/tracker detection, icon extraction (ARSC resolver), APKEditor, apktool (smali), uber-apk-signer
- **APK Box:** local APK/APKS/ZIP/MP3 list, info panel with real app icons, batch install with progress, GitHub release checks, multi-device
- **Recovery:** find/download/flash TWRP (fastboot, dd, Heimdall, Odin tar), recovery backup
- **ROM ADB No-Auth:** patches a ROM zip so TWRP installs with ADB enabled and no authorization dialog - edits `/system/build.prop` (`ro.adb.secure=0`, `ro.debuggable=1`, `ro.force.debuggable=1`), adds `scripts/build.prop` + `scripts/adb_patch.sh`, injects a same-length 4-line ADB block into `updater-script`, optionally removes updater key-prompt waits; supports `.new.dat(.br)` sdat sets (multi-part) and raw ext4 `system.img`; writes `<rom>_ADB-noauth.zip` next to the original without touching it (Brotli via `brotlidec.dll`, embedded in the exe)
- **TWRP ADB authorization:** trust the PC adb key, `ro.adb.secure=0` repair across system/vendor props with backups, `adb_enabled=1`, unauthorized-device diagnostics, `adb_fix.zip`
- **Wi-Fi ADB:** enable developer options / USB debugging without root, `USB -> Wi-Fi` (`adb tcpip 5555/8080` + connect), Android 11+ wireless debugging pairing/connection, verified status card and pre-change backups
- **TWRP add-on zip:** build a standalone flashable addon zip (e.g. default locale) on the PC without touching the ROM
- **Device identity change (TWRP):** family/model/variant prop rewrite with backups, read-back verification and restore
- **Bootloader:** lock state (with custom-ROM detection), OEM unlock toggle, per-brand guides, fastboot unlock
- **Partitions:** list, backup with per-row % and size verification, guarded restore (size check, typed confirmation, post-write SHA256)
- **Extras:** Terminal/Logcat (live stream), File Explorer, Root Tools (Magisk/KernelSU/KernelSU Next/APatch version history), Backup Manager, Operation History with undo, Quick Clean, DNS ad blocking, animation scales, secret codes, screenshot, scrcpy integration

## Requirements

- Windows 10/11
- Android platform-tools (`adb`, `fastboot`) in PATH
- Java 17 (for APKEditor / apktool / uber-apk-signer)

## Build

```powershell
powershell -ExecutionPolicy Bypass -File .\build.ps1
```

Output: `GSMTunerGUI.exe` (expected: `DERLEME HATASIZ`)

## Run

```powershell
Start-Process .\GSMTunerGUI.exe
```

## Documentation

- [DEV_NOTES.md](DEV_NOTES.md) - handoff guide for continuing development on another PC
- [AGENTS.md](AGENTS.md) - rules for AI developers
- [CHANGELOG.md](CHANGELOG.md) - changelog
- [ROADMAP.md](ROADMAP.md) - roadmap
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
