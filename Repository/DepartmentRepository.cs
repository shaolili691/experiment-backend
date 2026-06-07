using Microsoft.EntityFrameworkCore;

public class DepartmentRepository : IDepartmentRepository
{
  private readonly AppDbContext _db;

  public DepartmentRepository(AppDbContext db)
  {
    _db = db;
  }

  public async Task<Department?> GetByIdAsync(int id)
  {
    return await _db.Departments
        .FirstOrDefaultAsync(x => x.Id == id);
  }

  public async Task<List<Department>> GetAllAsync()
  {
    return await _db.Departments
        .ToListAsync();
  }

  public async Task AddAsync(Department department)
  {
    await _db.Departments.AddAsync(department);
  }

  public async Task UpdateAsync(Department department)
  {
    _db.Departments.Update(department);
  }

  public async Task DeleteAsync(Department department)
  {
    _db.Departments.Remove(department);
  }

  public async Task SaveAsync()
  {
    await _db.SaveChangesAsync();
  }

  public IQueryable<Department> GetAllQueryable() => _db.Departments.AsQueryable();
}
