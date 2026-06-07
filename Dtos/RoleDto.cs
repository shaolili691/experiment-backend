public class RoleDto
{
  public int Id { get; set; }
  public string RoleName { get; set; } = string.Empty;
  public string? Description { get; set; }

  // 角色绑定菜单
  public List<int> MenuIds { get; set; } = new();

  // 角色绑定按钮权限
  public List<int> ActionIds { get; set; } = new();
}