$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'
$bk=Get-ChildItem "$env:USERPROFILE\qcfood-backup" -Directory -Filter 'final-*' |
    Sort-Object Name -Descending | Select-Object -First 1

Write-Host "[1] fixing FlexBasis using" -ForegroundColor Cyan
$p="$r\Pages\IconGalleryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'using Microsoft.Maui.Layouts;'){
  $t=$t.Replace('using Microsoft.Maui.Controls.Shapes;','using Microsoft.Maui.Controls.Shapes;'+"`n"+'using Microsoft.Maui.Layouts;')
  [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  $(([regex]::Matches($t,'Microsoft.Maui.Layouts')).Count) using line(s)"

Write-Host "[2] restoring the two xaml files" -ForegroundColor Cyan
Copy-Item (Join-Path $bk.FullName 'EntryPage.xaml')   "$r\Pages\EntryPage.xaml" -Force
Copy-Item (Join-Path $bk.FullName 'LibraryPage.xaml') "$r\Pages\LibraryPage.xaml" -Force
Write-Host "  from $($bk.Name)"

Write-Host "[3] 101 FoodsToggle replaces the track" -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
[xml]$d=Get-Content $p -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)
$root=$d.DocumentElement
if(-not $root.GetAttribute('xmlns:controls')){
  $root.SetAttribute('xmlns:controls','clr-namespace:QCFood.Controls')
}
$seg=$d.SelectSingleNode("//*[@x:Name='FoodsSeg']",$ns)
if($seg){
  $track=$seg.ParentNode.ParentNode
  $col=$track.GetAttribute('Grid.Column')
  $el=$d.CreateElement('controls','SlidingSegments','clr-namespace:QCFood.Controls')
  $el.SetAttribute('Name',$xs,'FoodsToggle')
  if($col){ $el.SetAttribute('Grid.Column',$col) }
  $el.SetAttribute('VerticalOptions','Center')
  $track.ParentNode.ReplaceChild($el,$track) | Out-Null
  '  101 replaced'
} else { '  101 NOT FOUND' }

Write-Host "[4] 102 kept inside LogCookedGroup" -ForegroundColor Cyan
$grp=$d.SelectSingleNode("//*[@x:Name='LogCookedGroup']",$ns)
if($grp){
  while($grp.HasChildNodes){ [void]$grp.RemoveChild($grp.FirstChild) }
  $grp.SetAttribute('Padding','0')
  $grp.SetAttribute('BackgroundColor','Transparent')
  $el=$d.CreateElement('controls','SlidingSegments','clr-namespace:QCFood.Controls')
  $el.SetAttribute('Name',$xs,'LogCookedToggle')
  $grp.AppendChild($el) | Out-Null
  '  102 placed'
} else { '  102 NOT FOUND' }
$d.Save($p)

Write-Host "[5] entry page" -ForegroundColor Cyan
$p="$r\Pages\EntryPage.xaml"
[xml]$d=Get-Content $p -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)
$root=$d.DocumentElement
if(-not $root.GetAttribute('xmlns:controls')){
  $root.SetAttribute('xmlns:controls','clr-namespace:QCFood.Controls')
}

$grp=$d.SelectSingleNode("//*[@x:Name='EditCookedGroup']",$ns)
if($grp){
  while($grp.HasChildNodes){ [void]$grp.RemoveChild($grp.FirstChild) }
  $grp.SetAttribute('Padding','0')
  $grp.SetAttribute('BackgroundColor','Transparent')
  $el=$d.CreateElement('controls','SlidingSegments','clr-namespace:QCFood.Controls')
  $el.SetAttribute('Name',$xs,'EditCookedToggle')
  $grp.AppendChild($el) | Out-Null
  '  102 placed'
} else { '  102 NOT FOUND' }

$grid=$d.SelectSingleNode("//*[@x:Name='EditMealGrid']",$ns)
if($grid){
  while($grid.HasChildNodes){ [void]$grid.RemoveChild($grid.FirstChild) }
  $grid.SetAttribute('ColumnDefinitions','*')
  $el=$d.CreateElement('controls','SlidingSegments','clr-namespace:QCFood.Controls')
  $el.SetAttribute('Name',$xs,'EditMealToggle')
  $grid.AppendChild($el) | Out-Null
  '  103 placed'
} else { '  103 NOT FOUND' }
$d.Save($p)

Write-Host "[6] verifying the names survive" -ForegroundColor Cyan
foreach($f in 'EntryPage.xaml','LibraryPage.xaml'){
  $txt=Get-Content "$r\Pages\$f" -Raw
  $hits=@()
  foreach($n in 'EditCookedGroup','LogCookedGroup','EditMealGrid','FoodsToggle','LogCookedToggle','EditCookedToggle','EditMealToggle'){
    if($txt -match $n){ $hits+=$n }
  }
  Write-Host "  $f : $($hits -join ', ')"
}

Write-Host "[7] building, 70-110 seconds" -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$($bk.FullName)\build2.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 10
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host "[8] install and launch" -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"