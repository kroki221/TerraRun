namespace TerraRun.Api.Models;

public class RunPoint
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public DateTime Timestamp { get; set; }
    public double? AccuracyMeters { get; set; }
    public string? ActivityType { get; set; }
    public int? ActivityConfidence { get; set; }
    public double? SpeedMetersPerSecond { get; set; }
}
