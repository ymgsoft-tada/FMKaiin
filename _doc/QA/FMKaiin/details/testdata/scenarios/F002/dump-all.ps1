# dump-all.ps1 -Db <DB> -Out <出力 .tsv> -Tree <FMKaiin のツリーの根>
# DB の全部の表・全部の列を、1 行 1 レコードのタブ区切りで書き出す（表ごとに行を並べ替える）。
# DB のパスワードは、ツリーの AppConst.cs から読む（このファイルには書かない）。DB は写しを開く。
param([string]$Db, [string]$Out, [string]$Tree)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrWhiteSpace($Db) -or [string]::IsNullOrWhiteSpace($Out) -or [string]::IsNullOrWhiteSpace($Tree)) { Write-Output 'NG 引数が空'; exit 2 }
if (-not (Test-Path -LiteralPath $Db)) { Write-Output "NG DB が無い: $Db"; exit 2 }
# 書き出してよいフォルダーの根。使う人の作業フォルダー（リポジトリの外）に書き換える
$work = '<作業フォルダー>'
$full = [IO.Path]::GetFullPath($Out)
if (-not $full.StartsWith($work, [StringComparison]::OrdinalIgnoreCase)) { Write-Output "NG 作業フォルダーの外: $full"; exit 2 }
$src = Get-Content -LiteralPath (Join-Path $Tree 'FMKaiin\AppConst.cs') -Encoding UTF8 -Raw
$m = [regex]::Match($src, 'AppDBPassword\s*=\s*"([^"]*)"')
if (-not $m.Success) { Write-Output 'NG パスワードが読めない'; exit 2 }
$tmp = "$full.tmp.db"
Copy-Item -LiteralPath $Db -Destination $tmp -Force
$cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$tmp;OLE DB Services=-4;Jet OLEDB:Database Password=$($m.Groups[1].Value)")
$cn.Open()
$names = @()
foreach ($r in $cn.GetSchema('Tables').Rows) { if ($r['TABLE_TYPE'] -eq 'TABLE') { $names += [string]$r['TABLE_NAME'] } }
$sb = New-Object Text.StringBuilder
foreach ($t in ($names | Sort-Object)) {
  $da = New-Object System.Data.OleDb.OleDbDataAdapter("SELECT * FROM [$t]", $cn); $dt = New-Object Data.DataTable; [void]$da.Fill($dt)
  $cols = ($dt.Columns | ForEach-Object { $_.ColumnName }) -join ','
  [void]$sb.Append("#`t$t`t$($dt.Rows.Count)`t$cols`n")
  $lines = New-Object System.Collections.Generic.List[string]
  foreach ($r in $dt.Rows) {
    $vals = foreach ($c in $dt.Columns) { $v = $r[$c]; if ($v -is [DBNull]) { 'NULL' } elseif ($v -is [datetime]) { $v.ToString('yyyy/MM/dd HH:mm:ss') } elseif ($v -is [byte[]]) { 'bin:' + [BitConverter]::ToString((New-Object Security.Cryptography.SHA256Managed).ComputeHash($v)).Replace('-','').Substring(0,16) } else { "'" + ([string]$v).Replace("`r",'\r').Replace("`n",'\n').Replace("`t",'\t') + "'" } }
    $lines.Add("$t`t" + ($vals -join "`t"))
  }
  $lines.Sort([StringComparer]::Ordinal)
  foreach ($l in $lines) { [void]$sb.Append($l).Append("`n") }
}
$cn.Close(); $cn.Dispose(); $cn = $null; [GC]::Collect(); [GC]::WaitForPendingFinalizers()
[IO.File]::WriteAllText($full, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))
Write-Output "ok $($names.Count) 表 -> $full"
