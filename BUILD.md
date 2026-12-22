# Build and release

Use a clean workspace. These PowerShell 7 recipes run from the repository root on Windows. Output goes to dist. Use Node.js 20+ for the JS tools. The app sources are here. Third-party engines are distributed as binaries and have separate upstream repositories.

## Windows

Extract A2Box-Dependencies.zip from Build or the matching release into this directory. Confirm cores/xray.exe and cores/zxing.dll exist. Install the x64 .NET 8 SDK and Windows .NET Framework 4.x compiler. Run `./build-windows.ps1`. The script unpacks the Twemoji assets, publishes a self-contained WPF client, builds the uninstaller and embeds the payload in Setup. Verification reads the payload and should return 0. Sign with your own publisher identity before public distribution.

## Android

Use JDK 17 with JAVA_HOME set. Extract the same dependencies archive. Install Android SDK Platform 35 and build tools. Place android.jar, aapt2.exe, r8.jar (including D8) and apksig.jar in mobile. Use your own PKCS12 signing identity at mobile/release.p12, alias box, with matching key and store passwords. Supply BOXKEY only in the local environment, then run `./build-android.ps1`. Never commit the key. Another identity cannot update an existing APK signed by someone else.

## macOS and Linux

Use Go 1.27.5, Node.js and tar on PATH. Run `./build-unix.ps1`. The script prepares shared browser assets, downloads Xray 26.11.9 for each target, verifies SHA-256 using assets12.json, cross-compiles the native launchers and builds tar.gz archives with executable modes. Code signing, notarization and target-device testing remain release tasks.

## Checks

- In mobile, run `node motion11.cjs` for simulated views, profile parsing, location and chart checks. Its example config uses a reserved test domain.
- Run `node desktop12/prepare.cjs` before Go tests. Set BOX_ROOT to the absolute directory of a host-compatible Xray binary. Run `go test -v desktop12/main.go desktop12/proxy.go desktop12/relay_test.go` for local relay and dead upstream checks.
- For distribution attach binaries, dependencies and checksums as release assets. Review upstream redistribution terms. No private key or GitHub token is provided.
- Optional local release viewer from this directory: `node server/releases.cjs ../Releases`. It listens on 127.0.0.1:8173 and exposes only package names and checksums. It is not a VPN server. No public deployment is required.
