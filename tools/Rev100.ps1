$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$p="$r\Pages\LibraryPage.xaml"
$x=Get-Content $p -Raw

Write-Host '[Rev100-1] label manager region' -ForegroundColor Cyan
$i=$x.IndexOf('New label name')
if($i -lt 0){ $i=$x.IndexOf('NewLabelEntry') }
if($i -lt 0){
    Write-Host '  neither found' -ForegroundColor Red
} else {
    $from=[Math]::Max(0,$i-700)
    Write-Host $x.Substring($from,[Math]::Min(1600,$x.Length-$from))
}

Write-Host ''
Write-Host '[Rev100-2] markers' -ForegroundColor Cyan
foreach($k in 'OnAddLabelClicked','OnAddLabelTapped','NewLabelEntry','LabelOverlay','MaximumHeightRequest="520"','MaximumHeightRequest="640"','FoodsToggle','LogCookedToggle'){
    Write-Host ("  {0,-32} {1}" -f $k,($x -match [regex]::Escape($k)))
}

Write-Host ''
Write-Host '[Rev100-3] code-behind handlers' -ForegroundColor Cyan
$c=Get-Content "$r\Pages\LibraryPage.xaml.cs" -Raw
foreach($k in 'OnAddLabelClicked','OnAddLabelTapped','FoodsToggle.SetLabels','LogCookedToggle.SetLabels','OverlaySweep'){
    Write-Host ("  {0,-32} {1}" -f $k,($c -match [regex]::Escape($k)))
}