using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Application.Services;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Api.Controllers
{
    [ApiController]
    [Route("api/[controller]")] // Base route: /api/reservations
    public class ReservationsController : ControllerBase
    {
        private readonly IReservationService _reservationService;

        public ReservationsController(IReservationService reservationService)
        {
            _reservationService = reservationService;
        }

        /// <summary>
        /// Creates a new reservation for a listing. Only accessible by authenticated Guests.
        /// </summary>
        /// <param name="createReservationDto">Reservation creation details.</param>
        /// <returns>The created reservation's DTO.</returns>
        [HttpPost] // Route: /api/reservations
        [Authorize(Roles = $"{nameof(UserRole.Guest)},{nameof(UserRole.Admin)}")] // Only Guests and Admins can create reservations
        [ProducesResponseType(typeof(ReservationDto), 201)] // Created
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found (if Annonce not found)
        [ProducesResponseType(409)] // Conflict (if dates overlap)
        [ProducesResponseType(500)] // Internal Server Error
        public async Task<ActionResult<ReservationDto>> CreateReservation([FromBody] CreateReservationDto createReservationDto)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            // Get the ID of the authenticated user (who will be the guest)
            var guestUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (guestUserIdClaim == null || !int.TryParse(guestUserIdClaim.Value, out int guestUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                var createdReservation = await _reservationService.CreateReservationAsync(createReservationDto, guestUserId);
                return CreatedAtAction(nameof(GetReservationById), new { reservationId = createdReservation.IdReservation }, createdReservation);
            }
            catch (ArgumentException ex)
            {
                return BadRequest(new { message = ex.Message });
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (InvalidOperationException ex)
            {
                return Conflict(new { message = ex.Message }); // For overlapping reservations or inactive listings
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during reservation creation.", details = ex.Message });
            }
        }

        /// <summary>
        /// Gets a specific reservation by its ID. Accessible by the guest who made it, the host of the listing, or an Admin.
        /// </summary>
        /// <param name="reservationId">The ID of the reservation.</param>
        /// <returns>The reservation's DTO.</returns>
        [HttpGet("{reservationId}")] // Route: /api/reservations/{reservationId}
        [Authorize] // Requires authentication
        [ProducesResponseType(typeof(ReservationDto), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult<ReservationDto>> GetReservationById(int reservationId)
        {
            var reservation = await _reservationService.GetReservationByIdAsync(reservationId);
            if (reservation == null)
            {
                return NotFound($"Reservation with ID {reservationId} not found.");
            }

            // Authorization check: Only guest, host of the listing, or admin can view
            var currentUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (currentUserIdClaim == null || !int.TryParse(currentUserIdClaim.Value, out int currentUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var currentUserRoleClaim = User.FindFirst(ClaimTypes.Role);
            if (currentUserRoleClaim == null || !Enum.TryParse(currentUserRoleClaim.Value, out UserRole currentUserRole))
            {
                return Unauthorized("User role not found or invalid in token.");
            }

            // If not admin, check if current user is the guest or the host of the property
            if (currentUserRole != UserRole.Admin)
            {
                bool isGuest = reservation.IdGuestUser == currentUserId;
                bool isHost = reservation.Annonce?.IdHostUser == currentUserId; // Annonce must be eager loaded for this check

                if (!isGuest && !isHost)
                {
                    return Forbid("You do not have permission to view this reservation.");
                }
            }

            return Ok(reservation);
        }

        /// <summary>
        /// Gets all reservations made by the authenticated Guest.
        /// </summary>
        /// <returns>A list of reservations made by the current user.</returns>
        [HttpGet("my-reservations")] // Route: /api/reservations/my-reservations
        [Authorize(Roles = $"{nameof(UserRole.Guest)},{nameof(UserRole.Admin)}")] // Only Guests and Admins can view their own reservations
        [ProducesResponseType(typeof(IEnumerable<ReservationDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        public async Task<ActionResult<IEnumerable<ReservationDto>>> GetMyReservations()
        {
            var guestUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (guestUserIdClaim == null || !int.TryParse(guestUserIdClaim.Value, out int guestUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var reservations = await _reservationService.GetReservationsByGuestAsync(guestUserId);
            return Ok(reservations);
        }

        /// <summary>
        /// Gets all reservations for properties owned by the authenticated Host.
        /// </summary>
        /// <returns>A list of reservations for the current host's properties.</returns>
        [HttpGet("for-my-properties")] // Route: /api/reservations/for-my-properties
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can view reservations for their properties
        [ProducesResponseType(typeof(IEnumerable<ReservationDto>), 200)] // OK
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        public async Task<ActionResult<IEnumerable<ReservationDto>>> GetReservationsForMyProperties()
        {
            var hostUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (hostUserIdClaim == null || !int.TryParse(hostUserIdClaim.Value, out int hostUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var reservations = await _reservationService.GetReservationsForHostAsync(hostUserId);
            return Ok(reservations);
        }

        /// <summary>
        /// Updates the status of a reservation. Only accessible by the listing's Host or an Admin.
        /// </summary>
        /// <param name="reservationId">The ID of the reservation to update.</param>
        /// <param name="updateStatusDto">The DTO containing the new status.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{reservationId}/status")] // Route: /api/reservations/{reservationId}/status
        [Authorize(Roles = $"{nameof(UserRole.Host)},{nameof(UserRole.Admin)}")] // Only Hosts and Admins can update reservation status
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict (e.g., invalid status transition)
        public async Task<ActionResult> UpdateReservationStatus(int reservationId, [FromBody] UpdateReservationStatusDto updateStatusDto)
        {
            if (reservationId != updateStatusDto.IdReservation)
            {
                return BadRequest("Reservation ID in URL does not match ID in request body.");
            }

            if (!ModelState.IsValid)
            {
                return BadRequest(ModelState);
            }

            var actingUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (actingUserIdClaim == null || !int.TryParse(actingUserIdClaim.Value, out int actingUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            var actingUserRoleClaim = User.FindFirst(ClaimTypes.Role);
            if (actingUserRoleClaim == null || !Enum.TryParse(actingUserRoleClaim.Value, out UserRole actingUserRole))
            {
                return Unauthorized("User role not found or invalid in token.");
            }

            try
            {
                await _reservationService.UpdateReservationStatusAsync(updateStatusDto, actingUserId, actingUserRole);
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
                return StatusCode(500, new { message = "An unexpected error occurred during reservation status update.", details = ex.Message });
            }
        }

        /// <summary>
        /// Allows a Guest to cancel their own reservation.
        /// </summary>
        /// <param name="reservationId">The ID of the reservation to cancel.</param>
        /// <returns>No content if successful.</returns>
        [HttpPut("{reservationId}/cancel")] // Route: /api/reservations/{reservationId}/cancel
        [Authorize(Roles = $"{nameof(UserRole.Guest)},{nameof(UserRole.Admin)}")] // Only Guests and Admins can cancel reservations
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(400)] // Bad Request
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        [ProducesResponseType(409)] // Conflict (e.g., already completed)
        public async Task<ActionResult> CancelReservationByGuest(int reservationId)
        {
            var guestUserIdClaim = User.FindFirst(ClaimTypes.NameIdentifier);
            if (guestUserIdClaim == null || !int.TryParse(guestUserIdClaim.Value, out int guestUserId))
            {
                return Unauthorized("User ID not found in token.");
            }

            try
            {
                await _reservationService.CancelReservationByGuestAsync(reservationId, guestUserId);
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
                return StatusCode(500, new { message = "An unexpected error occurred during reservation cancellation.", details = ex.Message });
            }
        }

        /// <summary>
        /// Deletes a reservation. Admin-only access. (Use with caution, consider soft delete).
        /// </summary>
        /// <param name="reservationId">The ID of the reservation to delete.</param>
        /// <returns>No content if successful.</returns>
        [HttpDelete("{reservationId}")] // Route: /api/reservations/{reservationId}
        [Authorize(Roles = nameof(UserRole.Admin))] // Only Admins can hard delete reservations
        [ProducesResponseType(204)] // No Content
        [ProducesResponseType(401)] // Unauthorized
        [ProducesResponseType(403)] // Forbidden
        [ProducesResponseType(404)] // Not Found
        public async Task<ActionResult> DeleteReservation(int reservationId)
        {
            try
            {
                await _reservationService.DeleteReservationAsync(reservationId);
                return NoContent();
            }
            catch (KeyNotFoundException ex)
            {
                return NotFound(new { message = ex.Message });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "An unexpected error occurred during reservation deletion.", details = ex.Message });
            }
        }
    }
}
