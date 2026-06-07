using MathNet.Numerics.LinearAlgebra.Solvers;
using Microsoft.EntityFrameworkCore;

public class MaterialCalculationService
{
  private readonly AppDbContext _context;

  public MaterialCalculationService(AppDbContext context)
  {
    _context = context;
  }

  public async Task<Dictionary<string, List<object>>> CalculateMaterialsAsync(CalculateMaterialsRequest request)
  {
    if (request == null || request.OrderIds == null || !request.OrderIds.Any())
    {
      throw new ArgumentException("订单 ID 不能为空");
    }
    int blendAdjust = request.BlendAdjust > 0 ? request.BlendAdjust : 1;
    int lossRate = request.LossRate > 0 ? request.LossRate : 2;

    // 获取订单信息
    var orders = await _context.SimpleSalesOrders
        .Where(o => request.OrderIds.Contains(o.Id))
        .Select(o => new { o.Id, o.ProductId, o.Quantity, o.OrderDate })
        .ToListAsync();

    if (!orders.Any())
    {
      throw new InvalidOperationException("未找到相关订单");
    }

    var productIds = orders.Select(o => o.ProductId).Distinct().ToList();

    // 获取 BOM

    var boms = await _context.BOMs
        .Where(b => productIds.Contains(b.ProductId))
        .ToListAsync();

    // 对 boms 按 ProductId 分组，并取每组中 Version 最大的 BOM
    boms = boms
        .GroupBy(b => b.ProductId)
        .Select(g => g.OrderByDescending(b => b.Version).First())
        .ToList();

    if (!boms.Any())
    {
      throw new InvalidOperationException("未找到相关产品的 BOM");
    }

    // 获取 BOMItems
    var bomIds = boms.Select(b => b.Id).ToList();
    var bomItems = await _context.BOMItems
        .Where(bi => bomIds.Contains(bi.BOMId))
        .ToListAsync();

    var materialIds = bomItems.Select(bi => bi.ProductId).Distinct().ToList();

    // 获取库存
    var materialStocks = await _context.Stocks
        .Where(ms => materialIds.Contains(ms.ProductId))
        .ToDictionaryAsync(ms => ms.ProductId, ms => ms.Quantity);

    // 一次性获取所有涉及的物料信息
    var materials = await _context.Materials
        .Where(m => materialIds.Contains(m.ProductId) || productIds.Contains(m.ProductId))
        .Select(m => new
        {
          m.ProductId,
          m.Size,
          m.Type,
          m.Name,
          m.Unit
        })
        .ToDictionaryAsync(m => m.ProductId);

    // 按月份分组订单，并按月份排序
    var ordersByMonth = orders
        .GroupBy(o => o.OrderDate.ToString("yyyy-MM"))
        .OrderBy(g => g.Key);

    var result = new Dictionary<string, List<object>>();
    var cumulativeToBuy = new Dictionary<string, decimal>();

    foreach (var orderGroup in ordersByMonth)
    {
      var month = orderGroup.Key;
      var monthlyOrders = orderGroup.ToList();

      var totalRequirements = new Dictionary<string, decimal>();
      var totalRequirementsBlend = new Dictionary<string, decimal>();
      var materialsToBuy = new List<dynamic>();

      // 计算需要采购的物料数量
      foreach (var bi in bomItems)
      {
        var bom = boms.FirstOrDefault(b => b.Id == bi.BOMId);
        if (bom == null) continue;
        if (bi.ProductId == "100181")
        {
          Console.WriteLine("Debug");
        }
        var productId = bom.ProductId;
        var productOrders = monthlyOrders.Where(o => o.ProductId == productId).ToList();
        var productSize = materials.ContainsKey(productId) ? materials[productId].Size : 1;
        int totalRequiredBlend = 0;

        decimal totalRequired = 0m;

        foreach (var order in productOrders)
        {
          if (bom.BlendSize > 0)
          {
            totalRequiredBlend += (int)(Math.Ceiling((decimal)order.Quantity * ((decimal)productSize) / (decimal)bom.BlendSize) + blendAdjust);
          }
        }

        if (!materials.TryGetValue(bi.ProductId, out var material)) continue;

        // if (material.Type == "PackagingMaterial")
        // {
        totalRequired = (decimal)(totalRequiredBlend * Math.Round((decimal)(bi.Quantity * (1 + (lossRate / 100m))), 2));
        // }
        // else if (material.Type == "RawMaterial")
        // {
        //   totalRequired = (decimal)(totalRequiredBlend * (bi.Proportion ?? 0) / 100 * bom.BlendSize * (1 + (lossRate / 100m)));
        // }

        totalRequired = Math.Round(totalRequired, 2);

        if (totalRequirements.ContainsKey(bi.ProductId))
        {
          totalRequirements[bi.ProductId] += totalRequired;
          totalRequirementsBlend[bi.ProductId] += totalRequiredBlend;
        }
        else
        {
          totalRequirements[bi.ProductId] = totalRequired;
          totalRequirementsBlend[bi.ProductId] = totalRequiredBlend;
        }
      }

      // 计算库存差值与结转
      foreach (var requirement in totalRequirements)
      {
        var productId = requirement.Key;
        var totalRequired = requirement.Value;

        var stockQty = materialStocks.ContainsKey(productId) ? materialStocks[productId] : 0;

        var hasPrev = cumulativeToBuy.TryGetValue(productId, out var prevCarry);

        var toBuy = hasPrev
            ? Math.Round(totalRequired + prevCarry, 2)
            : Math.Round(totalRequired - stockQty, 2);

        string materialName = materials.TryGetValue(productId, out var mat)
            ? mat.Name + (mat.Unit != null ? $" ({mat.Unit})" : "")
            : "未知物料";

        materialsToBuy.Add(new
        {
          MaterialId = productId,
          MaterialName = materialName,
          StockQty = stockQty,
          Requirement = totalRequirements[productId],
          BlendQty = totalRequirementsBlend[productId],
          ToBuy = -toBuy
        });

        cumulativeToBuy[productId] = toBuy;
      }

      result[month] = materialsToBuy.OrderBy(m => m.MaterialId).ToList();
    }

    return result;
  }

}