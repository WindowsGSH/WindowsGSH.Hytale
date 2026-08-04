# Hytale Dedicated Server

[![WindowsGSH](.github/assets/windowsgsh-badge.svg)](https://windowsgsh.com)
[![Status](https://img.shields.io/badge/status-needs_live_test-F59E0B)](#status)
[![Module version](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json&query=%24.version&prefix=v&label=module&color=0F766E)](Hytale.mod/module.json)
[![Requires WindowsGSH](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json%3Fbadge%3Dminimum&query=%24.minimumWindowsGshVersion&prefix=v&label=requires%20WindowsGSH&color=2563EB)](Hytale.mod/module.json)
[![Licence](https://img.shields.io/badge/licence-MIT-64748B)](LICENSE.md)

This module launches, monitors, and backs up Hytale dedicated servers running under Java.

## Status

**NEEDS LIVE TEST.** Official-downloader integration and launch arguments pass static host validation. End-to-end OAuth, download, and server behavior require a Hytale account with server access.

## Installation

WindowsGSH downloads Hytale through the official OAuth2 Hytale Downloader from `downloader.hytale.com`. On first install, follow the device-login URL and authorization code shown in the WindowsGSH log. Downloader credentials are retained under the current Windows user's local application data so later update checks do not normally require another login. A Java 25 runtime is required and its executable path is configurable.

## Configuration

WindowsGSH launches `java -Xmx<Maximum Memory> [-XX:AOTCache=Server/HytaleServer.aot if present] -jar Server/HytaleServer.jar --assets Assets.zip --bind 0.0.0.0:<Game Port>`. The legacy root-JAR layout remains supported for imported servers.

## Networking

| Purpose | Default | Protocol | Exposure |
| --- | ---: | --- | --- |
| Game traffic | `5520` | UDP | Public; firewall/UPnP eligible |

## Query, console, and administration

WindowsGSH reports supervised process state. RCON and remote administration are not advertised until implemented and verified.

## Files and backups

- Entry point: `Server/HytaleServer.jar`, launched through the configured Java executable
- Optional AOT cache: `Server/HytaleServer.aot` (used automatically if present)
- Assets: `Assets.zip`
- Backup target: `universe` directory

## Known limitations

- The official downloader requires interactive device authentication on first use.
- The module verifies the downloader's Authenticode trust and Hypixel Studios publisher identity; the official downloader performs its own SHA-256 validation of game downloads.
- Requires a Java 25 runtime that is not installed or verified by WindowsGSH.
- RCON is not implemented.

## Beta verification checklist

- [ ] Complete first-time device authentication, install through WindowsGSH, and verify `Server/HytaleServer.jar` resolves.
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
