$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev107'
New-Item -ItemType Directory -Path $bk -Force|Out-Null

Write-Host '[Rev107-1] non-ASCII scan before' -ForegroundColor Cyan
$p="$r\Pages\IconGalleryPage.xaml"
$L=[System.Collections.Generic.List[string]](Get-Content $p)
$bad=0
for($i=0;$i -lt $L.Count;$i++){
    foreach($ch in $L[$i].ToCharArray()){
        if([int][char]$ch -gt 127){
            $bad++
            Write-Host "  line $($i+1) : char $([int][char]$ch) : $($L[$i].Trim())" -ForegroundColor Yellow
            break
        }
    }
}
Write-Host "  lines with non-ascii: $bad"

Write-Host '[Rev107-2] the 104 line as it really is' -ForegroundColor Cyan
$at=-1
for($i=0;$i -lt $L.Count;$i++){
    if($L[$i] -match '104' -and $L[$i] -match 'r17'){ $at=$i; break }
}
if($at -lt 0){ Write-Host '  not found' -ForegroundColor Red; exit 1 }
Write-Host "  line $($at+1):"
Write-Host "  $($L[$at].Trim())"

Write-Host '[Rev107-3] rewriting that line in ascii' -ForegroundColor Cyan
$new='            <Label Text="715  O34, r17, bold 13   g and ml. Add sheet and ingredient form. Was 104." Style="{StaticResource QC_Caption}" />'
Write-Host "  was: $($L[$at].Trim())"
Write-Host "  now: $($new.Trim())"
$L[$at]=$new
[System.IO.File]::WriteAllLines($p,$L,$enc)

$chk=[IO.File]::ReadAllText($p)
Write-Host "  715 present : $($chk -match '715  O34')"
Write-Host "  104 gone    : $(-not ($chk -match 'Text=.104'))"

Write-Host '[Rev107-4] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev107-5] install' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev107-6] push and confirm from HEAD' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev107: 715 caption in ascii, darker track, unit toggle 34"" && git push"
cmd /c "cd /d $r && git show HEAD:Pages/IconGalleryPage.xaml | findstr /C:""715"""
cmd /c "cd /d $r && git show HEAD:Pages/LibraryPage.xaml | findstr /C:""UnitGSeg"" | findstr /C:""34"""
cmd /c "cd /d $r && git show HEAD:Controls/SlidingSegments.cs | findstr /C:""EAEFF5"""
cmd /c "cd /d $r && git rev-parse --short HEAD"