namespace TerraRun.Api.Models;

public class RunCellClaim
{
    public int Id { get; set; }
    public int RunId { get; set; }
    public string H3Index { get; set; } = string.Empty;
    public int OwnerUserId { get; set; }
    public DateTime CapturedAt { get; set; }
}
