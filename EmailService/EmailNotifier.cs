public static class EmailNotifier
{
  /// <summary>
  /// 发送失败通知邮件
  /// </summary>
  /// <param name="to">收件人</param>
  /// <param name="subject">邮件主题</param>
  /// <param name="body">邮件正文</param>
  public static async Task SendEmailAsync(string to, string subject, string body)
  {
    try
    {
      await EmailUtils.SendEmailAsync(to, subject, body);
    }
    catch (Exception ex)
    {
      Console.WriteLine($"Failed to send failure email. Error: {ex.Message}");
    }
  }
}
