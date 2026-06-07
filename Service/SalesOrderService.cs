using System.Text;
using Microsoft.EntityFrameworkCore;

public class SalesOrderService
{
  private readonly AppDbContext _context;

  public SalesOrderService(AppDbContext context)
  {
    _context = context;
  }

  public async Task<(int SuccessCount, List<object> ErrorOrders)> ImportAsync(Stream fileStream)
  {
    using var reader = new StreamReader(fileStream, Encoding.UTF8);
    bool isFirstLine = true;
    var ordersToAdd = new List<SimpleSalesOrder>();
    var ordersToUpdate = new List<SimpleSalesOrder>();
    var errorOrders = new List<object>();
    int successCount = 0;
    int updatedCount = 0;

    // 预读所有行并解析，用于批量查询
    var linesToProcess = new List<(string line, string productId, decimal quantity, string unit, DateTime orderDate)>();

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
      if (values.Length < 5)
      {
        errorOrders.Add(new { Line = line, Error = "字段数不足" });
        continue;
      }

      var orderNo = values[1]?.Trim();
      var productId = values[0]?.Trim();
      var unit = values[3]?.Trim();
      var quantityStr = values[2]?.Replace(",", "").Trim();

      // 基础校验

      if (string.IsNullOrWhiteSpace(productId))
      {
        errorOrders.Add(new { Line = line, Error = "ProductId 为空" });
        continue;
      }
      if (!decimal.TryParse(quantityStr, out var quantity))
      {
        errorOrders.Add(new { Line = line, Error = "Quantity 格式错误" });
        continue;
      }
      if (string.IsNullOrWhiteSpace(unit))
      {
        errorOrders.Add(new { Line = line, Error = "Unit 为空" });
        continue;
      }

      DateTime orderDate;
      if (!DateTime.TryParse(values[4], out orderDate))
      {
        errorOrders.Add(new { Line = line, Error = "OrderDate 格式错误或为空" });
        continue;
      }

      linesToProcess.Add((line, productId, quantity, unit, orderDate));
    }

    if (!linesToProcess.Any())
      return (0, errorOrders);

    // 批量校验 ProductId 是否存在
    var productIds = linesToProcess.Select(x => x.productId).Distinct().ToList();
    var existingMaterials = await _context.Materials
      .Where(m => productIds.Contains(m.ProductId))
      .Select(m => m.ProductId)
      .ToListAsync();

    // 批量查询现有订单（根据 ProductId + OrderDate 组合）
    var productDatePairs = linesToProcess.Select(x => new { x.productId, x.orderDate }).Distinct().ToList();
    var existingOrders = await _context.SimpleSalesOrders
      .Where(o => productDatePairs.Any(pair => o.ProductId == pair.productId && o.OrderDate == pair.orderDate))
      .ToListAsync();

    // var existingOrdersMap = existingOrders.ToDictionary(o => $"{o.ProductId}_{o.OrderDate:yyyy-MM-dd}", o => o);
    var existingOrdersMap = existingOrders.ToDictionary(o => $"{o.ProductId}_{o.OrderDate:yyyy-MM}", o => o);

    // 处理每一行
    foreach (var (line, productId, quantity, unit, orderDate) in linesToProcess)
    {
      try
      {
        // 校验 ProductId 是否存在
        if (!existingMaterials.Contains(productId))
        {
          errorOrders.Add(new { Line = line, Error = $"ProductId 不存在: {productId}" });
          continue;
        }

        // var key = $"{productId}_{orderDate:yyyy-MM-dd}";
        var key = $"{productId}_{orderDate:yyyy-MM}";

        if (existingOrdersMap.TryGetValue(key, out var existingOrder))
        {
          // 更新现有订单
          existingOrder.Quantity = quantity;
          existingOrder.Unit = unit;
          existingOrder.OrderDate = orderDate;
          ordersToUpdate.Add(existingOrder);
          updatedCount++;
        }
        else
        {
          // 新增订单
          var newOrder = new SimpleSalesOrder
          {
            ProductId = productId,
            Quantity = quantity,
            Unit = unit,
            OrderDate = orderDate
          };
          ordersToAdd.Add(newOrder);
          // 添加到映射中，防止同一批次中的重复
          existingOrdersMap[key] = newOrder;
          successCount++;
        }
      }
      catch (Exception ex)
      {
        errorOrders.Add(new { Line = line, Error = ex.Message });
      }
    }

    // 批量保存
    if (ordersToAdd.Any())
      _context.SimpleSalesOrders.AddRange(ordersToAdd);

    if (ordersToUpdate.Any())
      _context.SimpleSalesOrders.UpdateRange(ordersToUpdate);

    await _context.SaveChangesAsync();

    return (successCount, errorOrders);
  }
}