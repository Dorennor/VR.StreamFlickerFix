# VR.StreamFlickerFix

A small Windows tray app that stops the flicker viewers see when you stream a fullscreen or borderless game (Discord, Telegram and other screen capture).

## Usage

- **Left-click the tray icon** to turn the fix on or off. Purple means on, grey means off.
- **The desktop shortcut** starts the app, or opens its settings if it is already in the tray.
- **Right-click the tray icon** for the menu: on/off, Settings and Exit.

Turn it on before or during a stream, and off afterwards: while it is on, the picture reaches the screen a few milliseconds later (about 6 ms in the test program at 200 fps).

The app remembers its last state and starts with Windows. You can turn autostart off in Settings.

## How it works

On the affected system (RTX 5080 Laptop GPU, external monitor), captured frames keep showing one old picture (one swap chain buffer is stuck) while a game is shown by `Hardware: Independent Flip`. The app keeps an almost invisible 4x4 px window above everything in the corner of each monitor. Windows then composes the picture (`Composed: Flip`), and captured frames are correct.

It doesn't touch game files or processes, so it isn't tied to particular games. It can't help if a game uses true exclusive fullscreen, where no window can be shown above it: use borderless there.

## Install

Run `StreamFlickerFixSetup-X.Y.Z.exe`. It needs no admin rights and no .NET. Run a newer setup to update. Uninstalling also removes the settings, log and autostart entry.

Settings and `app.log` are in `%LocalAppData%\VR.StreamFlickerFix`.

## Development

```powershell
dotnet build
dotnet test
powershell -ExecutionPolicy Bypass -File installer\Build-Installer.ps1   # builds the setup
```

## The bug

A reproducer that needs no game, and the full bug report: [VR.StaleFrameRepro](https://github.com/Dorennor/VR.StaleFrameRepro).

## License

[MIT](LICENSE)
