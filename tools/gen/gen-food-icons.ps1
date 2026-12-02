# Generates Services/FoodIconCatalog.cs from the food icons drawn in AppMap.html.
# Every SVG element (path, circle, ellipse, rect) becomes plain path data, numbers
# space-separated so the MAUI geometry parser reads them without ambiguity.
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
. "$PSScriptRoot\icon-keywords.ps1"
$html = [IO.File]::ReadAllText("$repo\AppMap.html")
$inv = [Globalization.CultureInfo]::InvariantCulture
function N([double]$v) { $v.ToString('0.###', $inv) }
# Tokenises path data and spells out the implicit commands SVG allows but the MAUI path
# reader does not: extra pairs after a move are line-tos, and a command letter repeats
# for every further set of numbers ("l 1 2 3 4" -> "l 1 2 l 3 4").
function Norm([string]$d) {
    $tok = [regex]::Matches($d, '[A-Za-z]|-?(?:\d*\.\d+|\d+\.?)') | ForEach-Object { $_.Value }
    $arity = @{ m=2; l=2; h=1; v=1; c=6; s=4; q=4; t=2; a=7; z=0 }
    $out = New-Object Collections.Generic.List[string]
    $cmd = ''; $n = 0
    foreach ($t in $tok) {
        if ($t -match '^[A-Za-z]$') { $cmd = $t; $n = 0; $out.Add($t); continue }
        $k = $arity[$cmd.ToLower()]
        if ($k -gt 0 -and $n -gt 0 -and ($n % $k) -eq 0) {
            if ($cmd -ceq 'm') { $cmd = 'l' } elseif ($cmd -ceq 'M') { $cmd = 'L' }
            $out.Add($cmd)
        }
        $out.Add($t); $n++
    }
    $out -join ' '
}
function Attr($el, $n) { $m = [regex]::Match($el, "\s$n=""([^""]*)"""); if ($m.Success) { [double]::Parse($m.Groups[1].Value, $inv) } else { 0 } }
function Arc2($cx, $cy, $rx, $ry) { "M $(N ($cx-$rx)) $(N $cy) A $(N $rx) $(N $ry) 0 1 0 $(N ($cx+$rx)) $(N $cy) A $(N $rx) $(N $ry) 0 1 0 $(N ($cx-$rx)) $(N $cy) Z" }
function ToPath([string]$svg) {
    $parts = @()
    foreach ($m in [regex]::Matches($svg, '<(path|circle|ellipse|rect)\b[^>]*>')) {
        $el = $m.Value
        switch ($m.Groups[1].Value) {
            'path'    { $parts += Norm ([regex]::Match($el, '\sd="([^"]*)"').Groups[1].Value) }
            'circle'  { $r = Attr $el 'r'; $parts += Arc2 (Attr $el 'cx') (Attr $el 'cy') $r $r }
            'ellipse' { $parts += Arc2 (Attr $el 'cx') (Attr $el 'cy') (Attr $el 'rx') (Attr $el 'ry') }
            'rect'    { $x = Attr $el 'x'; $y = Attr $el 'y'; $w = Attr $el 'width'; $h = Attr $el 'height'; $r = Attr $el 'rx'
                        if ($r -le 0) { $parts += "M $(N $x) $(N $y) H $(N ($x+$w)) V $(N ($y+$h)) H $(N $x) Z" }
                        else { $parts += "M $(N ($x+$r)) $(N $y) H $(N ($x+$w-$r)) A $(N $r) $(N $r) 0 0 1 $(N ($x+$w)) $(N ($y+$r)) V $(N ($y+$h-$r)) A $(N $r) $(N $r) 0 0 1 $(N ($x+$w-$r)) $(N ($y+$h)) H $(N ($x+$r)) A $(N $r) $(N $r) 0 0 1 $(N $x) $(N ($y+$h-$r)) V $(N ($y+$r)) A $(N $r) $(N $r) 0 0 1 $(N ($x+$r)) $(N $y) Z" } }
        }
    }
    $parts -join ' '
}
$cats = 'Fruit','Vegetables','Meat and poultry','Fish and seafood','Dairy and eggs','Bread, grains and cereal','Legumes, nuts and seeds','Meals and takeaway','Snacks and sweets','Drinks and extras'
$L = New-Object Collections.Generic.List[string]
$L.Add('namespace QCFood.Services;'); $L.Add('')
$L.Add('/// <summary>')
$L.Add('/// The 100 food icons (701-800) as path data on a 24 x 24 grid. Body is the inside, filled')
$L.Add('/// once a food is verified; Detail is drawn on top. Keywords are |-separated words that make')
$L.Add('/// FoodIcons.Guess pick the icon. Generated from the shapes in AppMap.html by a script.')
$L.Add('/// </summary>')
$L.Add('public static partial class FoodIcons'); $L.Add('{')
$L.Add('    public static readonly string[] Categories ='); $L.Add('    {')
$L.Add('        ' + (($cats | ForEach-Object { '"' + $_ + '"' }) -join ', ')); $L.Add('    };'); $L.Add('')
$L.Add('    public static readonly FoodIcon[] All ='); $L.Add('    {')
$count = 0
foreach ($m in [regex]::Matches($html, "(?m)^(\d{3}):\['([^']+)','(.*?)','(.*?)'\],?\s*$")) {
    $id = [int]$m.Groups[1].Value
    if ($id -lt 701 -or $id -gt 800) { continue }
    $name = $m.Groups[2].Value
    $kw = ($name.ToLower() + '|' + $extra[$id]).Trim('|')
    $L.Add("        new($id, ""$name"", $([Math]::Floor(($id - 701) / 10)), ""$kw"",")
    $L.Add("            ""$(ToPath $m.Groups[3].Value)"",")
    $L.Add("            ""$(ToPath $m.Groups[4].Value)""),")
    $count++
}
$L.Add('    };'); $L.Add('}')
[IO.File]::WriteAllText("$repo\Services\FoodIconCatalog.cs", ($L -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding($false)))
"icons written: $count"
