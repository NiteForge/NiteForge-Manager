# Changelog

All notable changes to **NiteForge Manager** will be documented in this file.

## [1.0.0] - 2026-12-20

### Added
- Initial release of **NiteForge Manager** for Playnite 10+ (`.NET Framework 4.6.2`, `PlayniteSDK 6.20.0`).
- Live catalog synchronization with `https://niteforge.dev/catalog.json` (with local offline fallback cache).
- Automatic local detection of installed NiteForge plugins and Penumbra Desktop/Fullscreen themes (supports standard and portable Playnite installations).
- Sidebar catalog view with live search, filter tabs (`All`, `Updates`, `Installed`, `Plugins`, `Themes`), version diffs (`vX -> vY`), and download progress bars.
- 1-click download and handoff to Playnite's native `.pext`/`.pthm` installer with HTTPS URL allowlisting and ZIP manifest verification.
- Optional startup update checks and Playnite update notifications.
- Full English (`en_US`) and German (`de_DE`) localization.
