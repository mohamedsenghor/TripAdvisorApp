using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using TripAdvisorApp.Application.DTOs;
using TripAdvisorApp.Domain.Enums;

namespace TripAdvisorApp.Application.Services
{
    public interface IReservationService
    {
        // Guest: Make a new reservation
        Task<ReservationDto> CreateReservationAsync(CreateReservationDto createReservationDto, int guestUserId);

        // Guest: View their own reservations
        Task<IEnumerable<ReservationDto>> GetReservationsByGuestAsync(int guestUserId);

        // Host: View reservations for their properties/listings (biens/annnonces)
        Task<IEnumerable<ReservationDto>> GetReservationsForHostAsync(int hostUserId);

        // Public/Guest/Host/Admin: Get a single reservation by ID
        Task<ReservationDto?> GetReservationByIdAsync(int reservationId);

        // Host/Admin: Update the status of a reservation
        Task UpdateReservationStatusAsync(UpdateReservationStatusDto updateStatusDto, int actingUserId, UserRole actingUserRole);

        // Guest: Cancel their own reservation
        Task CancelReservationByGuestAsync(int reservationId, int guestUserId);

        // Admin: Delete a reservation (hard delete, use with caution)
        Task DeleteReservationAsync(int reservationId);
    }
}
