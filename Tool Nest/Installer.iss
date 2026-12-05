[Setup]
AppName=Tool Nest
AppVersion=1.0.0
AppId={{B3F1C2D4-5E6A-4F70-8A9B-1C2D3E4F5A6B}
DefaultDirName={autopf}\Tool Nest
DefaultGroupName=Tool Nest
OutputDir=output
OutputBaseFilename=ToolNest-Setup
Compression=lzma2
SolidCompression=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
PrivilegesRequired=lowest
UninstallDisplayIcon={app}\Tool Nest.exe
SetupIconFile=C:\Users\AHoat\source\repos\Tool Nest\Tool Nest\app.ico

[Files]
Source: "C:\Users\AHoat\source\repos\Tool Nest\Tool Nest\bin\Release\net8.0-windows10.0.19041.0\win-x64\publish\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{group}\Tool Nest"; Filename: "{app}\Tool Nest.exe"
Name: "{autodesktop}\Tool Nest"; Filename: "{app}\Tool Nest.exe"

[Run]
Filename: "{app}\Tool Nest.exe"; Description: "Launch Tool Nest"; Flags: nowait postinstall skipifsilent