namespace GreensLocalPartyWebsite.IServices
{
    public interface IBlobStorageService
    {
        Task<string> UploadAsync(IFormFile file, string containerName);
        Task UploadAsync(Stream content, string containerName, string blobName, string contentType);
        Task<Stream> DownloadAsync(string containerName, string blobName);
    }
}
