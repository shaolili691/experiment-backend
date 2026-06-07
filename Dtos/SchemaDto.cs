public class SchemaDto
{
    public int Id { get; set; }
    public int SpecificationId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateSchemaRequest
{
    public int SpecificationId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
}

public class UpdateSchemaRequest
{
    public int SpecificationId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
}
