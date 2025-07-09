using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace TripAdvisorApp.Application.DTOs
{
    public class CreateReservationDto
    {
        [Required(ErrorMessage = "Annonce ID is required for the reservation.")]
        public int IdAnnonce { get; set; } // The listing to reserve
        // IdGuestUser will be derived from the authenticated user's token, not provided by client

        [Required(ErrorMessage = "Reservation start date is required.")]
        public DateTime DateDebutReservation { get; set; }

        [Required(ErrorMessage = "Reservation end date is required.")]
        public DateTime DateFinReservation { get; set; }

        [Required(ErrorMessage = "Number of guests is required.")]
        [Range(1, int.MaxValue, ErrorMessage = "Number of guests must be at least 1.")]
        public int NbreGuests { get; set; }
    }
}
