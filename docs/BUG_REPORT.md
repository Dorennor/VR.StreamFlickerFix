# Screen capture gets an old frame every ~3rd frame while a game is in Hardware: Independent Flip (RTX 5080 Laptop GPU, Windows 11)

Updated 2026-12-28 for driver 621.47 and Windows 11 build 26300.10253. New since the 621.40 / 621.47 reports: **a small reproducer that needs no game and no streaming app, and a confirmed workaround.**

## Summary

- While a fullscreen or borderless D3D11 game is shown by `Hardware: Independent Flip`, desktop capture receives an **old frame about every third frame**. Stream viewers see constant full-screen flashing. The local screen looks fine.
- Both capture APIs are affected: **Windows Graphics Capture** and **DXGI Desktop Duplication**. Discord and Telegram only pass on what they receive.
- It reproduces with a ~60-line D3D11 program. The capture program reads the frame number drawn in each picture, so the result is a count, not an impression.
- Forcing composition (`Composed: Flip`) with a **4x4 px, almost invisible topmost window** removes the problem completely: 0 old frames.

## System

| Item | Value |
|---|---|
| Laptop | Lenovo Legion 83F5, Intel Core Ultra 9 275HX |
| GPU | NVIDIA GeForce RTX 5080 Laptop GPU |
| NVIDIA driver | 621.47 (32.0.16.2147). Also seen on 621.40, 621.24, 621.01 and every driver since the laptop was new |
| iGPU | Intel Graphics, driver 32.0.101.9261 |
| Windows | Windows 11 Home 26H2, build 26300.10253 (earlier reports: 26300.9818) |
| Monitor | Samsung Odyssey G40B, 1920x1080 @ 240 Hz, DisplayPort over USB-C, driven by the RTX 5080, primary monitor |

The same monitor and cable did not show the problem on a previous laptop with an RTX 3070. The Windows version there was probably different, so this alone does not separate the driver from Windows.

## Reproduce it without a game

Source: the `repro` folder of https://github.com/Dorennor/VR.StreamFlickerFix

1. `build.cmd` (Visual Studio with the C++ workload).
2. `repro.cmd`. It takes about 15 seconds: a fullscreen test window appears twice, first alone, then with the 4x4 px window above it.
3. Compare the two result lines. `x` is a frame **older** than one that was already captured.

What the programs do:

- `game.exe`: a borderless fullscreen D3D11 window, flip model (`FLIP_DISCARD`, 3 buffers, R8G8B8A8, `Present(0, ALLOW_TEARING)`). It draws its frame number as 20 black or white blocks.
- `capture.exe`: captures the monitor and decodes the number from every captured frame. A number lower than one already seen is an old frame.
- `cover.exe`: the workaround window.

**Important when testing with Windows Graphics Capture:** set `IsBorderRequired = false`, as streaming apps do. The yellow capture border itself forces `Composed: Flip`, which hides the bug.

**Expected:** frame numbers only go up. **Actual:** every third frame is an old one:

```
.xx..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x..x.
```

## Measurements

Each row is one 2-second capture during a 4-second run. The present mode comes from PresentMon 2.6.0. The workaround in this table is the tray app from the repository, switched on and off between runs.

| Workaround | Capture API | Game fps | Old frames | Present mode of the game |
|---|---|---|---|---|
| off | Windows Graphics Capture | 240 | **40 of 119** | Hardware: Independent Flip |
| on | Windows Graphics Capture | 240 | 0 of 118 | Composed: Flip |
| on | Windows Graphics Capture | unlimited | 0 of 119 | Composed: Flip |
| on | Windows Graphics Capture | 60 | 0 of 119 | Composed: Flip |
| off again | Windows Graphics Capture | 240 | **39 of 119** | Hardware: Independent Flip |
| off | Desktop Duplication | 240 | **199 of 480** | Hardware: Independent Flip |
| on | Desktop Duplication | 240 | 0 of 478 | Composed: Flip |

- **Switching the present mode in the middle of a run stops it at once.** With the workaround turned on while capturing: `......xxx......` and then no old frames in the rest of the capture (3 of 118 in total).
- With Windows Graphics Capture the old frame is **the same picture every time**: in a typical 240 fps run one single frame number accounted for all of them. It is a frame from shortly after the start, when the window had just gone from `Composed: Flip` to `Hardware: Independent Flip`.
- With Desktop Duplication there are several different old frames (41 in the run above).
- If a run happened to stay in `Composed: Flip` without the workaround, it had no old frames either.

## Real games

Affected: NieR:Automata, Valheim, Lethal Company, Dark Souls: Remastered, Dark Souls II: Scholar of the First Sin, Dark Souls III, Sekiro: Shadows Die Twice, Mass Effect: Andromeda. All are D3D11. I have not seen it in D3D12 games so far, but have not tested this systematically.

- Earlier PresentMon traces of NieR:Automata show the same rule: flashing in `Hardware: Independent Flip` (98-100% of frames), no flashing in `Composed: Flip`, on the same swapchain.
- In a recording of a received Discord stream, 269 of 633 frames were the same old picture. After every alt-tab or in-game menu, a different picture gets stuck.
- With the workaround on, the stream is clean in real use as well.

## Ruled out

Discord (Telegram and the reproducer show it too), Discord's capture and encoder options, hardware encoding (the reproducer does not encode anything), HDR, Auto HDR, Optimizations for windowed games, HAGS, VRR/G-SYNC, the Steam overlay, game mods, Advanced Optimus versus dGPU-only mode, exclusive versus borderless fullscreen.

## Analysis

- Two different capture APIs fail in the same way, and no encoder or streaming app is involved. The fault is therefore below them, where Windows and the display driver provide the current desktop picture while a swapchain is scanned out directly.
- The regular "2 new, 1 old" pattern fits a rotation of three surfaces in which one is not updated during Independent Flip. This is an inference from the pattern; I can't see which surface is read.
- I can't tell from outside whether the NVIDIA driver reports or copies the wrong surface, or DWM keeps using its last composed one. That is why this report goes to both NVIDIA and Microsoft.

## Workaround

Anything that keeps the game in `Composed: Flip`: windowed mode, or any window above the game. [VR.StreamFlickerFix](https://github.com/Dorennor/VR.StreamFlickerFix) does it with a 4x4 px window per monitor. The cost is display latency: a median of 11.4 ms instead of 5.1 ms (PresentMon `DisplayLatency`, 200 fps, one run each), so it is not a replacement for a fix.
