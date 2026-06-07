public interface IRoleRepository
{
  Task<Role?> GetByIdAsync(int id);

  Task<List<Role>> GetAllAsync();

  Task<List<Role>> GetByIdsAsync(List<int> ids);

  Task AddAsync(Role role);

  Task UpdateAsync(Role role);

  Task DeleteAsync(Role role);

  Task SaveAsync();

   IQueryable<Role> Roles { get; }
  IQueryable<ActionPermission> Actions { get; }
  IQueryable<RoleAction> RoleActions { get; }
  IQueryable<RoleMenu> RoleMenus { get; }
  Task SaveChangesAsync();
  Task AddRoleActionsAsync(IEnumerable<RoleAction> roleActions);
  Task AddRoleMenusAsync(List<RoleMenu> roleMenus);
  Task DeleteRoleActionsByRoleIdAsync(int roleId);
  Task DeleteRoleMenusByRoleIdAsync(int roleId);
}
