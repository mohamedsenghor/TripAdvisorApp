using System;
using System.IO;
using System.Threading;
using System.Threading.Tasks;

namespace TripAdvisorApp.Application.Services
{
    public interface IStorageService
    {
        Task<string> UploadAsync(Stream data, string contentType, string? objectName = null, CancellationToken cancellationToken = default);
        Task<Uri> GetPresignedUrlAsync(string objectName, TimeSpan expires);
        Task<Uri> GetPresignedPutUrlAsync(string objectName, TimeSpan expires, string? contentType = null);
        Task DeleteAsync(string objectName, CancellationToken cancellationToken = default);
    }
}
