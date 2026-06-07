using Microsoft.EntityFrameworkCore;

public class SchemaGherkinsService
{
    private readonly AppDbContext _context;

    public SchemaGherkinsService(AppDbContext context)
    {
        _context = context;
    }

    /// <summary>
    /// 获取所有Schema_gherkins记录
    /// </summary>
    public async Task<List<Schema_gherkins>> GetAllAsync()
    {
        return await _context.SchemaGherkins.ToListAsync();
    }

    /// <summary>
    /// 根据ID获取单个Schema_gherkins记录
    /// </summary>
    public async Task<Schema_gherkins?> GetByIdAsync(int id)
    {
        return await _context.SchemaGherkins.FindAsync(id);
    }

    /// <summary>
    /// 根据GherkinId获取Schema_gherkins记录
    /// </summary>
    public async Task<List<Schema_gherkins>> GetByGherkinIdAsync(int gherkinId)
    {
        return await _context.SchemaGherkins
            .Where(sg => sg.gherkin_id == gherkinId)
            .ToListAsync();
    }

    /// <summary>
    /// 根据SchemaId获取Schema_gherkins记录
    /// </summary>
    public async Task<List<Schema_gherkins>> GetBySchemaIdAsync(int schemaId)
    {
        return await _context.SchemaGherkins
            .Where(sg => sg.schema_id == schemaId)
            .ToListAsync();
    }

    /// <summary>
    /// 根据SpecificationId和ConvertedcodesId获取Schema_gherkins记录
    /// </summary>
    public async Task<List<Schema_gherkins>> GetBySpecificationIdAndConvertedcodesIdAsync(int specificationId, int convertedcodesId)
    {
        return await _context.SchemaGherkins
            .Where(sg => sg.specification_id == specificationId && sg.convertedcodes_id == convertedcodesId)
            .ToListAsync();
    }

    /// <summary>
    /// 新增Schema_gherkins记录
    /// </summary>
    public async Task<Schema_gherkins> CreateAsync(CreateSchemaGherkinsRequest request)
    {
        var created = await CreateManyAsync(new List<CreateSchemaGherkinsRequest> { request });
        return created[0];
    }

    /// <summary>
    /// 批量新增Schema_gherkins记录（全量覆盖保存）
    /// 每次保存都会先删除数据库中相同 gherkin_id + convertedcodes_id 的历史记录，再插入本次数据。
    /// </summary>
    public async Task<List<Schema_gherkins>> CreateManyAsync(List<CreateSchemaGherkinsRequest> requests)
    {
        if (requests == null || requests.Count == 0)
        {
            throw new Exception("请求参数不能为空");
        }

        var invalidRequest = requests.FirstOrDefault(r => r == null || r.SpecificationId <= 0 || r.SchemaId <= 0 || r.ConvertedcodesId <= 0 || r.GherkinId <= 0);
        if (invalidRequest != null)
        {
            throw new Exception("存在无效数据：SpecificationId、SchemaId、ConvertedcodesId 和 GherkinId 必须大于 0");
        }

        var duplicateInPayload = requests
            .GroupBy(r => new { r.SpecificationId, r.SchemaId, r.ConvertedcodesId, r.GherkinId })
            .FirstOrDefault(g => g.Count() > 1);

        if (duplicateInPayload != null)
        {
            throw new Exception($"请求中存在重复记录：SpecificationId {duplicateInPayload.Key.SpecificationId}、SchemaId {duplicateInPayload.Key.SchemaId}、ConvertedcodesId {duplicateInPayload.Key.ConvertedcodesId}、GherkinId {duplicateInPayload.Key.GherkinId}");
        }

        var specificationIds = requests.Select(r => r.SpecificationId).Distinct().ToList();
        var schemaIds = requests.Select(r => r.SchemaId).Distinct().ToList();
        var convertedcodesIds = requests.Select(r => r.ConvertedcodesId).Distinct().ToList();
        var gherkinIds = requests.Select(r => r.GherkinId).Distinct().ToList();

        var existingSpecificationIds = await _context.Specifications
            .Where(s => specificationIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var missingSpecificationId = specificationIds.Except(existingSpecificationIds).FirstOrDefault();
        if (missingSpecificationId != 0)
        {
            throw new Exception($"SpecificationId {missingSpecificationId} 不存在");
        }

        var existingSchemaIds = await _context.Schemas
            .Where(s => schemaIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var missingSchemaId = schemaIds.Except(existingSchemaIds).FirstOrDefault();
        if (missingSchemaId != 0)
        {
            throw new Exception($"SchemaId {missingSchemaId} 不存在");
        }

        var existingConvertedcodesIds = await _context.ConvertCodes
            .Where(c => convertedcodesIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        var missingConvertedcodesId = convertedcodesIds.Except(existingConvertedcodesIds).FirstOrDefault();
        if (missingConvertedcodesId != 0)
        {
            throw new Exception($"ConvertedcodesId {missingConvertedcodesId} 不存在");
        }

        var existingGherkinIds = await _context.Gherkins
            .Where(g => gherkinIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync();

        var missingGherkinId = gherkinIds.Except(existingGherkinIds).FirstOrDefault();
        if (missingGherkinId != 0)
        {
            throw new Exception($"GherkinId {missingGherkinId} 不存在");
        }

        var replacedKeys = requests
            .Select(r => new { r.GherkinId, r.ConvertedcodesId })
            .Distinct()
            .ToList();

        var replacedGherkinIds = replacedKeys.Select(k => k.GherkinId).Distinct().ToList();
        var replacedConvertedcodesIds = replacedKeys.Select(k => k.ConvertedcodesId).Distinct().ToList();

        await using var transaction = await _context.Database.BeginTransactionAsync();

        var candidatesToDelete = await _context.SchemaGherkins
            .Where(sg => replacedGherkinIds.Contains(sg.gherkin_id) && replacedConvertedcodesIds.Contains(sg.convertedcodes_id))
            .ToListAsync();

        var toDelete = candidatesToDelete
            .Where(sg => replacedKeys.Any(k => k.GherkinId == sg.gherkin_id && k.ConvertedcodesId == sg.convertedcodes_id))
            .ToList();

        if (toDelete.Count > 0)
        {
            _context.SchemaGherkins.RemoveRange(toDelete);
        }

        var now = DateTime.UtcNow;
        var entities = requests.Select(request => new Schema_gherkins
        {
            specification_id = request.SpecificationId,
            schema_id = request.SchemaId,
            convertedcodes_id = request.ConvertedcodesId,
            gherkin_id = request.GherkinId,
            Description = request.Description,
            MatchedAt = now,
            MatchedBy = request.MatchedBy
        }).ToList();

        _context.SchemaGherkins.AddRange(entities);
        await _context.SaveChangesAsync();
        await transaction.CommitAsync();

        return entities;
    }

    /// <summary>
    /// 修改Schema_gherkins记录
    /// </summary>
    public async Task<Schema_gherkins?> UpdateAsync(int id, UpdateSchemaGherkinsRequest request)
    {
        var schemaGherkins = await _context.SchemaGherkins.FindAsync(id);
        if (schemaGherkins == null)
        {
            throw new Exception($"Schema_gherkins ID {id} 不存在");
        }

        // 如果更改了关键字段，需要验证
        if (schemaGherkins.specification_id != request.SpecificationId || 
            schemaGherkins.schema_id != request.SchemaId || 
            schemaGherkins.convertedcodes_id != request.ConvertedcodesId ||
            schemaGherkins.gherkin_id != request.GherkinId)
        {
            // 验证新的SpecificationId是否存在
            var specificationExists = await _context.Specifications
                .AnyAsync(s => s.Id == request.SpecificationId);

            if (!specificationExists)
            {
                throw new Exception($"SpecificationId {request.SpecificationId} 不存在");
            }

            // 验证新的SchemaId是否存在
            var schemaExists = await _context.Schemas
                .AnyAsync(s => s.Id == request.SchemaId);

            if (!schemaExists)
            {
                throw new Exception($"SchemaId {request.SchemaId} 不存在");
            }

            // 验证新的ConvertedcodesId是否存在
            var convertedcodesExists = await _context.ConvertCodes
                .AnyAsync(c => c.Id == request.ConvertedcodesId);

            if (!convertedcodesExists)
            {
                throw new Exception($"ConvertedcodesId {request.ConvertedcodesId} 不存在");
            }

            // 验证新的GherkinId是否存在
            var gherkinExists = await _context.Gherkins
                .AnyAsync(g => g.Id == request.GherkinId);

            if (!gherkinExists)
            {
                throw new Exception($"GherkinId {request.GherkinId} 不存在");
            }

            // 检查是否已存在相同的关联（排除当前记录）
            var existingMapping = await _context.SchemaGherkins
                .FirstOrDefaultAsync(sg => sg.Id != id && 
                    sg.specification_id == request.SpecificationId && 
                    sg.schema_id == request.SchemaId && 
                    sg.convertedcodes_id == request.ConvertedcodesId);

            if (existingMapping != null)
            {
                throw new Exception($"SpecificationId {request.SpecificationId}、SchemaId {request.SchemaId} 和 ConvertedcodesId {request.ConvertedcodesId} 的关联已存在");
            }

            schemaGherkins.specification_id = request.SpecificationId;
            schemaGherkins.schema_id = request.SchemaId;
            schemaGherkins.convertedcodes_id = request.ConvertedcodesId;
            schemaGherkins.gherkin_id = request.GherkinId;
        }

        schemaGherkins.Description = request.Description;
        schemaGherkins.MatchedBy = request.MatchedBy;
        schemaGherkins.MatchedAt = DateTime.UtcNow;

        _context.SchemaGherkins.Update(schemaGherkins);
        await _context.SaveChangesAsync();

        return schemaGherkins;
    }

    /// <summary>
    /// 批量修改Schema_gherkins记录（根据id+specification_id+convertedcodes_id组合）
    /// </summary>
    public async Task<List<Schema_gherkins>> UpdateManyAsync(List<UpdateSchemaGherkinsRequest> requests)
    {
        if (requests == null || requests.Count == 0)
        {
            throw new Exception("请求参数不能为空");
        }

        var invalidRequest = requests.FirstOrDefault(r => r == null || r.Id <= 0 || r.SpecificationId <= 0 || r.SchemaId <= 0 || r.ConvertedcodesId <= 0 || r.GherkinId <= 0);
        if (invalidRequest != null)
        {
            throw new Exception("存在无效数据：Id、SpecificationId、SchemaId、ConvertedcodesId 和 GherkinId 都必须大于 0");
        }

        var ids = requests.Select(r => r.Id).Distinct().ToList();
        var specificationIds = requests.Select(r => r.SpecificationId).Distinct().ToList();
        var schemaIds = requests.Select(r => r.SchemaId).Distinct().ToList();
        var convertedcodesIds = requests.Select(r => r.ConvertedcodesId).Distinct().ToList();
        var gherkinIds = requests.Select(r => r.GherkinId).Distinct().ToList();

        // 验证所有 ID 都存在
        var existingSchemaGherkins = await _context.SchemaGherkins
            .Where(sg => ids.Contains(sg.Id))
            .ToListAsync();

        if (existingSchemaGherkins.Count != ids.Count)
        {
            var missingIds = ids.Except(existingSchemaGherkins.Select(sg => sg.Id)).ToList();
            throw new Exception($"以下 Schema_gherkins ID 不存在: {string.Join(", ", missingIds)}");
        }

        var existingSpecificationIds = await _context.Specifications
            .Where(s => specificationIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var missingSpecificationId = specificationIds.Except(existingSpecificationIds).FirstOrDefault();
        if (missingSpecificationId != 0)
        {
            throw new Exception($"SpecificationId {missingSpecificationId} 不存在");
        }

        var existingSchemaIds = await _context.Schemas
            .Where(s => schemaIds.Contains(s.Id))
            .Select(s => s.Id)
            .ToListAsync();

        var missingSchemaId = schemaIds.Except(existingSchemaIds).FirstOrDefault();
        if (missingSchemaId != 0)
        {
            throw new Exception($"SchemaId {missingSchemaId} 不存在");
        }

        var existingConvertedcodesIds = await _context.ConvertCodes
            .Where(c => convertedcodesIds.Contains(c.Id))
            .Select(c => c.Id)
            .ToListAsync();

        var missingConvertedcodesId = convertedcodesIds.Except(existingConvertedcodesIds).FirstOrDefault();
        if (missingConvertedcodesId != 0)
        {
            throw new Exception($"ConvertedcodesId {missingConvertedcodesId} 不存在");
        }

        var existingGherkinIds = await _context.Gherkins
            .Where(g => gherkinIds.Contains(g.Id))
            .Select(g => g.Id)
            .ToListAsync();

        var missingGherkinId = gherkinIds.Except(existingGherkinIds).FirstOrDefault();
        if (missingGherkinId != 0)
        {
            throw new Exception($"GherkinId {missingGherkinId} 不存在");
        }

        // 检查重复关联（除了当前记录的id）
        var duplicateInDatabase = requests
            .FirstOrDefault(r => existingSchemaGherkins
                .Where(sg => sg.Id != r.Id)
                .Any(sg => sg.specification_id == r.SpecificationId && 
                    sg.schema_id == r.SchemaId && 
                    sg.convertedcodes_id == r.ConvertedcodesId));

        if (duplicateInDatabase != null)
        {
            throw new Exception($"SpecificationId {duplicateInDatabase.SpecificationId}、SchemaId {duplicateInDatabase.SchemaId} 和 ConvertedcodesId {duplicateInDatabase.ConvertedcodesId} 的关联已存在");
        }

        // 批量更新
        var now = DateTime.UtcNow;
        foreach (var request in requests)
        {
            var entity = existingSchemaGherkins.FirstOrDefault(sg => sg.Id == request.Id);
            if (entity != null)
            {
                entity.specification_id = request.SpecificationId;
                entity.schema_id = request.SchemaId;
                entity.convertedcodes_id = request.ConvertedcodesId;
                entity.gherkin_id = request.GherkinId;
                entity.Description = request.Description;
                entity.MatchedBy = request.MatchedBy;
                entity.MatchedAt = now;

                _context.SchemaGherkins.Update(entity);
            }
        }

        await _context.SaveChangesAsync();

        return existingSchemaGherkins;
    }

    /// <summary>
    /// 删除Schema_gherkins记录
    /// </summary>
    public async Task<bool> DeleteAsync(int id)
    {
        var schemaGherkins = await _context.SchemaGherkins.FindAsync(id);
        if (schemaGherkins == null)
        {
            throw new Exception($"Schema_gherkins ID {id} 不存在");
        }

        _context.SchemaGherkins.Remove(schemaGherkins);
        await _context.SaveChangesAsync();

        return true;
    }

    /// <summary>
    /// 批量删除Schema_gherkins记录
    /// </summary>
    public async Task<int> DeleteManyAsync(List<int> ids)
    {
        var schemaGherkins = await _context.SchemaGherkins
            .Where(sg => ids.Contains(sg.Id))
            .ToListAsync();

        if (schemaGherkins.Count == 0)
        {
            return 0;
        }

        _context.SchemaGherkins.RemoveRange(schemaGherkins);
        await _context.SaveChangesAsync();

        return schemaGherkins.Count;
    }

    /// <summary>
    /// 搜索Schema_gherkins记录
    /// </summary>
    public async Task<(List<Schema_gherkins> Data, int Total)> SearchAsync(
        int? specificationId = null,
        int? convertedcodesId = null,
        int? gherkinId = null,
        int? schemaId = null,
        string? matchedBy = null,
        int pageNumber = 1,
        int pageSize = 10)
    {
        var query = _context.SchemaGherkins.AsQueryable();

        if (specificationId.HasValue)
        {
            query = query.Where(sg => sg.specification_id == specificationId.Value);
        }

        if (convertedcodesId.HasValue)
        {
            query = query.Where(sg => sg.convertedcodes_id == convertedcodesId.Value);
        }

        if (gherkinId.HasValue)
        {
            query = query.Where(sg => sg.gherkin_id == gherkinId.Value);
        }

        if (schemaId.HasValue)
        {
            query = query.Where(sg => sg.schema_id == schemaId.Value);
        }

        if (!string.IsNullOrWhiteSpace(matchedBy))
        {
            query = query.Where(sg => sg.MatchedBy.Contains(matchedBy));
        }

        var total = await query.CountAsync();

        var data = await query
            .OrderBy(sg => sg.Id)
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync();

        return (data, total);
    }
}
