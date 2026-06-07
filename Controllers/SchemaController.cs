using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AutoMapper;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class SchemaController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly SchemaService _schemaService;
    private readonly IMapper _mapper;

    public SchemaController(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _schemaService = new SchemaService(context);
        _mapper = mapper;
    }

    /// <summary>
    /// 获取所有Schema记录
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var schemas = await _schemaService.GetAllAsync();
            var dtos = _mapper.Map<List<SchemaDto>>(schemas);
            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 分页查询Schema记录
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? name = null,
        [FromQuery] int? specificationId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var (data, total) = await _schemaService.SearchAsync(name, specificationId, pageNumber, pageSize);
            var dtos = _mapper.Map<List<SchemaDto>>(data);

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
    /// 根据ID获取单个Schema记录
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var schema = await _schemaService.GetByIdAsync(id);

            if (schema == null)
            {
                return NotFound(new { success = false, message = $"Schema ID {id} 不存在" });
            }

            var dto = _mapper.Map<SchemaDto>(schema);
            return Ok(new { success = true, data = dto, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据SpecificationId获取Schema记录
    /// </summary>
    [HttpGet("specification/{specificationId}")]
    public async Task<IActionResult> GetBySpecificationId(int specificationId)
    {
        try
        {
            var schemas = await _schemaService.GetBySpecificationIdAsync(specificationId);
            var dtos = _mapper.Map<List<SchemaDto>>(schemas);

            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 新增Schema记录
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateSchemaRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "请求参数无效" });
            }

            var schema = await _schemaService.CreateAsync(request);
            var dto = _mapper.Map<SchemaDto>(schema);

            return CreatedAtAction(nameof(GetById), new { id = schema.Id }, new
            {
                success = true,
                data = dto,
                message = "新增成功"
            });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 修改Schema记录
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateSchemaRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "请求参数无效" });
            }

            var schema = await _schemaService.UpdateAsync(id, request);
            var dto = _mapper.Map<SchemaDto>(schema);

            return Ok(new { success = true, data = dto, message = "修改成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 删除单个Schema记录
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _schemaService.DeleteAsync(id);
            return Ok(new { success = true, message = "删除成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 批量删除Schema记录
    /// </summary>
    [HttpDelete("batch")]
    public async Task<IActionResult> DeleteMany([FromBody] List<int> ids)
    {
        try
        {
            if (ids == null || ids.Count == 0)
            {
                return BadRequest(new { success = false, message = "请提供至少一个ID" });
            }

            var deletedCount = await _schemaService.DeleteManyAsync(ids);
            return Ok(new { success = true, message = $"成功删除 {deletedCount} 条记录" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }
}
