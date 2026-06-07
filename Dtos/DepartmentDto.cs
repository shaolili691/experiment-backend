public class DepartmentDto
{
  public int? Id { get; set; }   // Create 时可为空，Update/List 时有值

  public string DepartmentName { get; set; } = string.Empty;

  public string Description { get; set; } = string.Empty;

}
