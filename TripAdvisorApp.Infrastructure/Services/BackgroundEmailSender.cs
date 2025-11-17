using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using System.Threading.Tasks;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class BackgroundEmailSender : BackgroundService
    {
        private readonly EmailQueue _queue; // concrete to access Reader
        private readonly IEmailService _emailService;
        private readonly ILogger<BackgroundEmailSender> _logger;

        public BackgroundEmailSender(IEmailQueue queue, IEmailService emailService, ILogger<BackgroundEmailSender> logger)
        {
            _queue = queue as EmailQueue ?? throw new ArgumentException("Queue must be EmailQueue to access reader", nameof(queue));
            _emailService = emailService;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("BackgroundEmailSender started.");

            var reader = _queue.Reader;

            await foreach (var message in reader.ReadAllAsync(stoppingToken))
            {
                var attempts = 0;
                var success = false;
                while (!success && attempts < (message.RetryCount <= 0 ? 1 : message.RetryCount))
                {
                    attempts++;
                    try
                    {
                        await _emailService.SendEmailAsync(message.To, message.Subject, message.HtmlBody, message.From);
                        success = true;
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, "Failed to send email to {Recipient} on attempt {Attempt}", message.To, attempts);
                        if (attempts < message.RetryCount)
                        {
                            await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, attempts * 5)), stoppingToken);
                        }
                    }
                }

                if (!success)
                {
                    _logger.LogWarning("Giving up sending email to {Recipient} after {Attempts} attempts.", message.To, attempts);
                }
            }

            _logger.LogInformation("BackgroundEmailSender stopping.");
        }
    }
}
