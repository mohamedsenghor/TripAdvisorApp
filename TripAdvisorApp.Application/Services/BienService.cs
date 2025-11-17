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
    // using StackExchange.Redis;

    public class BienService : IBienService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly IMediumService _mediumService; // Inject MediumService for media operations
        private readonly Microsoft.Extensions.Caching.Distributed.IDistributedCache? _cache;

        public BienService(IUnitOfWork unitOfWork, IMapper mapper, IMediumService mediumService, Microsoft.Extensions.Caching.Distributed.IDistributedCache? cache = null)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _mediumService = mediumService;
            _cache = cache;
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
            var cacheKey = $"bien:{bienId}";
            if (_cache != null)
            {
                var cachedBytes = await _cache.GetAsync(cacheKey);
                if (cachedBytes != null && cachedBytes.Length > 0)
                {
                    try
                    {
                        var cachedString = System.Text.Encoding.UTF8.GetString(cachedBytes);
                        if (!string.IsNullOrWhiteSpace(cachedString))
                        {
                            return System.Text.Json.JsonSerializer.Deserialize<BienDto>(cachedString);
                        }
                    }
                    catch
                    {
                        // continue to DB
                    }
                }
            }

            // Include related media for detailed view
            var bien = await _unitOfWork.Biens.GetByIdAsync(bienId);
            if (bien == null) return null;

            var dto = _mapper.Map<BienDto>(bien);

            if (_cache != null)
            {
                var options = new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(10)
                };
                try
                {
                    var serialized = System.Text.Json.JsonSerializer.Serialize(dto);
                    var bytes = System.Text.Encoding.UTF8.GetBytes(serialized);
                    await _cache.SetAsync(cacheKey, bytes, options);
                }
                catch
                {
                    // ignore cache errors
                }
            }

            return dto;
        }

        public async Task<IEnumerable<BienDto>> GetAllBiensAsync()
        {
            var cacheKey = "biens:all";
            if (_cache != null)
            {
                var cached = await _cache.GetAsync(cacheKey);
                if (cached != null && cached.Length > 0)
                {
                    try
                    {
                        var s = System.Text.Encoding.UTF8.GetString(cached);
                        var cachedDtos = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<BienDto>>(s);
                        if (cachedDtos != null) return cachedDtos;
                    }
                    catch
                    {
                        // ignore and continue
                    }
                }
            }

            var biens = await _unitOfWork.Biens.GetAllAsync();
            var dtos = _mapper.Map<IEnumerable<BienDto>>(biens);

            if (_cache != null)
            {
                try
                {
                    var serialized = System.Text.Json.JsonSerializer.Serialize(dtos);
                    var bytes = System.Text.Encoding.UTF8.GetBytes(serialized);
                    var options = new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(60)
                    };
                    await _cache.SetAsync(cacheKey, bytes, options);
                }
                catch
                {
                    // ignore
                }
            }

            return dtos;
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

            // Invalidate caches related to this Bien
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                    {
                        await _cache.RemoveAsync($"bien:{bien.IdBien}");
                        await _cache.RemoveAsync("biens:all");
                    }

                    // bump biens version to stale any search/list caches if used
                    if (_cache != null)
                    {
                        var newVersion = Guid.NewGuid().ToString();
                        var verBytes = System.Text.Encoding.UTF8.GetBytes(newVersion);
                        await _cache.SetAsync("biens:version", verBytes, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions());
                    }
                }
                catch
                {
                    // ignore
                }
            });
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

            // Invalidate caches related to this Bien
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                    {
                        await _cache.RemoveAsync($"bien:{bienId}");
                        await _cache.RemoveAsync("biens:all");
                    }

                    // bump biens version to stale any search/list caches if used
                    if (_cache != null)
                    {
                        var newVersion = Guid.NewGuid().ToString();
                        var verBytes = System.Text.Encoding.UTF8.GetBytes(newVersion);
                        await _cache.SetAsync("biens:version", verBytes, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions());
                    }
                }
                catch
                {
                    // ignore
                }
            });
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

            var result = await _mediumService.AddMediumAsync(createMediumDto, ownerUserId);

            // Invalidate bien cache since media changed
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                        await _cache.RemoveAsync($"bien:{bienId}");
                }
                catch { }
            });

            return result;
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

            // Invalidate bien cache since media changed
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                        await _cache.RemoveAsync($"bien:{bienId}");
                }
                catch { }
            });
        }

        public async Task<IEnumerable<MediumDto>> GetMediaForBienAsync(int bienId)
        {
            return await _mediumService.GetMediaForBienAsync(bienId);
        }
    }
}
