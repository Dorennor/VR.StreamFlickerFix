# Context

Tray app modelled on VR.KeepAwake (same tray, settings window and storage), switched on and off by hand on purpose. Bug details: `docs/BUG_REPORT.md`.

- `Services/FlickerGuard.cs`: the fix. One cover window per monitor; every 250 ms it follows monitor changes and goes back on top if a fullscreen window is above it.
- `Services/AppController.cs`: state shared by the tray and the settings window. `Services/TrayIcon.cs`: Win32 tray icon.
- `Assets/MakeIcons.ps1` draws the icons. `installer/`: Inno Setup.

## Reproducer (`repro`)
`build.cmd`, then `run.sh "<game args>" "<capture args>" ["<cover args>"]`. `game.exe` draws its frame number as black/white blocks, `capture.exe` captures
the monitor (`wgc` = Windows Graphics Capture as Discord uses it, `dda` = Desktop Duplication) and counts frames older than one already seen.
The WGC border must be off (`IsBorderRequired(false)`): the yellow border itself forces composition and hides the bug.

## Measured 2026-12-28 (driver 621.47, Windows 26300.10253, installed 1.0.0)
| Fix | Capture | Stale frames |
|---|---|---|
| off | WGC, 240 fps | 40 of 119 |
| on | WGC, 60 / 240 / unlimited fps | 0 of 119 / 118 / 119 |
| on | DDA, 240 fps | 0 of 478 |
| off again | WGC, 240 fps | 39 of 119 |

Turning it on mid-run stops the stale frames. Median PresentMon DisplayLatency at 200 fps: 5.1 ms off, 11.4 ms on (one run each).
Real games: confirmed in use on 2026-12-28 (streams are clean).

Automatic stream detection was tried through the registry (CapabilityAccessManager, `graphicsCapture*`): active captures did not show up there.
