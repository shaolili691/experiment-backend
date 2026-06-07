public class S3UploadResult
{
    public string Bucket { get; set; } = null!;
    public string Key { get; set; } = null!;
    public string Url { get; set; } = null!;
    public string? ETag { get; set; }
}
