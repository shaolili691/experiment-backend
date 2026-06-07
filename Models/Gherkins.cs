using System.Numerics;

public class Gherkins
{
    public int Id { get; set; }
    public int convertcodes_id { get; set; }
    public required string name { get; set; }
    public string? definitions { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
