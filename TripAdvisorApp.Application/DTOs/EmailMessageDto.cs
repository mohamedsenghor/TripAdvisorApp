namespace TripAdvisorApp.Application.DTOs
{
    public class EmailMessageDto
    {
        public string To { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string HtmlBody { get; set; } = string.Empty;
        public string? From { get; set; }
        public int RetryCount { get; set; } = 3;
    }
}
