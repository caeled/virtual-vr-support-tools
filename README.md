# Virtual VR Support Tools

**PowellTec IT Support Tools — and the On-Call Console, PowellTools done in VR style.**

By Steven Powell (Caeled). Released as shareware under the
[Powell Shareware License](LICENSE.md): use it, copy it, modify it, pass it
on — and if it earns its keep in your work, register it for **US $100, once**.
The [CREDITS.md](CREDITS.md) file travels with every copy.

## What's here

**PowellTec IT Support Tools** — 26 IT support tools (system info, user
management, network diagnostics, security auditing, file operations) running
on one shared PowerShell execution core, in two forms:

- **Desktop app** (`ToolsAvaloniaApp/`, plus the earlier `SupportToolApp/`) —
  .NET 9 / Avalonia, cross-platform: Windows, macOS (Apple Silicon and
  Intel), Linux (Flatpak).
- **Relay service** (`PowellTecRelay/`) — an ASP.NET Core Windows Service
  that exposes the tools over HTTP (`POST /run` with an `X-Api-Key` header,
  `GET /ping` for health), with remote execution against machines on the
  network via WinRM. Install with `Personal/Install-RelayService.ps1`.

The tools, in their groups:

- **System** — System Info, Services, Processes, Disk Space, Event Log,
  Installed Apps, Scheduled Tasks
- **Network** — IP Config, Adapters, Ping, Traceroute, DNS, Open
  Connections, Network Shares, WiFi, DHCP Stats, Port Tester
- **Security** — Local Users, Local Groups, Firewall Rules, Shared
  Permissions, BitLocker Status
- **Manage** — Create User, Reset Password, Add to Group, Enable/Disable User
- **Files** — Copy File, Disk Usage, Find Large Files, Compare Folders

**The On-Call Console** (`OnCallConsole/`) — a single HTML file: a
bridge-style WebXR room where an on-call operator sits down inside the
server room. Editable target (server name + IP/host), the PowellTec Tools
Deck aimed at that target, a real browser ping field, and relay wiring that
makes the relay's actual calls. Open it in any modern browser, flat or in a
headset. Its own README is in its folder.

Also here: `DockerServices/` (the home-lab services the tools grew up
around, including the Guacamole remote-desktop stack), `CompareApp/`,
`SoundCombineApp/`, and `ToolBox/`.

## A note on this repository

This is the public release. The author's development copy lives elsewhere;
this tree has been cleaned for publication — no keys, no credentials, no
home-network addresses. Set your own: the relay installer takes the API key
as a parameter, and every password field in these files is a placeholder
waiting for yours.

Contact: caeled@hotmail.com · GitHub: https://github.com/caeled
