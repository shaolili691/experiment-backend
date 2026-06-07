public class QmsDocumentCreateDto
{
    public string DocumentNumber { get; set; } = null!;
    public string Title { get; set; } = null!;
    public string Description { get; set; } = null!;
    public string Category { get; set; } = null!;
    public QmsDocumentStatus Status { get; set; }
    public string CurrentVersion { get; set; } = null!;
    public string CreatedBy { get; set; } = null!;
    public string? UpdatedBy { get; set; }
    public bool IsActive { get; set; } = true;
    public IFormFile? File { get; set; }
}
