; ─────────────────────────────────────────────────────────────────────────────
;  Promoria — Windows installer (Inno Setup 6)
;
;  1. Publish the app:
;       dotnet publish src/Promoria -c Release -r win-x64 --self-contained true ^
;         -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true ^
;         -p:DebugType=none -o publish\win-x64
;  2. Put ffmpeg.exe next to Promoria.exe in publish\win-x64 (it builds the videos).
;  3. Build the installer:
;       ISCC.exe installer\promoria.iss
;     → publish\Promoria-Setup-v<version>-win-x64.exe
;
;  The version is read from Promoria.exe, so it always matches Directory.Build.props.
;  The runtimes folder next to Promoria.exe holds the local AI engine and is installed with it.
; ─────────────────────────────────────────────────────────────────────────────

#define MyAppName      "Promoria"
#define MyAppPublisher "Ziahes"
#define MyAppURL       "https://github.com/Ziahes/Promoria"
#define MyAppExeName   "Promoria.exe"
#define PublishDir     "..\publish\win-x64"
#define SourceExe      PublishDir + "\" + MyAppExeName

#if !FileExists(SourceExe)
  #error "publish\win-x64\Promoria.exe not found. Run dotnet publish first (see the top of this file)."
#endif

#if !FileExists(PublishDir + "\ffmpeg.exe")
  #error "publish\win-x64\ffmpeg.exe not found. Copy ffmpeg.exe next to Promoria.exe (see the top of this file)."
#endif

#define FileVer      GetVersionNumbersString(SourceExe)
#define MyAppVersion Copy(FileVer, 1, RPos(".", FileVer) - 1)

[Setup]
AppId={{73965B8B-8B90-44E1-98D8-02F488EC3E7C}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
AppPublisherURL={#MyAppURL}
AppSupportURL={#MyAppURL}/issues
AppUpdatesURL={#MyAppURL}/releases
VersionInfoVersion={#FileVer}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
; Per-user install by default (no administrator prompt); can be switched to all users.
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=commandline dialog
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
OutputDir=..\publish
OutputBaseFilename=Promoria-Setup-v{#MyAppVersion}-win-x64
SetupIconFile=..\src\Promoria\Assets\promoria.ico
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
Compression=lzma2/max
SolidCompression=yes
WizardStyle=modern
CloseApplications=force
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "spanish"; MessagesFile: "compiler:Languages\Spanish.isl"

[CustomMessages]
english.DeleteData=Do you also want to delete your settings and the downloaded AI models (about 3 GB)?%n%nThey are stored in:%n%1%n%2%n%nYour projects and videos are not touched.
spanish.DeleteData=¿Quieres borrar también tus ajustes y los modelos de IA descargados (unos 3 GB)?%n%nEstán guardados en:%n%1%n%2%n%nTus proyectos y vídeos no se tocan.

[Tasks]
Name: "desktopicon"; Description: "{cm:CreateDesktopIcon}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#SourceExe}"; DestDir: "{app}"; Flags: ignoreversion
Source: "{#PublishDir}\ffmpeg.exe"; DestDir: "{app}"; Flags: ignoreversion
; Local AI engine (LLamaSharp), 64-bit Windows only.
Source: "{#PublishDir}\runtimes\*"; DestDir: "{app}\runtimes"; Flags: ignoreversion recursesubdirs createallsubdirs
; Voices for the natural voice-over (the voice model itself is downloaded when first used).
Source: "{#PublishDir}\voices\*"; DestDir: "{app}\voices"; Flags: ignoreversion recursesubdirs createallsubdirs
Source: "..\LICENSE"; DestDir: "{app}"; DestName: "LICENSE.txt"; Flags: ignoreversion
Source: "..\THIRD-PARTY-NOTICES.md"; DestDir: "{app}"; Flags: ignoreversion

[InstallDelete]
; Remove the AI engine and voices of a previous version before copying the new ones.
Type: filesandordirs; Name: "{app}\runtimes"
Type: filesandordirs; Name: "{app}\voices"

[Icons]
Name: "{autoprograms}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{autodesktop}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"; Tasks: desktopicon

[Run]
Filename: "{app}\{#MyAppExeName}"; Description: "{cm:LaunchProgram,{#MyAppName}}"; Flags: nowait postinstall skipifsilent
; After an in-app update (silent install), open Promoria again.
Filename: "{app}\{#MyAppExeName}"; Flags: nowait; Check: WizardSilent

[UninstallDelete]
Type: filesandordirs; Name: "{app}\runtimes"
Type: filesandordirs; Name: "{app}\voices"

[Code]
// Settings live in %APPDATA%\Promoria and the AI model in %LOCALAPPDATA%\Promoria.
// They are kept unless the user says otherwise, so reinstalling does not download the model again.
procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
var
  SettingsDir, ModelDir: String;
begin
  if CurUninstallStep <> usPostUninstall then Exit;
  if UninstallSilent then Exit;

  SettingsDir := ExpandConstant('{userappdata}\Promoria');
  ModelDir := ExpandConstant('{localappdata}\Promoria');
  if not DirExists(SettingsDir) and not DirExists(ModelDir) then Exit;

  if MsgBox(FmtMessage(CustomMessage('DeleteData'), [SettingsDir, ModelDir]), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
  begin
    DelTree(SettingsDir, True, True, True);
    DelTree(ModelDir, True, True, True);
  end;
end;
