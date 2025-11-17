using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;

namespace TripAdvisorApp.Application.Services
{
    public interface IMediumService
    {
        // Public/Guest: Get media for a specific property (read-only access)
        Task<IEnumerable<MediumDto>> GetMediaForBienAsync(int bienId);

        // Generates a presigned PUT URL for direct client upload and returns objectName + URL
        Task<UploadUrlResponseDto> GeneratePresignedUploadUrlAsync(CreateUploadRequestDto request, int hostUserId);

        // Host: Add media to a property (can also be part of BienService, but here for dedicated media management)
        Task<MediumDto> AddMediumAsync(CreateMediumDto createMediumDto, int hostUserId);

        // Host: Delete media (requires ownership check)
        Task DeleteMediumAsync(int mediumId, int hostUserId);
    }
}
