public interface ISpecificationRepository
{
    Task<Specification?> GetByIdAsync(int id);
    Task<List<Specification>> GetAllAsync();
    Task AddAsync(Specification specification);
    Task UpdateAsync(Specification specification);
    Task DeleteAsync(Specification specification);
    Task SaveAsync();
    IQueryable<Specification> GetAllQueryable();
}
