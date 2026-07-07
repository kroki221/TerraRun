using Mapsui.Tiling;
using TerraRun.Services;
using TerraRun.Models;
using TerraRun.Helpers;
using Mapsui.UI.Maui;

namespace TerraRun.Pages;

public partial class MapPage
{
    private static readonly TimeSpan LocationUpdateInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan ServerUpdateInterval = TimeSpan.FromSeconds(10);

    private bool _isTracking;
    private int? _currentRunId;
    private readonly RunService _runService;
    private readonly GpsService _gpsService = new();
    private readonly MapLocationAnimator _locationAnimator = new();
    private readonly Mapsui.Layers.WritableLayer _routeLayer = new();
    private CancellationTokenSource? _locationLoopCts;
    private bool _isMapInitialized;
    private bool _isBackgroundTrackingEnabled;
    private bool _isRunButtonBusy;
    private DateTime _lastServerUpdateUtc = DateTime.MinValue;
    
    // Создаём в коде, а не в XAML: рантаймовый XAML-парсер ищет конструктор рефлексией и падает на iOS (AOT)
    private readonly MapView MapView = new()
    {
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill
    };

    public MapPage()
    {
        InitializeComponent();
        RootGrid.Children.Insert(0, MapView);
        _runService = new RunService();
        SetupMap();
    }

    private void SetupMap()
    {
        if (_isMapInitialized)
            return;

        _routeLayer.Opacity = 0.35;
        MapView.Map.Layers.Add(OpenStreetMap.CreateTileLayer());
        MapView.Map.Layers.Add(_routeLayer);
        MapView.Map.Navigator.ZoomToLevel(15);
        MapView.MyLocationLayer.Enabled = true;
        _isMapInitialized = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (!await _gpsService.CheckAndRequestPermissions())
        {
            await DisplayAlert("Ошибка", "Без GPS мы не работаем", "ОК");
            return;
        }

        await RefreshMapCells();
        StartLocationLoop();
    }

    protected override void OnDisappearing()
    {
        StopLocationLoop();
        base.OnDisappearing();
    }

    private void StartLocationLoop()
    {
        if (_locationLoopCts != null)
            return;

        _locationLoopCts = new CancellationTokenSource();
        _ = ContinuousLocationUpdate(_locationLoopCts.Token);
    }

    private void StopLocationLoop()
    {
        _locationLoopCts?.Cancel();
        _locationLoopCts?.Dispose();
        _locationLoopCts = null;
    }

    private async Task ContinuousLocationUpdate(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var location = await _gpsService.GetCurrentLocation(cancellationToken);
            if (location != null)
            {
                try
                {
                    await _locationAnimator.MoveToAsync(
                        MapView,
                        location.Latitude,
                        location.Longitude,
                        cancellationToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                if (_isTracking &&
                    _currentRunId.HasValue &&
                    DateTime.UtcNow - _lastServerUpdateUtc >= ServerUpdateInterval)
                {
                    _lastServerUpdateUtc = DateTime.UtcNow;
#if ANDROID
                    if (_isBackgroundTrackingEnabled)
                    {
                        await RefreshMapCells();
                    }
                    else
                    {
                        var response = await _runService.CaptureCell(_currentRunId.Value, location);
                        if (response?.Boundary != null) await RefreshMapCells();
                    }
#else
                    var response = await _runService.CaptureCell(_currentRunId.Value, location);
                    if (response?.Boundary != null) await RefreshMapCells();
#endif
                }
            }

            try
            {
                await Task.Delay(LocationUpdateInterval, cancellationToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task RefreshMapCells()
    {
        var allCells = await _runService.GetAllCapturedCells();
        if (allCells == null) return;
        var pendingCells = _isTracking && _currentRunId.HasValue
            ? await _runService.GetPendingRunCells(_currentRunId.Value)
            : new List<CapturedCellDto>();

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _routeLayer.Clear();
            foreach (var cell in allCells)
            {
                var color = MapHelper.GetCellColor(cell.OwnerUserId, UserSession.LoggedInUserId);
                MapHelper.AddCellToLayer(_routeLayer, cell.Boundary, color);
            }

            foreach (var cell in pendingCells)
            {
                MapHelper.AddCellToLayer(_routeLayer, cell.Boundary, Mapsui.Styles.Color.Green);
            }

            _routeLayer.DataHasChanged();
        });
    }
    
    private async void OnRunButtonClicked(object sender, EventArgs e)
    {
        if (_isRunButtonBusy)
            return;

        _isRunButtonBusy = true;
        RunButton.IsEnabled = false;

        try
        {
            if (_isTracking)
            {
                _isTracking = false;
                _isBackgroundTrackingEnabled = false;
#if ANDROID
                TerraRun.Platforms.Android.LocationTrackingService.Stop();
#endif
                if (_currentRunId != null)
                {
                    var stopped = await _runService.StopRun(_currentRunId.Value);
                    if (!stopped)
                    {
                        await DisplayAlert(
                            "Пробежка не засчитана",
                            "Античит отклонил пробежку. Возможно, была слишком высокая скорость или движение на транспорте.",
                            "ОК");
                    }
                }

                _currentRunId = null;
                await RefreshMapCells();
                RunButton.Text = "Начать пробежку";
                RunButton.BackgroundColor = Colors.Orange;
                return;
            }

            if (UserSession.LoggedInUserId == null)
            {
                await DisplayAlert("Ошибка", "Сначала войдите в аккаунт", "ОК");
                return;
            }

            await _gpsService.CheckAndRequestBackgroundPermissions();

            var runId = await _runService.StartRun(UserSession.LoggedInUserId.Value);
            if (!runId.HasValue)
            {
                await DisplayAlert(
                    "Не удалось начать пробежку",
                    _runService.LastError ?? "Сервер не вернул идентификатор пробежки.",
                    "ОК");
                return;
            }

            _currentRunId = runId.Value;
            _isTracking = true;
            _isBackgroundTrackingEnabled = false;
            _lastServerUpdateUtc = DateTime.MinValue;
            RunButton.Text = "Стоп";
            RunButton.BackgroundColor = Colors.Red;

#if ANDROID
            try
            {
                TerraRun.Platforms.Android.LocationTrackingService.Start(runId.Value);
                _isBackgroundTrackingEnabled = true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[ANDROID SERVICE ERROR] {ex.Message}");
                await DisplayAlert(
                    "Фоновый режим недоступен",
                    "Пробежка началась, но Android не дал запустить фоновый GPS-сервис. Пока приложение открыто, точки всё равно будут отправляться.",
                    "ОК");
            }
#endif
        }
        catch (Exception ex)
        {
            await DisplayAlert("Ошибка", ex.Message, "ОК");
        }
        finally
        {
            RunButton.IsEnabled = true;
            _isRunButtonBusy = false;
        }
    }

    private async void OnProfileClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(ProfilePage));
    private async void OnMenuClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(MenuPage));
}
