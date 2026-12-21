<p align="center"><img src="docs/logo.png" width="128" alt="DeskAcross logo"></p>

<h1 align="center">DeskAcross</h1>

<p align="center">
Use your Mac or Windows PC’s mouse and keyboard on your Android phone or tablet.<br>
Move the pointer past the edge of your desktop to control your phone. Move it back to return.
</p>

<p align="center">
  <a href="https://github.com/ThanhNg224/DeskAcross/releases/latest/download/DeskAcross.zip"><img src="docs/buttons/download-mac.svg" width="220" height="44" alt="Download for macOS (ZIP)"></a>
  &nbsp;
  <a href="https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-Setup-x64.exe"><img src="docs/buttons/download-windows.svg" width="220" height="44" alt="Download for Windows (installer)"></a>
</p>

<p align="center">
  <a href="docs/MACOS.md">macOS setup</a> · <a href="https://github.com/ThanhNg224/DeskAcross/blob/windows/windows/README.md">Windows setup</a><br>
  <a href="https://github.com/ThanhNg224/homebrew-deskacross">Homebrew for macOS</a> · <a href="https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-windows-x64.zip">Portable ZIP for Windows</a> · <a href="https://github.com/ThanhNg224/DeskAcross/releases">All releases</a>
</p>

## Get started

Both versions need **Android 13 or later** and a **USB data cable** for first setup. Wi-Fi is optional after USB works.

| | macOS | Windows |
| --- | --- | --- |
| **Computer** | Apple Silicon, macOS 14+ | Windows 11 x64 |
| **Install** | [Download ZIP](https://github.com/ThanhNg224/DeskAcross/releases/latest/download/DeskAcross.zip) or use [Homebrew](https://github.com/ThanhNg224/homebrew-deskacross) | [Download installer](https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-Setup-x64.exe) or [portable ZIP](https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-windows-x64.zip) |
| **First launch** | Allow Accessibility; enable Input Monitoring if prompted | Install per-user, or extract the full portable ZIP |
| **Return to desktop** | `Control + Esc` | `Ctrl + Alt + Shift + Esc` |
| **Full guide** | [macOS setup, shortcuts and troubleshooting](docs/MACOS.md) | [Windows setup, shortcuts and troubleshooting](https://github.com/ThanhNg224/DeskAcross/blob/windows/windows/README.md) |
| **Release notes** | [Latest macOS release](https://github.com/ThanhNg224/DeskAcross/releases/latest) | [Windows 1.0.0](https://github.com/ThanhNg224/DeskAcross/releases/tag/windows-v1.0.0) |

1. **Install** DeskAcross for your computer. If the app asks for Android platform tools (ADB), follow the setup guide for your platform.
2. **Connect** your phone by USB. Turn on [USB debugging](https://developer.android.com/studio/debug/dev-options#enable), unlock the phone and accept the debugging prompt.
3. **Take control.** Once DeskAcross shows your phone as connected, choose the screen edge where your phone sits and move the pointer across it.

## What it does

- **One mouse and keyboard.** Click, drag, scroll and type on Android from either desktop.
- **USB or Wi-Fi.** Start with USB; switch to Wi-Fi when you’re ready.
- **Text clipboard.** Copy text between phone and desktop. Images and files are not synced.
- **Vietnamese typing and phone screen mirroring.** Both builds support these with platform-specific setup. macOS bundles scrcpy; Windows uses an optional scrcpy install.

### Connect over Wi-Fi

Follow the [macOS Wi-Fi steps](docs/MACOS.md#connect-over-wi-fi) or the [Windows Wi-Fi steps](https://github.com/ThanhNg224/DeskAcross/blob/windows/windows/README.md#go-wireless-optional). Use legacy ADB over Wi-Fi only on a trusted network: it does not encrypt traffic.

<details>
<summary>Preview the Windows app (light and dark)</summary>
<br>
<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/screenshots/windows-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="docs/screenshots/windows-light.png">
    <img src="docs/screenshots/windows-light.png" width="760" alt="DeskAcross for Windows 11 app window">
  </picture>
</p>
</details>

## For developers

The platforms share the plain-Java Android server and protocol, but have separate host apps and releases.

- **macOS:** `main` · Swift · [build, test and release](docs/MACOS.md#for-developers)
- **Windows:** [`windows`](https://github.com/ThanhNg224/DeskAcross/tree/windows) · C# / WPF · [build, test and release](https://github.com/ThanhNg224/DeskAcross/blob/windows/windows/README.md#for-developers) · [device acceptance](https://github.com/ThanhNg224/DeskAcross/blob/windows/docs/WINDOWS_ACCEPTANCE.md)

See the [architecture notes](docs/ARCHITECTURE.md) for the protocol and security model.

Previously released as DeskBridge.
