$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev106'
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force
Copy-Item "$r\Pages\IconGalleryPage.xaml" $bk -Force
Copy-Item "$r\Pages\IconGalleryPage.xaml.cs" $bk -Force
Copy-Item "$r\Controls\SlidingSegments.cs" $bk -Force
$fail=0

Write-Host '[Rev106-1] darker track for 101/102/103' -ForegroundColor Cyan
$p="$r\Controls\SlidingSegments.cs"
$t=[IO.File]::ReadAllText($p)
"  F1F4F8 present: $($t -match 'F1F4F8')"
if($t -match 'F1F4F8'){
    $t=$t.Replace('Color.FromArgb("#F1F4F8")','Color.FromArgb("#EAEFF5")')
    [IO.File]::WriteAllText($p,$t,$enc)
}
$t=[IO.File]::ReadAllText($p)
"  EAEFF5 now    : $($t -match 'EAEFF5')"

Write-Host '[Rev106-2] unit toggles to the 715 round design' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
$x=[IO.File]::ReadAllText($p)

function Tag($src,$name,$new){
    $pat='<Border[^>]*x:Name="'+[regex]::Escape($name)+'"[^>]*>'
    $m=[regex]::Matches($src,$pat)
    if($m.Count -ne 1){ Write-Host "  $name : $($m.Count) matches, SKIPPED" -ForegroundColor Red; return @($src,$false) }
    return @([regex]::new($pat).Replace($src,$new,1),$true)
}

function Lbl($src,$name,$new){
    $pat='<Label[^>]*x:Name="'+[regex]::Escape($name)+'"[^>]*/>'
    $m=[regex]::Matches($src,$pat)
    if($m.Count -ne 1){ Write-Host "  $name : $($m.Count) matches, SKIPPED" -ForegroundColor Red; return @($src,$false) }
    return @([regex]::new($pat).Replace($src,$new,1),$true)
}

$ok=$true
$b=''
$b='<Border x:Name="UnitGSeg" StrokeThickness="1" Padding="0" WidthRequest="34" HeightRequest="34" StrokeShape="RoundRectangle 17" BackgroundColor="{StaticResource QC_Accent}" Stroke="{StaticResource QC_Accent}">'
$res=Tag $x 'UnitGSeg' $b; $x=$res[0]; if(-not $res[1]){$ok=$false}
$b='<Border Grid.Column="1" x:Name="UnitMlSeg" StrokeThickness="1" Padding="0" WidthRequest="34" HeightRequest="34" StrokeShape="RoundRectangle 17" BackgroundColor="{StaticResource QC_White}" Stroke="{StaticResource QC_CardBorder}">'
$res=Tag $x 'UnitMlSeg' $b; $x=$res[0]; if(-not $res[1]){$ok=$false}
$b='<Border x:Name="FormUnitGSeg" StrokeThickness="1" Padding="0" WidthRequest="34" HeightRequest="34" StrokeShape="RoundRectangle 17" BackgroundColor="{StaticResource QC_Accent}" Stroke="{StaticResource QC_Accent}">'
$res=Tag $x 'FormUnitGSeg' $b; $x=$res[0]; if(-not $res[1]){$ok=$false}
$b='<Border Grid.Column="1" x:Name="FormUnitMlSeg" StrokeThickness="1" Padding="0" WidthRequest="34" HeightRequest="34" StrokeShape="RoundRectangle 17" BackgroundColor="{StaticResource QC_White}" Stroke="{StaticResource QC_CardBorder}">'
$res=Tag $x 'FormUnitMlSeg' $b; $x=$res[0]; if(-not $res[1]){$ok=$false}

$l='<Label x:Name="UnitGLabel" Text="g" FontSize="13" FontAttributes="Bold" TextColor="White" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />'
$res=Lbl $x 'UnitGLabel' $l; $x=$res[0]; if(-not $res[1]){$ok=$false}
$l='<Label x:Name="UnitMlLabel" Text="ml" FontSize="13" FontAttributes="Bold" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />'
$res=Lbl $x 'UnitMlLabel' $l; $x=$res[0]; if(-not $res[1]){$ok=$false}
$l='<Label x:Name="FormUnitGLabel" Text="g" FontSize="13" FontAttributes="Bold" TextColor="White" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />'
$res=Lbl $x 'FormUnitGLabel' $l; $x=$res[0]; if(-not $res[1]){$ok=$false}
$l='<Label x:Name="FormUnitMlLabel" Text="ml" FontSize="13" FontAttributes="Bold" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />'
$res=Lbl $x 'FormUnitMlLabel' $l; $x=$res[0]; if(-not $res[1]){$ok=$false}

if($ok){
    [IO.File]::WriteAllText($p,$x,$enc)
    Write-Host '  all eight elements replaced'
} else {
    Write-Host '  ABORT: some elements missing' -ForegroundColor Red
    $fail++
}

Write-Host '[Rev106-3] gallery: chip sizes and where used' -ForegroundColor Cyan
$p="$r\Pages\IconGalleryPage.xaml"
$g=[IO.File]::ReadAllText($p)

$map=@(
 @('Text="rename"','Text="&#216;34, icon 18 &#183; label manager"'),
 @('Text="remove"','Text="&#216;34, glyph 20 &#183; label manager, custom labels only"'),
 @('Text="add"','Text="&#216;34, glyph 19 &#183; label manager"'),
 @('012 rename, 019 remove, 020 add. All three are in the app.','012 rename, 019 remove, 020 add. Size and where used are on each chip.'),
 @('104  &#216;34, r17, bold 13   g and ml. Add sheet and ingredient form.','715  &#216;34, r17, bold 13   Was 104. Add sheet and ingredient form. Replaces the 42 wide version.'),
 @('Twenty candidates, not in the app. Every one is live.','Nineteen candidates. 715 was promoted into the app.')
)
foreach($m in $map){
    $c=([regex]::Matches($g,[regex]::Escape($m[0]))).Count
    Write-Host "  $($c) x $($m[0].Substring(0,[Math]::Min(40,$m[0].Length)))"
    if($c -ge 1){ $g=$g.Replace($m[0],$m[1]) } else { $fail++ }
}
[IO.File]::WriteAllText($p,$g,$enc)

Write-Host '[Rev106-4] gallery: 715 removed from ideas' -ForegroundColor Cyan
$p="$r\Pages\IconGalleryPage.xaml.cs"
$c=[IO.File]::ReadAllText($p)
$line='        RoundUnits(IdeaUnit, "715", new[] { "g", "ml" }, 0, "Pair");'
"  715 line present: $($c.Contains($line))"
if($c.Contains($line)){
    $c=$c.Replace($line,'')
    [IO.File]::WriteAllText($p,$c,$enc)
}

Write-Host '[Rev106-5] verification' -ForegroundColor Cyan
$lx=[IO.File]::ReadAllText("$r\Pages\LibraryPage.xaml")
Write-Host "  UnitGSeg 34 wide : $($lx -match 'x:Name=.UnitGSeg.[^>]*WidthRequest=.34.')"
Write-Host "  UnitGSeg r17     : $($lx -match 'x:Name=.UnitGSeg.[^>]*RoundRectangle 17')"
Write-Host "  UnitGLabel bold  : $($lx -match 'x:Name=.UnitGLabel.[^>]*Bold')"
Write-Host "  FormUnitMlSeg 34 : $($lx -match 'x:Name=.FormUnitMlSeg.[^>]*WidthRequest=.34.')"
$gx=[IO.File]::ReadAllText("$r\Pages\IconGalleryPage.xaml")
Write-Host "  chip size text   : $($gx -match '&#216;34, icon 18')"
Write-Host "  715 in gallery   : $($gx -match '715  &#216;34')"
$sc=[IO.File]::ReadAllText("$r\Controls\SlidingSegments.cs")
Write-Host "  track EAEFF5     : $($sc -match 'EAEFF5')"
Write-Host "  failures         : $fail"

if($fail -gt 0){ Write-Host 'Stopping before build.' -ForegroundColor Red; exit 1 }

Write-Host '[Rev106-6] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev106-7] install' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev106-8] push' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev106: darker track, 715 unit toggle, chip sizes in gallery"" && git push"

Write-Host '[Rev106-9] confirming HEAD' -ForegroundColor Cyan
cmd /c "cd /d $r && git show HEAD:Pages/LibraryPage.xaml | findstr /C:""UnitGSeg"" | findstr /C:""34"""
cmd /c "cd /d $r && git show HEAD:Controls/SlidingSegments.cs | findstr /C:""EAEFF5"""
cmd /c "cd /d $r && git show HEAD:Pages/IconGalleryPage.xaml | findstr /C:""715"""
cmd /c "cd /d $r && git rev-parse --short HEAD"