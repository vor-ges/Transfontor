# Transfontor インストーラーのビルド (publish → Inno Setup コンパイル)
# 使い方:  powershell -File installer\build.ps1 [-FrameworkDependent]
#   既定: .NET ランタイム同梱 (self-contained, サイズ大・利用者側の準備不要)
#   -FrameworkDependent: ランタイム非同梱 (サイズ小・利用者に .NET 10 Desktop Runtime が必要)
param([switch]$FrameworkDependent)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $PSScriptRoot
$publish = Join-Path $root 'publish'

if (Test-Path $publish) { Remove-Item $publish -Recurse -Force }

$selfContained = if ($FrameworkDependent) { 'false' } else { 'true' }
dotnet publish (Join-Path $root 'src\Transfontor\Transfontor.csproj') `
    -c Release -r win-x64 --self-contained $selfContained -o $publish
if ($LASTEXITCODE -ne 0) { throw 'dotnet publish に失敗しました' }

$iscc = @(
    "$env:ProgramFiles(x86)\Inno Setup 6\ISCC.exe",
    "$env:ProgramFiles\Inno Setup 6\ISCC.exe",
    "$env:LOCALAPPDATA\Programs\Inno Setup 6\ISCC.exe"
) | Where-Object { Test-Path $_ } | Select-Object -First 1
if (-not $iscc) { $iscc = (Get-Command ISCC.exe -ErrorAction SilentlyContinue).Source }
if (-not $iscc) { throw 'ISCC.exe が見つかりません。Inno Setup 6.3 以降をインストールしてください' }

& $iscc (Join-Path $PSScriptRoot 'Transfontor.iss')
if ($LASTEXITCODE -ne 0) { throw 'Inno Setup のコンパイルに失敗しました' }
Write-Host "完了: $(Join-Path $PSScriptRoot 'Output')"
