using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

public class SimpleSalesOrder
{
  [Key]
  [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
  public int Id { get; set; } // 主键，自增

  [Required]
  public string ProductId { get; set; } // 外键，关联 Product

  [ForeignKey("ProductId")]
  public Material? Product { get; set; } // 导航属性

  [Required]
  public decimal Quantity { get; set; } // 数量

  [Required]
  [StringLength(20)]
  public string Unit { get; set; } // 单位，例如 "kg", "pcs"

  [Required]
  public DateTime OrderDate { get; set; } // 销售日期
}