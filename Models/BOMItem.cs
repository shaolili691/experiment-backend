using System.Text.Json.Serialization;

public class BOMItem
{
  public int Id { get; set; }
  public int BOMId { get; set; }
  public required string ProductId { get; set; }
  public decimal? Quantity { get; set; }
  public decimal? Proportion { get; set; }
  public string? Unit { get; set; }
  public string? Remarks { get; set; }
  // 添加 Material 导航属性
  public Material? Material { get; set; }

}