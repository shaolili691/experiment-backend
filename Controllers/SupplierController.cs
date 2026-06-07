using System.Text.Json;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

[ApiController]
[Route("api/[controller]")]
public class SupplierController : ControllerBase
{
  private readonly AppDbContext _context;
  private readonly SupplierService _supplierService;


  public SupplierController(AppDbContext context)
  {
    _context = context;
    _supplierService = new SupplierService(context);
  }

  // [Authorize]
  // [HttpGet]
  // public IActionResult GetSuppliers([FromQuery] int page = 1, [FromQuery] int perPage = 10, [FromQuery] string? filter = null)
  // {
  //   var query = _context.Suppliers.AsQueryable();

  //   // 处理 filter
  //   if (!string.IsNullOrEmpty(filter))
  //   {
  //     var filterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter);
  //     if (filterDict != null)
  //     {
  //       if (filterDict.TryGetValue("name", out var nameElem) && nameElem.ValueKind == JsonValueKind.String)
  //       {
  //         var name = nameElem.GetString();
  //         query = query.Where(s => s.Name.Contains(name));
  //       }
  //       if (filterDict.TryGetValue("contactPerson", out var contactElem) && contactElem.ValueKind == JsonValueKind.String)
  //       {
  //         var contact = contactElem.GetString();
  //         query = query.Where(s => s.ContactPerson.Contains(contact));
  //       }
  //     }
  //   }

  //   var totalCount = query.Count();
  //   var suppliers = query
  //       .Skip((page - 1) * perPage)
  //       .Take(perPage)
  //       .ToList();

  //   Response.Headers.Append("Content-Range", $"suppliers {(page - 1) * perPage}-{(page - 1) * perPage + suppliers.Count - 1}/{totalCount}");
  //   Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

  //   return Ok(suppliers);
  // }

  [Authorize]
  [HttpGet]
  public async Task<ActionResult<object>> GetSuppliers(
    [FromQuery] string? filter,
    [FromQuery] string? range, [FromQuery] int perPage = 10)
  {
    var query = _context.Suppliers.Include(s => s.Contacts).AsQueryable();

    // filter 逻辑同前文
    if (!string.IsNullOrEmpty(filter))
    {
      var filterDict = JsonSerializer.Deserialize<Dictionary<string, JsonElement>>(filter);
      if (filterDict != null)
      {
        if (filterDict.TryGetValue("name", out var nameElem) && nameElem.ValueKind == JsonValueKind.String)
        {
          var name = nameElem.GetString();
          query = query.Where(s => s.Name.Contains(name));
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
    var total = await query.CountAsync();
    var suppliers = await query
        .OrderBy(s => s.Id)
        .Skip(start)
        .Take(count)
        .Select(s => new SupplierDto
        {
          Id = s.Id,
          Name = s.Name,
          Address = s.Address,
          ExpiredDate = s.ExpiredDate,
          Contacts = s.Contacts.Select(c => new SupplierContactDto
          {
            Name = c.Name,
            Phone = c.Phone,
            Email = c.Email
          }).ToList()
        })
        .ToListAsync();


    Response.Headers.Append("Content-Range", $"suppliers {start}-{start + suppliers.Count - 1}/{total}");
    Response.Headers.Append("Access-Control-Expose-Headers", "Content-Range");

    return Ok(suppliers);
  }

  [HttpPost]
  public async Task<IActionResult> CreateSupplier([FromBody] SupplierDto dto)
  {
    // 创建 Supplier 实体
    var supplier = new Supplier
    {
      Name = dto.Name,
      Address = dto.Address,
      ExpiredDate = dto.ExpiredDate,
      Contacts = dto.Contacts?.Select(c => new SupplierContact
      {
        Name = c.Name,
        Phone = c.Phone,
        Email = c.Email
      }).ToList() ?? new List<SupplierContact>()
    };

    // 添加 Supplier 到数据库
    _context.Suppliers.Add(supplier);
    await _context.SaveChangesAsync();

    // 创建 Factory 和 Certificate 实体
    foreach (var factoryDto in dto.Factories)
    {
      var factory = new Factory
      {
        Name = factoryDto.Name,
        Address = factoryDto.Address,
        SupplierId = supplier.Id
      };

      _context.Factories.Add(factory);
      await _context.SaveChangesAsync();

      foreach (var certificateDto in factoryDto.Certificates)
      {
        var certificate = new Certificate
        {
          Name = certificateDto.Name,
          IssueDate = certificateDto.IssueDate,
          ExpiryDate = certificateDto.ExpiryDate,
          FactoryId = factory.Id
        };

        _context.Certificates.Add(certificate);
      }
    }

    // 保存所有更改
    await _context.SaveChangesAsync();

    return CreatedAtAction(nameof(GetSuppliers), new { id = supplier.Id }, supplier);
  }

  [HttpPut("{id}")]
  public async Task<IActionResult> Update(int id, [FromBody] SupplierDto dto)
  {
    var supplier = await _context.Suppliers
        .Include(s => s.Contacts)
        .Include(s => s.Factories)
        .ThenInclude(f => f.Certificates)
        .FirstOrDefaultAsync(s => s.Id == id);

    if (supplier == null)
      return NotFound();

    // 更新 Supplier 的基本信息
    supplier.Name = dto.Name;
    supplier.Address = dto.Address;
    supplier.ExpiredDate = dto.ExpiredDate;

    // 清理旧的 Contacts
    _context.SupplierContacts.RemoveRange(supplier.Contacts);

    // 保存新的 Contacts
    supplier.Contacts = dto.Contacts.Select(c => new SupplierContact
    {
      Name = c.Name,
      Phone = c.Phone,
      Email = c.Email,
      SupplierId = supplier.Id
    }).ToList();

    // 清理旧的 Factories 和 Certificates
    foreach (var factory in supplier.Factories)
    {
      _context.Certificates.RemoveRange(factory.Certificates); // 删除 Certificates
    }
    _context.Factories.RemoveRange(supplier.Factories); // 删除 Factories

    // 保存新的 Factories 和 Certificates
    supplier.Factories = dto.Factories.Select(factoryDto => new Factory
    {
      Name = factoryDto.Name,
      Address = factoryDto.Address,
      SupplierId = supplier.Id,
      Certificates = factoryDto.Certificates.Select(certDto => new Certificate
      {
        Name = certDto.Name,
        IssueDate = certDto.IssueDate,
        ExpiryDate = certDto.ExpiryDate
      }).ToList()
    }).ToList();

    // 保存更改
    await _context.SaveChangesAsync();

    return Ok(supplier);
  }

  [HttpDelete("{id}")]
  public async Task<IActionResult> Delete(int id)
  {
    var supplier = await _context.Suppliers.FindAsync(id);
    if (supplier == null) return NotFound();

    _context.Suppliers.Remove(supplier);
    await _context.SaveChangesAsync();
    return NoContent();
  }
  [Authorize]
  [HttpGet("{id}")]
  public IActionResult GetById(int id)
  {
    var supplier = _context.Suppliers
        .Include(s => s.Contacts)
        .Include(s => s.Factories)
        .ThenInclude(f => f.Certificates)
        .FirstOrDefault(s => s.Id == id);

    if (supplier == null) return NotFound();

    var dto = new SupplierDto
    {
      Id = supplier.Id,
      Name = supplier.Name,
      Address = supplier.Address,
      ExpiredDate = supplier.ExpiredDate,
      EmailStatus = supplier.EmailStatus.ToString(),
      Contacts = supplier.Contacts.Select(c => new SupplierContactDto
      {
        Name = c.Name,
        Phone = c.Phone,
        Email = c.Email
      }).ToList(),
      Factories = supplier.Factories.Select(f => new FactoryDto
      {

        Name = f.Name,
        Address = f.Address,
        Certificates = f.Certificates.Select(cert => new CertificateDto
        {

          Name = cert.Name,
          IssueDate = cert.IssueDate ?? default(DateTime),
          ExpiryDate = cert.ExpiryDate ?? default(DateTime)
        }).ToList()
      }).ToList()
    };

    return Ok(dto);
  }

  [Authorize]
  [HttpPost("import")]
  public async Task<IActionResult> ImportSupplier(IFormFile file)
  {
    if (file == null || file.Length == 0)
    {
      return BadRequest("No file uploaded");
    }

    var (successCount, errorSupplier) = await _supplierService.ImportAsync(file.OpenReadStream());
    return Ok(new { SupplierCount = successCount, ErrorSupplier = errorSupplier });
  }


 [Authorize]
[HttpGet("expiring")]
public IActionResult GetExpiringSuppliers()
{
    var today = DateTime.Today;
    var nextMonth = today.AddMonths(1);

    var expiringSuppliers = _context.Suppliers
        .Include(s => s.Contacts)
        .Include(s => s.Factories)
        .ThenInclude(f => f.Certificates)
        .Where(s => s.Factories.Any(f => f.Certificates.Any(c => c.ExpiryDate != null && c.ExpiryDate <= nextMonth)))
        .Select(s => new SupplierDto
        {
            Id = s.Id,
            Name = s.Name,
            Address = s.Address,
            EmailStatus = s.EmailStatus.ToFriendlyString(),
            ExpiredDate = s.ExpiredDate,
            Contacts = s.Contacts.Select(c => new SupplierContactDto
            {
                Name = c.Name,
                Phone = c.Phone,
                Email = c.Email
            }).ToList(),
            Factories = s.Factories
                .Where(f => f.Certificates.Any(c => c.ExpiryDate != null && c.ExpiryDate <= nextMonth)) // 只保留有有效 Certificates 的 Factories
                .Select(f => new FactoryDto
                {
                    Name = f.Name,
                    Address = f.Address,
                    Certificates = f.Certificates
                        .Where(cert => cert.ExpiryDate != null && cert.ExpiryDate <= nextMonth) // 只保留一个月内过期的 Certificates
                        .Select(cert => new CertificateDto
                        {
                            Name = cert.Name,
                            IssueDate = cert.IssueDate ?? default(DateTime),
                            ExpiryDate = cert.ExpiryDate ?? default(DateTime)
                        }).ToList()
                }).ToList()
        })
        .ToList();

    return Ok(expiringSuppliers);
}



  [Authorize]
  [HttpPost("sendEmail")]
  public IActionResult SendEmail([FromBody] EmailDto dto)
  {
    if (string.IsNullOrEmpty(dto.To) || string.IsNullOrEmpty(dto.Subject) || string.IsNullOrEmpty(dto.Body))
    {
      return BadRequest("参数不能为空");
    }

    try
    {
      EmailUtils.SendEmailAsync(dto.To, dto.Subject, dto.Body);
      var supplier = _context.Suppliers.Find(dto.SupplierId);
      if (supplier != null)
      {
        supplier.EmailStatus = EmailStatus.Sent;
        _context.SaveChanges();
      }
      return Ok("邮件发送成功");
    }
    catch (Exception ex)
    {
      return StatusCode(500, $"邮件发送失败: {ex.Message}");
    }
  }
}