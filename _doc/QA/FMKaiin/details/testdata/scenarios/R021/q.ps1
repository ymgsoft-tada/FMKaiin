param([string]$Db,[string]$SqlFile,[string]$Out)
$cn=New-Object System.Data.OleDb.OleDbConnection("Provider=Microsoft.Jet.OLEDB.4.0;Data Source=$Db;Mode=Read;OLE DB Services=-4;Jet OLEDB:Database Password=ymg884")
$cn.Open()
$sb=New-Object Text.StringBuilder
foreach($q in [IO.File]::ReadAllLines($SqlFile)){ if($q.Trim() -eq ''){continue}
 [void]$sb.AppendLine("## $q"); $c=$cn.CreateCommand(); $c.CommandText=$q
 try{$r=$c.ExecuteReader(); while($r.Read()){ $a=@(); for($i=0;$i -lt $r.FieldCount;$i++){ $v=$r.GetValue($i); if($v -is [datetime]){$v=$v.ToString('yyyy/MM/dd')}; $a+=[string]$v }; [void]$sb.AppendLine($a -join "`t") }; $r.Close()}catch{[void]$sb.AppendLine("ERR "+$_)}
}
$cn.Close(); [IO.File]::WriteAllText($Out,$sb.ToString(),(New-Object Text.UTF8Encoding($false)))
