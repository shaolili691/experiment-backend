public class MaterialUnitConversion
{
  public int Id { get; set; }
  public required string ProductId { get; set; } // 对应的材料 ProductId
  public required decimal UnitValue { get; set; }   // 原单位值
  public required string UnitCode { get; set; }     //  原单位
  public required decimal CorrespondingUnitValue { get; set; } // 转换后的单位值
  public required string CorrespondingUnitCode { get; set; } // 转换后的单位
}