$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$u=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'

Write-Host '[1] finding the last backup' -ForegroundColor Cyan
$bk=Get-ChildItem "$env:USERPROFILE\qcfood-backup" -Directory -Filter 'g17-*' |
    Sort-Object Name -Descending | Select-Object -First 1
if(-not $bk){ Write-Host 'no g17 backup' -ForegroundColor Red; exit 1 }
Write-Host "    $($bk.Name)"

Write-Host '[2] restoring the four page files' -ForegroundColor Cyan
foreach($f in 'LibraryPage.xaml','LibraryPage.xaml.cs','EntryPage.xaml','EntryPage.xaml.cs'){
  $src=Join-Path $bk.FullName $f
  $dst=Join-Path $r "Pages\$f"
  if(Test-Path $src){
    Copy-Item $src $dst -Force
    Write-Host "    restored $f"
  } else {
    Write-Host "    MISSING $f in backup" -ForegroundColor Red
  }
}

$x=Get-Content "$r\Pages\EntryPage.xaml" -Raw
Write-Host "    EditCookedGroup back: $($x -match 'EditCookedGroup')"
$y=Get-Content "$r\Pages\LibraryPage.xaml" -Raw
Write-Host "    LogCookedGroup back: $($y -match 'LogCookedGroup')"

$names=@('FoodsSeg','RecipesSeg','LogRawSeg','LogCookedSeg',
         'EditRawSeg','EditCookedSeg','EditMealBreakfastSeg',
         'EditMealLunchSeg','EditMealDinnerSeg')

Write-Host '[3] styling segments, keeping every x:Name' -ForegroundColor Cyan
foreach($f in 'Pages\LibraryPage.xaml','Pages\EntryPage.xaml'){
  $p=Join-Path $r $f
  [xml]$d=Get-Content $p -Raw
  $ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
  $ns.AddNamespace('x',$xs)
  $styled=0
  $cleared=0

  foreach($n in $names){
    $n1=$d.SelectSingleNode("//*[@x:Name='$n']",$ns)
    if(-not $n1){ continue }

    $n1.SetAttribute('StrokeThickness','1')
    $n1.SetAttribute('Stroke','{StaticResource QC_CardBorder}')
    $n1.SetAttribute('StrokeShape','RoundRectangle 9')
    $n1.SetAttribute('Padding','0,8')
    $styled++

    $grid=$n1.ParentNode
    if($grid -and $grid.LocalName -eq 'Grid'){
      $grid.SetAttribute('ColumnSpacing','6')
      $outer=$grid.ParentNode
      if($outer -and $outer.LocalName -eq 'Border'){
        if($outer.GetAttribute('BackgroundColor') -match 'QC_Track'){
          $outer.SetAttribute('BackgroundColor','Transparent')
          $outer.SetAttribute('StrokeThickness','0')
          $outer.SetAttribute('Padding','0')
          $cleared++
        }
      }
    }
  }

  $d.Save($p)
  Write-Host "    $f : $styled styled, $cleared track(s) hidden"
}

Write-Host '[4] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l=Join-Path $bk.FullName 'build2.log'
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "    $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 6
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[5] install and launch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|
     Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "    total $([math]::Round($sw.Elapsed.TotalSeconds))s"