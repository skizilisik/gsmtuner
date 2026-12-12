# Changelog

GSMTuner started as a PowerShell/CMD script and grew into a modern WinForms toolkit.
This changelog summarizes the milestones; the full detailed history is in the git log.

## 1.1

- Modern WinForms UI: left sidebar, screens, light/dark theme, command palette, toasts, content-fitted dialogs.
- Device management: liveness checks, factory model, marketing name, codename resolution (model list + variants), battery, multi-device.
- Packages: impact analysis (risk + affected services + undo), filters, profiles, CSV export.
- APK: signature-preserving backup/restore (.apks), SHA256 verification, app data backup/restore (root) with optional AES-256 encryption, bulk backup.
- APK editing: manifest analysis (AXML), permissions, ad SDK/tracker detection, ARSC icon extraction, APKEditor, apktool, uber-apk-signer.
- APK Box: local APK/APKS/ZIP/MP3, info panel with icons, batch install with progress, GitHub release checks, multi-device.
- Recovery: TWRP discovery (local/official/GitHub), verified download, flashing (fastboot, dd, Heimdall, Odin tar), recovery backup.
- Bootloader tools: lock state (custom-ROM detection), OEM toggle, brand guides, fastboot unlock.
- Partitions: list, per-row % backup with size verification, guarded restore with SHA256.
- Download mode (Odin): port detection, LOKE, PIT read/table, BL/AP/CP/CSC/USERDATA slots, md5 verification, reboot targets.
- Terminal/Logcat with live stream, File Explorer, Root Tools, Backup Manager, Operation History + undo, Quick Clean, DNS ad blocking, animation scales, secret codes, screenshot, scrcpy.
- Infrastructure: multi-language layer, DPI-aware manifest, GitHub Actions CI, GPL-3.0 license, developer docs.

## 1.0

- Original adb/PowerShell tool: package enable/disable, APK backup, resolution and font tweaks, AOD/Dressroom, accounts, device database.
