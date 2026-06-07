using Microsoft.EntityFrameworkCore;

public class SpecificationRepository : ISpecificationRepository
{
    private readonly AppDbContext _db;

    public SpecificationRepository(AppDbContext db)
    {
        _db = db;
    }

    public async Task<Specification?> GetByIdAsync(int id)
    {
        return await _db.Specifications.FirstOrDefaultAsync(x => x.Id == id);
    }

    public async Task<List<Specification>> GetAllAsync()
    {
        return await _db.Specifications.ToListAsync();
    }

    public async Task AddAsync(Specification specification)
    {
        await _db.Specifications.AddAsync(specification);
    }

    public async Task UpdateAsync(Specification specification)
    {
        _db.Specifications.Update(specification);
    }

    public async Task DeleteAsync(Specification specification)
    {
        _db.Specifications.Remove(specification);
    }

    public async Task SaveAsync()
    {
        await _db.SaveChangesAsync();
    }

    public IQueryable<Specification> GetAllQueryable() => _db.Specifications.AsQueryable();
}
