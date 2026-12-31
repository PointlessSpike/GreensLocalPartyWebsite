using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationPack
{
    public int Id { get; set; }

    [Required]
    public int CandidateId { get; set; }
    public Candidate Candidate { get; set; } = null!;

    [Required]
    public int ElectionId { get; set; }
    public Election Election { get; set; } = null!;

    [Required, StringLength(300)]
    public string BlobName { get; set; } = string.Empty;

    [Required, StringLength(260)]
    public string FileName { get; set; } = string.Empty;

    [Required, StringLength(128)]
    public string TemplateSha256 { get; set; } = string.Empty;

    [Required, StringLength(500)]
    public string TemplateUrl { get; set; } = string.Empty;

    public DateTime GeneratedAt { get; set; } = DateTime.UtcNow;
    public string? GeneratedByUserId { get; set; }
}
