public class CalculateMaterialsRequest
{
  public List<int> OrderIds { get; set; }
  public int BlendAdjust { get; set; } // 新增参数：混合调整系数

  public int LossRate { get; set; } // 新增参数：损耗率

}