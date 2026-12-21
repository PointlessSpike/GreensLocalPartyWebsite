using GreensLocalPartyWebsite.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;

namespace GreensLocalPartyWebsite.Tests;

public sealed class SmtpEmailSenderTests
{
    [Fact]
    public async Task MissingSmtpConfigurationDoesNotThrow()
    {
        var configuration = new ConfigurationBuilder().Build();
        var sender = new SmtpEmailSender(configuration, NullLogger<SmtpEmailSender>.Instance);

        await sender.SendContactAsync(
            "Alex Example",
            "alex@example.test",
            "A question",
            "Please get in touch.");
    }
}
