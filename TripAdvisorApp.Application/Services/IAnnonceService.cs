using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;

namespace TripAdvisorApp.Application.Services
{
    public interface IAnnonceService
    {
        // Host: Create a new listing for their property
        Task<AnnonceDto> CreateAnnonceAsync(CreateAnnonceDto createAnnonceDto, int hostUserId);

        // Host: Get their own listings
        Task<IEnumerable<AnnonceDto>> GetAnnoncesByHostAsync(int hostUserId);

        // Public/Guest: Get a single listing by ID
        Task<AnnonceDto?> GetAnnonceByIdAsync(int annonceId);

        // Public/Guest: Search/Filter available listings
        Task<IEnumerable<AnnonceDto>> SearchAnnoncesAsync(
            DateTime? checkInDate = null,
            DateTime? checkOutDate = null,
            string? region = null,
            string? pays = null,
            int? nbreGuests = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            Domain.Enums.BienType? bienType = null
        );

        // Host: Update their own listing
        Task UpdateAnnonceAsync(UpdateAnnonceDto updateAnnonceDto, int hostUserId);

        // Host: Cancel their own listing
        Task CancelAnnonceAsync(int annonceId, int hostUserId);
    }
}
