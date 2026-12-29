# 品質検査に使う DB（デモ用・境界用・負荷用）と、その期待値を作る。使い方と決まりは README.md。
#
# 32bit 版の PowerShell で実行する（Jet OLEDB 4.0 が 32bit のため）。入れるデータは、すべて架空。
param(
	[Parameter(Mandatory = $true)][ValidateSet('demo', 'boundary', 'load')][string]$Set,
	[Parameter(Mandatory = $true)][string]$OutDir,
	[string]$Tree,
	[string]$ExpectedDir,
	[string]$Password = 'ymg884'
)

$ErrorActionPreference = 'Stop'
if (-not $Tree) { $Tree = Join-Path $PSScriptRoot '..\..\..\..\..' }      # FMKaiin のツリーの根
if (-not $ExpectedDir) { $ExpectedDir = Join-Path $PSScriptRoot 'expected' }
if ([IntPtr]::Size -ne 4) { throw '32bit 版の PowerShell（SysWOW64）で実行してください。' }

$template = [IO.Path]::GetFullPath((Join-Path $Tree 'FMKaiin\bin\Debug\system\Data.mdb'))
$baseTool = [IO.Path]::GetFullPath((Join-Path $Tree '_doc\manual\tools\make-demo-db.ps1'))
if (-not (Test-Path $template)) { throw "テンプレート DB が見つかりません: $template" }

# --- 書き込んでよい場所かを確かめる ---
$OutDir = [IO.Path]::GetFullPath($OutDir)
$db = Join-Path $OutDir "qa-$Set.db"
$mark = Join-Path $OutDir "qa-$Set.made-by-make-qa-db.txt"   # この道具が作った DB の目印
if (("$OutDir\" -replace '/', '\') -match '\\bin\\') { throw "bin フォルダーの中には書き込みません: $OutDir" }
if ((Test-Path $db) -and -not (Test-Path $mark)) { throw "この道具が作ったものではないファイルがあります: $db" }
[void][IO.Directory]::CreateDirectory($OutDir)
$work = Join-Path $OutDir "qa-$Set.tmp"
if (Test-Path $work) { throw "作りかけのフォルダーがあります。中を確かめて、消してからやり直してください: $work" }
[void][IO.Directory]::CreateDirectory($work)
$tmpDb = Join-Path $work 'Data.db'

Add-Type -TypeDefinition ([IO.File]::ReadAllText((Join-Path $PSScriptRoot 'QaDb.cs'), [Text.Encoding]::UTF8)) -ReferencedAssemblies System.Data, System.Core, System.Xml

$watch = [Diagnostics.Stopwatch]::StartNew()
$inv = [Globalization.CultureInfo]::InvariantCulture
function D([string]$ymd) { return [datetime]::ParseExact($ymd, 'yyyy/MM/dd', $inv) }
$stamp = [datetime]::ParseExact('2026/12/01 10:00', 'yyyy/MM/dd HH:mm', $inv)   # 基準日。最終更新などに使う
$rnd = New-Object Random 20261201
$cn = $null
$nextId = @{}

function Open-Db {
	# 排他で開く（1 回で多くの行を入れても、Jet のロックの数の上限に当たらないようにするため）
	$script:cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$tmpDb;Mode=Share Exclusive;OLE DB Services=-4;Jet OLEDB:Database Password=$Password")
	$cn.Open()
	$script:tran = $cn.BeginTransaction()
}
function Invoke-Sql([string]$sql) { $c = $cn.CreateCommand(); $c.Transaction = $tran; $c.CommandText = $sql; [void]$c.ExecuteNonQuery(); $c.Dispose() }
function Get-Rows([string]$sql) {
	$c = $cn.CreateCommand(); $c.Transaction = $tran; $c.CommandText = $sql
	$t = New-Object System.Data.DataTable; $rd = $c.ExecuteReader(); $t.Load($rd); $rd.Dispose(); $c.Dispose(); return , $t
}
function Get-NewId([string]$table, [string]$field) {
	if (-not $nextId.ContainsKey($table)) {
		$v = (Get-Rows "SELECT MAX([$field]) AS M FROM [$table]").Rows[0].M
		$nextId[$table] = if ($v -is [DBNull]) { 0 } else { [int]$v }
	}
	$nextId[$table]++
	return $nextId[$table]
}

# 1 行を追加する。値が $null の列は指定しない（文字と日付は NULL、数は列の既定値 0 になる。アプリの追加と同じ）
function Add-Row([string]$table, $values) {
	$c = $cn.CreateCommand(); $c.Transaction = $tran
	$cols = @(); $marks = @()
	foreach ($key in $values.Keys) {
		$v = $values[$key]
		if ($null -eq $v) { continue }
		$cols += "[$key]"; $marks += '?'
		$p = $c.CreateParameter()
		if ($v -is [datetime]) { $p.OleDbType = [Data.OleDb.OleDbType]::Date }
		elseif ($v -is [decimal]) { $p.OleDbType = [Data.OleDb.OleDbType]::Currency }
		elseif ($v -is [string] -and $v.Length -gt 255) { $p.OleDbType = [Data.OleDb.OleDbType]::LongVarWChar }
		$p.Value = $v
		[void]$c.Parameters.Add($p)
	}
	if (-not ($cols -contains '[LastUpdate]')) {
		$cols += '[LastUpdate]'; $marks += '?'
		$p = $c.CreateParameter(); $p.OleDbType = [Data.OleDb.OleDbType]::Date; $p.Value = $stamp; [void]$c.Parameters.Add($p)
	}
	$c.CommandText = "INSERT INTO [$table] (" + ($cols -join ',') + ') VALUES (' + ($marks -join ',') + ')'
	[void]$c.ExecuteNonQuery()
	$c.Dispose()
}

# --- 部品 -------------------------------------------------------------------------------------------

# テンプレートに入っている、実在の人・団体の口座と代表者を、架空のものに置き換える。
# 口座の分かれ方（どの会費が同じ口座か）は、総合振込の行の数に響くので変えない
function Set-FictionalMaster {
	$t = Get-Rows 'SELECT DISTINCT Kaihi_BankCode, Kaihi_BankCodeShiten, Kaihi_BankKozaType, Kaihi_BankKozaNo FROM t_kaihi WHERE Kaihi_BankCode <> 0 ORDER BY Kaihi_BankCode, Kaihi_BankCodeShiten, Kaihi_BankKozaType, Kaihi_BankKozaNo'
	$n = 0
	foreach ($r in $t.Rows) {
		$n++
		$no = [string]$r.Kaihi_BankKozaNo
		Invoke-Sql ("UPDATE t_kaihi SET Kaihi_BankKozaNo = '{0}', Kaihi_BankKozaName = '見本市医師会　口座{1:00}', Kaihi_BankKozaNameKana = 'ﾐﾎﾝｼｲｼｶｲ ｺｳｻﾞ{1:00}' WHERE Kaihi_BankCode = {2} AND Kaihi_BankCodeShiten = {3} AND Kaihi_BankKozaType = {4} AND Kaihi_BankKozaNo = '{5}'" -f (9000000 + $n), $n, $r.Kaihi_BankCode, $r.Kaihi_BankCodeShiten, $r.Kaihi_BankKozaType, $no)
	}
	Invoke-Sql "UPDATE t_kaihi SET Kaihi_BankKozaName = NULL, Kaihi_BankKozaNameKana = NULL WHERE Kaihi_BankCode = 0"
	Invoke-Sql "UPDATE t_kaihi SET Kaihi_Name = '見本生命保険' WHERE Kaihi_Name = '日本生命保険'"
	Invoke-Sql "UPDATE t_kaihi SET Kaihi_Name = '見本生命保険（返金）' WHERE Kaihi_Name = '日本生命保険（返金）'"
	Invoke-Sql "UPDATE t_kaihi SET Kaihi_ShortName = '見本生命保険' WHERE Kaihi_ShortName LIKE '%日本生命%' OR Kaihi_ShortName LIKE '%ﾆﾎﾝｾｲﾒｲ%' OR Kaihi_ShortName LIKE '%ﾆｯﾎﾟﾝｾｲﾒｲ%'"
	Invoke-Sql "UPDATE t_basic SET ID_Bank = 1, BAS_Name = '公益社団法人　見本市医師会', BAS_NameFurigana = 'ｺｳｴｷｼｬﾀﾞﾝﾎｳｼﾞﾝ ﾐﾎﾝｼｲｼｶｲ', BAS_NameDaihyo = '見本　会長', BAS_Post = '251-0000', BAS_Addr1 = '藤沢市見本町1-1-1', BAS_Tel1 = '0466-00-0000', BAS_Fax = '0466-00-0009'"
	# 列はテンプレートにもうあるので、版だけを今の版にする（起動のたびの版の更新と控えの作成を省く）
	Invoke-Sql "UPDATE t_basic SET BAS_DBVersion = '0.4.0'"
	Invoke-Sql 'DELETE FROM t_bank'
	Add-Bank 2304 1 1 '9100001' '0000000001'
	Add-Bank 138 611 1 '9100002' '0000000002'
}
function Add-Bank($code, $shiten, $type, $no, $company) {
	$b = (Get-Rows "SELECT * FROM t_bank_code WHERE BCD_Code = $code AND BCD_CodeShiten = $shiten").Rows[0]
	Add-Row 't_bank' ([ordered]@{ ID_Bank = (Get-NewId 't_bank' 'ID_Bank'); BNK_Code = $code; BNK_Name = $b.BCD_Name; BNK_CodeShiten = $shiten; BNK_NameShiten = $b.BCD_NameShiten
		BNK_NameFurigana = $b.BCD_NameFurigana; BNK_NameFuriganaShiten = $b.BCD_NameShitenFurigana; BNK_KozaType = $type; BNK_KozaNo = $no; BNK_CodeCompany = $company })
}
function Add-Tanto($cd, $name, $pwd, $auth) {
	Add-Row 't_tantosha' ([ordered]@{ CD_Tanto = $cd; ID_Tanto = (Get-NewId 't_tantosha' 'ID_Tanto'); TNT_Name = $name; TNT_Password = $pwd; TNT_TypeShinryojo = 0; TNT_Auth = $auth; TNT_Used = $true; TNT_AvailableMyNo = $false })
}

# 会費マスターを足す。$cost は、1 つ（毎月同じ）か 12 個
function Add-Fee($code, $type, $name, $zokusei, $cost, $more) {
	if ($feeId.ContainsKey($code)) { throw "会費マスターにもうあるコード: $code" }
	$id = Get-NewId 't_kaihi' 'ID_Kaihi'
	$row = [ordered]@{ ID_Kaihi = $id; CD_Kaihi = $code; Kaihi_KaihiType = $type; Kaihi_Name = $name; Kaihi_ShortName = $name; Kaihi_SearchUsed = $true; Kaihi_Zokusei = $zokusei }
	for ($m = 1; $m -le 12; $m++) { $row["Kaihi_GetsugakuCost$m"] = [decimal]$(if (@($cost).Count -eq 12) { $cost[$m - 1] } else { $cost }) }
	if ($more) { foreach ($k in $more.Keys) { $row[$k] = $more[$k] } }
	Add-Row 't_kaihi' $row
	$feeId[$code] = $id
}
function Get-Koza($bank, $shiten, $type, $no, $name, $kana) {
	return @{ Kaihi_BankCode = $bank; Kaihi_BankCodeShiten = $shiten; Kaihi_BankKozaType = $type; Kaihi_BankKozaNo = $no; Kaihi_BankKozaName = $name; Kaihi_BankKozaNameKana = $kana }
}

# 医療機関。$ka は標榜科目の ID の並び
function Add-Kikan($code, $name, $kana, $ka, $more) {
	$id = Get-NewId 't_iryokikan' 'ID_Iryokikan'
	$row = [ordered]@{ ID_Iryokikan = $id; IRK_Code = $code; IRK_Name = $name; IRK_Kana = $kana; IRK_Tsusho = $name; IRK_TsushoKana = $kana; IRK_KaisetsuShutai = 9
		IRK_ByoshoUmu = $false; IRK_Kaigo = $false; IRK_Etc = $false; IRK_TaikaiKbn = $true; LastUpdateUser = 2 }
	if ($more) { foreach ($k in $more.Keys) { $row[$k] = $more[$k] } }
	Add-Row 't_iryokikan' $row
	foreach ($s in $ka) { Add-Row 't_iryokikan_shinryoka' ([ordered]@{ ID_Iryokikan = $id; ID_Shinryoka = $s; Chk_Shinryoka = $true }) }
	return $id
}

# 会員の会費設定。'会費コード:支払方法' を空白で並べる。$first は、先頭の 3 つを日医・県医・市医とするか
function Add-Setting($id, [string]$fees, [bool]$first) {
	$n = 0
	foreach ($f in $fees.Split(' ', [StringSplitOptions]::RemoveEmptyEntries)) {
		$n++
		$a = $f.Split(':')
		if (-not $feeId.ContainsKey([int]$a[0])) { throw "会費マスターに無いコード: $($a[0])" }
		$ikai = if ($first -and $n -le 3) { $n } else { 4 }
		Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $id; ID_Kaihi = $feeId[[int]$a[0]]; KaihiShiharai = [int]$a[1]; KaihiTypeIkai = $ikai; KaihiAtenaPrtNo = 0 })
	}
}

# 会員。既定は、口座①がある在籍の勤務医。$more で列を上書きする（$null にした列は空になる）
function Add-Kaiin($code, $name, $kana, $join, [string]$fees, $more, $ka = @(1), $gakkai = @()) {
	$id = Get-NewId 't_kaiin' 'ID_Kaiin'
	$row = [ordered]@{ ID_Kaiin = $id; ID_KaiinGroup = $id; CD_Kaiin = $code; Kaiin_Name = $name; Kaiin_NameKana = $kana; Kaiin_Sex = 1; Kaiin_DateBirth = (D '1970/05/05')
		Kaiin_Post = '251-0000'; Kaiin_Addr1 = "藤沢市見本町$id-1"; Kaiin_Tel1 = ('0466-01-{0:0000}' -f $id); Kaiin_IsekiTorokuNo = (310000 + $id); Kaiin_DateIsekiToroku = (D '1996/05/20')
		Kaiin_TypeZaiseki = 1; Kaiin_DateToroku = (D $join); Kaiin_DateNyukai = (D $join); Kaiin_TypeKaiin = 3; ID_Shinryoka_Main = @($ka)[0]; ID_Iryokikan = 2; ID_ShisetsuGyomu = 8; Kaiin_Shiteii = 0
		Kaiin_BankCode1 = 138; Kaiin_BankShitenCode1 = 611; Kaiin_BankKozaType1 = 1; Kaiin_BankKozaNo1 = ('{0:0000000}' -f (2000000 + $id)); Kaiin_BankKozaName1 = $kana
		Kaiin_BunshoSofusaki = $true; Kaiin_FaxSofusaki = $true; Kaiin_KaihiUchiwake = $true; Kaiin_JushoKeisai = $false; LastUpdateUser = 2 }
	if ($more) { foreach ($k in $more.Keys) { $row[$k] = $more[$k] } }
	Add-Row 't_kaiin' $row
	$kaiinId[$code] = $id
	Add-Setting $id $fees $true
	foreach ($s in $ka) { Add-Row 't_kaiin_shinryoka' ([ordered]@{ ID_Kaiin = $id; ID_Shinryoka = $s }) }
	foreach ($g in $gakkai) { Add-Row 't_kaiin_gakkai' ([ordered]@{ ID_Kaiin = $id; ID_Gakkai = $g }) }
	return $id
}
function Get-Taikai($date, $jiyu) { return @{ Kaiin_TypeZaiseki = 3; Kaiin_DateTaikai = (D $date); Kaiin_TypeTaikaiJiyu = $jiyu } }
function Join-Hash($a, $b) { $h = @{}; foreach ($k in $a.Keys) { $h[$k] = $a[$k] }; foreach ($k in $b.Keys) { $h[$k] = $b[$k] }; return $h }
$noKoza = @{ Kaiin_BankCode1 = $null; Kaiin_BankShitenCode1 = $null; Kaiin_BankKozaType1 = $null; Kaiin_BankKozaNo1 = $null; Kaiin_BankKozaName1 = $null }

function Add-Chosei($code, $fee, $ym, $cost, $pay, $memo) {
	Add-Row 't_kaiin_chosei' ([ordered]@{ ID_Kaiin = $kaiinId[$code]; ID_Kaihi = $feeId[$fee]; KCS_DateYM = (D "$ym/01"); KCS_Cost = [decimal]$cost; KCS_Memo = $memo; KCS_Shiharai = $pay })
}
# 異動情報。$kbn は異動事由（1〜5）、$detail はその詳細の値
function Add-Ido($code, $date, $kbn, $detail, $memo) {
	$name = @('', 'Ido', 'Kaiin', 'Shozai', 'Address', 'Etc')[$kbn]
	$row = [ordered]@{ ID_Kaiin = $kaiinId[$code]; ID_Ido = (Get-NewId 't_kaiin_ido' 'ID_Ido'); IdoDate = (D $date); IdoJiyuKbn = $kbn }
	$row["IdoJiyuDetail_$name"] = $detail
	$row["IdoJiyuDetail_${name}Memo"] = $memo
	Add-Row 't_kaiin_ido' $row
}
# MAMIS の取込履歴。$items は @(会員コード, 項目名, 変更前, 変更後) の並び。変更後は、会員の今の値にそろえる
function Add-MamisLog([datetime]$date, $file, $items) {
	$log = Get-NewId 't_mamis_log' 'ID_MamisLog'
	$no = 0
	foreach ($i in $items) {
		$no++
		$name = (Get-Rows "SELECT Kaiin_Name FROM t_kaiin WHERE CD_Kaiin = $($i[0])").Rows[0].Kaiin_Name
		Add-Row 't_mamis_log_detail' ([ordered]@{ ID_MamisLog = $log; MLD_No = $no; ID_Kaiin = $kaiinId[$i[0]]; CD_Kaiin = $i[0]; MLD_KaiinName = $name; MLD_ItemName = $i[1]
			MLD_Type = $(if ($i[2] -eq '') { 1 } else { 2 }); MLD_Before = $i[2]; MLD_After = $i[3]; LastUpdate = $date })
	}
	Add-Row 't_mamis_log' ([ordered]@{ ID_MamisLog = $log; MLG_Date = $date; ID_Tanto = 2; MLG_TantoName = '見本　花子'; MLG_FileName = $file
		MLG_CntKaiin = @($items | ForEach-Object { $_[0] } | Select-Object -Unique).Count; MLG_CntItem = $no; LastUpdate = $date })
}

# まとめて取り込む。$cols は '列名 型' の並び（Jet の Text ドライバーの型）
function Import-Csv32([string]$table, [string]$file, [string[]]$cols) {
	$ini = "[$file]`r`nColNameHeader=True`r`nFormat=CSVDelimited`r`nCharacterSet=932`r`nMaxScanRows=0`r`nDateTimeFormat=yyyy/mm/dd hh:nn:ss`r`n"
	for ($i = 0; $i -lt $cols.Count; $i++) { $ini += "Col$($i + 1)=$($cols[$i])`r`n" }
	[IO.File]::WriteAllText((Join-Path $work 'schema.ini'), $ini, [Text.Encoding]::GetEncoding(932))
	$names = ($cols | ForEach-Object { '[' + $_.Split(' ')[0] + ']' }) -join ','
	Invoke-Sql ("INSERT INTO [$table] ($names) SELECT $names FROM [Text;HDR=Yes;FMT=Delimited;DATABASE=$work].[" + $file.Replace('.', '#') + ']')
}

# --- デモ用 -----------------------------------------------------------------------------------------
function New-DemoData {
	# 会員 1〜8 と医療機関 1〜3 は make-demo-db.ps1 が入れてある。最終更新だけを、実行日から基準日に直す
	foreach ($t in 't_tantosha', 't_iryokikan', 't_iryokikan_shinryoka', 't_kaiin', 't_kaiin_kaihi', 't_kaiin_shinryoka', 't_kaiin_ido') {
		Invoke-Sql ("UPDATE [$t] SET LastUpdate = #2026/12/01 10:00:00#" + $(if ($t -eq 't_tantosha') { ' WHERE CD_Tanto <> 0' } else { '' }))
	}
	foreach ($r in (Get-Rows 'SELECT CD_Kaiin, ID_Kaiin FROM t_kaiin').Rows) { $kaiinId[[int]$r.CD_Kaiin] = [int]$r.ID_Kaiin }
	Add-Tanto 2 '見本　次郎' 'mihon2' 3
	Add-Fee 55001 3 '見本組グループ会' 41 500 (Get-Koza 138 611 1 '9200001' '見本組グループ会' 'ﾐﾎﾝｸﾐｸﾞﾙｰﾌﾟｶｲ')

	Invoke-Sql 'UPDATE t_iryokikan SET IRK_KaisetsuShutai = 10 WHERE ID_Iryokikan = 1'
	Invoke-Sql 'UPDATE t_iryokikan SET IRK_KaisetsuShutai = 9, IRK_Kyoka = 120 WHERE ID_Iryokikan = 2'
	Invoke-Sql "UPDATE t_iryokikan SET IRK_KaisetsuShutai = 14, IRK_Addr2 = 'みほんビル2階' WHERE ID_Iryokikan = 3"
	$addr = @{ IRK_Post = '251-0000'; IRK_Addr1 = '藤沢市見本台1-1'; IRK_Tel1 = '0466-00-0041'; IRK_Fax1 = '0466-00-0042' }
	$shimin = Add-Kikan 20004 '見本市民病院' 'ﾐﾎﾝｼﾐﾝﾋﾞｮｳｲﾝ' @(1, 12, 15) (Join-Hash $addr @{ IRK_KaisetsuShutai = 3; IRK_ByoshoUmu = $true; IRK_Kyoka = 300; IRK_KumiCode = 11 })
	[void](Add-Kikan 20005 'みほん旧診療所' 'ﾐﾎﾝｷｭｳｼﾝﾘｮｳｼﾞｮ' @(1) (Join-Hash $addr @{ IRK_KaisetsuShutai = 14; IRK_TaikaiKbn = $false; IRK_KumiCode = 1 }))
	$kenshin = Add-Kikan 20006 '例示健診センター' 'ﾚｲｼﾞｹﾝｼﾝｾﾝﾀｰ' @(1, 27) (Join-Hash $addr @{ IRK_KaisetsuShutai = 8; IRK_Kaigo = $true; IRK_Etc = $true; IRK_Memo = '訪問看護'; IRK_KumiCode = 4 })

	# もとの会員に、参加医会を足す（会費属性を 1 つ残らず使うため、会員に散らす）
	Add-Setting 1 '40200:1 40300:2 50101:1' $false
	Add-Setting 2 '41400:1 50200:1 80100:1' $false
	Add-Setting 3 '45000:1 70100:1 50300:1' $false
	Add-Setting 4 '41000:1 50400:1' $false
	Add-Setting 5 '40700:1 50500:1 50510:1' $false
	Add-Setting 6 '40100:1 40500:1 70200:1 70300:1' $false
	Add-Setting 7 '50600:9' $false
	Invoke-Sql "UPDATE t_kaiin SET Kaiin_BankCode2 = 2304, Kaiin_BankShitenCode2 = 1, Kaiin_BankKozaType2 = 2, Kaiin_BankKozaNo2 = '1100001', Kaiin_BankKozaName2 = 'ﾐﾎﾝ ﾀﾛｳ', Kaiin_Tel2 = '090-0000-0101', Kaiin_Fax = '0466-00-0201', Kaiin_ShusshinKo = '見本医科大学', Kaiin_DateSotsugyo = #1991/03/01#, Kaiin_ShusshinIn = '見本医科大学大学院', Kaiin_DateShuryo = #1995/03/01#, Kaiin_DateShutokuGakui = #1995/03/01#, Kaiin_Shiteii = 1058, Kaiin_ShiteiiEtc = '学校医', Kaiin_Memo = '架空の会員' WHERE ID_Kaiin = 1"
	Invoke-Sql "UPDATE t_kaiin SET Kaiin_TypeGenmen = 3, Kaiin_NameOld = '例示　花子', Kaiin_NameKanaOld = 'ﾚｲｼﾞ ﾊﾅｺ' WHERE ID_Kaiin = 2"
	foreach ($g in 17, 22) { Add-Row 't_kaiin_gakkai' ([ordered]@{ ID_Kaiin = 1; ID_Gakkai = $g }) }

	# 再入会（9 が前の期間、10 が今の期間）
	$b = @{ Kaiin_DateBirth = (D '1960/03/15'); Kaiin_IsekiTorokuNo = 300009; Kaiin_DateIsekiToroku = (D '1986/05/20'); ID_KaiinGroup = 9 }
	[void](Add-Kaiin 10009 '善行　清' 'ｾﾞﾝｷﾞｮｳ ｷﾖｼ' '1990/04/01' '12000:1 21000:1 31001:1' (Join-Hash $b (Get-Taikai '2015/03/31' 1)))
	[void](Add-Kaiin 10010 '善行　清' 'ｾﾞﾝｷﾞｮｳ ｷﾖｼ' '2019/04/01' '12000:1 21000:1 31001:1 40600:1 50700:1' $b @(15))
	# 研修医（会費は 0 円の会費だけ）
	[void](Add-Kaiin 10011 '長後　若葉' 'ﾁｮｳｺﾞ ﾜｶﾊﾞ' '2026/04/01' '16001:1 26001:1 35121:1 45100:1' @{ Kaiin_Sex = 2; Kaiin_DateBirth = (D '2000/02/29'); Kaiin_DateIsekiToroku = (D '2026/03/25'); Kaiin_TypeKaiin = 6; Kaiin_TypeGenmen = 7; Kaiin_DateShinsei = (D '2026/03/20'); Kaiin_DateShonin = (D '2026/04/01') } @(39))
	# 自宅会員（高齢減免。口座①〜③を使い分け、文書も FAX も自宅へ送る）
	[void](Add-Kaiin 10012 '六会　隠居' 'ﾑﾂｱｲ ｲﾝｷｮ' '1975/04/01' '12010:1 21010:1 31011:1 80300:2 90100:3 40800:3 10157:1' @{ Kaiin_DateBirth = (D '1942/08/15'); Kaiin_DateIsekiToroku = (D '1968/05/01'); Kaiin_TypeKaiin = 4; Kaiin_TypeGenmen = 1; ID_Iryokikan = $null; ID_ShisetsuGyomu = 26; Kaiin_BunshoSofusaki = $false; Kaiin_FaxSofusaki = $false; Kaiin_KaihiUchiwake = $false; Kaiin_Fax = '0466-00-0212'
		Kaiin_BankCode2 = 2304; Kaiin_BankShitenCode2 = 1; Kaiin_BankKozaType2 = 1; Kaiin_BankKozaNo2 = '1100012'; Kaiin_BankKozaName2 = 'ﾑﾂｱｲ ｲﾝｷｮ'; Kaiin_BankCode3 = 1; Kaiin_BankShitenCode3 = 100; Kaiin_BankKozaType3 = 1; Kaiin_BankKozaNo3 = '1200012'; Kaiin_BankKozaName3 = 'ﾑﾂｱｲ ﾀｶｼ' } @(24))
	# 在籍区分「異動」
	[void](Add-Kaiin 10013 '石川　移' 'ｲｼｶﾜ ｳﾂﾙ' '2015/07/01' '13000:1 23000:1 32001:1 40900:1 50800:1' @{ Kaiin_TypeZaiseki = 2; Kaiin_TypeKaiin = 5; ID_Ishikai_Idomae = 365 } @(30))
	# 退会（事由を 1 つずつ。会員 8 が「廃業・退職」）
	[void](Add-Kaiin 10014 '遠藤　転' 'ｴﾝﾄﾞｳ ﾃﾝ' '2011/04/01' '13000:1 23000:1 32001:1 41100:1 50900:1' (Join-Hash (Get-Taikai '2026/06/30' 3) @{ ID_Ishikai_Idosaki = 368 }) @(27))
	# 市民病院（現金。組コード 11）
	[void](Add-Kaiin 10015 '市民　一子' 'ｼﾐﾝ ｲﾁｺ' '2016/04/01' '15000:9 25000:9 32001:9 41200:1' @{ Kaiin_Sex = 2; ID_Iryokikan = $shimin } @(28))
	[void](Add-Kaiin 10016 '市民　二郎' 'ｼﾐﾝ ｼﾞﾛｳ' '2026/08/01' '14001:9 24001:9 35001:9 41300:1' @{ Kaiin_TypeGenmen = 4; ID_Iryokikan = $shimin; Kaiin_DateBirth = (D '1997/10/10'); Kaiin_DateIsekiToroku = (D '2022/05/01') } @(21))
	[void](Add-Kaiin 10017 '亀井野　止' 'ｶﾒｲﾉ ﾄﾒﾙ' '2008/10/01' '13000:1 23000:1 32001:1 41500:1' (Join-Hash (Get-Taikai '2025/09/30' 4) @{ Kaiin_TaikaiEtcmemo = '海外へ転出'; Kaiin_TypeGenmen = 2 }))
	[void](Add-Kaiin 10018 '湘南台　故' 'ｼｮｳﾅﾝﾀﾞｲ ﾕｴ' '1985/04/01' '12000:1 21000:1 31001:1 51000:1' (Join-Hash (Get-Taikai '2026/02/14' 2) @{ Kaiin_TypeKaiin = 1; Kaiin_DateBirth = (D '1950/01/01'); Kaiin_DateIsekiToroku = (D '1976/05/01') }))
	[void](Add-Kaiin 10019 '大庭　他' 'ｵｵﾊﾞ ﾎｶ' '2020/04/01' '13001:1 23001:1 32001:1 41500:1 51000:1 55001:1 70400:1 99900:1 3:1' @{ Kaiin_TypeKaiin = 9; Kaiin_TypeGenmen = 6; ID_Iryokikan = $kenshin; ID_ShisetsuGyomu = 25; Kaiin_DateBirth = (D '1997/04/02'); Kaiin_DateIsekiToroku = (D '2020/03/25') } @(27) @(17, 27))
	Invoke-Sql "UPDATE t_kaiin SET Kaiin_TypeGenmen = 5 WHERE CD_Kaiin = 10013"

	Add-Ido 10001 '2015/04/01' 2 1 '勤務医から診療所長'
	Add-Ido 10001 '2022/10/01' 3 1 '見本町内で移転'
	Add-Ido 10006 '2024/05/01' 4 1 '例示台から見本町へ'
	Add-Ido 10013 '2026/10/01' 5 2 '勤務先が法人化'

	# 会費額調整（引落データを直接入れる月と、アプリに作らせる月の両方に置く）
	Add-Chosei 10001 40400 '2026/02' 3000 1 '臨時会費'
	Add-Chosei 10002 19200 '2026/05' -5250 1 '前月の払い過ぎ'
	Add-Chosei 10014 10157 '2026/08' 2000 1 '退会後の未納分'
	Add-Chosei 10007 32001 '2026/08' 1500 9 '減額'
	Add-Chosei 10006 40500 '2026/12' 1500 1 '臨時会費'
	Add-Chosei 10004 10157 '2027/01' 4500 1 '12月の未納分'
	Add-Chosei 10005 32001 '2027/02' 2250 1 '半額'
	Add-Chosei 10015 32001 '2027/02' 6000 9 '市民病院の調整'

	Add-MamisLog ([datetime]'2026/10/05 14:30') 'mamis_mihon_202610.csv' @(@(10001, '携帯電話番号', '', '090-0000-0101'), @(10001, '出身校', '見本大学', '見本医科大学'), @(10003, '電話番号', '0466-00-0999', '0466-00-0103'))
	Add-MamisLog ([datetime]'2026/11/09 09:15') 'mamis_mihon_202611.csv' @(, @(10006, 'メールアドレス', 'old06@example.jp', 'member06@example.jp'))
}

# --- 境界用 -----------------------------------------------------------------------------------------
function New-BoundaryData {
	Add-Tanto 1 '見本　花子' 'mihon' 2
	Add-Tanto 2 '見本　次郎' 'mihon2' 3
	Add-Tanto 999999 ('担当者二十文字' + '例' * 13) ('p' * 20) 3
	Add-Row 't_shinryoka' ([ordered]@{ ID_Shinryoka = (Get-NewId 't_shinryoka' 'ID_Shinryoka'); SRK_Code = 9999; SRK_Name = '三十文字の診療科' + '例' * 22 })
	Add-Row 't_bank_code' ([ordered]@{ BCD_Code = 9999; BCD_CodeShiten = 999; BCD_FullName = '見本二十文字銀行' + '例' * 12; BCD_Name = '見本二十文字銀行' + '例' * 12; BCD_NameFurigana = 'ﾐﾎﾝ' + 'ｱ' * 37; BCD_NameShiten = '見本二十文字支店' + '例' * 12; BCD_NameShitenFurigana = 'ﾚｲｼﾞ' + 'ｱ' * 36 })

	# 会費。振込先の口座を 1 つずつ分けた 45 件（総合振込を 61 件以上にするため）
	for ($i = 1; $i -le 45; $i++) {
		$bank = @(@(2304, 1), @(138, 611), @(1, 100))[$i % 3]
		Add-Fee (56000 + $i) 2 ('境界用会費{0:00}' -f $i) $(if ($i -le 20) { 99 } else { 41 }) (100 + $i) (Get-Koza $bank[0] $bank[1] (1 + $i % 2) ('{0}' -f (9300000 + $i)) ('境界口座{0:00}' -f $i) ('ｷｮｳｶｲ{0:00}' -f $i))
	}
	Add-Fee 1 2 'コード1桁' 99 110 (Get-Koza 138 611 1 '1' '口座番号1桁' 'ｺｳｻﾞ1')
	Add-Fee 123 2 'コード3桁' 99 120 (Get-Koza 138 611 1 '9310002' 'コード3桁' 'ｺｰﾄﾞ3')
	Add-Fee 1234 2 'コード4桁' 99 130 (Get-Koza 138 611 1 '9310003' 'コード4桁' 'ｺｰﾄﾞ4')
	Add-Fee 99999 2 ('三十文字の会費の名称' + '例' * 20) 99 9999999 (Join-Hash (Get-Koza 9999 999 2 '9999999' ('名義十五文字' + '例' * 9) ('ﾒｲｷﾞ' + 'ｱ' * 25)) @{ Kaihi_Biko = '備考二十文字' + '例' * 14; Kaihi_GunCode = 9999; Kaihi_BankIfax = 40 })
	Add-Fee 99998 2 'マイナスの月額' 99 -9999999 (Get-Koza 138 611 1 '9310004' 'マイナス' 'ﾏｲﾅｽ')
	Add-Fee 99997 2 '0円の会費' 99 0 (Get-Koza 138 611 1 '9310005' '0円' 'ｾﾞﾛ')
	Add-Fee 99996 2 '月ごとに違う会費' 99 @(1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11, 12) (Get-Koza 138 611 1 '9310006' '月ごと' 'ﾂｷｺﾞﾄ')
	Add-Fee 99995 2 '表示しない会費' 99 700 (Join-Hash (Get-Koza 138 611 1 '9310007' '非表示' 'ﾋﾋｮｳｼﾞ') @{ Kaihi_SearchUsed = $false })
	Add-Fee 99994 2 '口座の無い会費' 99 800 $null
	Add-Fee 99993 3 '記号"と,と''の会費' 41 900 (Get-Koza 138 611 1 '9310008' '記号",''' 'ｷｺﾞｳ')

	# 医療機関。16 件（医療機関一覧表の 1 ページ 15 件 ＋ 1 件）
	$big = Add-Kikan 99999 ('三十文字の医療機関の名称' + '例' * 18) ('ｻﾝｼﾞｭｳﾓｼﾞ' + 'ｱ' * 20) (1..38) @{ IRK_Post = '999-9999'; IRK_Addr1 = '住所上段三十文字' + '例' * 22; IRK_Addr2 = '住所下段三十文字' + '例' * 22; IRK_Tel1 = '99999-9999-99999'; IRK_Fax1 = '99999-9999-99999'; IRK_ByoshoUmu = $true; IRK_Kyoka = 9999; IRK_Kaigo = $true; IRK_Etc = $true; IRK_Memo = '併設'; IRK_KumiCode = 1 }
	$normal = Add-Kikan 30001 '境界病院' 'ｷｮｳｶｲﾋﾞｮｳｲﾝ' @(1) @{ IRK_Post = '251-0000'; IRK_Addr1 = '藤沢市境界町1'; IRK_Tel1 = '0466-02-0001'; IRK_Fax1 = '0466-02-0002'; IRK_KumiCode = 2 }
	$script:normalKikan = $normal
	$min = Add-Kikan 1 'あ' $null @() @{ IRK_KaisetsuShutai = $null; IRK_Tsusho = $null; IRK_TsushoKana = $null }
	$sign = Add-Kikan 30002 '記号"と,と''の%*[医院' 'ｷｺﾞｳ' @(1, 2) @{ IRK_Addr1 = '藤沢市"記号",町''1' }
	$shimin = Add-Kikan 30003 '境界市民病院' 'ｷｮｳｶｲｼﾐﾝ' @(1) @{ IRK_KaisetsuShutai = 3; IRK_ByoshoUmu = $true; IRK_Kyoka = 1; IRK_KumiCode = 11 }
	for ($i = 1; $i -le 11; $i++) { [void](Add-Kikan (30010 + $i) ('会員のいない医院{0:00}' -f $i) ('ｶｲｲﾝﾅｼ{0:00}' -f $i) @(1) $null) }

	$i3 = '19999:1 29999:1 39999:1'                       # 3 つとも未入会（0 円）
	function Get-FeeList($n) { return (1..$n | ForEach-Object { "$(56000 + $_):1" }) -join ' ' }
	$k = @{ ID_Iryokikan = $normal }

	# 桁いっぱい・最小・文字の種類
	[void](Add-Kaiin 1 '一' 'ｲ' '2000/04/01' '12000:9 21000:9 31001:9' (Join-Hash $noKoza @{ Kaiin_Sex = $null; Kaiin_DateBirth = $null; Kaiin_Post = $null; Kaiin_Addr1 = $null; Kaiin_Tel1 = $null; Kaiin_IsekiTorokuNo = $null; Kaiin_DateIsekiToroku = $null; Kaiin_TypeKaiin = $null; ID_Shinryoka_Main = $null; ID_Iryokikan = $null; ID_ShisetsuGyomu = $null }) @())
	[void](Add-Kaiin 999999 ('会員氏名十五文字' + '例' * 7) ('ｶｲｲﾝｼﾒｲ' + 'ｱ' * 23) '1868/01/02' '12000:1 21000:2 31001:3 99999:1' @{ Kaiin_NameOld = '旧氏名十五文字' + '例' * 8; Kaiin_NameKanaOld = 'ｷｭｳ' + 'ｱ' * 27; Kaiin_DateBirth = (D '1868/01/01'); Kaiin_DateIsekiToroku = (D '1868/01/02'); Kaiin_IsekiTorokuNo = 9999999; Kaiin_Post = '999-9999'; Kaiin_Addr1 = '住所上段三十文字' + '例' * 22; Kaiin_Addr2 = '住所下段三十文字' + '例' * 22
		Kaiin_Tel1 = '99999-9999-99999'; Kaiin_Tel2 = '99999-9999-99999'; Kaiin_Fax = '99999-9999-99999'; Kaiin_Mail1 = 'm' * 69 + '@example.jp'; Kaiin_ShusshinKo = '出身校四十文字' + '例' * 33; Kaiin_ShusshinIn = '大学院四十文字' + '例' * 33; Kaiin_DateSotsugyo = (D '1890/03/01'); Kaiin_DateShuryo = (D '1894/03/01'); Kaiin_DateShutokuGakui = (D '1894/03/01')
		Kaiin_Shiteii = 2046; Kaiin_ShiteiiEtc = '指定医その他二十字' + '例' * 11; Kaiin_BankCode1 = 9999; Kaiin_BankShitenCode1 = 999; Kaiin_BankKozaType1 = 2; Kaiin_BankKozaNo1 = '9999999'; Kaiin_BankKozaName1 = 'ｱ' * 30; Kaiin_BankCode2 = 138; Kaiin_BankShitenCode2 = 611; Kaiin_BankKozaType2 = 1; Kaiin_BankKozaNo2 = '0000001'; Kaiin_BankKozaName2 = 'ﾊﾟﾋﾟﾌﾟ()-.'
		Kaiin_BankCode3 = 9998; Kaiin_BankShitenCode3 = 998; Kaiin_BankKozaType3 = 1; Kaiin_BankKozaNo3 = '1300003'; Kaiin_BankKozaName3 = 'ﾏｽﾀｰﾆ ﾅｲ ｷﾞﾝｺｳ'; Kaiin_Memo = (('備考 千文字' + "`r`n") * 125).Substring(0, 1000); ID_Iryokikan = $big } (1..20) (1..20))
	[void](Add-Kaiin 102 'O''Brien, "J" %*[' 'ｵﾌﾞﾗｲｴﾝ' '2001/04/01' '13000:1 23000:1 32001:1 99993:1' @{ Kaiin_Addr1 = '藤沢市"記号",町''1'; Kaiin_Addr2 = 'a,b,"c",''d'''; Kaiin_Memo = "1行目,カンマ`r`n2行目""引用符""`r`n3行目'"; ID_Iryokikan = $sign })
	[void](Add-Kaiin 103 ([char]::ConvertFromUtf32(0x20BB7) + '野　' + [char]::ConvertFromUtf32(0x29E3D) + '髙﨑') 'ﾖｼﾉ ﾎｯｹ' '2002/04/01' '13000:1 23000:1 32001:1' (Join-Hash $k @{ Kaiin_Addr1 = '藤沢市㈱①Ⅱ町' + [char]::ConvertFromUtf32(0x20B9F) + '1' }))
	[void](Add-Kaiin 104 'ﾐﾎﾝ　みほんミホンA1Ａ１' 'ﾐﾎﾝ A1' '2003/04/01' '13000:1 23000:1 32001:1' (Join-Hash $k @{ Kaiin_Addr1 = '藤沢市ﾐﾎﾝ町１-2ー３～4' }))

	# 1 ページの行数（10・15・17）ちょうどと、その次の会員、1 行多い会員
	$code = 1000
	foreach ($n in 10, 5, 11, 15, 6, 16, 17, 7, 18, 1) {
		$code++
		if ($n -eq 1) { $fees = $i3 } else { $fees = "$i3 " + (Get-FeeList ($n - 3)) }
		$name = if ($n -eq 1) { '未入会だけの会員' } else { "会費$($n)件の会員" }
		[void](Add-Kaiin $code $name ('ｶｲﾋ{0}ｹﾝ' -f $n) '2004/04/01' $fees $k)
	}
	# いちばん多い会費（62 件。総合振込の行を、これだけで 61 件以上にする）
	$many = '40100 40200 40300 40400 40500 40600 40700 40800 40900 41000 41100 41200 41300 41400'.Split(' ') | ForEach-Object { "${_}:1" }
	[void](Add-Kaiin 1011 '会費62件の会員' 'ｶｲﾋ62ｹﾝ' '2004/04/01' ('12000:1 21000:1 31001:1 ' + ($many -join ' ') + ' ' + (Get-FeeList 45)) $k)
	[void](Add-Kaiin 1012 '桁の違う会費の会員' 'ｹﾀﾉﾁｶﾞｳ' '2004/04/01' "$i3 1:1 3:1 123:1 1234:1 99995:1 99994:1 99996:1" $k)

	# 金額: 0 円・大きい金額・マイナス
	[void](Add-Kaiin 2001 '0円の会員' 'ｾﾞﾛｴﾝ' '2005/04/01' "$i3 99997:1" $k)
	[void](Add-Kaiin 2002 '調整で0円の会員' 'ﾁｮｳｾｲﾃﾞｾﾞﾛ' '2005/04/01' "$i3 40400:1" $k)
	[void](Add-Kaiin 2003 'マイナスの会員' 'ﾏｲﾅｽ' '2005/04/01' '19999:1 29999:1 32001:1' $k)
	[void](Add-Kaiin 2004 '1円の会員' 'ｲﾁｴﾝ' '2005/04/01' $i3 $k)
	[void](Add-Kaiin 2005 '大きい金額の会員' 'ｵｵｷｲ' '2005/04/01' "$i3 99999:1 99999:1" $k)
	[void](Add-Kaiin 2006 '大きいマイナスの会員' 'ｵｵｷｲﾏｲﾅｽ' '2005/04/01' "$i3 99998:2 99999:1" (Join-Hash $k @{ Kaiin_BankCode2 = 138; Kaiin_BankShitenCode2 = 611; Kaiin_BankKozaType2 = 1; Kaiin_BankKozaNo2 = '1300006'; Kaiin_BankKozaName2 = 'ｵｵｷｲﾏｲﾅｽ' }))
	foreach ($ym in '2026/11', '2026/12') {
		Add-Chosei 2002 56001 $ym -2000 1 '月額と打ち消し'
		Add-Chosei 2003 32001 $ym -4500 1 'マイナス'
		Add-Chosei 2004 56001 $ym 1 1 $null
		Add-Chosei 2005 56002 $ym 9999999 1 ('備考二十文字' + '例' * 14)
		Add-Chosei 2005 56002 $ym 9999999 1 '同じ会費の2件目'
	}

	# 入会月・退会月の境目
	foreach ($p in @(@(3001, '2026/10/31'), @(3002, '2026/11/01'), @(3003, '2026/11/30'), @(3004, '2026/12/01'), @(3005, '2027/01/10'))) {
		[void](Add-Kaiin $p[0] ('入会' + $p[1]) ('ﾆｭｳｶｲ' + $p[1].Replace('/', '')) $p[1] '13000:1 23000:1 32001:1' (Join-Hash $k @{ Kaiin_DateToroku = (D '2026/10/01') }))
	}
	foreach ($p in @(@(3101, '2026/10/31'), @(3102, '2026/11/01'), @(3103, '2026/11/30'), @(3104, '2026/12/01'))) {
		[void](Add-Kaiin $p[0] ('退会' + $p[1]) ('ﾀｲｶｲ' + $p[1].Replace('/', '')) '2010/04/01' '13000:1 23000:1 32001:1' (Join-Hash $k (Get-Taikai $p[1] 1)))
	}
	[void](Add-Kaiin 3105 '退会の予定' 'ﾀｲｶｲﾖﾃｲ' '2010/04/01' '13000:1 23000:1 32001:1' (Join-Hash $k @{ Kaiin_DateTaikai = (D '2027/03/31'); Kaiin_TypeTaikaiJiyu = 1 }))
	[void](Add-Kaiin 3106 '入会の日に退会' 'ﾄﾞｳｼﾞﾂ' '2026/11/15' '13000:1 23000:1 32001:1' (Join-Hash $k (Get-Taikai '2026/11/15' 1)))
	Add-Chosei 3101 40400 '2026/12' 1000 1 '退会の後の調整'
	# 同じ月の退会と再入会（前の日に退会）
	$old = Add-Kaiin 3201 '同じ月の再入会' 'ｻｲﾆｭｳｶｲ' '2010/04/01' '13000:1 23000:1 32001:1' (Join-Hash $k (Get-Taikai '2026/11/10' 1))
	[void](Add-Kaiin 3202 '同じ月の再入会' 'ｻｲﾆｭｳｶｲ' '2026/11/11' '13000:1 23000:1 32001:1' (Join-Hash $k @{ ID_KaiinGroup = $old; Kaiin_IsekiTorokuNo = (310000 + $old) }))

	# 改元の境目と、うるう日
	foreach ($p in @(@(3301, '1989/01/07', '2019/04/30'), @(3302, '1989/01/08', '2019/05/01'), @(3303, '2000/02/29', '2024/02/29'), @(3304, '1926/12/24', '1989/01/07'), @(3305, '1926/12/25', '1989/01/08'))) {
		[void](Add-Kaiin $p[0] ('入会' + $p[2]) ('ｶｲｹﾞﾝ' + $p[0]) $p[2] '13000:1 23000:1 32001:1' (Join-Hash $k @{ Kaiin_DateBirth = (D $p[1]); Kaiin_DateIsekiToroku = (D $p[1]).AddYears(26) }))
	}

	# 関係の端: 同じ会費が 2 行と調整、施設宛てで医療機関が無い、口座の足りない現金の会員、市民病院
	[void](Add-Kaiin 4001 '同じ会費が2行の会員' 'ｵﾅｼﾞｶｲﾋ' '2006/04/01' "$i3 40400:1 40400:1" $k)
	Add-Chosei 4001 40400 '2026/12' 3000 1 '同じ会費が2行ある'
	[void](Add-Kaiin 4002 '施設宛てで施設なし' 'ｼｾﾂﾅｼ' '2006/04/01' '13000:1 23000:1 32001:1' @{ ID_Iryokikan = $null })
	[void](Add-Kaiin 4003 '口座番号の無い会員' 'ｺｳｻﾞﾅｼ' '2006/04/01' '13000:9 23000:9 32001:9' (Join-Hash $k @{ Kaiin_BankKozaNo1 = $null }))
	[void](Add-Kaiin 4004 '名称が空の施設の会員' 'ｼｾﾂｻｲｼｮｳ' '2006/04/01' '13000:1 23000:1 32001:1' @{ ID_Iryokikan = $min })
	[void](Add-Kaiin 4005 '市民病院の会員' 'ｼﾐﾝ' '2026/08/31' '15000:9 25000:9 32001:9' @{ ID_Iryokikan = $shimin })
	[void](Add-Kaiin 4006 '市民病院の退会会員' 'ｼﾐﾝﾀｲｶｲ' '2010/04/01' '15000:9 25000:1 32001:9' (Join-Hash @{ ID_Iryokikan = $shimin } (Get-Taikai '2026/08/01' 1)))
	# 市民病院で、調整の支払方法が会費設定と逆の会員
	[void](Add-Kaiin 4007 '市民病院の調整会員' 'ｼﾐﾝﾁｮｳｾｲ' '2010/04/01' '15000:1 25000:1 32001:9' @{ ID_Iryokikan = $shimin })
	Add-Chosei 4007 25000 '2026/11' 1000 9 '口座の会費を現金で'
	Add-Chosei 4007 32001 '2026/11' 2000 1 '現金の会費を口座で'
	# 要確認の点を見るための会員。ほかの検査と混ざらないように、1 つずつ分ける
	$post = Add-Kikan 30004 '郵便番号の違う医院' 'ﾕｳﾋﾞﾝ' @(1) @{ IRK_Post = '252-0000'; IRK_Addr1 = '藤沢市施設町1'; IRK_KumiCode = 3 }
	[void](Add-Kaiin 5001 '同じ会費を口座と現金' 'ｺｳｻﾞﾄｹﾞﾝｷﾝ' '2006/04/01' "$i3 40400:1 40400:9" $k)
	[void](Add-Kaiin 5002 '支払方法の無い会費' 'ｼﾊﾗｲﾅｼ' '2006/04/01' "$i3 40400:1 40200:0" $k)
	[void](Add-Kaiin 5003 '施設宛てで郵便番号違い' 'ﾕｳﾋﾞﾝｼｾﾂ' '2006/04/01' '13000:1 23000:1 32001:1' @{ ID_Iryokikan = $post; Kaiin_Post = '251-1111'; Kaiin_Addr1 = '藤沢市自宅町1' })
	[void](Add-Kaiin 5004 '自宅宛てで郵便番号違い' 'ﾕｳﾋﾞﾝｼﾞﾀｸ' '2006/04/01' '13000:1 23000:1 32001:1' @{ ID_Iryokikan = $post; Kaiin_Post = '251-1111'; Kaiin_Addr1 = '藤沢市自宅町2'; Kaiin_BunshoSofusaki = $false; Kaiin_FaxSofusaki = $false })
	Add-Ido 999999 '1868/01/02' 1 5 ('異動の備考二十文字' + '例' * 11)
}

# --- 負荷用 -----------------------------------------------------------------------------------------
function New-LoadData {
	$members = 1800; $active = 700; $kikans = 400
	Add-Tanto 1 '見本　花子' 'mihon' 2
	Add-Tanto 2 '見本　次郎' 'mihon2' 3
	for ($i = 1; $i -le 30; $i++) {
		Add-Fee (56000 + $i) 2 (('負荷用の長い名称の会費{0:00}' -f $i) + '例' * 17) $(if ($i -le 15) { 99 } else { 41 }) (100 * $i) (Get-Koza 138 611 1 ('{0}' -f (9400000 + $i)) ('負荷口座{0:00}' -f $i) ('ﾌｶｺｳｻﾞ{0:00}' -f $i))
	}
	Add-Fee 99999 2 '高額の会費' 99 5000000 (Get-Koza 138 611 1 '9400099' '高額の口座' 'ｺｳｶﾞｸ')

	for ($i = 1; $i -le $kikans; $i++) {
		$name = if ($i -eq 1) { '見本総合病院' } elseif ($i -eq 2) { '見本市民病院' } elseif ($i % 10 -eq 0) { ('負荷用の長い名称の医療機関{0:000}' -f $i) + '例' * 14 } else { '見本医院{0:000}' -f $i }
		$ka = @(1 + $rnd.Next(38)); for ($j = 1; $j -le $i % 6; $j++) { $ka += 38 + $j * 3 }
		[void](Add-Kikan (20000 + $i) $name ('ﾐﾎﾝ{0:000}' -f $i) $ka @{ IRK_Post = '251-0000'; IRK_Addr1 = "藤沢市見本町$i-1"; IRK_Tel1 = ('0466-03-{0:0000}' -f $i); IRK_Fax1 = ('0466-04-{0:0000}' -f $i); IRK_ByoshoUmu = ($i -le 20); IRK_Kyoka = $(if ($i -le 20) { 500 - $i * 20 } else { 0 }); IRK_KaisetsuShutai = 1 + $i % 15; IRK_KumiCode = $(if ($i -eq 2) { 11 } else { 1 + $i % 10 }); IRK_TaikaiKbn = ($i % 20 -ne 19) })
	}

	# 新しく入った会員ほど、いまも在籍している割合を高くする
	$score = @{}
	for ($i = 1; $i -le $members; $i++) { $score[$i] = $rnd.NextDouble() - 1.2 * [Math]::Pow($i / $members, 2) }
	$isActive = @{}
	$score.GetEnumerator() | Sort-Object Value, Key | Select-Object -First $active | ForEach-Object { $isActive[$_.Key] = $true }

	$sei = '見本 例示 片瀬 鵠沼 辻堂 善行 長後 湘南 遠藤 石川 大庭 本町 境川 引地 江島 白旗 弥勒 藤が岡 村岡 高倉'.Split(' ')
	$kana = 'ﾐﾎﾝ ﾚｲｼﾞ ｶﾀｾ ｸｹﾞﾇﾏ ﾂｼﾞﾄﾞｳ ｾﾞﾝｷﾞｮｳ ﾁｮｳｺﾞ ｼｮｳﾅﾝ ｴﾝﾄﾞｳ ｲｼｶﾜ ｵｵﾊﾞ ﾎﾝﾁｮｳ ｻｶｲｶﾞﾜ ﾋｷｼﾞ ｴﾉｼﾏ ｼﾗﾊﾀ ﾐﾛｸ ﾌｼﾞｶﾞｵｶ ﾑﾗｵｶ ﾀｶｸﾗ'.Split(' ')
	$ishikai = '12000 21000 31001', '13000 23000 32001', '13001 23001 32001', '15000 25000 32001', '14001 24001 35001', '12010 21010 31011'
	$common = '40400 40400 40400 40200 40200 40100 40100 40300 40500 40600 40700 40800 40900 41000 41100 41200 41300 41400 41500 45000 50101 50200 50300 50400 50500 50600 50700 50800 50900 51000 70100 70200 80300'.Split(' ')
	$first = D '1976/04/01'
	$span = ((D '2026/11/01') - $first).TotalDays
	$last = (D '2026/11/30')
	$retired = @()
	$fees = New-Object Text.StringBuilder 'ID_Kaiin,ID_Kaihi,KaihiShiharai,KaihiTypeIkai,KaihiAtenaPrtNo,LastUpdate'
	[void]$fees.Append("`r`n")
	$own = @{}

	for ($i = 1; $i -le $members; $i++) {
		$code = 10000 + $i
		$join = $first.AddDays([Math]::Floor($span * $i / $members))
		$s = $rnd.Next($sei.Count)
		$wide = ([string]$i).ToCharArray() | ForEach-Object { [char]([int]$_ + 0xFEE0) }
		$name = $sei[$s] + '　' + $(if ($i % 20 -eq 0) { '長い名前の会員例' } else { '例' }) + (-join $wide)
		$type = @(1, 2, 2, 2, 3, 3, 3, 3, 5, 6)[$rnd.Next(10)]
		# 偏り: 1 つの病院に 200 人ほど、市民病院に 80 人ほど
		$p = $rnd.Next(100)
		$kikan = if ($p -lt 28) { 1 } elseif ($p -lt 39) { 2 } else { 3 + $rnd.Next($kikans - 2) }
		$pay = if ($kikan -eq 2 -or $rnd.Next(100) -lt 3) { 9 } else { 1 }
		$more = @{ Kaiin_Sex = 1 + $rnd.Next(2); Kaiin_DateBirth = $join.AddDays(-365 * (28 + $rnd.Next(20))); Kaiin_DateIsekiToroku = $join.AddDays(-365 * $rnd.Next(1, 3)); Kaiin_TypeKaiin = $type; ID_Iryokikan = $kikan; ID_ShisetsuGyomu = 1 + $rnd.Next(26); Kaiin_Mail1 = "member$code@example.jp"
			Kaiin_BankCode2 = 2304; Kaiin_BankShitenCode2 = 1; Kaiin_BankKozaType2 = 1; Kaiin_BankKozaNo2 = ('{0:0000000}' -f (3000000 + $i)); Kaiin_BankKozaName2 = $kana[$s]; Kaiin_BunshoSofusaki = ($rnd.Next(10) -lt 7) }
		if ($isActive[$i]) {
			if ($rnd.Next(100) -lt 5) { $more.Kaiin_TypeZaiseki = 2 }
			if ($i % 25 -eq 0) {
				# 再入会: 入会の前に退会していた会員と、同じグループにする
				$prev = $retired | Where-Object { $_.Leave -lt $join } | Select-Object -Last 1
				if ($prev) { $more.ID_KaiinGroup = $prev.Id; $more.Kaiin_IsekiTorokuNo = 310000 + $prev.Id; $retired = @($retired | Where-Object { $_.Id -ne $prev.Id }) }
			}
		}
		else {
			$leave = $join.AddDays([Math]::Floor((($last - $join).TotalDays) * (0.2 + 0.8 * $rnd.NextDouble())))
			$more.Kaiin_TypeZaiseki = 3; $more.Kaiin_DateTaikai = $leave; $more.Kaiin_TypeTaikaiJiyu = 1 + $rnd.Next(4)
			$retired += [pscustomobject]@{ Id = $i; Leave = $leave }
		}
		$ka = @(1 + $rnd.Next(38))
		if ($i % 3 -eq 0) { $ka += 39 + $rnd.Next(20) }
		$gakkai = if ($i % 4 -eq 0) { @(1..5 | ForEach-Object { $i % 100 + $_ * 5 }) } else { @() }
		[void](Add-Kaiin $code $name ($kana[$s] + ' ﾚｲ' + $i) $join.ToString('yyyy/MM/dd') '' $more $ka $gakkai)

		# 会費設定（医師会 3 件 ＋ 参加医会）。まとめて取り込むので、CSV に書く
		$list = @($ishikai[$rnd.Next($ishikai.Count)].Split(' '))
		if ($i -eq $members) { $extra = @(1..30 | ForEach-Object { 56000 + $_ }) + @($common | Select-Object -Unique) }
		else {
			$extra = @()
			$count = @(1, 1, 2, 2, 3, 3, 3, 3, 4, 5)[$rnd.Next(10)]
			while ($extra.Count -lt $count) {
				$f = if ($rnd.Next(10) -eq 0) { 56001 + $rnd.Next(30) } else { $common[$rnd.Next($common.Count)] }
				if ($extra -notcontains $f) { $extra += $f }
			}
			if ($i % 90 -eq 0) { $extra += 99999 }
		}
		$no = 0
		foreach ($f in $list + $extra) {
			$no++
			$sh = if ($pay -eq 1 -and $no -gt 3 -and $rnd.Next(100) -lt 5) { 2 } else { $pay }
			[void]$fees.AppendFormat($inv, "{0},{1},{2},{3},0,2026/12/01 10:00:00`r`n", $i, $feeId[[int]$f], $sh, [Math]::Min($no, 4))
		}
		$own[$i] = $extra
	}
	[IO.File]::WriteAllText((Join-Path $work 'fees.csv'), $fees.ToString())
	Import-Csv32 't_kaiin_kaihi' 'fees.csv' @('ID_Kaiin Long', 'ID_Kaihi Long', 'KaihiShiharai Long', 'KaihiTypeIkai Long', 'KaihiAtenaPrtNo Long', 'LastUpdate DateTime')

	# 調整: 毎月 20 件。7 割は会費設定にある会費、3 割は調整用の会費
	$act = @($isActive.Keys | Sort-Object)
	$adj = New-Object Text.StringBuilder "ID_Kaiin,ID_Kaihi,KCS_DateYM,KCS_Cost,KCS_Memo,KCS_Shiharai,LastUpdate`r`n"
	for ($m = 0; $m -le 120; $m++) {
		$ym = (D '2016/12/01').AddMonths($m)
		for ($j = 0; $j -lt 20; $j++) {
			$id = $act[$rnd.Next($act.Count)]
			$f = if ($rnd.Next(10) -lt 7) { @($own[$id])[0] } else { 19200 + $rnd.Next(40) }
			$cost = 100 * $rnd.Next(1, 150); if ($rnd.Next(5) -eq 0) { $cost = -100 * $rnd.Next(1, 15) }
			[void]$adj.AppendFormat($inv, "{0},{1},{2:yyyy'/'MM'/'dd} 00:00:00,{3},負荷用の調整,1,2026/12/01 10:00:00`r`n", $id, $feeId[[int]$f], $ym, $cost)
		}
	}
	[IO.File]::WriteAllText((Join-Path $work 'adj.csv'), $adj.ToString(), [Text.Encoding]::GetEncoding(932))
	Import-Csv32 't_kaiin_chosei' 'adj.csv' @('ID_Kaiin Long', 'ID_Kaihi Long', 'KCS_DateYM DateTime', 'KCS_Cost Currency', 'KCS_Memo Text', 'KCS_Shiharai Long', 'LastUpdate DateTime')

	# 異動情報 2,500 件（1 人の会員に 100 件を集める）と、MAMIS の取込履歴 120 回 × 100 項目
	$ido = New-Object Text.StringBuilder "ID_Kaiin,ID_Ido,IdoDate,IdoJiyuKbn,IdoJiyuDetail_Ido,IdoJiyuDetail_IdoMemo,LastUpdate`r`n"
	for ($j = 1; $j -le 2500; $j++) {
		$id = if ($j -le 100) { $act[0] } else { 1 + $rnd.Next($members) }
		[void]$ido.AppendFormat($inv, "{0},{1},{2:yyyy'/'MM'/'dd} 00:00:00,1,{3},負荷用の異動,2026/12/01 10:00:00`r`n", $id, $j, (D '2016/12/01').AddDays($rnd.Next(3650)), 1 + $rnd.Next(5))
	}
	[IO.File]::WriteAllText((Join-Path $work 'ido.csv'), $ido.ToString(), [Text.Encoding]::GetEncoding(932))
	Import-Csv32 't_kaiin_ido' 'ido.csv' @('ID_Kaiin Long', 'ID_Ido Long', 'IdoDate DateTime', 'IdoJiyuKbn Long', 'IdoJiyuDetail_Ido Long', 'IdoJiyuDetail_IdoMemo Text', 'LastUpdate DateTime')
	$det = New-Object Text.StringBuilder "ID_MamisLog,MLD_No,ID_Kaiin,CD_Kaiin,MLD_KaiinName,MLD_ItemName,MLD_Type,MLD_Before,MLD_After,LastUpdate`r`n"
	$names = @{}
	foreach ($r in (Get-Rows 'SELECT ID_Kaiin, Kaiin_Name, Kaiin_Tel1 FROM t_kaiin').Rows) { $names[[int]$r.ID_Kaiin] = @($r.Kaiin_Name, $r.Kaiin_Tel1) }
	for ($l = 1; $l -le 120; $l++) {
		$when = (D '2016/12/05').AddMonths($l - 1).AddHours(10)
		for ($j = 1; $j -le 100; $j++) {
			$id = $act[($l * 7 + $j) % $act.Count]
			[void]$det.AppendFormat($inv, "{0},{1},{2},{3},{4},電話番号,2,0466-09-{1:0000},{5},{6:yyyy'/'MM'/'dd HH':'mm':'ss}`r`n", $l, $j, $id, (10000 + $id), $names[$id][0], $names[$id][1], $when)
		}
		Add-Row 't_mamis_log' ([ordered]@{ ID_MamisLog = $l; MLG_Date = $when; ID_Tanto = 2; MLG_TantoName = '見本　花子'; MLG_FileName = ('mamis_{0:000}.csv' -f $l); MLG_CntKaiin = 100; MLG_CntItem = 100; LastUpdate = $when })
	}
	[IO.File]::WriteAllText((Join-Path $work 'det.csv'), $det.ToString(), [Text.Encoding]::GetEncoding(932))
	Import-Csv32 't_mamis_log_detail' 'det.csv' @('ID_MamisLog Long', 'MLD_No Long', 'ID_Kaiin Long', 'CD_Kaiin Long', 'MLD_KaiinName Text', 'MLD_ItemName Text', 'MLD_Type Long', 'MLD_Before Text', 'MLD_After Text', 'LastUpdate DateTime')
}

# --- 作る -------------------------------------------------------------------------------------------
$ok = $false
try {
	Copy-Item $template $tmpDb
	Set-ItemProperty $tmpDb -Name IsReadOnly -Value $false
	if ($Set -eq 'demo') {
		[void](& $baseTool -DbPath $tmpDb -Password $Password)
		# 閉じた接続がプールに残っていると、排他で開けない
		[System.Data.OleDb.OleDbConnection]::ReleaseObjectPool()
		[GC]::Collect(); [GC]::WaitForPendingFinalizers()
	}

	Open-Db
	$feeId = @{}; $kaiinId = @{}
	foreach ($r in (Get-Rows 'SELECT CD_Kaihi, ID_Kaihi FROM t_kaihi').Rows) { $feeId[[int]$r.CD_Kaihi] = [int]$r.ID_Kaihi }
	Set-FictionalMaster
	switch ($Set) { 'demo' { New-DemoData } 'boundary' { New-BoundaryData } 'load' { New-LoadData } }
	$tran.Commit(); $tran = $null
	Write-Output ('マスターと会員: {0:0.0} 秒' -f $watch.Elapsed.TotalSeconds)

	# 引落データ（直接入れる月と、アプリに作らせる月）
	$q = New-Object QaDb $cn
	$q.Load()
	$plan = @{
		demo     = @{ From = '2025/04/01'; Count = 21; App = @('2027/01/01', '2027/02/01', '2027/03/01'); Detail = '2025/04/01'; Years = @(2025, 2026, 2027); Nendo = @(2025, 2026) }
		boundary = @{ From = '2026/10/01'; Count = 2; App = @('2026/12/01', '2027/01/01'); Detail = '2026/10/01'; Years = @(2026, 2027); Nendo = @(2026) }
		load     = @{ From = '2016/12/01'; Count = 120; App = @(, '2026/12/01'); Detail = '2026/10/01'; Years = @(, 2026); Nendo = @(, 2026) }
	}[$Set]
	for ($m = 0; $m -lt $plan.Count; $m++) { $q.AddDirect((D $plan.From).AddMonths($m)) }
	foreach ($a in $plan.App) { $q.AddApp((D $a)) }
	if ($Set -eq 'demo') {
		# 引落データの編集画面で直した月（引落データと会費の計算の結果が違う例）
		$q.EditRow((D '2026/09/01'), 10003, 31001, 4000, '手直し')
		$q.AppendRow((D '2026/09/01'), 10006, 80300, 1000, 1, '臨時')
	}
	$rows = $q.WriteDirectCsv((Join-Path $work 'hiki.csv'), 2)
	$tran = $cn.BeginTransaction()
	Import-Csv32 't_hikiotoshi' 'hiki.csv' @('ID_Hikiotoshi Long', 'ID_Kaiin Long', 'ID_Kaihi Long', 'Hiki_DateYM DateTime', 'Hiki_Cost Currency', 'Hiki_Memo Text', 'Hiki_Shiharai Long', 'LastUpdate DateTime', 'LastUpdateUser Long')
	$tran.Commit(); $tran = $null
	Write-Output ("引落データ {0} 行: {1:0.0} 秒" -f $rows, $watch.Elapsed.TotalSeconds)

	# 書いた DB の確かめ（0 でなければならない）
	$check = [ordered]@{
		'引落の行の数の差'           = "SELECT COUNT(*) - $rows FROM t_hikiotoshi"
		'会員コードの重複'           = 'SELECT COUNT(*) FROM (SELECT CD_Kaiin FROM t_kaiin GROUP BY CD_Kaiin HAVING COUNT(*) > 1)'
		'会費コードの重複'           = 'SELECT COUNT(*) FROM (SELECT CD_Kaihi FROM t_kaihi GROUP BY CD_Kaihi HAVING COUNT(*) > 1)'
		'医師会の会費が 3 行でない会員' = 'SELECT COUNT(*) FROM (SELECT ID_Kaiin FROM t_kaiin_kaihi WHERE KaihiTypeIkai <= 3 GROUP BY ID_Kaiin HAVING COUNT(*) <> 3)'
		'医療機関の無い会員'         = 'SELECT COUNT(*) FROM t_kaiin WHERE ID_Iryokikan <> 0 AND ID_Iryokikan NOT IN (SELECT ID_Iryokikan FROM t_iryokikan)'
		'退会日と在籍区分の食い違い' = 'SELECT COUNT(*) FROM t_kaiin WHERE (Kaiin_TypeZaiseki = 3 AND Kaiin_DateTaikai IS NULL) OR (Kaiin_TypeZaiseki <> 3 AND Kaiin_DateTaikai <= #2026/12/01#)'
		'入会より前の退会'           = 'SELECT COUNT(*) FROM t_kaiin WHERE Kaiin_DateTaikai < Kaiin_DateNyukai'
		'0 円の調整'                 = 'SELECT COUNT(*) FROM t_kaiin_chosei WHERE KCS_Cost = 0'
	}
	foreach ($c in $check.Keys) { $v = $q.Scalar($check[$c]); if ([int]$v -ne 0) { throw "作った DB が正しくありません（$c）: $v" } }

	$exp = Join-Path $ExpectedDir $Set
	[void][IO.Directory]::CreateDirectory($exp)
	$q.WriteExpected($exp, (D $plan.Detail), [int[]]$plan.Years, [int[]]$plan.Nendo)

	# 指紋。前に作ったときの指紋があれば比べる
	$print = @('表,件数,指紋') + $q.Fingerprint()
	$printFile = Join-Path $exp 'fingerprint.csv'
	if (Test-Path $printFile) {
		$diff = Compare-Object ([IO.File]::ReadAllLines($printFile)) $print
		if ($diff) { Write-Output '前に作ったものと、中身が違います:'; $diff | ForEach-Object { Write-Output ('  ' + $_.SideIndicator + ' ' + $_.InputObject) } }
		else { Write-Output '前に作ったものと、全部の表の中身が同じです' }
	}
	[IO.File]::WriteAllText($printFile, ($print -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding $true))
	$ok = $true
}
finally {
	if ($cn) { $cn.Close(); $cn.Dispose() }
	[GC]::Collect(); [GC]::WaitForPendingFinalizers(); [GC]::Collect()
	# Jet が DB のファイルを放すまで、少し待つことがある
	for ($i = 0; $i -lt 50; $i++) { try { $f = [IO.File]::Open($tmpDb, 'Open', 'ReadWrite', 'None'); $f.Close(); break } catch { Start-Sleep -Milliseconds 200 } }
	if ($ok) {
		Move-Item $tmpDb $db -Force
		[IO.File]::WriteAllText($mark, "make-qa-db.ps1 -Set $Set で作った DB の目印。これがあると、道具が qa-$Set.db を作り直す`r`n", (New-Object Text.UTF8Encoding $true))
	}
	Remove-Item $work -Recurse -Force -ErrorAction SilentlyContinue
}
Write-Output ('できました: {0}（{1:0.0} MB、{2:0.0} 秒）' -f $db, ((Get-Item $db).Length / 1MB), $watch.Elapsed.TotalSeconds)
