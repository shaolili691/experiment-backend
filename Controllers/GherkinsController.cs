using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using AutoMapper;

[ApiController]
[Route("api/[controller]")]
[Authorize]
public class GherkinsController : ControllerBase
{
    private readonly AppDbContext _context;
    private readonly GherkinsService _gherkinsService;
    private readonly IMapper _mapper;

    public GherkinsController(AppDbContext context, IMapper mapper)
    {
        _context = context;
        _gherkinsService = new GherkinsService(context);
        _mapper = mapper;
    }

    /// <summary>
    /// 获取所有Gherkins记录
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> GetAll()
    {
        try
        {
            var gherkins = await _gherkinsService.GetAllAsync();
            var dtos = _mapper.Map<List<GherkinsDto>>(gherkins);
            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 分页查询Gherkins记录
    /// </summary>
    [HttpGet("search")]
    public async Task<IActionResult> Search(
        [FromQuery] string? name = null,
        [FromQuery] int? convertCodeId = null,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 10)
    {
        try
        {
            if (pageNumber < 1) pageNumber = 1;
            if (pageSize < 1) pageSize = 10;
            if (pageSize > 100) pageSize = 100;

            var (data, total) = await _gherkinsService.SearchAsync(name, convertCodeId, pageNumber, pageSize);
            var dtos = _mapper.Map<List<GherkinsDto>>(data);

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
    /// 根据ID获取单个Gherkins记录
    /// </summary>
    [HttpGet("{id}")]
    public async Task<IActionResult> GetById(int id)
    {
        try
        {
            var gherkins = await _gherkinsService.GetByIdAsync(id);

            if (gherkins == null)
            {
                return NotFound(new { success = false, message = $"Gherkins ID {id} 不存在" });
            }

            var dto = _mapper.Map<GherkinsDto>(gherkins);
            return Ok(new { success = true, data = dto, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 根据ConvertCodeId获取Gherkins记录
    /// </summary>
    [HttpGet("convertcode/{convertCodeId}")]
    public async Task<IActionResult> GetByConvertCodeId(int convertCodeId)
    {
        try
        {
            var gherkins = await _gherkinsService.GetByConvertCodeIdAsync(convertCodeId);
            var dtos = _mapper.Map<List<GherkinsDto>>(gherkins);

            return Ok(new { success = true, data = dtos, message = "获取成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 新增Gherkins记录
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> Create([FromBody] CreateGherkinsRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "请求参数无效" });
            }

            var gherkins = await _gherkinsService.CreateAsync(request);
            var dto = _mapper.Map<GherkinsDto>(gherkins);

            return CreatedAtAction(nameof(GetById), new { id = gherkins.Id }, new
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
    /// 修改Gherkins记录
    /// </summary>
    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, [FromBody] UpdateGherkinsRequest request)
    {
        try
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(new { success = false, message = "请求参数无效" });
            }

            var gherkins = await _gherkinsService.UpdateAsync(id, request);
            var dto = _mapper.Map<GherkinsDto>(gherkins);

            return Ok(new { success = true, data = dto, message = "修改成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 删除单个Gherkins记录
    /// </summary>
    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _gherkinsService.DeleteAsync(id);
            return Ok(new { success = true, message = "删除成功" });
        }
        catch (Exception ex)
        {
            return BadRequest(new { success = false, message = ex.Message });
        }
    }

    /// <summary>
    /// 批量删除Gherkins记录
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

            var deletedCount = await _gherkinsService.DeleteManyAsync(ids);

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
