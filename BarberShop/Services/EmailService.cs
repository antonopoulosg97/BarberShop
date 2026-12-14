using BarberShop.Configuration;
using MailKit;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKit.Net.Smtp;


namespace BarberShop.Services
{
    public class EmailService : IEmailService
    {
        private readonly EmailOptions _emailOptions;
        private readonly ILogger<EmailService> _logger;

        public EmailService(IOptions<EmailOptions> emailOptions, ILogger<EmailService> logger)
        {
            _emailOptions = emailOptions.Value;
            _logger = logger;
        }

        public async Task SendAsync(string toAddress, string toName, string subject, string body)
        {
            try 
            {
                var message = new MimeMessage();
                message.From.Add(new MailboxAddress(_emailOptions.FromName, _emailOptions.FromAddress));
                message.To.Add(new MailboxAddress(toName, toAddress));
                message.Subject = subject;
                message.Body = new TextPart("plain") { Text = body };

                using var client = new SmtpClient();
                await client.ConnectAsync(_emailOptions.Host, _emailOptions.Port, SecureSocketOptions.StartTls);
                await client.AuthenticateAsync(_emailOptions.Username, _emailOptions.Password);
                await client.SendAsync(new SendRequest(message));
                await client.DisconnectAsync(true);
            }
            catch(Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {ToAddress}", toAddress);
            }
        }
    }
}
