# Hytale Dedicated Server

[![WindowsGSH](.github/assets/windowsgsh-badge.svg)](https://windowsgsh.com)
[![Status](https://img.shields.io/badge/status-needs_live_test-F59E0B)](#status)
[![Module version](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json&query=%24.version&prefix=v&label=module&color=F0B323)](Hytale.mod/module.json)
[![Requires WindowsGSH](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json%3Fbadge%3Dminimum&query=%24.minimumWindowsGshVersion&prefix=v&label=requires%20WindowsGSH&color=2563EB)](Hytale.mod/module.json)
[![Licence](https://img.shields.io/badge/licence-MIT-64748B)](LICENSE.md)

This module launches, monitors, and backs up Hytale dedicated servers running under Java.

## Status

**NEEDS LIVE TEST.** Executable resolution and launch arguments pass static host validation. End-to-end behavior requires a current live server and a real Hytale distribution.

## Installation

WindowsGSH does not download Hytale. Use the official OAuth2 Hytale Downloader, or copy `HytaleServer.jar`, `HytaleServer.aot`, and `Assets.zip` from the official launcher into the server folder yourself. A Java 25 runtime is required and its executable path is configurable.

## Configuration

WindowsGSH launches `java -Xmx<Maximum Memory> [-XX:AOTCache=HytaleServer.aot if present] -jar HytaleServer.jar --assets Assets.zip --bind 0.0.0.0:<Game Port>`. The Java executable path and maximum heap size are configurable; there is no separate server settings file managed by this module.

## Networking

| Purpose | Default | Protocol | Exposure |
| --- | ---: | --- | --- |
| Game traffic | `5520` | UDP | Public; firewall/UPnP eligible |

## Query, console, and administration

WindowsGSH reports supervised process state. RCON and remote administration are not advertised until implemented and verified.

## Files and backups

- Entry point: `HytaleServer.jar`, launched through the configured Java executable
- Optional AOT cache: `HytaleServer.aot` (used automatically if present)
- Assets: `Assets.zip`
- Backup target: `universe` directory

## Known limitations

- Installation is entirely manual and vendor-managed; WindowsGSH cannot verify the jar, AOT cache, or assets came from an authentic source.
- Requires a Java 25 runtime that is not installed or verified by WindowsGSH.
- RCON is not implemented.

## Beta verification checklist

- [ ] Install the official server files and a Java 25 runtime, then verify `HytaleServer.jar` resolves.
- [ ] Confirm memory and Java path settings apply, including with the optional AOT cache present.
- [ ] Start, attach, restart WindowsGSH, stop, and confirm the `universe` directory is preserved.
- [ ] Verify direct connection and player join on the configured port.
- [ ] Test direct and WindowsGSM `serverfiles` imports using Copy and Adopt.
- [ ] Back up and restore the `universe` directory.

## Support

Report issues through the [issue tracker](https://github.com/WindowsGSH/WindowsGSH.Hytale/issues) with sanitized version and log details. Never post credentials or private world data.

## Support development

If you like the work I do and would like to support continued WindowsGSH and module development, you can contribute here:

- [Ko-fi](https://ko-fi.com/shenniko)
- [PayPal](https://paypal.me/shenniko)

## Trust and source

Modules execute with WindowsGSH's Windows permissions. Review [`HytaleModule.cs`](Hytale.mod/HytaleModule.cs), [`module.json`](Hytale.mod/module.json), and [SECURITY.md](SECURITY.md) before installing. Obtain Hytale server files only through the official Hytale Downloader or launcher.
