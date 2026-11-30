$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev101'
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force
Copy-Item "$r\Pages\LibraryPage.xaml.cs" $bk -Force
Copy-Item "$r\Pages\EntryPage.xaml.cs" $bk -Force
Write-Host "[Rev101] backup $bk" -ForegroundColor DarkGray

Write-Host '[Rev101-1] restoring the plus into the empty Grid' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
$x=[IO.File]::ReadAllText($p)

$find='<Entry x:Name="NewLabelEntry" Style="{StaticResource QC_Entry}" Placeholder="New label name" />'
$idx=$x.IndexOf($find)
if($idx -lt 0){ Write-Host '  entry anchor NOT FOUND' -ForegroundColor Red; exit 1 }

$after=$x.Substring($idx)
$grid='<Grid>'
$gidx=$after.IndexOf($grid)
if($gidx -lt 0){ Write-Host '  empty grid NOT FOUND' -ForegroundColor Red; exit 1 }
$gstart=$idx+$gidx
$gclose=$x.IndexOf('</Grid>',$gstart)
if($gclose -lt 0){ Write-Host '  grid close NOT FOUND' -ForegroundColor Red; exit 1 }

$fill=@'
<Grid ColumnDefinitions="*,Auto" ColumnSpacing="8">
              <Entry x:Name="NewLabelEntry" Style="{StaticResource QC_Entry}" Placeholder="New label name" MaxLength="20" />
              <Border Grid.Column="1" WidthRequest="34" HeightRequest="34" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" Padding="0" VerticalOptions="Center">
                <Border.GestureRecognizers>
                  <TapGestureRecognizer Tapped="OnAddLabelTapped" />
                </Border.GestureRecognizers>
                <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
            </Grid>
'@
$x=$x.Substring(0,$idx)+$fill+$x.Substring($gclose+7)
[IO.File]::WriteAllText($p,$x,$enc)

$chk=[IO.File]::ReadAllText($p)
Write-Host "  OnAddLabelTapped : $($chk -match 'OnAddLabelTapped')"
Write-Host "  duplicate entries: $(([regex]::Matches($chk,'NewLabelEntry')).Count)"

Write-Host '[Rev101-2] panel height 520 to 640' -ForegroundColor Cyan
$chk=$chk.Replace('MaximumHeightRequest="520"','MaximumHeightRequest="640"')
[IO.File]::WriteAllText($p,$chk,$enc)
Write-Host "  640 present: $(([IO.File]::ReadAllText($p)) -match 'MaximumHeightRequest=\"640\"')"

Write-Host '[Rev101-3] SetLabels in LibraryPage' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'FoodsToggle\.SetLabels'){
    $t=$t.Replace("        InitializeComponent();`r`n        BindingContext = this;",
                  "        InitializeComponent();`r`n        BindingContext = this;`r`n`r`n        FoodsToggle.SetLabels(`"Ingredients`", `"Recipes`");`r`n        LogCookedToggle.SetLabels(`"Raw`", `"Cooked`");")
    if($t -notmatch 'FoodsToggle\.SetLabels'){
        $t=$t.Replace("        InitializeComponent();`n        BindingContext = this;",
                      "        InitializeComponent();`n        BindingContext = this;`n`n        FoodsToggle.SetLabels(`"Ingredients`", `"Recipes`");`n        LogCookedToggle.SetLabels(`"Raw`", `"Cooked`");")
    }
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  FoodsToggle.SetLabels : $(([IO.File]::ReadAllText($p)) -match 'FoodsToggle\.SetLabels')"

Write-Host '[Rev101-4] SetLabels in EntryPage' -ForegroundColor Cyan
$p="$r\Pages\EntryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'EditMealToggle\.SetLabels'){
    $t=$t.Replace("        EnergyBar.Drawable = _energyBar;",
                  "        EditCookedToggle.SetLabels(`"Raw`", `"Cooked`");`n        EditMealToggle.SetLabels(`"Breakfast`", `"Lunch`", `"Dinner`");`n`n        EnergyBar.Drawable = _energyBar;")
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  EditMealToggle.SetLabels : $(([IO.File]::ReadAllText($p)) -match 'EditMealToggle\.SetLabels')"

Write-Host '[Rev101-5] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev101-6] install and launch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev101-7] push' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev101: restore plus button, call SetLabels, taller label panel"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"