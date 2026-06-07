using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class SpecificationController : ControllerBase
{
    private readonly ISpecificationService _service;

    public SpecificationController(ISpecificationService service)
    {
        _service = service;
    }

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(int id)
    {
        try
        {
            var specification = await _service.GetByIdAsync(id);
            if (specification == null) return NotFound();
            return Ok(specification);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "获取 Specification 失败", detail = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> Create(SpecificationDto dto)
    {
        try
        {
            var id = await _service.CreateAsync(dto);
            return Ok(new { id });
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "创建 Specification 失败", detail = ex.Message });
        }
    }

    [HttpGet]
    public async Task<IActionResult> GetAllByPage([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
    {
        try
        {
            // 解析过滤参数
            Dictionary<string, string>? filters = null;
            if (!string.IsNullOrEmpty(filter))
            {
                try
                {
                    filters = JsonSerializer.Deserialize<Dictionary<string, string>>(filter);
                }
                catch (JsonException)
                {
                    return BadRequest("Invalid filter format");
                }
            }

            // 解析 range
            int start = 0, end = 9;
            if (!string.IsNullOrEmpty(range))
            {
                var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
                if (match.Success)
                {
                    start = int.Parse(match.Groups[1].Value);
                    end = int.Parse(match.Groups[2].Value);
                }
            }

            int count = end - start + 1;
            var (specifications, totalCount) = await _service.GetPagedAsync(start, count, filters);

            // 设置响应头
            Response.Headers.Append("Content-Range", $"specifications {start}-{start + specifications.Count() - 1}/{totalCount}");
            Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

            return Ok(specifications);
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "获取 Specification 列表失败", detail = ex.Message });
        }
    }

    [HttpPut("{id}")]
    public async Task<IActionResult> Update(int id, SpecificationDto dto)
    {
        try
        {
            await _service.UpdateAsync(id, dto);
            return Ok();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "更新 Specification 失败", detail = ex.Message });
        }
    }

    [HttpDelete("{id}")]
    public async Task<IActionResult> Delete(int id)
    {
        try
        {
            await _service.DeleteAsync(id);
            return Ok();
        }
        catch (Exception ex)
        {
            return StatusCode(500, new { message = "删除 Specification 失败", detail = ex.Message });
        }
    }
}
