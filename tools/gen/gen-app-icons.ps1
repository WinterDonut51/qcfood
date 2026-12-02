# Generates Controls/AppIconCatalog.cs from the app icons (601-656) drawn in AppMap.html.
# AppMap.html is only read, never edited. Every SVG element becomes plain path data on a
# 24 x 24 grid, the same conversion as gen-food-icons.ps1. 657 (Snacks, a biscuit with a
# bite out of it) is not in AppMap and is appended here.
$repo = Split-Path (Split-Path $PSScriptRoot -Parent) -Parent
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
$L = New-Object Collections.Generic.List[string]
$L.Add('namespace QCFood.Controls;'); $L.Add('')
$L.Add('/// <summary>')
$L.Add('/// The app icons (601-656, plus 657 Snacks) as path data on a 24 x 24 grid, drawn as 1.8 dp')
$L.Add('/// round strokes by AppIconView. Colour is a fixed nutrient colour, or null for the ink /')
$L.Add('/// main colour chosen by the caller. Generated from AppMap.html by tools/gen/gen-app-icons.ps1.')
$L.Add('/// </summary>')
$L.Add('public static partial class AppIcons'); $L.Add('{')
$L.Add('    public static readonly AppIcon[] All ='); $L.Add('    {')
$count = 0
foreach ($m in [regex]::Matches($html, "(?m)^(6\d\d):\['([^']+)','(.*?)'(?:,'(#[0-9A-Fa-f]{6})')?\],?\s*$")) {
    $id = [int]$m.Groups[1].Value
    $name = $m.Groups[2].Value
    $svg = $m.Groups[3].Value
    $col = if ($m.Groups[4].Success) { '"' + $m.Groups[4].Value + '"' } else { 'null' }
    $filled = if ($svg -match 'fill="#') { 'true' } else { 'false' }
    $L.Add("        new($id, ""$name"", ""$(ToPath $svg)"", $col, $filled),")
    $count++
}
# 657 Snacks: a round biscuit with a bite out of the top right and three chocolate chips.
$L.Add('        new(657, "Snacks", "M 19.73 9.93 A 8 8 0 1 1 13.39 4.12 A 2.6 2.6 0 0 0 16.6 7.4 A 2.6 2.6 0 0 0 19.73 9.93 Z M 8.1 10.5 A .9 .9 0 1 0 9.9 10.5 A .9 .9 0 1 0 8.1 10.5 Z M 12.1 15 A .9 .9 0 1 0 13.9 15 A .9 .9 0 1 0 12.1 15 Z M 14.6 11 A .9 .9 0 1 0 16.4 11 A .9 .9 0 1 0 14.6 11 Z", null, false),')
$count++
$L.Add('    };'); $L.Add('}')
[IO.File]::WriteAllText("$repo\Controls\AppIconCatalog.cs", ($L -join "`r`n") + "`r`n", (New-Object Text.UTF8Encoding($false)))
"app icons written: $count"
