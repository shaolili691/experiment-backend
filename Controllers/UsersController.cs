using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class permissionUsersController : ControllerBase
{
  private readonly IUserService _service;

  public permissionUsersController(IUserService service)
  {
    _service = service;
  }

  // [HttpGet]
  // public async Task<IActionResult> GetAll()
  // {
  //   return Ok(await _service.GetAllAsync());
  // }

  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    try
    {
      var user = await _service.GetByIdAsync(id);
      if (user == null) return NotFound();
      return Ok(user);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取用户失败", detail = ex.Message });
    }

  }

  [HttpPost]
  [Permission("users:create")]
  public async Task<IActionResult> Create(UserDto dto)
  {
    try
    {
      var id = await _service.CreateAsync(dto);
      return Ok(new { id });
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "创建用户失败", detail = ex.Message });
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
      var (users, totalCount) = await _service.GetPagedAsync(start, count, filters);

      // 设置响应头
      Response.Headers.Append("Content-Range", $"users {start}-{start + users.Count() - 1}/{totalCount}");
      Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

      return Ok(users);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取用户列表失败", detail = ex.Message });
    }
  }

  [HttpPut("{id}")]
  [Permission("users:update")]
  public async Task<IActionResult> Update(int id, UserDto dto)
  {

    try
    {
      await _service.UpdateAsync(id, dto);
      return Ok();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "更新用户失败", detail = ex.Message });
    }
  }

  [HttpDelete("{id}")]
  [Permission("users:delete")]
  public async Task<IActionResult> Delete(int id)
  {
    try
    {
      await _service.DeleteAsync(id);
      return Ok();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "删除用户失败", detail = ex.Message });
    }
  }

  [HttpPost("batchDelete")]
  [Permission("users:delete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    try
    {
      if (ids == null || ids.Count == 0)
      {
        return BadRequest(new { message = "未提供任何要删除的用户 ID。" });
      }

      var deletedCount = await _service.DeleteManyAsync(ids);
      if (deletedCount == 0)
      {
        return NotFound(new { message = "未找到任何匹配的用户。" });
      }

      return NoContent();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "批量删除用户失败", detail = ex.Message });
    }
  }
}
