[Setup]
AppId=Digiwise.PCOptimizer
AppName=Digiwise PC Optimizer
AppVersion=0.2.0
AppPublisher=Digiwise
DefaultDirName={localappdata}\Programs\Digiwise PC Optimizer
DefaultGroupName=Digiwise PC Optimizer
PrivilegesRequired=lowest
DisableProgramGroupPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.19045
SetupIconFile=app.ico
UninstallDisplayIcon={app}\Digiwise-PC-Optimizer.exe
OutputDir=dist
OutputBaseFilename=Digiwise-PC-Optimizer-Setup-x64
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "portuguese"; MessagesFile: "compiler:Languages\Portuguese.isl"

[Files]
Source: "publish\Digiwise-PC-Optimizer.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "publish\Digiwise-PC-Optimizer.exe.config"; DestDir: "{app}"; Flags: ignoreversion skipifsourcedoesntexist

[Icons]
Name: "{autoprograms}\Digiwise PC Optimizer"; Filename: "{app}\Digiwise-PC-Optimizer.exe"

[Run]
Filename: "{app}\Digiwise-PC-Optimizer.exe"; Description: "Abrir Digiwise PC Optimizer"; Flags: nowait postinstall skipifsilent
