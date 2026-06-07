using System.ComponentModel.DataAnnotations.Schema;

public class BOM
{
  public int Id { get; set; }

  public string ProductId { get; set; }
  public decimal BlendSize { get; set; }
  public decimal LossRate { get; set; }

  public string Version { get; set; }
  public DateTime CreatedAt { get; set; }
  public string? notes { get; set; } // 备注
  [ForeignKey("ProductId")]
  public Material? Product { get; set; }
  public List<BOMItem>? Items { get; set; }

  // 构造函数设置默认值
  public BOM()
  {
    Version = "1.0"; // 默认版本号
  }
}