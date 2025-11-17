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
    public class AnnonceService : IAnnonceService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;
        private readonly Microsoft.Extensions.Caching.Distributed.IDistributedCache? _cache;
        
        public AnnonceService(IUnitOfWork unitOfWork, IMapper mapper, Microsoft.Extensions.Caching.Distributed.IDistributedCache? cache = null)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
            _cache = cache;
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
            var cacheKey = $"annonce:{annonceId}";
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
                            return System.Text.Json.JsonSerializer.Deserialize<AnnonceDto>(cachedString);
                        }
                    }
                    catch
                    {
                        // ignore deserialization errors and fall back to DB
                    }
                }
            }

            var annonce = await _unitOfWork.Annonces.GetByIdAsync(annonceId);
            if (annonce == null) return null;

            var dto = _mapper.Map<AnnonceDto>(annonce);

            if (_cache != null)
            {
                var options = new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(5)
                };
                try
                {
                    var serialized = System.Text.Json.JsonSerializer.Serialize(dto);
                    var bytes = System.Text.Encoding.UTF8.GetBytes(serialized);
                    await _cache.SetAsync(cacheKey, bytes, options);
                }
                catch
                {
                    // ignore cache set errors
                }
            }

            return dto;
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
            // Build a cache key from the search parameters
            var searchKeyObj = new
            {
                checkInDate,
                checkOutDate,
                region,
                pays,
                nbreGuests,
                minPrice,
                maxPrice,
                bienType
            };

            // include search-version to make invalidation easier without key-pattern deletes
            string version = "v1";
            if (_cache != null)
            {
                try
                {
                    var verBytes = await _cache.GetAsync("annonces:search:version");
                    if (verBytes != null && verBytes.Length > 0)
                        version = System.Text.Encoding.UTF8.GetString(verBytes);
                }
                catch
                {
                    version = "v1";
                }
            }

            string searchKey = $"annonces:search:{version}:" + Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(System.Text.Json.JsonSerializer.Serialize(searchKeyObj))));

            if (_cache != null)
            {
                var cached = await _cache.GetAsync(searchKey);
                if (cached != null && cached.Length > 0)
                {
                    try
                    {
                        var s = System.Text.Encoding.UTF8.GetString(cached);
                        var cachedDtos = System.Text.Json.JsonSerializer.Deserialize<IEnumerable<AnnonceDto>>(s);
                        if (cachedDtos != null)
                            return cachedDtos;
                    }
                    catch
                    {
                        // ignore and continue
                    }
                }
            }

            // This is a simple in-memory search using repositories. For production, push filters to DB.
            var allAnnonces = await _unitOfWork.Annonces.GetAllAsync();
            var query = allAnnonces.AsQueryable();

            if (checkInDate.HasValue)
            {
                query = query.Where(a => a.DateDebutAnnonce <= checkInDate.Value);
            }
            if (checkOutDate.HasValue)
            {
                query = query.Where(a => a.DateFinAnnonce >= checkOutDate.Value);
            }

            query = query.Where(a => a.AnnonceStatut == AnnonceStatut.Active);

            var filteredAnnonces = new List<Annonce>();
            foreach (var annonce in query.ToList())
            {
                var bien = await _unitOfWork.Biens.GetByIdAsync(annonce.IdBien);
                if (bien == null) continue;

                bool matches = true;
                if (!string.IsNullOrWhiteSpace(region) && !string.Equals(bien.Region, region, StringComparison.OrdinalIgnoreCase)) matches = false;
                if (!string.IsNullOrWhiteSpace(pays) && !string.Equals(bien.Pays, pays, StringComparison.OrdinalIgnoreCase)) matches = false;
                if (nbreGuests.HasValue && bien.MaxGuests < nbreGuests.Value) matches = false;
                if (bienType.HasValue && bien.TypeBien != bienType.Value) matches = false;
                if (minPrice.HasValue && annonce.DailyPrice < minPrice.Value) matches = false;
                if (maxPrice.HasValue && annonce.DailyPrice > maxPrice.Value) matches = false;

                if (matches)
                {
                    var annonceDto = _mapper.Map<AnnonceDto>(annonce);
                    annonceDto.Bien = _mapper.Map<BienDto>(bien);
                    filteredAnnonces.Add(annonce);
                }
            }

            var resultDtos = _mapper.Map<IEnumerable<AnnonceDto>>(filteredAnnonces);

            if (_cache != null)
            {
                try
                {
                    var serialized = System.Text.Json.JsonSerializer.Serialize(resultDtos);
                    var bytes = System.Text.Encoding.UTF8.GetBytes(serialized);
                    var options = new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions
                    {
                        AbsoluteExpirationRelativeToNow = TimeSpan.FromSeconds(30)
                    };
                    await _cache.SetAsync(searchKey, bytes, options);
                }
                catch
                {
                    // ignore cache set errors
                }
            }

            return resultDtos;
        }

        public async Task UpdateAnnonceAsync(DTOs.UpdateAnnonceDto updateAnnonceDto, int hostUserId)
        {
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(updateAnnonceDto.IdAnnonce);
            if (annonce == null) throw new KeyNotFoundException($"Annonce {updateAnnonceDto.IdAnnonce} not found.");

            // Ensure the property still belongs to the host
            var bien = await _unitOfWork.Biens.GetByIdAsync(annonce.IdBien);
            if (bien == null || bien.IdOwnerUser != hostUserId)
            {
                throw new InvalidOperationException("Associated property not found or does not belong to you.");
            }

            if (updateAnnonceDto.DateDebutAnnonce >= updateAnnonceDto.DateFinAnnonce)
            {
                throw new ArgumentException("Annonce end date must be after start date.");
            }
            if (updateAnnonceDto.DateDebutAnnonce < DateTime.Today.ToUniversalTime() && annonce.AnnonceStatut != AnnonceStatut.Expired)
            {
                throw new ArgumentException("Annonce start date cannot be in the past for active listings.");
            }

            var existingAnnoncesForBien = await _unitOfWork.Annonces.GetAnnoncesByBienIdAsync(annonce.IdBien);
            bool hasOverlap = existingAnnoncesForBien.Any(a =>
                a.IdAnnonce != annonce.IdAnnonce &&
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

            // Invalidate caches related to this annonce and bump search version
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                    {
                        await _cache.RemoveAsync($"annonce:{annonce.IdAnnonce}");
                        await _cache.RemoveAsync("annonces:recent");
                        var newVersion = Guid.NewGuid().ToString();
                        var verBytes = System.Text.Encoding.UTF8.GetBytes(newVersion);
                        await _cache.SetAsync("annonces:search:version", verBytes, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions());
                    }
                }
                catch
                {
                    // ignore cache invalidation errors
                }
            });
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
            // Invalidate caches related to this annonce and search results (fire-and-forget)
            _ = Task.Run(async () =>
            {
                try
                {
                    if (_cache != null)
                    {
                        await _cache.RemoveAsync($"annonce:{annonce.IdAnnonce}");
                        await _cache.RemoveAsync("annonces:recent");
                    }

                    // bump search version so cached search entries become stale
                    if (_cache != null)
                    {
                        var newVersion = Guid.NewGuid().ToString();
                        var verBytes = System.Text.Encoding.UTF8.GetBytes(newVersion);
                        await _cache.SetAsync("annonces:search:version", verBytes, new Microsoft.Extensions.Caching.Distributed.DistributedCacheEntryOptions());
                    }
                }
                catch
                {
                    // ignore cache invalidation errors
                }
            });
        }
    }
}
