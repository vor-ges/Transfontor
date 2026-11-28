# Transfontor インストーラーのビルド (publish → Inno Setup コンパイル)
# 使い方:  powershell -ExecutionPolicy Bypass -File installer\build.ps1 [-FrameworkDependent] [-IsccPath <ISCC.exe のパス>]
#   既定: .NET ランタイム同梱 (self-contained, サイズ大・利用者側の準備不要)
#   -FrameworkDependent: ランタイム非同梱 (サイズ小・利用者に .NET 10 Desktop Runtime が必要)
#   -IsccPath: ISCC.exe が自動で見つからないときに場所を指定する
param(
    [switch]$FrameworkDependent,
    [string]$IsccPath
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root 'publish'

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

# --- publish ---
if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
dotnet publish (Join-Path $root 'src\Transfontor\Transfontor.csproj') `
    -c Release -r win-x64 --self-contained $selfContained -o $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish に失敗しました' }

# --- インストーラー ---
& $iscc (Join-Path $PSScriptRoot 'Transfontor.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup のコンパイルに失敗しました' }
Write-Host "完了: $(Join-Path $PSScriptRoot 'Output')"
