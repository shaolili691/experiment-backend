using ExtendedNumerics;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class Product
{
  [Key]
  public int Id { get; set; }  // Product 主键

  public string? ProductId { get; set; }

  public decimal GrossWeight { get; set; }
  public decimal NetWeight { get; set; }

  public decimal Cube { get; set; }

  public decimal ProductPrice { get; set; }

  public int CartonSize { get; set; }





  // 导航属性（可选）
  [ForeignKey("ProductId")]
  public Material? MaterialProduct { get; set; }
}