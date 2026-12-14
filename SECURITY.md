# Security and privacy

## Reporting an issue

[Report a vulnerability privately](https://github.com/EhosanurRahmanRomi/umbra-vpn/security/advisories/new). Give the Windows, OpenVPN and Umbra versions, the impact and minimal reproduction steps with synthetic data. Do not send a real VPN profile, credentials, private keys, personal IP addresses or unredacted logs.

Use [public issues](https://github.com/EhosanurRahmanRomi/umbra-vpn/issues/new/choose) for non-sensitive bugs. No fixed response time or maintenance period is promised.

## Trust boundaries

- The release is unsigned. A published checksum lets you compare the downloaded bytes with the release record. You can also [build locally](docs/engineering.md).
- A VPN operator can observe traffic carried by its network. Use profiles only from operators you trust. Umbra accepts a limited subset of OpenVPN directives and requests full-tunnel routing.
- The profile library is stored at `%LOCALAPPDATA%\UmbraVPN\profiles.bin`. It uses Windows DPAPI under your account. Other software with the same Windows user's privileges can potentially access that data. Original imported files remain where you put them.
- OpenVPN receives a temporary per-user configuration file. A crash can leave a session file behind until the next launch. Keep the app data folder private.
- The optional linked server connector reads an existing provider visit record from the earlier Windows client's settings, contacts the Rewire service and checks access on each linked connection. Existing authorization is required. No user visit record, working VPN profile or key is distributed. Imported profiles can operate independently of that catalogue.
- The public IP check sends a request to ipify only when selected. Provider connections and DNS lookups disclose information to the relevant services. The app requests conventional IPv4 DNS and outside-DNS and IPv6 blocking while connected. Applications with independent DNS or route handling can behave differently.
- **There is no system kill switch.** Ordinary traffic can resume during connection changes and outages. Adapter checks are diagnostic evidence only. The client has not received an independent security audit.

[User guide](docs/guide.md) · [Test coverage](docs/testing.md)
