# Security policy

## Security and trust

The Hytale module executes C# with the current user's Windows permissions and starts a Java process running vendor-supplied server files. WindowsGSH cannot guarantee arbitrary third-party modules or the authenticity of manually supplied server files. Review this repository, its manifest, and download origins before use.

## Download modules safely

Use the official [WindowsGSH.Hytale repository](https://github.com/WindowsGSH/WindowsGSH.Hytale) or an independently verified source, and review its manifest and executable code before installing. The updater downloads from `https://downloader.hytale.com/hytale-downloader.zip`, verifies Windows Authenticode trust and the Hypixel Studios publisher identity, and then lets the official downloader validate the game archive. Do not replace the downloader or game files with copies from an untrusted third party.

## Protect credentials and server data

This module does not collect or write Hytale account credentials. Restrict filesystem access to the `universe` save directory and logs, and never post save data, logs, or backups containing player-identifying information in issues or support requests.

## Report a vulnerability

Use the [private repository advisory page](https://github.com/WindowsGSH/WindowsGSH.Hytale/security/advisories/new) or contact maintainers privately. Do not publicly disclose an unpatched issue or credential.

## Include in a report

Include the module and WindowsGSH versions, affected workflow, reproduction steps, impact, and the smallest redacted diagnostic sample needed to reproduce the issue.

## Supported versions

Security fixes target the latest module release and current WindowsGSH module API unless stated otherwise.
