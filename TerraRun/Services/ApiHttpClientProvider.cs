namespace TerraRun.Services;

internal static class ApiHttpClientProvider
{
    private static readonly Lazy<HttpClient> Client = new(() => new HttpClient
    {
        BaseAddress = new Uri("http://51.250.106.115:5000/api/"),
        Timeout = TimeSpan.FromSeconds(15)
    });

    public static HttpClient Instance => Client.Value;
}
