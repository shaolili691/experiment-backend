// Remove incorrect using directive if types are in the same namespace or update to correct namespace

public class BOMDto
{
  public int Id { get; set; }
  public string ProductId { get; set; }
  public string Version { get; set; }
  public decimal? BlendSize { get; set; }
  public decimal? LossRate { get; set; }
  public DateTime CreatedAt { get; set; }
  public MaterialDto? Product { get; set; }
  public List<BOMItemDto>? Items { get; set; }
  public List<BOMItemDto>? PackagingItems { get; set; }

}
