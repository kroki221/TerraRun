using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TerraRun.Api.Models;

public class GarminToken
{
    [Key]
    public int UserId { get; set; }
    [ForeignKey(nameof(UserId))]
    public User User { get; set; }
    [Required]
    public string AccessToken { get; set; } = null!;
    [Required]
    public string RefreshToken { get; set; } = null!;
    public DateTime ExpiresAt { get; set; }
}