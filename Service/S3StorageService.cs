using Amazon.S3;
using Amazon.S3.Model;
using Microsoft.Extensions.Options;

public class S3StorageService : IS3StorageService
{
    private readonly IAmazonS3 _s3;
    private readonly S3Options _options;

    public S3StorageService(IAmazonS3 s3, IOptions<S3Options> options)
    {
        _s3 = s3;
        _options = options.Value;
    }

    public async Task<S3UploadResult> UploadAsync(Stream stream, string key, string contentType, string? bucket = null, CancellationToken cancellationToken = default)
    {
        var targetBucket = string.IsNullOrWhiteSpace(bucket) ? _options.BucketName : bucket;
        if (string.IsNullOrWhiteSpace(targetBucket))
            throw new InvalidOperationException("S3 bucket name is not configured.");

        var putRequest = new PutObjectRequest
        {
            BucketName = targetBucket,
            Key = key,
            InputStream = stream,
            ContentType = contentType
        };

        var response = await _s3.PutObjectAsync(putRequest, cancellationToken);

        return new S3UploadResult
        {
            Bucket = targetBucket,
            Key = key,
            ETag = response.ETag,
            Url = BuildPublicUrl(targetBucket, key)
        };
    }

    public async Task DeleteAsync(string key, string? bucket = null, CancellationToken cancellationToken = default)
    {
        var targetBucket = string.IsNullOrWhiteSpace(bucket) ? _options.BucketName : bucket;
        if (string.IsNullOrWhiteSpace(targetBucket))
            throw new InvalidOperationException("S3 bucket name is not configured.");

        var request = new DeleteObjectRequest
        {
            BucketName = targetBucket,
            Key = key
        };

        await _s3.DeleteObjectAsync(request, cancellationToken);
    }

    public Task<string> GetPreSignedUrlAsync(string key, TimeSpan expiresIn, string? bucket = null)
    {
        var targetBucket = string.IsNullOrWhiteSpace(bucket) ? _options.BucketName : bucket;
        if (string.IsNullOrWhiteSpace(targetBucket))
            throw new InvalidOperationException("S3 bucket name is not configured.");

        var request = new GetPreSignedUrlRequest
        {
            BucketName = targetBucket,
            Key = key,
            Expires = DateTime.UtcNow.Add(expiresIn)
        };

        var url = _s3.GetPreSignedURL(request);
        return Task.FromResult(url);
    }

    private string BuildPublicUrl(string bucket, string key)
    {
        if (!string.IsNullOrWhiteSpace(_options.PublicBaseUrl))
            return $"{_options.PublicBaseUrl.TrimEnd('/')}/{key}";

        if (!string.IsNullOrWhiteSpace(_options.ServiceUrl))
            return $"{_options.ServiceUrl.TrimEnd('/')}/{bucket}/{key}";

        return $"https://{bucket}.s3.{_options.Region}.amazonaws.com/{key}";
    }
}
