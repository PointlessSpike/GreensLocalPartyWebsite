using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.IServices;

public interface INominationPackService
{
    Task<CandidateNominationPack> GenerateAsync(
        Candidate candidate,
        Election election,
        CandidateNominationDetails candidateDetails,
        CandidateNominationOrganiserDetails organiserDetails,
        NominationCentralDetails centralDetails,
        string? generatedByUserId);
}
