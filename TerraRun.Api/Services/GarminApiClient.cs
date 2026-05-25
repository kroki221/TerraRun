using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using TerraRun.Api.Data;
using TerraRun.Api.DTO;

namespace TerraRun.Api.Services;

public interface IGarminApiClient
{
    Task<List<GarminRoutePointDto>> DownloadActivityRouteAsync(int userId, string activityId);
    Task<GarminTokenResponseDto> ExchangeCodeAsync(string code);
    Task<GarminTokenResponseDto> RefreshTokenAsync(string refreshToken);
    Task<string?> GetGarminUserIdAsync(string accessToken);
}

public class GarminApiClient : IGarminApiClient
{
    private readonly HttpClient _httpClient;
    private readonly ApplicationDbContext _context;
    private readonly GarminOptions _options;

    public GarminApiClient(HttpClient httpClient, ApplicationDbContext context, IOptions<GarminOptions> options)
    {
        _httpClient = httpClient;
        _context = context;
        _options = options.Value;
    }

    public async Task<List<GarminRoutePointDto>> DownloadActivityRouteAsync(int userId, string activityId)
    {
        var token = await _context.GarminTokens.FirstOrDefaultAsync(t => t.UserId == userId);
        if (token == null)
            throw new Exception("Токены авторизации Garmin не найдены для пользователя.");

        if (token.ExpiresAt <= DateTime.UtcNow.AddMinutes(2))
        {
            var refreshed = await RefreshTokenAsync(token.RefreshToken);
            token.AccessToken = refreshed.AccessToken;
            token.RefreshToken = string.IsNullOrWhiteSpace(refreshed.RefreshToken)
                ? token.RefreshToken
                : refreshed.RefreshToken;
            token.ExpiresAt = DateTime.UtcNow.AddSeconds(Math.Max(refreshed.ExpiresIn, 3600));
            await _context.SaveChangesAsync();
        }

        var requestUrl = _options.ActivityPointsUrlTemplate.Replace("{activityId}", Uri.EscapeDataString(activityId));
        using var request = new HttpRequestMessage(HttpMethod.Get, requestUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token.AccessToken);

        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            throw new Exception($"Ошибка обращения к Garmin API: {response.StatusCode}");

        var points = await response.Content.ReadFromJsonAsync<List<GarminRoutePointDto>>();
        return points ?? [];
    }

    public async Task<GarminTokenResponseDto> ExchangeCodeAsync(string code)
    {
        var values = new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = _options.CallbackUrl,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        return await SendTokenRequest(values);
    }

    public async Task<GarminTokenResponseDto> RefreshTokenAsync(string refreshToken)
    {
        var values = new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
            ["client_id"] = _options.ClientId,
            ["client_secret"] = _options.ClientSecret
        };

        return await SendTokenRequest(values);
    }

    public async Task<string?> GetGarminUserIdAsync(string accessToken)
    {
        if (string.IsNullOrWhiteSpace(_options.UserIdUrl))
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Get, _options.UserIdUrl);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request);
        if (!response.IsSuccessStatusCode)
            return null;

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;

        if (root.TryGetProperty("garminUserId", out var garminUserId))
            return garminUserId.GetString();

        if (root.TryGetProperty("userId", out var userId))
            return userId.GetString();

        return null;
    }

    private async Task<GarminTokenResponseDto> SendTokenRequest(Dictionary<string, string> values)
    {
        using var response = await _httpClient.PostAsync(_options.TokenUrl, new FormUrlEncodedContent(values));
        if (!response.IsSuccessStatusCode)
            throw new Exception($"Garmin token endpoint вернул {response.StatusCode}: {await response.Content.ReadAsStringAsync()}");

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var root = document.RootElement;

        return new GarminTokenResponseDto
        {
            AccessToken = ReadString(root, "access_token", "accessToken"),
            RefreshToken = ReadString(root, "refresh_token", "refreshToken"),
            ExpiresIn = ReadInt(root, "expires_in", "expiresIn")
        };
    }

    private static string ReadString(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var property))
                return property.GetString() ?? string.Empty;
        }

        return string.Empty;
    }

    private static int ReadInt(JsonElement root, params string[] names)
    {
        foreach (var name in names)
        {
            if (root.TryGetProperty(name, out var property) && property.TryGetInt32(out var value))
                return value;
        }

        return 3600;
    }
}
