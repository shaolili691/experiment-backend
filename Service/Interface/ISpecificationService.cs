public interface ISpecificationService
{
    Task<List<SpecificationDto>> GetAllAsync();
    Task<(IEnumerable<SpecificationDto> specificationDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null);
    Task<SpecificationDto?> GetByIdAsync(int id);
    Task<int> CreateAsync(SpecificationDto dto);
    Task UpdateAsync(int id, SpecificationDto dto);
    Task DeleteAsync(int id);
}
