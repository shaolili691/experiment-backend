using System.Text;
using NPOI.SS.UserModel;
using NPOI.XSSF.UserModel;

/// <summary>
/// Template2 BOM 导入策略实现，负责解析特定模板格式的 BOM 文件。
/// </summary>
public class Template2BomImportStrategy : IBomImportStrategy
{
  private readonly AppDbContext _context;

  public Template2BomImportStrategy(AppDbContext context)
  {
    _context = context;
  }

  /// <summary>
  /// 解析指定的 BOM 文件流，返回每个 BOM 的解析结果。
  /// </summary>
  /// <param name="fileStream">上传的 BOM 文件流（支持 Excel 宽表格式）</param>
  /// <returns>BomImportResult 列表</returns>
  public Task<List<BomImportResult>> ParseAsync(Stream fileStream)
  {
    var allMaterialIds = _context.Materials
        .Select(m => m.ProductId)
        .ToHashSet(StringComparer.OrdinalIgnoreCase);

    try
    {
      fileStream.Position = 0;
      IWorkbook workbook = new XSSFWorkbook(fileStream);
      var sheet = workbook.GetSheetAt(0);

      // 检查是否为宽表格式（第2行包含 "Material Code"）
      var headerCheck = sheet.GetRow(1)?.GetCell(1)?.ToString();
      if (!string.IsNullOrEmpty(headerCheck) &&
          headerCheck.Contains("Material Name", StringComparison.OrdinalIgnoreCase))
      {
        var results = ParseWideTable(sheet, allMaterialIds);
        return Task.FromResult(results);
      }
    }
    catch
    {
      // 如果不是 Excel 格式，这里可以扩展 CSV 解析逻辑
      return Task.FromResult(new List<BomImportResult>());
    }

    // 格式不匹配时返回空列表
    return Task.FromResult(new List<BomImportResult>());
  }

  private List<BomImportResult> ParseWideTable(ISheet sheet, HashSet<string> allMaterialIds)
  {
    var results = new List<BomImportResult>();

    // item code 从第一行（索引0）第5列（索引4）开始
    var headerRow = sheet.GetRow(0);
    if (headerRow == null) return results;

    var itemCodes = Enumerable.Range(4, headerRow.LastCellNum - 4)
        .Select(col => headerRow.GetCell(col)?.ToString()?.Trim())
        .ToList();

    // 主物料从第三行开始（索引2）
    for (int rowIdx = 2; rowIdx <= sheet.LastRowNum; rowIdx++)
    {
      var row = sheet.GetRow(rowIdx);
      if (row == null) continue;

      var productId = row.GetCell(0)?.ToString()?.Trim();
      if (string.IsNullOrEmpty(productId)) continue;
      // 新增：读取 blendSize 字段（假设在第3列，索引2）
      int blendSize = 0;
      var blendSizeCell = row.GetCell(2);
      if (blendSizeCell != null)
      {
        if (blendSizeCell.CellType == CellType.Numeric)
        {
          blendSize = (int)blendSizeCell.NumericCellValue;
        }
        else if (blendSizeCell.CellType == CellType.String)
        {
          int.TryParse(blendSizeCell.StringCellValue, out blendSize);
        }
      }
      var bomItems = new List<BOMItem>();

      for (int col = 4; col < row.LastCellNum; col++)
      {
        var cell = row.GetCell(col);
        if (cell == null) continue;

        decimal proportion = 0;

        // 根据单元格类型处理比例值
        if (cell.CellType == CellType.String)
        {
          var proportionStr = cell.StringCellValue?.Trim();
          if (string.IsNullOrEmpty(proportionStr)) continue;

          if (!decimal.TryParse(proportionStr.Replace("%", ""), out proportion))
          {
            // 解析失败跳过
            continue;
          }
          // 这里 proportion 就是字符串形式的百分数整数，如 "90"
        }
        else if (cell.CellType == CellType.Numeric)
        {
          // Excel 百分比格式，实际数值是小数，例如 0.9，转换成百分数整数需乘以100
          proportion = (decimal)cell.NumericCellValue * 100m;
        }
        else
        {
          // 其它类型忽略
          continue;
        }

        var itemCode = itemCodes[col - 4];
        if (!string.IsNullOrEmpty(itemCode))
        {
          bomItems.Add(new BOMItem
          {
            ProductId = itemCode,
            Proportion = proportion,
            Quantity = 0,
            Unit = "",
            Remarks = ""
          });
        }
      }

      if (!bomItems.Any()) continue;

      results.Add(ValidateAndBuildResult(productId, blendSize, bomItems, allMaterialIds));
    }

    return results;
  }



  private BomImportResult ValidateAndBuildResult(string productId, int blendSize, List<BOMItem> bomItems, HashSet<string> allMaterialIds)
  {
    if (!allMaterialIds.Contains(productId))
    {
      return new BomImportResult
      {
        ProductId = productId,
        Version = "1.0",
        Items = null,
        ErrorLines = new List<string> { $"主物料不存在: {productId}" }
      };
    }

    var notExistItems = bomItems.Where(x => !allMaterialIds.Contains(x.ProductId)).ToList();
    if (notExistItems.Any())
    {
      return new BomImportResult
      {
        ProductId = productId,
        Version = "1.0",
        Items = null,
        ErrorLines = notExistItems.Select(x => $"子物料不存在: {x.ProductId}").ToList()
      };
    }
    // 用字典保存每个 item 的类型
    var itemTypeDict = bomItems.ToDictionary(
      item => item.ProductId,
      item => _context.Materials.FirstOrDefault(m => m.ProductId == item.ProductId)?.Type ?? ""
    );

    // 新增：校验所有原料（rawmaterial）配料百分比总和为100
    var totalRawMaterialProportion = bomItems
      .Where(x => string.Equals(itemTypeDict[x.ProductId], "RawMaterial", StringComparison.OrdinalIgnoreCase))
      .Sum(x => x.Proportion);
    if (Math.Round(totalRawMaterialProportion ?? 0m, 2) != 100m)
    {
      return new BomImportResult
      {
        ProductId = productId,
        Version = "1.0",
        Items = null,
        ErrorLines = new List<string> { $"原料（rawmaterial）配料百分比总和为 {totalRawMaterialProportion ?? 0m}，不等于100" }
      };
    }
    // 新增：根据主物料 size 计算每个 BOMItem 的 quantity
    var mainMaterial = _context.Materials.FirstOrDefault(m => m.ProductId == productId);
    decimal size = mainMaterial?.Size ?? 0m;
    foreach (var item in bomItems)
    {
      if (string.Equals(itemTypeDict[item.ProductId], "rawmaterial", StringComparison.OrdinalIgnoreCase)
          && item.Proportion > 0 && size > 0)
      {
        item.Quantity = size * item.Proportion / 100m;
      }
      else if (string.Equals(itemTypeDict[item.ProductId], "packagingmaterial", StringComparison.OrdinalIgnoreCase))
      {
        // 如果是包装物料，数量可以设置为0或其他逻辑
        item.Quantity = item.Proportion / 100m;
      }
    }
    // 新增：如果BOM产品已存在，则覆盖原数据
    var existBom = _context.BOMs.FirstOrDefault(b => b.ProductId == productId);
    if (existBom != null)
    {
      // 删除所有 BOMItem
      var existItems = _context.BOMItems.Where(i => i.BOMId == existBom.Id).ToList();
      _context.BOMItems.RemoveRange(existItems);
      // 删除 BOM 主表
      _context.BOMs.Remove(existBom);
      _context.SaveChanges();
    }
    return new BomImportResult
    {
      ProductId = productId,
      Version = "1.0",
      Items = bomItems,
      BlendSize = blendSize, // 默认值或根据实际情况设置
      ErrorLines = new List<string>()
    };
  }
}
