namespace QCFood.Pages;

public partial class AssistantPage : ContentPage
{
    public AssistantPage()
    {
        InitializeComponent();
    }

    private async void OnOpenProfileClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync("//profile");
    }
}