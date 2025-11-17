using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Base route: /api/media
    public class MediaController : ControllerBase
    {
        private readonly IMediumService _mediumService;
        private readonly TripAdvisorApp.Application.Services.IStorageService _storage;

        public MediaController(IMediumService mediumService, TripAdvisorApp.Application.Services.IStorageService storage)
        {
            _mediumService = mediumService;
            _storage = storage;
        }

        /// <summary>
        /// Gets all media items for a specific property. Accessible by any authenticated user.
        /// This is a duplicate of the endpoint in BiensController but provided for direct media access.
        /// </summary>
        /// <param name="bienId">The ID of the property.</param>
        /// <returns>A list of media DTOs.</returns>
        [HttpGet("for-bien/{bienId}")] // Route: /api/media/for-bien/{bienId}
        [Authorize] // Requires authentication
        [ProducesResponseType(typeof(IEnumerable<MediumDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(404)] // Not Found (if Bien not found, or no media)
        public async Task<ActionResult<IEnumerable<MediumDto>>> GetMediaForBien(int bienId)
        {
            try
            {
                var media = (await _mediumService.GetMediaForBienAsync(bienId)).ToList();
                if (media == null || !media.Any())
                {
                    return Ok(new List<MediumDto>());
                }

                // Generate presigned GET URLs for each media item (1 hour expiry)
                for (int i = 0; i < media.Count; i++)
                {
                    var m = media[i];
                    try
                    {
                        var uri = await _storage.GetPresignedUrlAsync(m.ObjectName, TimeSpan.FromHours(1));
                        m.PresignedUrl = uri.ToString();
                    }
                    catch
                    {
                        // ignore per-item errors
                    }
                }

                return Ok(media);
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred while retrieving media.", details = ex.Message });
            }
        }

        /// <summary>
        /// Adds a new media item. Only accessible by authenticated Hosts.
        /// This endpoint allows adding media without specifying the Bien in the URL path,
        /// relying on createMediumDto.IdBien. Ownership check is done in service.
        /// </summary>
        /// <param name="createMediumDto">Media creation details.</param>
        /// <returns>The created media item's DTO.</returns>
        [HttpPost] // Route: /api/media
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can add media
        [ProducesResponseType(typeof(MediumDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found (if Bien not found)
        [ProducesResponseType(500)] // Internal Server Error
        public async Task<ActionResult<MediumDto>> AddMedium([FromBody] CreateMediumDto createMediumDto)
        {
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
                var createdMedium = await _mediumService.AddMediumAsync(createMediumDto, hostUserId);
                // For media, you might return the created object, or a 201 with a location header
                // For simplicity, we'll return the created object.
                return CreatedAtAction(nameof(GetMediaForBien), new { bienId = createdMedium.IdBien }, createdMedium);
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
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred while adding media.", details = ex.Message });
            }
        }

        /// <summary>
        /// Generates a presigned PUT URL for direct upload to MinIO. Caller must be the Host owner of the Bien.
        /// Client should upload the file directly to the returned URL and then call AddMedium with the returned ObjectName.
        /// </summary>
        [HttpPost("presigned-upload")]
        [Authorize(Roles = "Host,Admin")]
        [ProducesResponseType(typeof(UploadUrlResponseDto), 200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(401)]
        [ProducesResponseType(403)]
        public async Task<ActionResult<UploadUrlResponseDto>> GeneratePresignedUpload([FromBody] CreateUploadRequestDto request)
        {
            if (!ModelState.IsValid) return BadRequest(ModelState);

            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                var result = await _mediumService.GeneratePresignedUploadUrlAsync(request, hostUserId);
                return Ok(result);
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
                return StatusCode(500, new { message = "An unexpected error occurred while generating upload URL.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a media item. Only accessible by the property owner or an Admin.
        /// </summary>
        /// <param name="mediumId">The ID of the media item to delete.</param>
        /// <returns>No content if successful.</returns>
        [HttpDelete("{mediumId}")] // Route: /api/media/{mediumId}
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can delete media
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult> DeleteMedium(int mediumId)
        {
            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _mediumService.DeleteMediumAsync(mediumId, hostUserId);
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
    }
}
