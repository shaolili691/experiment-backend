public class SchemaGherkinsDto
{
    public int Id { get; set; }
    public int SpecificationId { get; set; }
    public int SchemaId { get; set; }
    public int ConvertedcodesId { get; set; }
    public int GherkinId { get; set; }
    public string? Description { get; set; }
    public DateTime MatchedAt { get; set; }
    public string MatchedBy { get; set; } = string.Empty;
}

public class CreateSchemaGherkinsRequest
{
    public int SpecificationId { get; set; }
    public int SchemaId { get; set; }
    public int ConvertedcodesId { get; set; }
    public int GherkinId { get; set; }
    public string? Description { get; set; }
    public string MatchedBy { get; set; } = string.Empty;
}

public class UpdateSchemaGherkinsRequest
{
    public int Id { get; set; }
    public int SpecificationId { get; set; }
    public int SchemaId { get; set; }
    public int ConvertedcodesId { get; set; }
    public int GherkinId { get; set; }
    public string? Description { get; set; }
    public string MatchedBy { get; set; } = string.Empty;
}
