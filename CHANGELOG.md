# Changelog

All notable changes to **NiteForge Manager** will be documented in this file.

## [1.0.3] - 2026-12-20

### Fixed
- Pass `--installext "<path>"` to `Playnite.DesktopApp.exe` so Playnite opens its native extension/theme installation prompt directly instead of only focusing the running window.

## [1.0.2] - 2026-12-20

### Changed
- Redesigned the sidebar catalog from full-width rows to a compact multi-column card grid (`375px` cards via `WrapPanel`) with plugin/theme icons for instant overview on widescreen monitors.
- Improved button hierarchy: only available updates use the Forge Orange primary accent, uninstalled extensions use a clean blue `Install` button, and up-to-date extensions use a subtle dark `Reinstall` button.

## [1.0.1] - 2026-12-20

### Fixed
- Dispatched startup update notifications (`PlayniteApi.Notifications.Add`) safely onto the WPF UI thread (`Application.Current.Dispatcher.BeginInvoke`) to prevent a CLR crash (`0xc0000409`) when updates are detected on startup.
- Added defensive exception handling around the sidebar view `Loaded` async handler and detailed startup check logging.

## [1.0.0] - 2026-12-20

### Added
- Initial release of **NiteForge Manager** for Playnite 10+ (`.NET Framework 4.6.2`, `PlayniteSDK 6.20.0`).
- Live catalog synchronization with `https://niteforge.dev/catalog.json` (with local offline fallback cache).
- Automatic local detection of installed NiteForge plugins and Penumbra Desktop/Fullscreen themes (supports standard and portable Playnite installations).
- Sidebar catalog view with live search, filter tabs (`All`, `Updates`, `Installed`, `Plugins`, `Themes`), version diffs (`vX -> vY`), and download progress bars.
- 1-click download and handoff to Playnite's native `.pext`/`.pthm` installer with HTTPS URL allowlisting and ZIP manifest verification.
- Optional startup update checks and Playnite update notifications.
- Full English (`en_US`) and German (`de_DE`) localization.
