using Microsoft.AspNetCore.Identity.UI.Services;
using SendGrid;
using SendGrid.Helpers.Mail;

namespace ProjectDefense.Web.Services;

public class SendGridEmailSender : IEmailSender
{
    private readonly ILogger<SendGridEmailSender> _logger;
    private readonly IConfiguration _configuration;
    
    public SendGridEmailSender(ILogger<SendGridEmailSender> logger, IConfiguration configuration) 
    {
        _logger = logger;
        _configuration = configuration;
    }

    public async Task SendEmailAsync(string email, string subject, string message)
    {
        var apiKey = _configuration["SendGrid:ApiKey"];
        var fromEmail = _configuration["SendGrid:FromEmail"] ?? "no-reply@projectdefense.local";

        if (string.IsNullOrWhiteSpace(apiKey))
        {
            _logger.LogWarning("[DEV EMAIL FALLBACK] Do: {To} | Temat: {Subject} | Treść HTML: {Body}",
                email, subject, message);
            return;
        }
        
        var client = new SendGridClient(apiKey);
        var from = new EmailAddress(fromEmail);
        var to = new EmailAddress(email);
        var msg = MailHelper.CreateSingleEmail(from, to, subject, null, message);
        var response = await client.SendEmailAsync(msg);

        if (response.IsSuccessStatusCode)
        {
            _logger.LogInformation("Message email to {Email} was queued successfully", email);
        }
        else
        {
            _logger.LogError("Failed to send email to {Email}: {Reason}", email, response.StatusCode);
        }
    }
}