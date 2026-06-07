using Microsoft.Extensions.Configuration;

public static class SapConfig
{
  private static readonly IConfigurationRoot Configuration;

  static SapConfig()
  {
    Configuration = new ConfigurationBuilder()
        .SetBasePath(Directory.GetCurrentDirectory()) // 当前运行目录
        .AddJsonFile("appsettings.json", optional: true, reloadOnChange: true)
        .AddJsonFile($"appsettings.{Environment.GetEnvironmentVariable("ASPNETCORE_ENVIRONMENT") ?? "Production"}.json", optional: true)
        .Build();
  }

  public static string Username => Configuration["SapConfig:Username"] ?? "";
  public static string Password => Configuration["SapConfig:Password"] ?? "";
  public static int TimeoutMinutes => int.TryParse(Configuration["SapConfig:TimeoutMinutes"], out var timeout) ? timeout : 5;
  public static string MaterialServiceUrl => Configuration["SapConfig:MaterialServiceUrl"] ?? "";
  public static string BOMServiceUrl => Configuration["SapConfig:BOMServiceUrl"] ?? "";
  public static string InventoryServiceUrl => Configuration["SapConfig:InventoryServiceUrl"] ?? "";
  public static string JwtKey => Configuration["SapConfig:JwtKey"] ?? "nX9J5k2Q7vR1tZ8eW4yC6mB0pL3sA5fH9dG2rU7xN0vT8qY4jE6cK1wS3zP2m"; // 默认值
}
