; Transfontor インストーラー (Inno Setup 6.3 以降)
;
; ビルド手順:
;   リポジトリ直下の build.bat を実行する (テスト → publish → コンパイルまで自動)
;   手動の場合:
;   1. dotnet publish src\Transfontor\Transfontor.csproj -c Release -r win-x64 --self-contained true -o publish
;   2. ISCC.exe installer\Transfontor.iss
;
; 出力: installer\Output\Transfontor-Setup-<version>.exe
; バージョンは csproj の <Version> が正本。build.bat 経由では /DMyAppVersion で渡される

#define MyAppName "Transfontor"
#ifndef MyAppVersion
#define MyAppVersion "0.4.3"
#endif
#define MyAppPublisher "Transfontor"
#define MyAppExeName "Transfontor.exe"

; exe が無い publish でインストーラーを作らないためのコンパイル時チェック
#if !FileExists("..\publish\Transfontor.exe")
#error publish\Transfontor.exe not found. Run build.bat first.
#endif
#define PublishDir "..\publish"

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
OutputBaseFilename=Transfontor-Setup-{#MyAppVersion}
Compression=lzma2
SolidCompression=yes
WizardStyle=modern
UninstallDisplayIcon={app}\{#MyAppExeName}
UninstallDisplayName={#MyAppName}
ArchitecturesAllowed=x64compatible
ArchitecturesInstallIn64BitMode=x64compatible
SetupIconFile=..\src\Transfontor\Assets\Transfontor.ico
CloseApplications=yes
RestartApplications=no

[Languages]
Name: "english"; MessagesFile: "compiler:Default.isl"
Name: "japanese"; MessagesFile: "compiler:Languages\Japanese.isl"

[CustomMessages]
japanese.StartupTask=Windows 起動時に自動的に実行する
japanese.AskRemoveSettings=設定ファイル (%AppData%\Transfontor) も削除しますか？
english.StartupTask=Run automatically when Windows starts
english.AskRemoveSettings=Also remove the settings folder (%AppData%\Transfontor)?

[Tasks]
Name: "startup"; Description: "{cm:StartupTask}"; GroupDescription: "{cm:AdditionalIcons}"

[Files]
Source: "{#PublishDir}\*"; DestDir: "{app}"; Excludes: "*.pdb"; Flags: ignoreversion recursesubdirs createallsubdirs

[Icons]
Name: "{group}\{#MyAppName}"; Filename: "{app}\{#MyAppExeName}"
Name: "{group}\{cm:UninstallProgram,{#MyAppName}}"; Filename: "{uninstallexe}"

[Registry]
Root: HKCU; Subkey: "Software\Microsoft\Windows\CurrentVersion\Run"; ValueType: string; ValueName: "{#MyAppName}"; ValueData: """{app}\{#MyAppExeName}"""; Flags: uninsdeletevalue; Tasks: startup

[Run]
Filename: "{app}\{#MyAppExeName}"; Parameters: "--first-run"; Flags: nowait runasoriginaluser

[Code]
// 常駐アプリ (ウィンドウなし) なので、上書き/削除の前に終了させる。
procedure StopApp;
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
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
      DelTree(ExpandConstant('{userappdata}\Transfontor'), True, True, True);
  end;
end;
