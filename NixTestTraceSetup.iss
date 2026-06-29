[Setup]
AppId={{D0E398B1-B534-4537-88C8-111122223333}
AppName=NixTestTrace
AppVersion=1.0.0
AppPublisher=NixTrace
DefaultDirName={autopf}\NixTestTrace
DisableProgramGroupPage=yes
OutputDir=C:\Users\ownas\source\repos\NixTestTrace\Output
OutputBaseFilename=NixTestTrace_Setup
Compression=lzma
SolidCompression=yes
ArchitecturesInstallIn64BitMode=x64os

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"; Flags: unchecked

[Files]
Source: "C:\Users\ownas\source\repos\NixTestTrace\publish\NixTestTrace.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "C:\Users\ownas\source\repos\NixTestTrace\publish\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{autoprograms}\NixTestTrace"; Filename: "{app}\NixTestTrace.exe"
Name: "{autodesktop}\NixTestTrace"; Filename: "{app}\NixTestTrace.exe"; Tasks: desktopicon

[Run]
Filename: "{app}\NixTestTrace.exe"; Description: "{cm:LaunchProgram,NixTestTrace}"; Flags: nowait postinstall skipifsilent
