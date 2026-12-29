# 検査用の写しの DB（Jet）の、全部の表の全部の行・列を書き出す（X05 の DB の比べ用）。
# 使い方: dumpall.ps1 -Db <写しの DB> -Out <出力.tsv> -Password <パスワード> -Tmp <開くための写しの置き場（上書きする。消さない）>
# 1 行 = 表<TAB>行の鍵<TAB>列<TAB>値。行の鍵は ID_Auto（無い表は 1 列め）。DB は写してから開き、もとの DB には触らない
param([string]$Db, [string]$Out, [string]$Password, [string]$Tmp)
$ErrorActionPreference = 'Stop'
if ([string]::IsNullOrEmpty($Db) -or [string]::IsNullOrEmpty($Out) -or [string]::IsNullOrEmpty($Password) -or [string]::IsNullOrEmpty($Tmp)) { Write-Error 'Db・Out・Password・Tmp を指定してください'; exit 2 }
if (-not (Test-Path -LiteralPath $Db)) { Write-Error "DB が無い: $Db"; exit 2 }
$outDir = Split-Path -Parent ([IO.Path]::GetFullPath($Out))
if (-not (Test-Path -LiteralPath $outDir)) { Write-Error "出力のフォルダーが無い: $outDir"; exit 2 }
$tmp = $Tmp
Copy-Item -LiteralPath $Db -Destination $tmp -Force
$cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$tmp;OLE DB Services=-4;Jet OLEDB:Database Password=$Password")
$cn.Open()
$sb = New-Object Text.StringBuilder
$schema = $cn.GetOleDbSchemaTable([System.Data.OleDb.OleDbSchemaGuid]::Tables, $null)
$names = @($schema.Rows | Where-Object { $_['TABLE_TYPE'] -eq 'TABLE' } | ForEach-Object { [string]$_['TABLE_NAME'] } | Sort-Object)
foreach ($t in $names) {
  $da = New-Object System.Data.OleDb.OleDbDataAdapter("SELECT * FROM [$t]", $cn)
  $dt = New-Object Data.DataTable
  [void]$da.Fill($dt)
  $key = if ($dt.Columns.Contains('ID_Auto')) { 'ID_Auto' } else { $dt.Columns[0].ColumnName }
  [void]$sb.Append("#count`t$t`t$($dt.Rows.Count)`n")
  foreach ($r in $dt.Rows) {
    foreach ($c in $dt.Columns) {
      $v = $r[$c]
      if ($v -is [DBNull]) { $s = 'NULL' }
      elseif ($v -is [datetime]) { $s = $v.ToString('yyyy/MM/dd HH:mm:ss') }
      elseif ($v -is [byte[]]) { $s = 'bytes:' + $v.Length }
      else { $s = "'" + ([string]$v).Replace("`r", '\r').Replace("`n", '\n').Replace("`t", '\t') + "'" }
      [void]$sb.Append("$t`t$($r[$key])`t$($c.ColumnName)`t$s`n")
    }
  }
}
$cn.Close(); $cn.Dispose(); $cn = $null
[GC]::Collect(); [GC]::WaitForPendingFinalizers()
[IO.File]::WriteAllText($Out, $sb.ToString(), (New-Object Text.UTF8Encoding($false)))
