$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev110'
New-Item -ItemType Directory -Path $bk -Force|Out-Null
$p="$r\Pages\IconGalleryPage.xaml"
Copy-Item $p $bk -Force

Write-Host '[Rev110-1] before' -ForegroundColor Cyan
$t=[IO.File]::ReadAllText($p)
$n0=0
foreach($ch in $t.ToCharArray()){ if([int][char]$ch -gt 127){ $n0++ } }
Write-Host "  non-ascii chars: $n0"

Write-Host '[Rev110-2] replacing measured sequences' -ForegroundColor Cyan

$pairs=@()

$pairs += ,@((([string][char]0x00C3) + ([string][char]0x2014)), '&#215;')
$pairs += ,@((([string][char]0x00E2) + ([string][char]0x20AC) + ([string][char]0x00B9)), '&#8249;')
$pairs += ,@((([string][char]0x00E2) + ([string][char]0x20AC) + ([string][char]0x00BA)), '&#8250;')
$pairs += ,@((([string][char]0x00C2) + ([string][char]0x00B7)), '&#183;')
$pairs += ,@((([string][char]0x00C3) + ([string][char]0x2013)), '&#8211;')
$pairs += ,@((([string][char]0x00C3) + ([string][char]0x02DC)), '&#216;')
$pairs += ,@((([string][char]0x00C2) + ([string][char]0x00A0)), ' ')

$total=0
foreach($pair in $pairs){
    $needle=$pair[0]
    $repl=$pair[1]
    $c=([regex]::Matches($t,[regex]::Escape($needle))).Count
    if($c -gt 0){
        $t=$t.Replace($needle,$repl)
        $total+=$c
        Write-Host ("  {0} x {1}" -f $c,$repl)
    }
}

if($t.Contains('715  O34')){ $t=$t.Replace('715  O34','715  &#216;34'); $total++; Write-Host '  1 x 715 &#216;34' }

Write-Host "  total replacements: $total"

$n1=0
foreach($ch in $t.ToCharArray()){ if([int][char]$ch -gt 127){ $n1++ } }
Write-Host "  non-ascii after: $n1"
[IO.File]::WriteAllText($p,$t,$enc)

Write-Host '[Rev110-3] rescan' -ForegroundColor Cyan
$L=Get-Content $p
$left=0
for($i=0;$i -lt $L.Count;$i++){
    foreach($ch in $L[$i].ToCharArray()){
        if([int][char]$ch -gt 127){
            $left++
            Write-Host ("  line {0} code {1}" -f ($i+1),[int][char]$ch) -ForegroundColor Yellow
            break
        }
    }
}
Write-Host "  lines remaining: $left"

if($left -gt 0){
    Write-Host 'Stopping: mojibake remains, not building.' -ForegroundColor Red
    exit 1
}

Write-Host '[Rev110-4] building, 70-110 seconds' -ForegroundColor Cyan
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 8
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[Rev110-5] install' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1

Write-Host '[Rev110-6] push and confirm' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""Rev110: repair gallery mojibake from measured code points"" && git push"
cmd /c "cd /d $r && git show HEAD:Pages/IconGalleryPage.xaml | findstr /C:""&#215;"" | findstr /C:""715"""
cmd /c "cd /d $r && git rev-parse --short HEAD"