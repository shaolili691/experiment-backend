public class AppUser
{
  public int Id { get; set; }
  public string Username { get; set; } = "";
  public string? Email { get; set; } = "";
  public string PasswordHash { get; set; } = "";
  public int? DepartmentId { get; set; }
  public Department? Department { get; set; }
  public int? RoleId { get; set; }
  public Role? Role { get; set; }

  public bool IsActive { get; set; } = true;
  public ICollection<UserRole> UserRoles { get; set; } = new List<UserRole>();


}