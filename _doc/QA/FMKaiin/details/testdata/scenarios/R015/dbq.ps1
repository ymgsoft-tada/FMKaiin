# R015-R017: run a SELECT on a COPY of a QA database and write the rows as UTF-8 TSV.
# usage (32-bit PowerShell, through QaHidden.exe): dbq.ps1 <db file (a copy)> <out.tsv> <sql>
param([string]$Db, [string]$Out, [string]$Sql)
$ErrorActionPreference = 'Stop'
$cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$Db;Mode=Read;OLE DB Services=-4;Jet OLEDB:Database Password=ymg884")
$cn.Open()
$cmd = $cn.CreateCommand()
$cmd.CommandText = $Sql
$da = New-Object System.Data.OleDb.OleDbDataAdapter($cmd)
$dt = New-Object System.Data.DataTable
[void]$da.Fill($dt)
$cn.Close()
$sb = New-Object System.Text.StringBuilder
[void]$sb.AppendLine((($dt.Columns | ForEach-Object { $_.ColumnName }) -join "`t"))
foreach ($r in $dt.Rows) {
	$vals = foreach ($c in $dt.Columns) { $v = $r[$c]; if ($v -is [DateTime]) { $v.ToString('yyyy/MM/dd') } else { ([string]$v) -replace "[`t`r`n]", ' ' } }
	[void]$sb.AppendLine(($vals -join "`t"))
}
[IO.File]::WriteAllText($Out, $sb.ToString(), (New-Object System.Text.UTF8Encoding($false)))
