public class PlaywrightStatsRun
{
  public int Id { get; set; }
  public string SourceName { get; set; } = string.Empty;
  public string SourcePath { get; set; } = string.Empty;
  public DateTime ImportedAt { get; set; } = DateTime.UtcNow;
  public string StatsJson { get; set; } = string.Empty;
  public string ErrorCodeDetailsJson { get; set; } = string.Empty;
}