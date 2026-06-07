// Repositories/ActionPermissionRepository.cs
using Microsoft.EntityFrameworkCore;

public class ActionPermissionRepository : IActionPermissionRepository
{
  private readonly AppDbContext _context;
  public ActionPermissionRepository(AppDbContext context) => _context = context;

  public async Task<IEnumerable<ActionPermission>> GetAllAsync() =>
      await _context.Actions.Include(a => a.RoleActions).Include(a => a.Menu).ToListAsync();

  public async Task<ActionPermission?> GetByIdAsync(int id) =>
      await _context.Actions.Include(a => a.RoleActions).FirstOrDefaultAsync(a => a.Id == id);

  public async Task<IEnumerable<ActionPermission>> GetByRoleIdAsync(int roleId)
  {
    return await _context.Actions
        .Include(a => a.Menu)
        .ThenInclude(m => m.RoleMenus)
        .Where(a => a.Menu.RoleMenus.Any(rm => rm.RoleId == roleId))
        .ToListAsync();
  }
  public async Task AddAsync(ActionPermission permission)
  {
    _context.Actions.Add(permission);
    await _context.SaveChangesAsync();
  }

  public async Task UpdateAsync(ActionPermission permission)
  {
    // 先从数据库获取现有实体，确保正确追踪
    var existingPermission = await _context.Actions.FindAsync(permission.Id);
    if (existingPermission != null)
    {
      existingPermission.ActionCode = permission.ActionCode;
      existingPermission.ActionName = permission.ActionName;
      existingPermission.MenuId = permission.MenuId;
      
      await _context.SaveChangesAsync();
    }
  }

  public async Task DeleteAsync(int id)
  {
    var permission = await _context.Actions.FindAsync(id);
    if (permission != null)
    {
      _context.Actions.Remove(permission);
      await _context.SaveChangesAsync();
    }
  }
}