using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Base route: /api/biens
    public class BiensController : ControllerBase
    {
        private readonly IBienService _bienService;

        public BiensController(IBienService bienService)
        {
            _bienService = bienService;
        }

        /// <summary>
        /// Creates a new property. Only accessible by authenticated Hosts.
        /// </summary>
        /// <param name="createBienDto">Property creation details.</param>
        /// <returns>The created property's DTO.</returns>
        [HttpPost] // Route: /api/biens
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can create properties
        [ProducesResponseType(typeof(BienDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(500)] // Internal Server Error
        public async Task<ActionResult<BienDto>> CreateBien([FromBody] CreateBienDto createBienDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Get the ID of the authenticated user (who will be the owner)
            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token."); // Should not happen if token is valid
            }

            try
            {
                var createdBien = await _bienService.CreateBienAsync(createBienDto, ownerUserId);
                return CreatedAtAction(nameof(GetBienById), new { bienId = createdBien.IdBien }, createdBien);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during property creation.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets a specific property by its ID. Accessible by any authenticated user.
        /// </summary>
        /// <param name="bienId">The ID of the property.</param>
        /// <returns>The property's DTO.</returns>
        [HttpGet("{bienId}")] // Route: /api/biens/{bienId}
        [Authorize] // Requires authentication
        [ProducesResponseType(typeof(BienDto), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult<BienDto>> GetBienById(int bienId)
        {
            var bien = await _bienService.GetBienByIdAsync(bienId);
            if (bien == null)
            {
                return NotFound($"Property with ID {bienId} not found.");
            }
            return Ok(bien);
        }

        /// <summary>
        /// Gets all properties owned by the authenticated Host.
        /// </summary>
        /// <returns>A list of properties owned by the current user.</returns>
        [HttpGet("my-properties")] // Route: /api/biens/my-properties
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can view their own properties
        [ProducesResponseType(typeof(IEnumerable<BienDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        public async Task<ActionResult<IEnumerable<BienDto>>> GetMyBiens()
        {
            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var biens = await _bienService.GetBiensByOwnerAsync(ownerUserId);
            return Ok(biens);
        }

        /// <summary>
        /// Gets all properties available in the system. Accessible by any authenticated user.
        /// </summary>
        /// <returns>A list of all properties.</returns>
        [HttpGet] // Route: /api/biens
        [Authorize] // Requires authentication
        [ProducesResponseType(typeof(IEnumerable<BienDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        public async Task<ActionResult<IEnumerable<BienDto>>> GetAllBiens()
        {
            var biens = await _bienService.GetAllBiensAsync();
            return Ok(biens);
        }


        /// <summary>
        /// Updates an existing property. Only accessible by the property owner or an Admin.
        /// </summary>
        /// <param name="bienId">The ID of the property to update.</param>
        /// <param name="updateBienDto">The updated property details.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{bienId}")] // Route: /api/biens/{bienId}
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can update properties
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult> UpdateBien(int bienId, [FromBody] UpdateBienDto updateBienDto)
        {
            if (bienId != updateBienDto.IdBien)
            {
                return BadRequest("Property ID in URL does not match ID in request body.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _bienService.UpdateBienAsync(updateBienDto, ownerUserId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message); // 403 Forbidden
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during property update.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a property. Only accessible by the property owner or an Admin.
        /// </summary>
        /// <param name="bienId">The ID of the property to delete.</param>
        /// <returns>No content if successful.</returns>
        [HttpDelete("{bienId}")] // Route: /api/biens/{bienId}
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can delete properties
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict (e.g., if active listings exist)
        public async Task<ActionResult> DeleteBien(int bienId)
        {
            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _bienService.DeleteBienAsync(bienId, ownerUserId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message); // 403 Forbidden
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message }); // 409 Conflict for business rule violations
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during property deletion.", details = ex.Message });
            }
        }

        // --- Media Management Endpoints for a Bien ---

        /// <summary>
        /// Adds a new media item to a specific property. Only accessible by the property owner or an Admin.
        /// </summary>
        /// <param name="bienId">The ID of the property to add media to.</param>
        /// <param name="createMediumDto">Media creation details.</param>
        /// <returns>The created media item's DTO.</returns>
        [HttpPost("{bienId}/media")] // Route: /api/biens/{bienId}/media
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")]
        [ProducesResponseType(typeof(MediumDto), 201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<MediumDto>> AddMediaToBien(int bienId, [FromBody] CreateMediumDto createMediumDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }
            if (bienId != createMediumDto.IdBien)
            {
                return BadRequest("Property ID in URL does not match ID in request body.");
            }

            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                var createdMedium = await _bienService.AddMediaToBienAsync(createMediumDto, bienId, ownerUserId);
                // For media, typically you might return the created object, or a 201 with a location header
                return CreatedAtAction(nameof(GetMediaForBien), new { bienId = bienId }, createdMedium);
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (UnauthorizedAccessException ex)
            {
                return Forbid(ex.Message);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred while adding media.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a media item from a specific property. Only accessible by the property owner or an Admin.
        /// </summary>
        /// <param name="bienId">The ID of the property the media belongs to.</param>
        /// <param name="mediumId">The ID of the media item to delete.</param>
        /// <returns>No content if successful.</returns>
        [HttpDelete("{bienId}/media/{mediumId}")] // Route: /api/biens/{bienId}/media/{mediumId}
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        [ProducesResponseType(404)]
        public async Task<ActionResult> DeleteMediaFromBien(int bienId, int mediumId)
        {
            var ownerUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (ownerUserIdClaim == null || !int.TryParse(ownerUserIdClaim.Value, out int ownerUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _bienService.DeleteMediaFromBienAsync(mediumId, bienId, ownerUserId);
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
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred while deleting media.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets all media items for a specific property. Accessible by any authenticated user.
        /// </summary>
        /// <param name="bienId">The ID of the property.</param>
        /// <returns>A list of media DTOs.</returns>
        [HttpGet("{bienId}/media")] // Route: /api/biens/{bienId}/media
        [Authorize]
        [ProducesResponseType(typeof(IEnumerable<MediumDto>), 200)]
        [ProducesResponseType(401)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<IEnumerable<MediumDto>>> GetMediaForBien(int bienId)
        {
            try
            {
                var media = await _bienService.GetMediaForBienAsync(bienId);
                if (!media.Any()) // Check if the Bien exists but has no media, or if Bien itself is not found
                {
                    // You might want to check if the Bien exists explicitly here
                    // var bien = await _bienService.GetBienByIdAsync(bienId);
                    // if (bien == null) return NotFound($"Property with ID {bienId} not found.");
                    // else return Ok(media); // Return empty list if Bien exists but no media
                }
                return Ok(media);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred while retrieving media.", details = ex.Message });
            }
        }
    }
}
