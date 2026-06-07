public class Role
{
  public int Id { get; set; }
  public string RoleName { get; set; } = null!;
  public string? Description { get; set; }
  public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();
  public ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();
  public ICollection<RoleAction> RoleActions { get; set; } = new List<RoleAction>();
}
