using System.Threading.Tasks;

namespace TripAdvisorApp.Application.Services
{
    public interface IEmailService
    {
        /// <summary>
        /// Send a simple email message (HTML body supported).
        /// </summary>
        Task SendEmailAsync(string to, string subject, string htmlBody, string? from = null);
    }
}
