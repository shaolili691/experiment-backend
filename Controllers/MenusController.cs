// Controllers/MenuController.cs
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class permissionMenusController : ControllerBase
{
  private readonly IMenuService _service;
  public permissionMenusController(IMenuService service) => _service = service;

  // [HttpGet]
  // public async Task<IActionResult> GetAll() => Ok(await _service.GetAllMenusAsync());

  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    var menu = await _service.GetMenuByIdAsync(id);
    return menu == null ? NotFound() : Ok(menu);
  }

 [HttpGet("roots")]
  public async Task<IActionResult> GetRootMenus([FromQuery] string? range)
  {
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

    var allMenus = await _service.GetAllMenusAsync();
    var roots = allMenus.Where(m => m.ParentId == null || m.ParentId == -1).ToList();

    int count = Math.Max(0, end - start + 1);
    var page = roots.Skip(start).Take(count).ToList();

    var endIndex = page.Count > 0 ? start + page.Count - 1 : start - 1;
    Response.Headers["Content-Range"] = $"menus {start}-{endIndex}/{roots.Count}";
    Response.Headers["Access-Control-Expose-Headers"] = "Content-Range";

    return Ok(page);
  }

  [HttpPost]
  public async Task<IActionResult> Create([FromBody] Menu menu)
  {
    await _service.CreateMenuAsync(menu);
    return CreatedAtAction(nameof(Get), new { id = menu.Id }, menu);
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, [FromBody] Menu menu)
  {
    if (id != menu.Id) return BadRequest();
    await _service.UpdateMenuAsync(menu);
    return NoContent();
  }

  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    await _service.DeleteMenuAsync(id);
    return NoContent();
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
      var menus = await _service.GetAllMenusAsync();
      var totalCount = menus.Count();
      menus = menus.Skip(start).Take(count);

      // 设置响应头
      Response.Headers.Append("Content-Range", $"users {start}-{start + menus.Count() - 1}/{totalCount}");
      Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

      return Ok(menus);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取用户列表失败", detail = ex.Message });
    }
  }
}
