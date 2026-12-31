namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationDetailsViewModel
{
    public string Token { get; set; } = string.Empty;
    public bool IsStaffEdit { get; set; }
    public Candidate Candidate { get; set; } = null!;
    public CandidateNominationDetails Details { get; set; } = new();
}
