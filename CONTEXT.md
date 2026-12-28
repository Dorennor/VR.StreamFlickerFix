# Context

Tray app modelled on VR.KeepAwake (same tray, settings window and storage), switched on and off by hand on purpose. Bug details: `docs/BUG_REPORT.md`.

- `Services/FlickerGuard.cs`: the fix. One cover window per monitor; every 250 ms it follows monitor changes and goes back on top if a fullscreen window is above it.
- `Services/AppController.cs`: state shared by the tray and the settings window. `Services/TrayIcon.cs`: Win32 tray icon.
- `Assets/MakeIcons.ps1` draws the icons. `installer/`: Inno Setup.

## Reproducer (`repro`)
`build.cmd`, then `run.sh "<game args>" "<capture args>" ["<cover args>"]`. `game.exe` draws its frame number as black/white blocks, `capture.exe` captures
the monitor (`wgc` = Windows Graphics Capture as Discord uses it, `dda` = Desktop Duplication) and counts frames older than one already seen.
The WGC border must be off (`IsBorderRequired(false)`): the yellow border itself forces composition and hides the bug.

**Anything above the test window hides the bug, including Windows' own Auto HDR notification** (~5 s after the window opens). Turn it off for measurements
(`HKCU\...\Notifications\Settings\Windows.SystemToast.Graphics.AutoHDR`, `Enabled`=0, then delete the value) and check that PresentMon shows one mode for the whole run.
Env for `run.sh`: `SECONDS_TRACED`, `CAPTURE_DELAY`. `matrix.sh buffers|monitors` runs the series.

## Results
All numbers are in `docs/BUG_REPORT.md` (clean runs of 2026-12-29). Key finding: one swap chain buffer of N is stuck for capture; the Intel output is clean.
Confirmed in real streams on 2026-12-28.

Automatic stream detection was tried through the registry (CapabilityAccessManager, `graphicsCapture*`): active captures did not show up there.
