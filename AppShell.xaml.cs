using QCFood.Pages;

namespace QCFood;

public partial class AppShell : Shell
{
    public AppShell()
    {
        InitializeComponent();

        Routing.RegisterRoute("recipe-editor", typeof(RecipeEditorPage));
        Routing.RegisterRoute("assistant", typeof(AssistantPage));
        Routing.RegisterRoute("icon-gallery", typeof(IconGalleryPage));
    }
}