// Controllers/RoleController.cs
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class permissionRolesController : ControllerBase
{
  private readonly IRoleService _service;
  public permissionRolesController(IRoleService service) => _service = service;

 [HttpGet]
  public async Task<IActionResult> GetAllByPage([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    try
    {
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

      int start = 0, end = perPage - 1;
      if (!string.IsNullOrEmpty(range))
      {
        var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
        if (match.Success)
        {
          start = int.Parse(match.Groups[1].Value);
          end = int.Parse(match.Groups[2].Value);
        }
      }

      int count = Math.Max(0, end - start + 1);
      var roles = await _service.GetAllRolesAsync();
      var totalCount = roles.Count();
      var page = roles.Skip(start).Take(count).ToList();

      var endIndex = page.Count > 0 ? start + page.Count - 1 : start - 1;
      Response.Headers["Content-Range"] = $"roles {start}-{endIndex}/{totalCount}";
      Response.Headers["Access-Control-Expose-Headers"] = "Content-Range";

      return Ok(page);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取角色列表失败", detail = ex.Message });
    }
  }

  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    var role = await _service.GetRoleByIdAsync(id);
    return role == null ? NotFound() : Ok(role);
  }

  // [HttpPost]
  // public async Task<IActionResult> Create([FromBody] Role role)
  // {
  //   await _service.CreateRoleAsync(role);
  //   return CreatedAtAction(nameof(Get), new { id = role.Id }, role);
  // }

    [HttpPost]
  public async Task<IActionResult> CreateWithActions([FromBody] CreateRoleRequest req)
  {
    if (req.ActionIds == null || req.ActionIds.Count == 0)
      return BadRequest("actionIds is required.");

    var role = new Role { RoleName = req.RoleName, Description = req.Description };
    await _service.CreateRoleWithActionsAsync(role, req.ActionIds);
    return CreatedAtAction(nameof(Get), new { id = role.Id }, role);
  }


  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, [FromBody] CreateRoleRequest req)
  {
    if (req.ActionIds == null || req.ActionIds.Count == 0)
      return BadRequest("actionIds is required.");

    var role = new Role { RoleName = req.RoleName, Description = req.Description };
    await _service.UpdateRoleWithActionsAsync(id, role, req.ActionIds);
    return NoContent();
  }

  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    await _service.DeleteRoleAsync(id);
    return NoContent();
  }
}
