namespace TerraRun.Api.Services;

public class GarminOptions
{
    public string ClientId { get; set; } = string.Empty;
    public string ClientSecret { get; set; } = string.Empty;
    public string AuthorizationUrl { get; set; } = string.Empty;
    public string TokenUrl { get; set; } = string.Empty;
    public string CallbackUrl { get; set; } = string.Empty;
    public string Scope { get; set; } = "ACTIVITY_EXPORT";
    public string ActivityPointsUrlTemplate { get; set; } = "https://apis.garmin.com/wellness-api/rest/activities/{activityId}/points";
    public string? UserIdUrl { get; set; }

    public bool IsOAuthConfigured =>
        !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret) &&
        !string.IsNullOrWhiteSpace(AuthorizationUrl) &&
        !string.IsNullOrWhiteSpace(TokenUrl) &&
        !string.IsNullOrWhiteSpace(CallbackUrl);
}
