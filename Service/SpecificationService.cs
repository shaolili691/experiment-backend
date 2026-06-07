using Microsoft.EntityFrameworkCore;

public class SpecificationService : ISpecificationService
{
    private readonly ISpecificationRepository _repo;

    public SpecificationService(ISpecificationRepository repo)
    {
        _repo = repo;
    }

    public async Task<List<SpecificationDto>> GetAllAsync()
    {
        var specifications = await _repo.GetAllAsync();

        return specifications.Select(s => new SpecificationDto
        {
            Id = s.Id,
            Name = s.Name,
            Code = s.Code,
            Description = s.Description,
            CreatedAt = s.CreatedAt,
            UpdatedAt = s.UpdatedAt
        }).ToList();
    }

    public async Task<SpecificationDto?> GetByIdAsync(int id)
    {
        var specification = await _repo.GetByIdAsync(id);
        if (specification == null) return null;

        return new SpecificationDto
        {
            Id = specification.Id,
            Name = specification.Name,
            Code = specification.Code,
            Description = specification.Description,
            CreatedAt = specification.CreatedAt,
            UpdatedAt = specification.UpdatedAt
        };
    }

    public async Task<int> CreateAsync(SpecificationDto dto)
    {
        // 验证 Code 是否已存在
        var existingSpecification = await _repo.GetAllQueryable()
            .FirstOrDefaultAsync(s => s.Code == dto.Code);

        if (existingSpecification != null)
        {
            throw new InvalidOperationException($"Code '{dto.Code}' already exists");
        }

        var specification = new Specification
        {
            Name = dto.Name,
            Code = dto.Code,
            Description = dto.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        await _repo.AddAsync(specification);
        await _repo.SaveAsync();

        return specification.Id;
    }

    public async Task UpdateAsync(int id, SpecificationDto dto)
    {
        var specification = await _repo.GetByIdAsync(id);
        if (specification == null) throw new Exception("Specification not found");

        specification.Name = dto.Name;
        specification.Code = dto.Code;
        specification.Description = dto.Description;
        specification.UpdatedAt = DateTime.UtcNow;

        await _repo.UpdateAsync(specification);
        await _repo.SaveAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var specification = await _repo.GetByIdAsync(id);
        if (specification == null) return;

        await _repo.DeleteAsync(specification);
        await _repo.SaveAsync();
    }

    public async Task<(IEnumerable<SpecificationDto> specificationDtos, int totalCount)> GetPagedAsync(int skip, int take, Dictionary<string, string>? filters = null)
    {
        var query = _repo.GetAllQueryable();

        // 应用过滤条件
        if (filters != null)
        {
            if (filters.TryGetValue("Code", out var code))
            {
                query = query.Where(s => s.Code != null && s.Code.Contains(code));
            }

            if (filters.TryGetValue("Description", out var description))
            {
                query = query.Where(s => s.Description != null && s.Description.Contains(description));
            }
        }

        // 排序
        query = query.OrderBy(s => s.Code);

        // 获取总数
        var totalCount = await query.CountAsync();

        // 分页查询并转换为 DTO
        var specifications = await query
            .Skip(skip)
            .Take(take)
            .Select(s => new SpecificationDto
            {
                Id = s.Id,
                Name = s.Name,
                Code = s.Code,
                Description = s.Description,
                CreatedAt = s.CreatedAt,
                UpdatedAt = s.UpdatedAt
            })
            .ToListAsync();

        return (specifications, totalCount);
    }
}
