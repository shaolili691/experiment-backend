using Microsoft.AspNetCore.Authorization;

public class PermissionAttribute : AuthorizeAttribute
{
  public PermissionAttribute(string permission)
  {
    Policy = permission; // 直接把策略名称当成权限点
  }
}
