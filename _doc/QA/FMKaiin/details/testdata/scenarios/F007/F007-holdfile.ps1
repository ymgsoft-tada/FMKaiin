# G12: hold a file open with no sharing (FileShare.None) for N seconds
param([string]$Path, [int]$Seconds = 240)
$fs = [IO.File]::Open($Path, "Open", "Read", "None")
Start-Sleep -Seconds $Seconds
$fs.Close()
