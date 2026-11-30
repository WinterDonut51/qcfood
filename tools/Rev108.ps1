$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$enc=New-Object System.Text.UTF8Encoding($false)
$bk=Join-Path $env:USERPROFILE 'qcfood-backup\Rev108'
New-Item -ItemType Directory -Path $bk -Force|Out-Null

$files=@('Pages\IconGalleryPage.xaml','Pages\LibraryPage.xaml','Pages\EntryPage.xaml','Pages\ProfilePage.xaml')

$map=@(
    @([char]0x00C3+[string][char]0x2014,  '&#215;'),
    @([string][char]0x00C3+[string][char]0x02DC, '&#216;'),
    @([string][char]0x00C2+[string][char]0x00B7, '&#183;'),
    @([string][char]0x00C3+[string][char]0x00A2+[string][char]0x20AC+[string][char]0x0153, '&#8211;'),
    @([string][char]0x00C3+[string][char]0x00A2+[string][char]0x20AC+[string][char]0x2122, '&#39;'),
    @([string][char]0x00C3+[string][char]0x00A2+[string][char]0x20AC+[string][char]0x00A6, '&#8230;')
)

foreach($f in $files){
    $p=Join-Path $r $f
    if(-not (Test-Path $p)){ continue }
    Copy-Item $p $bk -Force
    $t=[IO.File]::ReadAllText($p)
    $before=0
    foreach($ch in $t.ToCharArray()){ if([int][char]$ch -gt 127){ $before++ } }

    $fixed=0
    foreach($m in $map){
        $c=([regex]::Matches($t,[regex]::Escape($m[0]))).Count
        if($c -gt 0){
            $t=$t.Replace($m[0],$m[1])
            $fixed+=$c
            Write-Host ("  {0} : {1} replaced" -f $f,$c)
        }
    }

    $after=0
    foreach($ch in $t.ToCharArray()){ if([int][char]$ch -gt 127){ $after++ } }
    [IO.File]::WriteAllText($p,$t,$enc)
    Write-Host ("  {0} : non-ascii {1} -> {2}, replacements {3}" -f $f,$before,$after,$fixed)
}

Write-Host ''
Write-Host '[Rev108-1] rescan, any remaining' -ForegroundColor Cyan
foreach($f in $files){
    $p=Join-Path $r $f
    if(-not (Test-Path $p)){ continue }
    $L=Get-Content $p
    $n=0
    for($i=0;$i -lt $L.Count;$i++){
        foreach($ch in $L[$i].ToCharArray()){
            if([int][char]$ch -gt 127){
                $n++
                if($n -le 5){ Write-Host ("  {0} line {1} char {2}" -f $f,($i+1),[int][char]$ch) -ForegroundColor Yellow }
                break
            }
        }
    }
    Write-Host ("  {0} : {1} lines remaining" -f $f,$n)
}

Write-Host ''
Write-Host '[Rev108-2] commit' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages && git commit -m ""Rev108: repair mojibake to xml entities across pages"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"