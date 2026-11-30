$ErrorActionPreference='Continue'
$r='C:\Users\Walter\source\repos\QCFood'
$adb='C:\Program Files (x86)\Android\android-sdk\platform-tools\adb.exe'
$pk='com.qcfood.tracker'
$enc=New-Object System.Text.UTF8Encoding($false)

$x=@'
<?xml version="1.0" encoding="utf-8" ?>
<ContentPage xmlns="http://schemas.microsoft.com/dotnet/2021/maui"
             xmlns:x="http://schemas.microsoft.com/winfx/2009/xaml"
             xmlns:shapes="clr-namespace:Microsoft.Maui.Controls.Shapes;assembly=Microsoft.Maui.Controls"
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
            <Label Text="One geometry for all eight: full width, 38 high, r12, font 14, squeeze and settle." Style="{StaticResource QC_Caption}" />
            <Button Text="Add" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" Margin="0,6,0,0" />
            <Label Text="001  full width &#215; 38, r12   Add. Library add sheet, Entry edit sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Cancel" Style="{StaticResource QC_ButtonGhost}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="002  full width &#215; 38, r12   Cancel. Same two sheets." Style="{StaticResource QC_Caption}" />
            <Button Text="Save" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="003  full width &#215; 38, r12   Save. Ingredient form." Style="{StaticResource QC_Caption}" />
            <Button Text="Delete" Style="{StaticResource QC_ButtonGhost}" TextColor="{StaticResource QC_Danger}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="004  full width &#215; 38, r12   Delete. Ingredient form." Style="{StaticResource QC_Caption}" />
            <Button Text="Add, disabled" Style="{StaticResource QC_ButtonPrimary}" IsEnabled="False" HeightRequest="38" CornerRadius="12" FontSize="14" />
            <Label Text="005  full width &#215; 38, r12, disabled   Style state only." Style="{StaticResource QC_Caption}" />
            <Button Text="Add, no key" Style="{StaticResource QC_ButtonPrimary}" BackgroundColor="{StaticResource QC_Track}" TextColor="{StaticResource QC_TextSecondary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="006  full width &#215; 38, r12, grey fill   Entry FAB before an AI key exists." Style="{StaticResource QC_Caption}" />
            <Button Text="Today" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="007  full width &#215; 38, r12   Today. Calendar sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Close" Style="{StaticResource QC_ButtonGhost}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="008  full width &#215; 38, r12   Close. Calendar sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Save recipe" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" Margin="0,6,0,0" />
            <Label Text="013  full width &#215; 38   Save recipe. Recipe editor." Style="{StaticResource QC_Caption}" />
            <Button Text="Log all ingredients" Style="{StaticResource QC_ButtonPrimary}" HeightRequest="38" CornerRadius="12" FontSize="14" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="015  full width &#215; 38   Recipe detail sheet." Style="{StaticResource QC_Caption}" />
            <Button Text="Done" Style="{StaticResource QC_ButtonGhost}" HeightRequest="38" CornerRadius="12" FontSize="14" HorizontalOptions="Start" Pressed="OnFxSqueezeDown" Released="OnFxSqueezeUp" />
            <Label Text="018  auto &#215; 38   Closes the ingredient picker." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Label manager chips" Style="{StaticResource QC_H2}" />
            <Label Text="012 replaces 009 and 010. The cross and plus are proposals, marked none." Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="14" Margin="0,6,0,0">
              <VerticalStackLayout Spacing="3">
                <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                  <Image Source="pencil.png" WidthRequest="18" HeightRequest="18" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="012" FontSize="10" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalTextAlignment="Center" />
                <Label Text="rename" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
              <VerticalStackLayout Spacing="3">
                <Border StrokeThickness="1.5" Stroke="#C3CDD8" StrokeDashArray="4,3" StrokeShape="RoundRectangle 19" BackgroundColor="Transparent" Padding="2" WidthRequest="38" HeightRequest="38">
                  <Border BackgroundColor="#FBE4E4" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                    <Label Text="&#215;" FontSize="20" FontAttributes="Bold" TextColor="{StaticResource QC_Danger}" HorizontalOptions="Center" VerticalOptions="Center" />
                  </Border>
                </Border>
                <Label Text="new" FontSize="10" FontAttributes="Bold" TextColor="#C3CDD8" HorizontalTextAlignment="Center" />
                <Label Text="none" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
              <VerticalStackLayout Spacing="3">
                <Border StrokeThickness="1.5" Stroke="#C3CDD8" StrokeDashArray="4,3" StrokeShape="RoundRectangle 19" BackgroundColor="Transparent" Padding="2" WidthRequest="38" HeightRequest="38">
                  <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 17" WidthRequest="34" HeightRequest="34" Padding="0">
                    <Label Text="+" FontSize="19" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
                  </Border>
                </Border>
                <Label Text="new" FontSize="10" FontAttributes="Bold" TextColor="#C3CDD8" HorizontalTextAlignment="Center" />
                <Label Text="none" FontSize="9" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
            </HorizontalStackLayout>
            <Button Text="Add label" Style="{StaticResource QC_ButtonGhost}" WidthRequest="70" HeightRequest="34" FontSize="12" HorizontalOptions="Start" Margin="0,4,0,0" />
            <Label Text="011  stays, it pairs with the text entry." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Label chips" Style="{StaticResource QC_H2}" />
            <Label Text="Each chip grows to its own text, capped at 8 letters. Edit window accepts 20." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="ChipHost" Wrap="Wrap" Direction="Row" />
            <Label Text="201  content &#215; 26, r15, pad 9,5   Library filter row. Tap to toggle." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="FormChipHost" Wrap="Wrap" Direction="Row" />
            <Label Text="202  content &#215; 30, r15, pad 11,6   Ingredient form labels." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Segmented, one look" Style="{StaticResource QC_H2}" />
            <Label Text="101, 102 and 103 share it: 1 dip border, r9, font 12." Style="{StaticResource QC_Caption}" />
            <Grid x:Name="TogHost" ColumnSpacing="6" />
            <Label Text="101  full width &#215; 33, r9, 1 dip border   Library Ingredients and Recipes." Style="{StaticResource QC_Caption}" />
            <Grid x:Name="RawHost" ColumnSpacing="6" />
            <Label Text="102  full width &#215; 33, r9   Raw and Cooked. Both sheets." Style="{StaticResource QC_Caption}" />
            <Grid x:Name="MealHost" ColumnSpacing="6" />
            <Label Text="103  three equal &#215; 33, r9   Meal choice. Entry edit sheet." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Unit toggle" Style="{StaticResource QC_H2}" />
            <Label Text="One set now, at the 012 size. Bold and centred." Style="{StaticResource QC_Caption}" />
            <Grid x:Name="UnitHost" ColumnSpacing="8" HorizontalOptions="Start" />
            <Label Text="104  &#216;34, r17, bold 13   g and ml. Add sheet and ingredient form." Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Round icons, chevrons, tiles" Style="{StaticResource QC_H2}" />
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
            <Label Text="301 &#216;36 icon 17 / 302 &#216;36 glyph 20 / 303 &#216;36 icon 16 / 304 &#216;58 icon 24 FAB" Style="{StaticResource QC_Caption}" />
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
            <Label Text="305 &#216;22 glyph 14 / 306 auto &#215; 16 r8 / 307 &#216;30 glyph 17" Style="{StaticResource QC_Caption}" />
            <HorizontalStackLayout Spacing="14" Margin="0,6,0,0">
              <Label Text="&#8249;" FontSize="28" TextColor="{StaticResource QC_Accent}" VerticalOptions="Center" />
              <Label Text="&#8250;" FontSize="28" TextColor="{StaticResource QC_TextSecondary}" VerticalOptions="Center" />
              <Label Text="&#8249;" FontSize="22" TextColor="{StaticResource QC_Accent}" VerticalOptions="Center" />
            </HorizontalStackLayout>
            <Label Text="308 34 &#215; 34 tap, glyph 28, Entry / 309 56 &#215; 44 tap, glyph 22, History" Style="{StaticResource QC_Caption}" />
            <Border BackgroundColor="{StaticResource QC_White}" Stroke="{StaticResource QC_CardBorder}" StrokeThickness="1" StrokeShape="RoundRectangle 12" Padding="5" WidthRequest="76" HorizontalOptions="Start" Margin="0,6,0,0">
              <VerticalStackLayout Spacing="2">
                <Border BackgroundColor="{StaticResource QC_AccentSoft}" StrokeThickness="0" StrokeShape="RoundRectangle 8" HeightRequest="40">
                  <Label Text="F" FontSize="16" FontAttributes="Bold" TextColor="{StaticResource QC_Accent}" HorizontalOptions="Center" VerticalOptions="Center" />
                </Border>
                <Label Text="Finest Mashing Potatoes" FontSize="9" MaxLines="2" LineBreakMode="TailTruncation" HorizontalTextAlignment="Center" />
                <Label Text="150 g" FontSize="8" TextColor="{StaticResource QC_TextSecondary}" HorizontalTextAlignment="Center" />
              </VerticalStackLayout>
            </Border>
            <Label Text="310 76 &#215; auto, banner 40, name 9, amount 8" Style="{StaticResource QC_Caption}" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Icons" Style="{StaticResource QC_H2}" />
            <Label Text="601 and 602 sit in a soft circle. 603-606 are the tab bar, coloured by Shell." Style="{StaticResource QC_Caption}" />
            <FlexLayout x:Name="ImageHost" Wrap="Wrap" Direction="Row" />
          </VerticalStackLayout>
        </Border>

        <Border Style="{StaticResource QC_Card}">
          <VerticalStackLayout Spacing="8">
            <Label Text="Fields" Style="{StaticResource QC_H2}" />
            <Entry Style="{StaticResource QC_Entry}" Placeholder="New label name" MaxLength="20" />
            <Label Text="401 full width &#215; 44   Entry. Profile targets, label manager." Style="{StaticResource QC_Caption}" />
            <SearchBar Placeholder="Search ingredients and recipes" BackgroundColor="{StaticResource QC_White}" CancelButtonColor="{StaticResource QC_Accent}" />
            <Label Text="405 full width &#215; 44   SearchBar. Library search, ingredient picker." Style="{StaticResource QC_Caption}" />
            <Editor HeightRequest="90" FontSize="13" BackgroundColor="{StaticResource QC_White}" TextColor="{StaticResource QC_TextPrimary}" Placeholder="How it is made, or what is in it" />
            <Label Text="406 full width &#215; 90   Editor. Recipe method." Style="{StaticResource QC_Caption}" />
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
            <Label Text="501 four equal columns, label 11, value 14 bold" Style="{StaticResource QC_Caption}" />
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
            <Label Text="Twenty candidates, not in the app. Every one is a live control." Style="{StaticResource QC_Caption}" />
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
$chk=[IO.File]::ReadAllText("$r\Pages\IconGalleryPage.xaml")
$bad=0
foreach($ch in $chk.ToCharArray()){ if([int][char]$ch -gt 127){ $bad++ } }
Write-Host "gallery written, non-ascii chars: $bad" -ForegroundColor Cyan

$c=@'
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
        ("603", "tab_entry.png", "icon 26", "tab bar", true),
        ("604", "tab_library.png", "icon 26", "tab bar", true),
        ("605", "tab_history.png", "icon 26", "tab bar", true),
        ("606", "tab_profile.png", "icon 26", "tab bar", true)
    };

    public IconGalleryPage()
    {
        InitializeComponent();

        ChipHost.Children.Add(Chip("Bag", true, 9, 5));
        ChipHost.Children.Add(Chip("Drinks", false, 9, 5));
        ChipHost.Children.Add(Chip("Freezer", false, 9, 5));
        ChipHost.Children.Add(Chip("Fridge", false, 9, 5));
        ChipHost.Children.Add(Chip("Meat", false, 9, 5));
        ChipHost.Children.Add(Chip("Pantry", false, 9, 5));
        ChipHost.Children.Add(Chip("FrozenDesserts", false, 9, 5));

        FormChipHost.Children.Add(Chip("Bag", true, 11, 6));
        FormChipHost.Children.Add(Chip("Drinks", false, 11, 6));
        FormChipHost.Children.Add(Chip("Fridge", true, 11, 6));

        Segment(TogHost, new[] { "Ingredients", "Recipes" }, 0);
        Segment(RawHost, new[] { "Raw", "Cooked" }, 0);
        Segment(MealHost, new[] { "Breakfast", "Lunch", "Dinner" }, 0);

        Units(UnitHost, 34, 0);

        BuildIcons();
        BuildCharts();
        BuildIdeas();
    }

    private static string Clip(string name) =>
        string.IsNullOrEmpty(name) ? name
        : name.Length <= 8 ? name
        : name.Substring(0, 8) + "\u2026";

    private Border Chip(string text, bool selected, double hpad, double vpad)
    {
        var label = new Label
        {
            Text = Clip(text),
            FontSize = 12,
            MaxLines = 1,
            LineBreakMode = LineBreakMode.TailTruncation,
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

    private void Segment(Grid host, string[] labels, int active)
    {
        host.ColumnDefinitions.Clear();
        host.Children.Clear();

        var borders = new List<Border>();

        for (var i = 0; i < labels.Length; i++)
        {
            host.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));

            var text = new Label
            {
                Text = labels[i],
                FontSize = 12,
                HorizontalTextAlignment = TextAlignment.Center
            };

            var border = new Border
            {
                StrokeThickness = 1,
                Stroke = Edge,
                StrokeShape = new RoundRectangle { CornerRadius = 9 },
                Padding = new Thickness(0, 8),
                Content = text
            };

            Grid.SetColumn(border, i);
            host.Children.Add(border);
            borders.Add(border);

            var index = i;
            var tap = new TapGestureRecognizer();
            tap.Tapped += (_, _) => Paint(borders, index);
            border.GestureRecognizers.Add(tap);
        }

        Paint(borders, active);
    }

    private static void Paint(List<Border> borders, int active)
    {
        for (var i = 0; i < borders.Count; i++)
        {
            var on = i == active;
            borders[i].BackgroundColor = on ? Plain : Colors.Transparent;
            borders[i].Stroke = Edge;
            if (borders[i].Content is Label t)
            {
                t.TextColor = on ? Ink : Muted;
                t.FontAttributes = on ? FontAttributes.Bold : FontAttributes.None;
            }
        }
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
        Pill(IdeaChip, "713", "New", "Dashed");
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
Write-Host 'code-behind written' -ForegroundColor Cyan

Write-Host 'building, 70-110 seconds' -ForegroundColor Cyan
$sw=[Diagnostics.Stopwatch]::StartNew()
$l="$env:USERPROFILE\qcfood-backup\gfix.log"
Push-Location $r
cmd /c "dotnet build QCFood.csproj -c Debug -f net10.0-android -p:EmbedAssembliesIntoApk=true > `"$l`" 2>&1"
Pop-Location
Write-Host "  $([math]::Round($sw.Elapsed.TotalSeconds))s exit $LASTEXITCODE"
$err=Select-String $l -Pattern 'error [A-Z]{2}\d+'|Select-Object -First 6
if($err){$err|ForEach-Object{Write-Host $_.Line.Trim() -ForegroundColor Red};exit 1}

Write-Host 'install and relaunch' -ForegroundColor Cyan
$apk=Get-ChildItem "$r\bin\Debug\net10.0-android" -Filter '*Signed.apk' -Recurse|Sort-Object LastWriteTime -Descending|Select-Object -First 1
& $adb install -r $apk.FullName
& $adb shell am force-stop $pk
Start-Sleep -Seconds 1
& $adb shell monkey -p $pk -c android.intent.category.LAUNCHER 1
Write-Host "  total $([math]::Round($sw.Elapsed.TotalSeconds))s"