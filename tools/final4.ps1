$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE ("qcfood-backup\f4-"+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force

Write-Host '[1] state check' -ForegroundColor Cyan
$x=Get-Content "$r\Pages\LibraryPage.xaml" -Raw
Write-Host "  FoodsToggle : $($x -match 'FoodsToggle')"
Write-Host "  FoodsSeg    : $($x -match 'FoodsSeg')"
Write-Host "  Button add  : $($x -match 'OnAddLabelClicked')"

Write-Host '[2] replacing the Add button with a Border' -ForegroundColor Cyan
$border=@'
<Border Grid.Column="1" WidthRequest="34" HeightRequest="34" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" Padding="0" VerticalOptions="Center">
              <Border.GestureRecognizers>
                <TapGestureRecognizer Tapped="OnAddLabelTapped" />
              </Border.GestureRecognizers>
              <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
            </Border>
'@
$pat='<Button[^>]*OnAddLabelClicked[^>]*/>'
$m=[regex]::Matches($x,$pat)
Write-Host "  matches: $($m.Count)"
if($m.Count -eq 1){
    $x=[regex]::new($pat).Replace($x,$border.TrimEnd(),1)
    [IO.File]::WriteAllText("$r\Pages\LibraryPage.xaml",$x,$enc)
    Write-Host '  replaced'
} else {
    Write-Host '  ABORT: expected exactly one match' -ForegroundColor Red
    exit 1
}

$chk=Get-Content "$r\Pages\LibraryPage.xaml" -Raw
Write-Host "  OnAddLabelTapped now: $($chk -match 'OnAddLabelTapped')"

Write-Host '[3] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[4] install and launch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[5] pushing' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""feat: sliding toggles with labels, border plus button"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"