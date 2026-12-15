# マニュアルの画面キャプチャ用に、架空の担当者・医療機関・会員を DB へ入れる。
#
# 使い方（32bit 版の PowerShell で実行する。Jet OLEDB 4.0 が 32bit のため）:
#   C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -ExecutionPolicy Bypass -File make-demo-db.ps1 -DbPath <作業フォルダー>\Data.db
#
# 対象は、テンプレート DB（system\Data.mdb）をコピーした作業用の Data.db だけ。
# 開発用・本番用の DB を壊さないよう、次のときは何もせずに止まる。
#   ・パスに \bin\ を含む（開発用の出力フォルダー）
#   ・会員または医療機関が 1 件でも入っている
#
# -AddIppan を付けると、架空データを入れた後の DB に、権限が「一般」の担当者（コード 2「見本　次郎」、パスワード mihon2）を 1 人足す。
# 「管理者と一般の違い」のページの画面例（一般でログインしたメインメニュー）を撮るためのもの。
# 動作検証のシナリオ（Test/run-ui.sh）は担当者の人数を前提にしているので、最初の投入には含めず、capture.sh が別に足す。
#
# -AddManual を付けると、架空データを入れた後の DB に、会員データの画面例（第 3 章）に使うデータを足す。
#   ・会員 1 に、所属学会 2 件・異動情報 2 件・会費額調整 1 件
#   ・再入会した会員（会員コード 10009 が退会、10010 が同じ人の再入会）。在籍期間表示の画面例に使う
# 動作検証のシナリオは会員の人数（8 人）を前提にしているので、これも最初の投入には含めず、capture.sh が別に足す。
#
# 入れるデータは、すべて架空（実在の会員・医療機関とは関係がない）。
param(
	[Parameter(Mandatory = $true)][string]$DbPath,
	[string]$Password = 'ymg884',
	[switch]$AddIppan,
	[switch]$AddManual
)

$ErrorActionPreference = 'Stop'

$full = [System.IO.Path]::GetFullPath($DbPath)
if ($full -match '\\bin\\') { throw "開発用の出力フォルダーの DB には書き込みません: $full" }
if ((Test-Path $full) -eq $false) { throw "DB が見つかりません: $full" }

$cn = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$full;Jet OLEDB:Database Password=$Password")
$cn.Open()

function Get-Scalar([string]$sql) {
	$cmd = $cn.CreateCommand()
	$cmd.CommandText = $sql
	return $cmd.ExecuteScalar()
}

# 1 行を追加する。値が $null の列は指定しない（NULL のままにする）
function Add-Row([string]$table, [System.Collections.Specialized.OrderedDictionary]$values) {
	$cols = @()
	$cmd = $cn.CreateCommand()
	foreach ($key in $values.Keys) {
		$v = $values[$key]
		if ($null -eq $v) { continue }
		$cols += $key
		$p = $cmd.CreateParameter()
		if ($v -is [datetime]) { $p.OleDbType = [System.Data.OleDb.OleDbType]::Date }
		$p.Value = $v
		[void]$cmd.Parameters.Add($p)
	}
	$marks = ($cols | ForEach-Object { '?' }) -join ', '
	$cmd.CommandText = "INSERT INTO [$table] ([" + ($cols -join '], [') + "]) VALUES ($marks)"
	[void]$cmd.ExecuteNonQuery()
}

function D([string]$ymd) { return [datetime]::ParseExact($ymd, 'yyyy/MM/dd', $null) }

try {
	if ($AddIppan) {
		# 架空データを入れた DB（担当者コード 1 が「見本　花子」）にだけ足す
		if ((Get-Scalar "SELECT COUNT(*) FROM t_tantosha WHERE CD_Tanto = 1 AND TNT_Name = '見本　花子'") -ne 1) { throw '架空データを入れた DB ではありません。' }
		if ((Get-Scalar 'SELECT COUNT(*) FROM t_tantosha WHERE CD_Tanto = 2') -eq 0) {
			Add-Row 't_tantosha' ([ordered]@{
				CD_Tanto = 2; ID_Tanto = ((Get-Scalar 'SELECT MAX(ID_Tanto) FROM t_tantosha') + 1); TNT_Name = '見本　次郎'; TNT_Password = 'mihon2'
				TNT_TypeShinryojo = 0; TNT_Auth = 3; TNT_Used = $true; TNT_AvailableMyNo = $false; LastUpdate = (Get-Date).Date
			})
		}
		'一般の担当者を足しました（担当者 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_tantosha') + ' 件）'
		return
	}

	if ($AddManual) {
		# 架空データを入れた直後の DB（会員が 8 人）にだけ足す
		if ((Get-Scalar "SELECT COUNT(*) FROM t_tantosha WHERE CD_Tanto = 1 AND TNT_Name = '見本　花子'") -ne 1) { throw '架空データを入れた DB ではありません。' }
		if ((Get-Scalar 'SELECT COUNT(*) FROM t_kaiin') -ne 8) { throw '会員が 8 人の DB ではありません（すでに足してあるか、別の DB です）。' }
		$today = D((Get-Date).ToString('yyyy/MM/dd'))

		# 会員 1 の所属学会（学会マスターの先頭の 2 つ）
		$cmd = $cn.CreateCommand()
		$cmd.CommandText = 'SELECT TOP 2 ID_Gakkai FROM t_gakkai ORDER BY GKAI_Code'
		$rd = $cmd.ExecuteReader()
		$gakkais = @()
		while ($rd.Read()) { $gakkais += [int]$rd[0] }
		$rd.Close()
		foreach ($g in $gakkais) {
			Add-Row 't_kaiin_gakkai' ([ordered]@{ ID_Kaiin = 1; ID_Gakkai = $g; LastUpdate = $today })
		}

		# 会員 1 の異動情報（2015 年に会員区分の変更〔開業〕、2022 年に施設所在地変更〔移転〕）
		$idoId = (Get-Scalar 'SELECT MAX(ID_Ido) FROM t_kaiin_ido') + 1
		Add-Row 't_kaiin_ido' ([ordered]@{
			ID_Kaiin = 1; ID_Ido = $idoId; IdoDate = D('2015/04/01'); IdoJiyuKbn = 2; IdoJiyuDetail_Ido = 0
			IdoJiyuDetail_Kaiin = 1; IdoJiyuDetail_KaiinMemo = '勤務医から診療所長'; IdoJiyuDetail_Shozai = 0; IdoJiyuDetail_Address = 0; IdoJiyuDetail_Etc = 0; LastUpdate = $today
		})
		Add-Row 't_kaiin_ido' ([ordered]@{
			ID_Kaiin = 1; ID_Ido = ($idoId + 1); IdoDate = D('2022/10/01'); IdoJiyuKbn = 3; IdoJiyuDetail_Ido = 0
			IdoJiyuDetail_Kaiin = 0; IdoJiyuDetail_Shozai = 1; IdoJiyuDetail_ShozaiMemo = '見本町内で移転'; IdoJiyuDetail_Address = 0; IdoJiyuDetail_Etc = 0; LastUpdate = $today
		})

		# 会員 1 の会費額調整（内科医会に、2027 年 1 月分の 3,000 円を足す）
		$naika = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 40400"
		Add-Row 't_kaiin_chosei' ([ordered]@{ ID_Kaiin = 1; ID_Kaihi = [int]$naika; KCS_DateYM = D('2027/01/01'); KCS_Cost = 3000; KCS_Memo = '臨時会費'; KCS_Shiharai = 1; LastUpdate = $today })

		# 再入会した会員（10009: 1990/04/01 ～ 2015/03/31 で退会、10010: 同じ人が 2019/04/01 に再入会）
		$nichiiNone = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 19999"
		$keniNone = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 29999"
		$shiiNone = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 39999"
		$shiiB = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 32001"
		foreach ($m in @(@(9, 10009, 3, '1990/04/01', '2015/03/31'), @(10, 10010, 1, '2019/04/01', $null))) {
			$row = [ordered]@{
				ID_Kaiin = $m[0]; ID_KaiinGroup = 9; CD_Kaiin = $m[1]; Kaiin_Name = '善行　清'; Kaiin_NameKana = 'ｾﾞﾝｷﾞｮｳ ｷﾖｼ'
				Kaiin_Sex = 1; Kaiin_DateBirth = D('1960/03/15')
				Kaiin_Post = '251-0000'; Kaiin_Addr1 = '藤沢市見本町9-9-9'; Kaiin_Tel1 = '0466-00-0109'
				Kaiin_IsekiTorokuNo = 300009; Kaiin_DateIsekiToroku = D('1986/05/20')
				Kaiin_TypeZaiseki = $m[2]; Kaiin_DateToroku = D($m[3]); Kaiin_DateNyukai = D($m[3]); Kaiin_TypeKaiin = 3
				ID_Shinryoka_Main = 1; ID_Iryokikan = 2; ID_ShisetsuGyomu = 8
				Kaiin_BunshoSofusaki = $true; Kaiin_FaxSofusaki = $true; Kaiin_KaihiUchiwake = $true; Kaiin_JushoKeisai = $false
				LastUpdateUser = 1; LastUpdate = $today
			}
			if ($null -ne $m[4]) { $row['Kaiin_DateTaikai'] = D($m[4]); $row['Kaiin_TypeTaikaiJiyu'] = 1 }
			Add-Row 't_kaiin' $row
			$shii = $shiiB
			if ($null -ne $m[4]) { $shii = $shiiNone }
			Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $m[0]; ID_Kaihi = [int]$nichiiNone; KaihiShiharai = 9; KaihiTypeIkai = 1; LastUpdate = $today })
			Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $m[0]; ID_Kaihi = [int]$keniNone; KaihiShiharai = 9; KaihiTypeIkai = 2; LastUpdate = $today })
			Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $m[0]; ID_Kaihi = [int]$shii; KaihiShiharai = 9; KaihiTypeIkai = 3; LastUpdate = $today })
			Add-Row 't_kaiin_shinryoka' ([ordered]@{ ID_Kaiin = $m[0]; ID_Shinryoka = 1; LastUpdate = $today })
		}

		'会員データの画面例のデータを足しました（会員 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_kaiin') + ' 件、学会 ' + $gakkais.Count + ' 件）'
		return
	}

	if ((Get-Scalar 'SELECT COUNT(*) FROM t_kaiin') -ne 0) { throw '会員が入っている DB には書き込みません。' }
	if ((Get-Scalar 'SELECT COUNT(*) FROM t_iryokikan') -ne 0) { throw '医療機関が入っている DB には書き込みません。' }

	$now = D((Get-Date).ToString('yyyy/MM/dd'))

	# マスターから、使う行の ID を調べる
	$kaihiNichii = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 12000"   # 日医A①
	$kaihiNichiiNone = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 19999"   # 日医未入会
	$kaihiKeni = Get-Scalar "SELECT TOP 1 ID_Kaihi FROM t_kaihi WHERE Kaihi_KaihiType = 1 AND Kaihi_Zokusei = 2 AND Kaihi_GetsugakuCost1 > 0 ORDER BY CD_Kaihi"
	$kaihiKeniNone = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 29999"   # 県医未入会
	$kaihiShiiA = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 31001"   # 市医A
	$kaihiShiiB = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 32001"   # 市医B
	$kaihiNaika = Get-Scalar "SELECT ID_Kaihi FROM t_kaihi WHERE CD_Kaihi = 40400"   # 内科医会
	$bankShiten = Get-Scalar "SELECT TOP 1 BCD_CodeShiten FROM t_bank_code WHERE BCD_Code = 138 AND BCD_NameShiten = '藤沢'"   # 横浜銀行 藤沢支店
	if ($null -eq $bankShiten) { $bankShiten = Get-Scalar "SELECT TOP 1 BCD_CodeShiten FROM t_bank_code WHERE BCD_Code = 138" }

	# --- 担当者（ログインの画面例に使う） ---
	Add-Row 't_tantosha' ([ordered]@{
		CD_Tanto = 1; ID_Tanto = 2; TNT_Name = '見本　花子'; TNT_Password = 'mihon'
		TNT_TypeShinryojo = 0; TNT_Auth = 2; TNT_Used = $true; TNT_AvailableMyNo = $false; LastUpdate = $now
	})

	# --- 医療機関 ---
	# 列: ID, コード, 名称, カナ, 通称, 通称カナ, 郵便番号, 住所, 電話, FAX, 開設主体, 病床, 組
	$kikans = @(
		@(1, 20001, '医療法人見本会　みほん内科クリニック', 'ｲﾘｮｳﾎｳｼﾞﾝﾐﾎﾝｶｲ ﾐﾎﾝﾅｲｶｸﾘﾆｯｸ', 'みほん内科クリニック', 'ﾐﾎﾝﾅｲｶｸﾘﾆｯｸ', '251-0000', '藤沢市見本町1-2-3', '0466-00-0001', '0466-00-0002', $false, 1),
		@(2, 20002, 'サンプル総合病院', 'ｻﾝﾌﾟﾙｿｳｺﾞｳﾋﾞｮｳｲﾝ', 'サンプル総合病院', 'ｻﾝﾌﾟﾙｿｳｺﾞｳﾋﾞｮｳｲﾝ', '251-0000', '藤沢市見本町4-5-6', '0466-00-0011', '0466-00-0012', $true, 2),
		@(3, 20003, '湘南みほん小児科医院', 'ｼｮｳﾅﾝﾐﾎﾝｼｮｳﾆｶｲｲﾝ', '湘南みほん小児科', 'ｼｮｳﾅﾝﾐﾎﾝｼｮｳﾆｶ', '251-0000', '藤沢市例示台7-8-9', '0466-00-0021', '0466-00-0022', $false, 3)
	)
	foreach ($k in $kikans) {
		Add-Row 't_iryokikan' ([ordered]@{
			ID_Iryokikan = $k[0]; IRK_Code = $k[1]; IRK_Name = $k[2]; IRK_Kana = $k[3]; IRK_Tsusho = $k[4]; IRK_TsushoKana = $k[5]
			IRK_Post = $k[6]; IRK_Addr1 = $k[7]; IRK_Tel1 = $k[8]; IRK_Fax1 = $k[9]
			IRK_ByoshoUmu = $k[10]; IRK_Kaigo = $false; IRK_Etc = $false; IRK_KumiCode = $k[11]
			IRK_TaikaiKbn = $true; LastUpdateUser = 1; LastUpdate = $now
		})
	}
	# 医療機関の診療科目（1:内科 3:循環器内科 4:消化器内科）
	foreach ($pair in @(@(1, 1), @(1, 4), @(2, 1), @(2, 3), @(2, 4))) {
		Add-Row 't_iryokikan_shinryoka' ([ordered]@{ ID_Iryokikan = $pair[0]; ID_Shinryoka = $pair[1]; Chk_Shinryoka = $true; LastUpdate = $now })
	}

	# --- 会員 ---
	# 列: ID, コード, 氏名, カナ, 性別, 生年月日, 医籍登録番号, 在籍区分, 会員区分, 医療機関, 施設業務, 入会日, 主たる診療科, 口座あり
	$kaiins = @(
		@(1, 10001, '見本　太郎', 'ﾐﾎﾝ ﾀﾛｳ', 1, '1965/04/12', 300001, 1, 2, 1, 1, '1998/04/01', 1, $true),
		@(2, 10002, '見本　花子', 'ﾐﾎﾝ ﾊﾅｺ', 2, '1972/09/03', 300002, 1, 3, 1, 4, '2006/10/01', 4, $true),
		@(3, 10003, '藤沢　一郎', 'ﾌｼﾞｻﾜ ｲﾁﾛｳ', 1, '1958/01/25', 300003, 1, 1, 2, 5, '1990/06/01', 3, $true),
		@(4, 10004, '湘南　美咲', 'ｼｮｳﾅﾝ ﾐｻｷ', 2, '1980/11/30', 300004, 1, 3, 2, 8, '2012/04/01', 1, $true),
		@(5, 10005, '江島　健', 'ｴﾉｼﾏ ｹﾝ', 1, '1976/07/07', 300005, 1, 3, 2, 8, '2010/04/01', 4, $true),
		@(6, 10006, '片瀬　陽子', 'ｶﾀｾ ﾖｳｺ', 2, '1969/02/14', 300006, 1, 2, 3, 1, '2001/08/01', 1, $true),
		@(7, 10007, '鵠沼　誠', 'ｸｹﾞﾇﾏ ﾏｺﾄ', 1, '1985/05/20', 300007, 1, 3, 3, 4, '2018/04/01', 1, $false),
		@(8, 10008, '辻堂　修', 'ﾂｼﾞﾄﾞｳ ｵｻﾑ', 1, '1948/12/01', 300008, 3, 2, 3, 1, '1982/04/01', 1, $false)
	)
	foreach ($m in $kaiins) {
		$id = $m[0]
		$taikai = ($m[7] -eq 3)
		$row = [ordered]@{
			ID_Kaiin = $id; ID_KaiinGroup = $id; CD_Kaiin = $m[1]; Kaiin_Name = $m[2]; Kaiin_NameKana = $m[3]
			Kaiin_Sex = $m[4]; Kaiin_DateBirth = D($m[5])
			Kaiin_Post = '251-0000'; Kaiin_Addr1 = ('藤沢市見本町{0}-{0}-{0}' -f $id); Kaiin_Tel1 = ('0466-00-01{0:00}' -f $id)
			Kaiin_Mail1 = ('member{0:00}@example.jp' -f $id)
			Kaiin_IsekiTorokuNo = $m[6]; Kaiin_DateIsekiToroku = (D($m[5])).AddYears(26)
			Kaiin_TypeZaiseki = $m[7]; Kaiin_DateToroku = D($m[11]); Kaiin_DateNyukai = D($m[11]); Kaiin_TypeKaiin = $m[8]
			ID_Shinryoka_Main = $m[12]; ID_Iryokikan = $m[9]; ID_ShisetsuGyomu = $m[10]
			Kaiin_BunshoSofusaki = $true; Kaiin_FaxSofusaki = $true; Kaiin_KaihiUchiwake = $true; Kaiin_JushoKeisai = $false
			LastUpdateUser = 1; LastUpdate = $now
		}
		if ($m[13] -eq $true) {
			$row['Kaiin_BankCode1'] = 138; $row['Kaiin_BankShitenCode1'] = [int]$bankShiten; $row['Kaiin_BankKozaType1'] = 1
			$row['Kaiin_BankKozaNo1'] = ('{0:0000000}' -f (1000000 + $id)); $row['Kaiin_BankKozaName1'] = $m[3]
		}
		if ($taikai -eq $true) {
			$row['Kaiin_DateTaikai'] = D('2025/03/31'); $row['Kaiin_TypeTaikaiJiyu'] = 1
		}
		Add-Row 't_kaiin' $row

		# 医師会会費（日医・県医・市医の 3 行は必ず作る。退会した会員は未入会にする）
		$nichii = $kaihiNichii; $keni = $kaihiKeni; $shii = $kaihiShiiA
		if ($m[8] -eq 3) { $shii = $kaihiShiiB }
		if ($taikai -eq $true) { $nichii = $kaihiNichiiNone; $keni = $kaihiKeniNone }
		$shiharai = 1
		if ($m[13] -eq $false) { $shiharai = 9 }   # 口座が無い会員は現金
		Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $id; ID_Kaihi = [int]$nichii; KaihiShiharai = $shiharai; KaihiTypeIkai = 1; LastUpdate = $now })
		Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $id; ID_Kaihi = [int]$keni; KaihiShiharai = $shiharai; KaihiTypeIkai = 2; LastUpdate = $now })
		Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $id; ID_Kaihi = [int]$shii; KaihiShiharai = $shiharai; KaihiTypeIkai = 3; LastUpdate = $now })
		# 参加医会（内科の会員だけ、内科医会）
		if ($m[12] -eq 1 -and $taikai -eq $false) {
			Add-Row 't_kaiin_kaihi' ([ordered]@{ ID_Kaiin = $id; ID_Kaihi = [int]$kaihiNaika; KaihiShiharai = $shiharai; KaihiTypeIkai = 4; LastUpdate = $now })
		}

		# 担当診療科目
		Add-Row 't_kaiin_shinryoka' ([ordered]@{ ID_Kaiin = $id; ID_Shinryoka = $m[12]; LastUpdate = $now })
	}

	# 異動情報（1 件だけ。会員 2 が 2020/04/01 に勤務先を変えた）
	Add-Row 't_kaiin_ido' ([ordered]@{
		ID_Kaiin = 2; ID_Ido = 1; IdoDate = D('2020/04/01'); IdoJiyuKbn = 1; IdoJiyuDetail_Ido = 1
		IdoJiyuDetail_Kaiin = 0; IdoJiyuDetail_Shozai = 0; IdoJiyuDetail_Address = 0; IdoJiyuDetail_Etc = 0; LastUpdate = $now
	})

	'担当者 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_tantosha') + ' 件'
	'医療機関 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_iryokikan') + ' 件'
	'会員 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_kaiin') + ' 件'
	'会員の会費 ' + (Get-Scalar 'SELECT COUNT(*) FROM t_kaiin_kaihi') + ' 件'
}
finally {
	$cn.Close()
}
