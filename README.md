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
  <a href="https://github.com/ThanhNg224/DeskAcross/tree/main">macOS setup</a> · <a href="windows/README.md">Windows setup</a><br>
  <a href="https://github.com/ThanhNg224/homebrew-deskacross">Homebrew for macOS</a> · <a href="https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-windows-x64.zip">Portable ZIP for Windows</a> · <a href="https://github.com/ThanhNg224/DeskAcross/releases">All releases</a>
</p>

## Windows 11 x64

Start with the [Windows setup guide](windows/README.md) for USB, Wi-Fi, shortcuts and optional screen mirroring. You’ll need an Android 13+ device and a USB data cable for first setup.

**Windows 1.0.0** has an installer and a portable ZIP; use the links above rather than downloading CI artifacts. See the [release notes](https://github.com/ThanhNg224/DeskAcross/releases/tag/windows-v1.0.0) and the [device acceptance record](docs/WINDOWS_ACCEPTANCE.md) for what’s been tested.

## For developers

This branch contains the Windows host (C# / .NET 10 / WPF) and the shared plain-Java Android server. See the [Windows build and test guide](windows/README.md#for-developers). The [`main` branch](https://github.com/ThanhNg224/DeskAcross/tree/main) is the macOS release line; the two releases are versioned independently.

Previously released as DeskBridge.
