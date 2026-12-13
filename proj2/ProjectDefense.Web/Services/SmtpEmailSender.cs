using System.Net.Mail;
using Microsoft.AspNetCore.Identity.UI.Services;

namespace ProjectDefense.Web.Services;

public class SmtpEmailSender : IEmailSender
{
    private readonly ILogger<SmtpEmailSender> _logger;
    private readonly IConfiguration _configuration;
    
    public SmtpEmailSender(ILogger<SmtpEmailSender> logger, IConfiguration configuration)
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string toEmail, string subject, string htmlMessage)
    {
        var host = _configuration["Smtp:Host"] ?? "localhost";
        var port = _configuration.GetValue("Smtp:Port", 1025);
        var fromEmail = _configuration["Smtp:FromEmail"] ?? "no-reply@projectdefense.local";

        using var message = new MailMessage
        {
            From = new MailAddress(fromEmail, "System Rezerwacji Project Defense"),
            Subject = subject,
            Body = htmlMessage,
            IsBodyHtml = true
        };
        message.To.Add(toEmail);

        using var client = new SmtpClient(host, port) { EnableSsl = false };

        try
        {
            await client.SendMailAsync(message);
            _logger.LogInformation("EMail message {Email} was sent through SMTP {Host}:{Port}.", toEmail, host, port);
        }
        catch (SmtpException ex)
        {
            _logger.LogError(ex, "Error sending message: {Email}. HTML: {Body}", toEmail, htmlMessage);
        }
    }
}