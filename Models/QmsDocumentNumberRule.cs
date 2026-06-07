public class QmsDocumentNumberRule
{
    public Guid Id { get; set; }

    public string Prefix { get; set; } = null!;      // QMS-SOP
    public string Category { get; set; } = null!;    // SOP
    public bool IncludeYear { get; set; }
    public bool IncludeMonth { get; set; }
    public string SequenceFormat { get; set; } = "001";
    public string Separator { get; set; } = "-";

    public bool IsActive { get; set; } = true;
}
