using Microsoft.AspNetCore.Authorization;
using Microsoft.EntityFrameworkCore;

public class PermissionAuthorizationHandler : AuthorizationHandler<PermissionRequirement>
{
  private readonly AppDbContext _db;

  public PermissionAuthorizationHandler(AppDbContext db)
  {
    _db = db;
  }

  protected override async Task HandleRequirementAsync(AuthorizationHandlerContext context, PermissionRequirement requirement)
  {
    if (context.User?.Identity?.IsAuthenticated != true)
    {
      return;
    }

    var roleIdClaim = context.User.FindFirst("roleId");
    if (roleIdClaim == null || string.IsNullOrWhiteSpace(roleIdClaim.Value))
    {
      return;
    }

    if (!int.TryParse(roleIdClaim.Value, out var roleId))
    {
      return;
    }

    // 支持两种格式：
    // 1. "action:3" - 直接通过 ActionId 验证
    // 2. "users:create" - 通过 ActionCode 验证
    
    if (requirement.Permission.StartsWith("action:", StringComparison.OrdinalIgnoreCase))
    {
      var actionIdText = requirement.Permission.Substring("action:".Length);
      if (!int.TryParse(actionIdText, out var actionId))
      {
        return;
      }

      var hasAction = await _db.RoleActions
        .AnyAsync(ra => ra.RoleId == roleId && ra.ActionId == actionId);
      
      if (hasAction)
      {
        context.Succeed(requirement);
      }

      return;
    }

    // 基于 ActionCode 验证（如 "users:create", "users:delete"）
    var hasActionCode = await _db.RoleActions
      .AnyAsync(ra => ra.RoleId == roleId && ra.ActionPermission.ActionCode == requirement.Permission);

    if (hasActionCode)
    {
      context.Succeed(requirement);
    }
  }
}
