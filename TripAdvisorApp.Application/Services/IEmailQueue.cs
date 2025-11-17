using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;

namespace TripAdvisorApp.Application.Services
{
    public interface IEmailQueue
    {
        ValueTask EnqueueAsync(EmailMessageDto message);
    }
}
