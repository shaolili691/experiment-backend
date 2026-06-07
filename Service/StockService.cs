using System.Text;

public class StockService
{
  private readonly AppDbContext _context;

  public StockService(AppDbContext context)
  {
    _context = context;
  }

  public async Task<(int SuccessCount, List<object> ErrorStocks)> ImportAsync(Stream fileStream)
  {
    using var reader = new StreamReader(fileStream, Encoding.UTF8);
    bool isFirstLine = true;
    var stocksToAdd = new List<Stock>();
    var errorStocks = new List<object>();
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
      if (values.Length < 2)
      {
        errorStocks.Add(new { Line = line, Error = "字段数不足" });
        continue;
      }

      var productId = values[0];
      if (string.IsNullOrWhiteSpace(productId))
      {
        errorStocks.Add(new { Line = line, Error = "ProductId 为空" });
        continue;
      }

      // 校验 ProductId 是否存在
      var material = _context.Materials.FirstOrDefault(m => m.ProductId == productId);
      if (material == null)
      {
        errorStocks.Add(new { Line = line, Error = $"ProductId 不存在: {productId}" });
        continue;
      }

      var quantityStr = values[1].Replace(",", "");
      if (!decimal.TryParse(quantityStr, out var quantity))
      {
        errorStocks.Add(new { Line = line, Error = "Quantity 格式错误" });
        continue;
      }

      try
      {
        var existingStock = _context.Stocks.FirstOrDefault(s => s.ProductId == productId);
        if (existingStock != null)
        {
          existingStock.Quantity = quantity; // 更新数量
        }
        else
        {
          var stock = new Stock
          {
            ProductId = productId,
            Quantity = quantity
          };
          stocksToAdd.Add(stock); // 新增
        }
        successCount++;
      }
      catch (Exception ex)
      {
        errorStocks.Add(new { Line = line, Error = ex.Message });
      }
    }
    if (stocksToAdd.Any())
      _context.Stocks.AddRange(stocksToAdd);

    await _context.SaveChangesAsync();

    return (successCount, errorStocks);
  }
}