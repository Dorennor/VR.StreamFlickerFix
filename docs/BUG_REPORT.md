# Screen capture gets one stuck swap chain buffer while a game is in Hardware: Independent Flip (RTX 5080 Laptop GPU, Windows 11)

Updated 2026-12-29 for driver 621.47 and Windows 11 build 26300.10253. This version contains everything from the earlier reports (621.01, 621.24, 621.40, 621.47) and the new findings.

## Summary

- While a fullscreen or borderless D3D11 game is shown by `Hardware: Independent Flip` on a monitor driven by the RTX 5080, screen capture keeps receiving **one old, frozen picture between the new frames**. Stream viewers (Discord, Telegram) see constant full-screen flashing. The local screen looks fine.
- **New: it is exactly one swap chain buffer.** With N buffers, 1/N of the captured frames show the stuck picture: 1/2, 1/3, 1/4 and 1/5 for 2, 3, 4 and 5 buffers.
- **New: a small reproducer** that needs no game, no streaming app and no video encoder.
- **New: both capture APIs are affected**, Windows Graphics Capture and DXGI Desktop Duplication.
- **New: the same program on the internal panel, driven by the Intel GPU of the same laptop, is clean.**
- **New: a confirmed workaround.** Any window above the game, even 4x4 px, forces `Composed: Flip`, and the old frames are gone.

## System

| Item | Value |
|---|---|
| Laptop | Lenovo Legion 83F5, Intel Core Ultra 9 275HX |
| GPU | NVIDIA GeForce RTX 5080 Laptop GPU (10DE:2C59) |
| NVIDIA driver | 621.47 (32.0.16.2147). Also on 621.40, 621.24, 621.01 and every driver since the laptop was new |
| iGPU | Intel Graphics, driver 32.0.101.9261 |
| Windows | Windows 11 Home 26H2, build 26300.10253 (earlier tests: 26300.9818) |
| Affected monitor | Samsung Odyssey G40B, 1920x1080 @ 240 Hz, HDR on, DisplayPort 1.4 over USB-C, driven by the RTX 5080, primary. dxdiag: `MPO MaxPlanes: 1` |
| Unaffected monitor | Internal panel, 2560x1600 @ 240 Hz, driven by the Intel GPU (hybrid mode) |

The same monitor and cable did not show the problem on a previous laptop with an RTX 3070 Laptop GPU.

## Reproduce it without a game

Source: the `repro` folder of https://github.com/Dorennor/VR.StreamFlickerFix

1. Turn on "Do not disturb". With Auto HDR on, Windows shows a notification when the test window opens, and **anything above the window forces composition and hides the bug**.
2. Run `build.cmd` (Visual Studio with the C++ workload).
3. Run `repro.cmd`. It takes about 15 seconds: a fullscreen test window appears twice, first alone, then with a 4x4 px window above it.
4. Compare the two result lines. `x` is a frame **older** than one that was already captured. `repro.cmd 0 dda 5` repeats it with 5 swap chain buffers, `repro.cmd 1` on the second monitor.

What the programs do:

- `game.exe`: a borderless fullscreen D3D11 window, flip model (`FLIP_DISCARD`, R8G8B8A8, `Present(0, ALLOW_TEARING)`). It draws its frame number as 20 black or white blocks.
- `capture.exe`: captures the monitor and reads the number back from every frame.
- `cover.exe`: the 4x4 px topmost window.

With Windows Graphics Capture, set `IsBorderRequired = false`, as streaming apps do. The yellow capture border also forces composition and hides the bug.

## Measurements

2-second captures during 4-second runs, game at 240 fps unless noted, HDR and Auto HDR on, Auto HDR notification off. The present mode comes from PresentMon 2.6.0: 98-100% of the frames of each run were in the mode shown.

### One buffer is stuck

Desktop Duplication, `Hardware: Independent Flip`. "Stuck picture" is one single frame number that keeps coming back.

| Swap chain buffers | Captured frames | Frames showing the stuck picture | Share |
|---|---|---|---|
| 2 | 477 | 238 | 1/2 |
| 3 | 478 | 159 | 1/3 |
| 4 | 478 | 119 | 1/4 |
| 5 | 477 | 95 | 1/5 |

- The stuck picture is the frame at the moment the window entered Independent Flip (frame 12 to 14 of about 960). When the present mode changes to composed and back, another frame gets stuck: in a 13-second run it was frame 12 before and frame 1935 after such a change. In games the same happens after every alt-tab or in-game menu.
- With 3 or more buffers, Desktop Duplication also returned some frames that were only slightly out of order. They are not counted in the table.

### Windows Graphics Capture (used by Discord)

| Swap chain buffers | Game fps | Old frames | Pattern |
|---|---|---|---|
| 3 | 240 | 39 of 117 | `.x..x..x..x..x..x` |
| 3 | no limit in the program | 39 of 117 | |
| 3 | 60 | 48 of 117 | |
| 5 | 240 | 23 of 117 | `...x....x....x....x` |

With 2 or 4 buffers at 240 fps this API showed no old frames. It delivers about 60 frames per second, so it takes every 4th frame, which always lands in the same buffer. Use 3 or 5 buffers, or Desktop Duplication.

### NVIDIA versus Intel output, same laptop, same program

| Monitor | Driven by | Present mode | Old frames, WGC | Old frames, Desktop Duplication |
|---|---|---|---|---|
| External | RTX 5080 | Hardware: Independent Flip | 39 of 117 | 198 of 478 |
| Internal | Intel | Hardware Composed: Independent Flip | 0 of 116 | 0 of 444 |

### Workaround on and off

The workaround here is the tray app from the repository. Its window forces `Composed: Flip`.

| Workaround | Capture | Game fps | Old frames |
|---|---|---|---|
| off | WGC | 240 | 39 of 117 |
| on | WGC | 240 | 0 of 117 |
| on | WGC | no limit in the program | 0 of 117 |
| on | WGC | 60 | 0 of 117 |
| on | Desktop Duplication | 240 | 0 of 472 |
| off again | WGC | 240 | 39 of 117 |

Turning it on in the middle of a capture stops the old frames at once.

## Real games

Affected: NieR:Automata, Valheim, Lethal Company, Dark Souls: Remastered, Dark Souls II: Scholar of the First Sin, Dark Souls III, Sekiro: Shadows Die Twice, Mass Effect: Andromeda. All are D3D11. I have not seen it in D3D12 games so far, but have not tested this systematically. NieR:Automata was also tested without any mods.

### NieR:Automata, PresentMon 2.6.0, 20 seconds each, during a live Discord stream

| Driver | State | Present mode | Flashing in the stream |
|---|---|---|---|
| 621.01 | Fullscreen gameplay | Hardware: Independent Flip, 1190 of 1199 | Yes |
| 621.01 | Fullscreen, in-game menu open | Composed: Flip, 1197 of 1197 | No |
| 621.01 | Windowed | Composed: Flip, 1136 of 1136 | No |
| 621.01 | Fullscreen, after replugging the DisplayPort cable | Hardware: Independent Flip, 1136 of 1161 | Yes |
| 621.40 | Fullscreen gameplay | Hardware: Independent Flip, 1183 of 1183 | Yes |
| 621.40 | Fullscreen, in-game menu open | Composed: Flip, 426 of 426 | No |

The swap chain was the same in all states of a session.

### Recording of the received stream

10.55 seconds, analysed frame by frame: 269 of 633 frames are the same old picture, the game's loading screen (average brightness 32 instead of 95-113). At the 30 fps of the stream the pattern is 2 live frames, 1 old frame.

### Discord's sender log

Windows Graphics Capture of the display on the RTX 5080, NVENC AV1, 1280x720 at 30 fps, no frames dropped by the capturer, encoder or network. The frames are already wrong when Discord receives them. Telegram Desktop shows the same flashing.

## Ruled out

| Change | Result |
|---|---|
| Another streaming app (Telegram), no streaming app at all (reproducer) | Still there |
| No video encoder involved (reproducer) | Still there |
| Discord: hardware encoding off, new capture technology off | Still there (Discord's log still showed the same capture path and NVENC) |
| HDR off, Auto HDR off | Still there |
| Optimizations for windowed games off | Still there |
| Hardware-accelerated GPU scheduling off, with a reboot | Still there |
| VRR / G-SYNC off | Still there |
| Steam overlay off (no other overlay in use) | Still there |
| All mods removed from NieR:Automata | Still there |
| Advanced Optimus or dGPU-only mode | Both |
| Exclusive or borderless fullscreen | Both |
| DisplayPort cable replugged | Helped once until the game was restarted, did nothing the second time |
| Windowed mode, or any window above the game | **Fixed** |

## Analysis

- Two capture APIs fail in the same way, without a streaming app or an encoder. The fault is below them, where Windows and the display driver provide the current picture while the swap chain is scanned out directly.
- The 1/N share means that one of the N buffers keeps its old content **for capture only**: the picture on the monitor is correct. The stuck content is the frame shown when Independent Flip began, so that buffer's capture-side copy or mapping seems never to be refreshed after the switch. This is an inference from the numbers.
- The clean result on the Intel output of the same Windows installation points to the NVIDIA display driver. It is not final proof: the Intel output uses a different present mode (`Hardware Composed: Independent Flip`), so DWM may take another path there.

## Possibly related

- **Black flash in HDR, Ghost of Tsushima DIRECTOR'S CUT (D3D12).** When the mouse cursor appears or disappears (pause menu, map), the game switches between `Hardware: Independent Flip` and `Composed: Flip`, and the monitor flashes black, only with HDR on. In a trace, 20 of 21 cursor hide/show pairs came with such a switch. Death Stranding 2 shows the same symptom, but I haven't traced it. The same 4x4 px window removes the flash in both games. It is probably a separate bug: it is visible on the monitor and not in captures, it happens only at the switch, and it also happened on the RTX 3070 laptop. What they share is the change between direct scanout and composition.
- About half of the time the external monitor doesn't come up when the USB-C/DisplayPort cable is plugged in, and it needs a replug or a reboot.

## Workaround

Windowed mode, or any window above the game. [VR.StreamFlickerFix](https://github.com/Dorennor/VR.StreamFlickerFix) does it with a 4x4 px window per monitor, switched on and off from the tray. It costs display latency: a median of 11.4 ms instead of 5.1 ms (PresentMon `DisplayLatency`, 200 fps, one run each), so it doesn't replace a fix.
