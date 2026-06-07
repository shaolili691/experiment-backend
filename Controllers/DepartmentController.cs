using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class permissionDepartmentController : ControllerBase
{
  private readonly IDepartmentService _service;

  public permissionDepartmentController(IDepartmentService service)
  {
    _service = service;
  }

  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    try
    {
      var department = await _service.GetByIdAsync(id);
      if (department == null) return NotFound();
      return Ok(department);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取部门失败", detail = ex.Message });
    }

  }

  [HttpPost]
  public async Task<IActionResult> Create(DepartmentDto dto)
  {
    try
    {
      var id = await _service.CreateAsync(dto);
      return Ok(new { id });
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "创建部门失败", detail = ex.Message });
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
      var (departments, totalCount) = await _service.GetPagedAsync(start, count, filters);

      // 设置响应头
      Response.Headers.Append("Content-Range", $"departments {start}-{start + departments.Count() - 1}/{totalCount}");
      Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

      return Ok(departments);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取部门列表失败", detail = ex.Message });
    }
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, DepartmentDto dto)
  {

    try
    {
      await _service.UpdateAsync(id, dto);
      return Ok();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "更新部门失败", detail = ex.Message });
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
      return StatusCode(500, new { message = "删除部门失败", detail = ex.Message });
    }
  }
}
