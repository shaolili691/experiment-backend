using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using ExtendedNumerics;

public class DocumentProduct
{
  [Key]
  public int Id { get; set; }

  public string ProductId { get; set; } = string.Empty;
  public string BatchNumber { get; set; } = string.Empty;

  public int CartonQuantity { get; set; }
  public decimal GrossWeight { get; set; }
  public decimal NetWeight { get; set; }

  public decimal UnitQuantity { get; set; }

  public decimal UnitPrice { get; set; }

  public decimal CartonPrice { get; set; }

  public decimal NetAmount { get; set; }

  public decimal AmountToPay { get; set; }

  public decimal Cube { get; set; }

  public DateTime ManufactureDate { get; set; } = DateTime.UtcNow;
  public DateTime ExpiryDate { get; set; } = DateTime.UtcNow;

  // 显式声明外键
  [Required]
  public int DocumentId { get; set; }

  [ForeignKey("DocumentId")]
  public Document? Document { get; set; } = null!;
}
