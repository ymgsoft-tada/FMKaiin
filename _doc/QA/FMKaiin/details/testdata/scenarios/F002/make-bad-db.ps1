# make-bad-db.ps1 -Src <元の DB> -OutDir <出力フォルダー> -Tree <FMKaiin のツリーの根> -Work <作業の根>
# データ復旧の誤りを試すための DB を、元の DB の写しから作る（元の DB は変えない）。
#   upper.db    : t_basic の DB の版を 9.9.9 にしたもの（新しい版のデータ）
#   notkaiin.db : t_kaiin の表を消したもの（会員管理のデータではない）
param([string]$Src, [string]$OutDir, [string]$Tree, [string]$Work)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Src) -or [string]::IsNullOrWhiteSpace($OutDir) -or [string]::IsNullOrWhiteSpace($Tree) -or [string]::IsNullOrWhiteSpace($Work)) { Write-Output 'NG 引数が空'; exit 2 }
# 書き出してよいのは、作業の根（リポジトリの外）の中だけ
$root = [IO.Path]::GetFullPath($Work).TrimEnd('\') + '\'
$dir = [IO.Path]::GetFullPath($OutDir)
if (-not $dir.StartsWith($root, [StringComparison]::OrdinalIgnoreCase)) { Write-Output "NG 作業フォルダーの外: $dir"; exit 2 }
$code = Get-Content -LiteralPath (Join-Path $Tree 'FMKaiin\AppConst.cs') -Encoding UTF8 -Raw
$m = [regex]::Match($code, 'AppDBPassword\s*=\s*"([^"]*)"')
if (-not $m.Success) { Write-Output 'NG パスワードが読めない'; exit 2 }
New-Item -ItemType Directory -Force -Path $dir | Out-Null
function Invoke-OnCopy([string]$name, [string]$sql) {
  $p = Join-Path $dir $name
  Copy-Item -LiteralPath $Src -Destination $p -Force
  $cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$p;OLE DB Services=-4;Jet OLEDB:Database Password=$($m.Groups[1].Value)")
  $cn.Open()
  $cmd = $cn.CreateCommand(); $cmd.CommandText = $sql; $n = $cmd.ExecuteNonQuery()
  $cn.Close(); $cn.Dispose(); [GC]::Collect(); [GC]::WaitForPendingFinalizers()
  Write-Output "ok $name ($n)"
}
Invoke-OnCopy 'upper.db' "UPDATE t_basic SET BAS_DBVersion = '9.9.9'"
Invoke-OnCopy 'notkaiin.db' 'DROP TABLE t_kaiin'
