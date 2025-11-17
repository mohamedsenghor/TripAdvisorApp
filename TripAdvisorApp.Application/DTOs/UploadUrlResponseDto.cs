namespace TripAdvisorApp.Application.DTOs
{
    public class UploadUrlResponseDto
    {
        public string ObjectName { get; set; } = string.Empty;
        public string Url { get; set; } = string.Empty;
        public int ExpiresInSeconds { get; set; }
    }
}
