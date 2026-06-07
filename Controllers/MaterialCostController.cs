using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class MaterialCostController : ControllerBase
{
  private readonly IMaterialCostService _service;

  public MaterialCostController(IMaterialCostService service)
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
      var materialCost = await _service.GetByIdAsync(id);
      if (materialCost == null) return NotFound();
      return Ok(materialCost);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取material cost失败", detail = ex.Message });
    }

  }

  [HttpPost]
  public async Task<IActionResult> Create(MaterialCostDto dto)
  {
    try
    {
      var id = await _service.CreateAsync(dto);
      return Ok(new { id });
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "创建material cost失败", detail = ex.Message });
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
      var (materialCost, totalCount) = await _service.GetPagedAsync(start, count, filters);

      // 设置响应头
      Response.Headers.Append("Content-Range", $"users {start}-{start + materialCost.Count() - 1}/{totalCount}");
      Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

      return Ok(materialCost);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取material Cost列表失败", detail = ex.Message });
    }
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, MaterialCostDto dto)
  {

    try
    {
      await _service.UpdateAsync(id, dto);
      return Ok();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "更新Material Cost失败", detail = ex.Message });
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
      return StatusCode(500, new { message = "删除Material Cost失败", detail = ex.Message });
    }
  }
}
