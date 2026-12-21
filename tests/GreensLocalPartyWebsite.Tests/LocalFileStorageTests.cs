using GreensLocalPartyWebsite.Services;
using Microsoft.AspNetCore.Hosting;
using Microsoft.Extensions.FileProviders;

namespace GreensLocalPartyWebsite.Tests;

public sealed class LocalFileStorageTests
{
    [Fact]
    public async Task SavesFileInsideUploadsDirectoryWithSafeName()
    {
        var root = Path.Combine(Path.GetTempPath(), "greens-local-party-tests", Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(root);

        try
        {
            var environment = new TestWebHostEnvironment(root);
            var storage = new LocalFileStorage(environment);
            await using var content = new MemoryStream("test content"u8.ToArray());

            var publicPath = await storage.SaveAsync(content, "../../unsafe.txt");

            Assert.StartsWith("/uploads/", publicPath);
            var savedPath = Path.Combine(root, "storage", publicPath.TrimStart('/').Replace('/', Path.DirectorySeparatorChar));
            Assert.True(File.Exists(savedPath));
            Assert.Equal("test content", await File.ReadAllTextAsync(savedPath));
            Assert.StartsWith(Path.Combine(root, "storage", "uploads"), savedPath);
        }
        finally
        {
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class TestWebHostEnvironment(string contentRootPath) : IWebHostEnvironment
    {
        public string ApplicationName { get; set; } = nameof(GreensLocalPartyWebsite);
        public string EnvironmentName { get; set; } = "Testing";
        public string WebRootPath { get; set; } = contentRootPath;
        public IFileProvider WebRootFileProvider { get; set; } = new NullFileProvider();
        public string ContentRootPath { get; set; } = contentRootPath;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }
}
