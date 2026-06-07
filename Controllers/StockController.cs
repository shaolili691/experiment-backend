// Controllers/StockController.cs
using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using SAPBOMService;

[ApiController]
[Route("api/[controller]")]
public class StockController : ControllerBase
{
  private readonly AppDbContext _context;
  private readonly StockService _stockService;

  public StockController(AppDbContext context)
  {
    _context = context;
    _stockService = new StockService(context);
  }

  // [HttpGet]
  // public async Task<IActionResult> GetAll()
  // {
  //   var stocks = await _context.Stocks
  //       .ToListAsync();
  //   return Ok(stocks);
  // }
  [Authorize]
  [HttpGet]
  public IActionResult GetStock([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    var query = _context.Stocks
        .Include(s => s.Product) // 如果需要返回产品详情
        .AsQueryable();

    // 处理 filter
    if (!string.IsNullOrEmpty(filter))
    {
      if (!string.IsNullOrEmpty(filter))
      {
        var filterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter);

        if (filterDict != null)
        {
          if (filterDict.TryGetValue("productId", out var productIdElem) && productIdElem.ValueKind == JsonValueKind.String)
          {
            var productId = productIdElem.GetString();
            query = query.Where(s => s.ProductId.Contains(productId));
          }
          if (filterDict.TryGetValue("ts", out var tsElem) && tsElem.ValueKind == JsonValueKind.Number)
          {
            var ts = tsElem.GetInt64();
            // 这里可以根据 ts 做筛选，比如时间戳转 DateTime
            // var date = DateTimeOffset.FromUnixTimeMilliseconds(ts).DateTime;
            // query = query.Where(s => s.OrderDate != null && s.OrderDate >= date);
          }
        }
      }

    }
    query = query.OrderBy(s => s.ProductId);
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
    var stocks = query
        .Skip(start)
        .Take(count)
        .ToList();

    Response.Headers.Append("Content-Range", $"sales {start}-{start + stocks.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(stocks);
  }
  [HttpPost]
  public async Task<IActionResult> Create(Stock stock)
  {
    // 查找是否已存在相同 ProductId 的库存
    var existing = await _context.Stocks.FirstOrDefaultAsync(s => s.ProductId == stock.ProductId);

    if (existing != null)
    {
      // 已存在则更新数量和位置
      existing.Quantity = stock.Quantity;
      existing.Location = stock.Location;
      await _context.SaveChangesAsync();
      return Ok(existing);
    }
    else
    {
      // 不存在则新增
      _context.Stocks.Add(stock);
      await _context.SaveChangesAsync();
      return CreatedAtAction(nameof(GetStock), new { id = stock.Id }, stock);
    }
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, Stock stock)
  {
    var existing = await _context.Stocks.FindAsync(id);
    if (existing == null) return NotFound();

    existing.Quantity = stock.Quantity;
    existing.Location = stock.Location;

    await _context.SaveChangesAsync();
    return Ok(existing);
  }

  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    var stock = await _context.Stocks.FindAsync(id);
    if (stock == null) return NotFound();

    _context.Stocks.Remove(stock);
    await _context.SaveChangesAsync();
    return NoContent();
  }

  [Authorize]
  [HttpPost("batchDelete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    if (ids == null || !ids.Any())
    {
      return BadRequest("未提供任何要删除的订单 ID。");
    }

    // 查询所有匹配的订单
    var stockes = await _context.Stocks
        .Where(s => ids.Contains(s.Id))
        .ToListAsync();

    if (!stockes.Any())
    {
      return NotFound("未找到任何匹配的订单。");
    }

    _context.Stocks.RemoveRange(stockes);

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (DbUpdateException)
    {
      // 外键约束导致删除失败
      return Conflict(new { message = "部分订单已被其他数据引用，无法删除。" });
    }

    return NoContent();
  }


  [Authorize]
  [HttpPost("import")]
  public async Task<IActionResult> ImportSales(IFormFile file)
  {
    if (file == null || file.Length == 0)
    {
      return BadRequest("No file uploaded");
    }

    var (successCount, errorStock) = await _stockService.ImportAsync(file.OpenReadStream());
    return Ok(new { StockCount = successCount, ErrorStock = errorStock });
  }


  [Authorize]
  [HttpGet("{id}")]
  public IActionResult GetById(int id)
  {
    var stock = _context.Stocks.FirstOrDefault(s => s.Id == id);
    if (stock == null) return NotFound();
    return Ok(stock);
  }

  [Authorize]
  [HttpGet("getStock/{id}")]
  public IActionResult GetStockById(string id)
  {
    var stock = _context.Stocks.FirstOrDefault(s => s.ProductId == id);
    if (stock == null) return NotFound();
    // 查询所有包含该 ProductId 的 BOM
    var boms = _context.BOMs
        .Include(b => b.Items) // 包含 BOM 的 Items
        .Where(b => b.Items.Any(i => i.ProductId == id))
        .ToList();

    // 获取 BOM 中所有相关的 ProductId
    var bomProductIds = boms
        .Select(b => b.ProductId)
        .Distinct()
        .ToList();

    // 构造 ProductId 和 Size 的字典
    var productSizeDictionary = _context.Materials
        .Where(m => bomProductIds.Contains(m.ProductId))
        .ToDictionary(m => m.ProductId, m => m.Size);

    // 构造 MaterialBomInfo 列表
    var materialBomInfos = boms.Select(b => new MaterialBomInfo
    {
      ProductId = b.ProductId,
      Name = b.Product?.Name,
      BlendSize = b.BlendSize,
      Size = productSizeDictionary.ContainsKey(b.ProductId) ? productSizeDictionary[b.ProductId] : 0m,
      BomQuantity = b.Items
            .Where(i => i.ProductId == id) // 过滤 BOM 中物料是当前 ProductId 的项
            .Sum(i => i.Quantity ?? 0), // 计算总数量
    }).OrderBy(b => b.ProductId).ToList();

    MaterialDto materialDto = new MaterialDto
    {
      Id = stock.Id,
      ProductId = stock.ProductId,
      Name = stock.Product?.Name,
      StockQuantity = stock.Quantity,
      MaterialBomInfos = materialBomInfos // 赋值 MaterialBomInfo 列表

    };
    return Ok(materialDto);
  }

  [Authorize]
  [HttpGet("list")]
  public IActionResult ListStock([FromQuery] string? filter = null)
  {
    var query = _context.Stocks
        .Include(s => s.Product) // 如果需要返回产品详情
        .AsQueryable();

    // 处理 filter
    if (!string.IsNullOrEmpty(filter))
    {
      var filterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter);

      if (filterDict != null)
      {
        if (filterDict.TryGetValue("productId", out var productIdElem) && productIdElem.ValueKind == JsonValueKind.String)
        {
          var productId = productIdElem.GetString();
          query = query.Where(s => s.ProductId.Contains(productId));
        }
        if (filterDict.TryGetValue("ts", out var tsElem) && tsElem.ValueKind == JsonValueKind.Number)
        {
          var ts = tsElem.GetInt64();
          // 这里可以根据 ts 做筛选，比如时间戳转 DateTime
          // var date = DateTimeOffset.FromUnixTimeMilliseconds(ts).DateTime;
          // query = query.Where(s => s.OrderDate != null && s.OrderDate >= date);
        }
      }
    }

    var stocks = query.OrderBy(s => s.ProductId).ToList();

    return Ok(stocks);
  }

  [Authorize]
  [HttpGet("sap")]
  public async Task<IActionResult> SyncInventoryFromSap([FromServices] InventorySyncHostedService hostedService)
  {
    await hostedService.TriggerRunAsync();
    return Ok(new { message = "Inventory sync task triggered successfully." });

  }
}
