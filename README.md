# Transfontor

Windows 10 / 11 向けの、選択した文字列を Unicode 数学記号スタイルへ変換する常駐型デスクトップアプリケーションです。

## 動作

1. 対象のテキストを選択します。
2. Alt キーを押しながら右クリックします(トレイの「起動方法」で Ctrl+Alt+右クリック、Alt+中クリックなどへ変更可。Ctrl+Alt+F でも呼び出せます)。
3. 表示された「Transfontor」メニューからスタイルを選択します。
4. メニュー項目を選んだ時点で選択範囲をコピーし、変換後の Unicode 文字列に置き換えます。

## ビルド

```powershell
dotnet restore Transfontor.slnx
dotnet build Transfontor.slnx
dotnet test Transfontor.slnx --no-build
```

実行:

```powershell
dotnet run --project src\Transfontor\Transfontor.csproj
```
