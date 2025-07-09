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
    public class BienService : IBienService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IMediumService _mediumService; // Inject MediumService for media operations

        public BienService(IUnitOfWork unitOfWork, IMapper mapper, IMediumService mediumService)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _mediumService = mediumService;
        }

        public async Task<BienDto> CreateBienAsync(CreateBienDto createBienDto, int ownerUserId)
        {
            // 1. Validate input (basic checks)
            if (ownerUserId <= 0)
            {
                throw new ArgumentException("Owner User ID is invalid.");
            }

            // 2. Map DTO to Entity and set system-controlled properties
            var bien = _mapper.Map<Bien>(createBienDto);
            bien.IdOwnerUser = ownerUserId; // Set owner from authenticated user

            // 3. Add bien to repository and complete unit of work
            await _unitOfWork.Biens.AddAsync(bien);
            await _unitOfWork.CompleteAsync();

            // 4. Map the created entity back to DTO for response
            return _mapper.Map<BienDto>(bien);
        }

        public async Task<IEnumerable<BienDto>> GetBiensByOwnerAsync(int ownerUserId)
        {
            var biens = await _unitOfWork.Biens.GetBiensByOwnerAsync(ownerUserId);
            return _mapper.Map<IEnumerable<BienDto>>(biens);
        }

        public async Task<BienDto?> GetBienByIdAsync(int bienId)
        {
            // Include related media for detailed view
            var bien = await _unitOfWork.Biens.GetByIdAsync(bienId);
            if (bien == null) return null;

            // Manually load media if not eager loaded by default in repository (better to eager load in repo if always needed)
            // For now, we rely on the navigation property if it's loaded by EF Core, or fetch separately if needed.
            // If you need to include Media with the Bien, your BienRepository.GetByIdAsync would need to use .Include(b => b.Media)
            // For simplicity in this generic GetById, we'll map what's available.
            // A dedicated "GetBienDetailsAsync" might be better for eager loading.

            return _mapper.Map<BienDto>(bien);
        }

        public async Task<IEnumerable<BienDto>> GetAllBiensAsync()
        {
            var biens = await _unitOfWork.Biens.GetAllAsync();
            return _mapper.Map<IEnumerable<BienDto>>(biens);
        }

        public async Task UpdateBienAsync(UpdateBienDto updateBienDto, int ownerUserId)
        {
            var bien = await _unitOfWork.Biens.GetByIdAsync(updateBienDto.IdBien);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {updateBienDto.IdBien} not found.");
            }

            // Ensure the authenticated user is the owner of the property
            if (bien.IdOwnerUser != ownerUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to update this property.");
            }

            // Map DTO to entity. AutoMapper will handle most properties.
            _mapper.Map(updateBienDto, bien);

            await _unitOfWork.Biens.UpdateAsync(bien);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteBienAsync(int bienId, int ownerUserId)
        {
            var bien = await _unitOfWork.Biens.GetByIdAsync(bienId);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {bienId} not found.");
            }

            // Ensure the authenticated user is the owner of the property
            if (bien.IdOwnerUser != ownerUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to delete this property.");
            }

            // Check for active annonces or reservations (business rule)
            // This would require fetching related Annonces and checking their status/dates.
            // For simplicity, we'll allow cascade delete via EF Core configuration,
            // but in a real app, you might prevent deletion if there are active bookings.
            var activeAnnonces = await _unitOfWork.Annonces.GetAnnoncesByBienIdAsync(bienId);
            if (activeAnnonces.Any(a => a.AnnonceStatut == AnnonceStatut.Active))
            {
                // You might want to check for reservations on these annonces too
                throw new InvalidOperationException("Cannot delete property with active listings. Please cancel all listings first.");
            }


            await _unitOfWork.Biens.DeleteAsync(bienId);
            await _unitOfWork.CompleteAsync();
        }

        public async Task<MediumDto> AddMediaToBienAsync(CreateMediumDto createMediumDto, int bienId, int ownerUserId)
        {
            // Ensure the Bien exists and belongs to the owner
            var bien = await _unitOfWork.Biens.GetByIdAsync(bienId);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {bienId} not found.");
            }
            if (bien.IdOwnerUser != ownerUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to add media to this property.");
            }
            if (createMediumDto.IdBien != bienId)
            {
                throw new ArgumentException("Media's Bien ID must match the Bien ID in the route.");
            }

            return await _mediumService.AddMediumAsync(createMediumDto, ownerUserId);
        }

        public async Task DeleteMediaFromBienAsync(int mediumId, int bienId, int ownerUserId)
        {
            // Ensure the Bien exists and belongs to the owner
            var bien = await _unitOfWork.Biens.GetByIdAsync(bienId);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {bienId} not found.");
            }
            if (bien.IdOwnerUser != ownerUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to delete media from this property.");
            }

            // Delegate to MediumService, which will perform its own ownership check on the medium itself
            await _mediumService.DeleteMediumAsync(mediumId, ownerUserId);
        }

        public async Task<IEnumerable<MediumDto>> GetMediaForBienAsync(int bienId)
        {
            return await _mediumService.GetMediaForBienAsync(bienId);
        }
    }
}
