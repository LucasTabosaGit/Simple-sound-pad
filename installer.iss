; Instalador do Simple Soundpad (Inno Setup 6)
; Gera: Soundpad-Setup.exe

#define MyAppName "Simple Soundpad"
#define MyAppExe "SimpleSoundpad.exe"
; Versão lida automaticamente do .exe publicado (fonte única no .csproj).
#define MyAppVersion GetFileVersion("SimpleSoundpad-dist\SimpleSoundpad.exe")

[Setup]
AppId={{8B7E4C2A-6E3D-4F1B-9A2C-1A2B3C4D5E6F}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppPublisher=Simple Soundpad
DefaultDirName={localappdata}\Programs\SimpleSoundpad
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
DisableDirPage=auto
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=.
OutputBaseFilename=Soundpad-Setup
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
UninstallDisplayName={#MyAppName}

[Languages]
Name: "pt"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"

[Tasks]
Name: "desktopicon"; Description: "Criar atalho na Área de Trabalho"; GroupDescription: "Atalhos adicionais:"

[Files]
Source: "SimpleSoundpad-dist\SimpleSoundpad.exe"; DestDir: "{app}"; Flags: ignoreversion
Source: "SimpleSoundpad-dist\LEIA-ME.txt"; DestDir: "{app}"; Flags: ignoreversion
Source: "SimpleSoundpad-dist\1) BAIXAR VB-CABLE (necessario).url"; DestDir: "{app}"; Flags: ignoreversion
Source: "SimpleSoundpad-dist\sounds\*"; DestDir: "{app}\sounds"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"
Name: "{group}\Baixar VB-CABLE (necessario)"; Filename: "{app}\1) BAIXAR VB-CABLE (necessario).url"
Name: "{group}\Desinstalar {#MyAppName}"; Filename: "{uninstallexe}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExe}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExe}"; Description: "Abrir o {#MyAppName} agora"; Flags: nowait postinstall skipifsilent
