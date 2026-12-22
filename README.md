![A2Box flight](docs/route.svg)

# A2Box · 12 Preview

**[Alireza ↗](https://github.com/a47555291-collab)** · [راهنمای فارسی](README.fa.md) · [Build](BUILD.md) · [Privacy](SECURITY.md)

A bilingual proxy and VPN client. Import a server, check whether it can carry a request, then compare latency, jitter and transfer rates before switching profiles.

<p align="center"><img src="docs/Preview12Home.png" width="31%" alt="Home"> <img src="docs/Preview12Configs.png" width="31%" alt="Profiles"> <img src="docs/Preview12Speed.png" width="31%" alt="Speed test"></p>

*Windows renders with sample addresses. The route is an illustration between approximate endpoints. It does not trace intermediate hops.*

## 📦 Choose your build

| Platform | File in Releases | Scope |
|---|---|---|
| Windows x64 | A2Box-12-Setup.exe | Native desktop UI, install or update, Xray, sing-box TUN, WireGuard and AmneziaWG vendor installers |
| Android 8+ | A2Box-12-Android.apk | ARM64 and x86-64, VPN service, Xray, WireGuard, AmneziaWG |
| Linux | A2Box-12-linux-amd64.tar.gz or arm64 | Native Go launcher and Xray, local browser interface |
| macOS | A2Box-12-macos-arm64.tar.gz or amd64 | Apple Silicon or Intel app bundle with the same local desktop interface |

Windows and macOS packages do not have a publisher signature. macOS is not notarized and Gatekeeper may block it. Android is signed. Check SHA256SUMS.txt before installing. No server credentials are included. Only import profiles you trust.

### 🔌 Connect

1. On Windows, disconnect and exit an older installed copy from the tray. Run Setup and choose Update if detected. Smart Connect is optional.
2. Open the stacked layers tab. Use **+** to import an Xray link or HTTPS subscription. Select the waveform to test a profile. The central power control starts or stops the connection.
3. With Xray TUN off, Windows sets the current user's proxy for compatible applications. Android offers a local HTTP listener only. TUN needs OS permission. WireGuard profiles follow their own routes.
4. In Speed Test, use the layers button while disconnected to test a single Xray link without saving it. Windows reads the clipboard. Android and the local desktop interface accept pasted text. The gauge button tests the current route, which may be direct.
5. To enable IP lookups, use the globe or refresh control. Settings include IP masking and reduced motion. IP masking only changes display.

### 🛰️ What the numbers mean

A successful Xray probe requires an HTTP or HTTPS response via the proxy. The preferred destination is tried first. Fallbacks include Google, Microsoft and Cloudflare. A bare TCP connection never counts as success. HTTP is unauthenticated. A timeout does not prove a server is offline. Native WireGuard checks on Windows and Android measure endpoint reachability only.

The Cloudflare speed test discards a warm-up request, takes five small samples, then three 3 MB downloads and three 1 MB uploads. The headline rates are medians. Jitter is the mean absolute difference between adjacent latency samples. Allow about 12 MB plus overhead per run. These are single-stream application measurements. Server load, routing and connection overhead affect results.

<p align="center"><img src="docs/Preview12Usage.png" width="37%" alt="Usage"> <img src="docs/Preview12Settings.png" width="37%" alt="Settings"></p>

### 🖥️ Linux and macOS preview

Extract the matching tar.gz. On Linux run `./A2Box/A2Box` from the extraction directory. On Mac open A2Box.app. The launcher uses your default browser on a random loopback URL. Keep that URL private. **Settings → Exit** stops the launcher. Closing a browser tab alone leaves it running.

- Local HTTP **127.0.0.1:10808**, SOCKS **127.0.0.1:10809**. Optional system proxy integration targets GNOME and macOS when existing proxies are off. Check settings after any crash.
- TUN is experimental and needs OS networking permissions for Xray. No elevation helper is included. Do not run the browser UI as root. DNS and IPv6 coverage may vary.
- Standard WireGuard client configs use Xray's WireGuard outbound. No native AWG, mobile QR scanner, app selection or SMS filtering here. Browser permissions may restrict clipboard access. Profiles are stored in a user-only file, unencrypted.
- Cross-compiled on Windows. Native OS launch, routing, proxy restoration and tunnel behavior need device testing. No persistent kill switch.

### 📱 Android notification filter

Off by default. Settings can request Android notification access. A local keyword filter dismisses matching alerts from the default SMS app independently of the VPN. It does not block delivery or delete SMS. Notification access is broad. False matches, visible previews and missed ads are possible. Revoke access in Android Settings when no longer needed.

See [third-party components](THIRD_PARTY.md) and [release notes](CHANGELOG.md).
