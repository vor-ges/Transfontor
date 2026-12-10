# Transfontor インストーラーのビルド (テスト → publish → Inno Setup コンパイル)
# 使い方:  リポジトリ直下の build.bat を実行する (ダブルクリック可)
#   または powershell -ExecutionPolicy Bypass -File installer\build.ps1 [-FrameworkDependent] [-SkipTests] [-IsccPath <ISCC.exe のパス>]
#   既定: .NET ランタイム同梱 (self-contained, サイズ大・利用者側の準備不要)
#   -FrameworkDependent: ランタイム非同梱 (サイズ小・利用者に .NET 10 Desktop Runtime が必要)
#   -SkipTests: dotnet test を省略する
#   -IsccPath: ISCC.exe が自動で見つからないときに場所を指定する
# バージョンは src\Transfontor\Transfontor.csproj の <Version> が正本で、
# インストーラーにもその値が渡る (Transfontor.iss 側の数値と食い違っても csproj が優先される)
param(
    [switch]$FrameworkDependent,
    [switch]$SkipTests,
    [string]$IsccPath
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root 'publish'
$project = Join-Path $root 'src\Transfontor\Transfontor.csproj'
$testProject = Join-Path $root 'src\Transfontor.Tests\Transfontor.Tests.csproj'

# --- バージョン (csproj が正本) ---
$versionMatch = Select-String -Path $project -Pattern '<Version>([^<]+)</Version>' | Select-Object -First 1
if (-not $versionMatch) { throw "バージョンを読み取れません: $project" }
$version = $versionMatch.Matches[0].Groups[1].Value
Write-Host "Version: $version"

# --- ISCC.exe を探す (publish の前に確認して、無駄なビルドを避ける) ---
$candidates = @()
if ($IsccPath) { $candidates += $IsccPath }

# 注意: "$env:ProgramFiles(x86)" は正しく展開されないので ${env:ProgramFiles(x86)} と書く
$bases = @(${env:ProgramFiles(x86)}, $env:ProgramFiles, (Join-Path $env:LOCALAPPDATA 'Programs')) |
    Where-Object { $_ }
foreach ($base in $bases) {
    $candidates += Get-ChildItem -Path $base -Filter 'Inno Setup*' -Directory -ErrorAction SilentlyContinue |
        Sort-Object Name -Descending |
        ForEach-Object { Join-Path $_.FullName 'ISCC.exe' }
}

$iscc = $candidates | Where-Object { $_ -and (Test-Path $_) } | Select-Object -First 1
if (-not $iscc) {
    $command = Get-Command ISCC.exe -ErrorAction SilentlyContinue
    if ($command) { $iscc = $command.Source }
}
if (-not $iscc) {
    throw 'ISCC.exe が見つかりません。Inno Setup 6.3 以降をインストールするか、-IsccPath で ISCC.exe の場所を指定してください'
}
Write-Host "ISCC: $iscc"

# --- テスト ---
if (-not $SkipTests) {
    dotnet test $testProject -c Release
    if ($LASTEXITCODE -ne 0) { throw 'dotnet test に失敗しました' }
}

# --- publish ---
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
dotnet publish $project `
    -c Release -r win-x64 --self-contained $selfContained -o $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish に失敗しました' }

# exe が無い publish でインストーラーを作らないための確認
$exe = Join-Path $publish 'Transfontor.exe'
if (-not (Test-Path $exe)) {
    throw "publish\Transfontor.exe が生成されていません。publish 出力が不完全です: $publish"
}

# --- インストーラー ---
& $iscc "/DMyAppVersion=$version" (Join-Path $PSScriptRoot 'Transfontor.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup のコンパイルに失敗しました' }

$installer = Join-Path $PSScriptRoot "Output\Transfontor-Setup-$version.exe"
if (-not (Test-Path $installer)) {
    throw "インストーラーが生成されていません: $installer"
}
$sizeMb = [math]::Round((Get-Item $installer).Length / 1MB, 1)
Write-Host "完了: $installer ($sizeMb MB)"
