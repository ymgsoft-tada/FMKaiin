# Excel のファイル（.xls / .xlsx）を Excel で読み取り専用で開き、中身を JSON に書き出す（G の検査用）。
#
# 使い方: powershell -NoProfile -ExecutionPolicy Bypass -File Test\xls-dump.ps1 <Excel のファイル> <出力する JSON>
#
# 書き出すもの（シートごと）:
#   name, visible, printArea, usedRange（"A1:X86" の形）
#   cells: { "A1": { "v": 値, "t": 表示の文字列, "f": 数式（数式のときだけ） } }   空のセルは書かない
#   validations: [ { "range": "K1", "type": 3, "formula1": "=…" } ]   入力規則（プルダウンは type 3）
#   hiddenRows / hiddenColumns: 使用範囲の中で非表示の行番号・列番号（1 始まり）
# 開けなかったときは、{ "error": "…" } を書いて終了コード 1 で終わる。
#
# 開いたときに計算し直す（CalculateFull）。保存はしない。
# この処理で起動した Excel だけを終わらせる（利用者が開いている Excel には触らない）。
param(
	[Parameter(Mandatory = $true)][string]$Path,
	[Parameter(Mandatory = $true)][string]$Out
)

$ErrorActionPreference = 'Stop'
$Path = (Resolve-Path -LiteralPath $Path).ProviderPath
$Out = [IO.Path]::GetFullPath($Out)

function Write-Json($obj)
{
	$json = ConvertTo-Json -InputObject $obj -Depth 8 -Compress
	[IO.File]::WriteAllText($Out, $json, (New-Object Text.UTF8Encoding($false)))
}

function Get-ColName([int]$c)
{
	$s = ''
	while ($c -gt 0)
	{
		$m = ($c - 1) % 26
		$s = [char](65 + $m) + $s
		$c = [int][math]::Floor(($c - 1) / 26)
	}
	return $s
}

# 起動した Excel のプロセスの番号を、窓から調べるための宣言
Add-Type -Namespace QaXls -Name Win -MemberDefinition '[DllImport("user32.dll")] public static extern int GetWindowThreadProcessId(IntPtr hwnd, out int pid);'

$xl = $null
$xlPid = 0
$wb = $null
$exit = 0
try
{
	$xl = New-Object -ComObject Excel.Application
	[void][QaXls.Win]::GetWindowThreadProcessId([IntPtr]$xl.Hwnd, [ref]$xlPid)
	$xl.Visible = $false
	$xl.DisplayAlerts = $false
	$xl.ScreenUpdating = $false
	$xl.EnableEvents = $false

	try
	{
		# Open(FileName, UpdateLinks=0, ReadOnly=true)
		$wb = $xl.Workbooks.Open($Path, 0, $true)
	}
	catch
	{
		throw ("開けません: " + $_.Exception.Message)
	}
	$xl.CalculateFull()

	$sheets = New-Object System.Collections.ArrayList
	foreach ($ws in $wb.Worksheets)
	{
		$used = $ws.UsedRange
		$r0 = $used.Row
		$c0 = $used.Column
		$nr = $used.Rows.Count
		$nc = $used.Columns.Count

		$cells = [ordered]@{}
		$vals = $used.Value2
		$forms = $used.Formula
		for ($i = 1; $i -le $nr; $i++)
		{
			for ($j = 1; $j -le $nc; $j++)
			{
				if ($nr -eq 1 -and $nc -eq 1) { $v = $vals; $f = $forms } else { $v = $vals[$i, $j]; $f = $forms[$i, $j] }
				if ($null -eq $v -and ([string]$f) -eq '') { continue }
				$addr = (Get-ColName ($c0 + $j - 1)) + ($r0 + $i - 1)
				$cell = [ordered]@{ v = $v; t = [string]$ws.Cells.Item($r0 + $i - 1, $c0 + $j - 1).Text }
				if (([string]$f).StartsWith('=')) { $cell.f = [string]$f }
				$cells[$addr] = $cell
			}
		}

		$vlist = New-Object System.Collections.ArrayList
		try
		{
			# xlCellTypeAllValidation = -4174。入力規則が 1 つも無いと例外になる
			$vr = $used.Worksheet.Cells.SpecialCells(-4174)
			foreach ($area in $vr.Areas)
			{
				$val = $area.Cells.Item(1, 1).Validation
				$f1 = ''
				try { $f1 = [string]$val.Formula1 } catch { }
				[void]$vlist.Add([ordered]@{ range = $area.Address($false, $false); type = [int]$val.Type; formula1 = $f1 })
			}
		}
		catch { }

		$hr = New-Object System.Collections.ArrayList
		for ($i = 0; $i -lt $nr; $i++) { if ($ws.Rows.Item($r0 + $i).Hidden -eq $true) { [void]$hr.Add($r0 + $i) } }
		$hc = New-Object System.Collections.ArrayList
		for ($j = 0; $j -lt $nc; $j++) { if ($ws.Columns.Item($c0 + $j).Hidden -eq $true) { [void]$hc.Add($c0 + $j) } }

		[void]$sheets.Add([ordered]@{
			name = [string]$ws.Name
			visible = ([int]$ws.Visible -eq -1)
			printArea = [string]$ws.PageSetup.PrintArea
			usedRange = $used.Address($false, $false)
			cells = $cells
			validations = $vlist
			hiddenRows = $hr
			hiddenColumns = $hc
		})
	}

	Write-Json ([ordered]@{ file = [IO.Path]::GetFileName($Path); sheets = $sheets })
}
catch
{
	Write-Json @{ error = $_.Exception.Message }
	$exit = 1
}
finally
{
	if ($null -ne $wb) { try { $wb.Close($false) } catch { } ; [void][Runtime.InteropServices.Marshal]::ReleaseComObject($wb) }
	if ($null -ne $xl) { try { $xl.Quit() } catch { } ; [void][Runtime.InteropServices.Marshal]::ReleaseComObject($xl) }
	[GC]::Collect()
	[GC]::WaitForPendingFinalizers()
	Start-Sleep -Milliseconds 500
	# この処理で起動した Excel が残っていたら終わらせる。止めるのは、控えた番号のプロセスだけにする
	# （「始めたときに無かった Excel を全部」で止めると、同じ時に起動された、利用者やほかの検査の Excel まで止める）
	if ($xlPid -ne 0)
	{
		Get-Process -Id $xlPid -ErrorAction SilentlyContinue | Where-Object { $_.ProcessName -eq 'EXCEL' } | Stop-Process -Force -ErrorAction SilentlyContinue
	}
}
exit $exit
