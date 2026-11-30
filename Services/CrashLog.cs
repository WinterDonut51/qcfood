namespace QCFood.Services;

/// <summary>
/// Records whatever killed the last run, then hands it back on the next launch.
/// Purely observational - it changes no behaviour.
/// </summary>
public static class CrashLog
{
    private const string Key = "qc_last_crash";
    private const int MaxStore = 12000;

    public static void Install()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Record(e.ExceptionObject as Exception);
        TaskScheduler.UnobservedTaskException += (_, e) => { Record(e.Exception); e.SetObserved(); };
#if ANDROID
        Android.Runtime.AndroidEnvironment.UnhandledExceptionRaiser += (_, e) => Record(e.Exception);
#endif
    }

    private static void Record(Exception? ex)
    {
        if (ex is null) return;

        var text = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  (v{AppInfo.Current.VersionString})\n{ex}";
        if (text.Length > MaxStore) text = text[..MaxStore];

        try { File.AppendAllText(Path.Combine(FileSystem.AppDataDirectory, "crash.log"), text + "\n\n"); } catch { }
        try { Preferences.Default.Set(Key, text); } catch { }
    }

    public static string? Take()
    {
        var text = Preferences.Default.Get(Key, string.Empty);
        if (string.IsNullOrWhiteSpace(text)) return null;

        Preferences.Default.Set(Key, string.Empty);
        return text;
    }
}
