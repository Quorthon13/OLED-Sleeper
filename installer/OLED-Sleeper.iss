; Inno Setup installer script for OLED Sleeper
; Builds a single installer supporting both x64 and x86 deployments.

#include "CodeDependencies.iss"

; The build script passes the MinVer-derived version as /DAppVersion=. This fallback only applies to a
; compile started from the Inno Setup IDE.
#ifndef AppVersion
  #define AppVersion "0.0.0-dev"
#endif

[Setup]
; Unique application identifier used by Windows for installation tracking.
AppId={{782DD1AF-DB60-48D7-8787-0838B581E16F}}

; Application metadata shown in the installer and system UI.
AppName=OLED Sleeper
UninstallDisplayName=OLED Sleeper
AppVersion={#AppVersion}
AppPublisher=Quorthon13
AppPublisherURL=https://github.com/Quorthon13/OLED-Sleeper
AppSupportURL=https://github.com/Quorthon13/OLED-Sleeper/issues

; Installation runs without elevation.
PrivilegesRequired=lowest

; The mutex ApplicationInstanceManager holds. Setup and uninstall both wait for the application to be closed,
; so its own shutdown restores monitor brightness before any file is replaced or removed.
AppMutex=OLED-Sleeper-Mutex

; Output installer configuration.
OutputBaseFilename=OLED-Sleeper-{#AppVersion}-Setup
SourceDir=.
OutputDir=..\artifacts

; Default installation directory.
DefaultDirName={autopf}\OLED Sleeper

; Enables 64-bit installation mode when running on x64 systems.
ArchitecturesInstallIn64BitMode=x64compatible

; Installer and uninstall entry icons.
SetupIconFile=..\OLED-Sleeper\Assets\icon.ico
UninstallDisplayIcon={app}\OLED-Sleeper.exe

; General installer UI and compression settings.
DefaultGroupName=OLED Sleeper
AllowNoIcons=yes
Compression=lzma
SolidCompression=yes
WizardStyle=modern

; Asks for a language at the start of every install that is not silent.
ShowLanguageDialog=yes

[Languages]
; The languages the application ships in. Inno Setup does not allow a hyphen in a language name.
Name: "en"; MessagesFile: "compiler:Default.isl"
Name: "es"; MessagesFile: "compiler:Languages\Spanish.isl"
Name: "pt_BR"; MessagesFile: "compiler:Languages\BrazilianPortuguese.isl"
Name: "zh_Hans"; MessagesFile: "Languages\ChineseSimplified.isl"
Name: "zh_Hant"; MessagesFile: "Languages\ChineseTraditional.isl"

[CustomMessages]
; AppCulture is the name LanguageService knows the language by.
en.AppCulture=en
en.StartupTask=Launch OLED Sleeper when Windows starts
en.StartupTaskGroup=Additional options:
en.DesktopIconTask=Create a desktop icon

es.AppCulture=es
es.StartupTask=Iniciar OLED Sleeper con Windows
es.StartupTaskGroup=Opciones adicionales:
es.DesktopIconTask=Crear un icono en el escritorio

pt_BR.AppCulture=pt-BR
pt_BR.StartupTask=Iniciar o OLED Sleeper com o Windows
pt_BR.StartupTaskGroup=Opções adicionais:
pt_BR.DesktopIconTask=Criar um ícone na área de trabalho

zh_Hans.AppCulture=zh-Hans
zh_Hans.StartupTask=开机时启动 OLED Sleeper
zh_Hans.StartupTaskGroup=附加选项：
zh_Hans.DesktopIconTask=创建桌面图标

zh_Hant.AppCulture=zh-Hant
zh_Hant.StartupTask=開機時自動啟動 OLED Sleeper
zh_Hant.StartupTaskGroup=附加選項：
zh_Hant.DesktopIconTask=建立桌面捷徑

[Tasks]
; Optional installation tasks presented to the user.
Name: "startup"; Description: "{cm:StartupTask}"; GroupDescription: "{cm:StartupTaskGroup}";
Name: "desktopicon"; Description: "{cm:DesktopIconTask}"; GroupDescription: "{cm:AdditionalIcons}";

[InstallDelete]
; Every install starts from default settings and no recorded brightness. Logs are deliberately kept, so a
; report about a build still carries the history from before it was installed.
Type: files; Name: "{userappdata}\OLED-Sleeper\settings.json"
Type: files; Name: "{userappdata}\OLED-Sleeper\settings.json.bak"
Type: files; Name: "{userappdata}\OLED-Sleeper\settings.json.tmp"
Type: files; Name: "{userappdata}\OLED-Sleeper\brightness_state.json"
Type: files; Name: "{userappdata}\OLED-Sleeper\brightness_state.json.bak"
Type: files; Name: "{userappdata}\OLED-Sleeper\brightness_state.json.tmp"

[Files]
; Install platform-specific binaries based on system architecture.
Source: "..\artifacts\publish\x64\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: Is64BitInstallMode
Source: "..\artifacts\publish\x86\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs; Check: not Is64BitInstallMode

[Icons]
; Start Menu and optional Desktop shortcuts.
Name: "{group}\OLED Sleeper"; Filename: "{app}\OLED-Sleeper.exe"
Name: "{autodesktop}\OLED Sleeper"; Filename: "{app}\OLED-Sleeper.exe"; Tasks: desktopicon

[Registry]
; Optional autostart entry created when the startup task is selected.
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "OLED Sleeper"; ValueData: """{app}\OLED-Sleeper.exe"" -h"; Flags: uninsdeletevalue; Tasks: startup

[Run]
; Optionally launch the application after installation completes.
Filename: "{app}\OLED-Sleeper.exe"; Description: "{cm:LaunchProgram,OLED Sleeper}"; Flags: nowait postinstall skipifsilent

[Code]

var
  // The language of the install being upgraded. Empty when there is none, or when it did not record one.
  PreviousLanguage: String;

// Reports whether the application's autostart registry entry exists.
function StartupIsEnabled(): Boolean;
begin
  Result := RegValueExists(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OLED Sleeper');
end;

// Ticks the startup task when autostart is already enabled, whether it was enabled here or from the
// application's own toggle. Unlisted tasks keep their state.
// Reads the previous language before this install records its own.
procedure InitializeWizard();
begin
  PreviousLanguage := GetPreviousData('AppLanguage', '');

  if StartupIsEnabled() then
  begin
    WizardSelectTasks('startup');
  end;
end;

// Removes the application's autostart registry entry if present.
procedure RemoveStartupKey();
begin
  if RegValueExists(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OLED Sleeper') then
  begin
    Log('Removing startup registry key.');
    RegDeleteValue(HKEY_CURRENT_USER, 'Software\Microsoft\Windows\CurrentVersion\Run', 'OLED Sleeper');
  end;
end;

// Records the language of this install for the next one to compare against.
procedure RegisterPreviousData(PreviousDataKey: Integer);
begin
  SetPreviousData(PreviousDataKey, 'AppLanguage', ActiveLanguage());
end;

// Starts the application in the language chosen here. A silent install, or an upgrade in the same language
// as the last install, leaves the application's language alone.
procedure SaveLanguagePreference();
var
  Directory: String;
begin
  if WizardSilent() or (PreviousLanguage = ActiveLanguage()) then
  begin
    Exit;
  end;

  Directory := ExpandConstant('{userappdata}\OLED-Sleeper');
  if ForceDirectories(Directory) then
  begin
    SaveStringToFile(Directory + '\language.json', '{"Language":"' + CustomMessage('AppCulture') + '"}', False);
  end;
end;

// Clears the autostart entry during installation only when the startup task was left unticked. The
// [Registry] entry writes it back when the task is ticked. Saves the language once the files are installed.
procedure CurStepChanged(CurStep: TSetupStep);
begin
  if (CurStep = ssInstall) and (not WizardIsTaskSelected('startup')) then
  begin
    RemoveStartupKey();
  end;

  if CurStep = ssPostInstall then
  begin
    SaveLanguagePreference();
  end;
end;

// Runs during uninstallation to ensure the autostart entry is removed.
procedure CurUninstallStepChanged(UninstallStep: TUninstallStep);
begin
  if UninstallStep = usUninstall then
  begin
    RemoveStartupKey();
  end;
end;

// Requests download of required runtime dependencies before installation begins.
function InitializeSetup(): Boolean;
begin
  Dependency_AddDotNet80Desktop;
  Result := True;
end;