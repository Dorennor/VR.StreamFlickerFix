; VR.StreamFlickerFix - Inno Setup script, built by Build-Installer.ps1.
; Per user, no admin rights. Settings and the log are in %LocalAppData%\VR.StreamFlickerFix: updates keep them, uninstalling removes them.
#ifndef AppVersion
  #define AppVersion "0.0.0"
#endif
#ifndef SourceDir
  #define SourceDir "..\publish\VR.StreamFlickerFix"
#endif
#ifndef OutputDir
  #define OutputDir "..\publish"
#endif
#define AppName "VR.StreamFlickerFix"
#define AppExe "VR.StreamFlickerFix.exe"

[Setup]
AppId={{B0C6E7F4-3D52-4E0A-8C1B-5A7D92F4E631}
AppName={#AppName}
AppVersion={#AppVersion}
AppVerName={#AppName} {#AppVersion}
AppPublisher=Dorennor
VersionInfoVersion={#AppVersion}.0
DefaultDirName={code:GetDefaultDir}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputDir={#OutputDir}
OutputBaseFilename=StreamFlickerFixSetup-{#AppVersion}
SetupIconFile=..\src\VR.StreamFlickerFix\Assets\app.ico
UninstallDisplayIcon={app}\{#AppExe}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=yes

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "ukrainian"; MessagesFile: "compiler:Languages\Ukrainian.isl"

[CustomMessages]
english.LaunchApp=Launch {#AppName}
ukrainian.LaunchApp=Запустити {#AppName}
english.TrayNote=The app lives in the tray (look under the ^ arrow in the taskbar). Left-click its icon to turn the fix on before streaming a game, and off afterwards.
ukrainian.TrayNote=Програма живе в треї (шукайте під стрілкою ^ на панелі завдань). Клік лівою кнопкою по іконці вмикає фікс перед стрімом гри та вимикає після нього.

[Files]
Source: "{#SourceDir}\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"
Name: "{autodesktop}\{#AppName}"; Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"

[Run]
Filename: "{app}\{#AppExe}"; WorkingDir: "{app}"; Description: "{cm:LaunchApp}"; Flags: postinstall nowait skipifsilent

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\{#AppName}"
Type: filesandordirs; Name: "{%TEMP}\.net\{#AppName}"

[Code]
function GetDefaultDir(Param: String): String;
begin
  if DirExists('D:\Programs') then
    Result := 'D:\Programs\{#AppName}'
  else
    Result := ExpandConstant('{localappdata}\Programs\{#AppName}');
end;

{ Asks a running copy to exit, so that it removes its tray icon and unlocks its file. }
procedure StopApp;
var
  ResultCode: Integer;
begin
  if FileExists(ExpandConstant('{app}\{#AppExe}')) then
  begin
    Exec(ExpandConstant('{app}\{#AppExe}'), '--exit', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
    Sleep(1500);
  end;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if CurUninstallStep = usUninstall then
  begin
    StopApp;
    { The app writes this value itself (Start with Windows). }
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', '{#AppName}');
  end;
end;

procedure CurPageChanged(CurPageID: Integer);
begin
  if CurPageID = wpFinished then
    WizardForm.FinishedLabel.Caption := WizardForm.FinishedLabel.Caption + #13#10#13#10 + CustomMessage('TrayNote');
end;
