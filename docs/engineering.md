# Engineering notes

## Connection lifecycle

1. [Controller.cs](../src/Controller.cs) owns one session and cancellation token. It checks for another OpenVPN process before connecting.
2. [Library.cs](../src/Library.cs) loads an imported profile or a saved location reference. For linked locations, [Connector.cs](../src/Connector.cs) checks availability and existing authorization before requesting a fresh provider profile.
3. [Policy.cs](../src/Policy.cs) constructs a restricted client configuration. It translates legacy cipher lists, rejects unsupported directives and applies the chosen DNS settings.
4. [Tunnel.cs](../src/Tunnel.cs) sends a startup request to the [Windows Interactive Service](https://github.com/OpenVPN/openvpn/blob/v2.7.10/doc/interactive-service-notes.rst). A password-protected loopback [management connection](https://github.com/OpenVPN/openvpn/blob/v2.7.10/doc/management-notes.txt) provides state changes and byte counts. A temporary profile is removed after startup authentication or on failure.
5. [ServiceSession.cs](../src/ServiceSession.cs) acquires a session-scoped Interactive Service lease after profile validation. Windows elevates a helper, which owns the service if it started it. The desktop requests shutdown after the tunnel exits, and the helper also observes the desktop process exit.
6. The dashboard shows session events and [Activity.cs](../src/Activity.cs) samples counters and checks local route and DNS state. Window close cancels the session and waits for cleanup.

## Drawing the accretion disk

The build includes the precomputed disk texture. [Astronomy.cs](../src/Astronomy.cs) generates it with a tilted disk, layered noise, a bright inner rim and a star field. [Orbit.cs](../src/Orbit.cs) draws moving particles on inclined orbits and hides the far side behind the central shadow. This is an artistic visualization.

![Disconnected overview showing the power button inside the disk](images/home.png)

To regenerate the texture and icon, run `.\src\Build.ps1 -Art` on Windows. A normal build uses the tracked assets. The runtime reuses frozen WPF drawing resources and a cached logo. Animation timers slow on secondary pages and in unfocused windows.

## Working on the project

Use Windows x64 with .NET Framework 4.8. Visual Studio and NuGet are optional. OpenVPN is needed for live connections. The check build uses an isolated UI fixture and does not need a working VPN.

```powershell
.\src\Build.ps1
.\src\Build.ps1 -Check
.\src\Checks.exe
```

Only the release executable should be distributed. The test build writes sample images under a unique directory in `src/fixture`. Avoid committing these directories. To update the gallery, inspect the synthetic screenshots first and copy only the intended PNGs into `docs/images`.

[Testing](testing.md) · [Security](../SECURITY.md) · [Project](../README.md)
