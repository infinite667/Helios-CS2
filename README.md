<h1 align="center">Helios</h1>

<div align="center">

![Language: C#](https://img.shields.io/badge/Language-C%23-239120?style=flat-square) ![Target: Windows](https://img.shields.io/badge/Target-Windows-0078D6?style=flat-square) ![Project: Game Modification](https://img.shields.io/badge/Project-Game%20Modification-5B6CFF?style=flat-square)

*A Counter-Strike 2 game-modification project containing a launcher, menu, and supporting tools.*

**Developed by [Murat Mehmeti — infinite667](https://github.com/infinite667)**

</div>

---

## Table of Contents

- [Source status](#source-status)
- [Build the editable UI](#build-the-editable-ui)
- [Repository layout](#repository-layout)
- [Integrated runtime builds](#integrated-runtime-builds)
- [Current testing notes](#current-testing-notes)
- [- UI overhaul](#-ui-overhaul)
- [Researcher](#researcher)

---

---

> A Counter-Strike 2 game-modification project containing a launcher, menu, and supporting tools.

Helios is a dark purple and black CS2 launcher and in-game menu cheat project

![Helios launcher preview](docs/launcher-preview.png)

## Source status

This repository contains editable source for the **launcher**, a separate **menu preview**, the loader and helper tools, and the integration scripts used for the local test builds for this cheat.

## Build the editable UI

On Windows, install .NET Framework 4.x and Windows PowerShell. From the repository root:

```powershell
powershell -NoProfile -ExecutionPolicy Bypass -File native\build.ps1
```

The script builds `native\bin\HeliosLauncher.exe` and `native\bin\HeliosMenu.exe`, then renders screenshots to `native\bin`. `HeliosMenu.exe` is a visual preview with local controls; it is **not connected** to the DLL's in-game settings.

The C++ helper sources are in `tools\caller` and `tools\iatfix`. Build each with its `build.bat` from a Visual Studio C++ Build Tools environment. The loader pipeline also uses PowerShell 7.

## Repository layout

| Path | Purpose |
| --- | --- |
| `native/Launcher.cs`, `native/Theme.cs` | Helios launcher UI and status display |
| `native/Menu.cs` | Separate, interactive menu preview |
| `native/patch-*.js` | Exact-build patches for visible text, CFG create behavior, and runtime paths |
| `loader/XMap.cs` | Local mapper used by the integration pipeline |
| `tools/caller`, `tools/iatfix` | Native helper source and build scripts |
| `tools/*.ps1`, `work/run-standalone.ps1` | Runtime integration and diagnostics scripts |
| `assets/` | Helios logo, icon, and developer profile image |

The historical `darkus-*` asset filenames are internal file names; the launcher displays Helios branding.

## Integrated runtime builds

For an existing test build, use the separate release ZIP. Keep game-specific manifests, payload DLLs, logs, and generated executables out of this source repository.

## Current testing notes
- Ragebot ( Automatic Aim ) is lagging a lot on when peeking a player on server ( but not with Bots ) - This needs to be investigated

## - UI overhaul
- Rebuilt the launcher as a compact dark purple, black, and light interface. Removed the nonfunctional sidebar, unused controls, and Control Center sections.
- Added the recolored logo
- Reworked session status and placed the game target beside the sole secondary action, Open logs.
- Expanded the developer showcase with a larger profile photo, your GitHub slogan, and GitHub, Instagram, and Facebook buttons.

##Technical and in-game changes
- Changed the identified in-game title, lower-left player fallback, watermark, clan-tag text, console prefixes.
- Changed CFG creation so it no longer marks the new CFG as loaded; the separate Load path remains.
- Deferred the DLL entry point until after import repair. Repaired the unresolved Direct2D import using the full 64-bit address and ordinal handling, and removed blanket import rewriting.
- Made forced rage and auto-fire flag seeding opt-in to help isolate the FPS issues when peeking some players in server (multiplayer issue).
- Changed the LocalAppData runtime and ProgramData CFG bridge paths to Helios, with copy-once migration that preserves old files.

## Researcher

<div align="center">

### Murat Mehmeti

**Cybersecurity Research | Penetration Testing | IT & Security**

[![GitHub](https://img.shields.io/badge/GITHUB-INFINITE667-181717?style=for-the-badge&logo=github&logoColor=white&labelColor=555555)](https://github.com/infinite667)

</div>
