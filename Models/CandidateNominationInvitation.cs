using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationInvitation
{
    public int Id { get; set; }

    [Required]
    public int CandidateId { get; set; }
    public Candidate Candidate { get; set; } = null!;

    [Required]
    public string TokenHash { get; set; } = string.Empty;

    [Required]
    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public string? CreatedByUserId { get; set; }
}
