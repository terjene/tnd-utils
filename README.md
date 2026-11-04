# TND Utils

[![CI](https://github.com/terjene/tnd-utils/actions/workflows/ci.yml/badge.svg)](https://github.com/terjene/tnd-utils/actions/workflows/ci.yml)

A small tray app for Windows 11 that lets you change a laptop's **on-battery** power settings from an icon next to the clock, without opening Settings or Control Panel.

- **Lid close on battery:** `Sleep` or `Do nothing`.
- **Sleep on battery:** 5, 15, 30 or 45 min, 1 or 2 hours, or never.
- **Screen off on battery:** 3, 10, 15 or 30 min.

It only changes the battery (DC) value in the active power plan. The plugged-in (AC) value is never touched. It runs without admin rights, and it notices when a setting is locked by Group Policy or Intune.

The app is in English, or in Norwegian when Windows is in Norwegian.

![Tray icons](docs/icons.png)

## The menu

Left- or right-click the icon:

- **Lid close on battery:** `Sleep` and `Do nothing`, with a check mark next to the current choice.
  - If the setting is locked by policy, both are greyed out and the menu shows `Locked by IT policy: …`.
  - If the value is something else (Hibernate or Shut down), the menu shows `Current: …` without a check mark.
- **Sleep on battery: {value}** (submenu): `5 min`, `15 min`, `30 min`, `45 min`, `1 hour`, `2 hours`, `Never`.
- **Screen off on battery: {value}** (submenu): `3 min`, `10 min`, `15 min`, `30 min`.
- **Start with Windows:** checked when autostart is on.
- **Exit:** closes the app.

The icon shows the lid setting: sleep (laptop with "Zzz"), do nothing (open laptop), locked by policy (padlock), or unknown (question mark). The tooltip shows all three settings:

```
TND Utils — Lid on battery: Sleep
Sleep on battery: 45 min
Screen off on battery: 10 min
```

If Windows rejects a change, or something else (typically IT policy) changes a setting back within 10 minutes of your choice, the app shows a notification.

## Install

Download the MSI from [Releases](https://github.com/terjene/tnd-utils/releases) and run it (admin required, you get a UAC prompt). It installs to `C:\Program Files\TND Utils\` and adds a Start menu shortcut. Start the app from the Start menu the first time.

The MSI is not code-signed, so SmartScreen may warn you. Choose **More info → Run anyway** if you trust the source, or build it yourself.

To uninstall: exit the app from the menu, then uninstall it under **Settings → Apps → Installed apps → TND Utils**. The values you last chose stay in the power plan.

Requirements: Windows 11, x64.

## Autostart

- The first time the app starts from Program Files, it turns on autostart for the current user (`HKCU\Software\Microsoft\Windows\CurrentVersion\Run`). After that, **Start with Windows** in the menu decides.
- You can also turn it on and off under **Task Manager → Startup apps**, and the menu follows.
- The Run value is left behind after uninstall. It does no harm, since Windows skips a missing exe. Turn off **Start with Windows** before uninstalling if you want it gone.

## Language

The app follows the Windows display language: Norwegian (Bokmål or Nynorsk) gives Norwegian, everything else gives English. To override, set the string value `Language` to `en` or `nb` and restart the app:

```powershell
New-ItemProperty -Path 'HKCU:\Software\TN Data\TND Utils' -Name Language -Value en -PropertyType String -Force
```

## Log

`%LOCALAPPDATA%\TND Utils\log.txt`, plain text in English, rolled over at 1 MB.

## Build

Requirements:

- .NET 10 SDK.
- Visual Studio 2022 or later with the "Desktop development with C++" workload (needed for Native AOT).

```powershell
pwsh -NoProfile -File build.ps1                # tests, AOT publish and MSI
pwsh -NoProfile -File build.ps1 -SkipInstaller # tests and AOT publish only
```

The exe ends up in `artifacts\publish\TndUtils.exe`, and the MSI in `artifacts\TndUtils-<version>.msi`. Tests only: `dotnet test TndUtils.slnx`.

A few tests write the battery values of the active power plan and restore them afterwards (`*RoundTrip*`). CI skips them.

Built with .NET 10 Native AOT, Win32 via [CsWin32](https://github.com/microsoft/CsWin32), and [WiX Toolset](https://wixtoolset.org/) 5 for the MSI. No UI framework.

## License

[MIT](LICENSE). See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md) for components included in the build.
