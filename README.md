# DeskAcross for Windows (experimental)

Previously named DeskBridge.

DeskAcross for Windows is an experimental Windows 11 x64 host, built independently with C#/.NET 10 and WPF. It uses the same Java Android server and protocol as the macOS app. The Windows CI build and automated checks pass; interactive Windows and physical-device acceptance are still pending.

The default `main` branch contains the stable macOS ARM64 app. See the [macOS README](https://github.com/ThanhNg224/DeskAcross/tree/main) for that version. This `windows` branch is the source for Windows development. See the [Windows guide](windows/README.md), [acceptance record](docs/WINDOWS_ACCEPTANCE.md), and GitHub milestones for [P1](https://github.com/ThanhNg224/DeskAcross/milestone/1), [P2](https://github.com/ThanhNg224/DeskAcross/milestone/2), and [P3](https://github.com/ThanhNg224/DeskAcross/milestone/3).

## Requirements

- Windows 11 x64.
- Android 13 or newer with USB debugging enabled.
- Android SDK Platform Tools (`adb.exe`) available on `PATH` or selected in DeskAcross Settings.

## Download and run

Open [Windows CI runs](https://github.com/ThanhNg224/DeskAcross/actions/workflows/windows.yml?query=branch%3Awindows). Choose the latest successful run on `windows` and download its `DeskAcross-windows-x64-…` artifact. The artifact contains a portable ZIP and a setup executable. Windows builds are experimental.

Download the complete ZIP artifact and extract all its contents to a writable folder. Keep the included server JAR beside `DeskAcross.Windows.exe`, then run the executable. Authorize USB debugging on the phone when prompted. Press **Ctrl+Alt+Shift+Esc** to return control to Windows immediately.

See the [Windows guide](windows/README.md) for detailed usage and development instructions, and the [acceptance record](docs/WINDOWS_ACCEPTANCE.md) for current verification status.
