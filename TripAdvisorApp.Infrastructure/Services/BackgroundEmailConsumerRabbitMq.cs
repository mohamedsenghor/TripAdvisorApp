using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;
using System.Text;
using System.Text.Json;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Infrastructure.Options;
using Microsoft.Extensions.DependencyInjection;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class BackgroundEmailConsumerRabbitMq : BackgroundService
    {
        private readonly RabbitMqOptions _options;
        private readonly IServiceProvider _serviceProvider;
        private readonly ILogger<BackgroundEmailConsumerRabbitMq> _logger;
        private IConnection? _connection;
        private IModel? _channel;

        public BackgroundEmailConsumerRabbitMq(IOptions<RabbitMqOptions> options, IServiceProvider serviceProvider, ILogger<BackgroundEmailConsumerRabbitMq> logger)
        {
            _options = options.Value;
            _serviceProvider = serviceProvider;
            _logger = logger;
        }

        public override Task StartAsync(CancellationToken cancellationToken)
        {
            var factory = new ConnectionFactory()
            {
                HostName = _options.HostName,
                Port = _options.Port,
                UserName = _options.UserName,
                Password = _options.Password,
                DispatchConsumersAsync = true
            };

            _connection = factory.CreateConnection();
            _channel = _connection.CreateModel();

            _channel.QueueDeclare(queue: _options.QueueName,
                                  durable: _options.Durable,
                                  exclusive: false,
                                  autoDelete: false,
                                  arguments: null);

            return base.StartAsync(cancellationToken);
        }

        protected override Task ExecuteAsync(CancellationToken stoppingToken)
        {
            if (_channel == null) throw new InvalidOperationException("RabbitMQ channel is not initialized.");

            var consumer = new AsyncEventingBasicConsumer(_channel);
            consumer.Received += async (sender, ea) =>
            {
                var body = ea.Body.ToArray();
                try
                {
                    var message = JsonSerializer.Deserialize<EmailMessageDto>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
                    if (message != null)
                    {
                        var attempts = 0;
                        var success = false;
                        var maxAttempts = message.RetryCount <= 0 ? 1 : message.RetryCount;
                        while (!success && attempts < maxAttempts)
                        {
                            attempts++;
                            try
                            {
                                using var scope = _serviceProvider.CreateScope();
                                var emailService = scope.ServiceProvider.GetRequiredService<TripAdvisorApp.Application.Services.IEmailService>();
                                await emailService.SendEmailAsync(message.To, message.Subject, message.HtmlBody, message.From);
                                success = true;
                            }
                            catch (Exception ex)
                            {
                                _logger.LogError(ex, "Failed to send email to {Recipient} attempt {Attempt}", message.To, attempts);
                                if (attempts < maxAttempts) await Task.Delay(TimeSpan.FromSeconds(Math.Min(30, attempts * 5)), stoppingToken);
                            }
                        }

                        if (!success)
                        {
                            _logger.LogWarning("Giving up sending email to {Recipient} after {Attempts} attempts.", message.To, attempts);
                        }
                    }

                    _channel.BasicAck(ea.DeliveryTag, multiple: false);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error processing email message. Nacking message");
                    try { _channel.BasicNack(ea.DeliveryTag, multiple: false, requeue: false); } catch { }
                }
            };

            _channel.BasicConsume(queue: _options.QueueName, autoAck: false, consumer: consumer);

            return Task.CompletedTask;
        }

        public override Task StopAsync(CancellationToken cancellationToken)
        {
            try { _channel?.Close(); } catch { }
            try { _connection?.Close(); } catch { }
            return base.StopAsync(cancellationToken);
        }
    }
}
