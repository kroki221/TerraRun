using Android.App;
using Android.Content;
using Android.Content.PM;
using Android.OS;
using TerraRun.Services;

namespace TerraRun.Platforms.Android;

[Service(Exported = false, ForegroundServiceType = ForegroundService.TypeLocation)]
public class LocationTrackingService : Service
{
    private const int NotificationId = 911;
    private const string ChannelId = "terrarun_location_tracking";
    private const string ExtraRunId = "run_id";
    private const string ActiveRunIdKey = "active_background_run_id";
    private static readonly TimeSpan ServerUpdateInterval = TimeSpan.FromSeconds(10);

    private readonly RunService _runService = new();
    private readonly GpsService _gpsService = new();
    private CancellationTokenSource? _trackingCts;
    private int? _runId;

    public static void Start(int runId)
    {
        var context = Platform.AppContext;
        var intent = new Intent(context, typeof(LocationTrackingService));
        intent.PutExtra(ExtraRunId, runId);
        Preferences.Default.Set(ActiveRunIdKey, runId);

        if (Build.VERSION.SdkInt >= BuildVersionCodes.O)
            context.StartForegroundService(intent);
        else
            context.StartService(intent);
    }

    public static void Stop()
    {
        var context = Platform.AppContext;
        var intent = new Intent(context, typeof(LocationTrackingService));
        Preferences.Default.Remove(ActiveRunIdKey);
        context.StopService(intent);
    }

    public override IBinder? OnBind(Intent? intent) => null;

    public override StartCommandResult OnStartCommand(Intent? intent, StartCommandFlags flags, int startId)
    {
        var intentRunId = intent?.GetIntExtra(ExtraRunId, 0) ?? 0;
        _runId = intentRunId > 0
            ? intentRunId
            : Preferences.Default.Get(ActiveRunIdKey, 0);

        if (_runId is null or <= 0)
            return StartCommandResult.NotSticky;

        CreateNotificationChannel();
        StartForeground(NotificationId, BuildNotification());
        StartTrackingLoop();

        return StartCommandResult.Sticky;
    }

    public override void OnDestroy()
    {
        _trackingCts?.Cancel();
        _trackingCts?.Dispose();
        _trackingCts = null;
        base.OnDestroy();
    }

    private void StartTrackingLoop()
    {
        if (_trackingCts != null)
            return;

        _trackingCts = new CancellationTokenSource();
        _ = TrackLocationAsync(_trackingCts.Token);
    }

    private async Task TrackLocationAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            if (_runId.HasValue)
            {
                var location = await _gpsService.GetCurrentLocation(cancellationToken);
                if (location != null)
                {
                    await _runService.CaptureCell(_runId.Value, location);
                }
            }

            try
            {
                await Task.Delay(ServerUpdateInterval, cancellationToken);
            }
            catch (System.OperationCanceledException)
            {
                break;
            }
        }
    }

    private void CreateNotificationChannel()
    {
        if (Build.VERSION.SdkInt < BuildVersionCodes.O)
            return;

        var channel = new NotificationChannel(
            ChannelId,
            "TerraRun GPS",
            NotificationImportance.Low)
        {
            Description = "Run tracking and territory capture"
        };

        var manager = (NotificationManager?)GetSystemService(NotificationService);
        manager?.CreateNotificationChannel(channel);
    }

    private Notification BuildNotification()
    {
        var launchIntent = PackageManager?.GetLaunchIntentForPackage(PackageName ?? string.Empty);
        launchIntent ??= new Intent(this, typeof(MainActivity));

        var pendingIntent = PendingIntent.GetActivity(
            this,
            0,
            launchIntent,
            PendingIntentFlags.Immutable | PendingIntentFlags.UpdateCurrent);

        var builder = Build.VERSION.SdkInt >= BuildVersionCodes.O
            ? new Notification.Builder(this, ChannelId)
            : new Notification.Builder(this);

        return builder
            .SetContentTitle("TerraRun is recording a run")
            .SetContentText("GPS continues while the screen is off")
            .SetSmallIcon(Resource.Mipmap.appicon)
            .SetContentIntent(pendingIntent)
            .SetOngoing(true)
            .Build();
    }
}
