using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace TerraRun.Services;

public class GarminService
{
    private readonly HttpClient _httpClient;

    public GarminService()
    {
        _httpClient = ApiHttpClientProvider.Instance;
    }

    public async Task<GarminStatus?> GetStatus(int userId)
    {
        try
        {
            return await _httpClient.GetFromJsonAsync<GarminStatus>($"Garmin/status/{userId}");
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] Garmin status: {ex.Message}");
            return null;
        }
    }

    public Uri GetConnectUri(int userId)
    {
        return new Uri(_httpClient.BaseAddress!, $"Garmin/connect?userId={userId}");
    }

    public async Task<(bool IsSuccess, string Message)> LinkAccount(int userId, string garminUserId)
    {
        try
        {
            var response = await _httpClient.PostAsJsonAsync("Garmin/link-account", new
            {
                currentUserId = userId,
                garminUserId
            });

            var message = await ReadMessage(response);
            return (response.IsSuccessStatusCode, message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] Garmin link: {ex.Message}");
            return (false, "Не удалось связаться с сервером.");
        }
    }

    public async Task<(bool IsSuccess, string Message)> UnlinkAccount(int userId)
    {
        try
        {
            var response = await _httpClient.DeleteAsync($"Garmin/link-account/{userId}");
            var message = await ReadMessage(response);
            return (response.IsSuccessStatusCode, message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] Garmin unlink: {ex.Message}");
            return (false, "Не удалось связаться с сервером.");
        }
    }

    public async Task<(bool IsSuccess, string Message)> UploadGpxFile(int userId, FileResult file)
    {
        try
        {
            await using var stream = await file.OpenReadAsync();
            using var content = new MultipartFormDataContent();
            using var fileContent = new StreamContent(stream);

            fileContent.Headers.ContentType = new MediaTypeHeaderValue("application/gpx+xml");
            content.Add(new StringContent(userId.ToString()), "userId");
            content.Add(fileContent, "file", file.FileName);

            var response = await _httpClient.PostAsync("Garmin/upload-gpx", content);
            var message = await ReadMessage(response);
            return (response.IsSuccessStatusCode, message);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[SERVICE ERROR] GPX upload: {ex.Message}");
            return (false, "Не удалось загрузить GPX-файл.");
        }
    }

    private static async Task<string> ReadMessage(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
            return response.IsSuccessStatusCode ? "Готово." : "Ошибка запроса.";

        try
        {
            using var document = JsonDocument.Parse(text);
            if (document.RootElement.TryGetProperty("message", out var lowerMessage))
                return lowerMessage.GetString() ?? text;

            if (document.RootElement.TryGetProperty("Message", out var upperMessage))
                return upperMessage.GetString() ?? text;
        }
        catch (JsonException)
        {
            return text.Trim('"');
        }

        return text.Trim('"');
    }
}

public class GarminStatus
{
    public bool IsLinked { get; set; }
    public string? GarminUserId { get; set; }
}
