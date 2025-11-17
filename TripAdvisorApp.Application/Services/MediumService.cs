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
    public class MediumService : IMediumService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IStorageService _storage;

        public MediumService(IUnitOfWork unitOfWork, IMapper mapper, IStorageService storage)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _storage = storage;
        }

        public async Task<IEnumerable<MediumDto>> GetMediaForBienAsync(int bienId)
        {
            var media = await _unitOfWork.Media.GetMediaByBienIdAsync(bienId);
            return _mapper.Map<IEnumerable<MediumDto>>(media);
        }

        public async Task<MediumDto> AddMediumAsync(CreateMediumDto createMediumDto, int hostUserId)
        {
            // 1. Validate input
            if (createMediumDto.IdBien <= 0)
            {
                throw new ArgumentException("Property ID is required.");
            }

            // 2. Verify Bien ownership
            var bien = await _unitOfWork.Biens.GetByIdAsync(createMediumDto.IdBien);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {createMediumDto.IdBien} not found.");
            }
            if (bien.IdOwnerUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to add media to this property. You must be the owner.");
            }

            // 3. Map DTO to Entity and set system-controlled properties
            var medium = _mapper.Map<Medium>(createMediumDto);
            medium.UploadDate = DateTime.UtcNow;
            medium.Statut = MediumStatut.Active; // Default to active upon upload

            // 4. Add medium to repository and complete unit of work
            await _unitOfWork.Media.AddAsync(medium);
            await _unitOfWork.CompleteAsync();

            // 5. Map the created entity back to DTO for response
            return _mapper.Map<MediumDto>(medium);
        }

        public async Task<UploadUrlResponseDto> GeneratePresignedUploadUrlAsync(CreateUploadRequestDto request, int hostUserId)
        {
            // Validate Bien ownership
            var bien = await _unitOfWork.Biens.GetByIdAsync(request.IdBien);
            if (bien == null)
            {
                throw new KeyNotFoundException($"Property with ID {request.IdBien} not found.");
            }
            if (bien.IdOwnerUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to upload media for this property.");
            }

            // Generate objectName including extension
            var ext = request.Extension?.TrimStart('.') ?? string.Empty;
            var objectName = $"{Guid.NewGuid()}.{ext}";

            // Presigned PUT URL (short expiry)
            var expires = TimeSpan.FromMinutes(15);
            var putUrl = await _storage.GetPresignedPutUrlAsync(objectName, expires, request.ContentType);

            return new UploadUrlResponseDto
            {
                ObjectName = objectName,
                Url = putUrl.ToString(),
                ExpiresInSeconds = (int)expires.TotalSeconds
            };
        }

        public async Task DeleteMediumAsync(int mediumId, int hostUserId)
        {
            var medium = await _unitOfWork.Media.GetByIdAsync(mediumId);
            if (medium == null)
            {
                throw new KeyNotFoundException($"Media with ID {mediumId} not found.");
            }

            // Verify Bien ownership through the medium's associated Bien
            var bien = await _unitOfWork.Biens.GetByIdAsync(medium.IdBien);
            if (bien == null || bien.IdOwnerUser != hostUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to delete this media.");
            }

            await _unitOfWork.Media.DeleteAsync(mediumId);
            await _unitOfWork.CompleteAsync();
        }
    }
}
