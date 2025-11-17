using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using System.Text;
using System.Text.Json;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Infrastructure.Options;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class RabbitMqEmailQueue : IEmailQueue, IDisposable
    {
        private readonly IConnection _connection;
        private readonly IModel _channel;
        private readonly RabbitMqOptions _options;
        private readonly ILogger<RabbitMqEmailQueue> _logger;

        public RabbitMqEmailQueue(IOptions<RabbitMqOptions> options, ILogger<RabbitMqEmailQueue> logger)
        {
            _options = options.Value;
            _logger = logger;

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

            // Declare durable queue
            _channel.QueueDeclare(queue: _options.QueueName,
                                  durable: _options.Durable,
                                  exclusive: false,
                                  autoDelete: false,
                                  arguments: null);
        }

        public ValueTask EnqueueAsync(EmailMessageDto message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));

            try
            {
                var body = JsonSerializer.SerializeToUtf8Bytes(message);
                var props = _channel.CreateBasicProperties();
                props.DeliveryMode = 2; // persistent

                _channel.BasicPublish(exchange: _options.ExchangeName ?? string.Empty,
                                      routingKey: _options.QueueName,
                                      basicProperties: props,
                                      body: body);

                return ValueTask.CompletedTask;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to enqueue email message");
                throw;
            }
        }

        public void Dispose()
        {
            try { _channel?.Close(); } catch { }
            try { _connection?.Close(); } catch { }
            _channel?.Dispose();
            _connection?.Dispose();
        }
    }
}
