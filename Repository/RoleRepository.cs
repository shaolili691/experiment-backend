using Microsoft.EntityFrameworkCore;

public class RoleRepository : IRoleRepository
{
  private readonly AppDbContext _db;

  public RoleRepository(AppDbContext db)
  {
    _db = db;
  }

  public IQueryable<Role> Roles => _db.Roles;
  public IQueryable<ActionPermission> Actions => _db.Actions;
  public IQueryable<RoleAction> RoleActions => _db.RoleActions;
  public IQueryable<RoleMenu> RoleMenus => _db.RoleMenus;

  public async Task<Role?> GetByIdAsync(int id)
  {
    return await _db.Roles
        .Include(r => r.RoleMenus)
            .ThenInclude(rm => rm.Menu)
        .Include(r => r.RoleActions)
            .ThenInclude(ra => ra.ActionPermission)
        .FirstOrDefaultAsync(r => r.Id == id);
  }

  public async Task<List<Role>> GetAllAsync()
  {
    return await _db.Roles
        .Include(r => r.RoleMenus)
            .ThenInclude(rm => rm.Menu)
        .Include(r => r.RoleActions)
            .ThenInclude(ra => ra.ActionPermission)
        .AsNoTracking()
        .OrderBy(r => r.Id)
        .ToListAsync();
  }

  public async Task<List<Role>> GetByIdsAsync(List<int> ids)
  {
    return await _db.Roles
        .Include(r => r.RoleMenus)
            .ThenInclude(rm => rm.Menu)
        .Include(r => r.RoleActions)
            .ThenInclude(ra => ra.ActionPermission)
        .Where(r => ids.Contains(r.Id))
        .ToListAsync();
  }

  public async Task AddAsync(Role role)
  {
    await _db.Roles.AddAsync(role);
  }

  public async Task UpdateAsync(Role role)
  {
    _db.Roles.Update(role);
  }

  public async Task DeleteAsync(Role role)
  {
    _db.Roles.Remove(role);
  }

  public async Task SaveChangesAsync()
  {
    await _db.SaveChangesAsync();
  }

  public async Task SaveAsync()
  {
    await _db.SaveChangesAsync();
  }

  public void AddRoleAction(RoleAction roleAction)
  {
    _db.RoleActions.Add(roleAction);
  }

  public void AddRoleActions(IEnumerable<RoleAction> roleActions)
  {
    _db.RoleActions.AddRange(roleActions);
  }

  public void AddRoleMenu(RoleMenu roleMenu)
  {
    _db.RoleMenus.Add(roleMenu);
  }

  public void AddRoleMenus(IEnumerable<RoleMenu> roleMenus)
  {
    _db.RoleMenus.AddRange(roleMenus);
  }

  public async Task AddRoleActionsAsync(IEnumerable<RoleAction> roleActions)
  {
    await _db.RoleActions.AddRangeAsync(roleActions);
  }

  public async Task AddRoleMenusAsync(List<RoleMenu> roleMenus)
  {
    await _db.RoleMenus.AddRangeAsync(roleMenus);   
  }

  public async Task DeleteRoleActionsByRoleIdAsync(int roleId)
  {
    var roleActions = await _db.RoleActions.Where(ra => ra.RoleId == roleId).ToListAsync();
    _db.RoleActions.RemoveRange(roleActions);
  }

  public async Task DeleteRoleMenusByRoleIdAsync(int roleId)
  {
    var roleMenus = await _db.RoleMenus.Where(rm => rm.RoleId == roleId).ToListAsync();
    _db.RoleMenus.RemoveRange(roleMenus);
  }
}