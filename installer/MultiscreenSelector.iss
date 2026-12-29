; Installer di MultiscreenSelector (Inno Setup 6).
; Prima di compilare, pubblicare l'app nella cartella publish:
;   dotnet publish src/MultiscreenSelector -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
; Poi: ISCC.exe installer\MultiscreenSelector.iss  (il risultato va in dist)

#define AppName "MultiscreenSelector"
#define AppVersion "1.0.0"
#define AppExe "MultiscreenSelector.exe"
; Scarica sempre l'ultimo .NET 9 Desktop Runtime a 64 bit dal sito Microsoft.
#define DotNetDownload "https://aka.ms/dotnet/9.0/windowsdesktop-runtime-win-x64.exe"
#define DotNetPage "https://dotnet.microsoft.com/download/dotnet/9.0"

[Setup]
AppId={{7B0E5B0C-3C0A-4E7E-9A51-6D2F4C8E1A90}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; Per l'utente corrente: nessuna richiesta di amministratore.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; Il mutex dell'app: installazione e disinstallazione chiedono di chiuderla se e' aperta.
AppMutex=MultiscreenSelector.SingleInstance
UninstallDisplayIcon={app}\{#AppExe}
LicenseFile=..\LICENSE
; Mostrato prima di installare: l'app puo' far scattare gli antivirus.
InfoBeforeFile=AVVISO.txt
OutputDir=..\dist
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "italian"; MessagesFile: "compiler:Languages\Italian.isl"

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Registry]
; L'avvio con Windows si attiva dal menu dell'app: qui viene solo tolto alla disinstallazione.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\{#AppExe}"; Description: "Avvia {#AppName}"; Flags: nowait postinstall skipifsilent; Check: HasDotNet9

[Code]
function HasDotNet9: Boolean;
var
  Found: TFindRec;
begin
  Result := FindFirst(ExpandConstant('{commonpf64}\dotnet\shared\Microsoft.WindowsDesktop.App\9.*'), Found);
  if Result then FindClose(Found);
end;

function InitializeSetup: Boolean;
var
  ErrorCode: Integer;
begin
  Result := True;
  // Non in un'installazione silenziosa: nessuno risponderebbe alla domanda.
  if not WizardSilent and not HasDotNet9 then
    if MsgBox('{#AppName} richiede .NET 9 Desktop Runtime (64 bit), che su questo PC non risulta installato: senza, l''app non si avvia.' + #13#10#13#10 +
        'Vuoi scaricarlo ora dal sito Microsoft? Al termine del download esegui il file scaricato.' + #13#10#13#10 +
        'Pagina di download: {#DotNetPage}' + #13#10#13#10 +
        'L''installazione di {#AppName} prosegue in ogni caso.',
        mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', '{#DotNetDownload}', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;
