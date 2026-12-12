# Download Mode (Odin) Integration Plan

Last update: 12.12.2026 · Status: core flow implemented (port, LOKE, PIT, slots); real flashing untested.

## 1. Findings

- **SharpOdinClient** (Alephgsm, GPL-3.0, C#): prebuilt DLL in `apks\sharpodin\SharpOdinClient.dll` (dependencies embedded via Costura).
- USB communication uses a **COM port** (Samsung USB driver) - **no WinUSB replacement needed**.
- Public API (verified):
  - `FindDownloadModePort()` -> `Task<ItypePort>`
  - `FindAndSetDownloadMode()` / `SetDownloadMode(port)` / `IsOdin()` -> `Task<bool>`
  - `LOKE_Initialize(totalFileSize)` -> `Task<bool>`
  - `Read_Pit()` -> `Task<ReadPitResult>` (struct: Result, data, error, Pit list)
  - `Write_Pit(byte[]/file)`
  - `FlashSingleFile(FileFlash, List<TPIT_Entry>, EfsClear, BootUpdate, Debug)` -> `Task<bool>`
  - `FlashFirmware(List<FileFlash>, List<TPIT_Entry>, ...)` -> `Task<bool>`
  - `PDAToNormal()` -> `Task<bool>`, `DVIF()`, `PrintInfo()`, `StopOperations()`
  - Events: `Log(text, MsgType)`, `ProgressChanged(filename, max, value, written)`
- `FileFlash` properties: `FileName`, `FilePath`, `RawSize`, `Enable`.
- `FlashFirmware` matches each PIT entry to a `FileFlash` (`FoundItem`); for tar packages `FilePath` = tar path, `FileName` = member inside the tar, `RawSize` = member size (from `Tar.TarInformation`).

## 2. Implemented in GSMTuner

- Port detection: library search, plus registry fallback (`HKLM\HARDWARE\DEVICEMAP\SERIALCOMM`, Samsung modem `ssudmdm` preferred) because the library only matches "(COMx)" in the PnP name.
- Fresh Odin session per scan; `StopOperations()` + GC to release the COM handle.
- `IsOdin()` + `LOKE_Initialize()` before PIT/flash (this was the cause of the earlier timeouts).
- PIT read and save: `backup\pit\pit_<serial|COM>_<timestamp>.pit`, plus a PIT table viewer.
- Odin-style slots **BL / AP / CP / CSC / USERDATA**:
  - `İçeriği göster` lists tar members
  - `Yuvaları yaz` builds `FileFlash` lists and calls `FlashFirmware` (or `FlashSingleFile` for img/bin)
  - `.tar.md5` integrity is verified before writing
- Reboot target menu: System / Recovery / Download.
- Device info (`DVIF`) - the bootloader may not answer on every device.

## 3. Risks / Limits

- Writing the wrong file to the wrong partition can **brick** the device.
- Requires the Samsung USB driver and a phone in Download mode.
- No real write has been executed by the developer; the user must explicitly approve and test.
- IMEI/EFS modification is out of scope (legal boundary).

## 4. Hardware/Tool Requirements

- Samsung phone with Download mode
- Samsung USB driver (COM port)
- Good USB cable
