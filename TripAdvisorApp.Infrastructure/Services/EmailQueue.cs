using System.Threading.Channels;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;

namespace TripAdvisorApp.Infrastructure.Services
{
    public class EmailQueue : IEmailQueue
    {
        private readonly Channel<EmailMessageDto> _channel;

        public EmailQueue()
        {
            // Bounded channel to avoid OOM in case of burst; adjust capacity as needed
            var options = new BoundedChannelOptions(1000)
            {
                FullMode = BoundedChannelFullMode.Wait
            };
            _channel = Channel.CreateBounded<EmailMessageDto>(options);
        }

        public ValueTask EnqueueAsync(EmailMessageDto message)
        {
            if (message == null) throw new ArgumentNullException(nameof(message));
            return _channel.Writer.WriteAsync(message);
        }

        // Internal reader for the hosted service
        internal ChannelReader<EmailMessageDto> Reader => _channel.Reader;
    }
}
