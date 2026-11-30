$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$u=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'
$bk=Join-Path $env:USERPROFILE ("qcfood-backup\g17-"+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $bk -Force|Out-Null

$names=@('FoodsSeg','RecipesSeg','LogRawSeg','LogCookedSeg',
         'EditRawSeg','EditCookedSeg','EditMealBreakfastSeg',
         'EditMealLunchSeg','EditMealDinnerSeg')

function Paint($doc,$ns,$name){
  $n=$doc.SelectSingleNode("//*[@x:Name='$name']",$ns)
  if(-not $n){ return $false }
  $n.SetAttribute('StrokeThickness','1')
  $n.SetAttribute('Stroke','{StaticResource QC_CardBorder}')
  $n.SetAttribute('StrokeShape','RoundRectangle 9')
  $n.SetAttribute('Padding','0,8')
  return $true
}

function Unwrap($doc,$ns,$name){
  $n=$doc.SelectSingleNode("//*[@x:Name='$name']",$ns)
  if(-not $n){ return $false }
  $g=$n.ParentNode
  if(-not $g -or $g.LocalName -ne 'Grid'){ return $false }
  $b=$g.ParentNode
  if(-not $b -or $b.LocalName -ne 'Border'){ return $false }
  if($b.GetAttribute('BackgroundColor') -notmatch 'QC_Track'){ return $false }
  $g.SetAttribute('ColumnSpacing','6')
  $m=$b.GetAttribute('Margin')
  if($m){ $g.SetAttribute('Margin',$m) }
  $b.ParentNode.ReplaceChild($g,$b) | Out-Null
  return $true
}

Write-Host '[1] pages' -ForegroundColor Cyan
foreach($f in 'Pages\LibraryPage.xaml','Pages\EntryPage.xaml'){
  $p=Join-Path $r $f
  Copy-Item $p $bk -Force
  [xml]$d=Get-Content $p -Raw
  $ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
  $ns.AddNamespace('x',$xs)
  $hit=0
  foreach($n in $names){ if(Paint $d $ns $n){ $hit++ } }
  foreach($n in $names){ [void](Unwrap $d $ns $n) }
  $d.Save($p)
  Write-Host "    $f : $hit styled"
}

Write-Host '[2] entry paint' -ForegroundColor Cyan
$ec="$r\Pages\EntryPage.xaml.cs"
Copy-Item $ec $bk -Force
$t=[IO.File]::ReadAllText($ec)
$t=$t.Replace('        border.StrokeThickness = 0;','        border.StrokeThickness = 1;')
$t=$t.Replace('        border.Stroke = active ? Color.FromArgb("#0072CE") : Color.FromArgb("#E2E8F0");',
              '        border.Stroke = Color.FromArgb("#E2E8F0");')
[IO.File]::WriteAllText($ec,$t,$u)
Write-Host '    done'

Write-Host '[3] gallery' -ForegroundColor Cyan
$g="$r\Pages\IconGalleryPage.xaml"
Copy-Item $g $bk -Force
[xml]$d=Get-Content $g -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)
foreach($n in 'TogHost','RawHost','MealHost'){ [void](Unwrap $d $ns $n) }
$d.Save($g)

$gc="$r\Pages\IconGalleryPage.xaml.cs"
Copy-Item $gc $bk -Force
$c=[IO.File]::ReadAllText($gc)
$c=$c.Replace('Segment(TogHost, 3, false,','Segment(TogHost, 6, true,')
$c=$c.Replace('Segment(TogHost, 4, false,','Segment(TogHost, 6, true,')
$c=$c.Replace('Segment(RawHost, 3, false,','Segment(RawHost, 6, true,')
$c=$c.Replace('Segment(RawHost, 4, false,','Segment(RawHost, 6, true,')
$c=$c.Replace('Segment(MealHost, 3, false,','Segment(MealHost, 6, true,')
$c=$c.Replace('CornerRadius = 12 },','CornerRadius = 9 },')
$c=$c.Replace('Padding = new Thickness(0, 9),','Padding = new Thickness(0, 8),')
[IO.File]::WriteAllText($gc,$c,$u)
Write-Host '    done'

Write-Host '[4] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l=Join-Path $bk 'build.log'
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "    $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 6
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[5] install and launch, 20 seconds' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|
     Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "    total $([math]::Round($sw.Elapsed.TotalSeconds))s"