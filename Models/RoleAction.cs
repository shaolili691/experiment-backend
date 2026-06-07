public class RoleAction
{
  public int RoleId { get; set; }
  public Role Role { get; set; } = null!;
  public int ActionId { get; set; }
  public ActionPermission ActionPermission { get; set; } = null!;
}
