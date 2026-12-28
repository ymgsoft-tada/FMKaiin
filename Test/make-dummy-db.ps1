# 開発用の Data.db から、個人の情報を架空の値に置き換えた DB（ダミーの Data.db）を作る。
#
# 使い方（32 ビットの PowerShell で実行する。Jet が 32 ビットのため）:
#   C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -NoProfile -ExecutionPolicy Bypass -File Test\make-dummy-db.ps1 -Source <元の Data.db> -Out <作るファイル>
#
# 行うこと:
#   1. 元の DB を <作るファイル>.work へコピーする（元の DB は読むだけで、書き換えない）
#   2. コピーの中の、個人や組織が分かる列を、架空の値に置き換える（下の「置き換える列」）
#   3. コピーを最適化して <作るファイル> に書く（置き換える前の値が、ファイルの空き領域に残らないようにするため）
#   4. 元の値（氏名・住所・電話・メール・口座名義・医療機関名）が、できたファイルに残っていないかを調べる。残っていれば、終了コード 1
#
# 置き換え方:
#   氏名     架空の姓と名の組み合わせ。元の姓・名と同じ文字数にする。同じ姓は同じ架空の姓になる。フリガナは架空の氏名に合わせる
#   そのほか 文字の種類（漢字・ひらがな・カタカナ・半角カナ・英字・数字）と文字数を保って、でたらめな文字にする。
#            空白と記号、「病院」「クリニック」「丁目」などのありふれた語はそのまま残す（帳票の文字数・幅を、元のデータと同じにするため）
#   生年月日 年はそのまま、月日を変える
#   同じ元の値からは、いつも同じ架空の値ができる（乱数の種を元の値から作る）。件数・ID・金額・日付（生年月日を除く）・区分は変えない。
#
# 置き換える列:
#   t_kaiin              氏名、フリガナ、旧氏名、生年月日、郵便番号、住所、電話、FAX、メール、医籍登録番号、指定医その他、口座番号、口座名義、退会メモ、メモ
#   t_iryokikan          名称、カナ、通称、郵便番号、住所、電話、FAX、メモ
#   t_basic              名称、代表者、郵便番号、住所、電話、FAX、法人番号、マイナンバーのパスワード
#   t_bank               委託者コード、口座番号、FD のファイル名（フォルダーを除く）
#   t_tantosha           担当者名（パスワードは変えない）
#   t_kaihi              口座番号、口座名義
#   t_hikiotoshi、t_kaiin_chosei、t_kaiin_ido   メモ
#   t_mamis_log、t_mamis_log_detail             担当者名、ファイル名、会員名、変更前・変更後
#
# 注意:
#   できたファイルは架空のデータだが、元の DB の件数・金額・区分はそのまま入っている。
#   出力先が bin フォルダーの中のとき、元と同じファイルのとき、すでにあるときは、実行しない。
param(
	[Parameter(Mandatory = $true)][string]$Source,
	[Parameter(Mandatory = $true)][string]$Out,
	[string]$Exe = ''
)

$ErrorActionPreference = 'Stop'

if ([IntPtr]::Size -ne 4)
{
	Write-Output '32 ビットの PowerShell（C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe）で実行してください。'
	exit 2
}

$Source = (Resolve-Path -LiteralPath $Source).ProviderPath
$Out = [IO.Path]::GetFullPath($Out)
if ($Exe -eq '')
{
	$Exe = Join-Path $PSScriptRoot '..\FMKaiin\bin\Debug\FMKaiin.exe'
}
$Exe = (Resolve-Path -LiteralPath $Exe).ProviderPath

if ($Out -ieq $Source)
{
	Write-Output '出力先が、元の DB と同じです。'
	exit 2
}
if ($Out -match '\\bin\\')
{
	Write-Output ('開発用の出力フォルダーには書きません: ' + $Out)
	exit 2
}
$work = $Out + '.work'
if ((Test-Path -LiteralPath $Out) -or (Test-Path -LiteralPath $work))
{
	Write-Output ('出力先のファイル（か、その .work）がすでにあります。別の名前を指定するか、先に片付けてください: ' + $Out)
	exit 2
}

Add-Type -Language CSharp -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Security.Cryptography;
using System.Text;

public static class DummyMaker
{
	// 元の DB にある氏名（架空の氏名が、たまたま実在の氏名と同じにならないようにする）
	public static HashSet<string> RealNames = new HashSet<string>();
	// 元の DB にあるフリガナと口座名義（半角カナ）
	public static HashSet<string> RealKanas = new HashSet<string>();

	static readonly string[][] Sur1 = P("林:ﾊﾔｼ,森:ﾓﾘ,原:ﾊﾗ,東:ｱｽﾞﾏ,南:ﾐﾅﾐ,谷:ﾀﾆ,岡:ｵｶ,泉:ｲｽﾞﾐ,関:ｾｷ,堀:ﾎﾘ,辻:ﾂｼﾞ,西:ﾆｼ");
	static readonly string[][] Sur2 = P("青山:ｱｵﾔﾏ,秋山:ｱｷﾔﾏ,朝倉:ｱｻｸﾗ,石川:ｲｼｶﾜ,上野:ｳｴﾉ,内田:ｳﾁﾀﾞ,大野:ｵｵﾉ,岡本:ｵｶﾓﾄ,片山:ｶﾀﾔﾏ,北村:ｷﾀﾑﾗ,工藤:ｸﾄﾞｳ,黒田:ｸﾛﾀﾞ,小山:ｺﾔﾏ,桜井:ｻｸﾗｲ,柴田:ｼﾊﾞﾀ,白石:ｼﾗｲｼ,杉山:ｽｷﾞﾔﾏ,関口:ｾｷｸﾞﾁ,高木:ﾀｶｷﾞ,竹内:ﾀｹｳﾁ,千葉:ﾁﾊﾞ,土屋:ﾂﾁﾔ,中島:ﾅｶｼﾞﾏ,西田:ﾆｼﾀﾞ,野村:ﾉﾑﾗ,浜田:ﾊﾏﾀﾞ,平野:ﾋﾗﾉ,福田:ﾌｸﾀﾞ,星野:ﾎｼﾉ,松井:ﾏﾂｲ,水野:ﾐｽﾞﾉ,村上:ﾑﾗｶﾐ,森田:ﾓﾘﾀ,矢野:ﾔﾉ,山口:ﾔﾏｸﾞﾁ,横山:ﾖｺﾔﾏ,吉川:ﾖｼｶﾜ,和田:ﾜﾀﾞ,安藤:ｱﾝﾄﾞｳ,今井:ｲﾏｲ");
	static readonly string[][] Sur3 = P("小野寺:ｵﾉﾃﾞﾗ,長谷川:ﾊｾｶﾞﾜ,五十嵐:ｲｶﾞﾗｼ,佐々木:ｻｻｷ,久保田:ｸﾎﾞﾀ,宇都宮:ｳﾂﾉﾐﾔ,日比野:ﾋﾋﾞﾉ,大河内:ｵｵｺｳﾁ,小笠原:ｵｶﾞｻﾜﾗ,阿久津:ｱｸﾂ,長谷部:ﾊｾﾍﾞ,小松原:ｺﾏﾂﾊﾞﾗ");
	static readonly string[][] Male1 = P("誠:ﾏｺﾄ,明:ｱｷﾗ,学:ﾏﾅﾌﾞ,茂:ｼｹﾞﾙ,進:ｽｽﾑ,実:ﾐﾉﾙ,清:ｷﾖｼ,豊:ﾕﾀｶ,修:ｵｻﾑ,徹:ﾄｵﾙ");
	static readonly string[][] Male2 = P("太郎:ﾀﾛｳ,次郎:ｼﾞﾛｳ,健一:ｹﾝｲﾁ,和夫:ｶｽﾞｵ,直樹:ﾅｵｷ,大輔:ﾀﾞｲｽｹ,正人:ﾏｻﾄ,浩二:ｺｳｼﾞ,達也:ﾀﾂﾔ,秀樹:ﾋﾃﾞｷ,康弘:ﾔｽﾋﾛ,雅之:ﾏｻﾕｷ,俊介:ｼｭﾝｽｹ,哲也:ﾃﾂﾔ,隆司:ﾀｶｼ,義男:ﾖｼｵ,光男:ﾐﾂｵ,英明:ﾋﾃﾞｱｷ,信也:ｼﾝﾔ,智之:ﾄﾓﾕｷ,正和:ﾏｻｶｽﾞ,洋平:ﾖｳﾍｲ,祐介:ﾕｳｽｹ,昌弘:ﾏｻﾋﾛ");
	static readonly string[][] Male3 = P("健太郎:ｹﾝﾀﾛｳ,喜久雄:ｷｸｵ,慎一郎:ｼﾝｲﾁﾛｳ,雄一郎:ﾕｳｲﾁﾛｳ,幸之助:ｺｳﾉｽｹ,竜太郎:ﾘｭｳﾀﾛｳ,栄次郎:ｴｲｼﾞﾛｳ,源一郎:ｹﾞﾝｲﾁﾛｳ");
	static readonly string[][] Female1 = P("恵:ﾒｸﾞﾐ,薫:ｶｵﾙ,忍:ｼﾉﾌﾞ,茜:ｱｶﾈ,緑:ﾐﾄﾞﾘ,光:ﾋｶﾙ,葵:ｱｵｲ,遥:ﾊﾙｶ");
	static readonly string[][] Female2 = P("花子:ﾊﾅｺ,春子:ﾊﾙｺ,洋子:ﾖｳｺ,幸子:ｻﾁｺ,美咲:ﾐｻｷ,由美:ﾕﾐ,恵子:ｹｲｺ,京子:ｷｮｳｺ,明美:ｱｹﾐ,直美:ﾅｵﾐ,裕子:ﾕｳｺ,典子:ﾉﾘｺ,久美:ｸﾐ,智子:ﾄﾓｺ,陽子:ﾖｳｺ,節子:ｾﾂｺ,和子:ｶｽﾞｺ,千春:ﾁﾊﾙ,真弓:ﾏﾕﾐ,香織:ｶｵﾘ");
	static readonly string[][] Female3 = P("小百合:ｻﾕﾘ,美智子:ﾐﾁｺ,真理子:ﾏﾘｺ,由美子:ﾕﾐｺ,久美子:ｸﾐｺ,奈々子:ﾅﾅｺ,佐知子:ｻﾁｺ,麻衣子:ﾏｲｺ");

	const string Kanji = "見本架空仮例試案模擬標準上中下東西南北山川田野原島崎";
	const string Hira = "あいうえおかきくけこさしすせそたちつてとなにぬねの";
	const string Kata = "アイウエオカキクケコサシスセソタチツテトナニヌネノ";
	const string HKana = "ｱｲｳｴｵｶｷｸｹｺｻｼｽｾｿﾀﾁﾂﾃﾄﾅﾆﾇﾈﾉﾊﾋﾌﾍﾎﾏﾐﾑﾒﾓﾔﾕﾖﾗﾘﾙﾚﾛﾜ";

	// そのまま残す、ありふれた語（長いものを先に当てる）
	public static readonly string[] OrgWords = Sorted("医療法人社団,医療法人財団,社会医療法人,医療法人,一般社団法人,公益社団法人,一般財団法人,公益財団法人,社会福祉法人,独立行政法人,国立,県立,市立,市民,総合,大学,病院,医院,クリニック,診療所,医師会,医会,センター,内科,外科,小児科,眼科,耳鼻咽喉科,皮膚科,整形外科,産婦人科,泌尿器科,歯科,胃腸科,循環器,脳神経,精神科,心療,健診,老人保健施設,介護,訪問,看護,ステーション,ホーム,理事長,院長,会長,会,ｲ),ｼﾔ),ｻﾞｲ),ｶ),ﾕ),ﾘｼﾞﾁﾖｳ,ｲﾝﾁﾖｳ,ｸﾘﾆﾂｸ,ﾋﾞﾖｳｲﾝ,ｲｲﾝ");
	public static readonly string[] AddrWords = Sorted("丁目,番地,号室,マンション,ビル,ハイツ,コーポ,都,道,府,県,市,区,町,村,郡,番,号,階");
	public static readonly string[] NoWords = new string[0];

	static string[][] P(string s)
	{
		string[] a = s.Split(',');
		string[][] r = new string[a.Length][];
		for (int i = 0; i < a.Length; i++) { r[i] = a[i].Split(':'); }
		return r;
	}

	static string[] Sorted(string s)
	{
		string[] a = s.Split(',');
		Array.Sort(a, delegate(string x, string y) { return y.Length.CompareTo(x.Length); });
		return a;
	}

	static Random Rng(string kind, string s)
	{
		using (MD5 md5 = MD5.Create())
		{
			byte[] h = md5.ComputeHash(Encoding.UTF8.GetBytes(kind + "|" + s));
			return new Random(BitConverter.ToInt32(h, 0));
		}
	}

	// key は乱数の種にする元の値、n は作る文字数
	static string[] PickPart(string kind, string key, int n, string[][] p1, string[][] p2, string[][] p3, int salt)
	{
		Random r = Rng(kind + salt, key);
		if (n <= 1) { return p1[r.Next(p1.Length)]; }
		if (n == 2) { return p2[r.Next(p2.Length)]; }
		if (n == 3) { return p3[r.Next(p3.Length)]; }
		// 4 文字以上は、3 文字の候補の後ろを、ありふれた漢字で埋める（候補どうしを つなぐと、実在の氏名を含むことがあるため）
		string[] a = p3[r.Next(p3.Length)];
		StringBuilder sb = new StringBuilder(a[0]);
		for (int i = 3; i < n; i++) { sb.Append(Kanji[r.Next(Kanji.Length)]); }
		return new string[] { sb.ToString(), a[1] };
	}

	/// <summary>氏名を、架空の氏名にする。戻り値は { 氏名, フリガナ }。sex は 2 が女性。</summary>
	public static string[] Name(string orig, int sex)
	{
		if (string.IsNullOrEmpty(orig) == true) { return new string[] { orig, "" }; }

		char sep = '\0';
		int at = orig.IndexOf('\u3000');
		if (at > 0 && at < orig.Length - 1) { sep = '\u3000'; }
		else
		{
			at = orig.IndexOf(' ');
			if (at > 0 && at < orig.Length - 1) { sep = ' '; }
		}

		for (int salt = 0; ; salt++)
		{
			string name;
			string kana;
			if (sep == '\0')
			{
				string[] one = PickPart("sur", orig, orig.Length, Sur1, Sur2, Sur3, salt);
				name = one[0];
				kana = one[1];
			}
			else
			{
				string s = orig.Substring(0, at);
				string g = orig.Substring(at + 1);
				// 姓は、元の姓だけから決める（同じ姓の会員は、同じ架空の姓になる）
				string[] sur = PickPart("sur", s, s.Length, Sur1, Sur2, Sur3, 0);
				string[] giv = (sex == 2)
					? PickPart("giv", orig, g.Length, Female1, Female2, Female3, salt)
					: PickPart("giv", orig, g.Length, Male1, Male2, Male3, salt);
				name = sur[0] + sep + giv[0];
				kana = sur[1] + " " + giv[1];
			}
			if (HitsReal(name, kana) == false || salt >= 200)
			{
				return new string[] { name, kana };
			}
		}
	}

	/// <summary>架空の氏名・フリガナが、実在の氏名・フリガナ・口座名義を含む（か、含まれる）。</summary>
	static bool HitsReal(string name, string kana)
	{
		foreach (string real in RealNames)
		{
			if (name.IndexOf(real, StringComparison.Ordinal) >= 0 || real.IndexOf(name, StringComparison.Ordinal) >= 0) { return true; }
		}
		foreach (string real in RealKanas)
		{
			if (kana.IndexOf(real, StringComparison.Ordinal) >= 0 || real.IndexOf(kana, StringComparison.Ordinal) >= 0) { return true; }
		}
		return false;
	}

	static bool IsKanji(char c) { return (c >= '\u4E00' && c <= '\u9FFF') || c == '\u3005'; }

	/// <summary>文字の種類と文字数を保って、でたらめな文字にする。keep の語・空白・記号は残す。</summary>
	public static string Scramble(string kind, string orig, string[] keep)
	{
		if (string.IsNullOrEmpty(orig) == true) { return orig; }

		bool[] hold = new bool[orig.Length];
		foreach (string w in keep)
		{
			int from = 0;
			while (true)
			{
				int i = orig.IndexOf(w, from, StringComparison.Ordinal);
				if (i < 0) { break; }
				for (int k = 0; k < w.Length; k++) { hold[i + k] = true; }
				from = i + w.Length;
			}
		}

		Random r = Rng(kind, orig);
		StringBuilder sb = new StringBuilder(orig.Length);
		for (int i = 0; i < orig.Length; i++)
		{
			char c = orig[i];
			if (hold[i] == true) { sb.Append(c); }
			else if (c >= '0' && c <= '9') { sb.Append((char)('0' + r.Next(10))); }
			else if (c >= '\uFF10' && c <= '\uFF19') { sb.Append((char)('\uFF10' + r.Next(10))); }
			else if (c >= 'a' && c <= 'z') { sb.Append((char)('a' + r.Next(26))); }
			else if (c >= 'A' && c <= 'Z') { sb.Append((char)('A' + r.Next(26))); }
			else if (c >= '\uFF41' && c <= '\uFF5A') { sb.Append((char)('\uFF41' + r.Next(26))); }
			else if (c >= '\uFF21' && c <= '\uFF3A') { sb.Append((char)('\uFF21' + r.Next(26))); }
			else if (IsKanji(c) == true) { sb.Append(Kanji[r.Next(Kanji.Length)]); }
			else if (c >= '\u3042' && c <= '\u3093' && "ぁぃぅぇぉっゃゅょ".IndexOf(c) < 0) { sb.Append(Hira[r.Next(Hira.Length)]); }
			else if (c >= '\u30A2' && c <= '\u30F3' && "ァィゥェォッャュョ".IndexOf(c) < 0) { sb.Append(Kata[r.Next(Kata.Length)]); }
			else if (c >= '\uFF71' && c <= '\uFF9D') { sb.Append(HKana[r.Next(HKana.Length)]); }
			else { sb.Append(c); }
		}
		return sb.ToString();
	}

	/// <summary>数字だけを変える。先頭の文字は残す（電話番号の 0 など）。</summary>
	public static string Digits(string kind, string orig, bool keepFirst)
	{
		if (string.IsNullOrEmpty(orig) == true) { return orig; }
		Random r = Rng(kind, orig);
		StringBuilder sb = new StringBuilder(orig.Length);
		for (int i = 0; i < orig.Length; i++)
		{
			char c = orig[i];
			if (i == 0 && keepFirst == true) { sb.Append(c); }
			else if (c >= '0' && c <= '9') { sb.Append((char)('0' + r.Next(10))); }
			else if (c >= '\uFF10' && c <= '\uFF19') { sb.Append((char)('\uFF10' + r.Next(10))); }
			else { sb.Append(c); }
		}
		return sb.ToString();
	}

	/// <summary>メール アドレス。@ の前を同じ文字数のでたらめな英数字にし、後ろを example.com にする。</summary>
	public static string Mail(string orig)
	{
		if (string.IsNullOrEmpty(orig) == true) { return orig; }
		int at = orig.IndexOf('@');
		string local = (at >= 0) ? orig.Substring(0, at) : orig;
		Random r = Rng("mail", orig);
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < Math.Max(local.Length, 1); i++) { sb.Append((char)('a' + r.Next(26))); }
		return sb.ToString() + "@example.com";
	}

	/// <summary>生年月日。年はそのまま、月日を変える。</summary>
	public static DateTime Birth(DateTime orig, string key)
	{
		Random r = Rng("birth", key + orig.ToString("yyyyMMdd"));
		return new DateTime(orig.Year, 1 + r.Next(12), 1 + r.Next(28));
	}

	/// <summary>整数（医籍登録番号）。桁数を保つ。</summary>
	public static int Number(string kind, int orig)
	{
		if (orig <= 0) { return orig; }
		string s = orig.ToString();
		Random r = Rng(kind, s);
		StringBuilder sb = new StringBuilder();
		for (int i = 0; i < s.Length; i++) { sb.Append((char)('0' + ((i == 0) ? 1 + r.Next(9) : r.Next(10)))); }
		return int.Parse(sb.ToString());
	}
}
'@

$asm = [Reflection.Assembly]::LoadFrom($Exe)
$pw = $asm.GetType('App.AppConst').GetField('AppDBPassword').GetRawConstantValue()

Copy-Item -LiteralPath $Source -Destination $work

$conStr = 'Provider=Microsoft.Jet.OLEDB.4.0;Data Source=' + $work + ';Jet OLEDB:Database Password="' + $pw + '";'
$cn = New-Object System.Data.OleDb.OleDbConnection $conStr
$cn.Open()

function Read-Table([string]$sql)
{
	$da = New-Object System.Data.OleDb.OleDbDataAdapter($sql, $cn)
	$dt = New-Object System.Data.DataTable
	[void]$da.Fill($dt)
	if ($sql -match 'FROM \[?(\w+)') { $dt.TableName = $Matches[1] }
	return ,$dt
}

# 列の値を書き換える。$changes は { 列名 = 新しい値 } の表。値が変わらない列は書かない
function Update-Row([string]$table, [int]$idAuto, [System.Collections.Specialized.OrderedDictionary]$changes)
{
	if ($changes.Count -eq 0) { return }
	$cmd = $cn.CreateCommand()
	$sets = @()
	foreach ($k in $changes.Keys)
	{
		$sets += ('[' + $k + '] = ?')
		[void]$cmd.Parameters.AddWithValue('@' + $k, $changes[$k])
	}
	[void]$cmd.Parameters.AddWithValue('@id', $idAuto)
	$cmd.CommandText = 'UPDATE [' + $table + '] SET ' + ($sets -join ', ') + ' WHERE ID_Auto = ?'
	[void]$cmd.ExecuteNonQuery()
	$cmd.Dispose()
}

# 残っていないかを調べる、元の値（長いものだけ）
# 値 → その値があった列（残っていたときに、どの列の値かを表示する）
$originals = New-Object 'System.Collections.Generic.Dictionary[string,string]'
$script:unchanged = 0

function Add-Change([System.Collections.Specialized.OrderedDictionary]$changes, [System.Data.DataRow]$row, [string]$col, $newValue, [int]$minLen)
{
	$old = $row[$col]
	if ($old -is [DBNull]) { return }
	if ($old -is [string])
	{
		if ($old -eq '') { return }
		if ($old -ceq [string]$newValue) { $script:unchanged++; return }
		if ($old.Length -ge $minLen) { $originals[$old] = ($row.Table.TableName + '.' + $col) }
	}
	elseif ($old -eq $newValue) { return }
	$changes[$col] = $newValue
}

$org = [DummyMaker]::OrgWords
$adr = [DummyMaker]::AddrWords
$non = [DummyMaker]::NoWords

# ---- 氏名の一覧（架空の氏名が、実在の氏名と重ならないようにする）----
$kaiin = Read-Table 'SELECT * FROM t_kaiin'
foreach ($r in $kaiin.Rows)
{
	foreach ($c in @('Kaiin_Name', 'Kaiin_NameOld'))
	{
		if (($r[$c] -isnot [DBNull]) -and ($r[$c] -ne '')) { [void][DummyMaker]::RealNames.Add([string]$r[$c]) }
	}
	foreach ($c in @('Kaiin_NameKana', 'Kaiin_NameKanaOld', 'Kaiin_BankKozaName1', 'Kaiin_BankKozaName2', 'Kaiin_BankKozaName3'))
	{
		if (($r[$c] -isnot [DBNull]) -and (([string]$r[$c]).Length -ge 4)) { [void][DummyMaker]::RealKanas.Add([string]$r[$c]) }
	}
}

# ---- t_kaiin ----
foreach ($r in $kaiin.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	$sex = 0
	if ($r['Kaiin_Sex'] -isnot [DBNull]) { $sex = [int]$r['Kaiin_Sex'] }

	if (($r['Kaiin_Name'] -isnot [DBNull]) -and ($r['Kaiin_Name'] -ne ''))
	{
		$n = [DummyMaker]::Name([string]$r['Kaiin_Name'], $sex)
		Add-Change $ch $r 'Kaiin_Name' $n[0] 3
		Add-Change $ch $r 'Kaiin_NameKana' $n[1] 99
	}
	else
	{
		if ($r['Kaiin_NameKana'] -isnot [DBNull]) { Add-Change $ch $r 'Kaiin_NameKana' ([DummyMaker]::Scramble('kana', [string]$r['Kaiin_NameKana'], $non)) 99 }
	}
	if (($r['Kaiin_NameOld'] -isnot [DBNull]) -and ($r['Kaiin_NameOld'] -ne ''))
	{
		$n = [DummyMaker]::Name([string]$r['Kaiin_NameOld'], $sex)
		Add-Change $ch $r 'Kaiin_NameOld' $n[0] 3
		Add-Change $ch $r 'Kaiin_NameKanaOld' $n[1] 99
	}
	else
	{
		if ($r['Kaiin_NameKanaOld'] -isnot [DBNull]) { Add-Change $ch $r 'Kaiin_NameKanaOld' ([DummyMaker]::Scramble('kana', [string]$r['Kaiin_NameKanaOld'], $non)) 99 }
	}
	if ($r['Kaiin_DateBirth'] -isnot [DBNull]) { Add-Change $ch $r 'Kaiin_DateBirth' ([DummyMaker]::Birth([datetime]$r['Kaiin_DateBirth'], [string]$r['ID_Kaiin'])) 0 }
	if ($r['Kaiin_IsekiTorokuNo'] -isnot [DBNull]) { Add-Change $ch $r 'Kaiin_IsekiTorokuNo' ([DummyMaker]::Number('iseki', [int]$r['Kaiin_IsekiTorokuNo'])) 0 }

	foreach ($c in @('Kaiin_Post')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('post', [string]$r[$c], $false)) 99 } }
	foreach ($c in @('Kaiin_Tel1', 'Kaiin_Tel2', 'Kaiin_Fax')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('tel', [string]$r[$c], $true)) 10 } }
	foreach ($c in @('Kaiin_Addr1', 'Kaiin_Addr2')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('addr', [string]$r[$c], $adr)) 6 } }
	foreach ($c in @('Kaiin_Mail1', 'Kaiin_Mail2')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Mail([string]$r[$c])) 8 } }
	foreach ($c in @('Kaiin_BankKozaNo1', 'Kaiin_BankKozaNo2', 'Kaiin_BankKozaNo3')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('koza', [string]$r[$c], $false)) 99 } }
	foreach ($c in @('Kaiin_BankKozaName1', 'Kaiin_BankKozaName2', 'Kaiin_BankKozaName3')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('kozaname', [string]$r[$c], $org)) 8 } }
	foreach ($c in @('Kaiin_ShiteiiEtc', 'Kaiin_TaikaiEtcmemo', 'Kaiin_Memo')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('memo', [string]$r[$c], $non)) 8 } }

	Update-Row 't_kaiin' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_kaiin: ' + $kaiin.Rows.Count + ' 行')

# ---- t_iryokikan ----
$t = Read-Table 'SELECT * FROM t_iryokikan'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	foreach ($c in @('IRK_Name', 'IRK_Tsusho')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('org', [string]$r[$c], $org)) 5 } }
	foreach ($c in @('IRK_Kana', 'IRK_TsushoKana')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('orgkana', [string]$r[$c], $org)) 8 } }
	if ($r['IRK_Post'] -isnot [DBNull]) { Add-Change $ch $r 'IRK_Post' ([DummyMaker]::Digits('post', [string]$r['IRK_Post'], $false)) 99 }
	foreach ($c in @('IRK_Addr1', 'IRK_Addr2')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('addr', [string]$r[$c], $adr)) 6 } }
	foreach ($c in @('IRK_Tel1', 'IRK_Fax1')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('tel', [string]$r[$c], $true)) 10 } }
	if ($r['IRK_Memo'] -isnot [DBNull]) { Add-Change $ch $r 'IRK_Memo' ([DummyMaker]::Scramble('memo', [string]$r['IRK_Memo'], $non)) 8 }
	Update-Row 't_iryokikan' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_iryokikan: ' + $t.Rows.Count + ' 行')

# ---- t_basic ----
$t = Read-Table 'SELECT * FROM t_basic'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	foreach ($c in @('BAS_Name', 'BAS_Name2')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('org', [string]$r[$c], $org)) 5 } }
	if ($r['BAS_NameFurigana'] -isnot [DBNull]) { Add-Change $ch $r 'BAS_NameFurigana' ([DummyMaker]::Scramble('orgkana', [string]$r['BAS_NameFurigana'], $org)) 8 }
	foreach ($c in @('BAS_NameDaihyo', 'BAS_NameDaihyo2')) { if (($r[$c] -isnot [DBNull]) -and ($r[$c] -ne '')) { Add-Change $ch $r $c ([DummyMaker]::Name([string]$r[$c], 0)[0]) 3 } }
	if ($r['BAS_Post'] -isnot [DBNull]) { Add-Change $ch $r 'BAS_Post' ([DummyMaker]::Digits('post', [string]$r['BAS_Post'], $false)) 99 }
	foreach ($c in @('BAS_Addr1', 'BAS_Addr2')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('addr', [string]$r[$c], $adr)) 6 } }
	foreach ($c in @('BAS_Tel1', 'BAS_Tel2', 'BAS_Fax')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('tel', [string]$r[$c], $true)) 10 } }
	if ($r['BAS_HojinNo'] -isnot [DBNull]) { Add-Change $ch $r 'BAS_HojinNo' ([DummyMaker]::Digits('hojin', [string]$r['BAS_HojinNo'], $false)) 10 }
	if ($r['BAS_MyNoPWD'] -isnot [DBNull]) { Add-Change $ch $r 'BAS_MyNoPWD' ([DummyMaker]::Scramble('pwd', [string]$r['BAS_MyNoPWD'], $non)) 99 }
	Update-Row 't_basic' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_basic: ' + $t.Rows.Count + ' 行')

# ---- t_bank ----
$t = Read-Table 'SELECT * FROM t_bank'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	foreach ($c in @('BNK_CodeCompany', 'BNK_KozaNo')) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Digits('koza', [string]$r[$c], $false)) 99 } }
	if (($r['BNK_FDFile'] -isnot [DBNull]) -and ($r['BNK_FDFile'] -ne '')) { Add-Change $ch $r 'BNK_FDFile' ([IO.Path]::GetFileName([string]$r['BNK_FDFile'])) 99 }
	Update-Row 't_bank' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_bank: ' + $t.Rows.Count + ' 行')

# ---- t_tantosha ----
$t = Read-Table 'SELECT * FROM t_tantosha'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	if (($r['TNT_Name'] -isnot [DBNull]) -and ($r['TNT_Name'] -ne '')) { Add-Change $ch $r 'TNT_Name' ([DummyMaker]::Name([string]$r['TNT_Name'], 0)[0]) 3 }
	Update-Row 't_tantosha' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_tantosha: ' + $t.Rows.Count + ' 行')

# ---- t_kaihi ----
$t = Read-Table 'SELECT ID_Auto, Kaihi_BankKozaNo, Kaihi_BankKozaName, Kaihi_BankKozaNameKana FROM t_kaihi'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	if ($r['Kaihi_BankKozaNo'] -isnot [DBNull]) { Add-Change $ch $r 'Kaihi_BankKozaNo' ([DummyMaker]::Digits('koza', [string]$r['Kaihi_BankKozaNo'], $false)) 99 }
	if ($r['Kaihi_BankKozaName'] -isnot [DBNull]) { Add-Change $ch $r 'Kaihi_BankKozaName' ([DummyMaker]::Scramble('org', [string]$r['Kaihi_BankKozaName'], $org)) 5 }
	if ($r['Kaihi_BankKozaNameKana'] -isnot [DBNull]) { Add-Change $ch $r 'Kaihi_BankKozaNameKana' ([DummyMaker]::Scramble('kozaname', [string]$r['Kaihi_BankKozaNameKana'], $org)) 8 }
	Update-Row 't_kaihi' ([int]$r['ID_Auto']) $ch
}
Write-Output ('t_kaihi: ' + $t.Rows.Count + ' 行')

# ---- メモだけの表 ----
$memos = @(
	@('t_hikiotoshi', @('Hiki_Memo')),
	@('t_kaiin_chosei', @('KCS_Memo')),
	@('t_kaiin_ido', @('IdoJiyuDetail_IdoMemo', 'IdoJiyuDetail_KaiinMemo', 'IdoJiyuDetail_ShozaiMemo', 'IdoJiyuDetail_AddressMemo', 'IdoJiyuDetail_EtcMemo')),
	@('t_mamis_log_detail', @('MLD_Before', 'MLD_After'))
)
foreach ($m in $memos)
{
	$name = $m[0]
	$cols = $m[1]
	$t = Read-Table ('SELECT ID_Auto, ' + ($cols -join ', ') + ' FROM [' + $name + ']')
	foreach ($r in $t.Rows)
	{
		$ch = New-Object System.Collections.Specialized.OrderedDictionary
		foreach ($c in $cols) { if ($r[$c] -isnot [DBNull]) { Add-Change $ch $r $c ([DummyMaker]::Scramble('memo', [string]$r[$c], $non)) 8 } }
		Update-Row $name ([int]$r['ID_Auto']) $ch
	}
	Write-Output ($name + ': ' + $t.Rows.Count + ' 行')
}

# ---- MAMIS の取込の記録 ----
$t = Read-Table 'SELECT ID_Auto, MLG_TantoName, MLG_FileName FROM t_mamis_log'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	if (($r['MLG_TantoName'] -isnot [DBNull]) -and ($r['MLG_TantoName'] -ne '')) { Add-Change $ch $r 'MLG_TantoName' ([DummyMaker]::Name([string]$r['MLG_TantoName'], 0)[0]) 3 }
	if (($r['MLG_FileName'] -isnot [DBNull]) -and ($r['MLG_FileName'] -ne '')) { Add-Change $ch $r 'MLG_FileName' ('mamis' + [IO.Path]::GetExtension([string]$r['MLG_FileName'])) 8 }
	Update-Row 't_mamis_log' ([int]$r['ID_Auto']) $ch
}
$t = Read-Table 'SELECT d.ID_Auto, d.MLD_KaiinName, k.Kaiin_Sex FROM t_mamis_log_detail AS d LEFT JOIN t_kaiin AS k ON d.ID_Kaiin = k.ID_Kaiin'
foreach ($r in $t.Rows)
{
	$ch = New-Object System.Collections.Specialized.OrderedDictionary
	$sex = 0
	if ($r['Kaiin_Sex'] -isnot [DBNull]) { $sex = [int]$r['Kaiin_Sex'] }
	if (($r['MLD_KaiinName'] -isnot [DBNull]) -and ($r['MLD_KaiinName'] -ne '')) { Add-Change $ch $r 'MLD_KaiinName' ([DummyMaker]::Name([string]$r['MLD_KaiinName'], $sex)[0]) 3 }
	Update-Row 't_mamis_log_detail' ([int]$r['ID_Auto']) $ch
}
Write-Output 't_mamis_log・t_mamis_log_detail: 済'

$cn.Close()
$cn.Dispose()
[System.Data.OleDb.OleDbConnection]::ReleaseObjectPool()
[GC]::Collect()
[GC]::WaitForPendingFinalizers()

# ---- 最適化（置き換える前の値を、ファイルから消す）----
$jro = New-Object -ComObject JRO.JetEngine
$jro.CompactDatabase(
	('Provider=Microsoft.Jet.OLEDB.4.0;Data Source=' + $work + ';Jet OLEDB:Database Password="' + $pw + '";'),
	('Provider=Microsoft.Jet.OLEDB.4.0;Data Source=' + $Out + ';Jet OLEDB:Engine Type=5;Jet OLEDB:Database Password="' + $pw + '";'))
[void][Runtime.InteropServices.Marshal]::ReleaseComObject($jro)
Remove-Item -LiteralPath $work -Confirm:$false

# ---- 元の値が残っていないかを調べる（値そのものは表示しない）----
# 1. できたファイルの中身を、バイトの並びとして探す（表に入っていない領域も含めて調べるため）
$latin = [Text.Encoding]::GetEncoding(28591)
$all = $latin.GetString([IO.File]::ReadAllBytes($Out))
$leftValues = @()
foreach ($o in $originals.Keys)
{
	$hit = $all.Contains($latin.GetString([Text.Encoding]::Unicode.GetBytes($o)))
	if (($hit -eq $false) -and ($o -match '^[\x20-\x7E]+$'))
	{
		# 英数字だけの値は、1 文字 1 バイトで入っていることがある
		$hit = $all.Contains($o)
	}
	if ($hit -eq $true) { $leftValues += $o }
}

# 2. 見つかった値が、どの列に入っているかを調べる。
#    学校・学会・医師会・診療科などのマスターの名称と同じ値（「○○大学」など）は、個人の情報ではないので、残っていてよい
$publicCols = @(
	't_gakko.*', 't_gakkai.*', 't_ishikai.*', 't_shinryoka.*', 't_ifax.*', 't_kumicd.*', 't_bank_code.*', 't_nitikbn.*',
	't_kaisetsushutai.*', 't_shisetsugyomu.*', 't_zentodoufuken.*', 'enumKbn.*',
	't_kaihi.Kaihi_Name', 't_kaihi.Kaihi_ShortName', 't_kaihi.Kaihi_Biko',
	't_bank.BNK_Name', 't_bank.BNK_NameShiten', 't_bank.BNK_NameFurigana', 't_bank.BNK_NameFuriganaShiten',
	't_kaiin.Kaiin_ShusshinKo', 't_kaiin.Kaiin_ShusshinIn', 't_mamis_log_detail.MLD_ItemName'
)
$bad = 0
$publicSame = 0
$report = @{}
if ($leftValues.Count -gt 0)
{
	$cn = New-Object System.Data.OleDb.OleDbConnection ('Provider=Microsoft.Jet.OLEDB.4.0;Data Source=' + $Out + ';Jet OLEDB:Database Password="' + $pw + '";Mode=Read;')
	$cn.Open()
	$textCols = @()
	foreach ($row in $cn.GetSchema('Tables').Rows)
	{
		if ($row.TABLE_TYPE -ne 'TABLE') { continue }
		$tn = [string]$row.TABLE_NAME
		$one = Read-Table ('SELECT TOP 1 * FROM [' + $tn + ']')
		foreach ($col in $one.Columns)
		{
			if ($col.DataType -eq [string]) { $textCols += ,@($tn, $col.ColumnName) }
		}
	}
	foreach ($v in $leftValues)
	{
		$found = @()
		foreach ($tc in $textCols)
		{
			$cmd = $cn.CreateCommand()
			$cmd.CommandText = 'SELECT COUNT(*) FROM [' + $tc[0] + '] WHERE INSTR(1, [' + $tc[1] + '] & '''', ?, 0) > 0'
			[void]$cmd.Parameters.AddWithValue('@v', $v)
			$n = [int]$cmd.ExecuteScalar()
			$cmd.Dispose()
			if ($n -gt 0) { $found += ($tc[0] + '.' + $tc[1]) }
		}
		$private = @($found | Where-Object { ($publicCols -notcontains $_) -and ($publicCols -notcontains (($_ -split '\.')[0] + '.*')) })
		if (($found.Count -gt 0) -and ($private.Count -eq 0))
		{
			$publicSame++
		}
		else
		{
			$bad++
			$where = '表の中には無い（ファイルの空き領域など）'
			if ($private.Count -gt 0) { $where = ($private -join '、') }
			$key = $originals[$v] + ' の値（' + $v.Length + ' 文字）→ ' + $where
			$report[$key] = 1 + [int]$report[$key]
		}
	}
	$cn.Close()
}

Write-Output ('調べた元の値: ' + $originals.Count + ' 件、残っていた値: ' + $bad + ' 件')
Write-Output ('  マスターの名称と同じ値（残ってよい）: ' + $publicSame + ' 件、ありふれた語だけで変わらなかった値: ' + $script:unchanged + ' 件')
Write-Output ('作ったファイル: ' + $Out + '（' + (Get-Item -LiteralPath $Out).Length + ' バイト）')
if ($bad -gt 0)
{
	foreach ($k in $report.Keys) { Write-Output ('  残っていた値: ' + $k + ' ' + $report[$k] + ' 件') }
	Write-Output '元の値が残っています。このファイルは使わないでください。'
	exit 1
}
exit 0
