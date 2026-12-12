# Heimdall (flashing in Download mode without Odin) - Setup Plan

Last update: 12.12.2026

## 1. Current state
- **Heimdall Suite 1.4.0 (win32)** is bundled at `apks\heimdall\Heimdall Suite\`:
  - `heimdall.exe`, `heimdall-frontend.exe`, `libusb-1.0.dll`, `Drivers\zadig.exe`
- GSMTuner detects it automatically: the **Recovery** screen shows "Heimdall ile yükle" when the executable is present.
- Odin alternative is available: Odin3 in `D:\S8\Odin3_v3.14.4\`.

## 2. Why a driver step is needed
In Download mode Windows normally binds the device to the Samsung USB driver.
Heimdall needs the device bound to **libusb/WinUSB** instead. This is a one-time, reversible driver swap.

## 3. Steps (once)
1. Put the phone into **Download mode** (app: Recovery > Download mode button, or the hardware key combo).
2. Run `zadig.exe` **as administrator** (from `apks\heimdall\Heimdall Suite\Drivers\`).
3. `Options` > **List All Devices**.
4. Select the **phone** in the list (SAMSUNG ... / Gadget Serial ...). **Do not select a keyboard/mouse/other device** - its driver would be replaced.
5. Target driver: **WinUSB** > **Replace Driver**.
6. Test while in Download mode:
   ```powershell
   & '.\apks\heimdall\Heimdall Suite\heimdall.exe' detect
   ```
   -> should print `Device detected`.
   Optional: `heimdall.exe print-pit`.
7. In GSMTuner: Recovery screen > select a suitable `.img` > **Heimdall ile yükle**.

## 4. Risks and rollback

| Risk | Mitigation / rollback |
|---|---|
| Wrong device bound to WinUSB (keyboard/mouse stops working) | Device Manager > device > "Uninstall driver" > replug |
| Odin no longer sees the device | Remove the WinUSB driver; the Samsung driver comes back (reinstall Samsung USB driver) |
| Heimdall 1.4.0 is old (2017) - newer devices may fail | Try `print-pit` first; if it fails use Odin |
| Wrong recovery written | The app checks the device codename in the file name; dd backup is taken first |

## 5. Notes
- Heimdall only works in **Download mode**.
- If access is denied, run heimdall **as administrator**.
- Purely optional: delete `apks\heimdall` to remove it - the button disappears automatically.
