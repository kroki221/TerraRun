using Microsoft.Extensions.Logging;
using SkiaSharp.Views.Maui.Controls.Hosting;
using TerraRun.Services;
#if ANDROID
using Android.Runtime;
#endif

namespace TerraRun;

public static class MauiProgram
{
    public static MauiApp CreateMauiApp()
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
        {
            if (e.ExceptionObject is Exception exception)
                CrashLogService.Save(exception);
        };

        TaskScheduler.UnobservedTaskException += (_, e) =>
        {
            CrashLogService.Save(e.Exception);
            e.SetObserved();
        };

#if ANDROID
        AndroidEnvironment.UnhandledExceptionRaiser += (_, e) =>
        {
            CrashLogService.Save(e.Exception);
        };
#endif

        var builder = MauiApp.CreateBuilder();
        builder
            .UseMauiApp<App>()
            .UseSkiaSharp()
            .ConfigureFonts(fonts =>
            {
                fonts.AddFont("OpenSans-Regular.ttf", "OpenSansRegular");
                fonts.AddFont("OpenSans-Semibold.ttf", "OpenSansSemibold");
            });
#if DEBUG
        builder.Logging.AddDebug();
#endif

        return builder.Build();
    }
}
