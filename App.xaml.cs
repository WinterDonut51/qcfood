namespace QCFood;

public partial class App : Application
{
    public App()
    {
        QCFood.Services.CrashLog.Install();
        InitializeComponent();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        QCFood.Services.OrientationService.Apply();
        return new Window(new AppShell());
    }
}