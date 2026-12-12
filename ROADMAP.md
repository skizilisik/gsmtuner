# GSMTuner Roadmap

Last update: 12.12.2026 · Version 1.1

## Done (1.1)

**Device**
- USB/Wi-Fi adb listing, liveness checks, dead-device filtering, unauthorized marking
- Factory model (bootloader > vendor > product), marketing name (local DB + Google device list), codename variants (`beyond1` -> `beyond1lte`), ROM trace, battery percentage
- Device info dashboard (24+ fields), multi-device selection with clear active-device styling

**Packages**
- 144-package catalog, enable/disable/uninstall, filters/search, column sorting, CSV export
- Impact analysis: severity (Critical/High/Caution/Low/Info), affected services, undo command
- Profiles (save/load/delete)

**APK**
- Backup/restore: split merge + signing, signature-preserving `.apks` archive, SHA256 verification, ABI/density filtering, backup browser with verify/restore
- App data backup/restore via root, optional AES-256 encryption
- Editor: manifest analysis, permissions, ad SDK/tracker detection, ARSC icon extraction, APKEditor, apktool (smali), uber-apk-signer
- APK Box: local APK/APKS/ZIP/MP3, info panel with real icons, batch install with progress, GitHub release checks, multi-device

**System**
- Recovery: TWRP discovery (local/official/GitHub), verified downloads, flashing (fastboot, dd, Heimdall, Odin tar), recovery backup
- Bootloader: lock state (with custom-ROM detection), OEM toggle, per-brand guides, fastboot unlock
- Partitions: list, backup with per-row % and size verification, guarded restore
- Download mode (Odin): port detection, LOKE, PIT read/table, BL/AP/CP/CSC/USERDATA slots, md5 verification, reboot targets
- Terminal/Logcat (live stream), File Explorer, Root Tools (version history), Backup Manager, Operation History + undo, Quick Clean, DNS ad blocking, animation scales, secret codes, screenshot, scrcpy

**Infrastructure**
- Modern WinForms UI with light/dark theme, command palette, toasts, content-fitted dialogs
- Multi-language infrastructure (`Dil.cs`), DPI-aware manifest, GitHub Actions CI
- GPL-3.0 license, developer identity, documented handoff notes

## Next

| Priority | Item | Status |
|---|---|---|
| 1 | Full English coverage of all UI strings | Infrastructure ready; navigation/titles/tool cards translated |
| 2 | Firmware download (Samsung FUS) | Blocked: HTTP 403 on this network; info query + browser sites added |
| 3 | Real-device Odin flash test | Code ready; needs user approval + a test device |
| 4 | Scheduled / automatic backups | Not started |
| 5 | App self-update check | Needs a release server |
| 6 | Extra features | Screen recording, APK signature comparison, configurable APK Box folder, USB authorization guide |

## GitHub references (researched)

| Project | Stars | Language | What it does | Value for us |
|---|---|---|---|---|
| Genymobile/scrcpy | 157,032 | C | Screen mirroring/control | "Mirror screen" module (bundled) |
| 0x192/universal-android-debloater | 20,664 | Rust | ADB debloat GUI | Catalog + recommendation levels + export |
| Universal-Debloater-Alliance/UAD-ng | 10,671 | Rust | UAD successor | Catalog expansion, multi-user |
| mvt-project/mvt | 16,367 | Python | Mobile forensics | Future backup analysis module |
| vaibhavpandeyvpz/apkstudio | 4,772 | C++/Qt | APK reverse-engineering IDE | APK editing workflow |
| bkerler/edl | 2,764 | Python | Qualcomm EDL flashing | Advanced module (drivers + programmer files needed) |
| REAndroid/APKEditor | 2,477 | Java | APK merge/edit | Already used |
| qualcomm/qdl | 484 | C | Qualcomm EDL CLI | Advanced module |
| shomykohai/penumbra | 553 | Rust | MediaTek flash tool | Advanced module (needs prebuilt binary) |
| PHATWalrus/universal-flasher | 87 | Python | Universal ROM flasher | Reference |
| Alephgsm/SharpOdinClient | 60 | C# | Odin protocol in .NET | **Integrated** (Download mode screen) |

> IMEI modification / bootloader bypass tools are intentionally excluded (legal boundary).
