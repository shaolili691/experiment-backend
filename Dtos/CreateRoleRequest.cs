public class CreateRoleRequest
{
  public string RoleName { get; set; } = null!;
  public string? Description { get; set; }
  public List<int> ActionIds { get; set; } = new();
}