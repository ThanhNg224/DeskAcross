<p align="center"><img src="../docs/logo.png" width="112" alt="DeskAcross logo"></p>

<h1 align="center">DeskAcross for Windows</h1>

<p align="center">
Use your Windows PC's mouse and keyboard on your Android phone or tablet.<br>
Push the pointer off the edge of your screen and it appears on your phone. Push it back and it returns.
</p>

<p align="center">
<a href="https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-Setup-x64.exe"><img src="../docs/buttons/download-windows.svg" height="42" alt="Download for Windows"></a>
&nbsp;
<a href="https://github.com/ThanhNg224/DeskAcross/releases/download/windows-v1.0.0/DeskAcross-windows-x64.zip"><img src="../docs/buttons/download-windows-portable.svg" height="42" alt="Portable ZIP (.zip)"></a>
&nbsp;
<a href="https://github.com/ThanhNg224/DeskAcross/releases/tag/windows-v1.0.0"><img src="../docs/buttons/all-releases.svg" height="42" alt="All Releases"></a>
</p>

<p align="center">
  <sub>Windows 11 x64 · <a href="https://github.com/ThanhNg224/DeskAcross/releases/tag/windows-v1.0.0">Release notes (windows-v1.0.0)</a> · <a href="../README.md">Also available for macOS</a></sub>
</p>

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="../docs/screenshots/windows-dark.png">
    <source media="(prefers-color-scheme: light)" srcset="../docs/screenshots/windows-light.png">
    <img src="../docs/screenshots/windows-light.png" width="760" alt="DeskAcross for Windows 11 app window">
  </picture>
</p>

> [!NOTE]
> **Windows 11 x64 (`1.0.0`):** Automated builds, unit tests, and initial Windows 11 x64 + Android 13 checks have passed. Extended multi-device acceptance tracking is recorded in [the Windows acceptance record](../docs/WINDOWS_ACCEPTANCE.md) and [issues #11–#14](https://github.com/ThanhNg224/DeskAcross/issues).

---

## Requirements

- **PC:** Windows 11 (64-bit) — no .NET or Java installation required.
- **Phone / Tablet:** Android 13 or later.
- **Cable:** A USB data cable for initial setup (optional Wi-Fi afterward).

---

## Get started in 3 steps

### 1. Install DeskAcross

| Package | Best for | Notes |
| --- | --- | --- |
| **`DeskAcross-Setup-x64.exe`** *(Recommended)* | Most users | Per-user installer (no administrator prompt). Creates Start Menu shortcuts and registers an uninstaller in **Windows Settings → Apps**. |
| **`DeskAcross-windows-x64.zip`** | Portable use | Extract the entire ZIP into a writable folder (keep `deskacross-server.jar` next to `DeskAcross.Windows.exe`) and launch `DeskAcross.Windows.exe`. |

> [!NOTE]
> Releases are not code-signed yet. If Windows SmartScreen appears on first launch, click **More info → Run anyway** (do not turn off Windows security globally).

### 2. Connect your Android phone

1. On your phone, open **Settings → About phone** and tap **Build number** seven times (on Samsung, open **Software information** first; [Google's guide](https://developer.android.com/studio/debug/dev-options#enable)).
2. Open **Settings → Developer options** and turn on **USB debugging** (on Xiaomi/HyperOS, also turn on **USB debugging (Security settings)** if shown).
3. Plug your phone into your PC with a USB data cable, unlock the screen, and tap **Allow** when asked to trust this PC.
4. **If DeskAcross asks for Android tools (ADB):** open **General → Android tools**, click **Download from Google** to download *SDK Platform-Tools for Windows*, then click **Install from ZIP…** and pick the downloaded ZIP. DeskAcross verifies and installs it for you.

### 3. Start controlling

1. In **Connection**, make sure **Enable DeskAcross** is on and your phone shows **Connected**.
2. In **Controls**, click the side of your monitor where your phone sits (**Left**, **Right**, **Top**, or **Bottom**), then click **Save & apply**.
3. Push your mouse pointer past that screen edge to jump onto your phone. Push back across the same edge—or press **`Ctrl+Alt+Shift+Esc`**—to return to Windows anytime.

Closing the window keeps DeskAcross running quietly in the system tray; right-click the tray icon and choose **Quit** to exit completely.

---

## Go wireless (optional)

1. Plug your phone in via USB on the same Wi-Fi network as your PC.
2. In **Connection → Wi-Fi**, turn on **Auto Wi-Fi** (confirm the trusted-network prompt).
3. Once **Wi-Fi** appears under **Transport**, switch to **Wi-Fi** and unplug your cable.

> [!IMPORTANT]
> Auto Wi-Fi uses legacy ADB over TCP/IP when Wireless Debugging is not already paired, which does not encrypt network traffic. Use it only on a trusted local network. For Android's paired Wireless Debugging, pair your phone outside DeskAcross and enter its IP address and **connection port** under **Manual Wi-Fi**.

---

## What it does

- **One mouse and keyboard for both:** Move, click, drag, scroll, and type directly on your phone.
- **USB or Wi-Fi:** Low-latency USB out of the box, with automatic Wi-Fi failover/switching when configured.
- **Shared text clipboard:** Copy text on Windows and paste on Android (and back) when the pointer crosses edges.
- **Vietnamese & IME typing:** Enable **Vietnamese & IME typing** in **Controls** for Microsoft Telex or UniKey; a compact floating bar composes accented words cleanly and sends them on space or punctuation. *(Accented words temporarily use Android's clipboard paste path; Samsung devices may show a brief "Copied to clipboard" toast.)*
- **Mirror phone screen (optional):** In **Connection → Mirror phone screen**, choose `scrcpy.exe` from an [official Windows scrcpy download](https://github.com/Genymobile/scrcpy/blob/master/doc/windows.md) to open your phone display in a desktop window. Edge handoff pauses automatically while the window is open.
- **Native Windows 11 Fluent UI:** Custom thin window frame with **Light**, **Dark**, **System**, and **High Contrast** support plus English & Vietnamese languages.

---

## Keyboard shortcuts

While controlling your phone:

| Action on phone | Shortcut |
| --- | --- |
| **Return to PC immediately** | `Ctrl+Alt+Shift+Esc` |
| Home | `Alt+H` |
| Back | `Alt+B` or Mouse `X1` |
| Forward | Mouse `X2` |
| Recent apps | `Alt+R` |
| Switch apps | Hold `Alt` + press `Tab`, release `Alt` |
| Notifications | `Alt+N` |
| Sleep screen | `Alt+L` |
| Brightness down / up | `Alt+←` / `Alt+→` |
| Volume down / up | `Alt+↓` / `Alt+↑` |
| Mute | `Alt+M` |
| Play / pause media | `Alt+P` |
| Copy / Paste / Select all | `Ctrl+C` / `Ctrl+V` / `Ctrl+A` |

---

## Upgrading from DeskBridge

Quit DeskBridge from the system tray before running `DeskAcross-Setup-x64.exe`, and keep the existing install folder if Setup offers it. DeskAcross replaces the old launcher and shortcuts and stores its own settings in `%LOCALAPPDATA%\DeskAcross`. For portable copies, disable **Start with Windows** and quit DeskBridge before running DeskAcross from a new folder.

---

## Known limits & safety boundaries

- **UAC & Lock screens:** Windows secure desktops (UAC prompts, lock/sign-in screen) cannot be remotely controlled; DeskAcross automatically returns control to your PC when detected.
- **Locked phone:** Moving the mouse wakes a sleeping screen, but does not unlock your PIN/biometrics.
- **Clipboard:** Text only (images and files are not synced).
- **Single active phone:** If multiple phones are connected, select which one to control in **Connection**.
- **Acceptance tracking:** Extended long-session soak and full multi-app IME acceptance remain tracked in [the Windows acceptance record](../docs/WINDOWS_ACCEPTANCE.md).

---

## For developers

The `main` branch is the macOS ARM64 release line. The independent Windows 11 x64 app lives on the [`windows`](https://github.com/ThanhNg224/DeskAcross/tree/windows) branch, built with C#/.NET 10 (`10.0.401` in `global.json`) and WPF, speaking Protocol v1 to the shared plain-Java server in `server/`.

### Build, test, and package on Windows

From `windows/` in PowerShell:

```powershell
./scripts/check.ps1
./scripts/package.ps1 -ServerJar ../server/build/deskacross-server.jar -RequireInstaller
```

Run diagnostic and opt-in physical-device protocol smoke checks:

```powershell
# Export OS, display/DPI, and ADB device diagnostics
./build/package/DeskAcross.Windows.exe --diagnostics "$PWD/build/diagnostics.json"

# Opt-in: opens a real Android session and moves the phone pointer briefly
$env:DESKACROSS_DEVICE = '1'
./scripts/device-smoke.ps1 -Serial 'YOUR_ADB_SERIAL'
```

### Cross-check from macOS

```sh
scripts/test_server.sh
scripts/build_server.sh
cd windows
dotnet restore DeskAcross.slnx --locked-mode
dotnet test tests/DeskAcross.Core.Tests -c Release --no-restore
dotnet build DeskAcross.slnx -c Release --no-restore --warnaserror
```

### Branch & release policy

- Develop Windows changes on `windows` (never merge the entire `windows` branch into `main`).
- Port shared `server/` or protocol v1 fixes selectively and verify on both branches.
- Platform versions and release tags remain independent (`vX.Y.Z` for macOS Latest, `windows-vX.Y.Z` for Windows releases).
- Session logs are written to `%LOCALAPPDATA%\DeskAcross\session.log` (operation names and exception types only; never input, clipboard text, or session tokens).

| Milestone | Progress | Tracking |
| --- | --- | --- |
| [P1: Foundation](https://github.com/ThanhNg224/DeskAcross/milestone/1) | Solution, toolchain, CI, and packaging pipeline complete. | Issues #1–#3 |
| [P2: Implementation & Tests](https://github.com/ThanhNg224/DeskAcross/milestone/2) | Core, adapter, composer, and UI automated tests pass with 0 warnings/errors. | Issues #4–#10 |
| [P3: Windows Acceptance](https://github.com/ThanhNg224/DeskAcross/milestone/3) | Full physical-device matrix & release-candidate sign-off tracked here. | Issues #11–#14 (`blocked:windows-device`) |
