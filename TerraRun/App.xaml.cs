namespace TerraRun;

public partial class App
{
    public App()
    {
        InitializeComponent();
        UserSession.Load();
    }

    protected override Window CreateWindow(IActivationState? activationState)
    {
        return new Window(new AppShell());
    }
}
