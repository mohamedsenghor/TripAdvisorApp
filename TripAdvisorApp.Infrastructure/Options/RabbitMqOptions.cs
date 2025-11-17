namespace TripAdvisorApp.Infrastructure.Options
{
    public class RabbitMqOptions
    {
        public string HostName { get; set; } = "localhost";
        public int Port { get; set; } = 5672;
        public string UserName { get; set; } = "guest";
        public string Password { get; set; } = "guest";
        public string QueueName { get; set; } = "tripadvisor-emails";
        public string ExchangeName { get; set; } = ""; // default exchange
        public bool Durable { get; set; } = true;
    }
}
