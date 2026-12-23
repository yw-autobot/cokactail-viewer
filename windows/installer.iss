; Built by: dotnet build -c Release -t:Installer
[Setup]
AppId=CokacRemoteViewer
AppName=CokacRemote Viewer
AppVersion={#Version}
AppPublisher=CokacRemote contributors
AppPublisherURL=https://github.com/yw-autobot/cokactail-viewer
LicenseFile=..\LICENSE
; For this user only, so no administrator prompt.
PrivilegesRequired=lowest
DefaultDirName={autopf}\CokacRemote Viewer
DisableProgramGroupPage=yes
DisableDirPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Windows 10 1903, the first with .NET Framework 4.8
MinVersion=10.0.18362
OutputDir=dist
OutputBaseFilename=CokacRemoteViewer-{#Version}-windows-x64-setup
SetupIconFile=app.ico
UninstallDisplayIcon={app}\CokacRemoteViewer.exe
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "ko"; MessagesFile: "compiler:Languages\Korean.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"

[Files]
Source: "{#Build}\CokacRemoteViewer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\CokacRemoteViewer.exe.config"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\Microsoft.Web.WebView2.Core.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\Microsoft.Web.WebView2.WinForms.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#Build}\runtimes\win-x64\native\WebView2Loader.dll"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; Flags: ignoreversion
Source: "WebView2-LICENSE.txt"; DestDir: "{app}"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\CokacRemote Viewer"; Filename: "{app}\CokacRemoteViewer.exe"
Name: "{autodesktop}\CokacRemote Viewer"; Filename: "{app}\CokacRemoteViewer.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\CokacRemoteViewer.exe"; Description: "{cm:LaunchProgram,CokacRemote Viewer}"; Flags: nowait postinstall skipifsilent
