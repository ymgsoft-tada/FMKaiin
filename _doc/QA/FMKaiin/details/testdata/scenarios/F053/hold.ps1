# hold.ps1 <dir>: keep *-locked.csv in <dir> open (no write share). Release when <dir>\stop exists or after 15 min.
param([Parameter(Mandatory=$true)][string]$Dir)
if (-not (Test-Path -LiteralPath $Dir -PathType Container)) { throw "no dir: $Dir" }
$fs = @(Get-ChildItem -LiteralPath $Dir -Filter *-locked.csv | ForEach-Object { [IO.File]::Open($_.FullName, "Open", "ReadWrite", "Read") })
Set-Content -LiteralPath (Join-Path $Dir holding) "$PID $($fs.Count)"
for ($i = 0; $i -lt 900 -and -not (Test-Path -LiteralPath (Join-Path $Dir stop)); $i++) { Start-Sleep 1 }
$fs | ForEach-Object { $_.Dispose() }
Set-Content -LiteralPath (Join-Path $Dir holding) "released"
