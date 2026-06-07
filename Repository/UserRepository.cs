using Microsoft.EntityFrameworkCore;

public class UserRepository : IUserRepository
{
  private readonly AppDbContext _db;

  public UserRepository(AppDbContext db)
  {
    _db = db;
  }

  public async Task<AppUser?> GetByIdAsync(int id)
  {
    return await _db.Users
      .Include(u => u.UserRoles)
      .ThenInclude(ur => ur.Role)
        .FirstOrDefaultAsync(x => x.Id == id);
  }

  public async Task<List<AppUser>> GetAllAsync()
  {
    return await _db.Users
      .Include(u => u.UserRoles)
      .ThenInclude(ur => ur.Role)
        .ToListAsync();
  }

  public async Task AddAsync(AppUser AppUser)
  {
    await _db.Users.AddAsync(AppUser);
  }

  public async Task UpdateAsync(AppUser AppUser)
  {
    _db.Users.Update(AppUser);
  }

  public async Task DeleteAsync(AppUser AppUser)
  {
    _db.Users.Remove(AppUser);
  }

  public async Task<int> DeleteManyAsync(List<int> ids)
  {
    if (ids == null || ids.Count == 0)
    {
      return 0;
    }

    // Delete dependent join rows first to avoid FK constraint failures when cascade delete
    // is not enabled/available for this relationship in some DB providers.
    var userRoles = await _db.UserRoles
      .Where(ur => ids.Contains(ur.UserId))
      .ToListAsync();

    if (userRoles.Count > 0)
    {
      _db.UserRoles.RemoveRange(userRoles);
    }

    var users = await _db.Users
      .Where(u => ids.Contains(u.Id))
      .ToListAsync();

    if (users.Count == 0)
    {
      return 0;
    }

    _db.Users.RemoveRange(users);
    return users.Count;
  }

  public async Task SaveAsync()
  {
    await _db.SaveChangesAsync();
  }

  public IQueryable<AppUser> GetAllQueryable() => _db.Users.AsQueryable();
}
