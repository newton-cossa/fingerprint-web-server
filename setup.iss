#define MyAppName "Fingerprint Web Server"
#define MyAppTest "Fingerprint Web Test"
#define MyAppVersion "1.1"
#define IncludeFramework true
#define DotNetInstaller "ndp48-x86-x64-allos-enu.exe"
#define IsExternal ""
#define MyAppPublisher "FGTIT"
#define MyAppURL "http://www.fgtit.com"
#define MyAppExeName "BioWebServer.exe"
#define MyAppDir "FGTIT"

[Setup]
; 注: AppId的值为单独标识该应用程序。
; 不要为其他安装程序使用相同的AppId值。
; (生成新的GUID，点击 工具|在IDE中生成GUID。)
AppId={{B83F6A25-1AA6-4DE4-AE48-45534F0677BE}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
;AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={pf}\{#MyAppDir}
DefaultGroupName={#MyAppName}
OutputDir=.\
Compression=none
;SolidCompression=yes
WizardImageFile=WizardImage.bmp
WizardSmallImageFile=WizardSmallImage.bmp
PrivilegesRequired=admin
OutputBaseFilename=BioWebServer-Setup

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked; OnlyBelowVersion: 0,6.1

[Files]
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.pdb"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.vshost.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.vshost.exe.config"; DestDir: "{app}"; Flags: ignoreversion
;Source: ".\BioWebServer\bin\x86\Release\BioWebServer.vshost.exe.manifest"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\fpcore32.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\nbis32.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\fpengine.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\fpspeed32.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\log4net.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\Newtonsoft.Json.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\SuperSocket.Common.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\SuperSocket.SocketBase.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\SuperSocket.SocketEngine.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\SuperWebSocket.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\WebSocket4Net.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\winusb.dll"; DestDir: "{app}"; Flags: ignoreversion

Source: ".\Test\test.html"; DestDir: "{app}\test"; Flags: ignoreversion
Source: ".\Test\jquery-1.3.2.min.js"; DestDir: "{app}\test"; Flags: ignoreversion

#if IncludeFramework
Source: ".\{#DotNetInstaller}"; Flags: dontcopy
#endif
; 注意: 不要在任何共享系统文件上使用“Flags: ignoreversion”

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{#MyAppTest}"; Filename: "{app}\Test\test.html"
;Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
;Name: "{commondesktop}\{#MyAppTest}"; Filename: "{app}\Test\test.html"; Tasks: desktopicon

[Run]
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -remgroup ""{#MyAppName}"""; WorkingDir: {tmp}; Flags: skipifdoesntexist runhidden; StatusMsg: "Setting Program Access Permissions..."
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -addgroup 1.2 -url ""file://{app}/*"" FullTrust -name ""{#MyAppName}"""; WorkingDir: {tmp}; Flags: skipifdoesntexist runhidden; StatusMsg: "Setting Program Access Permissions..."
Filename: "{app}\{#MyAppExeName}"; Parameters: "/generatecert"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; StatusMsg: "Creating local TLS certificate for wss://..."

Filename: "{app}\{#MyAppExeName}";WorkingDir:{app}; Description: "Run Server";Flags: nowait postinstall skipifsilent
Filename: "{app}\Test\test.html";WorkingDir:{app}\test; Description: "View Test";Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -remgroup ""{#MyAppName}"""; Flags: skipifdoesntexist runhidden;
Filename: "{app}\{#MyAppExeName}"; Parameters: "/removecert"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveTlsCert"

[code]
// The app targets .NET Framework 4.8 (Release key >= 528040). Windows 10 1903+ and Windows 11 already have it.
var
  DotNetNeedsRestart: Boolean;

function IsDotNet48Installed(): Boolean;
var
  Release: Cardinal;
begin
  Result := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Release', Release)
            and (Release >= 528040);
end;

// Runs before any file is copied, so [Run] entries (e.g. /generatecert) can rely on .NET 4.8.
function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  ResultCode: Integer;
  Params: String;
begin
  Result := '';
#if IncludeFramework
  if not IsDotNet48Installed() then
  begin
    WizardForm.PreparingLabel.Caption := 'Installing Microsoft .NET Framework 4.8. This can take several minutes...';
    WizardForm.PreparingLabel.Visible := True;
    ExtractTemporaryFile('{#DotNetInstaller}');
    if WizardSilent() then
      Params := '/q /norestart'
    else
      Params := '/passive /norestart /showrmui';
    if not Exec(ExpandConstant('{tmp}\{#DotNetInstaller}'), Params, '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
      Result := '.NET Framework 4.8 setup could not be started: ' + SysErrorMessage(ResultCode)
    else if (ResultCode = 3010) or (ResultCode = 1641) then
      DotNetNeedsRestart := True          // installed, reboot required to finish
    else if ResultCode <> 0 then
      Result := '.NET Framework 4.8 installation failed (error code ' + IntToStr(ResultCode) + ').' + #13#10 +
                'Install it from https://dotnet.microsoft.com/download/dotnet-framework/net48 and run this setup again.';
  end;
#endif
  if (Result = '') and (not DotNetNeedsRestart) and (not IsDotNet48Installed()) then
    Result := 'This program requires Microsoft .NET Framework 4.8.';
end;

function NeedRestart(): Boolean;
begin
  Result := DotNetNeedsRestart;
end;

//卸载程序
function InitializeUninstall(): Boolean;
begin
  Result := MsgBox('Uninstall:' #13#13 'You really want to uninstall the program?', mbConfirmation, MB_YESNO) = idYes;
  //if Result = False then
  //  MsgBox('InitializeUninstall:' #13#13 'Ok, bye bye.', mbInformation, MB_OK);
end;


procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  ErrorCode: Integer;
begin
  case CurUninstallStep of
    usUninstall:
      begin
        //MsgBox('卸载程序:' #13#13 '正在卸载...', mbInformation, MB_OK)
        // ...insert code to perform pre-uninstall tasks here...
      end;
    usPostUninstall:
      begin
        //MsgBox('卸载程序:' #13#13 '卸载完成.', mbInformation, MB_OK);
        // ...insert code to perform post-uninstall tasks here...
        //ShellExec('open', 'http://www.fgtit.com', '', '', SW_SHOW, ewNoWait, ErrorCode)
      end;
  end;
end;