public interface IBomCostService
{
  Task<List<BomCostDto>> GetAllAsync();
  public Task<(IEnumerable<BomCostDto> BomCostDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null);
  Task<BomCostDto?> GetByIdAsync(int id);

  Task<int> CreateAsync(BomCostDto dto);

  Task UpdateAsync(int id, BomCostDto dto);

  Task DeleteAsync(int id);
}
