using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using System.Text.Json;
using AutoMapper;
using System.Globalization;
[Route("api/[controller]")]
[ApiController]
public class ProdocProductsController : ControllerBase
{
  private readonly AppDbContext _context;

  public ProdocProductsController(AppDbContext context)
  {
    _context = context;
  }


  [HttpGet("list")]
  public async Task<IActionResult> GetList(
     [FromQuery] string _sort = "ProductId",
     [FromQuery] string _order = "ASC")
  {
    var query = _context.Products.AsQueryable();

    // 排序
    if (!string.IsNullOrEmpty(_sort))
    {
      try
      {
        if (string.Equals(_order, "DESC", StringComparison.OrdinalIgnoreCase))
          query = query.OrderByDescending(e => EF.Property<object>(e, _sort));
        else
          query = query.OrderBy(e => EF.Property<object>(e, _sort));
      }
      catch
      {
        query = query.OrderBy(e => e.ProductId); // 默认排序
      }
    }

    var list = await query.ToListAsync();
    var total = list.Count;

    // 设置 Content-Range header，必须加上 Access-Control-Expose-Headers
    Response.Headers.Add("Access-Control-Expose-Headers", "Content-Range");
    Response.Headers.Add("Content-Range", $"ProDocProducts 0-{total - 1}/{total}");

    // 返回对象，不是数组
    return Ok(new { data = list, total });
  }


  // GET: prodoc/products/5
  [HttpGet("{id}")]
  public async Task<ActionResult<Product>> GetProduct(int id)
  {
    var product = await _context.Products.FindAsync(id);

    if (product == null)
    {
      return NotFound();
    }

    return product;
  }

  // POST: prodoc/products
  [HttpPost]
  public async Task<ActionResult<Product>> CreateProduct(Product product)
  {
    _context.Products.Add(product);
    await _context.SaveChangesAsync();

    return CreatedAtAction(nameof(GetProduct), new { id = product.Id }, product);
  }

  [Authorize]
  [HttpGet]
  public IActionResult GetProducts([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    // 包含导航属性的查询
    var query = _context.Products
        .Include(p => p.MaterialProduct) // 包含 Material 导航属性
        .AsQueryable();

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
    // 转换为 DTO
    var products = query
        .Skip(start)
        .Take(count)
        .Select(p => new ProductWithMaterialDto
        {
          Id = p.Id,
          ProductId = p.ProductId,
          GrossWeight = p.GrossWeight,
          NetWeight = p.NetWeight,
          Cube = p.Cube,
          CartonSize = p.CartonSize,
          ProductPrice = p.ProductPrice,
          Name = p.MaterialProduct != null ? p.MaterialProduct.Name : null,
        })
        .ToList();

    Response.Headers.Append("Content-Range", $"products {start}-{start + products.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(products);

  }

  // PUT: prodoc/products/5
  [HttpPut("{id}")]
  public async Task<IActionResult> UpdateProduct(int id, Product product)
  {
    if (id != product.Id)
    {
      return BadRequest();
    }


    var existing = await _context.Products.FindAsync(id);
    if (existing == null) return NotFound();

    existing.GrossWeight = product.GrossWeight;
    existing.NetWeight = product.NetWeight;
    existing.Cube = product.Cube;
    existing.CartonSize = product.CartonSize;
    existing.ProductPrice = product.ProductPrice;

    await _context.SaveChangesAsync();
    return Ok(existing);

  }

  // DELETE: prodoc/products/5
  [HttpDelete("{id}")]
  public async Task<IActionResult> DeleteProduct(int id)
  {
    var product = await _context.Products.FindAsync(id);
    if (product == null)
    {
      return NotFound();
    }

    _context.Products.Remove(product);
    await _context.SaveChangesAsync();

    return NoContent();
  }

  // DELETE: prodoc/products/batchDelete
  [HttpPost("batchDelete")]
  public async Task<IActionResult> DeleteMany([FromBody] int[] ids)
  {
    var products = await _context.Products
        .Where(p => ids.Contains(p.Id))
        .ToListAsync();

    _context.Products.RemoveRange(products);
    await _context.SaveChangesAsync();

    return NoContent();
  }

  [HttpPost("import")]
  public async Task<IActionResult> ImportProducts(IFormFile file)
  {
    if (file == null || file.Length == 0)
      return BadRequest("No file uploaded");

    var created = new List<Product>();
    var updated = new List<Product>();
    var errors = new List<string>();

    using var stream = file.OpenReadStream();
    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

    // 简单 CSV 解析，支持双引号转义
    static string[] ParseCsvLine(string line)
    {
      if (string.IsNullOrEmpty(line)) return Array.Empty<string>();
      var cols = new List<string>();
      var sb = new StringBuilder();
      bool inQuotes = false;
      for (int i = 0; i < line.Length; i++)
      {
        var c = line[i];
        if (c == '"')
        {
          if (inQuotes && i + 1 < line.Length && line[i + 1] == '"')
          {
            sb.Append('"'); i++;
          }
          else inQuotes = !inQuotes;
        }
        else if (c == ',' && !inQuotes)
        {
          cols.Add(sb.ToString());
          sb.Clear();
        }
        else sb.Append(c);
      }
      cols.Add(sb.ToString());
      return cols.ToArray();
    }

    // 读取首行，判断是否为 header（包含非数字列名）
    string? firstLine = await reader.ReadLineAsync();
    if (string.IsNullOrWhiteSpace(firstLine))
      return BadRequest("CSV 文件为空");

    var firstCols = ParseCsvLine(firstLine);
    // 期望的列名（不区分大小写）
    var expected = new[] { "ProductId", "GrossWeight", "NetWeight", "Cube", "ProductPrice", "CartonSize" };
    bool hasHeader = firstCols.Any(c => expected.Any(e => string.Equals(e, c?.Trim().Trim('"'), StringComparison.OrdinalIgnoreCase)));

    string[] headers;
    var rows = new List<string[]>();
    if (hasHeader)
    {
      headers = firstCols.Select(h => h?.Trim().Trim('"') ?? string.Empty).ToArray();
    }
    else
    {
      // 第一行 是数据，使用默认顺序
      headers = expected;
      rows.Add(firstCols);
    }

    // 读取剩余行
    while (!reader.EndOfStream)
    {
      var line = await reader.ReadLineAsync();
      if (line == null) continue;
      var cols = ParseCsvLine(line);
      rows.Add(cols);
    }

    // 构建 header -> index map
    var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    for (int i = 0; i < headers.Length; i++)
    {
      if (!string.IsNullOrWhiteSpace(headers[i]) && !headerMap.ContainsKey(headers[i]))
        headerMap[headers[i]] = i;
    }

    // 收集所有 productId 以便一次性查询数据库
    var productIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
    for (int r = 0; r < rows.Count; r++)
    {
      var cols = rows[r];
      if (headerMap.TryGetValue("ProductId", out var idx) && idx < cols.Length)
      {
        var pid = cols[idx].Trim().Trim('"');
        if (!string.IsNullOrEmpty(pid)) productIds.Add(pid);
      }
    }

    var existingMap = new Dictionary<string, Product>(StringComparer.OrdinalIgnoreCase);
    if (productIds.Count > 0)
    {
      var existings = await _context.Products
        .Where(p => productIds.Contains(p.ProductId))
        .ToListAsync();
      foreach (var p in existings)
      {
        if (!string.IsNullOrEmpty(p.ProductId) && !existingMap.ContainsKey(p.ProductId))
          existingMap[p.ProductId] = p;
      }
    }

    // 逐行解析并 upsert
    for (int r = 0; r < rows.Count; r++)
    {
      var cols = rows[r];
      string RowField(string name)
      {
        if (headerMap.TryGetValue(name, out var idx) && idx < cols.Length)
          return cols[idx].Trim().Trim('"');
        return string.Empty;
      }

      try
      {
        var productId = RowField("ProductId");
        if (string.IsNullOrWhiteSpace(productId))
        {
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行缺少 ProductId");
          continue;
        }

        // 解析数值字段（使用 InvariantCulture）
        bool TryParseDecimal(string s, out decimal v)
        {
          s = s?.Replace(",", "").Trim();
          return decimal.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out v);
        }
        bool TryParseInt(string s, out int iv)
        {
          s = s?.Trim();
          return int.TryParse(s, NumberStyles.Any, CultureInfo.InvariantCulture, out iv);
        }

        decimal grossWeight = 0m, netWeight = 0m, cube = 0m, productPrice = 0m;
        int cartonSize = 0;

        if (!TryParseDecimal(RowField("GrossWeight"), out grossWeight) && !string.IsNullOrEmpty(RowField("GrossWeight")))
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行 GrossWeight 解析失败");

        if (!TryParseDecimal(RowField("NetWeight"), out netWeight) && !string.IsNullOrEmpty(RowField("NetWeight")))
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行 NetWeight 解析失败");

        if (!TryParseDecimal(RowField("Cube"), out cube) && !string.IsNullOrEmpty(RowField("Cube")))
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行 Cube 解析失败");

        if (!TryParseDecimal(RowField("ProductPrice"), out productPrice) && !string.IsNullOrEmpty(RowField("ProductPrice")))
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行 ProductPrice 解析失败");

        if (!TryParseInt(RowField("CartonSize"), out cartonSize) && !string.IsNullOrEmpty(RowField("CartonSize")))
          errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行 CartonSize 解析失败");

        if (existingMap.TryGetValue(productId, out var exist))
        {
          // 更新
          exist.GrossWeight = grossWeight;
          exist.NetWeight = netWeight;
          exist.Cube = cube;
          exist.ProductPrice = productPrice;
          exist.CartonSize = cartonSize;
          updated.Add(exist);
        }
        else
        {
          var prod = new Product
          {
            ProductId = productId,
            GrossWeight = grossWeight,
            NetWeight = netWeight,
            Cube = cube,
            ProductPrice = productPrice,
            CartonSize = cartonSize
          };
          _context.Products.Add(prod);
          created.Add(prod);
          existingMap[productId] = prod;
        }
      }
      catch (Exception ex)
      {
        errors.Add($"第 {r + (hasHeader ? 2 : 1)} 行处理出错: {ex.Message}");
      }
    }

    try
    {
      await _context.SaveChangesAsync();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "保存数据库失败", detail = ex.Message });
    }

    return Ok(new { created = created.Count, updated = updated.Count, errors });
  }

}