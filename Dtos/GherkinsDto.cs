public class GherkinsDto
{
    public int Id { get; set; }
    public int ConvertCodesId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime UpdatedAt { get; set; }
}

public class CreateGherkinsRequest
{
    public int ConvertCodesId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
}

public class UpdateGherkinsRequest
{
    public int ConvertCodesId { get; set; }
    public required string Name { get; set; }
    public string? Definitions { get; set; }
    public string? Description { get; set; }
}
