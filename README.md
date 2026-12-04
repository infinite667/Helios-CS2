# Helios

Helios is a dark purple and black CS2 launcher and in-game menu project associated with [infinite667](https://github.com/infinite667).

> Vulnerabilities are like ghosts – they exist whether you believe in them or not.

![Helios launcher preview](docs/launcher-preview.png)

## Source status

This repository contains editable source for the **launcher**, a separate **menu preview**, the loader and helper tools, and the integration scripts used for the local test builds. The in-game feature engine supplied in `t1.zip` is a compiled DLL. Its original source is unavailable. Decompiled references helped identify a few binary patches, but they are not compilable source and are not included here. This repository therefore cannot build the complete in-game cheat from source.

The launcher and integration work were developed in this workspace around that supplied DLL. The DLL and its upstream rights cannot be established from these files, so this README does not claim that the entire runtime was written from scratch or assign a license to it.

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

`work/run-standalone.ps1` expects files that are intentionally absent from this source repository: a compatible compiled payload at `work\payload.scrubbed.dll`, a current game manifest in `data\offsets.current.bridge`, and built helper executables. The patch scripts verify exact DLL hashes and stop if the supplied binary differs. They do not turn the decompiled reference into original source.

For an existing test build, use the separate release ZIP. Keep game-specific manifests, payload DLLs, logs, and generated executables out of this source repository. The latest local test build is `Helios-Paths-Test`; its in-game behavior has not been fully verified.

## Current testing notes

- The Configs crash and multiplayer FPS drop still need repeatable in-game verification.
- Creating a CFG was patched to avoid activating it immediately; confirm that Load activates it in-game.
- Save and Load notifications still persist; the five-second expiry needs original menu source or a larger reconstruction.
- On the current setup the in-game menu and ragebot can open even when the pipeline has no `INITIALIZATION_SUCCESS` marker. Do not use that marker alone as proof of gameplay behavior.

## Before publishing

Review the source and assets, and confirm your right to publish anything derived from `t1.zip`. No original runtime source or payload DLL is included in this repository.
