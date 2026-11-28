; Tramsfontor インストーラー (Inno Setup 6.3 以降)
;
; ビルド手順:
;   1. installer\build.ps1 を実行 (publish → コンパイルまで自動)
;   または手動で
;   1. dotnet publish src\Tramsfontor\Tramsfontor.csproj -c Release -r win-x64 --self-contained true -o publish
;   2. ISCC.exe installer\Tramsfontor.iss
;
; 出力: installer\Output\Tramsfontor-Setup-<version>.exe

#define MyAppName "Tramsfontor"
#define MyAppVersion "0.1.0"
#define MyAppPublisher "vor-ges"

[Setup]
AppId={{901ABEEA-19A2-4050-81D9-0EA74EF2665A}
AppName={#MyAppName}
AppVersion={#MyAppVersion}
AppVerName={#MyAppName} {#MyAppVersion}
AppPublisher={#MyAppPublisher}
DefaultDirName={autopf}\{#MyAppName}
DefaultGroupName={#MyAppName}
DisableProgramGroupPage=yes
PrivilegesRequired=lowest
PrivilegesRequiredOverridesAllowed=dialog
OutputDir=output
OutputBaseFilename=Tramsfontor-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\Transfontor.exe
UninstallDisplayName={#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[CustomMessages]
japanese.StartupTask=Windows 起動時に自動的に実行する
japanese.AskRemoveSettings=設定ファイル (%AppData%\Tramsfontor) も削除しますか？
english.StartupTask=Run automatically when Windows starts
english.AskRemoveSettings=Also remove the settings folder (%AppData%\Tramsfontor)?

[Tasks]
Name: "startup"; Description: "{cm:StartupTask}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "..\publish\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\Transfontor.exe"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\Transfontor.exe"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\Transfontor.exe"; Parameters: "--first-run"; Flags: nowait runasoriginaluser

[Code]
// 常駐アプリ (ウィンドウなし) なので、上書き/削除の前に終了させる。
procedure StopApp;
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im Transfontor.exe', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

function PrepareToInstall(var NeedsRestart: Boolean): String;
begin
  StopApp;
  Result := '';
end;

function InitializeUninstall: Boolean;
begin
  StopApp;
  Result := True;
end;

procedure CurUninstallStepChanged(CurUninstallStep: TUninstallStep);
begin
  if (CurUninstallStep = usPostUninstall) and (not UninstallSilent) then
  begin
    if MsgBox(CustomMessage('AskRemoveSettings'), mbConfirmation, MB_YESNO or MB_DEFBUTTON2) = IDYES then
      DelTree(ExpandConstant('{userappdata}\Tramsfontor'), True, True, True);
  end;
end;
