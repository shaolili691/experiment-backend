// Controllers/PermissionActionsController.cs
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class permissionActionsController : ControllerBase
{
  private readonly IActionPermissionService _service;
  public permissionActionsController(IActionPermissionService service) => _service = service;

 

  [HttpGet("{id}")]
  public async Task<IActionResult> Get(int id)
  {
    var permission = await _service.GetPermissionByIdAsync(id);
    return permission == null ? NotFound() : Ok(permission);
  }

  [HttpGet("role/{roleId}")]
  public async Task<IActionResult> GetByRole(int roleId)
  {
    var permissions = await _service.GetPermissionsByRoleIdAsync(roleId);
    return Ok(permissions);
  }

  [HttpPost]
  public async Task<IActionResult> Create([FromBody] ActionPermission permission)
  {
    await _service.CreatePermissionAsync(permission);
    return CreatedAtAction(nameof(Get), new { id = permission.Id }, permission);
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, [FromBody] ActionPermission permission)
  {
    // 确保ID一致性
    if (id <= 0)
      return BadRequest(new { message = "Invalid action ID" });
    
    // 如果请求体中的ID为0（前端未提供），使用URL中的ID
    if (permission.Id == 0)
      permission.Id = id;
    
    if (id != permission.Id)
      return BadRequest(new { message = $"ID mismatch: URL id={id}, body id={permission.Id}" });
    
    try
    {
      await _service.UpdatePermissionAsync(permission);
      return Ok(new { message = "Action updated successfully", id = id });
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "Update failed", detail = ex.Message });
    }
  }

  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    await _service.DeletePermissionAsync(id);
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
      var permissions = await _service.GetAllPermissionsAsync();
      var totalCount = permissions.Count();
      permissions = permissions.Skip(start).Take(count);

      var pageCount = permissions.Count();
      var endIndex = pageCount > 0 ? start + pageCount - 1 : start - 1;

      // 设置响应头
      Response.Headers["Content-Range"] = $"actionpermissions {start}-{endIndex}/{totalCount}";
      Response.Headers["Access-Control-Expose-Headers"] = "Content-Range";

      return Ok(permissions);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取权限列表失败", detail = ex.Message });
    }
  }
}
