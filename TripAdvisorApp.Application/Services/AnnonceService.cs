using AutoMapper;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Domain.Entities;
using TripAdvisorApp.Domain.Enums;
using TripAdvisorApp.Domain.Interfaces;

namespace TripAdvisorApp.Application.Services
{
    public class AnnonceService : IAnnonceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public AnnonceService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<AnnonceDto> CreateAnnonceAsync(CreateAnnonceDto createAnnonceDto, int hostUserId)
        {
            // 1. Validate input
            if (createAnnonceDto.DateDebutAnnonce >= createAnnonceDto.DateFinAnnonce)
            {
                throw new ArgumentException("Annonce end date must be after start date.");
            }
            if (createAnnonceDto.DateDebutAnnonce < DateTime.Today.ToUniversalTime()) // Ensure start date is not in the past
            {
                throw new ArgumentException("Annonce start date cannot be in the past.");
            }

            // 2. Verify Bien ownership
            var bien = await _unitOfWork.Biens.GetByIdAsync(createAnnonceDto.IdBien);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {createAnnonceDto.IdBien} not found.");
            }
            if (bien.IdOwnerUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to create a listing for this property. You must be the owner.");
            }

            // 3. Check for overlapping annonces for the same Bien
            var existingAnnoncesForBien = await _unitOfWork.Annonces.GetAnnoncesByBienIdAsync(createAnnonceDto.IdBien);
            bool hasOverlap = existingAnnoncesForBien.Any(a =>
                (createAnnonceDto.DateDebutAnnonce < a.DateFinAnnonce && createAnnonceDto.DateFinAnnonce > a.DateDebutAnnonce) &&
                (a.AnnonceStatut == AnnonceStatut.Active || a.AnnonceStatut == AnnonceStatut.Draft) // Consider only active/draft for overlap
            );

            if (hasOverlap)
            {
                throw new InvalidOperationException("An overlapping active or draft listing already exists for this property during the specified dates.");
            }

            // 4. Map DTO to Entity and set system-controlled properties
            var annonce = _mapper.Map<Annonce>(createAnnonceDto);
            annonce.IdHostUser = hostUserId; // Set host from authenticated user
            annonce.CreationDate = DateTime.UtcNow;
            annonce.AnnonceStatut = AnnonceStatut.Active; // Default to active upon creation

            // 5. Add annonce to repository and complete unit of work
            await _unitOfWork.Annonces.AddAsync(annonce);
            await _unitOfWork.CompleteAsync();

            // 6. Map the created entity back to DTO for response
            return _mapper.Map<AnnonceDto>(annonce);
        }

        public async Task<IEnumerable<AnnonceDto>> GetAnnoncesByHostAsync(int hostUserId)
        {
            var annonces = await _unitOfWork.Annonces.GetAnnoncesByHostIdAsync(hostUserId);
            return _mapper.Map<IEnumerable<AnnonceDto>>(annonces);
        }

        public async Task<AnnonceDto?> GetAnnonceByIdAsync(int annonceId)
        {
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(annonceId);
            return annonce == null ? null : _mapper.Map<AnnonceDto>(annonce);
        }

        public async Task<IEnumerable<AnnonceDto>> SearchAnnoncesAsync(
            DateTime? checkInDate = null,
            DateTime? checkOutDate = null,
            string? region = null,
            string? pays = null,
            int? nbreGuests = null,
            decimal? minPrice = null,
            decimal? maxPrice = null,
            BienType? bienType = null)
        {
            // This is a complex search, so we'll query the Bien repository and filter.
            // In a real-world scenario, you might have a dedicated search repository/service
            // that leverages full-text search or specialized indexing.

            var query = _unitOfWork.Annonces.GetAllAsync().Result.AsQueryable(); // Get all and then filter in memory for simplicity
                                                                                 // For large datasets, this should be done at the database level using IQueryable and LINQ to Entities
                                                                                 // _unitOfWork.Annonces.Query() method returning IQueryable<Annonce> would be ideal here.

            // Filter by dates (check if listing is available for the requested period)
            if (checkInDate.HasValue)
            {
                query = query.Where(a => a.DateDebutAnnonce <= checkInDate.Value);
            }
            if (checkOutDate.HasValue)
            {
                query = query.Where(a => a.DateFinAnnonce >= checkOutDate.Value);
            }

            // Filter by active status
            query = query.Where(a => a.AnnonceStatut == AnnonceStatut.Active);

            // Include Bien details for filtering by Bien properties
            // This requires eager loading in the repository or a separate query.
            // For now, let's assume we can filter on Bien properties after loading.
            // A more efficient approach would be to include Bien in the initial query:
            // var annoncesWithBien = await _unitOfWork.Annonces.Query().Include(a => a.Bien).ToListAsync();

            // If we fetch all annonces and then filter, we need to ensure Bien is loaded or fetch it.
            // For demonstration, let's assume Bien is loaded or we fetch it within the loop.
            // A better way for performance is to modify IAnnonceRepository to have a Search method
            // that returns IQueryable<Annonce> and allows Includes.

            var filteredAnnonces = new List<Annonce>();
            foreach (var annonce in query.ToList()) // ToList() here executes the query up to this point
            {
                var bien = await _unitOfWork.Biens.GetByIdAsync(annonce.IdBien); // This is N+1 problem, avoid in real app
                if (bien == null) continue;

                bool matches = true;

                if (!string.IsNullOrWhiteSpace(region) && bien.Region?.ToLower() != region.ToLower()) matches = false;
                if (!string.IsNullOrWhiteSpace(pays) && bien.Pays?.ToLower() != pays.ToLower()) matches = false;
                if (nbreGuests.HasValue && bien.MaxGuests < nbreGuests.Value) matches = false;
                if (bienType.HasValue && bien.TypeBien != bienType.Value) matches = false;

                // Price filtering applies to Annonce directly
                if (minPrice.HasValue && annonce.DailyPrice < minPrice.Value) matches = false;
                if (maxPrice.HasValue && annonce.DailyPrice > maxPrice.Value) matches = false;

                if (matches)
                {
                    // Map the Annonce and its Bien to AnnonceDto
                    var annonceDto = _mapper.Map<AnnonceDto>(annonce);
                    annonceDto.Bien = _mapper.Map<BienDto>(bien); // Manually map Bien for now
                    filteredAnnonces.Add(_mapper.Map<Annonce>(annonceDto)); // Add back as entity to continue filtering if needed
                }
            }

            return _mapper.Map<IEnumerable<AnnonceDto>>(filteredAnnonces);
        }


        public async Task UpdateAnnonceAsync(UpdateAnnonceDto updateAnnonceDto, int hostUserId)
        {
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(updateAnnonceDto.IdAnnonce);
            if (annonce == null)
            {
                throw new KeyNotFoundException($"Listing with ID {updateAnnonceDto.IdAnnonce} not found.");
            }

            // Ensure the authenticated user is the host of the listing
            if (annonce.IdHostUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to update this listing.");
            }

            // Ensure the property still belongs to the host (if IdBien is changed, which it shouldn't be)
            var bien = await _unitOfWork.Biens.GetByIdAsync(annonce.IdBien);
            if (bien == null || bien.IdOwnerUser != hostUserId)
            {
                throw new InvalidOperationException("Associated property not found or does not belong to you.");
            }

            // Check for date validity
            if (updateAnnonceDto.DateDebutAnnonce >= updateAnnonceDto.DateFinAnnonce)
            {
                throw new ArgumentException("Annonce end date must be after start date.");
            }
            if (updateAnnonceDto.DateDebutAnnonce < DateTime.Today.ToUniversalTime() && annonce.AnnonceStatut != AnnonceStatut.Expired)
            {
                // Allow past dates only if the listing is already expired
                throw new ArgumentException("Annonce start date cannot be in the past for active listings.");
            }

            // Check for overlapping annonces (excluding the current annonce being updated)
            var existingAnnoncesForBien = await _unitOfWork.Annonces.GetAnnoncesByBienIdAsync(annonce.IdBien);
            bool hasOverlap = existingAnnoncesForBien.Any(a =>
                a.IdAnnonce != annonce.IdAnnonce && // Exclude the current annonce
                (updateAnnonceDto.DateDebutAnnonce < a.DateFinAnnonce && updateAnnonceDto.DateFinAnnonce > a.DateDebutAnnonce) &&
                (a.AnnonceStatut == AnnonceStatut.Active || a.AnnonceStatut == AnnonceStatut.Draft)
            );

            if (hasOverlap)
            {
                throw new InvalidOperationException("An overlapping active or draft listing already exists for this property during the specified dates.");
            }

            _mapper.Map(updateAnnonceDto, annonce);

            await _unitOfWork.Annonces.UpdateAsync(annonce);
            await _unitOfWork.CompleteAsync();
        }

        public async Task CancelAnnonceAsync(int annonceId, int hostUserId)
        {
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(annonceId);
            if (annonce == null)
            {
                throw new KeyNotFoundException($"Listing with ID {annonceId} not found.");
            }

            // Ensure the authenticated user is the host of the listing
            if (annonce.IdHostUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this listing.");
            }

            // Prevent cancellation if there are confirmed/pending reservations (business rule)
            var reservations = await _unitOfWork.Reservations.GetReservationsByAnnonceIdAsync(annonceId);
            if (reservations.Any(r => r.StatutReservation == ReservationStatut.Confirmed || r.StatutReservation == ReservationStatut.Pending))
            {
                throw new InvalidOperationException("Cannot cancel listing with active or pending reservations.");
            }

            annonce.AnnonceStatut = AnnonceStatut.Canceled;
            await _unitOfWork.Annonces.UpdateAsync(annonce);
            await _unitOfWork.CompleteAsync();
        }
    }
}
