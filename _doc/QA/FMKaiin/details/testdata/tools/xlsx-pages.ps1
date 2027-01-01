# 本体は、共通の検査の道具（qa-common スキルの tools/core/xlsx-pages.ps1）。ここは、それを呼ぶだけ。使い方は、本体の先頭の説明
# 引数（-OutDir など）は、そのまま本体へ渡す
$root = if ($env:QA_COMMON_TOOLS) { $env:QA_COMMON_TOOLS } else { Join-Path $env:USERPROFILE '.claude\skills\qa-common\tools' }
$real = Join-Path $root 'core\xlsx-pages.ps1'
if ((Test-Path -LiteralPath $real) -eq $false)
{
	[Console]::Error.WriteLine("共通の検査の道具がありません: $real")
	exit 2
}
& $real @args
exit $LASTEXITCODE
