# Context

Tray app modelled on VR.KeepAwake (same tray, settings window and storage), switched on and off by hand on purpose. Bug details: see below.

- `Services/FlickerGuard.cs`: the fix. One cover window per monitor; every 250 ms it follows monitor changes and goes back on top if a fullscreen window is above it.
- `Services/AppController.cs`: state shared by the tray and the settings window. `Services/TrayIcon.cs`: Win32 tray icon.
- `Assets/MakeIcons.ps1` draws the icons. `installer/`: Inno Setup.

## Bug and reproducer
Own repository, local folder `VR.StaleFrameRepro` next to this one (https://github.com/Dorennor/VR.StaleFrameRepro): report, programs, raw data, `measure.sh`.
Key finding: one swap chain buffer of N is stuck for capture; the Intel output is clean. Confirmed fixed in real streams on 2026-12-28.

**When measuring, anything above the test window hides the bug, including Windows' own Auto HDR notification.** Turn it off
(`HKCU\Software\Microsoft\Windows\CurrentVersion\Notifications\Settings\Windows.SystemToast.Graphics.AutoHDR`, `Enabled`=0, then delete the value)
and check that PresentMon shows one mode for the whole run.

Automatic stream detection was tried through the registry (CapabilityAccessManager, `graphicsCapture*`): active captures did not show up there.
