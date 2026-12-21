using GreensLocalPartyWebsite.Data;
using GreensLocalPartyWebsite.Models;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace GreensLocalPartyWebsite.Tests;

public sealed class DatabasePersistenceTests
{
    [Fact]
    public async Task ContactMessagePersistsAcrossDbContextInstances()
    {
        await using var connection = new SqliteConnection("Data Source=:memory:");
        await connection.OpenAsync();
        var options = new DbContextOptionsBuilder<LocalPartyDbContext>()
            .UseSqlite(connection)
            .Options;

        await using (var writeDb = new LocalPartyDbContext(options))
        {
            await writeDb.Database.EnsureCreatedAsync();
            writeDb.ContactMessages.Add(new ContactMessage
            {
                Name = "Alex Example",
                Email = "alex@example.test",
                Subject = "A question",
                Message = "Please get in touch."
            });
            await writeDb.SaveChangesAsync();
        }

        await using var readDb = new LocalPartyDbContext(options);
        var saved = await readDb.ContactMessages.SingleAsync();

        Assert.Equal("Alex Example", saved.Name);
        Assert.Equal("alex@example.test", saved.Email);
        Assert.Equal("A question", saved.Subject);
    }
}
