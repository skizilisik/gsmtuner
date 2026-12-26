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
- TWRP ADB authorization: trust PC adb key, vendor/system `ro.adb.secure=0` repair with backups, `adb_enabled=1`, unauthorized-device diagnostics, `adb_fix.zip` recovery flasher.
- ROM ADB No-Auth (new screen): native C# port of the `add_adb_noauth.py` ROM patcher - extracts `/system/build.prop` from `.new.dat(.br)` sdat sets or raw ext4 `system.img`, forces `ro.adb.secure=0` / `ro.debuggable=1` / `ro.force.debuggable=1`, adds `scripts/build.prop` + `scripts/adb_patch.sh`, injects a 4-line ADB block into `updater-script` (same byte length, optional key-prompt removal), removes updater key prompts, verifies the output, writes `<rom>_ADB-noauth.zip` next to the original without touching it. Own zip64 reader/writer, Brotli via `brotlidec.dll` (side file or embedded resource), full/quick verification, batch list, drag-drop, disk-space check.
- Infrastructure: multi-language layer, DPI-aware manifest, GitHub Actions CI, GPL-3.0 license, developer docs.

## 1.0

- Original adb/PowerShell tool: package enable/disable, APK backup, resolution and font tweaks, AOD/Dressroom, accounts, device database.
