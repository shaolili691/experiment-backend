public interface IBomCostRepository
{
  Task<BomCost?> GetByIdAsync(int id);

  Task<List<BomCost>> GetAllAsync();

  Task AddAsync(BomCost BomCost);

  Task UpdateAsync(BomCost BomCost);

  Task DeleteAsync(BomCost BomCost);

  Task SaveAsync();

  public IQueryable<BomCost> GetAllQueryable();
}
