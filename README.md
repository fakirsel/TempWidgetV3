# TempWidgetV3

*Read this in: **English** | [Türkçe](README.tr.md)*

A lightweight, portable, dark-themed **CPU / GPU temperature desktop widget** designed to match the Windows 11 aesthetic.

> Ships as a single self-contained `.exe` file — no installer and no separate `.NET` runtime required.

---

## Features

* **Single-File Portable App:** `.NET 10`, embedded `Nunito` fonts, application icon, and hardware libraries are bundled into a single `TempWidgetV3.exe`.
* **Dual-Layer Opacity:** Background and text layers are controlled independently — temperature digits stay **+30% more opaque** than the background for clear readability over light windows.
* **3-Digit Temperature Support:** Automatically scales down the font size at `100 °C` and above so 3-digit values never collide with the diagonal divider.
* **Game Lock (Click-Through):** Passes mouse clicks straight through to the game or window underneath. Toggle instantly by **double-clicking** the system tray icon.
* **Automatic PawnIO Driver Setup:** Uses the modern, Microsoft-signed **PawnIO** driver instead of legacy `WinRing0`. If not installed, prompts on first launch to install automatically via `winget` (with an option to dismiss permanently).
* **UAC-Free Startup with Windows:** Uses the Windows Task Scheduler COM API (`Schedule.Service`) directly to launch elevated at logon without a UAC prompt and without spawning hidden PowerShell/`schtasks` windows.
* **Single-Instance Guard (`Mutex`):** Prevents accidental duplicate instances, duplicate tray icons, and settings conflicts.
* **Multi-GPU & Multi-Monitor Aware:** Prioritizes dedicated GPUs (`NVIDIA > AMD > Intel`) and automatically pulls the widget back on-screen if monitor layouts change.
* **Scrollable Sensor Diagnostics:** Built-in dark diagnostics window listing all detected temperature sensors with a **Copy to Clipboard** button.
* **Bilingual UI (English / Türkçe):** Automatically follows your Windows display language on startup, with an instant in-menu **Language / Dil** switcher (`Auto`, `English`, `Türkçe`).
* **5 Color Themes & Persistent Settings:** All preferences are stored in `%AppData%\TempWidgetV3\settings.json`.

---

## Download & Usage

1. Download the latest `TempWidgetV3.exe` from the **[Releases](../../releases)** page.
2. Place it in any folder and double-click to run.
   * *Because this is an unsigned indie tool, Windows SmartScreen may appear on first launch — click **More info → Run anyway**.*
3. On first launch, if the **PawnIO** driver is not installed on your system, click **Yes** to install it automatically via `winget`.

> **Fullscreen Games Note:** As a WPF overlay window, the widget appears on top of **Borderless Windowed** games. It will not render over *Exclusive Fullscreen* games (and intentionally avoids DirectX/Vulkan hooking to stay anti-cheat friendly).

---

## Building from Source

Requirements: **.NET 10 SDK** (or a newer compatible .NET SDK, Windows x64)

```powershell
dotnet publish .\TempWidgetV3\TempWidgetV3.csproj -c Release -r win-x64 --self-contained true -o .\Publish
```

Once complete, `Publish\TempWidgetV3.exe` is ready to run standalone.

> Note: Since `app.manifest` requests `requireAdministrator`, run Visual Studio or your terminal **as Administrator** when debugging locally.

---

## Uninstall

1. Delete `TempWidgetV3.exe`.
2. Uncheck **Start with Windows** from the context menu (or delete the `TempWidgetV3` task in Task Scheduler).
3. Delete the `%AppData%\TempWidgetV3` folder.
4. *(Optional)* Remove the PawnIO driver from an elevated terminal: `winget uninstall namazso.PawnIO`.

---

## Third-Party Credits & License

* Source code is licensed under the **MIT License** ([LICENSE](LICENSE)).
* Hardware sensor reading powered by [LibreHardwareMonitorLib](https://github.com/LibreHardwareMonitor/LibreHardwareMonitor) (**MPL-2.0**) and [PawnIO](https://pawnio.eu).
* UI typography uses [Nunito](https://fonts.google.com/specimen/Nunito) from Google Fonts (**SIL Open Font License**).
