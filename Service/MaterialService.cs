using System.Text;

public class MaterialService
{
  private readonly AppDbContext _context;

  public MaterialService(AppDbContext context)
  {
    _context = context;
  }

  public async Task<(int SuccessCount, List<object> ErrorBoms)> ImportAsync(Stream fileStream)
  {
    using var reader = new StreamReader(fileStream, Encoding.UTF8);
    bool isFirstLine = true;
    var materialsToAdd = new List<Material>();
    var errorMaterials = new List<object>();
    int successCount = 0;

    while (!reader.EndOfStream)
    {
      var line = await reader.ReadLineAsync();
      if (isFirstLine)
      {
        isFirstLine = false;
        continue; // 跳过表头行
      }

      var values = line.Split(',');

      // 校验列数
      if (values.Length < 6)
      {
        errorMaterials.Add(new { Line = line, Error = "字段数不足" });
        continue;
      }

      var productId = values[0];
      if (string.IsNullOrWhiteSpace(productId))
      {
        errorMaterials.Add(new { Line = line, Error = "ProductId 为空" });
        continue;
      }

      var type = values[2];
      // int? size = null;
      // if (!string.IsNullOrWhiteSpace(values[2]))
      // {
      //   if (!int.TryParse(values[2], out var parsedSize))
      //   {
      //     errorMaterials.Add(new { Line = line, Error = "Size 格式错误" });
      //     continue;
      //   }
      //   size = parsedSize;
      // }

      // type 为 FinishedGoods 时，size 必须不为空
      if (type == "FinishedGoods")
      {
        errorMaterials.Add(new { Line = line, Error = "FinishedGoods 类型的 Size 不能为空" });
        continue;
      }

      try
      {
        var existingMaterial = _context.Materials.FirstOrDefault(m => m.ProductId == productId);

        if (existingMaterial != null)
        {
          // 更新已有物料
          existingMaterial.Name = values[1];
          // existingMaterial.Size = size;
          existingMaterial.Type = values[2];
          existingMaterial.Unit = values[3];
          existingMaterial.Description = values[4];
          // existingMaterial.PackType = values[6];
          // 可补充其它字段
        }
        else
        {
          // 新增物料
          var material = new Material
          {
            ProductId = values[0],
            Name = values[1],
            // Size = size,
            Type = values[2],
            Unit = values[3],
            Description = values[4],
            UUID = values[5],
            // PackType = values[6],
            MinStock = 0 // 必填字段，给默认值或后续补充
          };
          materialsToAdd.Add(material);
        }
        successCount++;
      }
      catch (Exception ex)
      {
        errorMaterials.Add(new { Line = line, Error = ex.Message });
      }
    }

    if (materialsToAdd.Any())
      _context.Materials.AddRange(materialsToAdd);

    await _context.SaveChangesAsync();

    return (successCount, errorMaterials);
  }
}