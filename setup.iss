#include "branding.iss"
#define MyAppVersion "1.3-beta.1"
#define IncludeFramework true
#define DotNetInstaller "ndp48-x86-x64-allos-enu.exe"
#define IsExternal ""
#define MyAppExeName "BioWebServer.exe"

; Saved as UTF-8 with BOM (Portuguese text below).

[Setup]
; AppId identifies this application; keep it unchanged so new versions upgrade existing installations.
AppId={{B83F6A25-1AA6-4DE4-AE48-45534F0677BE}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={commonpf32}\{#MyAppDir}
DefaultGroupName={#MyAppName}
OutputDir=.\
Compression=none
WizardImageFile=WizardImage.bmp
WizardSmallImageFile=WizardSmallImage.bmp
PrivilegesRequired=admin
OutputBaseFilename=BioWebServer-Setup
; The welcome page carries the language flags (and the edition notice, if any).
DisableWelcomePage=no
ShowLanguageDialog=no
LanguageDetectionMethod=uilanguage

[Languages]
; The names are the codes the app reads from the registry ("en" / "pt").
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "pt"; MessagesFile: "compiler:Languages\Portuguese.isl"

[CustomMessages]
en.AppNotice={#MyAppNoticeEn}
pt.AppNotice={#MyAppNoticePt}
en.TestShortcut={#MyAppTest}
pt.TestShortcut={#MyAppTestPt}
en.CreatingCert=Creating the local TLS certificate for wss://...
pt.CreatingCert=A criar o certificado TLS local para wss://...
en.RunServer=Start the fingerprint server
pt.RunServer=Iniciar o servidor de impressões digitais
en.ViewTest=Open the test page
pt.ViewTest=Abrir a página de teste
en.InstallingDotNet=Installing Microsoft .NET Framework 4.8. This can take several minutes...
pt.InstallingDotNet=A instalar o Microsoft .NET Framework 4.8. Pode demorar alguns minutos...
en.DotNetStartFail=.NET Framework 4.8 setup could not be started: %1
pt.DotNetStartFail=Não foi possível iniciar a instalação do .NET Framework 4.8: %1
en.DotNetFailed=.NET Framework 4.8 installation failed (error code %1).%nInstall it from https://dotnet.microsoft.com/download/dotnet-framework/net48 and run this setup again.
pt.DotNetFailed=A instalação do .NET Framework 4.8 falhou (código de erro %1).%nInstale-o a partir de https://dotnet.microsoft.com/download/dotnet-framework/net48 e execute este instalador novamente.
en.DotNetRequired=This program requires Microsoft .NET Framework 4.8.
pt.DotNetRequired=Este programa requer o Microsoft .NET Framework 4.8.

[Files]
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: ".\BioWebServer\bin\x86\Release\BioWebServer.exe.config"; DestDir: "{app}"; Flags: ignoreversion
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

; Language flags for the welcome page (only extracted while setup runs).
Source: ".\flag-pt.bmp"; Flags: dontcopy
Source: ".\flag-pt-2x.bmp"; Flags: dontcopy
Source: ".\flag-en.bmp"; Flags: dontcopy
Source: ".\flag-en-2x.bmp"; Flags: dontcopy

#if IncludeFramework
Source: ".\{#DotNetInstaller}"; Flags: dontcopy
#endif
; Note: do not use "Flags: ignoreversion" on shared system files.

[InstallDelete]
; Debug / Visual Studio hosting files shipped by earlier installers; not needed at runtime.
Type: files; Name: "{app}\BioWebServer.pdb"
Type: files; Name: "{app}\BioWebServer.vshost.exe"
Type: files; Name: "{app}\BioWebServer.vshost.exe.config"
Type: files; Name: "{app}\BioWebServer.vshost.exe.manifest"

[Registry]
; Language chosen in setup; the app uses it unless the user picks another in its Language menu.
Root: HKLM; Subkey: "SOFTWARE\FGTIT\BioWebServer"; ValueType: string; ValueName: "Language"; ValueData: "{language}"; Flags: uninsdeletevalue

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:TestShortcut}"; Filename: "{#MyAppTestTarget}"

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "/generatecert"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; StatusMsg: "{cm:CreatingCert}"

Filename: "{app}\{#MyAppExeName}"; WorkingDir: "{app}"; Description: "{cm:RunServer}"; Flags: nowait postinstall skipifsilent
Filename: "{#MyAppTestTarget}"; Description: "{cm:ViewTest}"; Flags: nowait postinstall skipifsilent shellexec

[UninstallRun]
Filename: "{app}\{#MyAppExeName}"; Parameters: "/removecert"; WorkingDir: "{app}"; Flags: runhidden waituntilterminated; RunOnceId: "RemoveTlsCert"

[Code]
var
  DotNetNeedsRestart: Boolean;
  RestartingForLanguage: Boolean;

// ---------------------------------------------------------------------------------------------
// Welcome page: edition notice and language flags. Inno Setup cannot change the language of a
// running wizard, so choosing the other flag starts setup again with /LANG and closes this one.
// ---------------------------------------------------------------------------------------------

procedure SwitchLanguage(const Lang: String);
var
  ErrorCode: Integer;
begin
  if Lang = ActiveLanguage then
    Exit;
  Log('Language switch requested: ' + Lang + ', restarting ' + ExpandConstant('{srcexe}'));
  // Started through cmd: Windows refuses to let the running setup start its own executable directly.
  if Exec(ExpandConstant('{cmd}'), '/c start "" "' + ExpandConstant('{srcexe}') + '" /LANG=' + Lang, '', SW_HIDE, ewNoWait, ErrorCode) then
  begin
    Log('Restarted setup; closing this instance');
    RestartingForLanguage := True;
    WizardForm.CancelButton.OnClick(WizardForm.CancelButton); // exits without asking (see CancelButtonClick)
  end
  else
  begin
    Log('Restart failed: ' + SysErrorMessage(ErrorCode));
    MsgBox(SysErrorMessage(ErrorCode), mbError, MB_OK);
  end;
end;

procedure FlagPtClick(Sender: TObject);
begin
  SwitchLanguage('pt');
end;

procedure FlagEnClick(Sender: TObject);
begin
  SwitchLanguage('en');
end;

// Adds a clickable flag with its caption; the active language is framed and bold.
procedure AddFlag(const Lang, Caption: String; Left, Top: Integer; Handler: TNotifyEvent);
var
  Frame: TPanel;
  Img: TBitmapImage;
  Lbl: TNewStaticText;
  FileName: String;
  Selected: Boolean;
begin
  Selected := (ActiveLanguage = Lang);
  if ScaleX(48) > 60 then
    FileName := 'flag-' + Lang + '-2x.bmp'
  else
    FileName := 'flag-' + Lang + '.bmp';
  ExtractTemporaryFile(FileName);

  Frame := TPanel.Create(WizardForm);
  Frame.Parent := WizardForm.WelcomePage;
  Frame.BevelOuter := bvNone;
  Frame.ParentBackground := False;
  if Selected then
    Frame.Color := clHighlight
  else
    Frame.Color := WizardForm.WelcomePage.Color;
  Frame.SetBounds(Left, Top, ScaleX(48) + ScaleX(6), ScaleY(36) + ScaleY(6));
  Frame.Cursor := crHand;
  Frame.OnClick := Handler;

  Img := TBitmapImage.Create(WizardForm);
  Img.Parent := Frame;
  Img.SetBounds(ScaleX(3), ScaleY(3), ScaleX(48), ScaleY(36));
  Img.Stretch := True;
  Img.Bitmap.LoadFromFile(ExpandConstant('{tmp}\') + FileName);
  Img.Cursor := crHand;
  Img.OnClick := Handler;

  Lbl := TNewStaticText.Create(WizardForm);
  Lbl.Parent := WizardForm.WelcomePage;
  Lbl.Caption := Caption;
  Lbl.Left := Left;
  Lbl.Top := Frame.Top + Frame.Height + ScaleY(3);
  if Selected then
    Lbl.Font.Style := [fsBold];
  Lbl.Cursor := crHand;
  Lbl.OnClick := Handler;
end;

procedure InitializeWizard();
var
  Left, Top: Integer;
  Notice, LangLabel: TNewStaticText;
begin
  Left := WizardForm.WelcomeLabel2.Left;

  // Fit the standard welcome text to its content so the notice can follow it.
  WizardForm.AdjustLabelHeight(WizardForm.WelcomeLabel2);
  Top := WizardForm.WelcomeLabel2.Top + WizardForm.WelcomeLabel2.Height + ScaleY(12);

  if CustomMessage('AppNotice') <> '' then
  begin
    Notice := TNewStaticText.Create(WizardForm);
    Notice.Parent := WizardForm.WelcomePage;
    Notice.AutoSize := False;
    Notice.WordWrap := True;
    Notice.SetBounds(Left, Top, WizardForm.WelcomeLabel2.Width, ScaleY(40));
    Notice.Font.Style := [fsBold];
    Notice.Caption := CustomMessage('AppNotice');
    WizardForm.AdjustLabelHeight(Notice);
    Top := Notice.Top + Notice.Height + ScaleY(12);
  end;

  // Language selector below the text (caption in both languages on purpose).
  LangLabel := TNewStaticText.Create(WizardForm);
  LangLabel.Parent := WizardForm.WelcomePage;
  LangLabel.Caption := 'Idioma / Language';
  LangLabel.Left := Left;
  LangLabel.Top := Top + ScaleY(4);
  AddFlag('pt', 'Português', Left, LangLabel.Top + ScaleY(20), @FlagPtClick);
  AddFlag('en', 'English', Left + ScaleX(84), LangLabel.Top + ScaleY(20), @FlagEnClick);
end;

procedure CancelButtonClick(CurPageID: Integer; var Cancel, Confirm: Boolean);
begin
  // Closing for a language switch: no "Exit Setup?" question.
  if RestartingForLanguage then
    Confirm := False;
end;

// ---------------------------------------------------------------------------------------------
// .NET Framework 4.8 (Release key >= 528040). Windows 10 1903+ and Windows 11 already have it.
// ---------------------------------------------------------------------------------------------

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
    WizardForm.PreparingLabel.Caption := CustomMessage('InstallingDotNet');
    WizardForm.PreparingLabel.Visible := True;
    ExtractTemporaryFile('{#DotNetInstaller}');
    if WizardSilent() then
      Params := '/q /norestart'
    else
      Params := '/passive /norestart /showrmui';
    if not Exec(ExpandConstant('{tmp}\{#DotNetInstaller}'), Params, '', SW_SHOW, ewWaitUntilTerminated, ResultCode) then
      Result := FmtMessage(CustomMessage('DotNetStartFail'), [SysErrorMessage(ResultCode)])
    else if (ResultCode = 3010) or (ResultCode = 1641) then
      DotNetNeedsRestart := True          // installed, reboot required to finish
    else if ResultCode <> 0 then
      Result := FmtMessage(CustomMessage('DotNetFailed'), [IntToStr(ResultCode)]);
  end;
#endif
  if (Result = '') and (not DotNetNeedsRestart) and (not IsDotNet48Installed()) then
    Result := CustomMessage('DotNetRequired');
end;

function NeedRestart(): Boolean;
begin
  Result := DotNetNeedsRestart;
end;

// ---------------------------------------------------------------------------------------------
// Windows Defender "Controlled folder access" (ransomware protection) blocks raw access to the
// reader, which appears as a CD-ROM drive ("Protected memory access blocked"). Setup allows only
// the installed BioWebServer.exe (by full path); uninstall removes that entry. Failures (Defender
// not present, another antivirus, setting managed by policy) are only logged.
// ---------------------------------------------------------------------------------------------

function PowerShellExe(): String;
begin
  if IsWin64 then
    Result := ExpandConstant('{sysnative}\WindowsPowerShell\v1.0\powershell.exe')
  else
    Result := ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe');
end;

procedure SetControlledFolderAccessAllowed(Allow: Boolean);
var
  ExePath, Cmd: String;
  ResultCode: Integer;
begin
  ExePath := ExpandConstant('{app}\{#MyAppExeName}');
  StringChangeEx(ExePath, '''', '''''', True);   // quote for a PowerShell single-quoted string
  if Allow then
    Cmd := 'Add-MpPreference'
  else
    Cmd := 'Remove-MpPreference';
  Cmd := Cmd + ' -ControlledFolderAccessAllowedApplications ''' + ExePath + ''' -ErrorAction Stop';
  if Exec(PowerShellExe(), '-NoProfile -NonInteractive -ExecutionPolicy Bypass -Command "' + Cmd + '"',
          '', SW_HIDE, ewWaitUntilTerminated, ResultCode) then
    Log('Controlled folder access (' + Cmd + '): exit code ' + IntToStr(ResultCode))
  else
    Log('Controlled folder access: PowerShell could not be started: ' + SysErrorMessage(ResultCode));
end;

procedure CurStepChanged(CurStep: TSetupStep);
begin
  // After the files are installed and before the server is started from the finish page.
  if CurStep = ssPostInstall then
    SetControlledFolderAccessAllowed(True);
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
    SetControlledFolderAccessAllowed(False);
end;
