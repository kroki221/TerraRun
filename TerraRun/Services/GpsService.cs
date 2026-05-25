namespace TerraRun.Services;

public class GpsService
{
    public async Task<bool> CheckAndRequestPermissions()
    {
        var status = await Permissions.CheckStatusAsync<Permissions.LocationWhenInUse>();
        if (status != PermissionStatus.Granted)
            status = await Permissions.RequestAsync<Permissions.LocationWhenInUse>();

        return status == PermissionStatus.Granted;
    }

    public async Task<Location?> GetCurrentLocation(CancellationToken cancellationToken = default)
    {
        try
        {
            return await Geolocation.Default.GetLocationAsync(
                new GeolocationRequest(GeolocationAccuracy.Medium, TimeSpan.FromSeconds(5)),
                cancellationToken);
        }
        catch (OperationCanceledException) { return null; }
        catch { return null; }
    }
}
