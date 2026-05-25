using System.Net.Http.Json;
using TerraRun.Interfaces;
using TerraRun.Models;

namespace TerraRun.Services;

public class AuthService : IAuthService
{
    private readonly HttpClient _httpClient;
    public string? LastError { get; private set; }

    public AuthService()
    {
        _httpClient = ApiHttpClientProvider.Instance;
    }

    public async Task<UserResponseDto?> Register(string username, string email, string password)
    {
        LastError = null;

        try
        {
            var request = new RegisterRequest(username, email, password);
            var response = await _httpClient.PostAsJsonAsync("Auth/register", request);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<UserResponseDto>();
            }

            LastError = await ReadError(response);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AUTH ERROR] Register: {ex.Message}");
            LastError = "Не удалось подключиться к серверу API.";
        }
        return null;
    }

    public async Task<UserResponseDto?> Login(string username, string password)
    {
        LastError = null;

        try
        {
            var request = new LoginRequest(username, password);
            var response = await _httpClient.PostAsJsonAsync("Auth/login", request);

            if (response.IsSuccessStatusCode)
            {
                return await response.Content.ReadFromJsonAsync<UserResponseDto>();
            }

            LastError = await ReadError(response);
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[AUTH ERROR] Login: {ex.Message}");
            LastError = "Не удалось подключиться к серверу API.";
        }
        return null;
    }

    private static async Task<string> ReadError(HttpResponseMessage response)
    {
        var text = await response.Content.ReadAsStringAsync();
        if (string.IsNullOrWhiteSpace(text))
            return $"Сервер вернул ошибку: {(int)response.StatusCode} {response.ReasonPhrase}";

        return text.Trim('"');
    }
}
