// Controllers/MaterialsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using System.Text.Json;
using AutoMapper;

[ApiController]
[Route("api/[controller]")]
public class MaterialsController : ControllerBase
{
  private readonly AppDbContext _context;
  private readonly MaterialService _materialService;
  private readonly MaterialCalculationService _materialCalculationService;

  private readonly IMapper _mapper;
  public MaterialsController(AppDbContext context, IMapper mapper)
  {
    _context = context;
    _mapper = mapper;
    _materialService = new MaterialService(context);
    _materialCalculationService = new MaterialCalculationService(context);
  }

  // [HttpGet]
  // public async Task<IActionResult> GetAll()
  // {
  //   var materials = await _context.Materials.ToListAsync();
  //   return Ok(materials);
  // }
  [Authorize]
  [HttpGet]
  public IActionResult GetMaterials([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    // 假设你有 materials 列表
    var query = _context.Materials.AsQueryable();

    // 处理 filter
    if (!string.IsNullOrEmpty(filter))
    {
      // 反序列化为字典
      var filterDict = JsonSerializer.Deserialize<Dictionary<string, string>>(filter);

      if (filterDict != null && filterDict.TryGetValue("productId", out var productId))
      {
        query = query.Where(m => m.ProductId.Contains(productId));
      }
    }
    // 按照 productId 升序
    query = query.OrderBy(m => m.ProductId);
    int start = 0, end = 9;
    if (!string.IsNullOrEmpty(range))
    {
      // 解析 range=[start,end]
      var match = System.Text.RegularExpressions.Regex.Match(range, @"\[(\d+),(\d+)\]");
      if (match.Success)
      {
        start = int.Parse(match.Groups[1].Value);
        end = int.Parse(match.Groups[2].Value);
      }
    }
    int count = end - start + 1;
    var totalCount = query.Count();
    var materials = query.Skip(start).Take(count).ToList();

    Response.Headers.Append("Content-Range", $"materials {start}-{start + materials.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(materials);
  }

  [Authorize]
  [HttpPost]
  public async Task<IActionResult> Create(Material material)
  {
    _context.Materials.Add(material);
    await _context.SaveChangesAsync();
    return CreatedAtAction(nameof(GetMaterials), new { id = material.Id }, material);
  }

  [Authorize]
  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, Material material)
  {
    var existing = await _context.Materials.FindAsync(id);
    if (existing == null) return NotFound();

    Console.WriteLine($"Before mapping: Description={existing.Description}, Type={existing.Type}");

    // 映射
    _mapper.Map(material, existing);

    // 查看映射后
    Console.WriteLine($"After mapping: Description={existing.Description}, Type={existing.Type}");

    await _context.SaveChangesAsync();
    return Ok(existing);
  }

  // GET api/materials/5
  [Authorize]
  [HttpGet("{id}")]
  public IActionResult GetById(int id)
  {
    var material = _context.Materials.FirstOrDefault(m => m.Id == id);
    if (material == null) return NotFound();
    return Ok(material);
  }

  [Authorize]
  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    var material = await _context.Materials.FindAsync(id);
    if (material == null) return NotFound();

    _context.Materials.Remove(material);
    try
    {
      await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      // 外键约束导致删除失败
      return Conflict(new { message = "该物料已被其他数据引用，无法删除。" });
    }
    return NoContent();
  }

  [Authorize]
  [HttpPost("import")]
  public async Task<IActionResult> ImportMaterials(IFormFile file)
  {
    if (file == null || file.Length == 0)
    {
      return BadRequest("No file uploaded");
    }

    var (successCount, errorMaterials) = await _materialService.ImportAsync(file.OpenReadStream());
    return Ok(new { MaterialCount = successCount, ErrorMaterials = errorMaterials });


  }

  [Authorize]
  [HttpPost("calculate")]
  public async Task<IActionResult> CalculateMaterials([FromBody] CalculateMaterialsRequest request)
  {
    try
    {
      var materialsToBuy = await _materialCalculationService.CalculateMaterialsAsync(request);
      return Ok(materialsToBuy);
    }
    catch (ArgumentException ex)
    {
      return BadRequest(ex.Message);
    }
    catch (InvalidOperationException ex)
    {
      return BadRequest(ex.Message);
    }
  }

  [Authorize]
  [HttpGet("sap")]
  public async Task<IActionResult> SyncMaterialFromSap([FromServices] MaterialSyncHostedService hostedService)
  {
    await hostedService.TriggerRunAsync();
    return Ok(new { message = "Material sync task triggered successfully." });

  }

  [Authorize]
  [HttpPost("batchDelete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    if (ids == null || !ids.Any())
    {
      return BadRequest("未提供任何要删除的material ID。");
    }

    // 查询所有匹配的订单
    var materials = await _context.Materials
        .Where(s => ids.Contains(s.Id))
        .ToListAsync();

    if (!materials.Any())
    {
      return NotFound("未找到任何匹配的Material。");
    }

    _context.Materials.RemoveRange(materials);

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      // 外键约束导致删除失败
      return Conflict(new { message = "部分material已被其他数据引用，无法删除。" });
    }

    return NoContent();
  }

}
