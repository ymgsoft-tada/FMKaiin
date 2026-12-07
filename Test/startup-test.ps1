# 起動まわりの動作検証（A-04、A-05、J-01、J-02、J-03a～c、J-06）。FMKaiin.exe を直接起動して、プロセスと画面を外から観察する。
#
# 使い方（32 ビット版の PowerShell。Jet OLEDB を使うため）:
#   C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe -NoProfile -ExecutionPolicy Bypass -File Test\startup-test.ps1 -Case J-02
#   -Case を省くと、すべてのケースを順に行う
#
# 行うこと（ケースごと）:
#   1. FMKaiin/bin/Debug を、作業フォルダー <作業フォルダー>/<ケース> へ複製する（Data.db・backup・ログは除く）
#   2. ケースに合わせて Data.db を用意する（テンプレート DB か、架空データ。実データは使わない）
#   3. FMKaiin.exe を直接起動し、プロセスの数・画面のタイトル・画像を記録する。メッセージは右上の ×（WM_CLOSE）で閉じる
#   4. 最後に、作業フォルダーから起動したプロセスだけを止める
#   結果は <作業フォルダー>/<ケース>/result（result.log と画像）
#
# 前提:
#   先に FMKaiin を Debug でビルドしてあること。FMKaiin.exe を実行していないこと（二重起動の判定に掛かるため）
#   作業フォルダーは、既定で %TEMP%\FMKaiinStartupTest。リポジトリと bin の外であること

param(
	[string]$Case = '',
	[string]$Work = (Join-Path $env:TEMP 'FMKaiinStartupTest')
)

$ErrorActionPreference = 'Stop'

$Here = Split-Path -Parent $MyInvocation.MyCommand.Path
$Root = Split-Path -Parent $Here
$Src = Join-Path $Root 'FMKaiin\bin\Debug'
$Demo = Join-Path $Root '_doc\manual\tools\make-demo-db.ps1'
$Ps32 = 'C:\Windows\SysWOW64\WindowsPowerShell\v1.0\powershell.exe'
$Password = 'ymg884'
$AllCases = @('J-06', 'A-05', 'A-04', 'J-01', 'J-02', 'J-03a', 'J-03b', 'J-03c')

if ([IntPtr]::Size -ne 4) {
	Write-Output '32 ビット版の PowerShell で実行してください（Jet OLEDB を使うため）。'
	exit 2
}
$fullWork = [IO.Path]::GetFullPath($Work)
if ($fullWork.StartsWith([IO.Path]::GetFullPath($Root), [StringComparison]::OrdinalIgnoreCase) -or $fullWork -match '\\bin(\\|$)') {
	Write-Output "作業フォルダーは、リポジトリと bin の外を指定してください: $fullWork"
	exit 2
}
if (@(Get-Process -Name FMKaiin -ErrorAction SilentlyContinue).Count -gt 0) {
	Write-Output 'FMKaiin.exe を実行中です。終了してからやり直してください。'
	exit 2
}

Add-Type -ReferencedAssemblies System.Drawing -TypeDefinition @'
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Text;

public static class StartupWin
{
	public class Win { public IntPtr H; public int Pid; public string Title; }
	delegate bool EnumProc(IntPtr h, IntPtr l);
	[DllImport("user32.dll")] static extern bool EnumWindows(EnumProc p, IntPtr l);
	[DllImport("user32.dll")] static extern bool IsWindowVisible(IntPtr h);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetWindowText(IntPtr h, StringBuilder s, int n);
	[DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
	[DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
	[DllImport("user32.dll")] static extern bool PostMessage(IntPtr h, uint m, IntPtr w, IntPtr l);
	[DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
	[DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint f);
	struct RECT { public int L, T, R, B; }

	/// 指定したプロセスの、表示されているトップ レベルの画面
	public static List<Win> List(int[] pids)
	{
		var set = new HashSet<int>(pids);
		var list = new List<Win>();
		EnumWindows(delegate (IntPtr h, IntPtr l)
		{
			uint pid;
			GetWindowThreadProcessId(h, out pid);
			if (set.Contains((int)pid) && IsWindowVisible(h))
			{
				var sb = new StringBuilder(512);
				GetWindowText(h, sb, sb.Capacity);
				list.Add(new Win { H = h, Pid = (int)pid, Title = sb.ToString() });
			}
			return true;
		}, IntPtr.Zero);
		return list;
	}

	public static int ForegroundPid()
	{
		uint pid;
		GetWindowThreadProcessId(GetForegroundWindow(), out pid);
		return (int)pid;
	}

	/// 右上の × と同じ
	public static void Close(IntPtr h) { PostMessage(h, 0x0010, IntPtr.Zero, IntPtr.Zero); }

	public static void Save(IntPtr h, string path)
	{
		RECT r;
		if (GetWindowRect(h, out r) == false || r.R <= r.L || r.B <= r.T) return;
		using (var bmp = new Bitmap(r.R - r.L, r.B - r.T))
		{
			using (var g = Graphics.FromImage(bmp))
			{
				IntPtr hdc = g.GetHdc();
				PrintWindow(h, hdc, 2);
				g.ReleaseHdc(hdc);
			}
			bmp.Save(path, ImageFormat.Png);
		}
	}
}
'@

#region 共通

$script:Ng = 0
$script:Log = $null
$script:Dir = $null

function Write-Log([string]$line) {
	# Write-Output にすると、関数の戻り値に混ざる
	Write-Host $line
	if ($script:Log -ne $null) { Add-Content -Path $script:Log -Value $line -Encoding UTF8 }
}

function Check([string]$name, $expected, $actual) {
	if ("$expected" -eq "$actual") {
		Write-Log "ok   $name  [$actual]"
	} else {
		$script:Ng++
		Write-Log "NG   $name  期待: $expected / 実際: $actual"
	}
}

function Info([string]$text) { Write-Log "info $text" }

function Connect([string]$db, [switch]$Exclusive) {
	$mode = 'Share Deny None'
	if ($Exclusive) { $mode = 'Share Exclusive' }
	$c = New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$db;Jet OLEDB:Database Password=$Password;Mode=$mode")
	$c.Open()
	return $c
}

function Sql([string]$db, [string]$q) {
	$c = Connect $db
	try {
		$cmd = $c.CreateCommand()
		$cmd.CommandText = $q
		if ($q -match '^\s*SELECT') { return $cmd.ExecuteScalar() }
		return $cmd.ExecuteNonQuery()
	} finally {
		$c.Close()
	}
}

# 列があるか（SELECT できるか）
function Has-Column([string]$db, [string]$table, [string]$column) {
	try {
		[void](Sql $db "SELECT COUNT($column) FROM $table")
		return $true
	} catch {
		return $false
	}
}

# 作業フォルダーへ複製し、Data.db を用意する（none: 置かない、template: テンプレート、demo: 架空データ）
function New-Work([string]$name, [string]$db) {
	$dir = Join-Path $fullWork $name
	if (Test-Path $dir) { Remove-Item -Recurse -Force $dir }
	New-Item -ItemType Directory -Force $dir | Out-Null
	robocopy $Src $dir /E /XF Data.db Data.ldb xData.db err.log '*.pdb' '*.xml' /XD backup /NFL /NDL /NJH /NJS | Out-Null
	if ($LASTEXITCODE -ge 8) { throw "作業フォルダーへの複製に失敗しました: $dir" }
	$global:LASTEXITCODE = 0

	$script:Dir = $dir
	New-Item -ItemType Directory -Force (Join-Path $dir 'result') | Out-Null
	$script:Log = Join-Path $dir 'result\result.log'
	Set-Content -Path $script:Log -Value "# $name" -Encoding UTF8

	$dbPath = Join-Path $dir 'Data.db'
	if ($db -eq 'template' -or $db -eq 'demo') {
		Copy-Item (Join-Path $dir 'system\Data.mdb') $dbPath
	}
	if ($db -eq 'demo') {
		& $Ps32 -NoProfile -ExecutionPolicy Bypass -File $Demo -DbPath $dbPath > (Join-Path $dir 'db.log') 2>&1
		if ($LASTEXITCODE -ne 0) { throw "架空データの投入に失敗しました（$dir\db.log）" }
	}
	return $dbPath
}

# 作業フォルダーから起動した FMKaiin.exe
function Get-AppProcs {
	$dir = $script:Dir
	return @(Get-Process -Name FMKaiin -ErrorAction SilentlyContinue | Where-Object {
		$p = $null
		try { $p = $_.Path } catch { }
		$p -ne $null -and $p.StartsWith($dir, [StringComparison]::OrdinalIgnoreCase)
	})
}

function Start-App {
	$p = Start-Process -FilePath (Join-Path $script:Dir 'FMKaiin.exe') -WorkingDirectory $script:Dir -PassThru
	Info "起動 pid=$($p.Id)"
	return $p
}

function Stop-App {
	foreach ($p in (Get-AppProcs)) {
		Info "止める pid=$($p.Id)"
		Stop-Process -Id $p.Id -Force -ErrorAction SilentlyContinue
	}
	Start-Sleep -Milliseconds 500
}

function Is-Login([string]$title) { return $title -like '*＜ログイン＞' }

# ログイン画面が出るまで待つ。出なければ $null
function Wait-Login([int]$seconds = 60) {
	$end = (Get-Date).AddSeconds($seconds)
	while ((Get-Date) -lt $end) {
		$procs = Get-AppProcs
		if ($procs.Count -gt 0) {
			foreach ($w in [StartupWin]::List(@($procs | ForEach-Object { $_.Id }))) {
				if (Is-Login $w.Title) { return $w }
			}
		}
		Start-Sleep -Milliseconds 300
	}
	return $null
}

# ログイン画面の準備（入力できるようになる）は外から見えないので、出てから少し待つ
function Wait-LoginReady([int]$seconds = 60) {
	$w = Wait-Login $seconds
	if ($w -ne $null) { Start-Sleep -Seconds 3 }
	return $w
}

# 全プロセスが終わるまで待つ
function Wait-Exit([int]$seconds = 30) {
	$end = (Get-Date).AddSeconds($seconds)
	while ((Get-Date) -lt $end) {
		if ((Get-AppProcs).Count -eq 0) { return $true }
		Start-Sleep -Milliseconds 300
	}
	return $false
}

# $seconds 秒のあいだ観察する。ログイン画面以外の画面（メッセージ）は、画像を撮ってから右上の × で閉じる（$maxClose 回まで）。
# 全プロセスが終わって 3 秒たったら、早めに切り上げる
function Watch-App([int]$seconds, [int]$maxClose = 5) {
	$pids = @{}
	$dialogs = New-Object System.Collections.ArrayList
	$handled = @{}
	$logins = 0
	$loginSeen = @{}
	$gone = $null
	$end = (Get-Date).AddSeconds($seconds)
	while ((Get-Date) -lt $end) {
		$procs = Get-AppProcs
		foreach ($p in $procs) {
			if ($pids.ContainsKey($p.Id) -eq $false) {
				$pids[$p.Id] = $true
				Info "プロセス pid=$($p.Id)"
			}
		}
		if ($procs.Count -eq 0) {
			if ($gone -eq $null) { $gone = Get-Date }
			if (((Get-Date) - $gone).TotalSeconds -ge 3) { break }
		} else {
			$gone = $null
			foreach ($w in [StartupWin]::List(@($procs | ForEach-Object { $_.Id }))) {
				$key = "$($w.H)"
				if (Is-Login $w.Title) {
					if ($loginSeen.ContainsKey($key) -eq $false) {
						$loginSeen[$key] = $true
						$logins++
						Info "ログイン画面 pid=$($w.Pid)"
					}
					continue
				}
				if ($handled.ContainsKey($key)) { continue }
				$handled[$key] = $true
				Start-Sleep -Milliseconds 800
				$png = "dialog-$($dialogs.Count + 1).png"
				try { [StartupWin]::Save($w.H, (Join-Path $script:Dir "result\$png")) } catch { }
				[void]$dialogs.Add($w.Title)
				Info "画面 「$($w.Title)」 pid=$($w.Pid)（$png）"
				if ($dialogs.Count -le $maxClose) {
					[StartupWin]::Close($w.H)
				}
			}
		}
		Start-Sleep -Milliseconds 300
	}
	return [pscustomobject]@{ Pids = $pids.Count; Dialogs = $dialogs.Count; Logins = $logins; Alive = (Get-AppProcs).Count }
}

#endregion

#region ケース

# J-06 テンプレート DB に会員・医療機関が無く、版がアプリと同じで、最新の列がある
function Case-J06 {
	$db = New-Work 'J-06' 'template'
	$appVer = (Select-String -Path (Join-Path $Root 'FMKaiin\AppConst.cs') -Pattern 'AppDBVersion\s*=\s*"([^"]+)"').Matches[0].Groups[1].Value
	Check 'テンプレートの版 = AppConst.AppDBVersion' $appVer (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	Check '基本情報 1 行' 1 (Sql $db 'SELECT COUNT(*) FROM t_basic')
	Check '会員 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
	Check '会員の会費 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_kaiin_kaihi')
	Check '医療機関 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_iryokikan')
	Check '引落 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_hikiotoshi')
	Check 'MAMIS の記録 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_mamis_log')
	Check '0.2.0 の列 t_basic.BAS_MamisOffItems' $true (Has-Column $db 't_basic' 'BAS_MamisOffItems')
	Check '0.3.0 の列 t_kaiin_kaihi.KaihiAtenaPrtNo' $true (Has-Column $db 't_kaiin_kaihi' 'KaihiAtenaPrtNo')
	Info "担当者 $(Sql $db 'SELECT COUNT(*) FROM t_tantosha') 人、会費 $(Sql $db 'SELECT COUNT(*) FROM t_kaihi') 件、銀行コード $(Sql $db 'SELECT COUNT(*) FROM t_bank_code') 件"
}

# A-05 Data.db が無いと、system/Data.mdb からコピーされる
function Case-A05 {
	$db = New-Work 'A-05' 'none'
	Check '起動前 Data.db なし' $false (Test-Path $db)
	[void](Start-App)
	$w = Wait-LoginReady
	Check 'ログイン画面が出る' $true ($w -ne $null)
	if ($w -ne $null) { [StartupWin]::Save($w.H, (Join-Path $script:Dir 'result\login.png')) }
	Check '起動後 Data.db あり' $true (Test-Path $db)
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	Check 'ログイン画面を閉じると終了する' $true (Wait-Exit)
	Stop-App
	if (Test-Path $db) {
		Check 'コピーした DB の会員 0 件' 0 (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
		Check 'コピーした DB の版' (Sql (Join-Path $script:Dir 'system\Data.mdb') 'SELECT BAS_DBVersion FROM t_basic') (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	}
}

# A-04 起動中にもう 1 つ起動すると、2 つ目は終了し、1 つ目が残って前面に出る
function Case-A04 {
	[void](New-Work 'A-04' 'demo')
	$p1 = Start-App
	$w = Wait-LoginReady
	Check '1 つ目のログイン画面が出る' $true ($w -ne $null)
	$p2 = Start-App
	$exited = $p2.WaitForExit(15000)
	Check '2 つ目は 15 秒以内に終了する' $true $exited
	Start-Sleep -Seconds 1
	$alive = @(Get-AppProcs | ForEach-Object { $_.Id })
	Check '残っているのは 1 つ目だけ' "$($p1.Id)" ($alive -join ',')
	Check '前面の画面は 1 つ目' $p1.Id ([StartupWin]::ForegroundPid())
	$wins = [StartupWin]::List(@($p1.Id))
	Check '1 つ目の画面はログイン画面だけ' 1 @($wins | Where-Object { Is-Login $_.Title }).Count
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	[void](Wait-Exit)
	Stop-App
}

# J-01 古い版（0.1.0）の DB で起動すると、バージョンアップされ、更新前のバックアップができる。2 回目の起動では何も起きない
function Case-J01 {
	$db = New-Work 'J-01' 'demo'
	# 0.1.0 の DB を作る: 0.2.0・0.3.0 で足した列を消し、版を 0.1.0 にする
	[void](Sql $db 'ALTER TABLE t_basic DROP COLUMN BAS_MamisOffItems')
	[void](Sql $db 'ALTER TABLE t_kaiin_kaihi DROP COLUMN KaihiAtenaPrtNo')
	[void](Sql $db "UPDATE t_basic SET BAS_DBVersion = '0.1.0'")
	Check '準備: 版 0.1.0' '0.1.0' (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	Check '準備: BAS_MamisOffItems なし' $false (Has-Column $db 't_basic' 'BAS_MamisOffItems')
	Check '準備: KaihiAtenaPrtNo なし' $false (Has-Column $db 't_kaiin_kaihi' 'KaihiAtenaPrtNo')
	$kaiin = Sql $db 'SELECT COUNT(*) FROM t_kaiin'
	$kaihi = Sql $db 'SELECT COUNT(*) FROM t_kaiin_kaihi'

	# 1 回目
	[void](Start-App)
	$r = Watch-App 20 0
	Check '1 回目: ログイン画面が出る' 1 $r.Logins
	Check '1 回目: メッセージは出ない（更新中の画面を除く）' $true ($r.Dialogs -le 1)
	Check '1 回目: プロセスは 1 つ' 1 $r.Pids
	$w = Wait-Login 5
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	[void](Wait-Exit)
	Stop-App
	Check '1 回目の後: 版 0.3.0' '0.3.0' (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	Check '1 回目の後: BAS_MamisOffItems あり' $true (Has-Column $db 't_basic' 'BAS_MamisOffItems')
	Check '1 回目の後: KaihiAtenaPrtNo あり' $true (Has-Column $db 't_kaiin_kaihi' 'KaihiAtenaPrtNo')
	Check '1 回目の後: 会員の件数が同じ' $kaiin (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
	Check '1 回目の後: 会員の会費の件数が同じ' $kaihi (Sql $db 'SELECT COUNT(*) FROM t_kaiin_kaihi')
	$verup = @(Get-ChildItem (Join-Path $script:Dir 'backup') -Filter '*_verup*.dbz' -ErrorAction SilentlyContinue)
	Check '1 回目の後: 更新前のバックアップ（*_verup0.1.0.dbz）が 1 つ' 1 @($verup | Where-Object { $_.Name -like '*_verup0.1.0.dbz' }).Count
	Info "backup の中: $((Get-ChildItem (Join-Path $script:Dir 'backup') -ErrorAction SilentlyContinue | ForEach-Object { $_.Name }) -join ', ')"
	Check '1 回目の後: backup.tmp が残っていない' $false (Test-Path (Join-Path $script:Dir 'backup.tmp'))

	# 2 回目
	Start-Sleep -Seconds 1
	[void](Start-App)
	$r = Watch-App 10 0
	Check '2 回目: ログイン画面が出る' 1 $r.Logins
	Check '2 回目: ほかの画面は出ない' 0 $r.Dialogs
	$w = Wait-Login 5
	if ($w -ne $null) { [StartupWin]::Close($w.H) }
	[void](Wait-Exit)
	Stop-App
	Check '2 回目の後: 版 0.3.0' '0.3.0' (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	Check '2 回目の後: 更新前のバックアップは増えない' $verup.Count @(Get-ChildItem (Join-Path $script:Dir 'backup') -Filter '*_verup*.dbz' -ErrorAction SilentlyContinue).Count
}

# 起動に失敗するケースの共通の検査。基準: メッセージを 1 回だけ出して終了する。再起動を繰り返さない
function Check-Fails($r) {
	Check 'メッセージは 1 回' 1 $r.Dialogs
	Check 'プロセスは 1 つだけ（再起動しない）' 1 $r.Pids
	# 起動の準備はログイン画面の中で行う（「起動しています…」）ので、ログイン画面は 1 回出る
	Check 'ログイン画面は 1 回' 1 $r.Logins
	Check '観察の終わりに残っているプロセスは 0' 0 $r.Alive
}

# J-02 アプリより新しい版の DB
function Case-J02 {
	$db = New-Work 'J-02' 'demo'
	[void](Sql $db "UPDATE t_basic SET BAS_DBVersion = '9.9.9'")
	$kaiin = Sql $db 'SELECT COUNT(*) FROM t_kaiin'
	[void](Start-App)
	$r = Watch-App 30
	Stop-App
	Check-Fails $r
	Check 'Data.db の版は 9.9.9 のまま' '9.9.9' (Sql $db 'SELECT BAS_DBVersion FROM t_basic')
	Check 'Data.db の会員の件数が同じ' $kaiin (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
}

# J-03a Data.db が読み取り専用
function Case-J03a {
	$db = New-Work 'J-03a' 'demo'
	$kaiin = Sql $db 'SELECT COUNT(*) FROM t_kaiin'
	$hash = (Get-FileHash $db).Hash
	Set-ItemProperty $db -Name IsReadOnly -Value $true
	[void](Start-App)
	$r = Watch-App 30
	Stop-App
	Check-Fails $r
	Check 'Data.db は読み取り専用のまま' $true ((Get-Item $db).IsReadOnly)
	Check 'Data.db の中身が同じ（ハッシュ）' $hash (Get-FileHash $db).Hash
	Set-ItemProperty $db -Name IsReadOnly -Value $false
	Check 'Data.db の会員の件数が同じ' $kaiin (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
}

# J-03b ほかのプロセスが Data.db を排他で開いている
function Case-J03b {
	$db = New-Work 'J-03b' 'demo'
	$kaiin = Sql $db 'SELECT COUNT(*) FROM t_kaiin'
	$lock = Connect $db -Exclusive
	try {
		Info 'Data.db を排他で開いた'
		[void](Start-App)
		$r = Watch-App 30
		Stop-App
	} finally {
		$lock.Close()
	}
	Check-Fails $r
	Check 'Data.db の会員の件数が同じ' $kaiin (Sql $db 'SELECT COUNT(*) FROM t_kaiin')
}

# J-03c Data.db が壊れている（後ろ半分を切り捨てる）
function Case-J03c {
	$db = New-Work 'J-03c' 'demo'
	$fs = [IO.File]::Open($db, 'Open', 'ReadWrite')
	$fs.SetLength([long]($fs.Length / 2))
	$fs.Close()
	$size = (Get-Item $db).Length
	Info "壊した Data.db の大きさ $size バイト"
	[void](Start-App)
	$r = Watch-App 30
	Stop-App
	Check-Fails $r
	# 壊れたファイルは、Jet が開こうとするだけで中身の一部が書き換わる（アプリを使わずに確かめた）ので、ハッシュではなく大きさで、置き換えられていないことを見る
	Check 'Data.db を置き換えない（大きさ）' $size (Get-Item $db).Length
}

#endregion

$cases = $AllCases
if ($Case -ne '') { $cases = @($Case) }
$failed = 0
foreach ($c in $cases) {
	$script:Ng = 0
	$fn = 'Case-' + ($c -replace '-', '')
	try {
		& $fn
	} catch {
		$script:Ng++
		Write-Log "NG   例外: $($_.Exception.Message)"
		Stop-App
	}
	if ($script:Ng -eq 0) {
		Write-Log "$c : 合格"
	} else {
		Write-Log "$c : 失敗 $($script:Ng)"
		$failed++
	}
	$script:Log = $null
}
if (@(Get-Process -Name FMKaiin -ErrorAction SilentlyContinue).Count -gt 0) {
	Write-Output 'FMKaiin.exe が残っています。'
	$failed++
}
if ($failed -ne 0) { exit 1 }
exit 0
