using System.Net;
using System.Net.Mail;
using GreensLocalPartyWebsite.IServices;
using GreensLocalPartyWebsite.Models;

namespace GreensLocalPartyWebsite.Services;

public sealed class LocalBlobStorageService(IWebHostEnvironment environment) : IBlobStorageService
{
    public async Task<string> UploadAsync(IFormFile file, string containerName)
    {
        await using var stream = file.OpenReadStream();
        return await SaveAsync(stream, containerName, file.FileName, file.ContentType);
    }

    public async Task UploadAsync(Stream content, string containerName, string blobName, string contentType)
    {
        await SaveAsync(content, containerName, blobName, contentType);
    }

    public Task<Stream> DownloadAsync(string containerName, string blobName)
    {
        var path = GetPath(containerName, blobName);
        if (!File.Exists(path))
            throw new FileNotFoundException("The requested uploaded file was not found.", path);
        return Task.FromResult<Stream>(File.OpenRead(path));
    }

    private async Task<string> SaveAsync(Stream content, string containerName, string blobName, string contentType)
    {
        var safeContainer = Path.GetFileName(containerName);
        var safeName = $"{Guid.NewGuid():N}-{Path.GetFileName(blobName)}";
        var directory = Path.Combine(environment.ContentRootPath, "storage", safeContainer);
        Directory.CreateDirectory(directory);
        var path = Path.Combine(directory, safeName);
        await using var output = File.Create(path);
        await content.CopyToAsync(output);
        return $"/uploads/{safeContainer}/{safeName}";
    }

    private string GetPath(string containerName, string blobName)
    {
        var relative = blobName.TrimStart('/').Replace('/', Path.DirectorySeparatorChar);
        return Path.Combine(environment.ContentRootPath, "storage", Path.GetFileName(containerName), relative);
    }
}

public sealed class SmtpEmailService(IConfiguration configuration, ILogger<SmtpEmailService> logger) : IEmailService
{
    public Task SendMemberSignupConfirmationAsync(string toName, string toEmail) =>
        SendAsync(toEmail, "Membership signup received", $"Hello {toName},\n\nYour signup has been received.");

    public Task SendMemberWelcomeEmailAsync(string toName, string toEmail, string setPasswordUrl) =>
        SendAsync(toEmail, "Welcome", $"Hello {toName},\n\nComplete your account setup here:\n{setPasswordUrl}");

    public Task SendWebsiteContactMessageAsync(string senderName, string senderEmail, string subject, string message) =>
        SendAsync(GetContactRecipient(), subject, $"From: {senderName} <{senderEmail}>\n\n{message}");

    public Task SendCandidateContactMessageAsync(string candidateName, string candidateEmail, string senderName, string senderEmail, string subject, string message) =>
        SendAsync(candidateEmail, subject, $"From: {senderName} <{senderEmail}>\n\n{message}");

    public Task SendCandidateSignupNotificationAsync(string candidateName, string? candidateEmail, int electionYear, string? reasonForStanding, string candidateDetailsUrl, IReadOnlyCollection<string> recipients) =>
        SendManyAsync(recipients, $"New candidate registration: {candidateName}", $"Election: {electionYear}\nCandidate: {candidateName}\nDetails: {candidateDetailsUrl}\n\n{reasonForStanding}");

    public Task SendCandidateNominationInvitationAsync(string candidateName, string toEmail, string nominationDetailsUrl, DateTime expiresAt) =>
        SendAsync(toEmail, "Nomination details", $"Hello {candidateName},\n\nComplete your nomination details here:\n{nominationDetailsUrl}\n\nThis link expires at {expiresAt:u}.");

    public Task SendCandidateNominationDetailsSubmittedNotificationAsync(string candidateName, string candidateReviewUrl, IReadOnlyCollection<string> recipients) =>
        SendManyAsync(recipients, $"Nomination details submitted: {candidateName}", candidateReviewUrl);

    private Task SendManyAsync(IEnumerable<string> recipients, string subject, string body) =>
        Task.WhenAll(recipients.Where(r => !string.IsNullOrWhiteSpace(r)).Select(r => SendAsync(r, subject, body)));

    private async Task SendAsync(string recipient, string subject, string body)
    {
        var host = configuration["Smtp:Host"];
        if (string.IsNullOrWhiteSpace(host))
        {
            logger.LogInformation("SMTP is not configured; email to {Recipient} was not sent.", recipient);
            return;
        }

        using var client = new SmtpClient(host, configuration.GetValue<int?>("Smtp:Port") ?? 587)
        {
            EnableSsl = configuration.GetValue("Smtp:EnableSsl", true)
        };
        var username = configuration["Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, configuration["Smtp:Password"]);

        using var mail = new MailMessage(configuration["Smtp:From"] ?? username ?? recipient, recipient, subject, body);
        await client.SendMailAsync(mail);
    }

    private string GetContactRecipient() =>
        configuration["Contact:Recipient"] ?? configuration["Smtp:From"]
        ?? throw new InvalidOperationException("Contact:Recipient or Smtp:From must be configured.");
}
