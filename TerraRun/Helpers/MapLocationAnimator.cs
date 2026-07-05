using Mapsui.UI.Maui;

namespace TerraRun.Helpers;

public sealed class MapLocationAnimator
{
    private const int AnimationSteps = 30;
    private static readonly TimeSpan StepDelay = TimeSpan.FromMilliseconds(50);

    private double? _displayLatitude;
    private double? _displayLongitude;

    public async Task MoveToAsync(
        MapView mapView,
        double targetLatitude,
        double targetLongitude,
        CancellationToken cancellationToken)
    {
        if (!_displayLatitude.HasValue || !_displayLongitude.HasValue)
        {
            _displayLatitude = targetLatitude;
            _displayLongitude = targetLongitude;
            await UpdateMapAsync(mapView, targetLatitude, targetLongitude);
            return;
        }

        var startLatitude = _displayLatitude.Value;
        var startLongitude = _displayLongitude.Value;

        for (var step = 1; step <= AnimationSteps; step++)
        {
            cancellationToken.ThrowIfCancellationRequested();

            var progress = (double)step / AnimationSteps;
            var easedProgress = progress * progress * (3 - 2 * progress);
            var latitude = startLatitude + (targetLatitude - startLatitude) * easedProgress;
            var longitude = startLongitude + (targetLongitude - startLongitude) * easedProgress;

            await UpdateMapAsync(mapView, latitude, longitude);
            await Task.Delay(StepDelay, cancellationToken);
        }

        _displayLatitude = targetLatitude;
        _displayLongitude = targetLongitude;
    }

    private static Task UpdateMapAsync(MapView mapView, double latitude, double longitude)
    {
        return MainThread.InvokeOnMainThreadAsync(() =>
        {
            mapView.MyLocationLayer.UpdateMyLocation(new Position(latitude, longitude));
            var projected = Mapsui.Projections.SphericalMercator.FromLonLat(longitude, latitude);
            mapView.Map.Navigator.CenterOn(projected.x, projected.y);
        });
    }
}
