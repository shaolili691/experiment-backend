using MaterialManagementApi.Migrations;
using Microsoft.EntityFrameworkCore;

public class MaterialCostService : IMaterialCostService
{
  private readonly IMaterialCostRepository _repo;

  public MaterialCostService(IMaterialCostRepository repo)
  {
    _repo = repo;
  }

  public async Task<List<MaterialCostDto>> GetAllAsync()
  {
    var materialCosts = await _repo.GetAllAsync();

    return materialCosts.Select(mc => new MaterialCostDto
    {
      Id = (int?)mc.Id,
      ProductId = mc.ProductId.ToString(),
      ProductName = mc.MaterialProduct?.Name ?? string.Empty
    }).ToList();
  }

  public async Task<MaterialCostDto?> GetByIdAsync(int id)
  {
    var materialCost = await _repo.GetByIdAsync(id);
    if (materialCost == null) return null;

    return new MaterialCostDto
    {
      Id = (int?)materialCost.Id,
      ProductId = materialCost.ProductId.ToString(),
      ProductName = materialCost.MaterialProduct?.Name ?? string.Empty,
      Cost = materialCost.Cost,
      CostUnit = materialCost.CostUnit
    };
  }

  public async Task<int> CreateAsync(MaterialCostDto dto)
  {

    // 验证 ProductId 是否已存在
    var existingMaterialCost = await _repo.GetAllQueryable()
        .FirstOrDefaultAsync(mc => mc.ProductId == dto.ProductId);

    if (existingMaterialCost != null)
    {
      throw new InvalidOperationException($"ProductId '{dto.ProductId}' already exists");
    }
    var materialCost = new MaterialCost
    {
      ProductId = dto.ProductId,
      Cost = dto.Cost,
      CostUnit = dto.CostUnit,
      CreatedAt = DateTime.UtcNow,
      UpdatedAt = DateTime.UtcNow

    };

    await _repo.AddAsync(materialCost);
    await _repo.SaveAsync();

    return (int)materialCost.Id;
  }

  public async Task UpdateAsync(int id, MaterialCostDto dto)
  {
    var materialCost = await _repo.GetByIdAsync(id);
    if (materialCost == null) throw new Exception("materialCost not found");

    materialCost.Cost = dto.Cost;
    materialCost.CostUnit = dto.CostUnit;
    materialCost.UpdatedAt = DateTime.UtcNow;

    await _repo.UpdateAsync(materialCost);
    await _repo.SaveAsync();
  }

  public async Task DeleteAsync(int id)
  {
    var materialCost = await _repo.GetByIdAsync(id);
    if (materialCost == null) return;

    await _repo.DeleteAsync(materialCost);
    await _repo.SaveAsync();
  }

  // 在 UserService 中添加
  public async Task<(IEnumerable<MaterialCostDto> materialCostDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null)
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
    var materialCost = await query
        .Skip(skip)
        .Take(take)
        .Include(u => u.MaterialProduct)
        .Select(u => new MaterialCostDto
        {
          Id = u.Id,
          ProductId = u.ProductId,
          ProductName = u.MaterialProduct != null ? u.MaterialProduct.Name : string.Empty,
          Cost = u.Cost,
          CostUnit = u.CostUnit
        })
        .ToListAsync();

    return (materialCost, totalCount);
  }
}
