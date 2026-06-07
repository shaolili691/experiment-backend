using System.Net;
using System.Net.Mail;

public static class EmailUtils
{
  /// <summary>
  /// 异步发送邮件
  /// </summary>
  /// <param name="to">收件人邮箱</param>
  /// <param name="subject">邮件主题</param>
  /// <param name="body">邮件正文（支持 HTML）</param>
  /// <param name="fromEmail">发件人邮箱，默认 QQ 邮箱</param>
  /// <param name="smtpHost">SMTP 服务器地址，默认 QQ SMTP</param>
  /// <param name="smtpPort">端口号，默认 587</param>
  /// <param name="smtpUser">SMTP 用户名，默认 QQ 邮箱</param>
  /// <param name="smtpPass">SMTP 密码/授权码，默认 QQ 授权码</param>
  public static async Task SendEmailAsync(
      string to,
      string subject,
      string body,
      string fromEmail = "823542337@qq.com",
      string smtpHost = "smtp.qq.com",
      int smtpPort = 587,
      string smtpUser = "823542337@qq.com",
      string smtpPass = "tiqmfhsquujhbbgf"
  )
  {
    try
    {
      var message = new MailMessage();
      message.From = new MailAddress(fromEmail);
      foreach (var addr in to.Split(';', StringSplitOptions.RemoveEmptyEntries))
      {
        message.To.Add(addr.Trim());
      }
      message.Subject = subject;
      message.Body = body;
      message.IsBodyHtml = true;
      message.SubjectEncoding = System.Text.Encoding.UTF8;
      message.BodyEncoding = System.Text.Encoding.UTF8;

      using (var client = new SmtpClient(smtpHost, smtpPort))
      {
        client.Credentials = new NetworkCredential(smtpUser, smtpPass);
        client.EnableSsl = true;

        // 异步发送
        await client.SendMailAsync(message);
      }

      Console.WriteLine("邮件发送成功！");
    }
    catch (Exception ex)
    {
      Console.WriteLine("发送失败：" + ex.Message);
      throw; // 上层可捕获异常
    }
  }
}