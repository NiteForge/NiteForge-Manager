# NiteForge Manager for Playnite

[![GitHub Release](https://img.shields.io/github/v/release/NiteForge/NiteForge-Manager?style=flat-square)](https://github.com/NiteForge/NiteForge-Manager/releases)
[![Website](https://img.shields.io/badge/niteforge.dev-Showcase%20%26%20Downloads-ea8024?style=flat-square)](https://niteforge.dev)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg?style=flat-square)](LICENSE)
[![Support](https://img.shields.io/badge/Support-donate.goover.dev-ff69b4?style=flat-square&logo=ko-fi&logoColor=white)](https://donate.goover.dev)

In-Playnite extension store and automatic updater for the entire **NiteForge** plugin ecosystem and the **Penumbra** theme suite.

## Features

- **Automatic Update Detection:** Scans installed Playnite plugins (`Extensions/*/extension.yaml`) and themes (`Themes/*/theme.yaml`) against the live NiteForge catalog (`https://niteforge.dev/catalog.json`).
- **Startup Notifications:** Optional non-blocking Playnite notification whenever updates are available.
- **1-Click Install & Update:** Downloads verified `.pext` / `.pthm` packages directly from official NiteForge / GitHub releases and hands them off cleanly to Playnite's native installer (including self-updates).
- **Security by Design:** Strict HTTPS allowlist (`niteforge.dev`, `github.com/NiteForge`, `github.com/gOOvER`) and ZIP manifest validation before handing off any package.
- **Sidebar Catalog View:** Filter by `All`, `Updates`, `Installed`, `Plugins`, and `Themes` with real-time search.
- **Full Localization:** English (`en_US`) and German (`de_DE`).

## Installation

1. Download the latest `NiteForgeManager_v*.pext` from [Releases](https://github.com/NiteForge/NiteForge-Manager/releases) or [niteforge.dev](https://niteforge.dev).
2. Double-click the `.pext` file or drag it onto Playnite.
3. Restart Playnite and open **NiteForge Manager** from the sidebar.

## Building from Source

```powershell
.\build.ps1 -Configuration Release
```

## Contributors & Support

See [CONTRIBUTORS.md](CONTRIBUTORS.md). If you want to support my ongoing development: [donate.goover.dev](https://donate.goover.dev).

## License

Licensed under the **MIT License**. See [LICENSE](LICENSE).
