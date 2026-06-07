public class ProductWithMaterialDto
{
  public int Id { get; set; }
  public string ProductId { get; set; } = string.Empty;
  public decimal GrossWeight { get; set; }
  public decimal NetWeight { get; set; }
  public decimal Cube { get; set; }
  public decimal CartonSize { get; set; }

  public decimal ProductPrice { get; set; }

  // Material 的名称
  public string? Name { get; set; }

}