using System.Text;

public class BomService
{
  private readonly AppDbContext _context;
  private readonly IServiceProvider _serviceProvider;
  public BomService(AppDbContext context, IServiceProvider serviceProvider)
  {
    _context = context;
    _serviceProvider = serviceProvider;
  }

  public async Task<(int SuccessCount, List<object> ErrorBoms)> ImportAsync(Stream fileStream, string templateName)
  {
    // 拼接策略类名
    var strategyTypeName = $"{templateName.First().ToString().ToUpper()}{templateName.Substring(1).ToLower()}BomImportStrategy";
    Console.WriteLine($"Using strategy: {strategyTypeName}");
    // 查找对应的策略类型
    var strategyType = typeof(BomService).Assembly.GetTypes()
        .FirstOrDefault(t => t.Name.Equals(strategyTypeName, StringComparison.OrdinalIgnoreCase) && typeof(IBomImportStrategy).IsAssignableFrom(t));
    if (strategyType == null)
      throw new NotSupportedException("不支持的BOM导入模板类型");

    // 按需从容器解析策略实例
    var strategy = (IBomImportStrategy)_serviceProvider.GetRequiredService(strategyType);

    var results = await strategy.ParseAsync(fileStream);

    // 下面是入库和错误处理逻辑，可复用
    int successCount = 0;
    var errorBoms = new List<object>();

    foreach (var result in results)
    {
      if (result.ErrorLines != null && result.ErrorLines.Any())
      {
        errorBoms.Add(new
        {
          ProductId = result.ProductId,
          Version = result.Version,
          BlendSize = result.BlendSize,
          ErrorLines = result.ErrorLines
        });
        continue;
      }

      var bom = new BOM
      {
        ProductId = result.ProductId,
        Version = result.Version,
        BlendSize = result.BlendSize, // 使用新属性
        CreatedAt = DateTime.UtcNow
      };
      _context.BOMs.Add(bom);
      await _context.SaveChangesAsync();

      foreach (var item in result.Items)
      {
        item.BOMId = bom.Id;
        _context.BOMItems.Add(item);
      }
      await _context.SaveChangesAsync();
      successCount++;
    }

    return (successCount, errorBoms);
  }
}