; DeskAcross Windows Inno Setup Script
#define MyAppName "DeskAcross"
#ifndef MyAppVersion
  #define MyAppVersion "0.1.0"
#endif
#define MyAppPublisher "DeskAcross"
#define MyAppURL "https://github.com/ThanhNg224/DeskAcross"
#define MyAppExeName "DeskAcross.Windows.exe"
#define LegacyAppExeName "DeskBridge.Windows.exe"
#ifndef SourceDir
  #define SourceDir "..\build\package"
#endif
#ifndef OutputDir
  #define OutputDir "..\build"
#endif

[Setup]
AppId={{9F856711-4E62-4D78-9582-82BA1A7C203E}
AppMutex=Local\DeskAcross.Windows,Local\DeskBridge.Windows
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
AppUpdatesURL={#MyAppURL}
DefaultDirName={autopf}\{#MyAppName}
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#OutputDir}
OutputBaseFilename=DeskAcross-Setup-x64
SetupIconFile=..\src\DeskAcross.Windows\DeskAcross.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
Compression=lzma2/ultra64
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked
Name: "startupicon"; Description: "Start DeskAcross when Windows starts"; GroupDescription: "Startup:"; Flags: unchecked

[Files]
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon
Name: "{userstartup}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Parameters: "--background"; Tasks: startupicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#StringChange(MyAppName, '&', '&&')}}"; Flags: nowait postinstall skipifsilent

[Code]
var
  ReplacingDeskBridge: Boolean;

procedure CurStepChanged(CurStep: TSetupStep);
var
  LegacyExe, StartupCommand: String;
begin
  if CurStep = ssInstall then
    ReplacingDeskBridge := FileExists(ExpandConstant('{app}\{#LegacyAppExeName}'));
  if (CurStep <> ssPostInstall) or not ReplacingDeskBridge then
    Exit;

  LegacyExe := ExpandConstant('{app}\{#LegacyAppExeName}');
  if RegQueryStringValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DeskBridge', StartupCommand) then
    if CompareText(StartupCommand, '"' + LegacyExe + '" --background') = 0 then
      RegDeleteValue(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Run', 'DeskBridge');

  DeleteFile(ExpandConstant('{autoprograms}\DeskBridge.lnk'));
  DeleteFile(ExpandConstant('{autodesktop}\DeskBridge.lnk'));
  DeleteFile(ExpandConstant('{userstartup}\DeskBridge.lnk'));
  DeleteFile(LegacyExe);
  DeleteFile(ExpandConstant('{app}\DeskBridge.Windows.dll'));
  DeleteFile(ExpandConstant('{app}\DeskBridge.Windows.deps.json'));
  DeleteFile(ExpandConstant('{app}\DeskBridge.Windows.runtimeconfig.json'));
  DeleteFile(ExpandConstant('{app}\DeskBridge.Windows.pdb'));
  DeleteFile(ExpandConstant('{app}\DeskBridge.Core.dll'));
  DeleteFile(ExpandConstant('{app}\DeskBridge.Core.pdb'));
end;
