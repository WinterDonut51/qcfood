using QCFood.Models;
using QCFood.Services;

namespace QCFood.Controls;

/// <summary>
/// Wraps a tab page's content so it gets the app's own tab bar at the bottom (approach A),
/// the C1 Create sheet and a page-wide Undo bar, without editing each page's XAML. Call
/// once from the page constructor, after InitializeComponent.
/// </summary>
public sealed class TabHost
{
    public QcTabBar Bar { get; }
    public CreateSheet Create { get; }
    public UndoBar Undo { get; }

    private TabHost(QcTabBar bar, CreateSheet create, UndoBar undo)
    {
        Bar = bar; Create = create; Undo = undo;
    }

    public static TabHost Attach(ContentPage page, string route)
    {
        var original = page.Content;
        var bar = new QcTabBar { Active = route };
        var create = new CreateSheet();
        var undo = new UndoBar();

        var root = new Grid
        {
            RowDefinitions = { new(GridLength.Star), new(GridLength.Auto) },
            BackgroundColor = Colors.White
        };
        page.Content = null;
        root.Children.Add(original);

        // The Undo bar sits just above the tab bar, over the page.
        root.Children.Add(undo);

        Grid.SetRow(bar, 1);
        root.Children.Add(bar);

        Grid.SetRowSpan(create, 2);
        root.Children.Add(create);
        page.Content = root;

        bar.CreateTapped += async (_, _) => await create.OpenAsync();

        // Defaults; a page can replace any of these.
        create.LogFood = async () =>
        {
            InsertContext.Set(AppSettings.Instance.MealFor(DateTime.Now));
            await Shell.Current.GoToAsync("//library?sheet=log");
        };
        create.NewIngredient = () => Shell.Current.GoToAsync("//library?sheet=new");
        create.NewRecipe = () => Shell.Current.GoToAsync("recipe-editor");

        return new TabHost(bar, create, undo);
    }

    /// <summary>True when the Create sheet was open and has been closed (phone Back).</summary>
    public bool CloseCreate()
    {
        if (!Create.IsVisible) return false;
        _ = Create.CloseAsync();
        return true;
    }
}
