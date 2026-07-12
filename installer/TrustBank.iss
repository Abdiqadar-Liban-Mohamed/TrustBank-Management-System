; TrustBank Inno Setup script
; Compile with ISCC.exe (Inno Setup 6+): ISCC.exe TrustBank.iss
; Source files are staged by package-release.ps1 into ..\dist\TrustBank

#define MyAppName "TrustBank"
#define MyAppVersion "1.4.0"
#define MyAppPublisher "TrustBank"
#define MyAppURL "https://trusstbank.netlify.app/"
#define MyAppExeName "Bank_Managemenrt_System.exe"
#define MyAppLauncher "Launch_TrustBank.bat"

#ifndef SourceDir
  #define SourceDir "..\dist\TrustBank"
#endif

#ifndef OutputDir
  #define OutputDir "..\website\downloads"
#endif

[Setup]
AppId={{A7C3E9F1-4B2D-4E8A-9C1F-6D5E8A2B3C4D}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
VersionInfoVersion={#MyAppVersion}.0
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}
DefaultDirName={localappdata}\TrustBank
DefaultGroupName=TrustBank
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir={#OutputDir}
OutputBaseFilename=TrustBank_Setup
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
CloseApplications=force
RestartApplications=yes
ArchitecturesInstallIn64BitMode=x64compatible
SetupLogging=yes
UsedUserAreasWarning=no
InfoAfterFile=postinstall.txt

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

; Remove leftover LocalDB-era files so upgrades cannot keep the old SQL Server config
[InstallDelete]
Type: files; Name: "{app}\database.config"
Type: files; Name: "{app}\Bank_Managemenrt_System.exe"
Type: files; Name: "{app}\Bank_Managemenrt_System.exe.config"

[Files]
; Application — SQLite DB is created automatically under %LOCALAPPDATA%\TrustBank\
Source: "{#SourceDir}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Excludes: "database.config,Install_TrustBank.bat"

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppLauncher}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppLauncher}"; WorkingDir: "{app}"; IconFilename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppLauncher}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent shellexec
