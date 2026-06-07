using System.Threading.Channels;

public class InventorySyncHostedService : BackgroundService
{
  private readonly IServiceProvider _services;
  private readonly ILogger<InventorySyncHostedService> _logger;

  private readonly Channel<bool> _triggerChannel = Channel.CreateUnbounded<bool>();

  public InventorySyncHostedService(IServiceProvider services, ILogger<InventorySyncHostedService> logger)
  {
    _services = services;
    _logger = logger;
  }

  public async Task TriggerRunAsync()
  {
    await _triggerChannel.Writer.WriteAsync(true);
  }

  protected override async Task ExecuteAsync(CancellationToken stoppingToken)
  {
    await foreach (var _ in _triggerChannel.Reader.ReadAllAsync(stoppingToken))
    {
      using var scope = _services.CreateScope();
      var syncService = scope.ServiceProvider.GetRequiredService<InventorySyncService>();

      try
      {
        await syncService.SyncInventoryAsync();
        _logger.LogInformation("Inventory sync finished at {time}", DateTime.Now);
        //发送邮件通知
        var to = "qiang.li@bodcodairy.com";
        var subject = $"Refresh inventory from SAP successfully";
        var body = $"SAP inventory have been refreshed successfully at {DateTime.Now}.";

        await EmailNotifier.SendEmailAsync(to, subject, body);
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Inventory sync failed at {time}", DateTime.Now);
        var to = "qiang.li@bodcodairy.com";
        var subject = $"Refresh inventory from SAP failed";
        var body = $"SAP inventory refresh failed at {DateTime.Now}. Error: {ex.Message}";
        await EmailNotifier.SendEmailAsync(to, subject, body);
      }
    }
  }
}
