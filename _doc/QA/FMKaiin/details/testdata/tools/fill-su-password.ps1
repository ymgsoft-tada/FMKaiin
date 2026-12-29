# fill-su-password.ps1 -Scenario <シナリオ.txt>[,<シナリオ.txt>...] -OutDir <書き出すフォルダー> -DbDir <検査用の DB のフォルダー> -Tree <FMKaiin のツリーの根> [-DbName <#db の名前>]
# SU（担当者コード 0）でログインするシナリオの「<SUのパスワード>」を、流すときに DB から読んだ値で埋めた写しを、OutDir に作る。
# 値はシナリオにも、このファイルにも書かない。画面にも出さない。
# - SU のパスワードは、シナリオの「#db <名前>」の DB（DbDir の <名前>.db）の t_tantosha から読む。DB は写しを開き、読んだら写しを消す
#   「#db」の無いシナリオ（前の作業フォルダーを使い回すもの）は、-DbName に元の DB の名前（qa-demo など）を渡す
# - DB のパスワードは、ツリーの FMKaiin\AppConst.cs の AppDBPassword から読む（F002 の道具と同じ）
# - Jet の OLE DB を使うので、32 ビットの PowerShell で流す
# - OutDir は作業フォルダー（リポジトリの外）にする。このファイルのあるリポジトリの中には書かない
param([string[]]$Scenario, [string]$OutDir, [string]$DbDir, [string]$Tree, [string]$DbName)
$ErrorActionPreference = 'Stop'
$mark = '<SUのパスワード>'
if ($null -eq $Scenario -or $Scenario.Count -eq 0 -or [string]::IsNullOrWhiteSpace($OutDir) -or [string]::IsNullOrWhiteSpace($DbDir) -or [string]::IsNullOrWhiteSpace($Tree)) { Write-Output 'NG 引数が空'; exit 2 }
if ([IntPtr]::Size -ne 4) { Write-Output 'NG 32 ビットの PowerShell で流す'; exit 2 }
if (-not (Test-Path -LiteralPath $OutDir -PathType Container)) { Write-Output "NG 書き出すフォルダーが無い: $OutDir"; exit 2 }
if (-not (Test-Path -LiteralPath $DbDir -PathType Container)) { Write-Output "NG DB のフォルダーが無い: $DbDir"; exit 2 }
$out = [IO.Path]::GetFullPath($OutDir).TrimEnd('\') + '\'

# このファイルのあるリポジトリの根（.git のあるフォルダー）の中には書かない
$repo = $PSScriptRoot
while ($repo -and -not (Test-Path -LiteralPath (Join-Path $repo '.git'))) { $repo = Split-Path -Parent $repo }
if ($repo -and $out.StartsWith(([IO.Path]::GetFullPath($repo).TrimEnd('\') + '\'), [StringComparison]::OrdinalIgnoreCase)) { Write-Output "NG リポジトリの中: $out"; exit 2 }

$const = Join-Path $Tree 'FMKaiin\AppConst.cs'
if (-not (Test-Path -LiteralPath $const)) { Write-Output "NG AppConst.cs が無い: $const"; exit 2 }
$m = [regex]::Match((Get-Content -LiteralPath $const -Encoding UTF8 -Raw), 'AppDBPassword\s*=\s*"([^"]*)"')
if (-not $m.Success) { Write-Output 'NG DB のパスワードが読めない'; exit 2 }
$dbPassword = $m.Groups[1].Value

$cache = @{}
function Get-SuPassword([string]$dbName) {
  if ($cache.ContainsKey($dbName)) { return $cache[$dbName] }
  $db = Join-Path $DbDir "$dbName.db"
  if (-not (Test-Path -LiteralPath $db)) { throw "DB が無い: $db" }
  $tmp = Join-Path $out ("_su-" + [Guid]::NewGuid().ToString('N') + '.db')
  Copy-Item -LiteralPath $db -Destination $tmp
  try {
    $cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$tmp;OLE DB Services=-4;Jet OLEDB:Database Password=$dbPassword")
    $cn.Open()
    try {
      $cmd = $cn.CreateCommand()
      $cmd.CommandText = 'SELECT TNT_Password FROM t_tantosha WHERE CD_Tanto = 0'
      $v = $cmd.ExecuteScalar()
    } finally { $cn.Close(); $cn.Dispose() }
  } finally {
    [GC]::Collect(); [GC]::WaitForPendingFinalizers()
    Remove-Item -LiteralPath $tmp -Force -ErrorAction SilentlyContinue
  }
  if ($null -eq $v -or $v -is [DBNull] -or [string]::IsNullOrEmpty([string]$v)) { throw "SU の行が無いか、パスワードが空: $db" }
  $cache[$dbName] = [string]$v
  return $cache[$dbName]
}

$utf8 = New-Object Text.UTF8Encoding($false)
$n = 0
foreach ($s in $Scenario) {
  if (-not (Test-Path -LiteralPath $s)) { Write-Output "NG シナリオが無い: $s"; exit 2 }
  $text = [IO.File]::ReadAllText($s, $utf8)
  if (-not $text.Contains($mark)) { Write-Output "NG $mark が無い: $s"; exit 2 }
  $dm = [regex]::Match($text, '(?m)^#db\s+(\S+)')
  if ($dm.Success) { $name = $dm.Groups[1].Value } elseif (-not [string]::IsNullOrWhiteSpace($DbName)) { $name = $DbName } else { Write-Output "NG #db の行が無い（-DbName で渡す）: $s"; exit 2 }
  $dest = Join-Path $out ([IO.Path]::GetFileName($s))
  if ([IO.Path]::GetFullPath($dest) -eq [IO.Path]::GetFullPath($s)) { Write-Output "NG 元のシナリオと同じ場所: $s"; exit 2 }
  [IO.File]::WriteAllText($dest, $text.Replace($mark, (Get-SuPassword $name)), $utf8)
  $n++
}
Write-Output "ok $n 本 -> $out"
