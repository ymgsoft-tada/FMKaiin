<#
    Check-SetupVersion.ps1
    [作成者 CC] 2026/12/04

    AppConst.cs のバージョン（AppMajor + AppMinor + AppRevision）と、
    AppSetup.vdproj の ProductVersion が同じかを確かめる。
    AppSetup.vdproj の PreBuildEvent から呼ばれる。

    終了コード 0 = 一致、1 = 不一致または読み取り失敗（インストーラーのビルドが止まる）

    バージョンを上げるときは AppConst.cs を先に直し、Visual Studio で AppSetup の
    プロパティ「Version」を同じ値にする（ProductCode の変更には「はい」と答える）。

    このファイルは UTF-8（BOM 付き）で保存する。Windows PowerShell 5.1 は BOM が無いと
    日本語を読み違える。
#>
$ErrorActionPreference = 'Stop'

$root    = Split-Path -Parent $PSScriptRoot
$constCs = Join-Path $root 'FMKaiin\AppConst.cs'
$vdproj  = Join-Path $root 'AppSetup\AppSetup.vdproj'

function Get-ConstValue([string] $text, [string] $name) {
    $m = [regex]::Match($text, 'const\s+string\s+' + $name + '\s*=\s*"([^"]*)"')
    if (-not $m.Success) {
        Write-Host "[Check-SetupVersion] ERROR: AppConst.cs から $name を読み取れません。"
        exit 1
    }
    return $m.Groups[1].Value
}

$csText = [System.IO.File]::ReadAllText($constCs, [System.Text.Encoding]::UTF8)
$appVersion = (Get-ConstValue $csText 'AppMajor') + (Get-ConstValue $csText 'AppMinor') + (Get-ConstValue $csText 'AppRevision')

$vdText = [System.IO.File]::ReadAllText($vdproj, [System.Text.Encoding]::UTF8)
$m = [regex]::Match($vdText, '"ProductVersion"\s*=\s*"8:([^"]*)"')
if (-not $m.Success) {
    Write-Host '[Check-SetupVersion] ERROR: AppSetup.vdproj から ProductVersion を読み取れません。'
    exit 1
}
$setupVersion = $m.Groups[1].Value

if ($appVersion -ne $setupVersion) {
    Write-Host '[Check-SetupVersion] ERROR: バージョンが一致しません。'
    Write-Host "[Check-SetupVersion]   AppConst.cs      : $appVersion"
    Write-Host "[Check-SetupVersion]   AppSetup.vdproj  : $setupVersion"
    Write-Host '[Check-SetupVersion]   AppSetup のプロパティ「Version」を AppConst.cs に合わせてください。'
    exit 1
}

Write-Host "[Check-SetupVersion] OK: $appVersion"
exit 0
