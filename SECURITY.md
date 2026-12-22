# Privacy and reporting

Do not post URIs, QR codes, passwords, subscription URLs, IPs, config files, keys or raw logs in issues. Report security problems privately to the maintainer. Provide version, OS, transport and redacted symptoms.

IP location is opt-in. Depending on platform, lookups contact ipwho.is, ipapi.co or Cloudflare. Latency probes can contact Google, Microsoft and Cloudflare. Speed tests transfer about 12 MB per run. Native endpoint probes can contact the endpoint directly. An HTTP probe has no endpoint authentication. Subscription refresh contacts the provider. GitHub opens only on request.

On Android the optional notification listener checks the package before inspecting notification text and does not upload or store the SMS body. Notification permission itself is broad. Other apps and Android may retain alerts. Revoke access when unused.

Windows saved profiles use DPAPI. Native tunnels may temporarily use plaintext files. Android uses a Keystore key. The Go desktop builds use a file with user-only access and no application-level encryption. Keep the local controller URL private. Exit via Settings. Crashes may leave stale proxy or route settings. No persistent kill switch.
