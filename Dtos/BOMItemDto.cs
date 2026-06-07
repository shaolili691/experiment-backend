public class BOMItemDto
{
  public int Id { get; set; }
  public int BOMId { get; set; }
  public string ProductId { get; set; }
  public string? Unit { get; set; }
  public decimal? Quantity { get; set; }
  public decimal? Proportion { get; set; }

  public MaterialDto? Material { get; set; }
}