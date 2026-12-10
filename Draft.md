# Transfontor 仕様書

**Version:** 0.3.0  
**Status:** Draft  
**Platform:** Windows 10 / 11  
**Language:** C#  
**Framework:** .NET 10

---

## 1. 概要

### 1.1 プロジェクトの目的

Transfontorは、Windows上のテキスト入力欄で選択した文字列を、Unicodeの特殊な英数字に変換する常駐型デスクトップアプリケーションである。

ユーザーはテキストを選択し、Altキーを押しながら右クリックすることで変換メニューを呼び出せる。

メニューから変換スタイルを選択すると、選択中の文字列が対応するUnicode文字列に置き換えられる。

### 1.2 基本方針

- Windows上のさまざまなアプリケーションで利用できることを目指す。
- 通常の右クリック操作を妨げない。
- 必要なときだけ変換メニューを表示する。
- Unicode文字列への変換によって、アプリケーションに依存しない文字表現を実現する。
- 変換処理とUIを分離し、将来的な拡張を容易にする。

## 2. 対象環境

| 項目 | 仕様 |
|---|---|
| OS | Windows 10 / 11 |
| 開発言語 | C# |
| フレームワーク | .NET 10 |
| UI | WinFormsを基本とする |
| 常駐方式 | Windowsタスクトレイ |
| 文字コード | Unicode |
| データ管理 | JSON |

## 3. 基本機能

### 3.1 文字列の選択

ユーザーが任意のテキスト入力欄で変換したい文字列を選択する。

### 3.2 変換メニューの起動

以下の操作で変換メニューを表示する。

**Alt + 右クリック**

- 選択文字列が存在する場合に変換メニューを表示する。
- 選択文字列が存在しない場合は何も表示しない。
- 通常の右クリックは従来どおり動作させる。
- メニューはマウスカーソル付近に表示する。

### 3.3 フォント選択メニュー

メニュー名は「Transfontor」とする。

フォント名そのものを、それぞれのUnicodeスタイルで表示する。

メニュー項目は選択文字列に依存せず、常に固定とする。

スタイルが多いため、系統ごとにグループ化する。2 つ以上のスタイルを持つグループは第 1 階層にグループ名だけを表示し、サブメニューからボールド・イタリックなどを選ぶ。1 つだけのものは第 1 階層から直接選ぶ。

搭載する変換スタイルは以下の23種類。

| グループ | ID | スタイル名 | 表示形式 |
|---|---|---|---|
| Serif | bold | Bold | 𝐁𝐨𝐥𝐝 |
| Serif | italic | Italic | 𝐼𝑡𝑎𝑙𝑖𝑐 |
| Serif | bold-italic | Bold Italic | 𝑩𝒐𝒍𝒅 𝑰𝒕𝒂𝒍𝒊𝒄 |
| Sans-Serif | sans-serif | Regular | 𝖲𝖺𝗇𝗌-𝖲𝖾𝗋𝗂𝖿 |
| Sans-Serif | sans-serif-bold | Bold | 𝗦𝗮𝗻𝘀-𝗦𝗲𝗿𝗶𝗳 𝗕𝗼𝗹𝗱 |
| Sans-Serif | sans-serif-italic | Italic | 𝘚𝘢𝘯𝘴-𝘚𝘦𝘳𝘪𝘧 𝘐𝘵𝘢𝘭𝘪𝘤 |
| Sans-Serif | sans-serif-bold-italic | Bold Italic | 𝙎𝙖𝙣𝙨-𝙎𝙚𝙧𝙞𝙛 𝘽𝙤𝙡𝙙 𝙄𝙩𝙖𝙡𝙞𝙘 |
| Script | script | Regular | 𝒮𝒸𝓇𝒾𝓅𝓉 |
| Script | bold-script | Bold | 𝓑𝓸𝓵𝓭 𝓢𝓬𝓻𝓲𝓹𝓽 |
| Script | chancery | Chancery | 𝒞𝒽𝒶𝓃𝒸ℯ𝓇𝓎 (大文字に U+FE00 を付与) |
| Fraktur | fraktur | Regular | 𝔉𝔯𝔞𝔨𝔱𝔲𝔯 |
| Fraktur | bold-fraktur | Bold | 𝕭𝖔𝖑𝖉 𝕱𝖗𝖆𝖐𝖙𝖚𝖗 |
| (直接) | monospace | Monospace | 𝙼𝚘𝚗𝚘𝚜𝚙𝚊𝚌𝚎 |
| (直接) | double-struck | Double-Struck | 𝔻𝕠𝕦𝕓𝕝𝕖-𝕊𝕥𝕣𝕦𝕔𝕜 |
| Circled | circled | Regular | Ⓒⓘⓡⓒⓛⓔⓓ |
| Circled | negative-circled | Negative | 🅒🅘🅡🅒🅛🅔🅓 |
| Squared | squared | Regular | 🄻🄰🅃🄸🄽 |
| Squared | negative-squared | Negative | 🅻🅰🆃🅸🅽 |
| (直接) | parenthesized | Parenthesized | ⒧⒜⒯⒤⒩ |
| (直接) | small-capitals | Small Capitals | Sᴍᴀʟʟ Cᴀᴘɪᴛᴀʟs |
| (直接) | fullwidth | Fullwidth | Ｆｕｌｌｗｉｄｔｈ |
| Super/Sub | superscript | Superscript | ᴬᴮᶜᵈ |
| Super/Sub | subscript | Subscript | ₐₑₒₓ |

※表示形式は実装時にUnicodeの対応状況を確認する。

## 4. Unicode変換仕様

### 4.1 変換対象

初期バージョンではラテンアルファベットを主な変換対象とする。

- A～Z
- a～z

数字や記号については、各スタイルに対応するUnicode文字が存在する場合に変換する。

### 4.2 未対応文字

変換先が存在しない文字は、元の文字をそのまま保持する。

例：

- 空白
- 日本語
- 漢字
- 対応していない記号

### 4.3 文字列の保持

変換対象外の文字を削除したり、勝手に別の文字に置き換えたりしない。

### 4.4 Unicodeマッピング

各スタイルは、入力文字と出力文字の対応関係を持つ。

変換処理はUIから独立したクラスとして実装する。

## 5. 文字列置換

### 5.1 基本処理

1. 選択文字列を取得する。
2. 変換メニューを表示する。
3. ユーザーが変換スタイルを選択する。
4. Unicode変換エンジンで変換する。
5. 変換結果を元の選択範囲に貼り付ける。
6. クリップボードの元の内容を可能な限り復元する。

### 5.2 文字列の取得

基本方式はクリップボードを利用したCtrl+Cとする。

UI Automationなど、別の取得方法も将来的な補助手段として検討する。

### 5.3 文字列の置換

基本方式はClipboardとSendInputを利用したCtrl+Vとする。

### 5.4 クリップボード保護

変換処理の前に元のクリップボード内容を退避し、処理後に復元する。

他アプリケーションによるクリップボード変更や、復元に失敗した場合についても考慮する。

## 6. 常駐機能

Transfontorはタスクトレイに常駐する。

タスクトレイメニューには以下の機能を用意する。

- 有効 / 無効の切り替え
- 設定画面の表示
- バージョン情報
- アプリケーションの終了

## 7. 設定機能

### 7.1 実装済み

- 表示言語の選択（設定画面のプルダウン）
  - 対応言語: English / 日本語 / Deutsch / 한국어 / 简体中文 / 繁體中文 / Türkçe
  - 初回起動時は OS の表示言語に合わせ、未対応の言語は English とする。
  - 選択は即座にトレイメニューと設定画面へ反映し、`settings.json` の `Language` に保存する。
  - 翻訳対象はトレイメニュー・設定画面・通知。フォントメニューの名前（Bold など）は変換結果そのものなので翻訳しない。
- 起動方法の選択（トレイメニュー）
- バージョン情報画面での更新確認
  - GitHub の最新リリースのタグと、実行中のバージョン（csproj の `Version`）を比較する。
  - 新しいバージョンがあれば、リリースの `Transfontor*.exe`（`Setup` を含むものを優先）をダウンロードして起動できる。ダイジェスト（SHA-256）が付いていれば検証する。
  - インストーラーは、起動中の Transfontor を検出すると終了を促し、終了後にインストールを進める（`CloseApplications=yes`）。

### 7.2 将来実装する設定

- Alt + 右クリックの有効 / 無効
- グローバルショートカットの変更
- Windows起動時の自動起動
- それぞれの変換スタイルの有効 / 無効
- 対象アプリケーションの除外
- クリップボード復元の設定

## 8. システム構成

### 8.1 推奨ディレクトリ構成

```text
Transfontor/
├── src/
│   ├── Transfontor/
│   │   ├── Program.cs
│   │   ├── Core/
│   │   │   ├── UnicodeConverter.cs
│   │   │   ├── FontDefinition.cs
│   │   │   └── FontManager.cs
│   │   ├── Input/
│   │   │   ├── MouseHook.cs
│   │   │   ├── KeyboardHook.cs
│   │   │   └── SelectionManager.cs
│   │   ├── Clipboard/
│   │   │   └── ClipboardManager.cs
│   │   ├── UI/
│   │   │   ├── FontMenu.cs
│   │   │   ├── SettingsForm.cs
│   │   │   └── TrayManager.cs
│   │   └── Configuration/
│   │       └── SettingsManager.cs
│   └── Transfontor.Tests/
│       ├── UnicodeConverterTests.cs
│       └── FontManagerTests.cs
├── Data/
│   └── fonts/
├── installer/
├── README.md
└── LICENSE
```

### 8.2 各コンポーネントの役割

| コンポーネント | 役割 |
|---|---|
| UnicodeConverter | 文字列のUnicode変換 |
| FontDefinition | 変換スタイルの定義 |
| FontManager | 定義の読み込みと管理 |
| MouseHook | マウス操作の検知 |
| KeyboardHook | キーボード操作の検知 |
| SelectionManager | 選択文字列の取得 |
| ClipboardManager | クリップボード管理 |
| FontMenu | フォント選択メニュー |
| TrayManager | タスクトレイ管理 |
| SettingsManager | 設定の保存と読み込み |

## 9. 開発段階

| 段階 | 内容 |
|---|---|
| Phase 1 | Unicode変換エンジンの実装 |
| Phase 2 | 11種類の変換定義の作成 |
| Phase 3 | フォント選択メニューの実装 |
| Phase 4 | マウス・キーボード監視 |
| Phase 5 | 選択文字列の取得 |
| Phase 6 | 自動置換とクリップボード復元 |
| Phase 7 | タスクトレイと設定機能 |
| Phase 8 | テスト・インストーラー作成 |
| Phase 9 | GitHubでの公開 |

## 10. 動作上の制約

以下の制約を認識したうえで開発する。

- すべてのアプリケーションで文字列取得・置換が保証されるわけではない。
- 管理者権限の異なるアプリケーション間では入力操作が制限される場合がある。
- 独自のテキスト入力欄やゲーム内入力欄では動作しない可能性がある。
- Unicode文字の表示は、利用環境のフォント対応状況に依存する。
- すべてのラテン文字に対して、すべての変換スタイルが存在するわけではない。
- クリップボードを利用するため、他アプリケーションとの競合に注意する。

## 11. 将来的な拡張

初期バージョンでは実装しないが、以下を検討する。

- 変換前に戻す機能
- メニューの順序カスタマイズ
- 多言語対応

---

## 12. 初期バージョンの完成条件

以下を満たした時点で初期バージョンを完成とする。

- Windows上で常駐できる。
- Alt + 右クリックで変換メニューが表示される。
- 11種類のスタイルが選択できる。
- メニュー項目がそれぞれのUnicodeスタイルで表示される。
- 選択した文字列が正しく変換される。
- 未対応文字が保持される。
- 変換後の文字列が元の選択範囲に置き換わる。
- 通常の右クリック操作を妨げない。
- クリップボードの内容が可能な限り保持される。
