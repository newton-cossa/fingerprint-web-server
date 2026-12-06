# Fingerprint Web Server (BioWebServer)

A Windows tray application that lets a web page use a USB fingerprint reader. It runs a local
WebSocket server that the browser talks to, and drives the reader through the FGTIT fingerprint SDK.

## About this repository

**BioWebServer was created by [FGTIT](http://www.fgtit.com)** (© FGTIT 2009–2016) and distributed with
their USB fingerprint readers. This repository is an **unofficial, upgraded version** of that program.
It is not affiliated with or endorsed by FGTIT.

The first commit is FGTIT's original source exactly as distributed; everything after it is the
upgrade, so the original work and the changes stay clearly separated (`git log`, `git diff`).

**Why it was upgraded:** the original only speaks plain `ws://`, which browsers block from pages served
over https, so it could not be used from a modern web application. Making it work also turned up
several bugs: replies lost for newly connected clients, a 1 KB message limit, a newer reader model being
disconnected on every USB event, and an installer shipping .NET 4.0 for an app that needs 4.8.
The upgrade adds `wss://` with a locally trusted certificate, fixes those bugs and modernises the
build and installer, while keeping the original JSON protocol unchanged.
Details: [UPGRADE.md](UPGRADE.md).

```
Browser (JavaScript)
   │  ws://127.0.0.1:21187/fps     (plain)
   │  wss://localhost:21188/fps    (TLS — use from https:// pages)
   ▼
BioWebServer.exe  (WinForms tray app, .NET Framework 4.8, x86)
   │  SuperWebSocket 0.10 / SuperSocket 1.6  +  TlsForwarder (TLS 1.2/1.3)
   ▼
fpengine.dll / fpcore32.dll / fpspeed32.dll / nbis32.dll  (FGTIT SDK, 32-bit native)
   ▼
USB fingerprint reader
```

---

## Requirements

| | |
|---|---|
| OS | Windows 10 / 11 (x86 or x64) |
| Runtime | .NET Framework 4.8 (bundled in the installer; already present on Windows 10 1903+ and Windows 11) |
| Reader | FGTIT USB reader. Recognised USB IDs: `2009:7638`, `2109:7638`, `2109:7368`, `0453:9005`, `0483:5720` (BR_Micro "FGTIT usb module", shows up as a CD-ROM drive) |
| Build | Visual Studio 2017+ (MSBuild) with .NET Framework 4.8 targeting pack; Inno Setup 6 for the installer |

---

## Repository layout

| Path | Contents |
|---|---|
| `BioWebServer/` | C# project (`BioWebServer.csproj`) |
| `BioWebServer/Form1.cs` | WebSocket server, command handling, device polling, auto-run, USB hot-plug |
| `BioWebServer/TlsForwarder.cs` | TLS 1.2/1.3 front end for `wss://`, relays to the `ws://` listener |
| `BioWebServer/CertificateManager.cs` | Creates/installs/removes the local TLS certificate |
| `BioWebServer/fpengine.cs` | P/Invoke declarations for the FGTIT SDK |
| `BioWebServer/usbdevice.cs` | WMI lookup of USB readers by VID/PID |
| `BioWebServer/Program.cs` | Entry point, `/generatecert` and `/removecert` switches |
| `BioWebServer/Reference/` | Managed dependencies (SuperSocket, SuperWebSocket, log4net, …) |
| `BioWebServer/Native/` | FGTIT fingerprint SDK (32-bit native DLLs), copied next to the exe on build |
| `Test/test.html` | Browser test page |
| `setup.iss` | Inno Setup installer script |
| `tools/Get-DotNet48.ps1` | Downloads and verifies the .NET Framework 4.8 offline installer bundled into setup |
| `LICENSE`, `THIRD-PARTY-NOTICES.md` | Licensing (see [License](#license)) |

---

## Building

Always build the **x86** configuration — the SDK DLLs are 32-bit and will not load in a 64-bit process
(the `AnyCPU` configuration does not work).

### 1. Application

From Visual Studio: open `BioWebServer.sln`, select **Release | x86**, Build.

From the command line (PowerShell):

```powershell
$msbuild = & "${env:ProgramFiles(x86)}\Microsoft Visual Studio\Installer\vswhere.exe" `
    -latest -requires Microsoft.Component.MSBuild -find "MSBuild\**\Bin\MSBuild.exe" | Select-Object -First 1
& $msbuild BioWebServer\BioWebServer.csproj /p:Configuration=Release /p:Platform=x86 /v:minimal
```

Output: `BioWebServer\bin\x86\Release\`. The native SDK DLLs from `BioWebServer\Native\` are copied
there automatically.

> If the build fails with *"MSB3821: Couldn't process file … due to its being in the Internet or
> Restricted zone"*, the source files still carry the mark of the web from the zip they came from.
> Unblock them: `Get-ChildItem BioWebServer -Recurse | Unblock-File`.

### 2. Installer

Install Inno Setup 6 once (`winget install JRSoftware.InnoSetup`), then from the repository root:

```powershell
.\tools\Get-DotNet48.ps1     # once: downloads ndp48-x86-x64-allos-enu.exe (~116 MB) and verifies it
& "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe" setup.iss
```

(If Inno Setup was installed for all users, ISCC is in `C:\Program Files (x86)\Inno Setup 6\`.)

Output: `BioWebServer-Setup.exe` in the repository root (~120 MB, most of it the .NET 4.8 installer).
Build the application (step 1) first — the installer packages `BioWebServer\bin\x86\Release\`.

---

## Installing

Run `BioWebServer-Setup.exe` as administrator. It:

1. Installs .NET Framework 4.8 if it is missing (asks for a reboot at the end if .NET needs one).
2. Copies the application to `C:\Program Files (x86)\FGTIT\`.
3. Runs `BioWebServer.exe /generatecert` to create the local TLS certificate and trust it machine-wide.
4. Optionally starts the server and opens the test page.

Silent install: `BioWebServer-Setup.exe /VERYSILENT /SUPPRESSMSGBOXES /NORESTART`

On first start the application adds itself to `HKCU\Software\Microsoft\Windows\CurrentVersion\Run`
(toggle with **File → Auto Run** in the status window).

Uninstalling (Apps & features, or `unins000.exe` in the install folder) also removes the certificate.

---

## Running

`BioWebServer.exe` starts minimised to the system tray. Left-click the icon to show/hide the status
window; right-click it for **Show window / Open web app / Restart / Exit**. The tray tooltip shows the
reader and port state. Only one instance can run at a time. The server keeps running while the window
is hidden; to stop it use **Exit** in the tray menu or **File → Exit**.

The status window shows:

- **Status lights:** reader (green = connected and ready, amber = plugged in but not opened, red = not
  connected), `ws` port 21187 and `wss` port 21188 (green = open, red = closed). Updated every second.
- **Buttons:** **Open web app** (only when the edition sets `Branding.WebAppUrl`), **Restart** (starts a
  new instance that takes over once this one has released the ports and the reader) and **Hide** (hides
  the window to the tray; the server keeps running with the reader and ports open). The first time
  the window is hidden in a session, a tray notification says where to find Exit.
- **Log:** one line per event with date and time, e.g.

```
2026-12-06 16:45:05  WebSocket listening on ws://127.0.0.1:21187/fps
2026-12-06 16:45:06  Secure WebSocket listening on wss://localhost:21188/fps
2026-12-06 16:45:08  Fingerprint device ready.
2026-12-06 16:45:08  Fingerprint server ready.
```

Menus: **File → Start with Windows / Exit**, **Device → Reopen / Close device**, **Language →
Português / English**. Closing the window only hides it, like **Hide**. **Exit** (tray menu or File
menu) asks for confirmation.

**Language:** Portuguese or English. The app uses, in order, the language picked in its Language menu
(remembered per user), the language chosen in the installer, then the Windows display language.

Both endpoints listen on the loopback interface only — they are not reachable from other machines.

### Command-line switches (run as administrator)

| Switch | Effect |
|---|---|
| `/generatecert` | Create the TLS certificate (if missing or expiring) and add its root to *Trusted Root Certification Authorities* (LocalMachine). Exit code 0 = OK, 1 = error. |
| `/removecert` | Remove the root from the trust stores and delete the certificate files. |

These work even while the server is running.

---

## Using it from a web page

```javascript
// https:// pages must use wss:// (browsers block ws:// from secure pages)
const url = location.protocol === "https:" ? "wss://localhost:21188/fps"
                                           : "ws://127.0.0.1:21187/fps";
const ws = new WebSocket(url);

ws.onmessage = (e) => {
  const m = JSON.parse(e.data);   // { workmsg, retmsg, data1, data2, image }
  switch (m.workmsg) {
    case 2: console.log("Place finger"); break;
    case 3: console.log("Lift finger"); break;
    case 7: img.src = "data:image/png;base64," + m.image; break;
    case 5: if (m.retmsg === 1) saveTemplate(m.data1, m.data2); break;   // capture done
    case 6: if (m.retmsg === 1) saveTemplate(m.data1, m.data2); break;   // enrol done
    case 9: console.log("Match score", m.retmsg); break;
    case 8: console.log("Timed out"); break;
  }
};

ws.onopen = () => ws.send(JSON.stringify({ cmd: "capture", data1: "", data2: "" }));
```

`Test/test.html` is a complete example. Open it from a file for `ws://`; add `?wss=1` to the URL to
test `wss://`.

### Commands (client → server)

Send JSON `{"cmd": "...", "data1": "...", "data2": "..."}`. Responses go to the client that sent the
most recent command.

| `cmd` | Purpose | `data1` / `data2` |
|---|---|---|
| `enrol` | Enrol a template (finger placed several times) | — |
| `capture` | Capture one template | — |
| `setdata` | Load template(s) into the match buffers | base64 templates; a field is used only if longer than 100 characters |
| `match` | Match buffer 1 against buffer 2 (optionally setting them first, as `setdata`) | as `setdata` |
| `wsqimage` | Return the last captured image as WSQ | — |
| `opendevice` | Close and reopen the reader | — |
| `status` | Ask for the reader state (answered with `workmsg` 11 to this page only; safe to poll, e.g. every few seconds, also during an enrol/capture) | — |

The bare strings `enrol` and `capture` are also accepted.

### Messages (server → client)

JSON `{"workmsg": n, "retmsg": n, "data1": "...", "data2": "...", "image": "..."}`. Unused fields are
the string `"null"`.

| `workmsg` | Meaning | Payload |
|---|---|---|
| 1 | Device status (reader not open/linked; sent at once for `enrol`/`capture` when the reader cannot be opened) | — |
| 2 | Place finger | — |
| 3 | Lift finger | — |
| 5 | Capture finished | `retmsg` 1 = OK; `data1` = template (standard format, base64), `data2` = ISO template (base64) |
| 6 | Enrol finished | as 5 |
| 7 | New image | `image` = PNG (base64) |
| 8 | Timeout (no finger within ~10 s, or the reader stopped answering: see *Reader recovery*) | — |
| 9 | Match result | `retmsg` = score |
| 10 | WSQ image | `image` = WSQ (base64) |
| 11 | Reader state (reply to `status`) | `retmsg` 1 = open and ready, 2 = connected but not open (e.g. closed from the tray), 0 = not connected. Servers before this version do not answer `status`. |

---

## TLS certificate

`wss://` uses a certificate created on the machine itself:

- A one-off root CA (`CN=BioWebServer Local Root`) signs a server certificate for
  `localhost`, `127.0.0.1` and `::1`, then the root's private key is discarded. Only the root's
  public certificate goes into Trusted Root, so it cannot sign anything else.
- Files: `C:\ProgramData\BioWebServer\Certificates\` (`biowebserver.pfx`, `biowebserver-root.cer`).
  The PFX is readable by Users (the app runs unelevated) and writable only by SYSTEM/Administrators.
- Valid 5 years; renewed automatically when less than 30 days remain (needs admin to trust the new
  root machine-wide; otherwise Windows asks the user to confirm a per-user root).
- If the installer never ran, the app creates the certificate itself under
  `%LOCALAPPDATA%\BioWebServer\Certificates\` and Windows asks the user once to trust it.

Chrome, Edge and Firefox (with its default *enterprise roots* setting on Windows) trust it through the
Windows certificate store.

---

## Restricting which web pages can connect

Browsers send the page's origin (`https://host[:port]`) when opening a WebSocket. The server accepts a
connection only if that origin is on the allow-list; others are closed with code 1008 ("Origin not
allowed") before any command runs, and logged in the status window. The status window also shows the
active list at startup.

- Built-in list: `Branding.AllowedOrigins` in `BioWebServer/Properties/BrandingInfo.cs`. The default
  `"*"` allows any page, as the original server did.
- Override without rebuilding: `BioWebServer.exe.config` →
  `<appSettings><add key="AllowedOrigins" value="https://app.example.com http://localhost:*" /></appSettings>`
  (restart the server; the installer replaces this file on upgrade).
- Entry format: `scheme://host` (default port only), `scheme://host:port`, `scheme://host:*` (any
  port), `null` (pages opened from a file, also sandboxed frames: avoid), `*` (anything).
- Connections without an Origin header (local programs, not browsers) are always allowed.

## Reader recovery

After sleep, a long idle period or a USB power-saving reset, the reader handle can become invalid
while the reader still looks connected. The server recovers without unplugging the reader:

- **After any USB change** it closes and reopens the reader (also when it was open: Windows can reset
  the reader faster than the 2 s check), and **after the computer resumes from sleep**.
- **Before `enrol`/`capture`**, if the reader is closed, or has not been used for
  `ReaderIdleReopenMinutes` (default 10), it is reopened first. If it still cannot be opened the page
  gets `workmsg` 1 at once.
- **Watchdog:** if the reader sends nothing for `ReaderWatchdogSeconds` (default 15) during an
  enrol/capture, the server reopens it and sends `workmsg` 8 (timeout); the page can retry.
- Automatic reopens wait until a running operation ends. Each reopen is logged with its reason.

Both values can be changed in `BioWebServer.exe.config` (0 turns the feature off; restart the server):
`<appSettings><add key="ReaderWatchdogSeconds" value="15" /><add key="ReaderIdleReopenMinutes" value="10" /></appSettings>`

If the reader still drops after sleep, turn off USB power saving for it (IT, as administrator):
Device Manager → the reader (or its *USB Root Hub*) → Power Management → clear *Allow the computer to
turn off this device to save power*; or for the whole power plan:

```powershell
powercfg /SETACVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0
powercfg /SETDCVALUEINDEX SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0
powercfg /SETACTIVE SCHEME_CURRENT
```
- With a restricted list, the bundled `Test/test.html` opened from disk (origin `null`) is refused;
  serve it from an allowed origin, e.g. `python -m http.server` on localhost.
## Troubleshooting

| Symptom | Cause / fix |
|---|---|
| Log shows **Could not open the fingerprint device** | Reader not connected, in use by another program, or **blocked by Windows Defender**. Check the reader appears in Device Manager (CD-ROM drive "FGTIT usb module" or a USB device with one of the IDs above). |
| Windows Security: **Protected memory access blocked** for `BioWebServer.exe` on `\Device\CdRomN` (blocked by **Controlled folder access**) | The reader appears as a CD-ROM drive and Defender's ransomware protection blocks raw access to it from apps it does not know. Setup allows the installed `BioWebServer.exe` (by full path) and uninstall removes the entry. For a copy elsewhere (e.g. a build folder), click **Allow on device** or run as administrator `Add-MpPreference -ControlledFolderAccessAllowedApplications "<full path>\BioWebServer.exe"`, then **Device → Reopen device**. If Defender is managed by Intune/Group Policy and local entries are not merged, add the path in the policy. |
| Messages always `workmsg: 1` | The reader is not open — see above. |
| Reader stops answering after sleep or idle; works again after replugging the USB | Should recover by itself (see *Reader recovery*; the log shows "reopening the reader"). If not, turn off USB power saving for the reader. |
| A second copy does nothing | Only one instance can run (single-instance lock). Exit the running one first (**File → Exit**). |
| **WebSocket Server Start Fail!** | Port 21187 is in use, usually by another BioWebServer (e.g. the installed copy while running a dev build). |
| **Secure WebSocket (wss) disabled** | No usable certificate. Run `BioWebServer.exe /generatecert` as administrator. |
| Browser: wss connection fails / certificate error | Root not trusted. Run `/generatecert` as administrator, restart the browser. Check `certlm.msc` → Trusted Root → *BioWebServer Local Root*. |
| https:// page cannot connect to `ws://` | Expected (mixed content). Use `wss://localhost:21188/fps`. |
| App crashes on start with `BadImageFormatException` / DLL not found | Built as AnyCPU/x64, or SDK DLLs missing next to the exe. Build **x86** and copy the SDK DLLs. |

Diagnostic output from SuperSocket goes to stdout. To see it, start the exe with output redirected,
e.g. `Start-Process .\BioWebServer.exe -RedirectStandardOutput out.txt`.

---

## Custom editions (branding)

A branded build only needs these files replaced; no code changes:

| File | Controls |
|---|---|
| `BioWebServer/Properties/BrandingInfo.cs` | Company, product and copyright in the exe's version info; status-window footer text; allowed origins; `WebAppUrl` for the Open web app button |
| `BioWebServer/Res/main.ico` | Tray and window icon (embedded at build time) |
| `BioWebServer/app.ico` | Executable icon (Explorer, Start menu) |
| `branding.iss` | Installer: app name, publisher, URL, install folder, what the test shortcut opens (local `test.html` or an online test page URL), optional welcome-page notice in English and Portuguese (UTF-8 with BOM) |
| `flag-pt*.bmp`, `flag-en*.bmp` (48×36 and 96×72) | Language flags on the installer's welcome page (default: Portugal, United Kingdom) |
| `WizardImage.bmp` (164×314), `WizardSmallImage.bmp` (55×55) | Installer wizard images |

Keep the `AppId` in `setup.iss` unchanged if an edition should upgrade existing installations in place.

---

## Known limitations

- **Any web page may connect by default:** set the allowed origins (see *Restricting which web pages*
  *can connect*) before deploying where untrusted sites are browsed.
- **One active client:** replies go to the client that sent the last command; match buffers are
  shared between clients. Use one page/tab at a time.
- **One operation at a time:** while a `capture`/`enrol` is waiting for a finger, a new `capture` gets
  no new "place finger" message. Wait for the result (`workmsg` 5/6) or the timeout (`workmsg` 8)
  before starting another. (Behaviour of the original SDK integration.)
- `match`, `setdata` and `wsqimage` call the SDK from the WebSocket thread without a lock (enrol,
  capture and reopen run on the UI thread).
- `wsqimage` assumes a 256×288 image regardless of the configured image format.
- Logging goes to stdout only (not to a file).

---

## License

- **Original BioWebServer source and the FGTIT SDK binaries** (`BioWebServer/Native/*.dll`):
  © FGTIT. They were distributed without a license file; all rights remain with FGTIT. They are
  included here, with attribution, so the upgrade can be built and reviewed. If you are the rights
  holder and want them removed or relicensed, please open an issue.
- **Changes and additions made in this repository** (every commit after the first): [MIT](LICENSE).
- **Third-party components** keep their own licenses — see [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
