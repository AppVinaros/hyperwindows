; Se compila con «crear-instalador.ps1». Instala solo para el usuario actual: no pide permisos de administrador.
#define Programa "HyperWindows"
#define Exe "HyperWindows.exe"
#define Version GetVersionNumbersString("..\publicado\" + Exe)

[Setup]
AppId={{6B0E6C0B-6C1D-4B57-9B0B-2C7E5A1F4D90}
AppName={#Programa}
AppVersion={#Copy(Version, 1, RPos(".", Version) - 1)}
AppVerName={#Programa}
AppPublisher=App Vinaròs
AppPublisherURL=https://appvinaros.com
AppSupportURL=https://appvinaros.com
VersionInfoVersion={#Version}
VersionInfoCompany=App Vinaròs
VersionInfoDescription=Instalador de {#Programa}
PrivilegesRequired=lowest
DefaultDirName={localappdata}\Programs\{#Programa}
DisableProgramGroupPage=yes
DisableDirPage=auto
DisableReadyPage=yes
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0.22000
OutputDir=..\salida
OutputBaseFilename=HyperWindows-Instalador
SetupIconFile=..\src\HyperWindows\icono.ico
UninstallDisplayIcon={app}\{#Exe}
UninstallDisplayName={#Programa}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern dynamic
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"

[Tasks]
Name: "inicio"; Description: "Iniciar {#Programa} con Windows"
Name: "escritorio"; Description: "Crear un acceso directo en el escritorio"; Flags: unchecked

[InstallDelete]
Type: filesandordirs; Name: "{app}\web"

[Files]
Source: "..\publicado\*"; DestDir: "{app}"; Flags: recursesubdirs ignoreversion

[Icons]
Name: "{userprograms}\{#Programa}"; Filename: "{app}\{#Exe}"
Name: "{userdesktop}\{#Programa}"; Filename: "{app}\{#Exe}"; Tasks: escritorio

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#Programa}"; ValueData: """{app}\{#Exe}"" --inicio"; Tasks: inicio
; También se borra si se activó más tarde desde el programa.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#Programa}"; Flags: uninsdeletevalue

[Run]
Filename: "{app}\{#Exe}"; Description: "Abrir {#Programa} y ver cómo funciona"; Flags: nowait postinstall skipifsilent
; Al actualizar desde el propio programa (/ABRIR), vuelve a abrirlo en la bandeja.
Filename: "{app}\{#Exe}"; Parameters: "--inicio"; Flags: nowait; Check: VieneDelPrograma

[UninstallRun]
; Cierra el programa de forma ordenada, para que las ventanas recuperen su forma.
Filename: "{app}\{#Exe}"; Parameters: "--salir"; RunOnceId: "Salir"; Flags: runhidden

[UninstallDelete]
Type: filesandordirs; Name: "{localappdata}\{#Programa}"

[Code]
function VieneDelPrograma: Boolean;
var
  I: Integer;
begin
  Result := False;
  for I := 1 to ParamCount do
    if CompareText(ParamStr(I), '/ABRIR') = 0 then
      Result := True;
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
var
  Codigo: Integer;
begin
  { Al actualizar, la versión anterior se cierra sola y devuelve las ventanas a su sitio. }
  if FileExists(ExpandConstant('{app}\{#Exe}')) then
    Exec(ExpandConstant('{app}\{#Exe}'), '--salir', '', SW_HIDE, ewWaitUntilTerminated, Codigo);
  Result := '';
end;
