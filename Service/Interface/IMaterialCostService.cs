public interface IMaterialCostService
{
  Task<List<MaterialCostDto>> GetAllAsync();
  public Task<(IEnumerable<MaterialCostDto> materialCostDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null);
  Task<MaterialCostDto?> GetByIdAsync(int id);

  Task<int> CreateAsync(MaterialCostDto dto);

  Task UpdateAsync(int id, MaterialCostDto dto);

  Task DeleteAsync(int id);
}
