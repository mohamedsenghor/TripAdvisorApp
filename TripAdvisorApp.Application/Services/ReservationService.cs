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
    public class ReservationService : IReservationService
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly IMapper _mapper;

        public ReservationService(IUnitOfWork unitOfWork, IMapper mapper)
        {
            _unitOfWork = unitOfWork;
            _mapper = mapper;
        }

        public async Task<ReservationDto> CreateReservationAsync(CreateReservationDto createReservationDto, int guestUserId)
        {
            // 1. Validate input
            if (createReservationDto.DateDebutReservation >= createReservationDto.DateFinReservation)
            {
                throw new ArgumentException("Reservation end date must be after start date.");
            }
            if (createReservationDto.DateDebutReservation < DateTime.Today.ToUniversalTime())
            {
                throw new ArgumentException("Reservation start date cannot be in the past.");
            }
            if (guestUserId <= 0)
            {
                throw new ArgumentException("Guest User ID is invalid.");
            }

            // 2. Verify Annonce existence and availability
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(createReservationDto.IdAnnonce);
            if (annonce == null)
            {
                throw new KeyNotFoundException($"Listing with ID {createReservationDto.IdAnnonce} not found.");
            }
            if (annonce.AnnonceStatut != AnnonceStatut.Active)
            {
                throw new InvalidOperationException($"Listing is not active and cannot be reserved. Current status: {annonce.AnnonceStatut}");
            }

            // Check if reservation dates are within annonce's active period
            if (createReservationDto.DateDebutReservation < annonce.DateDebutAnnonce ||
                createReservationDto.DateFinReservation > annonce.DateFinAnnonce)
            {
                throw new ArgumentException("Reservation dates must be within the listing's available period.");
            }

            // Verify number of guests does not exceed Bien's MaxGuests
            var bien = await _unitOfWork.Biens.GetByIdAsync(annonce.IdBien);
            if (bien == null) // Should not happen if Annonce is valid, but good defensive check
            {
                throw new InvalidOperationException("Associated property not found for this listing.");
            }
            if (createReservationDto.NbreGuests > bien.MaxGuests)
            {
                throw new ArgumentException($"Number of guests ({createReservationDto.NbreGuests}) exceeds the property's maximum capacity of {bien.MaxGuests}.");
            }

            // 3. Check for overlapping reservations for the same Annonce
            var existingReservationsForAnnonce = await _unitOfWork.Reservations.GetReservationsByAnnonceIdAsync(createReservationDto.IdAnnonce);
            bool hasOverlap = existingReservationsForAnnonce.Any(r =>
                (createReservationDto.DateDebutReservation < r.DateFinReservation && createReservationDto.DateFinReservation > r.DateDebutReservation) &&
                (r.StatutReservation == ReservationStatut.Confirmed || r.StatutReservation == ReservationStatut.Pending)
            );

            if (hasOverlap)
            {
                throw new InvalidOperationException("An overlapping confirmed or pending reservation already exists for this listing during the specified dates.");
            }

            // 4. Calculate total amount
            TimeSpan duration = createReservationDto.DateFinReservation - createReservationDto.DateDebutReservation;
            int numberOfDays = (int)Math.Ceiling(duration.TotalDays); // Round up to ensure full day is charged
            if (numberOfDays <= 0)
            {
                throw new ArgumentException("Reservation duration must be at least one day.");
            }
            decimal totalAmount = numberOfDays * annonce.DailyPrice;

            // 5. Map DTO to Entity and set system-controlled properties
            var reservation = _mapper.Map<Reservation>(createReservationDto);
            reservation.IdGuestUser = guestUserId; // Set guest from authenticated user
            reservation.StatutReservation = ReservationStatut.Pending; // Initial status is Pending
            reservation.MontantTotal = totalAmount;
            reservation.ReservationDate = DateTime.UtcNow;

            // 6. Add reservation to repository and complete unit of work
            await _unitOfWork.Reservations.AddAsync(reservation);
            await _unitOfWork.CompleteAsync();

            // 7. Map the created entity back to DTO for response
            // Eager load Annonce and GuestUser for the DTO if needed for response
            // For now, we'll map the basic entity. If Annonce/GuestUser details are needed,
            // the repository GetByIdAsync would need to include them.
            return _mapper.Map<ReservationDto>(reservation);
        }

        public async Task<IEnumerable<ReservationDto>> GetReservationsByGuestAsync(int guestUserId)
        {
            var reservations = await _unitOfWork.Reservations.GetReservationsByGuestIdAsync(guestUserId);
            // Optionally eager load Annonce and Bien for each reservation here if not done in repository
            // For now, mapping directly.
            return _mapper.Map<IEnumerable<ReservationDto>>(reservations);
        }

        public async Task<IEnumerable<ReservationDto>> GetReservationsForHostAsync(int hostUserId)
        {
            // This method in IReservationRepository already includes Annonce and Bien for filtering
            var reservations = await _unitOfWork.Reservations.GetReservationsForHostPropertiesAsync(hostUserId);
            return _mapper.Map<IEnumerable<ReservationDto>>(reservations);
        }

        public async Task<ReservationDto?> GetReservationByIdAsync(int reservationId)
        {
            // For detailed view, eager load Annonce and GuestUser
            var reservation = await _unitOfWork.Reservations.GetByIdAsync(reservationId); // This should ideally eager load related entities
            if (reservation == null) return null;

            // If GetByIdAsync doesn't include navigation properties, you might need to load them here
            // or create a specific repository method for detailed retrieval.
            // Example: var reservation = await _unitOfWork.Reservations.GetReservationWithDetailsAsync(reservationId);

            return _mapper.Map<ReservationDto>(reservation);
        }

        public async Task UpdateReservationStatusAsync(UpdateReservationStatusDto updateStatusDto, int actingUserId, UserRole actingUserRole)
        {
            var reservation = await _unitOfWork.Reservations.GetByIdAsync(updateStatusDto.IdReservation);
            if (reservation == null)
            {
                throw new KeyNotFoundException($"Reservation with ID {updateStatusDto.IdReservation} not found.");
            }

            // Get the associated Annonce and Bien to check host ownership
            var annonce = await _unitOfWork.Annonces.GetByIdAsync(reservation.IdAnnonce);
            if (annonce == null)
            {
                throw new InvalidOperationException("Associated listing not found for this reservation.");
            }

            // Authorization check: Only Host of the listing or an Admin can change status
            if (actingUserRole != UserRole.Admin && annonce.IdHostUser != actingUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to update the status of this reservation.");
            }

            // Business logic for status transitions
            // Example:
            if (updateStatusDto.NewStatut == ReservationStatut.Confirmed)
            {
                if (reservation.StatutReservation != ReservationStatut.Pending)
                {
                    throw new InvalidOperationException($"Cannot confirm a reservation with status '{reservation.StatutReservation}'. Only 'Pending' reservations can be confirmed.");
                }
                // Additional checks: ensure no new overlaps occurred since pending (unlikely if dates are fixed)
            }
            else if (updateStatusDto.NewStatut == ReservationStatut.Canceled)
            {
                if (reservation.StatutReservation == ReservationStatut.Completed)
                {
                    throw new InvalidOperationException("Cannot cancel a completed reservation.");
                }
                // If canceling a confirmed reservation, consider refund logic here.
            }
            else if (updateStatusDto.NewStatut == ReservationStatut.Rejected)
            {
                if (reservation.StatutReservation != ReservationStatut.Pending)
                {
                    throw new InvalidOperationException($"Cannot reject a reservation with status '{reservation.StatutReservation}'. Only 'Pending' reservations can be rejected.");
                }
            }
            // Prevent direct setting to Completed unless through a separate process (e.g., after check-out date)
            else if (updateStatusDto.NewStatut == ReservationStatut.Completed)
            {
                throw new InvalidOperationException("Reservation status cannot be manually set to 'Completed'.");
            }


            reservation.StatutReservation = updateStatusDto.NewStatut;
            await _unitOfWork.Reservations.UpdateAsync(reservation);
            await _unitOfWork.CompleteAsync();
        }

        public async Task CancelReservationByGuestAsync(int reservationId, int guestUserId)
        {
            var reservation = await _unitOfWork.Reservations.GetByIdAsync(reservationId);
            if (reservation == null)
            {
                throw new KeyNotFoundException($"Reservation with ID {reservationId} not found.");
            }

            // Ensure the authenticated user is the guest who made the reservation
            if (reservation.IdGuestUser != guestUserId)
            {
                throw new UnauthorizedAccessException("You are not authorized to cancel this reservation.");
            }

            // Business logic for guest cancellation
            if (reservation.StatutReservation == ReservationStatut.Completed)
            {
                throw new InvalidOperationException("Cannot cancel a completed reservation.");
            }
            if (reservation.StatutReservation == ReservationStatut.Canceled || reservation.StatutReservation == ReservationStatut.Rejected)
            {
                throw new InvalidOperationException("Reservation is already canceled or rejected.");
            }

            // Implement refund policy if canceling a confirmed reservation
            // For now, just change status
            reservation.StatutReservation = ReservationStatut.Canceled;
            await _unitOfWork.Reservations.UpdateAsync(reservation);
            await _unitOfWork.CompleteAsync();
        }

        public async Task DeleteReservationAsync(int reservationId)
        {
            // This is an Admin-only hard delete. Use with extreme caution.
            var reservation = await _unitOfWork.Reservations.GetByIdAsync(reservationId);
            if (reservation == null)
            {
                throw new KeyNotFoundException($"Reservation with ID {reservationId} not found.");
            }

            await _unitOfWork.Reservations.DeleteAsync(reservationId);
            await _unitOfWork.CompleteAsync();
        }
    }
}
