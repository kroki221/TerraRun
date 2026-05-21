using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TerraRun.Api.Models;

public class TournamentCell
{
    [Key]
    public int Id { get; set; }

    [Required]
    public int TournamentId { get; set; }
    
    [ForeignKey(nameof(TournamentId))]
    public Tournament Tournament { get; set; } = null!;

    [Required]
    public string H3Index { get; set; } = null!;

    [Required]
    public int OwnerUserId { get; set; }
    
    [ForeignKey(nameof(OwnerUserId))]
    public User Owner { get; set; } = null!;

    public DateTime CapturedAt { get; set; }
}