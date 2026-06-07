public class MenuDto
{
  public int Id { get; set; }
  public int? ParentId { get; set; }
  public string Title { get; set; } = string.Empty;
  public string? Path { get; set; }
  public string? Icon { get; set; }
  public int SortOrder { get; set; }
  public bool IsHidden { get; set; }

  // 子菜单
  public List<MenuDto> Children { get; set; } = new();
}