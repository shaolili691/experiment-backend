public class QmsDocument
{
    public Guid Id { get; set; }

    // 文档编号（QMS-SOP-2024-001）
    public string DocumentNumber { get; set; } = null!;

    // 文档标题
    public string Title { get; set; } = null!;

    // 文档描述
    public string Description { get; set; } = null!;

    // 文档类别（SOP / WI / FORM / PROC）
    public string Category { get; set; } = null!;

    // 当前状态：Draft / Review / Approved / Obsolete
    public QmsDocumentStatus Status { get; set; }

    // 当前生效版本号（如 2.0）
    public string CurrentVersion { get; set; } = null!;

    // 草稿文件地址（未批准时暂存）
    public string? DraftFileUrl { get; set; }

    // 创建信息
    public DateTime CreatedAt { get; set; }
    public string CreatedBy { get; set; } = null!;

    // 最近更新
    public DateTime? UpdatedAt { get; set; }
    public string? UpdatedBy { get; set; }

    // 是否有效（软删除）
    public bool IsActive { get; set; } = true;

    // 导航属性
    public ICollection<QmsDocumentVersion> Versions { get; set; } = new List<QmsDocumentVersion>();
}
