# Using Umbra

[Download the Windows x64 build](https://github.com/EhosanurRahmanRomi/umbra-vpn/releases/latest) · [Back to the project](../README.md)

## First launch

Install [OpenVPN Community](https://openvpn.net/community/) with the Interactive Service and TAP driver. Umbra needs .NET Framework 4.8 on Windows x64. It uses the installed engine. The separate OpenVPN GUI can stay closed.

Each release includes a SHA-256 checksum. Run the following in the download folder and compare the result with the published value. The executable is unsigned.

```powershell
Get-FileHash .\Umbra.exe -Algorithm SHA256
```

A new library starts empty. Choose **Profiles → Import profile** or drop a file onto the window. Umbra accepts up to 25 imported profiles plus linked provider locations. Importing copies the configuration into the Windows account's encrypted library. Keep your original file safe. Deleting a profile in Umbra removes its library copy.

## Choosing a server

Use **Ctrl + F** to find a location. Star frequently used profiles to access them from Favorites and the tray. Up to eight starred profiles appear in the tray menu. Switching an active connection requires confirmation. Traffic can temporarily use the ordinary network.

**Browse servers** opens the optional [Rewire](https://vpn.rewire.bd/) catalogue. Linked locations depend on an existing authorized setup. Umbra checks the provider's current availability and visit requirements at connection time. It cannot grant access or complete enrollment. If access is unavailable, contact the provider or use an independently authorized profile. The saved list contains location names and IDs. It contains no server keys.

## Connection and DNS settings

- **Connect on launch** starts the selected profile when Umbra opens. It creates no Windows sign-in entry. The command `Umbra.exe --connect-last` requests this for one launch.
- **Retry once** waits five seconds after certain timeouts and lost connections. Certificate or authorization failures do not trigger this extra retry. OpenVPN also has its own transport retries. Both Umbra options start off.
- **Ad blocking** chooses AdGuard filtering DNS. Turning it off restores the previous resolver selection when available. Applications with their own DNS can bypass this filtering.
- **DNS resolver** offers automatic DNS, 14 presets and custom input. Supply one to four resolver addresses including at least one IPv4 address. Only IPv4 addresses are applied. Reconnect to apply pending changes.
- **Minimize to tray** hides the window while keeping the connection active. Closing the window or choosing **Exit Umbra** ends the tunnel. Windows services and the driver remain installed.

## Activity and troubleshooting

The rolling chart covers 60 recent samples. Traffic totals can include tunnel overhead. The app compares Windows routes for two IPv4 destinations and checks the adapter's resolver list. These are partial diagnostics. They cannot prove every app is using the tunnel.

Use **Check public IP** to send an HTTPS request through the selected adapter to [ipify](https://www.ipify.org/). The displayed duration includes request time. Leaving Activity clears the displayed address. **Copy summary** includes version, connection state, route and DNS check status, and duration. It omits addresses, profile names and secrets.

| Symptom | What to check |
| --- | --- |
| OpenVPN is unavailable | Check the Community installation, Interactive Service and TAP driver. |
| Import fails | Use an inline CA, a certificate and unencrypted inline key or inline authentication data. Interactive prompts, external key files, plug-ins and scripts are unsupported. |
| The profile is busy | Disconnect any separate OpenVPN tunnel before starting Umbra. |
| DNS is pending | Reconnect to apply the newly selected resolvers. |
| A server times out | Check connectivity and try another authorized server. The desktop build cannot guarantee service availability. |

## Shortcuts

| Keys | Action |
| --- | --- |
| Ctrl + 1–4 | Overview, Profiles, Activity and Settings |
| Ctrl + F | Find a profile |
| Ctrl + O | Import a profile |
| Esc | Back or dismiss |

[Privacy and security limits](../SECURITY.md) · [Build from source](engineering.md)
