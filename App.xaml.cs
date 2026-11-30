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
        return new Window(new AppShell());
    }
}