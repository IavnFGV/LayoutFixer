; Built by package.ps1. Installs for the current user, without administrator rights. .NET is inside.
; The setup file keeps the name PocketIris: installed versions look for an update by it. The folder is only for new installs.
[Setup]
AppId={{6E0B7C52-3F0E-4C57-9B1B-6C7D5A3E4F18}
AppName={cm:Iris}
AppVersion={#Version}
AppVerName={cm:IrisFixes}, {#Version}
AppPublisher=IavnFGV
VersionInfoDescription=Busy Iris – fixes the keyboard layout, {#Version}
DefaultDirName={localappdata}\Programs\PocketIris
DisableDirPage=no
DisableProgramGroupPage=yes
DefaultGroupName={cm:Iris}
; Up to 0.7 the English group was Pocket Iris. The remembered name would keep it.
UsePreviousGroup=no
PrivilegesRequired=lowest
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
MinVersion=10.0
OutputBaseFilename=PocketIris-{#Version}-win-x64-setup
#ifdef Trial
Compression=lzma2/fast
#else
Compression=lzma2/max
#endif
SolidCompression=yes
WizardStyle=modern
SetupIconFile=..\src\LayoutFixer\app.ico
UninstallDisplayIcon={app}\app\LayoutFixer.exe
UninstallDisplayName={cm:IrisFixes}
SetupLogging=yes
; Windows' own "close the applications" would also offer to close an editor or a browser.
CloseApplications=no
RestartApplications=no

[Languages]
Name: "ru"; MessagesFile: "compiler:Languages\Russian.isl"
Name: "en"; MessagesFile: "compiler:Default.isl"

[Messages]
ru.SetupWindowTitle=Установка: %1 – исправляет раскладку
en.SetupWindowTitle=Setup: %1 – fixes the keyboard layout

[CustomMessages]
ru.Iris=Ирис
en.Iris=Busy Iris
ru.IrisFixes=Ирис – исправляет раскладку
en.IrisFixes=Busy Iris – fixes the keyboard layout
ru.Autostart=Запускать Ирис вместе с Windows
en.Autostart=Start Busy Iris with Windows
ru.Demo=Ирис, показ без сочетания клавиш
en.Demo=Busy Iris, a demo without the key combination
ru.Show=Открыть Ирис
en.Show=Open Busy Iris
ru.CannotTell=Не удалось проверить, запущен ли Ирис. Закройте его и повторите.
en.CannotTell=Could not find out whether Busy Iris is running. Close it and try again.
ru.StillRuns=Ирис ещё работает. Закройте его и повторите. Файлы не изменены.
en.StillRuns=Busy Iris is still running. Close it and try again. No files were changed.
ru.RunsNow=Сейчас работает:
en.RunsNow=Running now:
ru.CloseIt=Закрыть и продолжить?
en.CloseIt=Close and continue?
ru.Source=В этой папке лежит исходный код. Выберите другую.
en.Source=This folder holds the source code. Choose another one.

[Tasks]
; An old LayoutFixer that starts with Windows is taken over by the program itself, together with its settings.
; Asked once. Later it is changed in the settings of the program, and an update must not undo that.
Name: "autostart"; Description: "{cm:Autostart}"; Check: FirstTime and not OldCopy

[InstallDelete]
; Files that the new version no longer has, such as the key for feedback, must not stay.
Type: filesandordirs; Name: "{app}\app"
; The shortcuts under the English name up to 0.7.
Type: files; Name: "{userprograms}\Pocket Iris\Pocket Iris.lnk"
Type: files; Name: "{userprograms}\Pocket Iris\Pocket Iris, a demo without the key combination.lnk"
Type: dirifempty; Name: "{userprograms}\Pocket Iris"

[Files]
Source: "processes.ps1"; Flags: dontcopy
Source: "{#Payload}\*"; DestDir: "{app}"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{cm:Iris}"; Filename: "{app}\app\LayoutFixer.exe"
Name: "{group}\{cm:Demo}"; Filename: "{app}\app\LayoutFixer.exe"; Parameters: "--demo"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "LayoutFixer"; ValueData: """{app}\app\LayoutFixer.exe"""; Tasks: autostart

[Run]
Filename: "{app}\app\LayoutFixer.exe"; Description: "{cm:Show}"; Flags: postinstall nowait skipifsilent
Filename: "{app}\app\LayoutFixer.exe"; Parameters: "{code:RelaunchArguments}"; Flags: nowait runascurrentuser; Check: Relaunch

[Code]
const
  RunKey = 'Software\Microsoft\Windows\CurrentVersion\Run';

function FirstTime: Boolean;
begin
  Result := not RegKeyExists(HKCU, 'Software\Microsoft\Windows\CurrentVersion\Uninstall\{6E0B7C52-3F0E-4C57-9B1B-6C7D5A3E4F18}_is1');
end;

function OldCopy: Boolean;
begin
  Result := RegValueExists(HKCU, RunKey, 'LayoutFixer');
end;

function Relaunch: Boolean;
begin
  Result := WizardSilent and (ExpandConstant('{param:RELAUNCH|0}') = '1');
end;

function RelaunchArguments(Param: String): String;
begin
  Result := '--updated';
  if ExpandConstant('{param:DEMO|0}') = '1' then Result := Result + ' --demo';
end;

{ ---------------------------------------------------------------- the running program }
function Processes(Script, Arguments: String; var Code: Integer): Boolean;
begin
  Result := Exec(ExpandConstant('{sys}\WindowsPowerShell\v1.0\powershell.exe'),
    '-NoProfile -NonInteractive -ExecutionPolicy Bypass -File "' + Script + '" -Root "' + ExpandConstant('{app}') +
    '" -Snapshot "' + ExpandConstant('{tmp}\running.txt') + '"' + Arguments, '', SW_HIDE, ewWaitUntilTerminated, Code);
end;

{ Empty when nothing from the folder is running any more, otherwise the reason to stop. }
function Free(Script: String; Silent: Boolean): String;
var
  Code: Integer;
  Names: AnsiString;
begin
  Result := '';
  if not DirExists(ExpandConstant('{app}')) then exit;
  Result := CustomMessage('CannotTell');
  if not Processes(Script, '', Code) then exit;
  if Code = 0 then begin
    Result := '';
    exit;
  end;
  if Code <> 64 then exit;
  Result := CustomMessage('StillRuns');
  LoadStringFromFile(ExpandConstant('{tmp}\running.txt.names'), Names);
  Log('Running: ' + String(Names));
  if Silent then exit; { Nobody was asked, so nothing may be stopped. }
  if MsgBox(CustomMessage('RunsNow') + #13#10#13#10 + String(Names) + #13#10 + CustomMessage('CloseIt'),
    mbConfirmation, MB_YESNO or MB_DEFBUTTON2) <> IDYES then exit;
  if Processes(Script, ' -Stop', Code) and (Code = 0) then Result := '';
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  if DirExists(ExpandConstant('{app}\.git')) then begin
    Result := CustomMessage('Source');
    exit;
  end;
  { The new script, also when an older version is being replaced. }
  ExtractTemporaryFile('processes.ps1');
  Result := Free(ExpandConstant('{tmp}\processes.ps1'), WizardSilent);
end;

function InitializeUninstall(): Boolean;
var
  Reason: String;
begin
  Reason := Free(ExpandConstant('{app}\installer\processes.ps1'), UninstallSilent);
  Result := Reason = '';
  if not Result and not UninstallSilent then MsgBox(Reason, mbError, MB_OK);
end;

procedure CurUninstallStepChanged(Step: TUninstallStep);
var
  Command: String;
begin
  if Step <> usUninstall then exit;
  { Another copy of the program may have its own line there. }
  if RegQueryStringValue(HKCU, RunKey, 'LayoutFixer', Command) and
    (CompareText(Command, '"' + ExpandConstant('{app}\app\LayoutFixer.exe') + '"') = 0) then
    RegDeleteValue(HKCU, RunKey, 'LayoutFixer');
end;
