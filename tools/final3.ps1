$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'
$bk=Join-Path $env:USERPROFILE ("qcfood-backup\f3-"+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $bk -Force|Out-Null
foreach($f in 'Pages\LibraryPage.xaml','Pages\LibraryPage.xaml.cs','Pages\EntryPage.xaml.cs','Pages\IconGalleryPage.xaml'){Copy-Item "$r\$f" $bk -Force}
Write-Host "backup $bk" -ForegroundColor DarkGray

Write-Host '[1] SetLabels in LibraryPage' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'FoodsToggle\.SetLabels'){
    $t=$t.Replace(@'
        InitializeComponent();
        BindingContext = this;
'@,@'
        InitializeComponent();
        BindingContext = this;

        FoodsToggle.SetLabels("Ingredients", "Recipes");
        LogCookedToggle.SetLabels("Raw", "Cooked");
'@)
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  FoodsToggle.SetLabels: $(([regex]::Matches($t,'FoodsToggle\.SetLabels')).Count)"

Write-Host '[2] SetLabels in EntryPage' -ForegroundColor Cyan
$p="$r\Pages\EntryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'EditMealToggle\.SetLabels'){
    $t=$t.Replace(@'
        EnergyBar.Drawable = _energyBar;
'@,@'
        EditCookedToggle.SetLabels("Raw", "Cooked");
        EditMealToggle.SetLabels("Breakfast", "Lunch", "Dinner");

        EnergyBar.Drawable = _energyBar;
'@)
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  EditMealToggle.SetLabels: $(([regex]::Matches($t,'EditMealToggle\.SetLabels')).Count)"

Write-Host '[3] Add label becomes a Border, not a Button' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
[xml]$d=Get-Content $p -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)

$btn=$d.SelectSingleNode("//*[@Clicked='OnAddLabelClicked']")
if($btn){
    $border=$d.CreateElement('Border','','http://schemas.microsoft.com/dotnet/2021/maui')
    $border.SetAttribute('Grid.Column','1')
    $border.SetAttribute('WidthRequest','34')
    $border.SetAttribute('HeightRequest','34')
    $border.SetAttribute('BackgroundColor','{StaticResource QC_AccentSoft}')
    $border.SetAttribute('StrokeThickness','0')
    $border.SetAttribute('StrokeShape','RoundRectangle 17')
    $border.SetAttribute('Padding','0')
    $border.SetAttribute('VerticalOptions','Center')

    $gr=$d.CreateElement('Border','GestureRecognizers','http://schemas.microsoft.com/dotnet/2021/maui')
    $tap=$d.CreateElement('TapGestureRecognizer','','http://schemas.microsoft.com/dotnet/2021/maui')
    $tap.SetAttribute('Tapped','OnAddLabelTapped')
    $gr.AppendChild($tap) | Out-Null
    $border.AppendChild($gr) | Out-Null

    $lbl=$d.CreateElement('Label','','http://schemas.microsoft.com/dotnet/2021/maui')
    $lbl.SetAttribute('Text','+')
    $lbl.SetAttribute('FontSize','19')
    $lbl.SetAttribute('FontAttributes','Bold')
    $lbl.SetAttribute('TextColor','{StaticResource QC_Accent}')
    $lbl.SetAttribute('HorizontalOptions','Center')
    $lbl.SetAttribute('VerticalOptions','Center')
    $border.AppendChild($lbl) | Out-Null

    $btn.ParentNode.ReplaceChild($border,$btn) | Out-Null
    $d.Save($p)
    '  replaced with Border'
} else { '  NOT FOUND' }

Write-Host '[4] OnAddLabelTapped handler' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
if($t -notmatch 'OnAddLabelTapped'){
    $t=$t.Replace('    private async void OnAddLabelClicked(object sender, EventArgs e)',
                  '    private void OnAddLabelTapped(object sender, TappedEventArgs e) => OnAddLabelClicked(sender, EventArgs.Empty);'+"`n"+'    private async void OnAddLabelClicked(object sender, EventArgs e)')
    [IO.File]::WriteAllText($p,$t,$enc)
}
Write-Host "  handler: $(([regex]::Matches($t,'OnAddLabelTapped')).Count)"

Write-Host '[5] icons to the top of the gallery' -ForegroundColor Cyan
$p="$r\Pages\IconGalleryPage.xaml"
[xml]$d=Get-Content $p -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)

$icons=$null
foreach($b in $d.SelectNodes('//*[local-name()="Border"]')){
    $lab=$b.SelectSingleNode('.//*[local-name()="Label"][@Text="Icons"]')
    if($lab){ $icons=$b; break }
}
if($icons){
    $stack=$icons.ParentNode
    $copy=$icons.CloneNode($true)
    [void]$stack.RemoveChild($icons)
    if($stack.FirstChild){ $stack.InsertBefore($copy,$stack.FirstChild) | Out-Null }
    else { $stack.AppendChild($copy) | Out-Null }

    $title=$copy.SelectSingleNode('.//*[local-name()="Label"][@Text="Icons"]')
    if($title){ $title.SetAttribute('Text','Icons and where they are used') }

    $d.Save($p)
    '  moved to top'
} else { '  icons card NOT FOUND' }

Write-Host '[6] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 10
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host '[7] install and launch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"