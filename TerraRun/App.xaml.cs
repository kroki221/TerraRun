namespace TerraRun;

public partial class App
{
    private Exception? _startupException;

    public App()
    {
        try
        {
            InitializeComponent();
            UserSession.Load();
        }
        catch (Exception ex)
        {
            _startupException = ex;
            Services.CrashLogService.Save(ex);
        }
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        if (_startupException != null)
            return new Window(new Pages.CrashPage(_startupException.ToString()));

        var lastCrash = Services.CrashLogService.Read();
        if (!string.IsNullOrWhiteSpace(lastCrash))
            return new Window(new Pages.CrashPage(lastCrash));

        return new Window(new AppShell());
    }
}
