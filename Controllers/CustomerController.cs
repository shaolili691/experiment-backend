// Controllers/prodocCustomerController.cs
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Authorization;
using System.Text;
using System.Text.Json;
using AutoMapper;
[Route("api/[controller]")]
[ApiController]
public class prodocCustomerController : ControllerBase
{
  private readonly AppDbContext _context;

  public prodocCustomerController(AppDbContext context)
  {
    _context = context;
  }


  [HttpGet("list")]
  public async Task<IActionResult> GetList(
     [FromQuery] string _sort = "Id",
     [FromQuery] string _order = "ASC")
  {
    var query = _context.Customers.AsQueryable();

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
        query = query.OrderBy(e => e.Id); // 默认排序
      }
    }

    var list = await query.ToListAsync();
    var total = list.Count;

    // 设置 Content-Range header，必须加上 Access-Control-Expose-Headers
    Response.Headers.Add("Access-Control-Expose-Headers", "Content-Range");
    Response.Headers.Add("Content-Range", $"Customers 0-{total - 1}/{total}");

    // 返回对象，不是数组
    return Ok(new { data = list, total });
  }


  // GET: prodoc/products/5
  [HttpGet("{id}")]
  public async Task<ActionResult<Customer>> GetCustomer(int id)
  {
    var customer = await _context.Customers.FindAsync(id);

    if (customer == null)
    {
      return NotFound();
    }

    return customer;
  }

  // POST: prodoc/products
  [HttpPost]
  public async Task<ActionResult<Customer>> CreateCustomer(Customer customer)
  {
    _context.Customers.Add(customer);
    await _context.SaveChangesAsync();

    return CreatedAtAction(nameof(GetCustomer), new { id = customer.Id }, customer);
  }

  [Authorize]
  [HttpGet]
  public IActionResult GetCustomer([FromQuery] string? range, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  {
    // 包含导航属性的查询
    var query = _context.Customers

        .AsQueryable();

    // 处理 filter
    if (!string.IsNullOrEmpty(filter))
    {
      // 反序列化为字典
      var filterDict = JsonSerializer.Deserialize<Dictionary<string, string>>(filter);

      if (filterDict != null && filterDict.TryGetValue("productId", out var productId))
      {
        query = query.Where(m => m.Id == int.Parse(productId));
      }
    }
    // 按照 productId 升序
    query = query.OrderBy(m => m.Id);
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
    var customers = query
        .Skip(start)
        .Take(count)
        .Select(c => new Customer
        {
          Id = c.Id,
          CustomerName = c.CustomerName,
          Email = c.Email,
          Phone = c.Phone,
          Attn = c.Attn,
          Building = c.Building,
          Road = c.Road,
          City = c.City,
          Country = c.Country,
          Fax = c.Fax
        })
        .ToList();

    Response.Headers.Append("Content-Range", $"customers {start}-{start + customers.Count - 1}/{totalCount}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(customers);

  }

  // PUT: prodoc/products/5
  [HttpPut("{id}")]
  public async Task<IActionResult> UpdateCustomer(int id, Customer customer)
  {
    if (id != customer.Id)
    {
      return BadRequest();
    }


    var existing = await _context.Customers.FindAsync(id);
    if (existing == null) return NotFound();

    existing.CustomerName = customer.CustomerName;
    existing.Email = customer.Email;
    existing.Phone = customer.Phone;
    existing.Attn = customer.Attn;
    existing.Building = customer.Building;
    existing.Road = customer.Road;
    existing.City = customer.City;
    existing.Country = customer.Country;
    existing.Fax = customer.Fax;

    await _context.SaveChangesAsync();
    return Ok(existing);

  }

  // DELETE: prodoc/products/5
  [HttpDelete("{id}")]
  public async Task<IActionResult> DeleteCustomer(int id)
  {
    var customer = await _context.Customers.FindAsync(id);
    if (customer == null)
    {
      return NotFound();
    }

    _context.Customers.Remove(customer);
    await _context.SaveChangesAsync();

    return NoContent();
  }

  // DELETE: prodoc/products/batchDelete
  [HttpPost("batchDelete")]
  public async Task<IActionResult> DeleteMany([FromBody] int[] ids)
  {
    var customers = await _context.Customers
        .Where(p => ids.Contains(p.Id))
        .ToListAsync();

    _context.Customers.RemoveRange(customers);
    await _context.SaveChangesAsync();

    return NoContent();
  }

  [Authorize]
  [HttpPost("import")]
  public async Task<IActionResult> ImportCustomer(IFormFile file)
  {
    if (file == null || file.Length == 0)
    {
      return BadRequest("No file uploaded");
    }

    var created = new List<Customer>();
    var updated = new List<Customer>();
    var errors = new List<string>();

    // 允许 UTF-8/BOM 自动识别
    using var stream = file.OpenReadStream();
    using var reader = new StreamReader(stream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true);

    // 简单的 CSV 解析（支持双引号包裹并含逗号）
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
          if (inQuotes && i + 1 < line.Length && line[i + 1] == '"') // 双引号转义
          {
            sb.Append('"');
            i++;
          }
          else
          {
            inQuotes = !inQuotes;
          }
        }
        else if (c == ',' && !inQuotes)
        {
          cols.Add(sb.ToString());
          sb.Clear();
        }
        else
        {
          sb.Append(c);
        }
      }
      cols.Add(sb.ToString());
      return cols.ToArray();
    }

    string? headerLine = await reader.ReadLineAsync();
    if (string.IsNullOrEmpty(headerLine))
    {
      return BadRequest("CSV 文件为空或缺少表头");
    }

    var headers = ParseCsvLine(headerLine)
      .Select(h => h?.Trim().Trim('\"'))
      .ToArray();

    // 构建 header -> index 映射
    var headerMap = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    for (int i = 0; i < headers.Length; i++)
    {
      if (!string.IsNullOrEmpty(headers[i]) && !headerMap.ContainsKey(headers[i]))
        headerMap[headers[i]] = i;
    }

    // 必须包含 CustomerName 列
    if (!headerMap.ContainsKey("CustomerName"))
      return BadRequest("CSV 必须包含 CustomerName 列");

    // 读取所有行并解析为字典列表
    var rows = new List<string[]>();
    int lineNo = 1;
    while (!reader.EndOfStream)
    {
      lineNo++;
      var line = await reader.ReadLineAsync();
      if (line == null) continue;
      var cols = ParseCsvLine(line);
      rows.Add(cols);
    }

    // 预收集 CSV 中出现的所有 CustomerName（用于一次性查询已有客户）
    var names = new List<string>();
    string GetFieldFromCols(string[] cols, string name)
    {
      if (headerMap.TryGetValue(name, out var idx) && idx < cols.Length)
        return cols[idx].Trim().Trim('\"');
      return string.Empty;
    }

    for (int r = 0; r < rows.Count; r++)
    {
      var nm = GetFieldFromCols(rows[r], "CustomerName");
      if (!string.IsNullOrWhiteSpace(nm))
        names.Add(nm.Trim());
    }

    var existingMapByName = new Dictionary<string, Customer>(StringComparer.OrdinalIgnoreCase);
    if (names.Count > 0)
    {
      var distinctLower = names.Select(n => n.Trim().ToLowerInvariant()).Distinct().ToList();
      // 从数据库一次性查询已存在的客户（不使用 AsNoTracking，便于后续更新）
      var existings = await _context.Customers
        .Where(c => distinctLower.Contains(c.CustomerName.ToLower()))
        .ToListAsync();

      foreach (var e in existings)
      {
        if (!string.IsNullOrEmpty(e.CustomerName) && !existingMapByName.ContainsKey(e.CustomerName))
          existingMapByName[e.CustomerName.Trim().ToLowerInvariant()] = e;
      }
    }

    // 逐行处理（以 CustomerName 为键：存在则更新，不存在则新增）
    for (int r = 0; r < rows.Count; r++)
    {
      var cols = rows[r];
      try
      {
        string GetField(string name)
        {
          if (headerMap.TryGetValue(name, out var idx) && idx < cols.Length)
            return cols[idx].Trim().Trim('\"');
          return string.Empty;
        }

        var customerName = GetField("CustomerName")?.Trim();
        if (string.IsNullOrWhiteSpace(customerName))
        {
          errors.Add($"第 {r + 2} 行缺少 CustomerName");
          continue;
        }

        var email = GetField("Email");
        var phone = GetField("Phone");
        var attn = GetField("Attn");
        var building = GetField("Building");
        var road = GetField("Road");
        var city = GetField("City");
        var country = GetField("Country");
        var fax = GetField("Fax");

        var key = customerName.ToLowerInvariant();
        if (existingMapByName.TryGetValue(key, out var exist))
        {
          // 更新已有记录
          exist.CustomerName = customerName;
          exist.Email = email;
          exist.Phone = phone;
          exist.Attn = attn;
          exist.Building = building;
          exist.Road = road;
          exist.City = city;
          exist.Country = country;
          exist.Fax = fax;
          updated.Add(exist);
        }
        else
        {
          // 新增
          var cust = new Customer
          {
            CustomerName = customerName,
            Email = email,
            Phone = phone,
            Attn = attn,
            Building = building,
            Road = road,
            City = city,
            Country = country,
            Fax = fax
          };
          created.Add(cust);
          _context.Customers.Add(cust);
          // 把新建的也放入 map，防止 CSV 中后续同名行重复创建
          existingMapByName[key] = cust;
        }
      }
      catch (Exception ex)
      {
        errors.Add($"第 {r + 2} 行解析失败: {ex.Message}");
      }
    }

    // 保存所有变更
    try
    {
      await _context.SaveChangesAsync();
    }
    catch (Exception ex)
    {
      return StatusCode(500, new { message = "保存数据库时出错", detail = ex.Message });
    }

    return Ok(new
    {
      created = created.Count,
      updated = updated.Count,
      errors
    });
  }
}