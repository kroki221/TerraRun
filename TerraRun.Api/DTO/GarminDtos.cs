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
}
public class GarminActivity
{
    public string ActivityId { get; set; } = null!;
    public string GarminUserId { get; set; } = null!;
    public string Type { get; set; } = null!;
    public DateTime StartTimeUtc { get; set; }
}

public record GarminImportResultDto(int RunId, int PointsImported);

public record LinkGarminUserDto(int CurrentUserId, string GarminUserId);