$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$p="$r\Pages\LibraryPage.xaml"
$lines=Get-Content $p

Write-Host '[Rev102] label manager block' -ForegroundColor Cyan
$start=-1
for($i=0;$i -lt $lines.Count;$i++){
    if($lines[$i] -match 'LabelPanel'){ $start=$i; break }
}
if($start -lt 0){ Write-Host '  LabelPanel not found' -ForegroundColor Red; exit 1 }

for($i=$start;$i -lt [Math]::Min($start+30,$lines.Count);$i++){
    $n=$i+1
    Write-Host ("{0,4}: {1}" -f $n,$lines[$i])
    if($lines[$i] -match 'LabelRows'){ break }
}