public class QmsDocumentVersion
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }
    public QmsDocument Document { get; set; } = null!;

    // 版本号：1.0 / 1.1 / 2.0
    public string Version { get; set; } = null!;

    // 版本状态
    public QmsDocumentStatus Status { get; set; }

    // 是否当前生效版本
    public bool IsActive { get; set; }

    // 版本变更说明
    public string ChangeLog { get; set; } = null!;

    // 文件信息
    public string FileName { get; set; } = null!;
    public string FileUrl { get; set; } = null!;
    public long FileSize { get; set; }

    // 创建信息
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = null!;
}
