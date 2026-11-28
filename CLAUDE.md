# TND Utils

A small Windows 11 tray app that changes a laptop's on-battery power settings: lid close action (`LIDACTION`), sleep timeout (`STANDBYIDLE`) and screen-off timeout (`VIDEOIDLE`). One icon, built as a toolbox where features are added as modules (`ITrayModule`). User-facing docs are in `README.md`.

## Versions

| What | Version |
|---|---|
| TargetFramework | `net10.0-windows` (`RuntimeIdentifier=win-x64`, `PublishAot=true`, `InvariantGlobalization=true`) |
| C# | SDK default for .NET 10 (C# 14). No `LangVersion` in the csproj. |
| .NET SDK | 10.0.x |
| Microsoft.Windows.CsWin32 | 0.3.367 |
| xUnit | xunit 2.9.3, xunit.runner.visualstudio 3.1.4, Microsoft.NET.Test.Sdk 17.14.1 |
| WiX | `WixToolset.Sdk/5.0.2` (no EULA, no `AcceptEula`) |

Shared properties (`Nullable`, `ImplicitUsings`, XML doc, `Version`, `Company`, `Product`) are in `Directory.Build.props`. Missing XML doc (CS1591) and nullable warnings are build errors.

## Layout

- `src/TndUtils/` — the app.
  - `Lid/` — lid module.
  - `Timeouts/` — one `TimeoutModule` with one `TimeoutSection` per setting (sleep, screen).
  - `Policy/` — `PolicySource` (enum; `ToLogName()` gives the log text) and `RegistryPolicyReader`, the shared Group Policy/Intune lookup that the lid and timeout policy readers wrap.
  - `Localization/` — `UiTexts` (abstract) with `EnglishUiTexts` and `NorwegianUiTexts`; `UiLanguageSelector` picks the language once at startup.
  - `Tray/` — `TrayHost` (window, icon, menu, notifications).
  - `Startup/` — autostart in HKCU.
  - `NativeMethods.txt` lists the Win32 APIs CsWin32 generates; `NativeMethods.json` has `allowMarshaling: false` (AOT-safe).
- `tests/TndUtils.Tests/` — xUnit tests. The app has `InternalsVisibleTo` to the test project.
- `installer/` — WiX project (`TndUtils.Installer.wixproj`, `Package.wxs`). Built only by `build.ps1`, not part of the solution. Files are listed explicitly (exe + 8 icons). No Run value in the MSI: autostart belongs to the app, in HKCU.
- `tools/IconGen/` — generates the tray icons and `docs/icons.png`. Not part of the solution.
- `.github/workflows/ci.yml` — unit tests on push and pull request.

## Build and test

```powershell
pwsh -NoProfile -File build.ps1               # tests, AOT publish and MSI
pwsh -NoProfile -File build.ps1 -SkipInstaller # tests and AOT publish, no MSI
dotnet test TndUtils.slnx                      # tests only
```

`build.ps1` puts `C:\Program Files (x86)\Microsoft Visual Studio\Installer` first on `PATH`, otherwise ILCompiler cannot find `vswhere.exe`. The exe goes to `artifacts\publish\TndUtils.exe` (the folder is emptied first), the MSI to `artifacts\TndUtils-<Version>.msi`. The script stops if the app is running from `artifacts\publish` (the file is locked).

The `*RoundTrip*` tests write the DC values of the real active power plan through the API, check them with `powercfg`, and restore the originals. CI excludes them.

## Hard rules

- **The AC value is never written, for any setting.** The app writes only the DC (battery) value in the active power plan. `PowerLidSettingStore` and `PowerTimeoutSettingStore` have no AC methods. The same applies to any setting added later.
- **Bump `<Version>` in `Directory.Build.props` (major, minor or build) before every MSI that is shared.** With the same version `MajorUpgrade` does not work, and Windows can end up with two entries. Add the version to `CHANGELOG.md`.
- No admin at runtime, and the app never starts `powercfg`.
- No reflection. The code must be trim- and AOT-safe.
- No npx, Node or global dotnet tools in the build.
- User-facing text lives only in `EnglishUiTexts` and `NorwegianUiTexts`, and every text exists in both. Log lines are always English. Code comments and XML docs are currently Norwegian.
- Registry names `AutostartInitialisert` (HKCU) and `StartMenySnarvei` (MSI) stay as they are, so existing installs keep working.
- This is a public repo: no customer, employer or machine names, and no internal environment details, in code, docs or commit messages.

## Design decisions worth knowing

- **Autostart in HKCU, not HKLM Run:** `StartupApproved` in HKCU cannot turn off an HKLM Run value per user, so Task Manager's toggle would not work.
- **WiX 5, not 6+:** WiX 6 and later require accepting the Open Source Maintenance Fee EULA.
- **Policy detection:** Group Policy at `HKLM\SOFTWARE\Policies\Microsoft\Power\PowerSettings\<setting GUID>\DCSettingIndex`; Intune at `HKLM\SOFTWARE\Microsoft\PolicyManager\current\device\Power` (`SelectLidCloseActionOnBattery`, `StandbyTimeoutOnBattery`, `DisplayOffTimeoutOnBattery`). The two timeout policies are ADMX-backed, so the value can be XML; a value that cannot be parsed means "locked, value unknown". Group Policy wins if both exist.
- **External changes:** a change back within 10 minutes of the app's own write gives a notification (`ExternalChangeDetector<T>`); later changes are only logged.
- **Language:** `InvariantGlobalization` means `CultureInfo` cannot tell the UI language, so `GetUserDefaultUILanguage` is used (primary language `0x14` = Norwegian). HKCU `Software\TN Data\TND Utils\Language` (`en`/`nb`/`nn`/`no`) overrides it.
