$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev104'
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force

Write-Host '[Rev104-1] inserting the plus' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
$L=New-Object System.Collections.Generic.List[string]
foreach($line in (Get-Content $p)){ $L.Add($line) }

$x=[IO.File]::ReadAllText($p)
if($x -match 'OnAddLabelTapped'){
    Write-Host '  already present, skipping'
} else {
    $at=-1
    for($i=0;$i -lt $L.Count;$i++){
        if($L[$i] -match 'NewLabelEntry'){ $at=$i; break }
    }
    if($at -lt 0){ Write-Host '  entry not found' -ForegroundColor Red; exit 1 }
    Write-Host "  entry at line $($at+1)"

    $block=New-Object System.Collections.Generic.List[string]
    $block.Add('              <Border Grid.Column="1" WidthRequest="34" HeightRequest="34" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" Padding="0" VerticalOptions="Center">')
    $block.Add('                <Border.GestureRecognizers><TapGestureRecognizer Tapped="OnAddLabelTapped" /></Border.GestureRecognizers>')
    $block.Add('                <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />')
    $block.Add('              </Border>')

    $L.InsertRange($at+1,$block)
    [System.IO.File]::WriteAllLines($p,$L,$enc)
    Write-Host '  inserted'
}

$chk=[IO.File]::ReadAllText($p)
Write-Host "  OnAddLabelTapped: $($chk -match 'OnAddLabelTapped')"
Write-Host "  entry count     : $(([regex]::Matches($chk,'NewLabelEntry')).Count)"

Write-Host '[Rev104-2] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev104-3] install' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev104-4] push' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev104: plus button in label manager"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"