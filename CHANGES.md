# Transfontor 0.4.2 変更内容（2026-12-11）

About を設定欄に合流させる方針に基づく変更。VRCollapse と同じ構成
（設定欄にアプリ名、バージョン、アップデート確認ボタン）。
バージョンは 0.3.0 → 0.4.2。

## 設定欄への About 合流

- `src/Transfontor/UI/SettingsForm.cs`
  - About 欄を追加: アプリ名「Transfontor」（太字）、バージョン表示、
    「アップデートを確認」ボタン。フォーム高さを 140 → 260 に広げた
  - 確認中はボタンを無効化して文言を変える。結果はダイアログで表示し、
    新しい版がある場合はダウンロードページを開くか確認する
  - フォームを閉じたら確認をキャンセルする
  - ボタンは角丸にせず四角い表示（`FlatStyle.Flat`）
- `src/Transfontor/Core/UpdateChecker.cs`（新規、設定画面が使う実装）
  - GitHub Releases の最新タグ（`v` 接頭辞とプレリリース表記を除去）を
    現バージョン（アセンブリバージョン）と比較する
  - 新しい版がある場合はインストーラー資産の直接リンクを返し、
    無ければ Release ページを返す。自動ダウンロードはしない
  - タイムアウト10秒、User-Agent は `Transfontor/<バージョン>`
  - 静的初期化順の不具合（設定画面を開くと型初期化例外で落ちる）を修正済み:
    `CurrentVersion` を先に宣言し、`HttpClient` は遅延生成
- `src/Transfontor/MainForm.cs`
  - トレイの About 項目を削除（設定欄に合流）。ハードコードされていた
    「Transfontor 0.3.0」のバージョン表示もこれで解消
- `src/Transfontor/Localization/Strings.cs`
  - `tray.about` を全言語から削除し、バージョン・確認ボタン・結果メッセージの
    キーを7言語分追加。全言語21キーで一致
- `src/Transfontor/Transfontor.csproj` / `Installer/Transfontor.iss`: 0.4.2
- `README.md` / `README.ja.md`: トレイメニュー説明から About を削除し、
  設定の説明にバージョン表示とアップデート確認を追記。バージョン表記を 0.4.2 に

## ビルドの簡易化

- `build.bat`（新規、リポジトリ直下）: ダブルクリックで
  テスト → publish → インストーラー作成まで実行する。
  オプションは `Installer\build.ps1` へそのまま渡る
  （`-FrameworkDependent` / `-SkipTests` / `-IsccPath`）
- `Installer\build.ps1` の強化
  - バージョンは csproj の `<Version>` を正本として読み取り、
    `/DMyAppVersion` でインストーラーへ渡す（iss 側の数値との食い違いが起きない）
  - publish 前に `dotnet test` を実行する（`-SkipTests` で省略可）
  - publish 後に `publish\Transfontor.exe` の存在を確認する
  - コンパイル後にインストーラーの存在を確認し、パスとサイズを表示する
- `Installer\Transfontor.iss`: `MyAppVersion` を `#ifndef` で囲み、
  コマンドライン指定を優先できるようにした。`publish\Transfontor.exe` が
  無い場合はコンパイル時エラーになるチェックも追加した

## 既知の残件（未対応）

- アップデート確認の別実装が残っている: `src/Transfontor/UI/AboutForm.cs`、
  `src/Transfontor/Updates/UpdateChecker.cs`、`src/Transfontor/AppInfo.cs`。
  AboutForm はどこからも開かれず、AboutForm が使う `tray.about` / `about.*`
  言語キーは `Strings.cs` に無い。テスト（`UpdateCheckerTests`）は
  使われていない Updates 側を対象にしている。
  どちらの方式（設定画面からダウンロードページを開く方式／
  アプリ内でダウンロードと SHA-256 検証まで行う方式）に寄せるかは未決定で、
  統一はまだ行っていない
- 適用済みの `update-check.patch` がリポジトリ直下に残っている
- `Draft.md`（仕様書）の内容は 0.3.0 時点のまま

## 確認の範囲

- 静的確認のみ（括弧バランス、言語キー一致）。ビルドとテスト実行は
  Windows 実機側で確認する
- アップデート確認は Release が存在して初めて成立する
