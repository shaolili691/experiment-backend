using System.Numerics;

public class Schema_gherkins
{
    public int Id { get; set; }
    public int specification_id { get; set; }
    
    public int schema_id { get; set; }
    public int convertedcodes_id { get; set; }
    public int gherkin_id { get; set; }
    public string? Description { get; set; }
    public DateTime MatchedAt { get; set; } = DateTime.UtcNow;
    public string MatchedBy { get; set; } = string.Empty;
}
