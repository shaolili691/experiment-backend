public class S3Options
{
    public string BucketName { get; set; } = string.Empty;
    public string Region { get; set; } = "ap-southeast-1";
    public string? AccessKeyId { get; set; }
    public string? SecretAccessKey { get; set; }
    public string? ServiceUrl { get; set; }
    public bool UsePathStyle { get; set; } = false;
    public string? PublicBaseUrl { get; set; }
}
