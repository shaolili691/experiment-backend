using System.Numerics;

public class Schema
{
    public int Id { get; set; }
    public int specificationId { get; set; }
    public required string name { get; set; }
    public string? definitions { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
}
