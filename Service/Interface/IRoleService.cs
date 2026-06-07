public interface IRoleService
{
  Task<IEnumerable<Role>> GetAllRolesAsync();
  Task<Role?> GetRoleByIdAsync(int id);
  Task CreateRoleAsync(Role role);
  Task UpdateRoleAsync(Role role);
  Task DeleteRoleAsync(int id);

  Task CreateRoleWithActionsAsync(Role role, IEnumerable<int> actionIds);
  Task UpdateRoleWithActionsAsync(int roleId, Role role, IEnumerable<int> actionIds);
}