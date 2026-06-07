using System.Text;

/// <summary>
/// Template1 BOM 导入策略实现，负责解析特定模板格式的BOM文件。
/// </summary>
public class Template1BomImportStrategy : IBomImportStrategy
{
  private readonly AppDbContext _context;

  public Template1BomImportStrategy(AppDbContext context)
  {
    _context = context;
  }

  /// <summary>
  /// 解析指定的BOM文件流，返回每个BOM的解析结果。
  /// </summary>
  /// <param name="fileStream">上传的BOM文件流（CSV格式，带表头）</param>
  /// <returns>
  /// 返回一个BomImportResult列表，每个元素代表一个BOM及其解析状态（包含成功项和错误行）。
  /// </returns>
  public async Task<List<BomImportResult>> ParseAsync(Stream fileStream)
  {
    // 查询所有物料ID，用于后续校验
    var allMaterialIds = _context.Materials.Select(m => m.ProductId).ToHashSet();
    using var reader = new StreamReader(fileStream, Encoding.UTF8);
    bool isFirstLine = true;
    // 按 (ProductId, Version) 分组，收集每个BOM的所有明细
    var bomDict = new Dictionary<(string ProductId, string Version), List<(string line, BOMItem item, string itemCode)>>();

    while (!reader.EndOfStream)
    {
      var line = await reader.ReadLineAsync();
      if (isFirstLine)
      {
        // 跳过表头
        isFirstLine = false;
        continue;
      }
      var values = line.Split(',');
      if (values.Length < 9) continue;

      var productId = values[0].Trim();
      var version = values[2].Trim();
      var itemCode = values[3].Trim();
      var proportion = values[5].Trim();
      var quantity = int.TryParse(values[6], out var qty) ? qty : 0;
      var unit = values[7].Trim();
      var remarks = values[8].Trim();

      decimal.TryParse(proportion, out var proportionValue);

      var key = (productId, version);
      if (!bomDict.ContainsKey(key))
        bomDict[key] = new List<(string, BOMItem, string)>();
      bomDict[key].Add((line, new BOMItem
      {
        ProductId = itemCode,
        Proportion = proportionValue,
        Quantity = quantity,
        Unit = unit,
        Remarks = remarks
      }, itemCode));
    }

    var results = new List<BomImportResult>();
    foreach (var kv in bomDict)
    {
      var productId = kv.Key.ProductId;
      var version = kv.Key.Version;
      var items = kv.Value;

      // 校验明细物料是否存在
      var notExistItems = items.Where(x => !allMaterialIds.Contains(x.itemCode)).ToList();

      if (notExistItems.Any())
      {
        results.Add(new BomImportResult
        {
          ProductId = productId,
          Version = version,
          Items = null,
          ErrorLines = notExistItems.Select(x => x.line).ToList()
        });
        continue;
      }

      // 校验主物料是否存在
      if (!allMaterialIds.Contains(productId))
      {
        var firstLine = items.First().line;
        var firstValues = firstLine.Split(',');
        var productName = firstValues.Length > 1 ? firstValues[1].Trim() : "";

        results.Add(new BomImportResult
        {
          ProductId = productId,
          Version = version,
          Items = null,
          ErrorLines = new List<string> { $"主物料不存在: {productId} {productName}" }
        });
        continue;
      }

      // 正常BOM
      results.Add(new BomImportResult
      {
        ProductId = productId,
        Version = version,
        Items = items.Select(x => x.item).ToList(),
        ErrorLines = new List<string>()
      });
    }

    return results;
  }
}