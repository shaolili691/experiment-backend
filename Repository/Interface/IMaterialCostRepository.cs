public interface IMaterialCostRepository
{
  Task<MaterialCost?> GetByIdAsync(int id);

  Task<List<MaterialCost>> GetAllAsync();

  Task AddAsync(MaterialCost materialCost);

  Task UpdateAsync(MaterialCost materialCost);

  Task DeleteAsync(MaterialCost materialCost);

  Task SaveAsync();

  public IQueryable<MaterialCost> GetAllQueryable();
}
