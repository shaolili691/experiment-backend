using Microsoft.EntityFrameworkCore;

public class SchemaService
{
    private readonly AppDbContext _context;

    public SchemaService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// 获取所有Schema记录
    /// </summary>
    public async Task<List<Schema>> GetAllAsync()
    {
        return await _context.Schemas.ToListAsync();
    }

    /// <summary>
    /// 根据ID获取单个Schema记录
    /// </summary>
    public async Task<Schema?> GetByIdAsync(int id)
    {
        return await _context.Schemas.FindAsync(id);
    }

    /// <summary>
    /// 根据SpecificationId获取Schema记录
    /// </summary>
    public async Task<List<Schema>> GetBySpecificationIdAsync(int specificationId)
    {
        return await _context.Schemas
            .Where(s => s.specificationId == specificationId)
            .ToListAsync();
    }

    /// <summary>
    /// 新增Schema记录
    /// </summary>
    public async Task<Schema> CreateAsync(CreateSchemaRequest request)
    {
        // 验证SpecificationId是否存在
        var specificationExists = await _context.Specifications
            .AnyAsync(s => s.Id == request.SpecificationId);

        if (!specificationExists)
        {
            throw new Exception($"SpecificationId {request.SpecificationId} 不存在");
        }

        var schema = new Schema
        {
            specificationId = request.SpecificationId,
            name = request.Name,
            definitions = request.Definitions,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Schemas.Add(schema);
        await _context.SaveChangesAsync();

        return schema;
    }

    /// <summary>
    /// 修改Schema记录
    /// </summary>
    public async Task<Schema?> UpdateAsync(int id, UpdateSchemaRequest request)
    {
        var schema = await _context.Schemas.FindAsync(id);
        if (schema == null)
        {
            throw new Exception($"Schema ID {id} 不存在");
        }

        // 验证新的SpecificationId是否存在
        if (schema.specificationId != request.SpecificationId)
        {
            var specificationExists = await _context.Specifications
                .AnyAsync(s => s.Id == request.SpecificationId);

            if (!specificationExists)
            {
                throw new Exception($"SpecificationId {request.SpecificationId} 不存在");
            }

            schema.specificationId = request.SpecificationId;
        }

        schema.name = request.Name;
        schema.definitions = request.Definitions;
        schema.Description = request.Description;
        schema.UpdatedAt = DateTime.UtcNow;

        _context.Schemas.Update(schema);
        await _context.SaveChangesAsync();

        return schema;
    }

    /// <summary>
    /// 删除Schema记录
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var schema = await _context.Schemas.FindAsync(id);
        if (schema == null)
        {
            throw new Exception($"Schema ID {id} 不存在");
        }

        _context.Schemas.Remove(schema);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 批量删除Schema记录
    /// </summary>
    public async Task<int> DeleteManyAsync(List<int> ids)
    {
        var schemas = await _context.Schemas
            .Where(s => ids.Contains(s.Id))
            .ToListAsync();

        if (schemas.Count == 0)
        {
            return 0;
        }

        _context.Schemas.RemoveRange(schemas);
        await _context.SaveChangesAsync();

        return schemas.Count;
    }

    /// <summary>
    /// 搜索Schema记录
    /// </summary>
    public async Task<(List<Schema> Data, int Total)> SearchAsync(
        string? name = null,
        int? specificationId = null,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var query = _context.Schemas.AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(s => s.name.Contains(name));
        }

        if (specificationId.HasValue)
        {
            query = query.Where(s => s.specificationId == specificationId.Value);
        }

        var total = await query.CountAsync();

        var data = await query
            .OrderByDescending(s => s.UpdatedAt)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, total);
    }
}
