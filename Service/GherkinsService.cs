using Microsoft.EntityFrameworkCore;

public class GherkinsService
{
    private readonly AppDbContext _context;

    public GherkinsService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// 获取所有Gherkins记录
    /// </summary>
    public async Task<List<Gherkins>> GetAllAsync()
    {
        return await _context.Gherkins.ToListAsync();
    }

    /// <summary>
    /// 根据ID获取单个Gherkins记录
    /// </summary>
    public async Task<Gherkins?> GetByIdAsync(int id)
    {
        return await _context.Gherkins.FindAsync(id);
    }

    /// <summary>
    /// 根据ConvertCodeId获取Gherkins记录
    /// </summary>
    public async Task<List<Gherkins>> GetByConvertCodeIdAsync(int convertCodeId)
    {
        return await _context.Gherkins
            .Where(g => g.convertcodes_id == convertCodeId)
            .ToListAsync();
    }

    /// <summary>
    /// 新增Gherkins记录
    /// </summary>
    public async Task<Gherkins> CreateAsync(CreateGherkinsRequest request)
    {
        // 验证ConvertCodeId是否存在
        var convertCodeExists = await _context.ConvertCodes
            .AnyAsync(c => c.Id == request.ConvertCodesId);

        if (!convertCodeExists)
        {
            throw new Exception($"ConvertCodeId {request.ConvertCodesId} 不存在");
        }

        var gherkins = new Gherkins
        {
            convertcodes_id = request.ConvertCodesId,
            name = request.Name,
            definitions = request.Definitions,
            Description = request.Description,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        _context.Gherkins.Add(gherkins);
        await _context.SaveChangesAsync();

        return gherkins;
    }

    /// <summary>
    /// 修改Gherkins记录
    /// </summary>
    public async Task<Gherkins?> UpdateAsync(int id, UpdateGherkinsRequest request)
    {
        var gherkins = await _context.Gherkins.FindAsync(id);
        if (gherkins == null)
        {
            throw new Exception($"Gherkins ID {id} 不存在");
        }

        // 验证新的ConvertCodeId是否存在
        if (gherkins.convertcodes_id != request.ConvertCodesId)
        {
            var convertCodeExists = await _context.ConvertCodes
                .AnyAsync(c => c.Id == request.ConvertCodesId);

            if (!convertCodeExists)
            {
                throw new Exception($"ConvertCodeId {request.ConvertCodesId} 不存在");
            }

            gherkins.convertcodes_id = request.ConvertCodesId;
        }

        gherkins.name = request.Name;
        gherkins.definitions = request.Definitions;
        gherkins.Description = request.Description;
        gherkins.UpdatedAt = DateTime.UtcNow;

        _context.Gherkins.Update(gherkins);
        await _context.SaveChangesAsync();

        return gherkins;
    }

    /// <summary>
    /// 删除Gherkins记录
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var gherkins = await _context.Gherkins.FindAsync(id);
        if (gherkins == null)
        {
            throw new Exception($"Gherkins ID {id} 不存在");
        }

        // 检查是否存在关联的 Schema_gherkins 记录
        var hasSchemaGherkins = await _context.SchemaGherkins
            .AnyAsync(sg => sg.gherkin_id == id);

        if (hasSchemaGherkins)
        {
            throw new Exception($"Gherkins ID {id} 存在关联的 Schema_gherkins 记录，无法删除");
        }

        _context.Gherkins.Remove(gherkins);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 批量删除Gherkins记录
    /// </summary>
    public async Task<int> DeleteManyAsync(List<int> ids)
    {
        // 检查是否存在关联的 Schema_gherkins 记录
        var hasSchemaGherkins = await _context.SchemaGherkins
            .AnyAsync(sg => ids.Contains(sg.gherkin_id));

        if (hasSchemaGherkins)
        {
            throw new Exception("部分 Gherkins 记录存在关联的 Schema_gherkins 记录，无法删除");
        }

        var gherkins = await _context.Gherkins
            .Where(g => ids.Contains(g.Id))
            .ToListAsync();

        if (gherkins.Count == 0)
        {
            return 0;
        }

        _context.Gherkins.RemoveRange(gherkins);
        await _context.SaveChangesAsync();

        return gherkins.Count;
    }

    /// <summary>
    /// 搜索Gherkins记录
    /// </summary>
    public async Task<(List<Gherkins> Data, int Total)> SearchAsync(
        string? name = null,
        int? convertCodeId = null,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var query = _context.Gherkins.AsQueryable();

        if (!string.IsNullOrWhiteSpace(name))
        {
            query = query.Where(g => g.name.Contains(name));
        }

        if (convertCodeId.HasValue)
        {
            query = query.Where(g => g.convertcodes_id == convertCodeId.Value);
        }

        var total = await query.CountAsync();

        var data = await query
            .OrderBy(g => g.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, total);
    }
}
