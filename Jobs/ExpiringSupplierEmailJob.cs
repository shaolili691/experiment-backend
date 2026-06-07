using Quartz;
using Microsoft.EntityFrameworkCore;

public class ExpiringSupplierEmailJob : IJob
{
  private readonly AppDbContext _context;

  public ExpiringSupplierEmailJob(AppDbContext context)
  {
    _context = context;
  }

  public async Task Execute(IJobExecutionContext context)
  {
    var today = DateTime.Today;
    var nextMonth = today.AddMonths(1);

    var suppliers = _context.Suppliers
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

    if (suppliers.Count > 0)
    {
      var names = string.Join("、", suppliers.Select(s => s.Name));
      var to = "qiang.li@bodcodairy.com";
      var subject = $"有供应商证书即将到期提醒";
      var body = $"以下供应商证书即将到期：{names}。请及时处理。";

      try
      {
        await EmailUtils.SendEmailAsync(to, subject, body);
      }
      catch
      {
        // 可记录日志
      }
    }
  }
}