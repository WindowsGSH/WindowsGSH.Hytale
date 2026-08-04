# Hytale Dedicated Server

[![WindowsGSH](.github/assets/windowsgsh-badge.svg)](https://windowsgsh.com)
[![Status](https://img.shields.io/badge/status-needs_live_test-F59E0B)](#status)
[![Module version](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json&query=%24.version&prefix=v&label=module&color=0F766E)](Hytale.mod/module.json)
[![Requires WindowsGSH](https://img.shields.io/badge/dynamic/json?url=https%3A%2F%2Fraw.githubusercontent.com%2FWindowsGSH%2FWindowsGSH.Hytale%2Fmain%2FHytale.mod%2Fmodule.json%3Fbadge%3Dminimum&query=%24.minimumWindowsGshVersion&prefix=v&label=requires%20WindowsGSH&color=2563EB)](Hytale.mod/module.json)
[![Licence](https://img.shields.io/badge/licence-MIT-64748B)](LICENSE.md)

This module launches, monitors, and backs up Hytale dedicated servers running under Java.

> [!IMPORTANT]
> ## REQUIRED AFTER THE FIRST SERVER START
>
> Installing the server does **not** authenticate the running Hytale server. After starting it for the first time, open its WindowsGSH console and run these commands in order:
>
> ```text
> /auth login device
> ```
>
> Follow the URL and device code printed in the console. When the console confirms that authentication succeeded, run:
>
> ```text
> /auth persistence Encrypted
> ```
>
> Until this is completed, the server reports `No server tokens configured` and is not ready for normal multiplayer use. Do not share the device code or any authentication tokens.

## Status

**BETA.** The official downloader, OAuth download, extraction, and server startup have been live-tested. First-start server authentication still requires the server owner to complete Hytale's device authorization flow.

## Installation

WindowsGSH downloads Hytale through the official OAuth2 Hytale Downloader from `downloader.hytale.com`. On first install, follow the downloader's device-login URL and authorization code shown in the WindowsGSH install log. Downloader credentials are retained under the current Windows user's local application data so later update checks do not normally require another login. A Java 25 runtime is required and its executable path is configurable.

> [!WARNING]
> The downloader login only authorizes downloading the server files. It does **not** authenticate the running dedicated server. You must also complete the first-start procedure below.

## First server start: required authentication

1. Start the installed Hytale server in WindowsGSH.
2. Wait for `Hytale Server Booted!` and `No server tokens configured` in its console.
3. Enter `/auth login device` in the WindowsGSH server console.
4. Open the URL shown by Hytale and authorize the displayed device code.
5. Wait for the server console to confirm successful authentication.
6. Enter `/auth persistence Encrypted` to retain the server authentication securely for later starts.

Entering `/auth login` without `device` only displays command usage; it does not begin authentication. If Hytale reports multiple profiles, follow the profile-selection prompt shown in the console before enabling encrypted persistence.

## Configuration

WindowsGSH launches `java -Xmx<Maximum Memory> [-XX:AOTCache=Server/HytaleServer.aot if present] -jar Server/HytaleServer.jar --assets Assets.zip --bind 0.0.0.0:<Game Port>`. The legacy root-JAR layout remains supported for imported servers.

The module launches Java directly; it does not invoke the supplied `start.bat`. This lets WindowsGSH supervise the actual Java process and retain embedded-console support. When automatic backups are enabled, the module adds Hytale's official `--backup`, `--backup-dir`, and `--backup-frequency` arguments itself.

The install/configuration form exposes server name, message of the day, join password, player limit, view radius, default game mode, default world, default-mod state, game port, memory, and automatic-backup frequency. Unknown Hytale `config.json` properties are preserved when managed settings are saved.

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
- The running server has a separate first-start device authentication flow; use `/auth login device`, complete authorization, then use `/auth persistence Encrypted`.
- The module verifies the downloader's Authenticode trust and Hypixel Studios publisher identity; the official downloader performs its own SHA-256 validation of game downloads.
- Requires a Java 25 runtime that is not installed or verified by WindowsGSH.
- RCON is not implemented.

## Beta verification checklist

- [x] Complete first-time downloader device authentication, install through WindowsGSH, and verify `Server/HytaleServer.jar` resolves.
- [ ] Complete the running server's `/auth login device` flow and enable `/auth persistence Encrypted`.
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
