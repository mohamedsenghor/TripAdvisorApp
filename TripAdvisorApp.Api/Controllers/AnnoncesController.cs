using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Base route: /api/annonces
    public class AnnoncesController : ControllerBase
    {
        private readonly IAnnonceService _annonceService;

        public AnnoncesController(IAnnonceService annonceService)
        {
            _annonceService = annonceService;
        }

        /// <summary>
        /// Creates a new listing (Annonce) for a property. Only accessible by authenticated Hosts.
        /// </summary>
        /// <param name="createAnnonceDto">Annonce creation details.</param>
        /// <returns>The created annonce's DTO.</returns>
        [HttpPost] // Route: /api/annonces
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can create listings
        [ProducesResponseType(typeof(AnnonceDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found (if Bien not found)
        [ProducesResponseType(409)] // Conflict (if dates overlap)
        [ProducesResponseType(500)] // Internal Server Error
        public async Task<ActionResult<AnnonceDto>> CreateAnnonce([FromBody] CreateAnnonceDto createAnnonceDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Get the ID of the authenticated user (who will be the host)
            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                var createdAnnonce = await _annonceService.CreateAnnonceAsync(createAnnonceDto, hostUserId);
                return CreatedAtAction(nameof(GetAnnonceById), new { annonceId = createdAnnonce.IdAnnonce }, createdAnnonce);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during listing creation.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets a specific listing by its ID. Accessible by any authenticated user.
        /// </summary>
        /// <param name="annonceId">The ID of the listing.</param>
        /// <returns>The listing's DTO.</returns>
        [HttpGet("{annonceId}")] // Route: /api/annonces/{annonceId}
        [Authorize] // Requires authentication
        [ProducesResponseType(typeof(AnnonceDto), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult<AnnonceDto>> GetAnnonceById(int annonceId)
        {
            var annonce = await _annonceService.GetAnnonceByIdAsync(annonceId);
            if (annonce == null)
            {
                return NotFound($"Listing with ID {annonceId} not found.");
            }
            return Ok(annonce);
        }

        /// <summary>
        /// Gets all listings created by the authenticated Host.
        /// </summary>
        /// <returns>A list of listings owned by the current user.</returns>
        [HttpGet("my-listings")] // Route: /api/annonces/my-listings
        [Authorize(Roles = "Host,Admin")] // Only Hosts and Admins can view their own listings
        [ProducesResponseType(typeof(IEnumerable<AnnonceDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        public async Task<ActionResult<IEnumerable<AnnonceDto>>> GetMyAnnonces()
        {
            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var annonces = await _annonceService.GetAnnoncesByHostAsync(hostUserId);
            return Ok(annonces);
        }

        /// <summary>
        /// Searches and filters available listings. Accessible by any authenticated user.
        /// </summary>
        /// <param name="checkInDate">Optional: Check-in date for availability.</param>
        /// <param name="checkOutDate">Optional: Check-out date for availability.</param>
        /// <param name="region">Optional: Filter by property region.</param>
        /// <param name="pays">Optional: Filter by property country.</param>
        /// <param name="nbreGuests">Optional: Filter by max guests capacity.</param>
        /// <param name="minPrice">Optional: Minimum daily price.</param>
        /// <param name="maxPrice">Optional: Maximum daily price.</param>
        /// <param name="bienType">Optional: Filter by property type (Apartment=1, House=2, etc.).</param>
        /// <returns>A list of matching Annonce DTOs.</returns>
        [HttpGet("search")] // Route: /api/annonces/search
        [Authorize] // Accessible by any authenticated user
        [ProducesResponseType(typeof(IEnumerable<AnnonceDto>), 200)] // OK
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        public async Task<ActionResult<IEnumerable<AnnonceDto>>> SearchAnnonces(
            [FromQuery] DateTime? checkInDate,
            [FromQuery] DateTime? checkOutDate,
            [FromQuery] string? region,
            [FromQuery] string? pays,
            [FromQuery] int? nbreGuests,
            [FromQuery] decimal? minPrice,
            [FromQuery] decimal? maxPrice,
            [FromQuery] Domain.Enums.BienType? bienType)
        {
            try
            {
                var annonces = await _annonceService.SearchAnnoncesAsync(
                    checkInDate, checkOutDate, region, pays, nbreGuests, minPrice, maxPrice, bienType);
                return Ok(annonces);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during annonce search.", details = ex.Message });
            }
        }

        /// <summary>
        /// Updates an existing listing. Only accessible by the listing's Host or an Admin.
        /// </summary>
        /// <param name="annonceId">The ID of the listing to update.</param>
        /// <param name="updateAnnonceDto">The updated listing details.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{annonceId}")] // Route: /api/annonces/{annonceId}
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can update listings
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict (e.g., if dates overlap or reservations exist)
        public async Task<ActionResult> UpdateAnnonce(int annonceId, [FromBody] UpdateAnnonceDto updateAnnonceDto)
        {
            if (annonceId != updateAnnonceDto.IdAnnonce)
            {
                return BadRequest("Listing ID in URL does not match ID in request body.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _annonceService.UpdateAnnonceAsync(updateAnnonceDto, hostUserId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during listing update.", details = ex.Message });
            }
        }

        /// <summary>
        /// Cancels an existing listing. Only accessible by the listing's Host or an Admin.
        /// </summary>
        /// <param name="annonceId">The ID of the listing to cancel.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{annonceId}/cancel")] // Route: /api/annonces/{annonceId}/cancel
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can cancel listings
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict (if active reservations exist)
        public async Task<ActionResult> CancelAnnonce(int annonceId)
        {
            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _annonceService.CancelAnnonceAsync(annonceId, hostUserId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during listing cancellation.", details = ex.Message });
            }
        }

        // Note: DeleteAnnonce is not typically exposed directly for business reasons (cancellation is preferred).
        // If a hard delete is needed, it would likely be an Admin-only function.
    }
}
