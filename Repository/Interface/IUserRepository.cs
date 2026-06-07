public interface IUserRepository
{
  Task<AppUser?> GetByIdAsync(int id);

  Task<List<AppUser>> GetAllAsync();

  Task AddAsync(AppUser AppUser);

  Task UpdateAsync(AppUser AppUser);

  Task DeleteAsync(AppUser AppUser);

  Task<int> DeleteManyAsync(List<int> ids);

  Task SaveAsync();

  public IQueryable<AppUser> GetAllQueryable();
}
