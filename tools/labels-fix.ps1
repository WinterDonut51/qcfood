$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'
$bk=Join-Path $env:USERPROFILE ("qcfood-backup\labels-"+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force
Copy-Item "$r\Pages\LibraryPage.xaml.cs" $bk -Force
Write-Host "backup $bk" -ForegroundColor DarkGray

Write-Host '[1] grey track with a white sliding thumb' -ForegroundColor Cyan
$cs = @'
using Microsoft.Maui.Controls.Shapes;

namespace QCFood.Controls;

public sealed class SlidingSegments : ContentView
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color Track = Color.FromArgb("#F1F4F8");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");

    private const double SegmentHeight = 32;
    private const double Pad = 3;

    private readonly Grid _grid = new();
    private readonly Border _thumb;
    private Label[] _labels = Array.Empty<Label>();
    private int _selected;
    private bool _ready;

    public SlidingSegments()
    {
        HeightRequest = SegmentHeight + Pad * 2;

        _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _thumb = new Border
        {
            BackgroundColor = Colors.White,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            Padding = 0,
            HorizontalOptions = LayoutOptions.Start,
            IsVisible = false
        };

        Content = new Border
        {
            BackgroundColor = Track,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            Padding = new Thickness(Pad),
            Content = _grid
        };

        _grid.SizeChanged += (_, _) => Place(false);
    }

    public int SelectedIndex
    {
        get => _selected;
        set => Select(value, true);
    }

    public void SetLabels(params string[] items)
    {
        _grid.ColumnDefinitions.Clear();
        _grid.Children.Clear();
        _grid.Children.Add(_thumb);

        for (var i = 0; i < items.Length; i++)
            _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _labels = new Label[items.Length];

        for (var i = 0; i < items.Length; i++)
        {
            var label = new Label
            {
                Text = items[i],
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center,
                TextColor = Muted
            };

            Grid.SetColumn(label, i);
            _grid.Children.Add(label);
            _labels[i] = label;

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Select(index, true);
            label.GestureRecognizers.Add(tap);
        }

        _thumb.IsVisible = true;
        _ready = true;
        Select(_selected < items.Length ? _selected : 0, false);
    }

    private void Select(int index, bool animate)
    {
        if (!_ready || index < 0 || index >= _labels.Length) return;

        var changed = index != _selected;
        _selected = index;

        for (var i = 0; i < _labels.Length; i++)
        {
            var on = i == index;
            _labels[i].TextColor = on ? Ink : Muted;
            _labels[i].FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
        }

        Place(animate && changed);
    }

    private void Place(bool animate)
    {
        if (!_ready || _labels.Length == 0) return;

        var width = _grid.Width;
        if (width <= 0) return;

        var column = width / _labels.Length;
        _thumb.WidthRequest = column;
        _thumb.HeightRequest = SegmentHeight;

        var target = _selected * column;

        if (animate && _thumb.TranslationX != target)
        {
            _ = _thumb.TranslateTo(target, 0, 150, Easing.CubicOut);
        }
        else
        {
            _thumb.TranslationX = target;
        }
    }
}
'@
[IO.File]::WriteAllText("$r\Controls\SlidingSegments.cs",$cs,$enc)
Write-Host '  track colour F1F4F8, thumb white r9, height 38'

Write-Host '[2] round plus for Add label' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml"
[xml]$d=Get-Content $p -Raw
$ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
$ns.AddNamespace('x',$xs)

$add=$d.SelectSingleNode("//*[@Clicked='OnAddLabelClicked']")
if($add){
    $add.SetAttribute('Text','+')
    $add.SetAttribute('FontSize','20')
    $add.SetAttribute('FontAttributes','Bold')
    $add.SetAttribute('WidthRequest','34')
    $add.SetAttribute('HeightRequest','34')
    $add.SetAttribute('CornerRadius','17')
    $add.SetAttribute('Padding','0')
    $add.SetAttribute('BackgroundColor','{StaticResource QC_AccentSoft}')
    $add.SetAttribute('TextColor','{StaticResource QC_Accent}')
    $add.SetAttribute('BorderWidth','0')
    $add.SetAttribute('VerticalOptions','Center')
    $add.RemoveAttribute('Style')
    '  plus applied'
} else { '  NOT FOUND' }

Write-Host '[3] taller label panel' -ForegroundColor Cyan
$sv=$d.SelectSingleNode("//ScrollView[@MaximumHeightRequest='520']")
if($sv){
    $sv.SetAttribute('MaximumHeightRequest','640')
    '  height 520 to 640'
} else {
    $all=$d.SelectNodes('//ScrollView')
    foreach($s in $all){ if($s.GetAttribute('MaximumHeightRequest')){ $s.SetAttribute('MaximumHeightRequest','640'); '  height raised' } }
}
$d.Save($p)

Write-Host '[4] Bag renameable, cross only for custom labels' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
$i=$t.IndexOf('            if (!category.IsSystem)')
$j=$t.IndexOf('            var row = new Border')
if($i -ge 0 -and $j -gt $i){
    $block=@'
            {
                var pencil = new Border
                {
                    WidthRequest = 34,
                    HeightRequest = 34,
                    BackgroundColor = Color.FromArgb("#E7F1FB"),
                    StrokeThickness = 0,
                    StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 },
                    Padding = 0,
                    VerticalOptions = LayoutOptions.Center,
                    Content = new Image
                    {
                        Source = "pencil.png",
                        WidthRequest = 18,
                        HeightRequest = 18,
                        HorizontalOptions = LayoutOptions.Center,
                        VerticalOptions = LayoutOptions.Center
                    }
                };

                var pencilTap = new TapGestureRecognizer();
                pencilTap.Tapped += async (_, _) => await RenameLabelAsync(id);
                pencil.GestureRecognizers.Add(pencilTap);

                Grid.SetColumn(pencil, 1);
                rowGrid.Children.Add(pencil);

                if (!category.IsSystem)
                {
                    var cross = new Border
                    {
                        WidthRequest = 34,
                        HeightRequest = 34,
                        BackgroundColor = Color.FromArgb("#FBE4E4"),
                        StrokeThickness = 0,
                        StrokeShape = new Microsoft.Maui.Controls.Shapes.RoundRectangle { CornerRadius = 17 },
                        Padding = 0,
                        VerticalOptions = LayoutOptions.Center,
                        Content = new Label
                        {
                            Text = "\u00D7",
                            FontSize = 20,
                            FontAttributes = FontAttributes.Bold,
                            TextColor = Color.FromArgb("#D32F2F"),
                            HorizontalOptions = LayoutOptions.Center,
                            VerticalOptions = LayoutOptions.Center
                        }
                    };

                    var crossTap = new TapGestureRecognizer();
                    crossTap.Tapped += async (_, _) => await DeleteLabelAsync(id);
                    cross.GestureRecognizers.Add(crossTap);

                    Grid.SetColumn(cross, 2);
                    rowGrid.Children.Add(cross);
                }
            }

'@
    $t=$t.Substring(0,$i)+$block+$t.Substring($j)
    [IO.File]::WriteAllText($p,$t,$enc)
    '  applied'
}

Write-Host '[5] close overlays when adding food' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
$anchor='        if (InsertContext.Meal is not null) SetMode(foodMode: true);'
if($t.Contains($anchor) -and $t -notmatch 'OverlaySweep'){
    $t=$t.Replace($anchor,$anchor+"`n"+'        OverlaySweep();')
    $fn=@'

    private void OverlaySweep()
    {
        LabelOverlay.IsVisible = false;
        RecipeOverlay.IsVisible = false;
        FormOverlay.IsVisible = false;
        LogOverlay.IsVisible = false;
        SearchOverlay.IsVisible = false;
    }

'@
    $t=$t.Replace('    private void Blur()',"    private void Blur()")
    $t=$t.Replace('    protected override bool OnBackButtonPressed()',$fn+'    protected override bool OnBackButtonPressed()')
    [IO.File]::WriteAllText($p,$t,$enc)
    "  sweep added: $(([regex]::Matches($t,'OverlaySweep')).Count) refs"
} else { '  anchor missing or present' }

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