using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace GreensLocalPartyWebsite.Tests;

public sealed class WebApplicationTests
{
    [Fact]
    public async Task HealthEndpointReportsHealthyDatabase()
    {
        var root = Path.Combine(Path.GetTempPath(), "greens-local-party-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);
        var databasePath = Path.Combine(root, "localparty.db");
        var previousConnectionString = Environment.GetEnvironmentVariable("ConnectionStrings__LocalParty");
        Environment.SetEnvironmentVariable("ConnectionStrings__LocalParty", $"Data Source={databasePath}");
        try
        {
            using var application = new WebApplicationFactory<Program>();

            using var client = application.CreateClient();
            using var response = await client.GetAsync("/healthz");

            response.EnsureSuccessStatusCode();
            Assert.Contains("Healthy", await response.Content.ReadAsStringAsync());
        }
        finally
        {
            Environment.SetEnvironmentVariable("ConnectionStrings__LocalParty", previousConnectionString);
            Directory.Delete(root, recursive: true);
        }
    }
}
