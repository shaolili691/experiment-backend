public class MenuService : IMenuService
{
  private readonly IMenuRepository _repo;
  public MenuService(IMenuRepository repo) => _repo = repo;

  public Task<IEnumerable<Menu>> GetAllMenusAsync() => _repo.GetAllAsync();
  public Task<Menu?> GetMenuByIdAsync(int id) => _repo.GetByIdAsync(id);
  public Task CreateMenuAsync(Menu menu) => _repo.AddAsync(menu);
  public Task UpdateMenuAsync(Menu menu) => _repo.UpdateAsync(menu);
  public Task DeleteMenuAsync(int id) => _repo.DeleteAsync(id);
}