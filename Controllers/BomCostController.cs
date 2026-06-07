using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api/[controller]")]
public class BomCostController : ControllerBase
{
  private readonly IBomCostService _service;

  public BomCostController(IBomCostService service)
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
      var BomCost = await _service.GetByIdAsync(id);
      if (BomCost == null) return NotFound();
      return Ok(BomCost);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取material cost失败", detail = ex.Message });
    }

  }

  [HttpPost]
  public async Task<IActionResult> Create(BomCostDto dto)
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
      var (BomCost, totalCount) = await _service.GetPagedAsync(start, count, filters);

      // 设置响应头
      Response.Headers.Append("Content-Range", $"users {start}-{start + BomCost.Count() - 1}/{totalCount}");
      Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

      return Ok(BomCost);
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "获取material Cost列表失败", detail = ex.Message });
    }
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, BomCostDto dto)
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



  [Authorize]
  [HttpGet("calculate")]
  public async Task<IActionResult> CalculateProductCost([FromServices] BomCostService bomCostService)
  {
    await bomCostService.CalculateProductCost();
    return Ok(new { message = "Calculate the product cost start" });

  }

  
}
