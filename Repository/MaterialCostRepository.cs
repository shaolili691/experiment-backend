using Microsoft.EntityFrameworkCore;

public class MaterialCostRepository : IMaterialCostRepository
{
  private readonly AppDbContext _db;

  public MaterialCostRepository(AppDbContext db)
  {
    _db = db;
  }

  public async Task<MaterialCost?> GetByIdAsync(int id)
  {
    return await _db.MaterialCosts
        .Include(mc => mc.MaterialProduct)
        .FirstOrDefaultAsync(x => x.Id == id);
  }

  public async Task<List<MaterialCost>> GetAllAsync()
  {
    return await _db.MaterialCosts
        .Include(mc => mc.MaterialProduct)
        .ToListAsync();
  }

  public async Task AddAsync(MaterialCost MaterialCost)
  {
    await _db.MaterialCosts.AddAsync(MaterialCost);
  }

  public async Task UpdateAsync(MaterialCost MaterialCost)
  {
    _db.MaterialCosts.Update(MaterialCost);
  }

  public async Task DeleteAsync(MaterialCost MaterialCost)
  {
    _db.MaterialCosts.Remove(MaterialCost);
  }

  public async Task SaveAsync()
  {
    await _db.SaveChangesAsync();
  }

  public IQueryable<MaterialCost> GetAllQueryable() => _db.MaterialCosts.AsQueryable();
}
