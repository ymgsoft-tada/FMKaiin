# Excel のファイル（.xlsx・.xls）を、裏の Excel で読み取り専用で開き、紙の形（印刷範囲・ページ数・倍率）を記録して、PDF にする。
#
# 使い方（必ず QaHidden.exe から。見えるデスクトップでは、Excel を起動せずに止まる）:
#   <UITEST_WORK>/_driver/QaHidden.exe --limit excel 1 powershell -NoProfile -ExecutionPolicy Bypass -File xlsx-pages.ps1 -OutDir <出す先> [-TimeoutSec 120] <ファイル> [<ファイル> …]
#
# 出すもの（<出す先> に）:
#   pages.log   1 つのファイルごとに「##### 名前」の行と、シートごとの 1 行（印刷範囲・ページ数・使用範囲・縦横・拡大・横と縦に合わせる数・用紙）
#   <名前>.pdf  印刷したときの形（ExportAsFixedFormat）。絵にするのは別の道具（PyMuPDF など）で行う
#
# Excel の閉じ方（D-22。利用者の Excel には触らない）:
#   - 起動するのは、この処理のための別の Excel（New-Object -ComObject は、いつも新しいプロセスを起こす）。プロセスの番号を控える
#   - Excel の窓が利用者のデスクトップにあったら、何も開かずに終わらせて、終了コード 3 で止まる
#   - 知らせの窓は出さない（DisplayAlerts = false）。開くのは読み取り専用で、保存しない
#   - 終わったら Quit し、プロセスが消えるのを待つ。残っていたら、控えた番号の Excel だけを止める
#   - 途中で Excel が返事をしなくなっても進むように、見張りが <TimeoutSec> 秒の後に、控えた番号の Excel を止める
# 終了コード: 0 = できた、1 = 開けないファイルがあった、2 = 使い方の誤り・見えるデスクトップ、3 = Excel が利用者のデスクトップに出た、4 = 時間切れで Excel を止めた
[CmdletBinding(PositionalBinding = $false)]
param(
	[Parameter(Mandatory = $true)][string]$OutDir,
	[int]$TimeoutSec = 120,
	[Parameter(Mandatory = $true, ValueFromRemainingArguments = $true)][string[]]$Files
)

$ErrorActionPreference = 'Stop'

Add-Type -TypeDefinition @'
using System;
using System.Runtime.InteropServices;
using System.Text;
public static class QaXlDesk
{
	[DllImport("user32.dll")] static extern IntPtr GetThreadDesktop(int threadId);
	[DllImport("kernel32.dll")] static extern int GetCurrentThreadId();
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern bool GetUserObjectInformationW(IntPtr h, int index, StringBuilder info, int length, out int needed);
	[DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern IntPtr OpenDesktopW(string name, int flags, bool inherit, int access);
	[DllImport("user32.dll")] static extern bool CloseDesktop(IntPtr h);
	delegate bool EnumProc(IntPtr hwnd, IntPtr lParam);
	[DllImport("user32.dll")] static extern bool EnumDesktopWindows(IntPtr desk, EnumProc proc, IntPtr lParam);
	[DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hwnd, out int pid);

	// この処理が動いているデスクトップの名前
	public static string MyDesktop()
	{
		StringBuilder sb = new StringBuilder(256);
		int needed;
		GetUserObjectInformationW(GetThreadDesktop(GetCurrentThreadId()), 2, sb, sb.Capacity * 2, out needed);
		return sb.ToString();
	}

	// 利用者のデスクトップ（Default）にある、そのプロセスの窓の数。開けないときは -1
	public static int WindowsOnDefault(int pid)
	{
		IntPtr desk = OpenDesktopW("Default", 0, false, 0x0041);	// DESKTOP_READOBJECTS | DESKTOP_ENUMERATE
		if (desk == IntPtr.Zero) { return -1; }
		int count = 0;
		EnumDesktopWindows(desk, delegate(IntPtr hwnd, IntPtr l)
		{
			int p;
			GetWindowThreadProcessId(hwnd, out p);
			if (p == pid) { count++; }
			return true;
		}, IntPtr.Zero);
		CloseDesktop(desk);
		return count;
	}
}
'@

$desk = [QaXlDesk]::MyDesktop()
if ($desk -eq 'Default' -or $desk -eq '')
{
	[Console]::Error.WriteLine("見えるデスクトップ（$desk）では Excel を起動しません。QaHidden.exe から動かしてください。")
	exit 2
}

$OutDir = [IO.Path]::GetFullPath($OutDir)
[void][IO.Directory]::CreateDirectory($OutDir)
$log = Join-Path $OutDir 'pages.log'
$utf8 = New-Object Text.UTF8Encoding($false)
function Add-Log([string]$line) { [IO.File]::AppendAllText($log, $line + "`n", $utf8); Write-Output $line }

$xl = $null
$xlPid = 0
$watch = $null
$exit = 0
try
{
	$xl = New-Object -ComObject Excel.Application
	[void][QaXlDesk]::GetWindowThreadProcessId([IntPtr]$xl.Hwnd, [ref]$xlPid)
	if ($xlPid -eq 0) { throw 'Excel のプロセスの番号が分かりません' }

	# 見張り: 時間が過ぎたら、この Excel だけを止める（返事をしない Excel で、処理が進まなくなるのを防ぐ）
	$cmd = "Start-Sleep -Seconds $TimeoutSec; Get-Process -Id $xlPid -ErrorAction SilentlyContinue | Where-Object { `$_.ProcessName -eq 'EXCEL' } | Stop-Process -Force"
	$watch = Start-Process -FilePath powershell.exe -ArgumentList @('-NoProfile', '-Command', $cmd) -NoNewWindow -PassThru

	$xl.Visible = $false
	$xl.DisplayAlerts = $false
	$xl.ScreenUpdating = $false
	$xl.EnableEvents = $false
	$xl.AskToUpdateLinks = $false

	$onDefault = [QaXlDesk]::WindowsOnDefault($xlPid)
	Add-Log ("Excel のプロセス $xlPid 、この処理のデスクトップ $desk 、利用者のデスクトップにある Excel の窓 $onDefault")
	if ($onDefault -ne 0)
	{
		$exit = 3
		throw 'Excel の窓が利用者のデスクトップにある（か、調べられない）ので、何も開かずに終わります'
	}

	foreach ($f in $Files)
	{
		$wb = $null
		try
		{
			$path = (Resolve-Path -LiteralPath $f).ProviderPath
			$name = [IO.Path]::GetFileName($path)
			Add-Log ("##### " + $name)
			# Open(FileName, UpdateLinks=0, ReadOnly=true)
			$wb = $xl.Workbooks.Open($path, 0, $true)
			foreach ($ws in $wb.Worksheets)
			{
				if ([int]$ws.Visible -ne -1) { Add-Log ("シート " + $ws.Name + " 非表示"); continue }
				$ps = $ws.PageSetup
				Add-Log ("シート " + $ws.Name + " 印刷範囲 " + [string]$ps.PrintArea + " ページ数 " + $ps.Pages.Count +
					" 使用範囲 " + $ws.UsedRange.Address($false, $false) + " 縦横 " + [int]$ps.Orientation + " 拡大 " + [string]$ps.Zoom +
					" 横に合わせる " + [string]$ps.FitToPagesWide + " 縦に合わせる " + [string]$ps.FitToPagesTall + " 用紙 " + [int]$ps.PaperSize)
			}
			# xlTypePDF = 0
			$wb.ExportAsFixedFormat(0, (Join-Path $OutDir ([IO.Path]::GetFileNameWithoutExtension($name) + '.pdf')))
		}
		catch
		{
			Add-Log ("開けないか、出せません: " + $_.Exception.Message + "（" + $_.InvocationInfo.Line.Trim() + "）")
			if ($exit -eq 0) { $exit = 1 }
			# Excel が止められた後は、残りのファイルを開こうとしない
			if ($null -eq (Get-Process -Id $xlPid -ErrorAction SilentlyContinue)) { Add-Log 'Excel が終わっているので、残りのファイルは開きません'; break }
		}
		finally
		{
			# Excel の中の物を指す変数を空にする（残っていると、Quit しても Excel が終わらない）
			$ps = $null
			$ws = $null
			if ($null -ne $wb) { try { $wb.Close($false) } catch { } ; [void][Runtime.InteropServices.Marshal]::ReleaseComObject($wb) }
			$wb = $null
		}
	}
}
catch
{
	Add-Log ("止まりました: " + $_.Exception.Message)
	if ($exit -eq 0) { $exit = 1 }
}
finally
{
	if ($null -ne $xl) { try { $xl.Quit() } catch { } ; [void][Runtime.InteropServices.Marshal]::ReleaseComObject($xl) }
	$xl = $null
	[GC]::Collect()
	[GC]::WaitForPendingFinalizers()
	[GC]::Collect()
	if ($xlPid -ne 0)
	{
		$p = Get-Process -Id $xlPid -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq 'EXCEL' }
		if ($null -ne $p)
		{
			if ($p.WaitForExit(10000) -eq $false)
			{
				Stop-Process -Id $xlPid -Force -ErrorAction SilentlyContinue
				[void]$p.WaitForExit(10000)
				Add-Log ("Excel が自分で終わらなかったので、プロセス $xlPid を止めました")
			}
		}
		$left = Get-Process -Id $xlPid -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq 'EXCEL' }
		Add-Log ("Excel のプロセス $xlPid は " + $(if ($null -eq $left) { '終わっています' } else { '残っています' }))
	}
	if ($null -ne $watch)
	{
		if ($watch.HasExited -eq $true -and $exit -ne 0) { $exit = 4; Add-Log '時間切れで、見張りが Excel を止めました' }
		if ($watch.HasExited -eq $false) { Stop-Process -Id $watch.Id -Force -ErrorAction SilentlyContinue }
	}
}
exit $exit
