using Mapsui.Tiling;
using TerraRun.Services;
using TerraRun.Models;
using TerraRun.Helpers;
using Mapsui.UI.Maui;

namespace TerraRun.Pages;

public partial class MapPage
{
    private bool _isTracking;
    private int? _currentRunId;
    private readonly RunService _runService;
    private readonly GpsService _gpsService = new();
    private readonly Mapsui.Layers.WritableLayer _routeLayer = new();
    private CancellationTokenSource? _locationLoopCts;
    private bool _isMapInitialized;
    
    public MapPage()
    {
        InitializeComponent();
        _runService = new RunService();
        SetupMap();
    }

    private void SetupMap()
    {
        if (_isMapInitialized)
            return;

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
                MainThread.BeginInvokeOnMainThread(() =>
                {
                    MapView.MyLocationLayer.UpdateMyLocation(new Position(location.Latitude, location.Longitude));
                    var sm = Mapsui.Projections.SphericalMercator.FromLonLat(location.Longitude, location.Latitude);
                    MapView.Map.Navigator.CenterOn(sm.x, sm.y);
                });

                if (_isTracking && _currentRunId.HasValue)
                {
                    var response = await _runService.CaptureCell(_currentRunId.Value, location.Latitude, location.Longitude);
                    if (response?.Boundary != null) await RefreshMapCells();
                }
            }

            try
            {
                await Task.Delay(5000, cancellationToken);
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

        MainThread.BeginInvokeOnMainThread(() =>
        {
            _routeLayer.Clear();
            foreach (var cell in allCells)
            {
                var color = MapHelper.GetCellColor(cell.OwnerUserId, UserSession.LoggedInUserId);
                MapHelper.AddCellToLayer(_routeLayer, cell.Boundary, color);
            }
            _routeLayer.DataHasChanged();
        });
    }
    
    private async void OnRunButtonClicked(object sender, EventArgs e)
    {
        if (_isTracking)
        {
            _isTracking = false;
            if (_currentRunId != null) await _runService.StopRun(_currentRunId.Value);
            RunButton.Text = "Начать пробежку";
            RunButton.BackgroundColor = Colors.Orange;
        }
        else
        {
            if (UserSession.LoggedInUserId == null)
            {
                await DisplayAlert("Ошибка", "Сначала войдите в аккаунт", "ОК");
                return;
            }

            var runId = await _runService.StartRun(UserSession.LoggedInUserId.Value);
            if (runId.HasValue)
            {
                _currentRunId = runId.Value;
                _isTracking = true;
                RunButton.Text = "Стоп";
                RunButton.BackgroundColor = Colors.Red;
            }
        }
    }

    private async void OnProfileClicked(object sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(ProfilePage));
    private async void OnMenuClicked(object? sender, EventArgs e) => await Shell.Current.GoToAsync(nameof(MenuPage));
}
