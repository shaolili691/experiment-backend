using MaterialManagementApi.Migrations;
using Microsoft.EntityFrameworkCore;

public class BomCostService : IBomCostService
{
  private readonly IBomCostRepository _repo;
  private readonly AppDbContext _context;

  public BomCostService(IBomCostRepository repo, AppDbContext context)
  {
    _repo = repo;
    _context = context;

  }

  public async Task<List<BomCostDto>> GetAllAsync()
  {
    var BomCosts = await _repo.GetAllAsync();

    return BomCosts.Select(mc => new BomCostDto
    {
      Id = (int?)mc.Id,
      ProductId = mc.ProductId.ToString(),
      ProductName = mc.MaterialProduct?.Name ?? string.Empty
    }).ToList();
  }

  public async Task<BomCostDto?> GetByIdAsync(int id)
  {
    var BomCost = await _repo.GetByIdAsync(id);
    if (BomCost == null) return null;

    return new BomCostDto
    {
      Id = (int?)BomCost.Id,
      ProductId = BomCost.ProductId.ToString(),
      ProductName = BomCost.MaterialProduct?.Name ?? string.Empty,
      Cost = BomCost.Cost,
      CostUnit = BomCost.CostUnit
    };
  }


  public async Task CalculateProductCost()
  {
    // 获取所有 BOM 数据（包含子项）
    var query = _context.BOMs.AsQueryable();
    var boms = query
        .Select(b => new BOMDto
        {
          Id = b.Id,
          ProductId = b.ProductId,
          Version = b.Version,
          BlendSize = b.BlendSize,
          LossRate = b.LossRate,
          CreatedAt = b.CreatedAt,
          Product = _context.Materials
                .Where(m => m.ProductId == b.ProductId)
                .Select(m => new MaterialDto
                {
                  Id = m.Id,
                  ProductId = m.ProductId,
                  Name = m.Name,
                  Type = m.Type,
                  Unit = m.Unit
                })
                .FirstOrDefault(),
          Items = b.Items == null ? null : b.Items.Select(item => new BOMItemDto
          {
            Id = item.Id,
            BOMId = item.BOMId,
            ProductId = item.ProductId,
            Quantity = item.Quantity ?? 0,
            Material = _context.Materials
                  .Where(m => m.ProductId == item.ProductId)
                  .Select(m => new MaterialDto
                  {
                    Id = m.Id,
                    ProductId = m.ProductId,
                    Name = m.Name,
                    Type = m.Type,
                    Unit = m.Unit
                  })
                  .FirstOrDefault()
          }).ToList()
        }).ToList();


    // 获取所有材料成本数据
    var materialCosts = await _context.MaterialCosts
        .ToDictionaryAsync(mc => mc.ProductId, mc => mc);

    foreach (var bom in boms)
    {
      decimal totalCost = 0;
      bool hasUnknownCost = false;

      // 遍历 BOM 中的每个子项
      foreach (var item in bom.Items)
      {
        if (string.IsNullOrEmpty(item.ProductId))
        {
          hasUnknownCost = true;
          continue;
        }

        // 查找材料成本
        if (materialCosts.TryGetValue(item.ProductId, out var materialCost))
        {
          // 计算该子项的总成本：单位成本 * 用量
          decimal itemCost = (decimal)(materialCost.Cost * item.Quantity);
          totalCost += itemCost;
        }
        else
        {
          // 该材料没有成本数据
          hasUnknownCost = true;
        }
      }

      // 检查是否已存在该产品的 BOM 成本记录
      var existingBomCost = await _repo.GetAllQueryable()
          .FirstOrDefaultAsync(bc => bc.ProductId == bom.ProductId);

      if (existingBomCost != null)
      {
        // 更新现有记录
        existingBomCost.Cost = hasUnknownCost ? 0 : totalCost;
        existingBomCost.CostUnit = hasUnknownCost ? "Unknown" : "USD"; // 或其他默认单位
        existingBomCost.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateAsync(existingBomCost);
      }
      else
      {
        // 创建新记录
        var newBomCost = new BomCost
        {
          ProductId = bom.ProductId,
          Cost = hasUnknownCost ? 0 : totalCost,
          CostUnit = hasUnknownCost ? "Unknown" : "USD", // 或其他默认单位
          CreatedAt = DateTime.UtcNow,
          UpdatedAt = DateTime.UtcNow
        };

        await _repo.AddAsync(newBomCost);
      }
    }

    await _repo.SaveAsync();
  }


  public async Task<int> CreateAsync(BomCostDto dto)
  {

    // 验证 ProductId 是否已存在
    var existingBomCost = await _repo.GetAllQueryable()
        .FirstOrDefaultAsync(mc => mc.ProductId == dto.ProductId);

    if (existingBomCost != null)
    {
      throw new InvalidOperationException($"ProductId '{dto.ProductId}' already exists");
    }
    var BomCost = new BomCost
    {
      ProductId = dto.ProductId,
      Cost = dto.Cost,
      CostUnit = dto.CostUnit,
      CreatedAt = DateTime.UtcNow,
      UpdatedAt = DateTime.UtcNow

    };

    await _repo.AddAsync(BomCost);
    await _repo.SaveAsync();

    return (int)BomCost.Id;
  }

  public async Task UpdateAsync(int id, BomCostDto dto)
  {
    var BomCost = await _repo.GetByIdAsync(id);
    if (BomCost == null) throw new Exception("BomCost not found");

    BomCost.Cost = dto.Cost;
    BomCost.CostUnit = dto.CostUnit;
    BomCost.UpdatedAt = DateTime.UtcNow;

    await _repo.UpdateAsync(BomCost);
    await _repo.SaveAsync();
  }

  public async Task DeleteAsync(int id)
  {
    var BomCost = await _repo.GetByIdAsync(id);
    if (BomCost == null) return;

    await _repo.DeleteAsync(BomCost);
    await _repo.SaveAsync();
  }

  // 在 UserService 中添加
  public async Task<(IEnumerable<BomCostDto> BomCostDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null)
  {
    var query = _repo.GetAllQueryable(); // 需要在 Repository 中添加此方法

    // 应用过滤条件
    if (filters != null)
    {
      if (filters.TryGetValue("ProductId", out var productId))
      {
        // Guard against null ProductId to avoid possible null-reference when calling Contains
        query = query.Where(u => u.ProductId != null && u.ProductId.Contains(productId));
      }


    }

    // 排序
    query = query.OrderBy(u => u.ProductId);

    // 获取总数
    var totalCount = await query.CountAsync();

    // 分页查询并转换为 DTO
    var BomCost = await query
        .Skip(skip)
        .Take(take)
        .Include(u => u.MaterialProduct)
        .Select(u => new BomCostDto
        {
          Id = u.Id,
          ProductId = u.ProductId,
          ProductName = u.MaterialProduct != null ? u.MaterialProduct.Name : string.Empty,
          Cost = u.Cost,
          CostUnit = u.CostUnit
        })
        .ToListAsync();

    return (BomCost, totalCount);
  }
}
