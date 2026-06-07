public class UserDto
{
  public int? Id { get; set; }   // Create 时可为空，Update/List 时有值

  public string UserName { get; set; } = string.Empty;

  public string? Password { get; set; } // Update 时可以不传

  public string Email { get; set; } = string.Empty;

  public int? DepartmentId { get; set; }

  public int? RoleId { get; set; }

  public bool IsActive { get; set; }

  public List<int>? RoleIds { get; set; }    // Create/Update 用

  public List<string>? RoleNames { get; set; } // List/Detail 用
}
