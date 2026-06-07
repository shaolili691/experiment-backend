public class Material
{
  public int Id { get; set; }
  public required string ProductId { get; set; }// 产品唯一标识符,=MaterialCode
  public required string Name { get; set; }
  public decimal? Size { get; set; } // 规格（如 0.8kg）
  public string? PackType { get; set; } // 包装类型（如 CAN, Sachet）
  public required string Type { get; set; } // "RawMaterial" / "Product"
  public required string Unit { get; set; }
  public string? UUID { get; set; }
  public MaterialUnitConversion? MaterialUnitConversion { get; set; } // 导航属性，一对一关系

  public decimal MinStock { get; set; }

  // 新增字段（用于配方场景）
  public int? StageId { get; set; }            // 可为空，表示是否属于某个产品阶段
  public string? StageName { get; set; }       // 产品完整名称（如 Stage 1 800g）
  public string? Product { get; set; }         // 产品系列名（如 Healtra）
  public string? Category { get; set; }        // 类别（如 Packaging / Raw Material）
  public string? Description { get; set; }     // 描述（例如“CAN Healtra Stage 1”）
  public string? Supplier { get; set; }        // 供应商
  public double? PerBlend { get; set; }        // 每次混合的用量
  public double? Percent2 { get; set; }        // 配比占比 %
  public double? TotalKg2 { get; set; }        // 占比换算后的重量,可以存g
}