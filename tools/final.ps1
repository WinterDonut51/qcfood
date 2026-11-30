$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)
$xs='http://schemas.microsoft.com/winfx/2009/xaml'
$bk=Join-Path $env:USERPROFILE ("qcfood-backup\final-"+(Get-Date -Format 'yyyyMMdd-HHmmss'))
New-Item -ItemType Directory -Path $bk -Force|Out-Null
Copy-Item "$r\Pages\LibraryPage.xaml" $bk -Force
Copy-Item "$r\Pages\LibraryPage.xaml.cs" $bk -Force
Copy-Item "$r\Pages\EntryPage.xaml" $bk -Force
Copy-Item "$r\Pages\EntryPage.xaml.cs" $bk -Force
Write-Host "backup $bk" -ForegroundColor DarkGray

Write-Host '[1] SlidingSegments control' -ForegroundColor Cyan
$cs = @'
using Microsoft.Maui.Controls.Shapes;

namespace QCFood.Controls;

public sealed class SlidingSegments : ContentView
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");
    private static readonly Color Edge = Color.FromArgb("#E2E8F0");

    private readonly Grid _grid = new();
    private readonly Border _thumb;
    private Label[] _labels = Array.Empty<Label>();
    private int _selected;
    private bool _ready;

    public event EventHandler? SelectionChanged;

    public SlidingSegments()
    {
        _grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

        _thumb = new Border
        {
            BackgroundColor = Colors.White,
            StrokeThickness = 1,
            Stroke = Edge,
            StrokeShape = new RoundRectangle { CornerRadius = 9 },
            Padding = 0,
            IsVisible = false
        };

        Content = new Border
        {
            BackgroundColor = Colors.Transparent,
            StrokeThickness = 1,
            Stroke = Edge,
            StrokeShape = new RoundRectangle { CornerRadius = 11 },
            Padding = new Thickness(3),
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

        _selected = index;

        for (var i = 0; i < _labels.Length; i++)
        {
            var on = i == index;
            _labels[i].TextColor = on ? Ink : Muted;
            _labels[i].FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
        }

        Place(animate);
        SelectionChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Place(bool animate)
    {
        if (!_ready || _labels.Length == 0) return;

        var width = _grid.Width;
        if (width <= 0) return;

        var column = width / _labels.Length;
        _thumb.WidthRequest = column;

        var target = _selected * column;

        if (animate && _thumb.TranslationX != 0)
        {
            _ = _thumb.TranslateTo(target, 0, 160, Easing.CubicOut);
        }
        else
        {
            _thumb.TranslationX = target;
        }
    }
}
'@
[IO.File]::WriteAllText("$r\Controls\SlidingSegments.cs",$cs,$enc)

Write-Host '[2] library and entry xaml' -ForegroundColor Cyan

function ReplaceSegments($doc,$ns,$segmentName,$newName){
    $seg=$doc.SelectSingleNode("//*[@x:Name='$segmentName']",$ns)
    if(-not $seg){ return $false }
    $grid=$seg.ParentNode
    if(-not $grid -or $grid.LocalName -ne 'Grid'){ return $false }
    $track=$grid
    if($grid.ParentNode -and $grid.ParentNode.LocalName -eq 'Border'){ $track=$grid.ParentNode }
    $parent=$track.ParentNode
    if(-not $parent){ return $false }

    $el=$doc.CreateElement('controls','SlidingSegments','clr-namespace:QCFood.Controls')
    $el.SetAttribute('Name',$xs,$newName)
    foreach($a in 'Grid.Column','Grid.Row','Margin','HorizontalOptions','VerticalOptions'){
        $v=$track.GetAttribute($a)
        if($v){ $el.SetAttribute($a,$v) }
    }
    $parent.ReplaceChild($el,$track) | Out-Null
    return $true
}

foreach($f in 'Pages\LibraryPage.xaml','Pages\EntryPage.xaml'){
    $p=Join-Path $r $f
    [xml]$d=Get-Content $p -Raw
    $ns=New-Object System.Xml.XmlNamespaceManager($d.NameTable)
    $ns.AddNamespace('x',$xs)

    $root=$d.DocumentElement
    if(-not $root.GetAttribute('xmlns:controls')){
        $root.SetAttribute('xmlns:controls','clr-namespace:QCFood.Controls')
    }

    $a=ReplaceSegments $d $ns 'FoodsSeg' 'FoodsToggle'
    $b=ReplaceSegments $d $ns 'LogRawSeg' 'LogCookedToggle'
    $c=ReplaceSegments $d $ns 'EditRawSeg' 'EditCookedToggle'
    $e=ReplaceSegments $d $ns 'EditMealBreakfastSeg' 'EditMealToggle'

    $d.Save($p)
    Write-Host "  $f  foods=$a log=$b edit=$c meal=$e"
}

Write-Host '[3] library code-behind' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)

$t=[regex]::Replace($t,'(?s)    private void SetMode\(bool foodMode\)\s*\{.*?\n    \}','    private void SetMode(bool foodMode)
    {
        IsFoodMode = foodMode;
        FoodsToggle.SelectedIndex = foodMode ? 0 : 1;
        RenderChips();
        Rebuild();
    }')

$t=[regex]::Replace($t,'(?s)    private void ApplyLogSegmentState\(\)\s*\{.*?\n    \}','    private void ApplyLogSegmentState()
    {
        LogCookedToggle.SelectedIndex = _logCooked ? 1 : 0;
    }')

$t=$t.Replace('        FoodsSeg','        //FoodsSeg')
$t=$t.Replace('        RecipesSeg','        //RecipesSeg')
$t=$t.Replace('        LogRawSeg','        //LogRawSeg')
$t=$t.Replace('        LogCookedSeg','        //LogCookedSeg')

[IO.File]::WriteAllText($p,$t,$enc)
Write-Host "  FoodsToggle refs: $(([regex]::Matches($t,'FoodsToggle')).Count)"

Write-Host '[4] entry code-behind' -ForegroundColor Cyan
$p="$r\Pages\EntryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)

$t=[regex]::Replace($t,'(?s)    private void ApplyEditSegments\(\)\s*\{.*?\n    \}','    private void ApplyEditSegments()
    {
        EditCookedToggle.SelectedIndex = _editCooked ? 1 : 0;

        EditMealToggle.SelectedIndex = _editMeal switch
        {
            MealCategory.Breakfast => 0,
            MealCategory.Lunch => 1,
            _ => 2
        };
    }')

$t=[regex]::Replace($t,'(?s)    private void PaintMealSegment\(.*?\n    \}\r?\n','')

[IO.File]::WriteAllText($p,$t,$enc)
Write-Host "  EditMealToggle refs: $(([regex]::Matches($t,'EditMealToggle')).Count)"

Write-Host '[5] label manager: 011 becomes a round plus' -ForegroundColor Cyan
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
    $add.SetAttribute('VerticalOptions','Center')
    $d.Save($p)
    '  plus applied'
}

Write-Host '[6] label manager rows: pencil and cross chips' -ForegroundColor Cyan
$p="$r\Pages\LibraryPage.xaml.cs"
$t=[IO.File]::ReadAllText($p)
$i=$t.IndexOf('            if (!category.IsSystem)')
$j=$t.IndexOf('            var row = new Border')
if($i -ge 0 -and $j -gt $i){
    $block=@'
            if (!category.IsSystem)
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

'@
    $t=$t.Substring(0,$i)+$block+$t.Substring($j)
    [IO.File]::WriteAllText($p,$t,$enc)
    '  chips applied'
}

Write-Host '[7] gallery rewrite' -ForegroundColor Cyan
$x = @'
<?xml version="1.0" encoding="utf-8" ?>
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:shapes="clr-namespace:Microsoft.Maui.Controls.Shapes;assembly=Microsoft.Maui.Controls"
             xmlns:controls="clr-namespace:QCFood.Controls"
             x:Class="QCFood.Pages.IconGalleryPage"
             Shell.NavBarIsVisible="False"
             Title="Icons"
             BackgroundColor="{StaticResource QC_PageBackground}">
  <Grid RowDefinitions="Auto,*">
    <Grid ColumnDefinitions="Auto,*" Padding="16,10,16,4">
      <Border WidthRequest="34" HeightRequest="34" BackgroundColor="Transparent" StrokeThickness="0" Padding="0" VerticalOptions="Center">
        <Border.GestureRecognizers><TapGestureRecognizer Tapped="OnBackTapped" /></Border.GestureRecognizers>
        <Label Text="&#8249;" FontSize="28" HorizontalOptions="Center" VerticalOptions="Center" TextColor="{StaticResource QC_Accent}" />
      </Border>
      <Label Grid.Column="1" Text="Controls and icons" FontSize="21" FontAttributes="Bold" VerticalTextAlignment="Center" TextColor="{StaticResource QC_TextPrimary}" />
    </Grid>
    <ScrollView Grid.Row="1">
      <VerticalStackLayout Padding="16,4,16,32" Spacing="14">

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="6">
            <Label Text="Buttons" Style="{StaticResource QC_H2}" />
            <Label Text="Full width, 38 high, r12, font 14, squeeze on press. 001 to 008, then 013 to 018." Style="{StaticResource QC_Caption}" />
            <Button Text="Add" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" Margin="0,6,0,0" />
            <Label Text="001 full width &#215; 38   Add. Library add sheet, Entry edit sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Cancel" Style="{StaticResource QC_ButtonGhost}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="002 full width &#215; 38   Cancel. Same two sheets." Style="{StaticResource QC_Caption}" />
            <Button Text="Save" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="003 full width &#215; 38   Save. Ingredient form." Style="{StaticResource QC_Caption}" />
            <Button Text="Delete" Style="{StaticResource QC_ButtonGhost}" TextColor="{StaticResource QC_Danger}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="004 full width &#215; 38   Delete. Ingredient form." Style="{StaticResource QC_Caption}" />
            <Button Text="Add, disabled" Style="{StaticResource QC_ButtonPrimary}" IsEnabled="False" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="005 full width &#215; 38, disabled   Style state only." Style="{StaticResource QC_Caption}" />
            <Button Text="Add, no key" Style="{StaticResource QC_ButtonPrimary}" BackgroundColor="{StaticResource QC_Track}" TextColor="{StaticResource QC_TextSecondary}" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="006 full width &#215; 38, grey fill   Entry FAB before an AI key." Style="{StaticResource QC_Caption}" />
            <Button Text="Today" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="007 full width &#215; 38   Today. Calendar sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Close" Style="{StaticResource QC_ButtonGhost}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="008 full width &#215; 38   Close. Calendar sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Save recipe" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" Margin="0,6,0,0" />
            <Label Text="013 full width &#215; 38   Save recipe. Recipe editor." Style="{StaticResource QC_Caption}" />
            <Button Text="Delete recipe" Style="{StaticResource QC_ButtonGhost}" TextColor="{StaticResource QC_Danger}" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="014 full width &#215; 38   Delete recipe, only when editing." Style="{StaticResource QC_Caption}" />
            <Button Text="Log all ingredients" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="015 full width &#215; 38   Recipe detail sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Remove sample data" Style="{StaticResource QC_ButtonGhost}" TextColor="{StaticResource QC_Danger}" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="016 full width &#215; 38   Remove sample data. Profile." Style="{StaticResource QC_Caption}" />
            <Button Text="Open Profile" Style="{StaticResource QC_ButtonPrimary}" WidthRequest="200" HorizontalOptions="Center" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="017 200 &#215; 38   Open Profile. Assistant." Style="{StaticResource QC_Caption}" />
            <Button Text="Done" Style="{StaticResource QC_ButtonGhost}" HorizontalOptions="Start" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="018 auto &#215; 38   Done. Ingredient picker." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="10">
            <Label Text="Label manager chips" Style="{StaticResource QC_H2}" />
            <Label Text="012 rename, 019 remove, 020 add. All three are in the app." Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="16" Margin="0,6,0,0">
              <VerticalStackLayout Spacing="3">
                <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                  <Image Source="pencil.png" WidthRequest="18" HeightRequest="18" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="012" FontSize="10" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalTextAlignment="Center" />
                <Label Text="rename" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
              <VerticalStackLayout Spacing="3">
                <Border BackgroundColor="#FBE4E4" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                  <Label Text="&#215;" FontSize="20" FontAttributes="Bold" TextColor="{StaticResource QC_Danger}" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="019" FontSize="10" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalTextAlignment="Center" />
                <Label Text="remove" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
              <VerticalStackLayout Spacing="3">
                <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                  <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="020" FontSize="10" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalTextAlignment="Center" />
                <Label Text="add" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
            </HorizontalStackLayout>
            <Label Text="Bag keeps no chips: it cannot be renamed or removed." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Label chips" Style="{StaticResource QC_H2}" />
            <Label Text="Each chip grows to its text. Display capped at 8 letters, edit window 20." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="ChipHost" Wrap="Wrap" Direction="Row" />
            <Label Text="201 content &#215; 26, r15, pad 9,5   Library filter row. Tap to toggle." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="FormChipHost" Wrap="Wrap" Direction="Row" />
            <Label Text="202 content &#215; 30, r15, pad 11,6   Ingredient form." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="10">
            <Label Text="Sliding toggles" Style="{StaticResource QC_H2}" />
            <Label Text="One control, one thumb that slides. 101, 102 and 103 are the same component." Style="{StaticResource QC_Caption}" />
            <controls:SlidingSegments x:Name="TogToggle" />
            <Label Text="101 Library Ingredients and Recipes." Style="{StaticResource QC_Caption}" />
            <controls:SlidingSegments x:Name="RawToggle" />
            <Label Text="102 Raw and Cooked. Both sheets." Style="{StaticResource QC_Caption}" />
            <controls:SlidingSegments x:Name="MealToggle" />
            <Label Text="103 Breakfast, Lunch, Dinner. Entry edit sheet." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Unit toggle" Style="{StaticResource QC_H2}" />
            <Grid x:Name="UnitHost" ColumnSpacing="8" HorizontalOptions="Start" />
            <Label Text="104 &#216;34, r17, bold 13   g and ml. Add sheet and ingredient form." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Round icons, chevrons, tile" Style="{StaticResource QC_H2}" />
            <HorizontalStackLayout Spacing="10">
              <Border WidthRequest="36" HeightRequest="36" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 18" Padding="0">
                <Image Source="pencil.png" WidthRequest="17" HeightRequest="17" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
              <Border WidthRequest="36" HeightRequest="36" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 18" Padding="0">
                <Label Text="+" FontSize="20" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
              <Border WidthRequest="36" HeightRequest="36" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 18" Padding="0">
                <Image Source="tab_library.png" WidthRequest="16" HeightRequest="16" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
              <Border WidthRequest="58" HeightRequest="58" StrokeThickness="0" StrokeShape="RoundRectangle 29" BackgroundColor="{StaticResource QC_Accent}" Margin="8,0,0,0">
                <Image Source="fab_assistant.png" WidthRequest="24" HeightRequest="24" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
            </HorizontalStackLayout>
            <Label Text="301 &#216;36 icon 17 / 302 &#216;36 glyph 20 / 303 &#216;36 icon 16 / 304 &#216;58 icon 24" Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="10" Margin="0,6,0,0">
              <Border WidthRequest="22" HeightRequest="22" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 11" Padding="0">
                <Label Text="+" FontSize="14" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
              <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 8" Padding="6,2" VerticalOptions="Center">
                <Label Text="x2" FontSize="10" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" />
              </Border>
              <Border WidthRequest="30" HeightRequest="30" BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 15" Padding="0">
                <Label Text="+" FontSize="17" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
              </Border>
            </HorizontalStackLayout>
            <Label Text="305 &#216;22 / 306 auto &#215; 16 r8 / 307 &#216;30" Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="14" Margin="0,6,0,0">
              <Label Text="&#8249;" FontSize="28" TextColor="{StaticResource QC_Accent}" VerticalOptions="Center" />
              <Label Text="&#8250;" FontSize="28" TextColor="{StaticResource QC_TextSecondary}" VerticalOptions="Center" />
              <Label Text="&#8249;" FontSize="22" TextColor="{StaticResource QC_Accent}" VerticalOptions="Center" />
            </HorizontalStackLayout>
            <Label Text="308 glyph 28, Entry day nav / 309 glyph 22, History range nav" Style="{StaticResource QC_Caption}" />
            <Border BackgroundColor="{StaticResource QC_White}" Stroke="{StaticResource QC_CardBorder}" StrokeThickness="1" StrokeShape="RoundRectangle 12" Padding="5" WidthRequest="76" HorizontalOptions="Start" Margin="0,6,0,0">
              <VerticalStackLayout Spacing="2">
                <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 8" HeightRequest="40">
                  <Label Text="F" FontSize="16" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="Finest Mashing Potatoes" FontSize="9" MaxLines="2" LineBreakMode="TailTruncation" HorizontalTextAlignment="Center" />
                <Label Text="150 g" FontSize="8" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
            </Border>
            <Label Text="310 76 wide, banner 40, name 9, amount 8" Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Icons" Style="{StaticResource QC_H2}" />
            <Label Text="601 and 602 in a soft circle. 603 to 606 are the tab bar, coloured by Shell." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="ImageHost" Wrap="Wrap" Direction="Row" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Fields" Style="{StaticResource QC_H2}" />
            <Entry Style="{StaticResource QC_Entry}" Placeholder="New label name" MaxLength="20" />
            <Label Text="401 full width &#215; 44   Profile targets, label manager." Style="{StaticResource QC_Caption}" />
            <Grid ColumnDefinitions="66,*" ColumnSpacing="8" RowDefinitions="Auto,Auto,Auto">
              <Label Grid.Row="0" Text="Amount" FontSize="12" TextColor="{StaticResource QC_TextSecondary}" VerticalOptions="Center" Margin="0,4,0,4" />
              <Entry Grid.Row="0" Grid.Column="1" Keyboard="Numeric" FontSize="13" BackgroundColor="Transparent" TextColor="{StaticResource QC_TextPrimary}" HeightRequest="34" />
              <BoxView Grid.Row="1" Grid.ColumnSpan="2" HeightRequest="1" Color="#EDF1F5" VerticalOptions="Start" />
              <Label Grid.Row="2" Text="Servings" FontSize="12" TextColor="{StaticResource QC_TextSecondary}" VerticalOptions="Center" Margin="0,4,0,4" />
              <Entry Grid.Row="2" Grid.Column="1" Keyboard="Numeric" FontSize="13" BackgroundColor="Transparent" TextColor="{StaticResource QC_TextPrimary}" HeightRequest="34" />
            </Grid>
            <Label Text="402 inline &#215; 34, 1 dip hairline between rows" Style="{StaticResource QC_Caption}" />
            <Grid ColumnDefinitions="*,140" ColumnSpacing="10">
              <Label Text="Week starts on" Style="{StaticResource QC_Body}" VerticalOptions="Center" />
              <Picker Grid.Column="1" Title="Monday" />
            </Grid>
            <Label Text="403 auto &#215; 44   Profile week start." Style="{StaticResource QC_Caption}" />
            <Grid ColumnDefinitions="*,140" ColumnSpacing="10">
              <Label Text="Breakfast ends" Style="{StaticResource QC_Body}" VerticalOptions="Center" />
              <TimePicker Grid.Column="1" Format="h:mm tt" />
            </Grid>
            <Label Text="404 auto &#215; 44   Profile meal windows." Style="{StaticResource QC_Caption}" />
            <SearchBar Placeholder="Search ingredients and recipes" BackgroundColor="{StaticResource QC_White}" CancelButtonColor="{StaticResource QC_Accent}" />
            <Label Text="405 full width &#215; 44   Library search, ingredient picker." Style="{StaticResource QC_Caption}" />
            <Editor HeightRequest="90" FontSize="13" BackgroundColor="{StaticResource QC_White}" TextColor="{StaticResource QC_TextPrimary}" Placeholder="How it is made, or what is in it" />
            <Label Text="406 full width &#215; 90   Recipe method." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Metrics, marks, charts" Style="{StaticResource QC_H2}" />
            <Grid ColumnDefinitions="*,*,*,*" ColumnSpacing="8">
              <VerticalStackLayout Spacing="2"><Label Text="ENERGY" Style="{StaticResource QC_MetricLabel}" /><Label Text="274 kJ" Style="{StaticResource QC_Body}" FontAttributes="Bold" /></VerticalStackLayout>
              <VerticalStackLayout Grid.Column="1" Spacing="2"><Label Text="PROTEIN" Style="{StaticResource QC_MetricLabel}" /><Label Text="1.8 g" Style="{StaticResource QC_Body}" FontAttributes="Bold" /></VerticalStackLayout>
              <VerticalStackLayout Grid.Column="2" Spacing="2"><Label Text="FAT" Style="{StaticResource QC_MetricLabel}" /><Label Text="0.1 g" Style="{StaticResource QC_Body}" FontAttributes="Bold" /></VerticalStackLayout>
              <VerticalStackLayout Grid.Column="3" Spacing="2"><Label Text="CARBS" Style="{StaticResource QC_MetricLabel}" /><Label Text="13.5 g" Style="{StaticResource QC_Body}" FontAttributes="Bold" /></VerticalStackLayout>
            </Grid>
            <Label Text="501 four columns, label 11, value 14 bold" Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="12" Margin="0,6,0,0">
              <Grid WidthRequest="44" HeightRequest="44">
                <shapes:Ellipse Fill="#DFF5E8" Stroke="#12B76A" StrokeThickness="1.6" WidthRequest="32" HeightRequest="32" HorizontalOptions="Center" VerticalOptions="Center" />
                <Label Text="12" FontSize="13" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />
              </Grid>
              <Grid WidthRequest="44" HeightRequest="44">
                <shapes:Ellipse Fill="#FBE4E4" WidthRequest="32" HeightRequest="32" HorizontalOptions="Center" VerticalOptions="Center" />
                <BoxView Color="#D32F2F" WidthRequest="26" HeightRequest="2.4" Rotation="45" HorizontalOptions="Center" VerticalOptions="Center" />
                <BoxView Color="#D32F2F" WidthRequest="26" HeightRequest="2.4" Rotation="-45" HorizontalOptions="Center" VerticalOptions="Center" />
                <Label Text="12" FontSize="13" HorizontalTextAlignment="Center" VerticalTextAlignment="Center" />
              </Grid>
            </HorizontalStackLayout>
            <Label Text="502 &#216;32 under goal / 503 &#216;32 over goal, cross 26" Style="{StaticResource QC_Caption}" />
            <Border BackgroundColor="#15202B" StrokeThickness="0" StrokeShape="RoundRectangle 12" Padding="14,10" Margin="0,6,0,0">
              <Label Text="Added to Dinner &#183; 274 kJ" TextColor="White" FontSize="13" />
            </Border>
            <Label Text="504 full width &#215; auto, r12   Toast." Style="{StaticResource QC_Caption}" />
            <Label Text="3,012 / 13,470 kJ" Style="{StaticResource QC_Caption}" HorizontalTextAlignment="End" Margin="0,6,0,0" />
            <Border BackgroundColor="{StaticResource QC_Track}" StrokeThickness="0" StrokeShape="RoundRectangle 3" HeightRequest="6">
              <GraphicsView x:Name="BarA" HeightRequest="6" />
            </Border>
            <Label Text="18 / 200 g protein" Style="{StaticResource QC_Caption}" HorizontalTextAlignment="End" />
            <Border BackgroundColor="{StaticResource QC_Track}" StrokeThickness="0" StrokeShape="RoundRectangle 3" HeightRequest="6">
              <GraphicsView x:Name="BarB" HeightRequest="6" />
            </Border>
            <Label Text="505 194 &#215; 6, track r3   Entry header bars." Style="{StaticResource QC_Caption}" />
            <GraphicsView x:Name="WeekChart" HeightRequest="150" />
            <Label Text="506 full card &#215; 150   Week chart. History." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="10">
            <Label Text="Ideas" Style="{StaticResource QC_H2}" />
            <Label Text="Twenty candidates, not in the app. Every one is live." Style="{StaticResource QC_Caption}" />
            <Label Text="Small round" Style="{StaticResource QC_Caption}" TextColor="{StaticResource QC_Accent}" />
            <FlexLayout x:Name="IdeaRound" Wrap="Wrap" Direction="Row" />
            <Label Text="Chips" Style="{StaticResource QC_Caption}" TextColor="{StaticResource QC_Accent}" />
            <FlexLayout x:Name="IdeaChip" Wrap="Wrap" Direction="Row" />
            <Label Text="Unit toggle" Style="{StaticResource QC_Caption}" TextColor="{StaticResource QC_Accent}" />
            <FlexLayout x:Name="IdeaUnit" Wrap="Wrap" Direction="Row" />
          </VerticalStackLayout>
        </Border>

      </VerticalStackLayout>
    </ScrollView>
  </Grid>
</ContentPage>
'@
[IO.File]::WriteAllText("$r\Pages\IconGalleryPage.xaml",$x,$enc)

$c = @'
using System.Collections.Generic;
using Microsoft.Maui.Controls.Shapes;
using QCFood.Charts;

namespace QCFood.Pages;

public partial class IconGalleryPage : ContentPage
{
    private static readonly Color Accent = Color.FromArgb("#0072CE");
    private static readonly Color AccentSoft = Color.FromArgb("#E7F1FB");
    private static readonly Color Plain = Color.FromArgb("#FFFFFF");
    private static readonly Color Edge = Color.FromArgb("#E2E8F0");
    private static readonly Color Ink = Color.FromArgb("#15202B");
    private static readonly Color Muted = Color.FromArgb("#5C6B7A");

    private static readonly (string No, string File, string Size, string Where, bool Tab)[] Icons =
    {
        ("601", "fab_assistant.png", "\u00D858", "Entry FAB", false),
        ("602", "pencil.png", "\u00D836", "Library header", false),
        ("603", "tab_entry.png", "26", "tab bar", true),
        ("604", "tab_library.png", "26", "tab bar", true),
        ("605", "tab_history.png", "26", "tab bar", true),
        ("606", "tab_profile.png", "26", "tab bar", true)
    };

    public IconGalleryPage()
    {
        InitializeComponent();

        AddChip("Bag", true, 9, 5);
        AddChip("Drinks", false, 9, 5);
        AddChip("Freezer", false, 9, 5);
        AddChip("Fridge", false, 9, 5);
        AddChip("Meat", false, 9, 5);
        AddChip("Pantry", false, 9, 5);
        AddChip("FrozenDesserts", false, 9, 5);

        FormChipHost.Children.Add(MakeChip("Bag", true, 11, 6));
        FormChipHost.Children.Add(MakeChip("Drinks", false, 11, 6));
        FormChipHost.Children.Add(MakeChip("Fridge", true, 11, 6));

        TogToggle.SetLabels("Ingredients", "Recipes");
        RawToggle.SetLabels("Raw", "Cooked");
        MealToggle.SetLabels("Breakfast", "Lunch", "Dinner");

        Units(UnitHost, 34, 0);

        BuildIcons();
        BuildCharts();
        BuildIdeas();
    }

    private static string Clip(string name) =>
        string.IsNullOrEmpty(name) ? name
        : name.Length <= 8 ? name
        : name.Substring(0, 8) + "\u2026";

    private void AddChip(string text, bool selected, double hpad, double vpad)
    {
        var chip = MakeChip(text, selected, hpad, vpad);
        FlexLayout.SetGrow(chip, 0);
        FlexLayout.SetShrink(chip, 0);
        FlexLayout.SetBasis(chip, FlexBasis.Auto);
        ChipHost.Children.Add(chip);
    }

    private Border MakeChip(string text, bool selected, double hpad, double vpad)
    {
        var label = new Label
        {
            Text = Clip(text),
            FontSize = 12,
            MaxLines = 1,
            TextColor = selected ? Plain : Ink
        };

        var border = new Border
        {
            StrokeThickness = 1,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(hpad, vpad),
            Margin = new Thickness(0, 0, 4, 4),
            BackgroundColor = selected ? Accent : Plain,
            Stroke = selected ? Accent : Edge,
            Content = label
        };

        var on = selected;
        var tap = new TapGestureRecognizer();

        tap.Tapped += (_, _) =>
        {
            on = !on;
            border.BackgroundColor = on ? Accent : Plain;
            border.Stroke = on ? Accent : Edge;
            label.TextColor = on ? Plain : Ink;
        };

        border.GestureRecognizers.Add(tap);
        return border;
    }

    private void Units(Grid host, int size, int active)
    {
        host.ColumnDefinitions.Clear();
        host.Children.Clear();

        var items = new[] { "g", "ml" };
        var borders = new List<Border>();

        for (var i = 0; i < items.Length; i++)
        {
            host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Auto));

            var text = new Label
            {
                Text = items[i],
                FontSize = 13,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            var border = new Border
            {
                WidthRequest = size,
                HeightRequest = size,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = size / 2 },
                Padding = 0,
                Content = text
            };

            Grid.SetColumn(border, i);
            host.Children.Add(border);
            borders.Add(border);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => UnitPaint(borders, index);
            border.GestureRecognizers.Add(tap);
        }

        UnitPaint(borders, active);
    }

    private static void UnitPaint(List<Border> borders, int active)
    {
        for (var i = 0; i < borders.Count; i++)
        {
            var on = i == active;
            borders[i].BackgroundColor = on ? Accent : Plain;
            borders[i].Stroke = on ? Accent : Edge;
            if (borders[i].Content is Label t) t.TextColor = on ? Plain : Muted;
        }
    }

    private void BuildIcons()
    {
        foreach (var icon in Icons)
        {
            var stack = new VerticalStackLayout { Spacing = 3, WidthRequest = 72, Margin = new Thickness(0, 0, 4, 8) };

            var image = new Image
            {
                Source = icon.File,
                Aspect = Aspect.AspectFit,
                WidthRequest = icon.Tab ? 26 : 18,
                HeightRequest = icon.Tab ? 26 : 18,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            };

            if (icon.Tab)
            {
                var box = new Grid { HeightRequest = 44, WidthRequest = 56, BackgroundColor = Plain, HorizontalOptions = LayoutOptions.Center };
                box.Children.Add(image);
                stack.Children.Add(box);
            }
            else
            {
                stack.Children.Add(new Border
                {
                    BackgroundColor = AccentSoft,
                    StrokeThickness = 0,
                    StrokeShape = new RoundRectangle { CornerRadius = 18 },
                    WidthRequest = 36,
                    HeightRequest = 36,
                    HorizontalOptions = LayoutOptions.Center,
                    Padding = 0,
                    Content = image
                });
            }

            stack.Children.Add(new Label { Text = icon.No, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
            stack.Children.Add(new Label { Text = icon.Size, FontSize = 9, TextColor = Ink, HorizontalTextAlignment = TextAlignment.Center });
            stack.Children.Add(new Label { Text = icon.Where, FontSize = 9, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center, LineBreakMode = LineBreakMode.TailTruncation });

            ImageHost.Children.Add(stack);
        }
    }

    private void BuildCharts()
    {
        BarA.Drawable = new ProgressBarDrawable { Fraction = 0.62, Fill = Color.FromArgb("#12B76A") };
        BarB.Drawable = new ProgressBarDrawable { Fraction = 0.09, Fill = Color.FromArgb("#12B76A") };

        WeekChart.Drawable = new WeekBarChartDrawable
        {
            BarColor = Color.FromArgb("#0072CE"),
            Unit = "kJ",
            Values = new double[] { 9200, 11800, 10400, 13200, 8100, 12600, 3012 },
            Targets = new double[] { 13000, 13000, 13000, 13000, 13000, 13500, 13470 },
            DayLetters = new[] { "M", "T", "W", "T", "F", "S", "S" },
            DayNumbers = new[] { "24", "25", "26", "27", "28", "29", "30" },
            BackValue = 11000,
            BackTarget = 13000,
            BackLetter = "S",
            BackNumber = "23",
            SelectedIndex = 6
        };
    }

    private void BuildIdeas()
    {
        Round(IdeaRound, "701", "\u270E", "Rename");
        Round(IdeaRound, "702", "\u00D7", "Remove");
        Round(IdeaRound, "703", "+", "Add");
        Round(IdeaRound, "704", "\u2212", "Decrease");
        Round(IdeaRound, "705", "\u2713", "Confirm");
        Round(IdeaRound, "706", "\u22EF", "More");
        Round(IdeaRound, "707", "\u2605", "Favourite");
        Round(IdeaRound, "708", "\u21BB", "Repeat");

        Pill(IdeaChip, "709", "Bag", "Filled");
        Pill(IdeaChip, "710", "Freezer", "Long text");
        Pill(IdeaChip, "711", "FrozenDe\u2026", "Capped 8");
        Pill(IdeaChip, "712", "x2", "Count");
        Pill(IdeaChip, "713", "New", "Outlined");
        Pill(IdeaChip, "714", "\u00D7", "Remove");

        RoundUnits(IdeaUnit, "715", new[] { "g", "ml" }, 0, "Pair");
        RoundUnits(IdeaUnit, "716", new[] { "g", "ml", "ea" }, 1, "Triple");
        RoundUnits(IdeaUnit, "717", new[] { "1", "2", "3" }, 2, "Serves");
        RoundUnits(IdeaUnit, "718", new[] { "\u2212", "+" }, 0, "Stepper");
        RoundUnits(IdeaUnit, "719", new[] { "raw", "ck" }, 1, "Raw cooked");
        RoundUnits(IdeaUnit, "720", new[] { "kj", "cal" }, 0, "Energy");
    }

    private void Round(FlexLayout host, string no, string glyph, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, WidthRequest = 62, Margin = new Thickness(0, 0, 4, 10) };

        var circle = new Border
        {
            WidthRequest = 34,
            HeightRequest = 34,
            BackgroundColor = AccentSoft,
            StrokeThickness = 0,
            StrokeShape = new RoundRectangle { CornerRadius = 17 },
            Padding = 0,
            HorizontalOptions = LayoutOptions.Center,
            Content = new Label
            {
                Text = glyph,
                FontSize = 17,
                FontAttributes = FontAttributes.Bold,
                TextColor = Accent,
                HorizontalOptions = LayoutOptions.Center,
                VerticalOptions = LayoutOptions.Center
            }
        };

        var tap = new TapGestureRecognizer();
        tap.Tapped += async (_, _) =>
        {
            await circle.ScaleTo(0.92, 80, Easing.CubicIn);
            await circle.ScaleTo(1.0, 260, Easing.SpringOut);
        };
        circle.GestureRecognizers.Add(tap);

        stack.Children.Add(circle);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
    }

    private void Pill(FlexLayout host, string no, string text, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, Margin = new Thickness(0, 0, 6, 10) };

        var border = new Border
        {
            StrokeThickness = 1,
            Stroke = Edge,
            BackgroundColor = Plain,
            StrokeShape = new RoundRectangle { CornerRadius = 15 },
            Padding = new Thickness(9, 5),
            HorizontalOptions = LayoutOptions.Start,
            Content = new Label { Text = text, FontSize = 12, TextColor = Ink, MaxLines = 1 }
        };

        FlexLayout.SetGrow(border, 0);
        FlexLayout.SetShrink(border, 0);
        FlexLayout.SetBasis(border, FlexBasis.Auto);

        stack.Children.Add(border);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
    }

    private void RoundUnits(FlexLayout host, string no, string[] items, int active, string caption)
    {
        var stack = new VerticalStackLayout { Spacing = 3, Margin = new Thickness(0, 0, 8, 10) };
        var row = new HorizontalStackLayout { Spacing = 4 };
        var borders = new List<Border>();

        for (var i = 0; i < items.Length; i++)
        {
            var text = new Label
            {
                Text = items[i],
                FontSize = 12,
                FontAttributes = FontAttributes.Bold,
                HorizontalTextAlignment = TextAlignment.Center,
                VerticalTextAlignment = TextAlignment.Center
            };

            var border = new Border
            {
                WidthRequest = 34,
                HeightRequest = 34,
                StrokeThickness = 1,
                StrokeShape = new RoundRectangle { CornerRadius = 17 },
                Padding = 0,
                Content = text
            };

            borders.Add(border);
            row.Children.Add(border);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => UnitPaint(borders, index);
            border.GestureRecognizers.Add(tap);
        }

        stack.Children.Add(row);
        stack.Children.Add(new Label { Text = no, FontSize = 10, FontAttributes = FontAttributes.Bold, TextColor = Accent, HorizontalTextAlignment = TextAlignment.Center });
        stack.Children.Add(new Label { Text = caption, FontSize = 8, TextColor = Muted, HorizontalTextAlignment = TextAlignment.Center });

        host.Children.Add(stack);
        UnitPaint(borders, active);
    }

    private void OnFxSqueezeDown(object sender, EventArgs e)
    {
        if (sender is VisualElement v) _ = v.ScaleTo(0.92, 80, Easing.CubicIn);
    }

    private void OnFxSqueezeUp(object sender, EventArgs e)
    {
        if (sender is VisualElement v) _ = v.ScaleTo(1.0, 260, Easing.SpringOut);
    }

    private async void OnBackTapped(object sender, TappedEventArgs e)
    {
        await Shell.Current.GoToAsync("..");
    }
}
'@
[IO.File]::WriteAllText("$r\Pages\IconGalleryPage.xaml.cs",$c,$enc)
Write-Host '  gallery written'

Write-Host '[8] building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$bk\build.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 10
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};Write-Host "log $l";exit 1}

Write-Host '[9] install and launch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"

Write-Host '[10] pushing' -ForegroundColor Cyan
cmd /c "cd /d $r && git add -A Pages Controls && git commit -m ""feat: sliding segmented control, 019/020 chips, chip sizing"" && git push"
cmd /c "cd /d $r && git rev-parse --short HEAD"