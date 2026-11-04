# Changelog

All notable changes to TND Utils. Versions follow `<Version>` in `Directory.Build.props`.

## 0.3.0 — 2026-11-04

- English by default, Norwegian when the Windows display language is Norwegian. Override with the HKCU value `Software\TN Data\TND Utils\Language` (`en` or `nb`).
- The log is always in English and is now `%LOCALAPPDATA%\TND Utils\log.txt`. The old `logg.txt` is left in place.
- The startup log line says which language was chosen and why.

## 0.2.0 — 2026-11-04

- Submenus for sleep on battery (5, 15, 30, 45 min, 1 hour, 2 hours, never) and screen off on battery (3, 10, 15, 30 min).
- Both detect Group Policy and Intune locks and show `Locked by IT policy`.
- The tooltip shows all three settings.

## 0.1.1 — 2026-11-04

- "Sleep" uses the same name as Windows.

## 0.1.0 — 2026-11-04

- First version: choose what closing the lid does on battery (sleep or do nothing), with the current choice shown in icon, menu and tooltip.
- Detects Group Policy and Intune locks, and notifies when a setting is changed back by something else.
- Per-user autostart, MSI installer.
