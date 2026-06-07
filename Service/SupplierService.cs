using System.Text;
using Microsoft.EntityFrameworkCore;

public class SupplierService
{
  private readonly AppDbContext _context;

  public SupplierService(AppDbContext context)
  {
    _context = context;
  }

  public async Task<(int SuccessCount, List<object> ErrorSuppliers)> ImportAsync(Stream fileStream)
  {
    using var reader = new StreamReader(fileStream, Encoding.UTF8);
    bool isFirstLine = true;
    var errorSuppliers = new List<object>();
    int successCount = 0;

    var suppliersDict = new Dictionary<string, Supplier>(); // key: Supplier Name

    while (!reader.EndOfStream)
    {
      var line = await reader.ReadLineAsync();
      if (isFirstLine)
      {
        isFirstLine = false;
        continue; // 跳过表头
      }

      var values = line.Split(',');

      if (values.Length < 16)
      {
        errorSuppliers.Add(new { Line = line, Error = "字段数不足" });
        continue;
      }

      var name = values[0].Trim();
      var contactName1 = values[1].Trim();
      var contactPhone1 = values[2].Trim();
      var contactEmail1 = values[3].Trim();
      var contactName2 = values[4].Trim();
      var contactPhone2 = values[5].Trim();
      var contactEmail2 = values[6].Trim();
      var contactName3 = values[7].Trim();
      var contactPhone3 = values[8].Trim();
      var contactEmail3 = values[9].Trim();
      var address = values[10].Trim();

      var factoryName = values[11].Trim();
      var factoryAddress = values[12].Trim();
      var certName = values[13].Trim();
      DateTime? certIssueDate = null;
      DateTime? certExpiryDate = null;
      if (DateTime.TryParse(values[14].Trim(), out var dt1))
        certIssueDate = dt1;
      if (DateTime.TryParse(values[15].Trim(), out var dt2))
        certExpiryDate = dt2;

      if (string.IsNullOrWhiteSpace(name))
      {
        errorSuppliers.Add(new { Line = line, Error = "供应商名称为空" });
        continue;
      }

      try
      {
        // 先查字典，避免重复创建 Supplier
        if (!suppliersDict.TryGetValue(name, out var supplier))
        {
          // 查询数据库是否已有 Supplier
          supplier = await _context.Suppliers
              .Include(s => s.Contacts)
              .Include(s => s.Factories)
              .ThenInclude(f => f.Certificates)
              .FirstOrDefaultAsync(s => s.Name == name);

          if (supplier == null)
          {
            supplier = new Supplier
            {
              Name = name,
              Address = address,
              Contacts = new List<SupplierContact>(),
              Factories = new List<Factory>()
            };
            _context.Suppliers.Add(supplier);
          }

          suppliersDict[name] = supplier;
        }

        // 添加 Contacts（去重）
        var contactsToAdd = new[]
        {
                new SupplierContact { Name = contactName1, Phone = contactPhone1, Email = contactEmail1 },
                new SupplierContact { Name = contactName2, Phone = contactPhone2, Email = contactEmail2 },
                new SupplierContact { Name = contactName3, Phone = contactPhone3, Email = contactEmail3 }
            };

        foreach (var c in contactsToAdd)
        {
          if (!string.IsNullOrWhiteSpace(c.Name) &&
              !supplier.Contacts.Any(x => x.Name == c.Name && x.Phone == c.Phone && x.Email == c.Email))
          {
            supplier.Contacts.Add(c);
          }
        }

        // 添加 Factory（去重）
        var factory = supplier.Factories.FirstOrDefault(f => f.Name == factoryName);
        if (factory == null)
        {
          factory = new Factory
          {
            Name = factoryName,
            Address = factoryAddress,
            Certificates = new List<Certificate>()
          };
          supplier.Factories.Add(factory);
        }

        // 添加 Certificate（去重）
        if (!string.IsNullOrWhiteSpace(certName) &&
            !factory.Certificates.Any(c => c.Name == certName && c.IssueDate == certIssueDate && c.ExpiryDate == certExpiryDate))
        {
          factory.Certificates.Add(new Certificate
          {
            Name = certName,
            IssueDate = certIssueDate ?? default,
            ExpiryDate = certExpiryDate ?? default
          });
        }

        successCount++;
      }
      catch (Exception ex)
      {
        errorSuppliers.Add(new { Line = line, Error = ex.Message });
      }
    }

    await _context.SaveChangesAsync();
    return (successCount, errorSuppliers);
  }

}