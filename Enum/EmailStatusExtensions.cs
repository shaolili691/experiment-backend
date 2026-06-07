public static class EmailStatusExtensions
{
  public static string ToFriendlyString(this EmailStatus status)
  {
    return status switch
    {
      EmailStatus.NotSent => "Not Sent",
      EmailStatus.Sent => "Sent",
      _ => "Unknown"
    };
  }
}