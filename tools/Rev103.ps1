$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev103'
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force
Copy-Item "$r\Pages\LibraryPage.xaml.cs" $bk -Force
Copy-Item "$r\Pages\EntryPage.xaml.cs" $bk -Force

Write-Host '[Rev103-1] inserting the plus after the entry' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
$L=[System.Collections.Generic.List[string]](Get-Content $p)

$at=-1
for($i=0;$i -lt $L.Count;$i++){
    if($L[$i] -match 'NewLabelEntry'){ $at=$i; break }
}
if($at -lt 0){ Write-Host '  entry not found' -ForegroundColor Red; exit 1 }
Write-Host "  entry at line $($at+1)"
if($L[$at] -notmatch 'MaxLength'){ $L[$at]=$L[$at].Replace('/>','MaxLength="20" />') }

$plus='              <Border Grid.Column="1" WidthRequest="34" HeightRequest="34" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" Padding="0" VerticalOptions="Center">'
$plus2='                <Border.GestureRecognizers><TapGestureRecognizer Tapped="OnAddLabelTapped" /></Border.GestureRecognizers>'
$plus3='                <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />'
$plus4='              </Border>'
$L.InsertRange($at+1,@($plus,$plus2,$plus3,$plus4))

Write-Host '[Rev103-2] panel height' -ForegroundColor Cyan
for($i=0;$i -lt $L.Count;$i++){
    if($L[$i] -match 'MaximumHeightRequest="520"'){ $L[$i]=$L[$i].Replace('520','640'); Write-Host "  line $($i+1) to 640" }
}
[System.IO.File]::WriteAllLines($p,$L,$enc)
$x=[IO.File]::ReadAllText($p)
Write-Host "  OnAddLabelTapped: $($x -match 'OnAddLabelTapped')  640: $($x -match 'MaximumHeightRequest=\"640\"')"

Write-Host '[Rev103-3] SetLabels' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'FoodsToggle\.SetLabels'){
    $t=$t.Replace('        BindingContext = this;','        BindingContext = this;'+"`n"+'        FoodsToggle.SetLabels("Ingredients", "Recipes");'+"`n"+'        LogCookedToggle.SetLabels("Raw", "Cooked");')
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  library: $(([IO.File]::ReadAllText($p)) -match 'FoodsToggle\.SetLabels')"

$p="$r\Pages\EntryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'EditMealToggle\.SetLabels'){
    $t=$t.Replace('        EnergyBar.Drawable = _energyBar;','        EditCookedToggle.SetLabels("Raw", "Cooked");'+"`n"+'        EditMealToggle.SetLabels("Breakfast", "Lunch", "Dinner");'+"`n"+'        EnergyBar.Drawable = _energyBar;')
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  entry: $(([IO.File]::ReadAllText($p)) -match 'EditMealToggle\.SetLabels')"

Write-Host '[Rev103-4] building' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev103-5] install' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev103-6] push' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev103: plus button, SetLabels, panel 640"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"