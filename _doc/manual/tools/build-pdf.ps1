# manual.html を PDF に変換する（Microsoft Edge のヘッドレス印刷）。
#
# 使い方:
#   powershell -ExecutionPolicy Bypass -File _doc\manual\tools\build-pdf.ps1
#   powershell -ExecutionPolicy Bypass -File _doc\manual\tools\build-pdf.ps1 -OutFile <出力する PDF のパス>
#
# 変換の前に、内容がページからはみ出していないかを調べる。はみ出したページがあれば、PDF は作るが、警告を出して終了コード 1 で終わる。
# 使っている Edge のユーザー設定には触れない（一時フォルダーのプロファイルで起動して、終わったら消す）。
param(
	[string]$OutFile = ''
)

$ErrorActionPreference = 'Stop'

$manualDir = Split-Path -Parent $PSScriptRoot
$html = Join-Path $manualDir 'manual.html'
if ($OutFile -eq '') { $OutFile = Join-Path $manualDir 'out\会員管理システム マニュアル（見本）.pdf' }
$OutFile = [System.IO.Path]::GetFullPath($OutFile)
[void][System.IO.Directory]::CreateDirectory((Split-Path -Parent $OutFile))

$edge = 'C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe'
if ((Test-Path $edge) -eq $false) { $edge = 'C:\Program Files\Microsoft\Edge\Application\msedge.exe' }
if ((Test-Path $edge) -eq $false) { throw 'Microsoft Edge が見つかりません。' }

$url = ([System.Uri]$html).AbsoluteUri
$userDir = Join-Path ([System.IO.Path]::GetTempPath()) ('fmkaiin-manual-' + [System.Guid]::NewGuid().ToString('N'))
$common = @('--headless', '--disable-gpu', '--no-first-run', "--user-data-dir=`"$userDir`"")

try {
	# 1. はみ出しの検査（表示した結果の HTML を取り出して、data-overflow の付いたページを探す）
	$domFile = Join-Path $userDir 'dom.html'
	[void][System.IO.Directory]::CreateDirectory($userDir)
	$p = Start-Process -FilePath $edge -ArgumentList ($common + @('--virtual-time-budget=5000', '--dump-dom', "`"$url`"")) -RedirectStandardOutput $domFile -NoNewWindow -Wait -PassThru
	$dom = [System.IO.File]::ReadAllText($domFile, [System.Text.Encoding]::UTF8)
	$pages = [regex]::Matches($dom, '<section class="page[^>]*>')
	$over = @()
	for ($i = 0; $i -lt $pages.Count; $i++) {
		if ($pages[$i].Value -match 'data-overflow') { $over += ($i + 1) }
	}
	"ページ数（表紙と目次を含む）: $($pages.Count)"

	# 2. PDF への変換
	if (Test-Path $OutFile) { Remove-Item $OutFile -Force -Confirm:$false }
	$p = Start-Process -FilePath $edge -ArgumentList ($common + @('--virtual-time-budget=5000', '--no-pdf-header-footer', "--print-to-pdf=`"$OutFile`"", "`"$url`"")) -NoNewWindow -Wait -PassThru
	if ((Test-Path $OutFile) -eq $false) { throw "PDF ができませんでした（Edge の終了コード $($p.ExitCode)）。" }
	"PDF: $OutFile （$([math]::Round((Get-Item $OutFile).Length / 1KB)) KB）"

	if ($over.Count -gt 0) {
		Write-Warning ("内容がはみ出しているページがあります（先頭から数えて " + ($over -join '、') + " 枚目）。manual.html をブラウザーで開くと、赤い枠で示されます。")
		exit 1
	}
}
finally {
	if (Test-Path $userDir) { Remove-Item $userDir -Recurse -Force -Confirm:$false -ErrorAction SilentlyContinue }
}
