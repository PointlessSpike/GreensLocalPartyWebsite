using System.Net;
using System.Net.Mail;
namespace GreensLocalPartyWebsite.Services;
public interface IFileStorage { Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default); }
public sealed class LocalFileStorage(IWebHostEnvironment environment) : IFileStorage
{
    public async Task<string> SaveAsync(Stream content, string fileName, CancellationToken cancellationToken = default)
    {
        var safeName = Path.GetFileName(fileName); var relative = Path.Combine("uploads", $"{Guid.NewGuid():N}-{safeName}");
        var path = Path.Combine(environment.ContentRootPath, "storage", relative); Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        await using var output = File.Create(path); await content.CopyToAsync(output, cancellationToken); return "/uploads/" + Path.GetFileName(relative);
    }
}
public interface IEmailSender { Task SendContactAsync(string name, string email, string subject, string message, CancellationToken cancellationToken = default); }
public sealed class SmtpEmailSender(IConfiguration configuration, ILogger<SmtpEmailSender> logger) : IEmailSender
{
    public async Task SendContactAsync(string name, string email, string subject, string message, CancellationToken cancellationToken = default)
    {
        var host = configuration["Smtp:Host"]; var recipient = configuration["Contact:Recipient"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(recipient)) { logger.LogInformation("SMTP is not configured; contact message from {Email} was stored locally.", email); return; }
        using var client = new SmtpClient(host, configuration.GetValue<int?>("Smtp:Port") ?? 587) { EnableSsl = configuration.GetValue("Smtp:EnableSsl", true) };
        var user = configuration["Smtp:Username"]; var password = configuration["Smtp:Password"]; if (!string.IsNullOrWhiteSpace(user)) client.Credentials = new NetworkCredential(user, password);
        using var mail = new MailMessage(email, recipient, subject, $"From: {name} <{email}>\n\n{message}");
        await client.SendMailAsync(mail, cancellationToken);
    }
}
