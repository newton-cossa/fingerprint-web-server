# Third-party notices

This repository contains or depends on the following components. Each remains under its own license.

## Original program and fingerprint SDK — FGTIT

| Component | Location |
|---|---|
| BioWebServer (original source) | first commit of this repository |
| Fingerprint SDK: `fpengine.dll`, `fpcore32.dll`, `fpspeed32.dll` | `BioWebServer/Native/` |

© FGTIT (http://www.fgtit.com). Distributed by FGTIT with its USB fingerprint readers, without a
license file. All rights remain with FGTIT; included here with attribution. Not covered by this
repository's MIT license.

## Managed libraries (`BioWebServer/Reference/`)

| Component | Version | License | Project |
|---|---|---|---|
| SuperSocket (`SuperSocket.Common`, `SuperSocket.SocketBase`, `SuperSocket.SocketEngine`) | 1.6.4 | Apache License 2.0 | https://github.com/kerryjiang/SuperSocket |
| SuperWebSocket | 0.10 | Apache License 2.0 | https://github.com/kerryjiang/SuperWebSocket |
| WebSocket4Net | 0.6 | Apache License 2.0 | https://github.com/kerryjiang/WebSocket4Net |
| Apache log4net | — | Apache License 2.0 | https://logging.apache.org/log4net/ |
| Newtonsoft.Json | — | MIT | https://www.newtonsoft.com/json |

Apache License 2.0: https://www.apache.org/licenses/LICENSE-2.0

## Native components bundled with the FGTIT SDK (`BioWebServer/Native/`)

| Component | Origin / license |
|---|---|
| `nbis32.dll` | Built from NIST Biometric Image Software (NBIS), a U.S. Government work in the public domain (WSQ compression) |
| `winusb.dll` | Microsoft WinUSB user-mode library, redistributed as part of the FGTIT SDK |

## Test page (`Test/`)

| Component | License |
|---|---|
| jQuery 1.3.2, 1.12.3, 2.2.3 | MIT — https://jquery.org/license/ |

## Installer flags (`flag-*.bmp`)

| Component | License |
|---|---|
| Flag images converted from flag-icons (flag-icon-css) | MIT — https://github.com/lipis/flag-icons |

## Not included in the repository

| Component | Notes |
|---|---|
| Microsoft .NET Framework 4.8 offline installer | Downloaded from Microsoft by `tools/Get-DotNet48.ps1` and bundled into the setup program under Microsoft's redistribution terms |
