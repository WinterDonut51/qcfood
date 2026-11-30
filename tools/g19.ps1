$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$u=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'

Write-Host '[1] searching every backup for a clean EntryPage.xaml' -ForegroundColor Cyan
$clean=$null
Get-ChildItem "$env:USERPROFILE\qcfood-backup" -Directory |
  Sort-Object Name -Descending | ForEach-Object {
    if($clean){ return }
    $cand=Join-Path $_.FullName 'EntryPage.xaml'
    if(Test-Path $cand){
      $txt=Get-Content $cand -Raw
      if($txt -match 'EditCookedGroup' -and $txt -match 'LogCookedGroup' -or $txt -match 'EditCookedGroup'){
        $clean=$_.FullName
        Write-Host "    clean: $($_.Name)"
      }
    }
  }
if(-not $clean){ Write-Host '    NO CLEAN BACKUP FOUND' -ForegroundColor Red; exit 1 }

Write-Host '[2] restoring' -ForegroundColor Cyan
foreach($f in 'EntryPage.xaml','EntryPage.xaml.cs','LibraryPage.xaml','LibraryPage.xaml.cs'){
  $src=Join-Path $clean $f
  if(Test-Path $src){
    Copy-Item $src (Join-Path $r "Pages\$f") -Force
    Write-Host "    $f"
  } else {
    Write-Host "    $f not in this backup, searching older" -ForegroundColor Yellow
    Get-ChildItem "$env:USERPROFILE\qcfood-backup" -Directory |
      Sort-Object Name -Descending | ForEach-Object {
        $alt=Join-Path $_.FullName $f
        if((Test-Path $alt) -and -not (Test-Path (Join-Path $r "Pages\$f.restored"))){
          Copy-Item $alt (Join-Path $r "Pages\$f") -Force
          Write-Host "    $f from $($_.Name)"
        }
      }
  }
}

$x=Get-Content "$r\Pages\EntryPage.xaml" -Raw
$y=Get-Content "$r\Pages\LibraryPage.xaml" -Raw
Write-Host "    EditCookedGroup: $($x -match 'EditCookedGroup')"
Write-Host "    LogCookedGroup : $($y -match 'LogCookedGroup')"

Write-Host '[3] styling segments, keeping every name' -ForegroundColor Cyan
$names=@('FoodsSeg','RecipesSeg','LogRawSeg','LogCookedSeg',
         'EditRawSeg','EditCookedSeg','EditMealBreakfastSeg',
         'EditMealLunchSeg','EditMealDinnerSeg')

foreach($f in 'Pages\LibraryPage.xaml','Pages\EntryPage.xaml'){
  $p=Join-Path $r $f
  [xml]$d=Get-Content $p -Raw
  $ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
  $ns.AddNamespace('x',$xs)
  $styled=0
  $hidden=0

  foreach($n in $names){
    $seg=$d.SelectSingleNode("//*[@x:Name='$n']",$ns)
    if(-not $seg){ continue }

    $seg.SetAttribute('StrokeThickness','1')
    $seg.SetAttribute('Stroke','{StaticResource QC_CardBorder}')
    $seg.SetAttribute('StrokeShape','RoundRectangle 9')
    $seg.SetAttribute('Padding','0,8')
    $styled++

    $grid=$seg.ParentNode
    if($grid -and $grid.LocalName -eq 'Grid'){
      $grid.SetAttribute('ColumnSpacing','6')
      $outer=$grid.ParentNode
      if($outer -and $outer.LocalName -eq 'Border'){
        if($outer.GetAttribute('BackgroundColor') -match 'QC_Track'){
          $outer.SetAttribute('BackgroundColor','Transparent')
          $outer.SetAttribute('Padding','0')
          $hidden++
        }
      }
    }
  }

  $d.Save($p)
  Write-Host "    $f : $styled styled, $hidden track(s) made transparent"
}

Write-Host '[4] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$env:USERPROFILE\qcfood-backup\g19-build.log"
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