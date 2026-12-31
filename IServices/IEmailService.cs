namespace GreensLocalPartyWebsite.IServices;

public interface IEmailService
{
    Task SendMemberSignupConfirmationAsync(string toName, string toEmail);
    Task SendMemberWelcomeEmailAsync(string toName, string toEmail, string setPasswordUrl);
    Task SendWebsiteContactMessageAsync(string senderName, string senderEmail, string subject, string message);
    Task SendCandidateContactMessageAsync(string candidateName, string candidateEmail, string senderName, string senderEmail, string subject, string message);
    Task SendCandidateSignupNotificationAsync(string candidateName, string? candidateEmail, int electionYear, string? reasonForStanding, string candidateDetailsUrl, IReadOnlyCollection<string> recipients);
    Task SendCandidateNominationInvitationAsync(string candidateName, string toEmail, string nominationDetailsUrl, DateTime expiresAt);
    Task SendCandidateNominationDetailsSubmittedNotificationAsync(string candidateName, string candidateReviewUrl, IReadOnlyCollection<string> recipients);
}
