public interface IActionPermissionRepository
{
  Task<IEnumerable<ActionPermission>> GetAllAsync();
  Task<ActionPermission?> GetByIdAsync(int id);
  Task<IEnumerable<ActionPermission>> GetByRoleIdAsync(int roleId);
  Task AddAsync(ActionPermission permission);
  Task UpdateAsync(ActionPermission permission);
  Task DeleteAsync(int id);
}