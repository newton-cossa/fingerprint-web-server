#define MyAppName "Fingerprint Web Server"
#define MyAppTest "Fingerprint Web Test"
#define MyAppVersion "1.1"
#define IncludeFramework true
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
OutputBaseFilename=setup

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
Source: ".\dotNetFx40_Full_x86_x64.exe"; DestDir: "{tmp}"; Flags: ignoreversion {#IsExternal}; Check: NeedsFramework
#endif
; 注意: 不要在任何共享系统文件上使用“Flags: ignoreversion”

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{#MyAppTest}"; Filename: "{app}\Test\test.html"
;Name: "{commondesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
;Name: "{commondesktop}\{#MyAppTest}"; Filename: "{app}\Test\test.html"; Tasks: desktopicon

[Run]
#if IncludeFramework
Filename: {tmp}\dotNetFx40_Full_x86_x64.exe; Parameters: "/q:a /c:""install /l /q"""; WorkingDir: {tmp}; Flags: skipifdoesntexist; StatusMsg: "Installing .NET Framework if needed"
#endif
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -remgroup ""{#MyAppName}"""; WorkingDir: {tmp}; Flags: skipifdoesntexist runhidden; StatusMsg: "Setting Program Access Permissions..."
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -addgroup 1.2 -url ""file://{app}/*"" FullTrust -name ""{#MyAppName}"""; WorkingDir: {tmp}; Flags: skipifdoesntexist runhidden; StatusMsg: "Setting Program Access Permissions..."

Filename: "{app}\{#MyAppExeName}";WorkingDir:{app}; Description: "Run Server";Flags: nowait postinstall skipifsilent
Filename: "{app}\Test\test.html";WorkingDir:{app}\test; Description: "View Test";Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
Filename: {win}\Microsoft.NET\Framework\v4.0.30319\CasPol.exe; Parameters: "-q -machine -remgroup ""{#MyAppName}"""; Flags: skipifdoesntexist runhidden;

[code]
// Indicates whether .NET Framework 2.0 is installed.
function IsDotNET40Detected(): boolean;
var
    success: boolean;
    install: cardinal;
begin
    success := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v4\Full', 'Install', install);
     //success := RegQueryDWordValue(HKLM, 'SOFTWARE\Microsoft\NET Framework Setup\NDP\v2.0.50727', 'Install', install);
    Result :=  success and (install = 1);
end;

//RETURNS OPPOSITE OF IsDotNet20Detected FUNCTION
//Remember this method from the Files section above
function NeedsFramework(): Boolean;
begin
  Result := (IsDotNET40Detected = false);
end;



function GetCustomSetupExitCode(): Integer;
begin
  if (IsDotNET40Detected = false) then
    begin
      MsgBox('.NET Framework Install Fail!',mbError, MB_OK);
      result := -1
    end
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