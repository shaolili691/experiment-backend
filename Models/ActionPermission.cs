public class ActionPermission
{
  public int Id { get; set; }
  public int? MenuId { get; set; }
  public string ActionCode { get; set; } = null!;
  public string ActionName { get; set; } = null!;
  public Menu? Menu { get; set; }
  public ICollection<RoleAction> RoleActions { get; set; } = new List<RoleAction>();
}
