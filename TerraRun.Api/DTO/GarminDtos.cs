namespace TerraRun.Api.DTO;

public class GarminRoutePointDto
{
    public required DateTime TimestampUtc { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}

public class GarminImportRequestDto
{
    public int UserId { get; set; }
    public DateTime? StartUtc { get; set; }
    public DateTime? EndUtc { get; set; }
    public required List<GarminRoutePointDto> Points { get; set; }
}

public class GarminWebhookDto
{
    public List<GarminActivity> Activities { get; set; } = [];
    public List<GarminActivity> ActivityDetails { get; set; } = [];
}
public class GarminActivity
{
    public string ActivityId { get; set; } = null!;
    public string? SummaryId { get; set; }
    public string GarminUserId { get; set; } = null!;
    public string? UserId { get; set; }
    public string Type { get; set; } = null!;
    public string? ActivityType { get; set; }
    public DateTime StartTimeUtc { get; set; }
}

public record GarminImportResultDto(int RunId, int PointsImported);

public record LinkGarminUserDto(int CurrentUserId, string GarminUserId);

public record GarminStatusDto(bool IsLinked, string? GarminUserId);

public class GarminTokenResponseDto
{
    public string AccessToken { get; set; } = string.Empty;
    public string RefreshToken { get; set; } = string.Empty;
    public int ExpiresIn { get; set; }
}
