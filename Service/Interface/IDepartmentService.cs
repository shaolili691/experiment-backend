public interface IDepartmentService
{
  Task<List<DepartmentDto>> GetAllAsync();
  public Task<(IEnumerable<DepartmentDto> departments, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null);
  Task<DepartmentDto?> GetByIdAsync(int id);

  Task<int> CreateAsync(DepartmentDto dto);

  Task UpdateAsync(int id, DepartmentDto dto);

  Task DeleteAsync(int id);
}
