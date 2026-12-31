namespace GreensLocalPartyWebsite.Models;

public class CandidateNominationReviewViewModel
{
    public Candidate Candidate { get; set; } = null!;
    public CandidateNominationDetails? Details { get; set; }
    public bool IsReady { get; set; }
    public IReadOnlyList<string> MissingItems { get; set; } = [];
    public IReadOnlyList<string> OrganiserMissingItems { get; set; } = [];
    public IReadOnlyList<CandidateNominationPack> Packs { get; set; } = [];
    public bool CanGeneratePack => IsReady && OrganiserMissingItems.Count == 0;
}
