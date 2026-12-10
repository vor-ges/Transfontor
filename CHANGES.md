# Transfontor 設定欄への About 合流（2026-12-11）

About を設定欄に合流させる方針に基づく修正版。VRCollapse と同じ構成
（設定欄にアプリ名、バージョン、アップデート確認ボタン）。
バージョンは 0.3.0 → 0.4.2。

- VRCollapse 1.4.0 の実機確認で見つかった `UpdateChecker` の静的初期化順の
  不具合（設定画面を開くと型初期化例外で落ちる）がこちらにもあったため、
  同じ修正（`CurrentVersion` を先に宣言し `HttpClient` は遅延生成）を入れた
- 設定画面のボタンは角丸にせず四角い表示にした（`FlatStyle.Flat`）。
  VRCollapse 側も設定画面を Transfontor と同じ即時保存方式に揃えた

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

## 変更内容

- `src/Transfontor/UI/SettingsForm.cs`
  - About 欄を追加: アプリ名「Transfontor」（太字）、バージョン表示、
    「アップデートを確認」ボタン。フォーム高さを 140 → 260 に広げた
  - 確認中はボタンを無効化して文言を変える。結果はダイアログで表示し、
    新しい版がある場合はダウンロードページを開くか確認する
  - フォームを閉じたら確認をキャンセルする
- `src/Transfontor/Core/UpdateChecker.cs`（新規）
  - GitHub Releases の最新タグ（`v` 接頭辞とプレリリース表記を除去）を
    現バージョン（アセンブリバージョン）と比較する
  - 新しい版がある場合はインストーラー資産の直接リンクを返し、
    無ければ Release ページを返す。自動ダウンロードはしない
  - タイムアウト10秒、User-Agent は `Transfontor/<バージョン>`
- `src/Transfontor/MainForm.cs`
  - トレイの About 項目を削除（設定欄に合流）。ハードコードされていた
    「Transfontor 0.3.0」のバージョン表示もこれで解消
- `src/Transfontor/Localization/Strings.cs`
  - `tray.about` を全言語から削除し、バージョン・確認ボタン・結果メッセージの
    キーを7言語分追加。全言語21キーで一致（`LocalizerTests` のキー一致条件を満たす）
- `src/Transfontor/Transfontor.csproj` / `Installer/Transfontor.iss`: 0.4.2
- `README.md` / `README.ja.md`: トレイメニュー説明から About を削除し、
  設定の説明にバージョン表示とアップデート確認を追記。バージョン表記を 0.4.2 に

## 静的確認の範囲と未確認事項

- 静的確認のみ（括弧バランス、言語キー一致、旧 About 参照の残存なし）。
  この環境には dotnet が無く、ビルドとテスト実行は未実施
- 実機確認: ビルドと `dotnet test`、設定画面の表示崩れが無いこと、
  最新版・新版あり・オフライン時の各ダイアログ、トレイから About が消えていること
- 反映時はタグ `v0.4.2` を push して Release にインストーラーを添付する。
  アップデート確認は Release が存在して初めて成立する
