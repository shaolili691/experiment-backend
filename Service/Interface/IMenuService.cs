public interface IMenuService
{
  Task<IEnumerable<Menu>> GetAllMenusAsync();
  Task<Menu?> GetMenuByIdAsync(int id);
  Task CreateMenuAsync(Menu menu);
  Task UpdateMenuAsync(Menu menu);
  Task DeleteMenuAsync(int id);
}