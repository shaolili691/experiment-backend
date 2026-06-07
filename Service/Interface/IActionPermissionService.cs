// Services/IActionPermissionService.cs
public interface IActionPermissionService
{
  Task<IEnumerable<ActionPermission>> GetAllPermissionsAsync();
  Task<ActionPermission?> GetPermissionByIdAsync(int id);
  Task<IEnumerable<ActionPermission>> GetPermissionsByRoleIdAsync(int roleId);
  Task CreatePermissionAsync(ActionPermission permission);
  Task UpdatePermissionAsync(ActionPermission permission);
  Task DeletePermissionAsync(int id);
}