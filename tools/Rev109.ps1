$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'

foreach($f in 'IconGalleryPage.xaml','EntryPage.xaml'){

    $p=Join-Path $r "Pages\$f"
    Write-Host ''
    Write-Host "=== $f ===" -ForegroundColor Cyan

    $bytes=[IO.File]::ReadAllBytes($p)
    Write-Host "  bytes $($bytes.Length)"

    $bom=''
    if($bytes.Length -ge 3 -and $bytes[0] -eq 0xEF -and $bytes[1] -eq 0xBB -and $bytes[2] -eq 0xBF){ $bom='UTF8 BOM' }
    Write-Host "  bom: $bom"

    $lf=0
    for($i=0;$i -lt $bytes.Length;$i++){ if($bytes[$i] -eq 10){ $lf++ } }
    Write-Host "  LF count $lf"

    $text=[IO.File]::ReadAllText($p)
    $lines=$text -split "`n"
    $shown=0

    for($i=0;$i -lt $lines.Count;$i++){
        $line=$lines[$i]
        $hit=$false
        foreach($ch in $line.ToCharArray()){ if([int][char]$ch -gt 127){ $hit=$true; break } }
        if(-not $hit){ continue }

        $shown++
        if($shown -gt 3){ break }

        Write-Host "  line $($i+1):"
        Write-Host "    text: $($line.Trim())"

        $hex=''
        $codes=''
        foreach($ch in $line.ToCharArray()){
            $c=[int][char]$ch
            if($c -gt 127){
                $hex += ('{0:X4} ' -f $c)
                $codes += "$c "
            }
        }
        Write-Host "    codes >127: $codes"
        Write-Host "    hex       : $hex"
        Write-Host "    utf8 bytes: (see below)"

        $seg=$line.Substring([Math]::Max(0,$line.Length/2-6),[Math]::Min(12,$line.Length-[Math]::Max(0,$line.Length/2-6)))
        $sb=New-Object System.Text.StringBuilder
        foreach($ch in $seg.ToCharArray()){
            if([int][char]$ch -gt 127){ $sb.Append(('{0:X4} ' -f [int][char]$ch)) | Out-Null }
        }
        Write-Host "    local >127: $($sb.ToString())"
    }

    Write-Host "  lines with non-ascii: $shown+"
}