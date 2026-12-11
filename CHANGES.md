# Transfontor 0.4.3 変更内容（2026-12-11）

設定画面の構成を VRCollapse 側に寄せた。アプリ名の表示を削除し、
バージョン表示と確認ボタンの並びを VRCollapse と同じにした。
Close ボタンの枠も他のボタンと同じ細さにした（既定ボタンの
太い枠を避けるため、Enter での閉じは無効、Esc は有効）。
インストーラーに実行中アプリの自動終了（CloseApplications）を
追加し、VRCollapse と同じ挙動にした。

## アップデート確認の統一

アップデート確認の2実装併存を解消する統一版。設定画面の動き
（確認ボタン → ダイアログ → ダウンロード先を開く）は変えず、
中身を厳密な解析に寄せた。バージョンは 0.4.2 → 0.4.3。

## アップデート確認の統一

- `src/Transfontor/Core/UpdateChecker.cs` を統一版に書き換えた
  - 設定画面が使う API（`CheckAsync`、`CurrentVersionText`、
    `UpdateCheckResult`）はそのまま。`SettingsForm.cs` は無変更
  - 資産の選別を厳密化: `Transfontor` で始まる `.exe` で、自リポジトリの
    `releases/download` 配下の URL だけを受け付け、`Setup` を含むものを
    優先する（従来は最初に見つかった `.exe` を無検証で返していた）
  - Release ページ URL が自リポジトリ配下でなければ一覧ページに落とす
  - タイムアウト時に失敗表示が出なかった不具合を修正（タイムアウトの
    `TaskCanceledException` を自分のキャンセルと誤認していた）
  - バージョンの基準を `AppInfo` に一本化（従来は Core 側でも
    アセンブリバージョンを別に読んでいた）
  - SHA-256 ダイジェストは解析結果として保持するが、ブラウザで開く
    方式では検証に使わない（アプリ内ダウンロードに移行する場合の材料）
  - `HttpClient` は遅延生成のまま（静的初期化順に依存しない）
- 削除（`git rm`）:
  - `src/Transfontor/Updates/UpdateChecker.cs`（未使用の別実装。
    解析ロジックは統一版へ移した）
  - `src/Transfontor/UI/AboutForm.cs`（どこからも開かれない死にコード。
    使う `tray.about` / `about.*` 言語キーは `Strings.cs` に無く、
    開けばキー文字列そのものが表示される状態だった）
  - `update-check.patch`（適用済み）
- `src/Transfontor.Tests/UpdateCheckerTests.cs`:
  `using` を `Transfontor.Updates` → `Transfontor.Core` に変更し、
  他リポジトリの Release ページを落とすテストを1件追加（計10件）
- `Draft.md`: 更新確認の仕様を実態（設定画面・ブラウザで開く方式）に
  合わせて書き換えた。実在しない `CloseApplications=yes` の記述も削除
- `src/Transfontor/Transfontor.csproj` / `Installer/Transfontor.iss`: 0.4.3

## 既知の残件（未対応）

- `Draft.md`（仕様書）の内容は更新確認の節以外 0.3.0 時点のまま

## 確認の範囲

- 静的確認のみ（括弧バランス、参照シンボルの一致）。ビルドとテスト実行は
  Windows 実機側で確認する（`build.bat` が publish 前にテストを走らせる）
- アップデート確認は Release が存在して初めて成立する
