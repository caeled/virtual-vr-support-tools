# PC Wi-Fi Lens

A Windows Wi-Fi analyzer. Portable, no installer, no subscription, no Store package, and no third-party libraries. Source is included. It began as a personal tool, proved itself in the field, and is now part of PowellTec Tools.

## Run

Extract the ZIP, then double-click **WiFiLens.exe** or **Launch.cmd**. Windows 10/11 with a Wi-Fi adapter and the built-in .NET Framework are required. **Demo.cmd** uses clearly labeled fictional measurements and works without a radio. Do not mistake demo data for a live scan.

Select your Wi-Fi adapter. The app polls Windows' existing BSS cache and current connection quality every five seconds. **Scan nearby** asks Windows to refresh its network scan asynchronously. It does not join a network, disconnect Wi-Fi, change settings, or test Internet access. A scan may briefly consume airtime. **Read cache** retrieves already known information. Uncheck polling to pause refreshes. A scan result may arrive later than the next poll; cached entries can be stale.

## What you get

- Nearby network names (SSID), radio identifiers (BSSID), frequency, band, reported center channel, RSSI in dBm, and driver-reported quality percentage.
- Your associated radio marked in the table when Windows exposes the connection details.
- A rolling trace of the connected adapter's quality percentage (last 60 samples). It is separate from cached BSS RSSI; neither is a speed test.
- A channel-crowding graphic, with counts and colors based on the strongest reported RSSI on each channel. Filter 2.4, 5, and 6 GHz bands separately.
- Optional local CSV export. Nothing is automatically saved or transmitted by the application.

## Reading the display

RSSI values closer to zero are stronger: -50 dBm is stronger than -80 dBm. The colors are rough visual groupings (-60 and -75 thresholds), not universal pass/fail standards. Quality percentage comes from the Windows driver, not a made-up conversion from RSSI. RSSI and quality can disagree because they are separate reports with different timing.

**Crowding is not measured interference or airtime utilization.** Multiple entries can be radios or virtual SSIDs on the same access point. The chart does not decode channel widths or calculate adjacent-channel overlap. A quiet-looking channel may contain hidden or non-Wi-Fi interference. It does not recommend an automatic “best channel.” Only frequencies supported and exposed by your adapter appear, including 6 GHz where supported. This is not a floor-plan heatmap or spectrum analyzer.

## If Windows blocks readings

Newer Windows versions restrict BSSID-related Wi-Fi APIs according to Location permissions. The app reports denial instead of bypassing it. You decide whether to enable the relevant access in Windows Settings; work policies may prevent that. No administrative privileges or permission changes are requested by this app. A disabled radio, stopped WLAN AutoConfig service, missing driver, or Ethernet-only computer can also yield no results.

The executable is unsigned because it is locally built, not a commercial Store release. If Windows shows an unfamiliar-app warning, inspect the included source and make your own trust decision. Do not disable protection to run it. **Build.ps1** recreates the executable with Windows PowerShell's built-in compiler under your existing policy; it does not change execution policy or download packages.

## Privacy

Nearby SSIDs and BSSIDs can identify locations or people. They remain in memory unless you choose Save CSV. Review exports and screenshots before sharing. No passwords are read, no Wi-Fi profiles are exported, and no telemetry, updater, web service, or remote database is used. Windows itself controls ordinary Wi-Fi discovery and permissions.

## Validation and practical limits

Compilation and synthetic tests cover frequency/channel mapping, parsing documented Windows BSS fields, input bounds, CSV formula protection, and drawing the chart. Live hardware/driver behavior still needs testing on your Wi-Fi PC. The ABI uses Windows SDK structure sizes and field offsets, independent of language-specific netsh labels. The app frees API-allocated buffers and closes each WLAN handle after its read.

Run `WiFiLens.exe --self-test PATH_TO_TEST_FOLDER` to repeat offline tests and render the fictional chart. No real network collection occurs in that mode. Demo mode is also separate from real readings.

Original source: MIT, see LICENSE. Microsoft documentation is linked in SOURCES.md; no vendor libraries are redistributed.
