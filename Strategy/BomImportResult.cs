public class BomImportResult
{
  public string ProductId { get; set; }
  public string Version { get; set; }
  public int BlendSize { get; set; } // 添加 BlendSize 属性
  public List<BOMItem> Items { get; set; }
  public List<string> ErrorLines { get; set; }
}