# hold.ps1 <フォルダー>   フォルダーの *-locked.xlsx を、読み取りだけ共有で開いたままにする。stop ができたら閉じる
param([string]$Dir)
$fs=@(Get-ChildItem $Dir -Filter *-locked.xlsx | %{ [IO.File]::Open($_.FullName,'Open','ReadWrite','Read') })
Set-Content "$Dir\holding" $PID
for($i=0;$i -lt 900 -and -not (Test-Path "$Dir\stop");$i++){Start-Sleep 1}
$fs|%{$_.Dispose()}
Set-Content "$Dir\released" $PID
