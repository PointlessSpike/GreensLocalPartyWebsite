using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.IServices;

public interface ICandidateSignupSpreadsheetService
{
    Task AppendAsync(Candidate candidate, string candidateDetailsUrl);
}
