public interface IS3StorageService
{
    Task<S3UploadResult> UploadAsync(Stream stream, string key, string contentType, string? bucket = null, CancellationToken cancellationToken = default);

    Task DeleteAsync(string key, string? bucket = null, CancellationToken cancellationToken = default);

    Task<string> GetPreSignedUrlAsync(string key, TimeSpan expiresIn, string? bucket = null);
}
