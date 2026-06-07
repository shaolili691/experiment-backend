public class Menu
{
  public int Id { get; set; }
  public int? ParentId { get; set; }
  public string Title { get; set; } = null!;
  public string? Path { get; set; }
  public string? Icon { get; set; }
  public int SortOrder { get; set; }
  public bool IsHidden { get; set; }
  public Menu? Parent { get; set; }
  public ICollection<Menu> Children { get; set; } = new List<Menu>();
  public ICollection<RoleMenu> RoleMenus { get; set; } = new List<RoleMenu>();
  public ICollection<ActionPermission> Actions { get; set; } = new List<ActionPermission>();
}
