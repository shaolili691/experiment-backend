public class AuditLog
{
    public Guid Id { get; set; }

    public DateTime Timestamp { get; set; }

    public string User { get; set; } = null!;
    public string Action { get; set; } = null!;

    public Guid? DocumentId { get; set; }
    public Guid? DocumentVersionId { get; set; }

    public string Detail { get; set; } = null!;
    public string IpAddress { get; set; } = null!;
}
