namespace TerraRun.Api.DTO;

public class RunDto
{
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double? AccuracyMeters { get; set; }
    public string? ActivityType { get; set; }
    public int? ActivityConfidence { get; set; }
}
public record RunResponseDto(int Id);

