public interface IUserService
{
  Task<List<UserDto>> GetAllAsync();
  public Task<(IEnumerable<UserDto> users, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null);
  Task<UserDto?> GetByIdAsync(int id);

  Task<int> CreateAsync(UserDto dto);

  Task UpdateAsync(int id, UserDto dto);

  Task DeleteAsync(int id);

  Task<int> DeleteManyAsync(List<int> ids);
}
