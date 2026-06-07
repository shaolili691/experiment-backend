using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;

public static class QuantityConverterService
{
  public static async Task<decimal> ConvertQuantityAsync(
      DbContext context,       // 传入 _context
      int productId,
      string fromUnit,
      string toUnit,
      decimal quantity)
  {
    // 如果源单位和目标单位相同，直接返回原数量
    if (fromUnit == toUnit)
    {
      return quantity;
    }

    // 1. 获取所有相关的单位转换
    var conversions = await context.Set<MaterialUnitConversion>()
        .Where(uc => uc.ProductId == productId.ToString())
        .ToListAsync();

    if (!conversions.Any())
    {
      Console.WriteLine($"No unit conversions found for ProductId {productId}. Using original quantity.");
      return quantity;
    }

    // 2. 构建单位图，每个单位对应可以直接转换的单位及转换比例
    var graph = new Dictionary<string, List<(string targetUnit, decimal ratio)>>();

    foreach (var uc in conversions)
    {
      if (!graph.ContainsKey(uc.UnitCode)) graph[uc.UnitCode] = new List<(string, decimal)>();
      if (!graph.ContainsKey(uc.CorrespondingUnitCode)) graph[uc.CorrespondingUnitCode] = new List<(string, decimal)>();

      // UnitCode -> CorrespondingUnitCode
      graph[uc.UnitCode].Add((uc.CorrespondingUnitCode, uc.CorrespondingUnitValue / uc.UnitValue));
      // CorrespondingUnitCode -> UnitCode
      graph[uc.CorrespondingUnitCode].Add((uc.UnitCode, uc.UnitValue / uc.CorrespondingUnitValue));
    }

    // 3. BFS 寻找路径并计算数量
    var queue = new Queue<(string currentUnit, decimal currentQty)>();
    var visited = new HashSet<string>();

    queue.Enqueue((fromUnit, quantity));
    visited.Add(fromUnit);

    while (queue.Count > 0)
    {
      var (currentUnit, currentQty) = queue.Dequeue();

      if (currentUnit == toUnit)
      {
        return currentQty;
      }

      if (!graph.ContainsKey(currentUnit)) continue;

      foreach (var (nextUnit, ratio) in graph[currentUnit])
      {
        if (!visited.Contains(nextUnit))
        {
          visited.Add(nextUnit);
          queue.Enqueue((nextUnit, currentQty * ratio));
        }
      }
    }

    Console.WriteLine($"No unit conversion path found from {fromUnit} to {toUnit}. Using original quantity.");
    return quantity; // 找不到路径就返回原数量
  }
}