public class ActionPermissionDto
{
  public int Id { get; set; }
  public int MenuId { get; set; }
  public string ActionCode { get; set; } = string.Empty; // e.g. material:create
  public string ActionName { get; set; } = string.Empty;
}