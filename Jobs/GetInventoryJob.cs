using Quartz;
using Microsoft.EntityFrameworkCore;
using SAPClient.Client;
using NPOI.SS.Formula.Functions;
public class GetInventoryJob : IJob
{
  private readonly AppDbContext _context;

  public GetInventoryJob(AppDbContext context)
  {
    _context = context;
  }

  public async Task Execute(IJobExecutionContext context)
  {
    try
    {
      // 调用服务方法同步数据
      var inventorySyncService = new InventorySyncService(_context);
      await inventorySyncService.SyncInventoryAsync();
      //发送邮件通知
      var to = "qiang.li@bodcodairy.com";
      var subject = $"refresh inventory from SAP successfully";
      var body = $"SAP inventory have been refreshed successfully at {DateTime.Now}.";

      try
      {
        await EmailUtils.SendEmailAsync(to, subject, body);
      }
      catch
      {
        // 可记录日志
        Console.WriteLine("Send email failed.");
      }
      Console.WriteLine("Get inventory job executed successfully.");
      return;
    }
    catch (Exception ex)
    {
      Console.WriteLine("Get inventory job failed: " + ex.Message);
      // 发送失败邮件通知
      var to = "qiang.li@bodcodairy.com";
      var subject = $"refresh inventory from SAP failed";
      var body = $"SAP inventory have been refreshed failed at {DateTime.Now}.";

      try
      {
        await EmailUtils.SendEmailAsync(to, subject, body);
      }
      catch
      {
        // 可记录日志
        Console.WriteLine("Send email failed.");
      }
      return;
    }
  }
}