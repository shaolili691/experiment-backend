public class MaterialCostDto
{
  public int? Id { get; set; }   // Create 时可为空，Update/List 时有值

  public string ProductId { get; set; } = string.Empty;

  public string ProductName { get; set; } = string.Empty;

  public decimal Cost { get; set; }

  public string CostUnit { get; set; } = string.Empty;
}
