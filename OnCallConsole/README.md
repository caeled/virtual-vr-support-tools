# The On-Call Console

PowellTools done in VR style — Steven Powell's idea, first built 2026-12-04.

One HTML file: `on-call-console.html`. Open it in any modern browser, flat or in a
WebXR headset (it loads A-Frame from the aframe.io CDN, so it needs internet for
the library). A bridge-style ops room: a main viewscreen, an editable target
(server name + IP/host, with presets), a PowerShell desk, a real ping field, and
the PowellTec Tools Deck.

The deck carries the project's tools in their five groups — System, Network,
Security, Manage, Files — using the actual scripts from ToolsAvaloniaApp, remote
tools wrapped in `Invoke-Command -ComputerName '<target>'`, all re-aiming live
when the target changes. Each tool previews its composed command (Copy, or send
to the PowerShell desk). The Manage tools (Create User, Reset Password, Add to
Group, Enable/Disable User) stay locked behind an explicit Confirm.

Relay: enter a PowellTecRelay base URL + API key (kept in the page session only,
never stored) and Run makes the relay's real call — `POST /run` with JSON
`{script}` and the `X-Api-Key` header; Test relay hits `GET /ping`. Whatever the
relay returns is what renders; failures show as failures. With no relay set, the
deck says plainly that the command was composed, not executed. The Ping tool also
fires a real browser round-trip measurement (fetch timing — not ICMP).

Field receipt: first run on the operator's own network, 2026-12-04 — it works.
