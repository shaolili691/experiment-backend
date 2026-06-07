using Microsoft.EntityFrameworkCore;

public class RoleService : IRoleService
{
  private readonly IRoleRepository _repo;
  public RoleService(IRoleRepository repo) => _repo = repo;

  public async Task<IEnumerable<Role>> GetAllRolesAsync() => await _repo.GetAllAsync();
  public Task<Role?> GetRoleByIdAsync(int id) => _repo.GetByIdAsync(id);
  public Task CreateRoleAsync(Role role) => _repo.AddAsync(role);
  public Task UpdateRoleAsync(Role role) => _repo.UpdateAsync(role);
  
  public async Task UpdateRoleWithActionsAsync(int roleId, Role role, IEnumerable<int> actionIds)
  {
    // 更新角色基本信息
    role.Id = roleId;
    await _repo.UpdateAsync(role);
    
    // 删除旧的关联
    await _repo.DeleteRoleActionsByRoleIdAsync(roleId);
    await _repo.DeleteRoleMenusByRoleIdAsync(roleId);
    
    // 查动作及菜单
    var actions = await _repo.Actions
      .Where(a => actionIds.Contains(a.Id))
      .Select(a => new { a.Id, a.MenuId })
      .ToListAsync();

    // 写 roleaction
    var roleActions = actions.Select(a => new RoleAction
    {
      RoleId = roleId,
      ActionId = a.Id
    }).ToList();
    await _repo.AddRoleActionsAsync(roleActions);

    // 写 rolemenu（去重）
    var menuIds = actions
      .Where(a => a.MenuId.HasValue)
      .Select(a => a.MenuId!.Value)
      .Distinct();
    var roleMenus = menuIds.Select(mId => new RoleMenu
    {
      RoleId = roleId,
      MenuId = mId
    }).ToList();
    await _repo.AddRoleMenusAsync(roleMenus);

    await _repo.SaveChangesAsync();
  }

  public async Task DeleteRoleAsync(int id)
  {
    var role = await _repo.GetByIdAsync(id);
    if (role == null) throw new InvalidOperationException($"Role with id {id} not found.");
    
    // 删除关联的 RoleActions 和 RoleMenus
    await _repo.DeleteRoleActionsByRoleIdAsync(id);
    await _repo.DeleteRoleMenusByRoleIdAsync(id);
    
    // 删除角色
    await _repo.DeleteAsync(role);
    await _repo.SaveChangesAsync();
  }

  public async Task CreateRoleWithActionsAsync(Role role, IEnumerable<int> actionIds)
{
  // 创建角色
  await _repo.AddAsync(role);
  await _repo.SaveChangesAsync();

  // 查动作及菜单
  var actions = await _repo.Actions
    .Where(a => actionIds.Contains(a.Id))
    .Select(a => new { a.Id, a.MenuId })
    .ToListAsync();

  // 写 roleaction
  var roleActions = actions.Select(a => new RoleAction
  {
    RoleId = role.Id,
    ActionId = a.Id
  }).ToList();
  await _repo.AddRoleActionsAsync(roleActions);

  // 写 rolemenu（去重）
  var menuIds = actions
    .Where(a => a.MenuId.HasValue)
    .Select(a => a.MenuId!.Value)
    .Distinct();
  var roleMenus = menuIds.Select(mId => new RoleMenu
  {
    RoleId = role.Id,
    MenuId = mId
  }).ToList();
  await _repo.AddRoleMenusAsync(roleMenus);

  await _repo.SaveChangesAsync();
}
}