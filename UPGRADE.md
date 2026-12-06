# Upgrade notes — December 2026

This document records how the original FGTIT **BioWebServer** was upgraded in this repository, and why.
For building and using the server, see [README.md](README.md).

The first commit of this repository is the original FGTIT source exactly as distributed (minus IDE
caches, build output and bundled installers), so every change below can be reviewed with
`git diff <first commit> HEAD`.

## Why

The original server works for plain `http://` / `file://` pages, but a modern web application served
over **https** cannot use it: browsers block `ws://` connections from secure pages, and the server has
no `wss://` support. Using it with a current USB reader and a current Windows install also exposed
several bugs. The goals of the upgrade were:

1. Make it usable from https web applications (`wss://` with a certificate browsers trust).
2. Fix the bugs found on the way, without changing the protocol existing pages rely on.
3. Make it buildable from a clean clone and installable on current Windows.

## Summary

| Area | Original | Upgraded |
|---|---|---|
| Secure WebSocket | `ws://` only | `wss://localhost:21188/fps` (TLS 1.2/1.3) in addition to `ws://127.0.0.1:21187/fps` |
| TLS certificate | — | Local root CA (private key discarded) + `localhost` certificate, created by the installer |
| Replies to a newly connected client | Lost during the first few seconds after connecting | Delivered immediately |
| Message size limit | 1 KB (SuperSocket default) — two templates in one `match` exceed it | 1 MB |
| Reader `0483:5720` (shows up as a CD-ROM drive) | Closed on any USB change, never reopened | Recognised by the hot-plug check |
| Startup errors (e.g. port in use) | Ignored silently | Reported in the status window; `ws://` keeps working if `wss://` cannot start |
| Native SDK DLLs | Only in build output folders | In `BioWebServer/Native/`, copied on build |
| Installer runtime | Bundled .NET 4.0 (app targets 4.8) | .NET 4.8 installed before the app; failures stop setup |
| Installer certificate steps | — | `/generatecert` on install, `/removecert` on uninstall |
| Installer file name | `setup.exe` (subject to a Windows DLL-loading shim) | `BioWebServer-Setup.exe` |

The JSON protocol (commands and messages) is unchanged.

## Changes in detail

### 1. Reply delivery (`Form1.cs`)

`SendNetMessage` looked up the client with `GetAllSessions()`. In SuperSocket 1.6 that returns a
snapshot refreshed every few seconds, so a client that connected and sent a command straight away was
not in it and never received the reply. It now uses `GetSessionByID()`, which reads the live session
table.

### 2. Server configuration (`Form1.cs`)

- Still configured in code on `127.0.0.1:21187`, now with `MaxRequestLength` 1 MB (base64 templates
  exceed the 1 KB default when sent together) and 64 KB buffers.
- `StartWebSocketServer()` reports setup/start failures (e.g. port already in use) in the status window
  instead of throwing; null checks where the server is used.

### 3. Reader detection (`Form1.cs`)

The `BR_Micro` "FGTIT usb module" (`USB\VID_0483&PID_5720`) enumerates as a USB mass-storage CD-ROM.
The USB hot-plug check (`timer3_Tick`) only knew four older VID/PIDs, so any USB change event closed
this reader and never reopened it. `0483:5720` was added.

While testing, the reader could not be opened at all; the cause was **Windows Defender blocking
access** to it, not the code or the SDK. Allowing it in Defender fixed it (see README → Troubleshooting).

### 4. Secure WebSocket (`TlsForwarder.cs`)

SuperSocket 1.6 cannot serve modern TLS: its only TLS-enabling settings (`Tls`, `Ssl3`, `Default`)
limit the handshake to TLS 1.0, which current browsers refuse, and `Tls12` makes it silently fall back
to plain TCP. Instead, `TlsForwarder` listens on `127.0.0.1:21188`, performs the TLS handshake with
`SslStream` (TLS 1.2 and 1.3, 10 s handshake timeout) and relays the decrypted stream to the plain
`ws://` listener. The WebSocket and fingerprint code is untouched; `ws://` keeps working.

### 5. TLS certificate (`CertificateManager.cs`, new)

- A one-off root CA (`CN=BioWebServer Local Root`, CA, path length 0) signs a server certificate
  (`CN=localhost, O=BioWebServer`; SAN `localhost`, `127.0.0.1`, `::1`; server-auth EKU; not a CA;
  5 years). The root's private key is discarded, so the trusted root cannot sign anything else.
- Stored in `%ProgramData%\BioWebServer\Certificates` (PFX readable by Users because the app runs
  unelevated, modifiable only by SYSTEM/Administrators); falls back to
  `%LOCALAPPDATA%\BioWebServer\Certificates` when the app runs without the installer.
- Root installed into LocalMachine\Root when elevated, otherwise CurrentUser\Root (Windows asks the
  user to confirm). Renewed automatically when less than 30 days of validity remain.

### 6. Command-line switches (`Program.cs`)

`/generatecert` and `/removecert` create/trust and remove the certificate. They run before the
single-instance check (so they work while the server is running, e.g. during upgrade/uninstall),
return exit codes (0/1) and print to the console when started from one.

### 7. Build (`BioWebServer.csproj`)

- The FGTIT native SDK (`fpengine.dll`, `fpcore32.dll`, `fpspeed32.dll`, `nbis32.dll`, `winusb.dll`)
  is kept in `BioWebServer/Native/` and copied next to the executable on build, so a clean clone builds
  and runs. Build the **x86** configuration — the SDK is 32-bit.

### 8. Installer (`setup.iss`, `tools/Get-DotNet48.ps1`)

- Bundles the .NET Framework 4.8 offline installer in place of the .NET 4.0 one. It is not stored in
  git (GitHub's 100 MB file limit); `tools/Get-DotNet48.ps1` downloads it from Microsoft and verifies
  its SHA-256 and signature.
- Detection uses the registry `Release` value ≥ 528040 (4.8); the old check accepted any 4.x.
- .NET is installed in `PrepareToInstall`, before any file is copied: progress UI in normal installs,
  silent with `/VERYSILENT`; exit codes 3010/1641 request a reboot at the end; other failures stop setup.
- Runs `BioWebServer.exe /generatecert` after copying files and `/removecert` on uninstall.
- Adds the installed `BioWebServer.exe` to Windows Defender's **Controlled folder access** allowed apps
  (`Add-MpPreference`, 64-bit PowerShell) and removes it on uninstall. With that protection on, Defender
  blocks the SDK's raw access to the reader (a CD-ROM device) as "Protected memory access blocked".
  Only that executable path is allowed; failures (no Defender, policy-managed) are logged, not fatal.
  When the device cannot be opened, the log now also points to this cause.
- **Restart** starts the new instance through the shell (`UseShellExecute = true`). Started with
  `UseShellExecute = false` it inherited the old instance's listening sockets, so after a restart the ports
  stayed bound but unanswered and the new instance reported "port in use" (both shown as closed).
- New `status` command (reply `workmsg` 11, `retmsg` 1 ready / 2 connected but not open / 0 not
  connected), so a page can show the reader state before starting an operation. It answers only the
  asking page and does not redirect enrol/capture results. `opendevice` now reopens the reader on the UI
  thread, as the Device menu does.
- No longer installs `BioWebServer.pdb` and the Visual Studio hosting files (`BioWebServer.vshost.*`),
  and removes copies left by earlier installers (`[InstallDelete]`).
- Compiles without warnings on Inno Setup 6.7: `{pf}` → `{commonpf32}` (same folder, the app is 32-bit);
  removed the desktop-icon task, which could never be shown on supported Windows versions; removed the
  `CasPol.exe` steps (Code Access Security policy is not used by .NET 4+); removed an unused variable.
- Output renamed from `setup.exe` to `BioWebServer-Setup.exe`: Windows applies a compatibility shim to
  executables named `setup.exe` that loads DLLs (e.g. `version.dll`) from the installer's folder, which
  could be hijacked by a DLL placed next to the downloaded installer.

### 9. Test page (`Test/test.html`)

Uses `wss://localhost:21188/fps` when the page is served over https (or with `?wss=1`), otherwise
`ws://127.0.0.1:21187/fps`.

### 10. Branding hooks (`BrandingInfo.cs`, `branding.iss`)

Company/product/copyright, the footer text, the tray/window icon (`Res/main.ico`, now embedded and
loaded at startup) and the installer's name/publisher/URL/folder were moved into a few small files, so
a customised edition can replace them without editing shared code (README → Custom editions). The
defaults keep the original FGTIT values; the exe now also carries them in its version info.

### 11. Origin allow-list (`OriginPolicy.cs`, new)

Any web page open in the browser could connect to the local server and start a capture. Connections
are now checked against an allow-list of page origins (built-in in `BrandingInfo.cs`, overridable in
`BioWebServer.exe.config`); refused ones are closed with code 1008 and their messages ignored. The
default `"*"` keeps the original behaviour. See README → Restricting which web pages can connect.
Tested over ws and wss: listed origins (case-insensitive host, port wildcard) accepted; other hosts,
other scheme or port, look-alike domains and `null` refused; no-Origin clients accepted.
### 12. Bilingual UI, status window and installer language (`Localization.cs`, `Form1.Ui.cs`, `setup.iss`)

- **App:** all status-window text, menus and log messages in Portuguese and English (`L.T(key)`);
  Language menu; language chosen from the user's choice, the installer's choice (registry), or Windows.
- **Status window:** status lights for the reader (connected/ready, plugged in, absent) and the ws/wss
  ports; Open web app (if configured), Restart and Hide buttons; tray right-click menu with Show window,
  Open web app, Restart and Exit; tooltip with the current state. **Hide** (and the window's close box)
  only hides the window, so web applications can keep using the reader; the first time in a session a
  tray notification says to use the icon's menu to exit. Exit (tray menu, File menu) asks for
  confirmation. (Until version 1.1 the button was Exit, which stopped the server.)
- **Log:** every line timestamped (`yyyy-MM-dd HH:mm:ss`); the original appended `\n`, which a Windows
  TextBox does not treat as a line break, so all messages ran together. The log is no longer cleared
  when the reader is reopened, and is capped at about 200 KB.
- **Restart:** `BioWebServer.exe /restart` waits up to 20 s for the running instance to exit instead of
  quitting immediately.
- **Installer:** English and Portuguese; the welcome page (now shown) has clickable flags. Inno Setup
  cannot switch language in a running wizard, so choosing the other flag starts setup again with
  `/LANG=` (through `cmd /c start`, because Windows refused a direct start of its own executable from
  the running setup with "Access is denied") and closes the current one. The choice is stored in
  `HKLM\SOFTWARE\FGTIT\BioWebServer\Language` for the app. `setup.iss` is now UTF-8 with BOM (the
  Chinese comments were translated). The extra uninstall confirmation was removed (Inno Setup already
  asks).

### 13. Reader recovery after sleep, idle and USB resets (`Form1.Reader.cs`, new; `Form1.cs`)

Symptom: after sleep or an idle period the reader stopped answering (no reply to `capture`) until the
USB cable was unplugged and plugged in again. The reader was opened once at startup, and after a
device change it was reopened only when `IsOpen` was false; a reset quicker than the 2 s check left
an invalid handle with `IsOpen` still true, and nothing ever answered the page.

- Every USB change reopens the reader if it is present (ignoring the changes in the 2 s after its own
  reopen, so it cannot loop); `WM_POWERBROADCAST` resume does the same. These wait for a running
  operation to end.
- `enrol`/`capture` run on the UI thread: reopen first if the reader is closed or idle for
  `ReaderIdleReopenMinutes` (10); if it still cannot be opened, reply `workmsg` 1 at once.
- Watchdog: no SDK message for `ReaderWatchdogSeconds` (15) during an operation → reopen and reply
  `workmsg` 8. `opendevice` and Device → Reopen end a waiting operation.
- `ReOpenDevice` sets `IsOpen = false` until open and link succeed, and logs the reason.
- README: *Reader recovery*, with the USB power-saving settings for IT.
## Verification performed

All tests used the x86 Release build, run unelevated, on Windows 11 with a `0483:5720` reader connected.

| Test | Result |
|---|---|
| Server starts; status window shows ws + wss listening and "Fingerprint Device Ready!"; tray icon present | ✔ |
| `ws://127.0.0.1:21187/fps`: `match` → reply `workmsg 9` | ✔ |
| 2.7 KB message accepted (above the old 1 KB limit) | ✔ |
| `capture` → `workmsg 2` (place finger) → `workmsg 8` after 10 s with no finger | ✔ (ws and wss) |
| `wss://localhost:21188` and `wss://127.0.0.1:21188` with strict certificate validation against the Windows store | ✔ trusted |
| TLS 1.2 and 1.3 negotiated; TLS 1.0 refused | ✔ |
| `/generatecert` (elevated): exit 0, files + ACL created, root in LocalMachine\Root without private key | ✔ |
| Clean build copies the SDK DLLs from `Native/` | ✔ |
| Installer compiles with Inno Setup 6.7.3 (`BioWebServer-Setup.exe`, ~120 MB) | ✔ |
| `BioWebServer-Setup.exe` over an existing 2017 installation: files replaced, uninstall entry created, existing valid certificate kept, .NET 4.8 step skipped (already present) | ✔ |
| Installed server: ws + wss listening, reader ready, `capture`/`match` over ws and wss | ✔ |
| Fingerprint capture with a real finger from the test page, and tray icon | ✔ (manual test) |

**Not yet verified:** installing on a machine without .NET 4.8 (the bundled .NET install path), a fresh
install where the certificate is created by setup, and uninstall removing the certificate.

## Upgrading an existing installation

1. Exit the running server (**File → Exit** in the status window). Only one copy can run at a time:
   if an old copy is still running, the new one started by setup exits immediately.
2. Run `BioWebServer-Setup.exe` as administrator. It installs over `C:\Program Files (x86)\FGTIT\`,
   installs .NET 4.8 if needed and creates/trusts the certificate.
3. Reboot if setup asks (only when .NET 4.8 was installed and needs it).
4. Start the server and confirm the status window shows both listeners and "Fingerprint Device Ready!".
5. Point web pages served over https at `wss://localhost:21188/fps`.

Rollback: run `BioWebServer.exe /removecert` as administrator, uninstall, then reinstall the previous
version.

## Open items

- **Security:** keep per-client state instead of
  replying to the last sender and sharing match buffers; serialise SDK calls across threads.
