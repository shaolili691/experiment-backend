// Services/ActionPermissionService.cs
public class ActionPermissionService : IActionPermissionService
{
  private readonly IActionPermissionRepository _repo;
  public ActionPermissionService(IActionPermissionRepository repo) => _repo = repo;

  public Task<IEnumerable<ActionPermission>> GetAllPermissionsAsync() => _repo.GetAllAsync();
  public Task<ActionPermission?> GetPermissionByIdAsync(int id) => _repo.GetByIdAsync(id);
  public Task<IEnumerable<ActionPermission>> GetPermissionsByRoleIdAsync(int roleId) => _repo.GetByRoleIdAsync(roleId);
  public Task CreatePermissionAsync(ActionPermission permission) => _repo.AddAsync(permission);
  public Task UpdatePermissionAsync(ActionPermission permission) => _repo.UpdateAsync(permission);
  public Task DeletePermissionAsync(int id) => _repo.DeleteAsync(id);
}