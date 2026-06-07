using MaterialManagementApi.Migrations;
using Microsoft.EntityFrameworkCore;

public class DepartmentService : IDepartmentService
{
  private readonly IDepartmentRepository _repo;
  private readonly IRoleRepository _roleRepo;

  public DepartmentService(IDepartmentRepository repo, IRoleRepository roleRepo)
  {
    _repo = repo;
    _roleRepo = roleRepo;
  }

  public async Task<List<DepartmentDto>> GetAllAsync()
  {
    var departments = await _repo.GetAllAsync();

    return departments.Select(u => new DepartmentDto
    {
      Id = u.Id,
      DepartmentName = u.DepartmentName,
      Description = u.Description,
  }).ToList();
  }

  public async Task<DepartmentDto?> GetByIdAsync(int id)
  {
    var department = await _repo.GetByIdAsync(id);
    if (department == null) return null;

    return new DepartmentDto
    {
      Id = department.Id,
      DepartmentName = department.DepartmentName,
      Description = department.Description,
    };
  }

  public async Task<int> CreateAsync(DepartmentDto dto)
  {
    var department = new Department
    {
      DepartmentName = dto.DepartmentName,
      Description = dto.Description
    };

    await _repo.AddAsync(department);
    await _repo.SaveAsync();

    return department.Id;
  }

  public async Task UpdateAsync(int id, DepartmentDto dto)
  {
    var department = await _repo.GetByIdAsync(id);
    if (department == null) throw new Exception("Department not found");

    department.DepartmentName = dto.DepartmentName;
    department.Description = dto.Description;

    await _repo.UpdateAsync(department);
    await _repo.SaveAsync();
  }

  public async Task DeleteAsync(int id)
  {
    var department = await _repo.GetByIdAsync(id);
    //if (department == null) return;
    if (department == null)
    {
        throw new KeyNotFoundException($"Department with id {id} not found");
    }
    await _repo.DeleteAsync(department);
    await _repo.SaveAsync();
  }

  // 在 DepartmentService 中添加
  public async Task<(IEnumerable<DepartmentDto> departments, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null)
  {
    var query = _repo.GetAllQueryable(); // 需要在 Repository 中添加此方法

    // 应用过滤条件
    if (filters != null)
    {
      if (filters.TryGetValue("departmentName", out var departmentName))
      {
        query = query.Where(d => d.DepartmentName.Contains(departmentName));
      }

      if (filters.TryGetValue("Description", out var description))
      {
        query = query.Where(d => d.Description.Contains(description));
      }
    }

    // 排序
    query = query.OrderBy(u => u.Id);

    // 获取总数
    var totalCount = await query.CountAsync();

    // 分页查询并转换为 DTO
    var departments = await query
        .Skip(skip)
        .Take(take)
        .Select(u => new DepartmentDto
        {
          Id = u.Id,
          DepartmentName = u.DepartmentName,
          Description = u.Description,
        })
        .ToListAsync();

    return (departments, totalCount);
  }
}
