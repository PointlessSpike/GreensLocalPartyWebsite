using System.ComponentModel.DataAnnotations;

namespace GreensLocalPartyWebsite.Models;

public class ElectionResult
{
    public int ID { get; set; }

    public int CandidateId { get; set; }
    public Candidate? Candidate { get; set; }

    [Display(Name = "Election")]
    public int? ElectionId { get; set; }
    public Election? Election { get; set; }

    [Display(Name = "Election Year")]
    public int ElectionYear { get; set; }

    [Required]
    public string Ward { get; set; } = string.Empty;

    [Display(Name = "Votes Received")]
    public int VotesReceived { get; set; }

    [Display(Name = "Total Votes Cast")]
    public int TotalVotesCast { get; set; }

    [Display(Name = "Finishing Position")]
    public int Position { get; set; }
}
