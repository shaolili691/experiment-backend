using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AutoMapper;
using System.Text.Json;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SchemaGherkinsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly SchemaGherkinsService _schemaGherkinsService;
    private readonly IMapper _mapper;

    public SchemaGherkinsController(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _schemaGherkinsService = new SchemaGherkinsService(context);
        _mapper = mapper;
    }

    /// <summary>
    /// 获取所有Schema_gherkins记录
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var schemaGherkins = await _schemaGherkinsService.GetAllAsync();
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);
            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 分页查询Schema_gherkins记录
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] int? specificationId = null,
        [FromQuery] int? convertedcodesId = null,
        [FromQuery] int? gherkinId = null,
        [FromQuery] int? schemaId = null,
        [FromQuery] string? matchedBy = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var (data, total) = await _schemaGherkinsService.SearchAsync(specificationId, convertedcodesId, gherkinId, schemaId, matchedBy, pageNumber, pageSize);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(data);

            return Ok(new
            {
                success = true,
                data = dtos,
                pagination = new
                {
                    pageNumber,
                    pageSize,
                    total,
                    totalPages = (total + pageSize - 1) / pageSize
                },
                message = "查询成功"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据ID获取单个Schema_gherkins记录
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var schemaGherkins = await _schemaGherkinsService.GetByIdAsync(id);

            if (schemaGherkins == null)
            {
                return NotFound(new { success = false, message = $"Schema_gherkins ID {id} 不存在" });
            }

            var dto = _mapper.Map<SchemaGherkinsDto>(schemaGherkins);
            return Ok(new { success = true, data = dto, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据GherkinId获取Schema_gherkins记录
    /// </summary>
    [HttpGet("gherkin/{gherkinId}")]
    public async Task<IActionResult> GetByGherkinId(int gherkinId)
    {
        try
        {
            var schemaGherkins = await _schemaGherkinsService.GetByGherkinIdAsync(gherkinId);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);

            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据SchemaId获取Schema_gherkins记录
    /// </summary>
    [HttpGet("schema/{schemaId}")]
    public async Task<IActionResult> GetBySchemaId(int schemaId)
    {
        try
        {
            var schemaGherkins = await _schemaGherkinsService.GetBySchemaIdAsync(schemaId);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);

            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据SpecificationId和ConvertedcodesId获取Schema_gherkins记录
    /// </summary>
    [HttpGet("specification/{specificationId}/convertedcodes/{convertedcodesId}")]
    public async Task<IActionResult> GetBySpecificationIdAndConvertedcodesId(int specificationId, int convertedcodesId)
    {
        try
        {
            var schemaGherkins = await _schemaGherkinsService.GetBySpecificationIdAndConvertedcodesIdAsync(specificationId, convertedcodesId);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);

            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 新增Schema_gherkins记录
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] JsonElement payload)
    {
        try
        {
            var requests = new List<CreateSchemaGherkinsRequest>();

            if (payload.ValueKind == JsonValueKind.Object)
            {
                var singleRequest = JsonSerializer.Deserialize<CreateSchemaGherkinsRequest>(payload.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (singleRequest != null && singleRequest.SpecificationId > 0 && singleRequest.SchemaId > 0 && singleRequest.ConvertedcodesId > 0 && singleRequest.GherkinId > 0)
                {
                    requests.Add(singleRequest);
                }
                else
                {
                    // 兼容前端传入 { "0": { ... }, "1": { ... } } 的索引对象格式。
                    foreach (var property in payload.EnumerateObject())
                    {
                        if (property.Value.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        var indexedRequest = JsonSerializer.Deserialize<CreateSchemaGherkinsRequest>(property.Value.GetRawText(),
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (indexedRequest != null)
                        {
                            requests.Add(indexedRequest);
                        }
                    }
                }
            }
            else if (payload.ValueKind == JsonValueKind.Array && payload.GetArrayLength() > 0)
            {
                var batchRequests = JsonSerializer.Deserialize<List<CreateSchemaGherkinsRequest>>(payload.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (batchRequests != null)
                {
                    requests.AddRange(batchRequests.Where(r => r != null));
                }
            }

            if (requests.Count == 0)
            {
                return BadRequest(new { success = false, message = "请求体格式错误，请传对象或包含对象的数组" });
            }

            if (requests.Any(r => r.SpecificationId <= 0 || r.SchemaId <= 0 || r.ConvertedcodesId <= 0 || r.GherkinId <= 0))
            {
                return BadRequest(new { success = false, message = "请求参数无效：SpecificationId、SchemaId、ConvertedcodesId 和 GherkinId 都必须大于 0" });
            }

            var schemaGherkins = await _schemaGherkinsService.CreateManyAsync(requests);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);

            if (dtos.Count == 1)
            {
                return CreatedAtAction(nameof(GetById), new { id = dtos[0].Id }, new
                {
                    success = true,
                    data = dtos[0],
                    message = "新增成功"
                });
            }

            return Ok(new
            {
                success = true,
                data = dtos,
                count = dtos.Count,
                message = "批量新增成功"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 修改Schema_gherkins记录（单个）
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSchemaGherkinsRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "请求参数无效" });
            }

            var schemaGherkins = await _schemaGherkinsService.UpdateAsync(id, request);
            var dto = _mapper.Map<SchemaGherkinsDto>(schemaGherkins);

            return Ok(new { success = true, data = dto, message = "修改成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 批量修改Schema_gherkins记录（根据id+specification_id+convertedcodes_id组合）
    /// </summary>
    [HttpPut("batch")]
    public async Task<IActionResult> UpdateMany([FromBody] JsonElement payload)
    {
        try
        {
            var requests = new List<UpdateSchemaGherkinsRequest>();

            if (payload.ValueKind == JsonValueKind.Object)
            {
                var singleRequest = JsonSerializer.Deserialize<UpdateSchemaGherkinsRequest>(payload.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (singleRequest != null)
                {
                    requests.Add(singleRequest);
                }
                else
                {
                    // 兼容前端传入 { "0": { ... }, "1": { ... } } 的索引对象格式。
                    foreach (var property in payload.EnumerateObject())
                    {
                        if (property.Value.ValueKind != JsonValueKind.Object)
                        {
                            continue;
                        }

                        var indexedRequest = JsonSerializer.Deserialize<UpdateSchemaGherkinsRequest>(property.Value.GetRawText(),
                            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                        if (indexedRequest != null)
                        {
                            requests.Add(indexedRequest);
                        }
                    }
                }
            }
            else if (payload.ValueKind == JsonValueKind.Array && payload.GetArrayLength() > 0)
            {
                var batchRequests = JsonSerializer.Deserialize<List<UpdateSchemaGherkinsRequest>>(payload.GetRawText(),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (batchRequests != null)
                {
                    requests.AddRange(batchRequests.Where(r => r != null));
                }
            }

            if (requests.Count == 0)
            {
                return BadRequest(new { success = false, message = "请求体格式错误，请传对象或包含对象的数组" });
            }

            if (requests.Any(r => r.SpecificationId <= 0 || r.SchemaId <= 0 || r.ConvertedcodesId <= 0 || r.GherkinId <= 0))
            {
                return BadRequest(new { success = false, message = "请求参数无效：SpecificationId、SchemaId、ConvertedcodesId 和 GherkinId 都必须大于 0" });
            }

            var schemaGherkins = await _schemaGherkinsService.UpdateManyAsync(requests);
            var dtos = _mapper.Map<List<SchemaGherkinsDto>>(schemaGherkins);

            return Ok(new
            {
                success = true,
                data = dtos,
                count = dtos.Count,
                message = $"成功修改 {dtos.Count} 条记录"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 删除单个Schema_gherkins记录
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _schemaGherkinsService.DeleteAsync(id);
            return Ok(new { success = true, message = "删除成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 批量删除Schema_gherkins记录
    /// </summary>
    [HttpDelete("batch")]
    public async Task<IActionResult> DeleteMany([FromBody] List<int> ids)
    {
        try
        {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest(new { success = false, message = "请提供要删除的ID列表" });
            }

            var deletedCount = await _schemaGherkinsService.DeleteManyAsync(ids);

            return Ok(new
            {
                success = true,
                data = new { deletedCount },
                message = $"成功删除 {deletedCount} 条记录"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
