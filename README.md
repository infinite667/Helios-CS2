# Helios

Helios is a dark purple and black CS2 launcher and in-game menu project associated with [infinite667](https://github.com/infinite667).

> Vulnerabilities are like ghosts – they exist whether you believe in them or not.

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
