# GSMTuner 1.1 - UI Research Notes

Date: 10.12.2026 · Source: `cs/GSMTunerGui.cs`, `cs/Catalogs.cs` · v1 backup: `surum_1_yedek\`

## 1. v1 state (pre-redesign)

- Single window, everything absolutely positioned (`Left/Top`), controls overlap when resized.
- adb calls ran synchronously on the UI thread -> frozen window.
- Package list rebuilt every checkbox on each filter change.
- 12 equally-styled buttons, no hierarchy.
- No DPI awareness, no keyboard shortcuts, no window-state persistence.

## 2. 1.1 goals

- Fewer clicks, more readable screen, harder to damage something accidentally.
- Main flow: select device -> view/filter packages -> mark -> Apply.
- Always visible: device state, pending change count, risk warning.
- Destructive actions always require confirmation and a backup.

## 3. Implemented improvements

- Left sidebar navigation + screens; light/dark theme; custom controls (cards, badges, chips, toast, command palette, progress).
- Content-fitted dialogs (no clipped buttons, no dead space).
- Async/background work for installs, package loading and partition streaming; process output read without pipe deadlock; adb timeout.
- Device card with factory model, marketing name, codename, ROM trace, battery.
- Package list (ListView) with filters, impact analysis and profiles.
- APK Box with real icons (ARSC resolver) and multi-device batches.
- Global exception handler writing `error.log`.

## 4. Tech choices

- WinForms + custom theme (same `csc` toolchain, zero extra dependencies).
- Left sidebar navigation, light + dark theme.
- .NET Framework 4.x for portability (built into Windows).
