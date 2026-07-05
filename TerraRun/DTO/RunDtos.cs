namespace TerraRun.Models;

public record RunResponseDto(int Id);

public record CaptureResponse(string CellId, int OwnerUserId, List<BoundaryPoint> Boundary);

public class CaptureRequest
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string? ActivityType { get; set; }
    public int? ActivityConfidence { get; set; }
}

public record PhoneActivitySnapshot(string ActivityType, int Confidence);

public class CapturedCellDto
{
    public int OwnerUserId { get; set; }
    public List<BoundaryPoint> Boundary { get; set; } = new();
}

public class UserStatsDto 
{
    public int CellsCount { get; set; }
    public double TotalAreaMeters { get; set; }
}
