# What was tested

## Umbra 1.1.1

The Windows x64 application and its test host compiled locally. **69 checks passed** against isolated preferences and a 34-location sample catalogue. The [Windows workflow](../.github/workflows/windows.yml) builds the application and runs the [same checks](../src/Checks.cs) on pushes and pull requests.

| Area | Coverage |
| --- | --- |
| Navigation and motion | WPF control handlers, rendered screens, differing animation frames, frozen logo, motion toggle |
| Profiles | Empty first launch, import, encrypted round trip, duplicate rejection, favorites, search, filters, rename and removal |
| Locations | Search, select and persist each sample location. Keep the 34 references alongside imported profiles. Preserve removals across restart. |
| Connection behavior | Retry classification, connect-on-launch preference, pending DNS, cancel or confirm reconnect, access checks before profile retrieval |
| DNS | Automatic mode, 14 presets, custom IPv4 addresses, twelve invalid lists, restoration after toggling ad blocking |
| Diagnostics | Two 60-sample traces, removal of sensitive fields from summaries, clearing the displayed address |
| Profile validation | Seven unsafe or malformed input cases, legacy cipher conversion, temporary profile check |

The fixture supplies synthetic traffic, a documentation-only public address and a sample adapter result. Screenshots in this repository come from that fixture. CI makes no VPN connection and requires no credentials. It does not verify live routes or server availability.

## Earlier Windows integration tests

Version 1.1.0 was tested with OpenVPN Community 2.7.10 on Windows x64. A live connection set both IPv4 half-default routes and the selected DNS resolvers. An HTTPS check used the TAP address. Closing the window stopped the tunnel and removed the temporary profile. Reopening the app and reconnecting restored both routes. A separate loopback test used disposable certificates and null devices to check profile import and TLS initialization.

Server switching experienced timeouts during earlier testing. No claim is made that every listed endpoint will connect. The checks do not cover a physical network outage, an extended stability trial, every possible profile format, an independent security audit or end-to-end IPv6. There is no system kill switch or per-app split tunneling.

[Project](../README.md) · [Build notes](engineering.md) · [Security](../SECURITY.md)
