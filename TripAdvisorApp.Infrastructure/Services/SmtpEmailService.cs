using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MimeKit;
using MailKit.Net.Smtp;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Infrastructure.Options;
using System.Threading.Tasks;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class SmtpEmailService : IEmailService
    {
        private readonly SmtpOptions _options;
        private readonly ILogger<SmtpEmailService> _logger;

        public SmtpEmailService(IOptions<SmtpOptions> options, ILogger<SmtpEmailService> logger)
        {
            _options = options.Value;
            _logger = logger;
        }

        public async Task SendEmailAsync(string to, string subject, string htmlBody, string? from = null)
        {
            var message = new MimeMessage();
            var fromAddress = string.IsNullOrWhiteSpace(from) ? _options.From : from!;
            message.From.Add(MailboxAddress.Parse(fromAddress));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var bodyBuilder = new BodyBuilder { HtmlBody = htmlBody };
            message.Body = bodyBuilder.ToMessageBody();

            using var smtp = new SmtpClient();
            try
            {
                smtp.Timeout = _options.TimeoutMilliseconds;

                if (_options.UseSsl)
                {
                    await smtp.ConnectAsync(_options.Host, _options.Port, MailKit.Security.SecureSocketOptions.SslOnConnect);
                }
                else
                {
                    await smtp.ConnectAsync(_options.Host, _options.Port, MailKit.Security.SecureSocketOptions.StartTlsWhenAvailable);
                }

                if (!string.IsNullOrWhiteSpace(_options.Username))
                {
                    await smtp.AuthenticateAsync(_options.Username, _options.Password ?? string.Empty);
                }

                await smtp.SendAsync(message);
            }
            catch (System.Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Recipient}", to);
                throw;
            }
            finally
            {
                try { await smtp.DisconnectAsync(true); } catch { }
            }
        }
    }
}
