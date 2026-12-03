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
        var window = new Window(new AppShell());

        // The Create (+) fade pauses while the app is in the background (PLAN 1.6).
        window.Stopped += (_, _) => QCFood.Controls.QcTabBar.SetAppRunning(false);
        window.Resumed += (_, _) => QCFood.Controls.QcTabBar.SetAppRunning(true);
        window.Activated += (_, _) => QCFood.Controls.QcTabBar.SetAppRunning(true);

        return window;
    }
}