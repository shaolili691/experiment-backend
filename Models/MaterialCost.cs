using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class MaterialCost
{
  [Key]
  public int Id { get; set; }


  public string? ProductId { get; set; }


  public decimal Cost { get; set; }


  public string CostUnit { get; set; } = string.Empty;


  public DateTime CreatedAt { get; set; }


  public DateTime UpdatedAt { get; set; }

  // 导航属性（可选）
  [ForeignKey("ProductId")]
  public Material? MaterialProduct { get; set; }
}