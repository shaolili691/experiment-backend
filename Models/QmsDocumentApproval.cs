public class QmsDocumentApproval
{
    public Guid Id { get; set; }

    public Guid DocumentId { get; set; }
    public Guid DocumentVersionId { get; set; }

    // 审批人
    public string Approver { get; set; } = null!;

    // 审批级别（1级 / 2级 / 3级）
    public int ApprovalLevel { get; set; }

    // Approved / Rejected / Pending
    public ApprovalAction Action { get; set; }

    public string? Comment { get; set; }

    public DateTime? ActionAt { get; set; }
}
