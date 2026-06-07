public class MaterialDto
{
  public int Id { get; set; }
  public string ProductId { get; set; }
  public string Name { get; set; }
  public string Type { get; set; }
  public string Unit { get; set; }

  public decimal? StockQuantity { get; set; }

  public List<MaterialBomInfo>? MaterialBomInfos { get; set; }

}

public record MaterialBomInfo
{
  public string ProductId { get; set; }

  public string Name { get; set; }
  public decimal? Size { get; set; }
  public decimal BlendSize { get; set; }
  public decimal? BomQuantity { get; set; }
}