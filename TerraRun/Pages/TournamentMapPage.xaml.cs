using Mapsui.Tiling;
using TerraRun.Models;
using TerraRun.Services;
using TerraRun.Helpers;
using Mapsui.UI.Maui;

namespace TerraRun.Pages;

[QueryProperty(nameof(Tournament), "Tournament")]
public partial class TournamentMapPage : ContentPage
{
    private static readonly TimeSpan LocationUpdateInterval = TimeSpan.FromMilliseconds(500);
    private static readonly TimeSpan ServerUpdateInterval = TimeSpan.FromSeconds(10);

    private TournamentViewModel _tournament;
    private bool _isTracking;
    private readonly TournamentsService _tournamentsService;
    private readonly GpsService _gpsService = new();
    private readonly MapLocationAnimator _locationAnimator = new();
    private readonly Mapsui.Layers.WritableLayer _cellsLayer = new();
    private CancellationTokenSource? _updateLoopCts;
    private bool _isMapInitialized;
    private DateTime _lastServerUpdateUtc = DateTime.MinValue;

    public TournamentViewModel Tournament
    {
        get => _tournament;
        set
        {
            _tournament = value;
            OnPropertyChanged();
            InitMap();
        }
    }
    
    // Создаём в коде, а не в XAML: рантаймовый XAML-парсер ищет конструктор рефлексией и падает на iOS (AOT)
    private readonly MapView MapView = new()
    {
        VerticalOptions = LayoutOptions.Fill,
        HorizontalOptions = LayoutOptions.Fill
    };

    public TournamentMapPage()
    {
        InitializeComponent();
        Grid.SetRow(MapView, 0);
        RootGrid.Children.Insert(0, MapView);
        _tournamentsService = new TournamentsService();
        BindingContext = this;
    }

    private void InitMap()
    {
        if (_isMapInitialized)
            return;

        _cellsLayer.Opacity = 0.35;
        MapView.Map.Layers.Add(OpenStreetMap.CreateTileLayer());
        MapView.Map.Layers.Add(_cellsLayer);
        MapView.Map.Navigator.ZoomToLevel(15);
        MapView.MyLocationLayer.Enabled = true;
        _isMapInitialized = true;
    }

    protected override async void OnAppearing()
    {
        base.OnAppearing();

        if (Tournament == null)
            return;

        if (!await _gpsService.CheckAndRequestPermissions())
            return;

        await RefreshTournamentCells();
        StartUpdateLoop();
    }

    protected override void OnDisappearing()
    {
        StopUpdateLoop();
        base.OnDisappearing();
    }

    private void StartUpdateLoop()
    {
        if (_updateLoopCts != null)
            return;

        _updateLoopCts = new CancellationTokenSource();
        _ = ContinuousUpdateLoop(_updateLoopCts.Token);
    }

    private void StopUpdateLoop()
    {
        _updateLoopCts?.Cancel();
        _updateLoopCts?.Dispose();
        _updateLoopCts = null;
    }

    private async Task ContinuousUpdateLoop(CancellationToken cancellationToken)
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

                if (DateTime.UtcNow - _lastServerUpdateUtc >= ServerUpdateInterval)
                {
                    _lastServerUpdateUtc = DateTime.UtcNow;

                    if (_isTracking)
                    {
                        var result = await _tournamentsService.CaptureTournamentCell(
                            Tournament.Id,
                            location.Latitude,
                            location.Longitude);

                        if (result != null)
                            await RefreshTournamentCells();
                    }
                    else
                    {
                        await RefreshTournamentCells();
                    }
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

    private async Task RefreshTournamentCells()
    {
        var cells = await _tournamentsService.GetCellsByTournament(Tournament.Id);
    
        MainThread.BeginInvokeOnMainThread(() =>
        {
            _cellsLayer.Clear();
        
            foreach (var cell in cells)
            {
                var cellColor = GetTournamentColor(cell.OwnerUserId);
                
                MapHelper.AddCellToLayer(_cellsLayer, cell.Boundary, cellColor);
            }
        
            _cellsLayer.DataHasChanged();
        });
    }

    private Mapsui.Styles.Color GetTournamentColor(int ownerId)
    {
        if (ownerId == UserSession.LoggedInUserId)
            return Mapsui.Styles.Color.Green;
        
        var r = (ownerId * 63) % 255;
        var g = (ownerId * 127) % 255;
        var b = (ownerId * 191) % 255;
        return new Mapsui.Styles.Color(r, g, b);
    }

    private void OnStartClicked(object? sender, EventArgs e)
    {
        _isTracking = !_isTracking;
        if (_isTracking)
            _lastServerUpdateUtc = DateTime.MinValue;

        StartBtn.Text = _isTracking ? "СТОП" : "СТАРТ";
        StartBtn.BackgroundColor = _isTracking ? Colors.Red : Colors.Green;
    }

    private async void OnLeaderboardClicked(object sender, EventArgs e)
    {
        await Shell.Current.GoToAsync($"{nameof(LeaderboardPage)}?TournamentId={Tournament.Id}");
    }
}
