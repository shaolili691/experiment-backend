using Microsoft.EntityFrameworkCore;

public class UserService : IUserService
{
  private readonly IUserRepository _repo;
  private readonly IRoleRepository _roleRepo;

  public UserService(IUserRepository repo, IRoleRepository roleRepo)
  {
    _repo = repo;
    _roleRepo = roleRepo;
  }

  public async Task<List<UserDto>> GetAllAsync()
  {
    var users = await _repo.GetAllAsync();

    return users.Select(u => new UserDto
    {
      Id = u.Id,
      UserName = u.Username ?? string.Empty,
      Email = u.Email ?? string.Empty,
      DepartmentId = u.DepartmentId,
      RoleId = u.RoleId,
      IsActive = u.IsActive,
      RoleIds = u.UserRoles.Select(r => r.RoleId).ToList(),
      RoleNames = u.UserRoles.Select(r => r.Role.RoleName).ToList()
    }).ToList();
  }

  public async Task<UserDto?> GetByIdAsync(int id)
  {
    var user = await _repo.GetByIdAsync(id);
    if (user == null) return null;

    return new UserDto
    {
      Id = user.Id,
      UserName = user.Username ?? string.Empty,
      Email = user.Email ?? string.Empty,
      DepartmentId = user.DepartmentId,
      RoleId = user.RoleId,
      IsActive = user.IsActive,
      RoleIds = user.UserRoles.Select(r => r.RoleId).ToList(),
      RoleNames = user.UserRoles.Select(r => r.Role.RoleName).ToList()
    };
  }

  public async Task<int> CreateAsync(UserDto dto)
  {
    var roles = await _roleRepo.GetByIdsAsync(dto.RoleIds);

    var user = new AppUser
    {
      Username = dto.UserName,
      Email = dto.Email,
      PasswordHash = BCrypt.Net.BCrypt.HashPassword(dto.Password),
      DepartmentId = dto.DepartmentId,
      RoleId = dto.RoleId ?? roles.FirstOrDefault()?.Id,
      IsActive = dto.IsActive,
      UserRoles = roles.Select(r => new UserRole { RoleId = r.Id }).ToList()
    };

    await _repo.AddAsync(user);
    await _repo.SaveAsync();

    return user.Id;
  }

  public async Task UpdateAsync(int id, UserDto dto)
  {
    var user = await _repo.GetByIdAsync(id);
    if (user == null) throw new Exception("User not found");

    var roles = await _roleRepo.GetByIdsAsync(dto.RoleIds);

    user.Username = dto.UserName;
    user.Email = dto.Email;
    user.DepartmentId = dto.DepartmentId;
    user.RoleId = dto.RoleId ?? roles.FirstOrDefault()?.Id;
    user.IsActive = dto.IsActive;
    // 先清除现有角色关系
    user.UserRoles.Clear();

    // 再添加新的角色关系
    foreach (var role in roles)
    {
      user.UserRoles.Add(new UserRole { UserId = user.Id, RoleId = role.Id });
    }

    await _repo.UpdateAsync(user);
    await _repo.SaveAsync();
  }

  public async Task DeleteAsync(int id)
  {
    var user = await _repo.GetByIdAsync(id);
    if (user == null) return;

    await _repo.DeleteAsync(user);
    await _repo.SaveAsync();
  }

  public async Task<int> DeleteManyAsync(List<int> ids)
  {
    var deletedCount = await _repo.DeleteManyAsync(ids);
    if (deletedCount == 0)
    {
      return 0;
    }

    await _repo.SaveAsync();
    return deletedCount;
  }

  // 在 UserService 中添加
  public async Task<(IEnumerable<UserDto> users, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null)
  {
    var query = _repo.GetAllQueryable(); // 需要在 Repository 中添加此方法

    // 应用过滤条件
    if (filters != null)
    {
      if (filters.TryGetValue("userName", out var userName))
      {
        query = query.Where(u => u.Username.Contains(userName));
      }

      if (filters.TryGetValue("isActive", out var isActiveStr) && bool.TryParse(isActiveStr, out var isActive))
      {
        query = query.Where(u => u.IsActive == isActive);
      }
    }

    // 排序
    query = query.OrderBy(u => u.Id);

    // 获取总数
    var totalCount = await query.CountAsync();

    // 分页查询并转换为 DTO
    var users = await query
        .Skip(skip)
        .Take(take)
        .Include(u => u.UserRoles)
        .ThenInclude(ur => ur.Role)
        .Select(u => new UserDto
        {
          Id = u.Id,
          UserName = u.Username ?? string.Empty,
          Email = u.Email ?? string.Empty,
          DepartmentId = u.DepartmentId,
          RoleId = u.RoleId,
          IsActive = u.IsActive,
          RoleIds = u.UserRoles.Select(ur => ur.RoleId).ToList(),
          RoleNames = u.UserRoles.Select(ur => ur.Role.RoleName).ToList()
        })
        .ToListAsync();

    return (users, totalCount);
  }
}
