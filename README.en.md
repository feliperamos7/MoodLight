<img src="docs/icon.png" alt="" width="96" align="right">

# MoodLight — Emotional Traffic Light

[Português](README.md) | **English**

A small, unobtrusive traffic light that sits on your Windows screen and helps you notice how you're feeling
throughout the workday. Everything runs on your computer: no network, no telemetry.

### [⬇ Download MoodLight.exe](https://github.com/feliperamos7/MoodLight/releases/latest/download/MoodLight.exe)

64-bit Windows 10/11 · ~126 MB · [all versions](https://github.com/feliperamos7/MoodLight/releases)

The app's menus are currently in Portuguese only.

## How to use
1. Download `MoodLight.exe` and open it. No installation or admin rights required.
2. A small traffic light appears on your screen. Click a light to set how you're feeling:
   - 🟢 **Green**: I'm okay
   - 🟡 **Yellow**: I'm on alert
   - 🔴 **Red**: I'm feeling intense emotions
   - ⚪ **Neutral**: no state set (from the menu or a hotkey)
3. Drag the traffic light wherever you like. It remembers its position the next time you open it.
4. For more options, right-click the traffic light or click the tray icon, next to the clock. To quit, choose
   **Encerrar aplicativo** (Exit) from the tray menu.

> **Did Windows show a warning?** The executable isn't code-signed yet, so SmartScreen may display
> "Windows protected your PC". If you downloaded the file from this page, click
> **More info → Run anyway**.

## Hotkeys
| Action | Hotkey |
|---|---|
| Green / Yellow / Red / Neutral | Ctrl+Alt+Shift+1 / 2 / 3 / 4 |
| Show or hide the traffic light | Ctrl+Alt+Shift+H |
| Lock or unlock the position | Ctrl+Alt+Shift+L |
| Click-through (clicks pass through the traffic light) | Ctrl+Alt+Shift+T |

To change the hotkeys, edit `%LOCALAPPDATA%\MoodLight\settings.json`.

## Privacy
Your data stays on your computer, in `%LOCALAPPDATA%\MoodLight`. Nothing is sent anywhere.

## Project status
- [x] **Phase 1**: on-screen traffic light, tray menu and hotkeys
- [ ] **Phase 2**: recording your states over time
- [ ] **Phase 3**: history and dashboard
- [ ] **Phase 4**: settings window and distribution

## Development
Requires the .NET 10 SDK, installed system-wide or in `.\.dotnet`.

```powershell
# Build in Release and run the tests
.\build.ps1

# Run the compiled app
.\src\MoodLight.App\bin\Release\net10.0-windows\MoodLight.exe

# Create the single-file executable at publish\MoodLight.exe
.\build.ps1 -Publish
```

Documentation (in Portuguese): [Architecture](docs/ARCHITECTURE.md) · [Technical decisions](docs/DECISIONS.md)

## Code signing policy
**Current status:** the executables are **not signed yet**. The project intends to apply for the free open
source code signing provided by [SignPath.io](https://about.signpath.io/), with a certificate by
[SignPath Foundation](https://signpath.org/). This section will be updated if the application is approved.

- **Author and reviewer:** [Felipe Ramos](https://github.com/feliperamos7)
- **Approver of signed releases:** [Felipe Ramos](https://github.com/feliperamos7)
- **Origin:** only executables built by GitHub Actions from the source code in this repository will be signed.
- **Privacy:** this program will not transfer any information to other networked systems.

## License
Distributed under the [MIT License](LICENSE).
