<div align="center">
  <img src="src/mark.png" width="82" alt="">
  <h1>Umbra VPN</h1>
  <p>A Windows desktop client for your OpenVPN profiles, with live traffic charts and route checks.</p>
  <p>
    <a href="https://github.com/EhosanurRahmanRomi/umbra-vpn/releases/latest"><strong>Download for Windows x64</strong></a> &nbsp; · &nbsp;
    <a href="docs/guide.md">User guide</a> &nbsp; · &nbsp;
    <a href="docs/engineering.md">How it works</a> &nbsp; · &nbsp;
    <a href="docs/testing.md">Test results</a>
  </p>
  <a href="https://github.com/EhosanurRahmanRomi/umbra-vpn/actions/workflows/windows.yml"><img src="https://github.com/EhosanurRahmanRomi/umbra-vpn/actions/workflows/windows.yml/badge.svg?branch=main" alt="Windows build and checks"></a>
</div>

![Umbra dashboard with a glowing accretion disk, sample session, DNS provider and transfer rates](docs/images/connected.png)

*Screenshots come from the WPF test host with sample data. Bring a trusted OpenVPN profile or use an existing authorized provider connection. Umbra supplies no VPN service or credentials.*

## Start a connection

1. Install [OpenVPN Community for Windows](https://openvpn.net/community/) with the Interactive Service and TAP driver. Umbra runs on Windows x64 with .NET Framework 4.8. Approve the Windows administrator prompt to start the Interactive Service on demand. Umbra switches a disabled Interactive Service to Manual if necessary.
2. Download the [latest release](https://github.com/EhosanurRahmanRomi/umbra-vpn/releases/latest), compare its SHA-256 checksum and open **Umbra.exe** as your normal user. The executable is unsigned.
3. Drop a self-contained `.ovpn` file into the window or press **Ctrl + O**. Select the profile and use the center power button.
4. Open **Activity** to check which adapter Windows uses for two IPv4 destinations and which DNS servers are active.

**Closing the window disconnects the tunnel and stops the Interactive Service when Umbra started it.** Minimize to keep it running. Umbra has no system kill switch or per-app routing. Network traffic can resume outside the VPN when a connection drops or changes.

## Inside the app

| Profiles | Activity |
| --- | --- |
| [![Saved profiles and favorites](docs/images/all-servers.png)](docs/images/all-servers.png) | [![Download and upload traces with route and DNS checks](docs/images/activity.png)](docs/images/activity.png) |
| Search, star a profile, switch locations and reopen favorites from the tray. | Follow 60 traffic samples, compare DNS settings and optionally request a public IP check. |
| **Settings** | **DNS resolver** |
| [![Connection and display preferences](docs/images/settings.png)](docs/images/settings.png) | [![Resolver list with automatic mode and custom input](docs/images/dns.png)](docs/images/dns.png) |
| Control launch behavior, one retry, animation, tray behavior and ad filtering. | Pick from 14 presets, enter IPv4 addresses or accept the server's DNS. |

## Design decisions

- **One window.** Umbra starts the installed OpenVPN engine through the Interactive Service. Its temporary helper exits after the session ends.
- **Profiles stay local.** Windows DPAPI protects the saved library under your current Windows account. A temporary session file is removed during startup. Read the [data and trust boundaries](SECURITY.md) before importing profiles.
- **Diagnostics are explicit.** Route and DNS checks use Windows APIs. Only the public IP button contacts ipify. A copied summary leaves out addresses, profile names and keys.
- **The sky is generated in C#.** [Astronomy.cs](src/Astronomy.cs) renders the disk texture. [Orbit.cs](src/Orbit.cs) draws the stars and light trails. Animation slows when the window loses focus and pauses when minimized.

## Build and test

Use PowerShell from the repository root on Windows x64. The build calls the .NET Framework compiler directly and requires no NuGet packages.

```powershell
.\src\Build.ps1
.\src\Build.ps1 -Check
.\src\Checks.exe
```

The test suite runs offline with a sample catalogue and isolated preferences. It covers profile persistence, rejected settings, authorization requirements, the chart and rendered screens. [See the test boundaries](docs/testing.md) for the separate Windows tunnel tests.

[Build notes](docs/engineering.md) · [Change history](CHANGELOG.md) · [Report a bug](https://github.com/EhosanurRahmanRomi/umbra-vpn/issues/new/choose) · [Security reporting](SECURITY.md)

Maintained by [Ehosanur Rahman Romi](https://github.com/EhosanurRahmanRomi). This independent client uses [OpenVPN Community](https://github.com/OpenVPN/openvpn). The optional Rewire connector depends on that provider's availability and authorization rules.
