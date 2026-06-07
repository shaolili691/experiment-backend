// Controllers/MaterialsController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using System.Text.Json;
using AutoMapper;

[ApiController]
[Route("api/[controller]")]
public class SalesController : ControllerBase
{
  private readonly AppDbContext _context;
  private readonly SalesOrderService _salesOrderService;
  private readonly IMapper _mapper;
  public SalesController(AppDbContext context, IMapper mapper)
  {
    _context = context;
    _mapper = mapper;
    _salesOrderService = new SalesOrderService(context);
  }

  // [HttpGet]
  // public async Task<IActionResult> GetAll()
  // {
  //   var materials = await _context.Materials.ToListAsync();
  //   return Ok(materials);
  // }
  [Authorize]
  [HttpGet]
  public IActionResult GetSales([FromQuery] string? range, [FromQuery] string? sort, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    var query = _context.SimpleSalesOrders
        .Include(s => s.Product) // 如果需要返回产品详情


        .AsQueryable();

    var sortArray = string.IsNullOrEmpty(sort)
? new string[] { "productId", "ASC" }
: JsonSerializer.Deserialize<string[]>(sort);

    if (sortArray != null && sortArray.Length >= 2)
    {
      var sortField = ConvertToCamelCase(sortArray[0]);

      var sortAsc = string.Equals(sortArray[1], "ASC", StringComparison.OrdinalIgnoreCase);

      if (sortAsc)
      {
        query = query.OrderBy(s => EF.Property<object>(s, sortField));
      }
      else
      {
        query = query.OrderByDescending(s => EF.Property<object>(s, sortField));
      }
    }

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
    var sales = query
        .Skip(start)
        .Take(count)
        .ToList();

    Response.Headers.Append("Content-Range", $"sales {start}-{start + sales.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(sales);
  }

  // 添加辅助方法
  private string ConvertToCamelCase(string input)
  {
    if (string.IsNullOrEmpty(input)) return input;

    // 常见字段名映射
    var fieldMappings = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
    {
      { "id", "Id" },
      { "productId", "ProductId" },
      { "quantity", "Quantity" },
      { "unit", "Unit" },
      { "orderDate", "OrderDate" }
    };

    return fieldMappings.TryGetValue(input, out var mapped) ? mapped :
           char.ToUpper(input[0]) + input.Substring(1);
  }

  [Authorize]
  [HttpPost]
  public async Task<IActionResult> Create(SimpleSalesOrder salesOrder)
  {
    _context.SimpleSalesOrders.Add(salesOrder);
    await _context.SaveChangesAsync();
    return CreatedAtAction(nameof(GetSales), new { id = salesOrder.Id }, salesOrder);
  }

  [Authorize]
  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, SimpleSalesOrder salesOrder)
  {
    var existing = await _context.SimpleSalesOrders.FindAsync(id);
    if (existing == null) return NotFound();

    // 映射
    _mapper.Map(salesOrder, existing);

    await _context.SaveChangesAsync();
    return Ok(existing);
  }


  [Authorize]
  [HttpGet("{id}")]
  public IActionResult GetById(int id)
  {
    var salesOrder = _context.SimpleSalesOrders.FirstOrDefault(s => s.Id == id);
    if (salesOrder == null) return NotFound();
    return Ok(salesOrder);
  }

  [Authorize]
  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    var salesOrder = await _context.SimpleSalesOrders.FindAsync(id);
    if (salesOrder == null) return NotFound();

    _context.SimpleSalesOrders.Remove(salesOrder);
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
  [HttpPost("batchDelete")]
  public async Task<IActionResult> BatchDelete([FromBody] List<int> ids)
  {
    if (ids == null || !ids.Any())
    {
      return BadRequest("未提供任何要删除的订单 ID。");
    }

    // 查询所有匹配的订单
    var salesOrders = await _context.SimpleSalesOrders
        .Where(s => ids.Contains(s.Id))
        .ToListAsync();

    if (!salesOrders.Any())
    {
      return NotFound("未找到任何匹配的订单。");
    }

    _context.SimpleSalesOrders.RemoveRange(salesOrders);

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

    var (successCount, errorSalesOrder) = await _salesOrderService.ImportAsync(file.OpenReadStream());
    return Ok(new { SalesOrderCount = successCount, ErrorSalesOrder = errorSalesOrder });
  }

  [Authorize]
  [HttpGet("items")]
  public IActionResult GetSalesItems()
  {
    var sales = _context.SimpleSalesOrders
        .Include(s => s.Product)
        .ToList();

    var result = sales
        .GroupBy(s => s.OrderDate.Date)
        .Select(g =>
        {
          var dict = new Dictionary<string, object>();
          dict["date"] = g.Key.ToString("yyyy-MM-dd");
          foreach (var prodGroup in g.GroupBy(x => x.Product.Name))
          {
            dict[prodGroup.Key] = prodGroup.Sum(x => x.Quantity);
          }
          return dict;
        })
        .OrderBy(d => d["date"])
        .ToList();

    return Ok(result);
  }

  [Authorize]
  [HttpGet("list")]
  public IActionResult listSales([FromQuery] string? filter = null)
  {
    var query = _context.SimpleSalesOrders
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

    var sales = query.ToList();

    return Ok(sales);
  }
}
