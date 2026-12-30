; MultiscreenSelector installer (Inno Setup 6).
; Before compiling, publish the app into the publish folder:
;   dotnet publish src/MultiscreenSelector -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true -o publish
; Then: ISCC.exe installer\MultiscreenSelector.iss  (the result goes to dist)

#define AppName "MultiscreenSelector"
#define AppVersion "1.0.0"
#define AppExe "MultiscreenSelector.exe"
; Always downloads the latest 64-bit .NET 9 Desktop Runtime from Microsoft.
#define DotNetDownload "https://aka.ms/dotnet/9.0/windowsdesktop-runtime-win-x64.exe"
#define DotNetPage "https://dotnet.microsoft.com/download/dotnet/9.0"

[Setup]
AppId={{7B0E5B0C-3C0A-4E7E-9A51-6D2F4C8E1A90}
AppName={#AppName}
AppVersion={#AppVersion}
DefaultDirName={autopf}\{#AppName}
DisableProgramGroupPage=yes
; For the current user: no administrator prompt.
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
; The app's mutex: install and uninstall ask to close the app if it is running.
AppMutex=MultiscreenSelector.SingleInstance
UninstallDisplayIcon={app}\{#AppExe}
LicenseFile=..\LICENSE
; Shown before installing: the app may trigger antivirus products.
InfoBeforeFile=NOTICE.txt
OutputDir=..\dist
OutputBaseFilename={#AppName}-Setup-{#AppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"

[Files]
Source: "..\publish\{#AppExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion

[Icons]
Name: "{autoprograms}\{#AppName}"; Filename: "{app}\{#AppExe}"

[Registry]
; Start with Windows is turned on from the app's menu: here it is only removed on uninstall.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: none; ValueName: "{#AppName}"; Flags: dontcreatekey uninsdeletevalue

[Run]
Filename: "{app}\{#AppExe}"; Description: "Launch {#AppName}"; Flags: nowait postinstall skipifsilent; Check: HasDotNet9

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
  // Not in a silent install: nobody would answer the question.
  if not WizardSilent and not HasDotNet9 then
    if MsgBox('{#AppName} requires the .NET 9 Desktop Runtime (64-bit), which does not seem to be installed on this PC: without it, the app will not start.' + #13#10#13#10 +
        'Do you want to download it now from Microsoft? When the download finishes, run the downloaded file.' + #13#10#13#10 +
        'Download page: {#DotNetPage}' + #13#10#13#10 +
        'The installation of {#AppName} continues in any case.',
        mbConfirmation, MB_YESNO) = IDYES then
      ShellExec('open', '{#DotNetDownload}', '', '', SW_SHOWNORMAL, ewNoWait, ErrorCode);
end;
