using System.Net.Http.Json;
using TerraRun.Models;

namespace TerraRun.Services;

public class RunService : IRunService
{
    private const int ActivityRefreshEveryCaptureRequests = 3;

    private readonly HttpClient _httpClient;
    private int _captureRequestsSinceActivityRefresh;
    private PhoneActivitySnapshot _lastActivity = new("unknown", 0);
    public string? LastError { get; private set; }

    public RunService()
    {
        _httpClient = ApiHttpClientProvider.Instance;
    }

    public async Task<int?> StartRun(int userId)
    {
        try
        {
            LastError = null;
            var response = await _httpClient.PostAsJsonAsync("Runs/start", userId);
            if (response.IsSuccessStatusCode)
            {
                var run = await response.Content.ReadFromJsonAsync<RunResponseDto>();
                return run?.Id;
            }

            LastError = await response.Content.ReadAsStringAsync();
        }
        catch (Exception ex)
        {
            LastError = ex.Message;
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] StartRun: {ex.Message}");
        }

        return null;
    }

    public async Task SavePoint(int runId, double lat, double lon)
    {
        var dto = new CaptureRequest { Latitude = lat, Longitude = lon };
        await _httpClient.PostAsJsonAsync($"Runs/{runId}/point", dto);
    }

    public async Task<bool> StopRun(int runId)
    {
        LastError = null;
        var response = await _httpClient.PostAsync($"Runs/{runId}/stop", null);
        if (response.IsSuccessStatusCode)
            return true;

        LastError = await response.Content.ReadAsStringAsync();
        return false;
    }

    public async Task<CaptureResponse?> CaptureCell(int runId, double lat, double lon)
    {
        try
        {
            var activity = await GetActivityForCaptureAsync();
            var dto = new CaptureRequest
            {
                Latitude = lat,
                Longitude = lon,
                ActivityType = activity.ActivityType,
                ActivityConfidence = activity.Confidence
            };
            var response = await _httpClient.PostAsJsonAsync($"Runs/{runId}/capture", dto);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<CaptureResponse>();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] CaptureCell: {ex.Message}");
        }
        return null;
    }

    public async Task<CaptureResponse?> CaptureCell(int runId, Location location)
    {
        try
        {
            var activity = InferActivityFromLocation(location, await GetActivityForCaptureAsync());
            var dto = new CaptureRequest
            {
                Latitude = location.Latitude,
                Longitude = location.Longitude,
                AccuracyMeters = location.Accuracy,
                ActivityType = activity.ActivityType,
                ActivityConfidence = activity.Confidence
            };
            var response = await _httpClient.PostAsJsonAsync($"Runs/{runId}/capture", dto);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<CaptureResponse>();
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] CaptureCell: {ex.Message}");
        }
        return null;
    }

    private static PhoneActivitySnapshot InferActivityFromLocation(
        Location location,
        PhoneActivitySnapshot fallbackActivity)
    {
        if (fallbackActivity.ActivityType != "unknown" && fallbackActivity.Confidence > 0)
            return fallbackActivity;

        if (!location.Speed.HasValue)
            return fallbackActivity;

        var speed = location.Speed.Value;
        return speed switch
        {
            >= 12.0 => new PhoneActivitySnapshot("in_vehicle", 85),
            >= 8.0 => new PhoneActivitySnapshot("on_bicycle", 75),
            >= 2.0 => new PhoneActivitySnapshot("running", 60),
            > 0.4 => new PhoneActivitySnapshot("walking", 60),
            _ => new PhoneActivitySnapshot("still", 50)
        };
    }

    private async Task<PhoneActivitySnapshot> GetActivityForCaptureAsync()
    {
        _captureRequestsSinceActivityRefresh++;
        if (_captureRequestsSinceActivityRefresh < ActivityRefreshEveryCaptureRequests)
            return _lastActivity;

        _captureRequestsSinceActivityRefresh = 0;
        _lastActivity = await PhoneActivityProvider.Current.GetCurrentActivityAsync();
        return _lastActivity;
    }

    public async Task<List<CapturedCellDto>> GetAllCapturedCells()
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<CapturedCellDto>>("Runs/captured-cells")
                   ?? new List<CapturedCellDto>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] GetAllCapturedCells: {ex.Message}");
            return new List<CapturedCellDto>();
        }
    }

    public async Task<List<CapturedCellDto>> GetPendingRunCells(int runId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<List<CapturedCellDto>>($"Runs/{runId}/pending-cells")
                   ?? new List<CapturedCellDto>();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] GetPendingRunCells: {ex.Message}");
            return new List<CapturedCellDto>();
        }
    }

    public async Task<UserStatsDto?> GetStats(int userId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<UserStatsDto>($"Runs/stats/{userId}");
        }
        catch (Exception e)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] GetStats: {e.Message}");
        }
        return null;
    }
}
