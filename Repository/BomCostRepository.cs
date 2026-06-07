using Microsoft.EntityFrameworkCore;

public class BomCostRepository : IBomCostRepository
{
  private readonly AppDbContext _db;

  public BomCostRepository(AppDbContext db)
  {
    _db = db;
  }

  public async Task<BomCost?> GetByIdAsync(int id)
  {
    return await _db.BomCosts
        .Include(mc => mc.MaterialProduct)
        .FirstOrDefaultAsync(x => x.Id == id);
  }

  public async Task<List<BomCost>> GetAllAsync()
  {
    return await _db.BomCosts
        .Include(mc => mc.MaterialProduct)
        .ToListAsync();
  }

  public async Task AddAsync(BomCost BomCost)
  {
    await _db.BomCosts.AddAsync(BomCost);
  }

  public async Task UpdateAsync(BomCost BomCost)
  {
    _db.BomCosts.Update(BomCost);
  }

  public async Task DeleteAsync(BomCost BomCost)
  {
    _db.BomCosts.Remove(BomCost);
  }

  public async Task SaveAsync()
  {
    await _db.SaveChangesAsync();
  }

  public IQueryable<BomCost> GetAllQueryable() => _db.BomCosts.AsQueryable();
}
