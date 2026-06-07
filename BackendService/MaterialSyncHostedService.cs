using System.Threading.Channels;

public class MaterialSyncHostedService : BackgroundService
{
  private readonly IServiceProvider _services;
  private readonly ILogger<MaterialSyncHostedService> _logger;

  private readonly Channel<bool> _triggerChannel = Channel.CreateUnbounded<bool>();

  public MaterialSyncHostedService(IServiceProvider services, ILogger<MaterialSyncHostedService> logger)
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
      var syncService = scope.ServiceProvider.GetRequiredService<MaterialSyncService>();

      try
      {
        await syncService.SyncMaterialsAsync();
        _logger.LogInformation("Materials sync finished at {time}", DateTime.Now);
        //发送邮件通知
        var to = "qiang.li@bodcodairy.com";
        var subject = $"Refresh materials from SAP successfully";
        var body = $"SAP materials have been refreshed successfully at {DateTime.Now}.";

        await EmailNotifier.SendEmailAsync(to, subject, body);
      }
      catch (Exception ex)
      {
        _logger.LogError(ex, "Materials sync failed at {time}", DateTime.Now);
        var to = "qiang.li@bodcodairy.com";
        var subject = $"Refresh material from SAP failed";
        var body = $"SAP material refresh failed at {DateTime.Now}. Error: {ex.Message}";
        await EmailNotifier.SendEmailAsync(to, subject, body);
      }
    }
  }
}
