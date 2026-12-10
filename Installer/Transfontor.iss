; Transfontor インストーラー (Inno Setup 6.3 以降)
;
; ビルド手順:
;   1. installer\build.ps1 を実行 (publish → コンパイルまで自動)
;   または手動で powershell -ExecutionPolicy Bypass -File .\installer\build.ps1
;   1. dotnet publish src\Transfontor\Transfontor.csproj -c Release -r win-x64 --self-contained true -o publish
;   2. ISCC.exe installer\Transfontor.iss
;
; 出力: installer\Output\Transfontor-Setup-<version>.exe

#define MyAppName "Transfontor"
#define MyAppPublisher "vor-ges"
#define MyAppExeName "Transfontor.exe"
#define PublishDir "..\publish"

; バージョンは publish した exe (= csproj の <Version>) から読み取る。ここには書かない。
; 更新確認 (バージョン情報画面) も同じ値と GitHub のリリースタグを比べる。
; ※ csproj の <Version> は 0.3.0 のように 3 桁で書くこと。
#define MyAppVersionFull GetVersionNumbersString(AddBackslash(SourcePath) + PublishDir + "\" + MyAppExeName)
#define MyAppVersion Copy(MyAppVersionFull, 1, RPos(".", MyAppVersionFull) - 1)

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

; 起動中のまま上書きしようとした場合は、「以下のアプリケーションがセットアップに必要な
; ファイルを使用しています」の画面で終了を促し、終了後にインストールを進める。
; (アプリ内の「ダウンロードしてインストール」から起動した場合も同じ。)
CloseApplications=yes
RestartApplications=no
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
// 常駐アプリ (ウィンドウなし) なので、削除の前に終了させる。
procedure StopApp;
var
  ResultCode: Integer;
begin
  Exec(ExpandConstant('{sys}\taskkill.exe'), '/f /im {#MyAppExeName}', '', SW_HIDE, ewWaitUntilTerminated, ResultCode);
end;

// インストール時は強制終了しない。CloseApplications=yes により、使用中ならセットアップ画面で
// 終了を促してくれる。StopApp はアンインストール時だけ使う。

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
