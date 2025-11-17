namespace TripAdvisorApp.Infrastructure.Options
{
    public class SmtpOptions
    {
        public string Host { get; set; } = "localhost";
        public int Port { get; set; } = 25;
        public string? Username { get; set; }
        public string? Password { get; set; }
        public bool UseSsl { get; set; } = false;
        public string From { get; set; } = "noreply@tripadvisorapp.local";
        public int TimeoutMilliseconds { get; set; } = 10000;
    }
}
