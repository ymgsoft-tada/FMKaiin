# X04: テンプレート DB の写しの、版と、0.4.0 で足す列（t_kaiin.Kaiin_Memo）の有無を見る。読むだけ
param([string]$Db = '', [string]$AppConst = '')
if ([string]::IsNullOrWhiteSpace($Db) -or [string]::IsNullOrWhiteSpace($AppConst)) { Write-Output '-Db と -AppConst を指定してください'; exit 2 }
if (-not (Test-Path $Db) -or -not (Test-Path $AppConst)) { Write-Output 'ファイルがありません'; exit 2 }
$pw = (Select-String -Path $AppConst -Pattern 'AppDBPassword\s*=\s*"([^"]*)"').Matches[0].Groups[1].Value
$c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$Db;Jet OLEDB:Database Password=$pw;Mode=Read")
$c.Open()
try {
	$cmd = $c.CreateCommand(); $cmd.CommandText = 'SELECT BAS_DBVersion FROM t_basic'; Write-Output ("版: " + $cmd.ExecuteScalar())
	try { $cmd.CommandText = 'SELECT COUNT(Kaiin_Memo) FROM t_kaiin'; [void]$cmd.ExecuteScalar(); Write-Output 'Kaiin_Memo: あり' } catch { Write-Output 'Kaiin_Memo: なし' }
} finally { $c.Close() }
