# Changelog

GSMTuner started as a PowerShell/CMD script and grew into a modern WinForms toolkit.
This changelog summarizes the milestones; the full detailed history is in the git log.

## 1.1

- Modern WinForms UI: left sidebar, screens, light/dark theme, command palette, toasts, content-fitted dialogs.
- TWRP ADB authorization: trust PC adb key, vendor/system `ro.adb.secure=0` repair with backups, `adb_enabled=1`, unauthorized-device diagnostics, `adb_fix.zip`.
- ROM ADB No-Auth (new screen): native C# port of the `add_adb_noauth.py` ROM patcher - extracts `/system/build.prop` from `.new.dat(.br)` sdat sets or raw ext4 `system.img`, forces `ro.adb.secure=0` / `ro.debuggable=1` / `ro.force.debuggable=1`, adds `scripts/build.prop` + `scripts/adb_patch.sh`, injects a 4-line ADB block into `updater-script` (same byte length, optional key-prompt removal), verifies the output, writes `<rom>_ADB-noauth.zip` next to the original without touching it. Own zip64 reader/writer, Brotli via `brotlidec.dll` (side file or embedded resource in exe), full/quick verification, batch list, drag-drop, disk-space check.
- TWRP Data Encryption Awareness: data bölümü FBE (Full Disk Encryption) şifrelıysa `twrp install /sdcard` riskli olduğu için `/cache/` push + install yolu aktifleştirilmiştir; kullanıcı müdahalesiz, LOG'a bilgilendirme eklenmiştir.
- scrcpy: bundle latest Windows x64 release v5.2 (replaced v5.0.1), updated path lookup, custom launch wrappers preserved.
- Device Identity Change (TWRP) (new screen, key `twrpkimlik`): scans current `ro.product.*`/`ro.build.*` values from writable (`/system`, `/system_ext`, `/system_dlkm`) and read-only (`vendor`, `product`, `odm`, `vendor_dlkm`, `odm_dlkm`) build.prop files, family → model → variant (SM-S942B … SM-S948B, + "Custom (manual)") selection, previews the derived fingerprint/description/flavor, backs every prop file up to `/sdcard` (when decrypted) or `/cache` plus PC (`backup/cihaz_kimlik/<serial>_<ts>`), rewrites writable files with backup-first, keeps the original `mode/owner`, verifies by re-reading every file, then remounts `ro`; read-only EROFS partitions are skipped with `[ATLANDI]` and a warning that partition-specific props stay old. Derivation follows AOSP `property_service.cpp`: fingerprint `brand/name/device:release/id/incremental:type/tags`, description/flavor built from the current build fields, `ro.product.property_source_order=system`, `ro.product.{device,name}_for_attestation` and `ro.build.product` updated; `ro.boot.em.model`, `ro.product.board`, `ro.hardware`, build id/incremental and version are never touched. Restore from any backup with confirmation and re-read verification.
- TWRP Addon Zip (new screen, key `twrpaddon`): builds a standalone flashable addon zip on PC (no ROM repack, no device write). Preset: set default locale (e.g. `tr-TR`) by patching `ro.product.locale` / `persist.sys.locale` (+ language/region variants) in selected build.prop paths (`/product`, `/system`, `/system_root/system`, `/system_ext`, `/vendor`). The generated `update-binary` mounts partitions by block device and backs up each patched prop as `*.gsmtuner.bak`. Note: fixes default/clean-setup locale only when the ROM actually contains that language resources; it cannot add stripped translation resources.
- Wi-Fi Passwords (new screen, key `wifi`, `cs/WifiSifre.cs` + `cs/WifiSifreEkrani.cs`): reads saved networks from `/data/misc/apexdata/com.android.wifi/WifiConfigStore.xml`, `/data/misc/wifi/WifiConfigStore.xml` and `/data/misc/wifi/wpa_supplicant.conf` via TWRP/root (`id -u`=0, `su -c`, `exec-out` with base64 fallback), parses SSID/PreSharedKey/KeyMgmt/WEPKeys (XML entities, quoted values, `ConfigKey` fallback, escaped wpa_supplicant strings), shows SSID/password/security/source with search, copy all/selected (full, password-only, SSID-only), export TXT/CSV/JSON, raw config + manifest + report backup to `backup/wifi/<serial>_<time>/`, restore from a backup folder with confirmation, automatic pre-restore backup, owner/mode/SELinux context preservation, byte-for-byte read-back verification and Wi-Fi restart, plus a Wi-Fi restart button and open-backup-folder button.

## 1.0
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
