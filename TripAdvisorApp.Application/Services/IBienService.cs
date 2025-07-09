using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;

namespace TripAdvisorApp.Application.Services
{
    public interface IBienService
    {
        // Host: Create a new property
        Task<BienDto> CreateBienAsync(CreateBienDto createBienDto, int ownerUserId);

        // Host: Get their own properties
        Task<IEnumerable<BienDto>> GetBiensByOwnerAsync(int ownerUserId);

        // Public/Guest: Get a single property by ID (for viewing details)
        Task<BienDto?> GetBienByIdAsync(int bienId);

        // Public/Guest: Get all properties (might be paginated/filtered in future)
        Task<IEnumerable<BienDto>> GetAllBiensAsync();

        // Host: Update their own property
        Task UpdateBienAsync(UpdateBienDto updateBienDto, int ownerUserId);

        // Host: Delete their own property
        Task DeleteBienAsync(int bienId, int ownerUserId);

        // Host: Add media to a property
        Task<MediumDto> AddMediaToBienAsync(CreateMediumDto createMediumDto, int bienId, int ownerUserId);

        // Host: Remove media from a property
        Task DeleteMediaFromBienAsync(int mediumId, int bienId, int ownerUserId);

        // Public/Guest: Get media for a property
        Task<IEnumerable<MediumDto>> GetMediaForBienAsync(int bienId);
    }
}
