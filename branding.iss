; Edition branding for setup.iss. An edition replaces this file (and WizardImage.bmp,
; WizardSmallImage.bmp); setup.iss itself does not need to change.
; Saved as UTF-8 with BOM so non-ASCII names work.
#define MyAppName "Fingerprint Web Server"
#define MyAppTest "Fingerprint Web Test"
#define MyAppTestPt "Teste do Fingerprint Web Server"
; Optional notice shown in bold on the welcome page (empty = none), English / Portuguese.
#define MyAppNoticeEn ""
#define MyAppNoticePt ""
#define MyAppPublisher "FGTIT"
#define MyAppURL "http://www.fgtit.com"
; What the Start menu test shortcut and the "View Test" finish-page option open: a file in {app}
; or a web page URL (an online test page served over https uses wss://localhost:21188/fps).
#define MyAppTestTarget "{app}\Test\test.html"
; Install folder under Program Files (x86). Upgrades keep the folder of the existing installation.
#define MyAppDir "FGTIT"